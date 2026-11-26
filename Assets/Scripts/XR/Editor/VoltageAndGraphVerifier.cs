using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Education;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Instruments;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class VoltageAndGraphVerifier
    {
        public static void RunVerification()
        {
            Debug.Log("==========================================================");
            Debug.Log("=== AMMETER & VOLTMETER CONTROLS + GRAPH VERIFICATION ===");
            Debug.Log("==========================================================");

            string scenePath = "Assets/Scenes/OhmLab.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("FATAL: Failed to open scene at " + scenePath);
                EditorApplication.Exit(1);
                return;
            }

            int failures = 0;

            WireTrayRestorer.RestoreWireTray();

            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            var switchLever = UnityEngine.Object.FindFirstObjectByType<SwitchLever>();
            var expManager = UnityEngine.Object.FindFirstObjectByType<ExperimentManager>();
            var station = UnityEngine.Object.FindFirstObjectByType<ResistorStationController>();

            if (engine == null || switchLever == null || expManager == null || station == null ||
                engine.Battery == null || engine.Ammeter == null || engine.Voltmeter == null)
            {
                Debug.LogError("FATAL: Core components missing!");
                EditorApplication.Exit(1);
                return;
            }

            engine.InitializeEngine();
            expManager.Initialize();

            var battery = engine.Battery;
            var ammeter = engine.Ammeter;
            var voltmeter = engine.Voltmeter;

            battery.RemoveLegacyBatteryControls();
            ammeter.EnsureControlButtons();
            voltmeter.EnsureControlButtons();
            battery.SetVoltage(5.0f);

            var liveGraph = expManager.LiveGraph;
            var tableDisplay = expManager.MeasurementTable;
            tableDisplay?.Initialize();
            liveGraph.ClearGraph();

            // Verify battery has NO +/- buttons or extra display
            bool batteryClean = battery.transform.Find("Button_Voltage_Plus") == null &&
                                battery.transform.Find("Button_Voltage_Minus") == null &&
                                battery.transform.Find("Voltage_Display_Text") == null;
            if (!batteryClean)
            {
                Debug.LogError("FAIL [BATTERY]: Legacy voltage controls still present on Battery_Power_Supply!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [BATTERY]: Legacy +/- buttons and voltage display removed from Battery_Power_Supply.");
            }

            // Verify all 4 meter buttons exist with XRSimpleInteractable + kinematic Rigidbody
            bool ammBtnsOk = ammeter.PlusButton != null && ammeter.MinusButton != null &&
                             ammeter.PlusButton.GetComponent<XRSimpleInteractable>() != null &&
                             ammeter.MinusButton.GetComponent<XRSimpleInteractable>() != null &&
                             ammeter.PlusButton.GetComponent<Rigidbody>() != null && ammeter.PlusButton.GetComponent<Rigidbody>().isKinematic;
            bool voltBtnsOk = voltmeter.PlusButton != null && voltmeter.MinusButton != null &&
                              voltmeter.PlusButton.GetComponent<XRSimpleInteractable>() != null &&
                              voltmeter.MinusButton.GetComponent<XRSimpleInteractable>() != null &&
                              voltmeter.PlusButton.GetComponent<Rigidbody>() != null && voltmeter.PlusButton.GetComponent<Rigidbody>().isKinematic;

            if (!ammBtnsOk || !voltBtnsOk)
            {
                Debug.LogError($"FAIL [METERS]: Meter buttons missing! ammBtnsOk={ammBtnsOk}, voltBtnsOk={voltBtnsOk}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [METERS]: All 4 VR buttons (Ammeter +/- and Voltmeter +/-) configured independently with XRSimpleInteractable and kinematic Rigidbody.");
            }

            // Test Ammeter adjustment disabled when circuit is incomplete
            bool disabledWhenIncomplete = !ammeter.OnControlButtonPressed(1f);
            if (!disabledWhenIncomplete || !Mathf.Approximately(battery.Voltage, 5.0f))
            {
                Debug.LogError("FAIL [INCOMPLETE]: Ammeter allowed current adjustment while circuit was incomplete!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [INCOMPLETE]: Ammeter current adjustment properly disabled when circuit is incomplete.");
            }

            // Connect all 6 wires & close switch with 20Ω original resistor
            var wire1 = GameObject.Find("Wire_1_Red")?.GetComponent<ProceduralWire>();
            var wire2 = GameObject.Find("Wire_2_Orange")?.GetComponent<ProceduralWire>();
            var wire4 = GameObject.Find("Wire_4_Blue")?.GetComponent<ProceduralWire>();
            var wire5 = GameObject.Find("Wire_5_Black")?.GetComponent<ProceduralWire>();
            var wire6 = GameObject.Find("Wire_6_Purple")?.GetComponent<ProceduralWire>();
            var wire7 = GameObject.Find("Wire_7_Cyan")?.GetComponent<ProceduralWire>();

            wire1.PlugA.SnapToSocket(battery.PositiveTerminal, force: false);
            wire1.PlugB.SnapToSocket(engine.KnifeSwitch.TerminalIn, force: false);
            wire2.PlugA.SnapToSocket(engine.KnifeSwitch.TerminalOut, force: false);
            wire2.PlugB.SnapToSocket(engine.FixedResistor.TerminalA, force: false);
            wire4.PlugA.SnapToSocket(engine.FixedResistor.TerminalB, force: false);
            wire4.PlugB.SnapToSocket(ammeter.PositiveTerminal, force: false);
            wire5.PlugA.SnapToSocket(ammeter.NegativeTerminal, force: false);
            wire5.PlugB.SnapToSocket(battery.NegativeTerminal, force: false);
            wire6.PlugA.SnapToSocket(voltmeter.PositiveTerminal, force: false);
            wire6.PlugB.SnapToSocket(engine.FixedResistor.TerminalA2, force: false);
            wire7.PlugA.SnapToSocket(voltmeter.NegativeTerminal, force: false);
            wire7.PlugB.SnapToSocket(engine.FixedResistor.TerminalB2, force: false);

            var propBay = typeof(BatteryComponent).GetField("isInstalledInBay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            propBay?.SetValue(battery, true);
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, true);

            // 1. 20Ω at 5V = 250mA
            engine.EvaluateCircuit();
            if (Mathf.Abs(ammeter.DisplayedMilliamps - 250.0f) > 0.5f || Mathf.Abs(voltmeter.DisplayedValue - 5.0f) > 0.05f)
            {
                Debug.LogError($"FAIL [TEST 1]: Expected 250 mA & 5.00 V. Got {ammeter.DisplayedMilliamps:F1} mA, {voltmeter.DisplayedValue:F2} V.");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 1]: 20 Ω at 5.0 V -> Ammeter={ammeter.MainText}, Voltmeter={voltmeter.MainText}.");
            }

            var timeField = typeof(LiveGraphDisplay).GetField("_lastRecordTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            // 2. Ammeter + -> 260mA and 5.2V
            ammeter.PlusButton.Press();
            if (Mathf.Abs(ammeter.DisplayedMilliamps - 260.0f) > 0.5f || Mathf.Abs(voltmeter.DisplayedValue - 5.2f) > 0.02f || Mathf.Abs(battery.Voltage - 5.2f) > 0.02f)
            {
                Debug.LogError($"FAIL [TEST 2]: Expected 260 mA & 5.2 V. Got {ammeter.DisplayedMilliamps:F1} mA, {voltmeter.DisplayedValue:F2} V, Battery={battery.Voltage:F2} V.");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 2]: Ammeter (+) -> {ammeter.MainText}, Voltmeter={voltmeter.MainText} (Battery={battery.Voltage:F2} V).");
            }

            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            // 3. Ammeter - -> returns to 250mA and 5.0V
            ammeter.MinusButton.Press();
            if (Mathf.Abs(ammeter.DisplayedMilliamps - 250.0f) > 0.5f || Mathf.Abs(voltmeter.DisplayedValue - 5.0f) > 0.02f)
            {
                Debug.LogError($"FAIL [TEST 3]: Expected 250 mA & 5.0 V. Got {ammeter.DisplayedMilliamps:F1} mA, {voltmeter.DisplayedValue:F2} V.");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 3]: Ammeter (-) -> {ammeter.MainText}, Voltmeter={voltmeter.MainText}.");
            }

            // 4. Voltmeter + -> 5.5V and 275mA
            voltmeter.PlusButton.Press();
            if (Mathf.Abs(voltmeter.DisplayedValue - 5.5f) > 0.02f || Mathf.Abs(ammeter.DisplayedMilliamps - 275.0f) > 0.5f)
            {
                Debug.LogError($"FAIL [TEST 4]: Expected 5.5 V & 275 mA. Got {voltmeter.DisplayedValue:F2} V, {ammeter.DisplayedMilliamps:F1} mA.");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 4]: Voltmeter (+) -> Voltmeter={voltmeter.MainText}, Ammeter={ammeter.MainText}.");
            }

            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            // 5. Voltmeter - -> 5.0V and 250mA
            voltmeter.MinusButton.Press();
            if (Mathf.Abs(voltmeter.DisplayedValue - 5.0f) > 0.02f || Mathf.Abs(ammeter.DisplayedMilliamps - 250.0f) > 0.5f)
            {
                Debug.LogError($"FAIL [TEST 5]: Expected 5.0 V & 250 mA. Got {voltmeter.DisplayedValue:F2} V, {ammeter.DisplayedMilliamps:F1} mA.");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 5]: Voltmeter (-) -> Voltmeter={voltmeter.MainText}, Ammeter={ammeter.MainText}.");
            }

            // 6. Voltage/current adjustments preserved graph points (3 points, slope 20Ω)
            if (liveGraph.PointCount != 3 || Mathf.Abs(liveGraph.MeasuredSlopeOhms - 20.0f) > 0.2f || tableDisplay.RowCount != 3)
            {
                Debug.LogError($"FAIL [TEST 6]: GraphCount={liveGraph.PointCount}, Slope={liveGraph.MeasuredSlopeOhms:F2}, TableRows={tableDisplay.RowCount}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 6]: Voltage/current adjustments preserved graph (3 points, Slope={liveGraph.MeasuredSlopeOhms:F1} Ω, Table=3 rows).");
            }

            // Clamp checks: 0V min & no negative current, 12V max
            battery.SetVoltage(0f);
            ammeter.MinusButton.Press();
            bool noNegCurrent = Mathf.Approximately(battery.Voltage, 0f) && engine.CurrentMilliamps >= 0f;
            battery.SetVoltage(12f);
            voltmeter.PlusButton.Press();
            bool maxClampOk = Mathf.Approximately(battery.Voltage, 12f);
            if (!noNegCurrent || !maxClampOk)
            {
                Debug.LogError($"FAIL [CLAMP]: noNegCurrent={noNegCurrent}, maxClampOk={maxClampOk}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [CLAMP]: 0V–12V limits and non-negative current enforced.");
            }

            // 7. Changing resistor clears graph automatically, preserves table
            battery.SetVoltage(5.0f);
            var resOrig = GameObject.Find("Resistor_Original_20_Ohm")?.GetComponent<InterchangeableResistor>();
            var res10 = GameObject.Find("Resistor_10_Ohm")?.GetComponent<InterchangeableResistor>();

            station.PickUpResistor(resOrig, null);
            station.PlaceHeldResistor(station.ParkingSlot);
            station.HolderSlots[0].RemoveResistor();
            station.PickUpResistor(res10, null);
            station.PlaceHeldResistor(station.MainCircuitSlot);
            engine.EvaluateCircuit();

            var titleTmp = liveGraph.transform.Find("Title")?.GetComponent<TMPro.TMP_Text>();
            if (liveGraph.PointCount != 0 || tableDisplay.RowCount != 3 || titleTmp == null || !titleTmp.text.Contains("10"))
            {
                Debug.LogError($"FAIL [TEST 7]: Graph={liveGraph.PointCount}, Table={tableDisplay.RowCount}, Title='{titleTmp?.text}'");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 7]: Changing resistor to 10 Ω cleared graph, updated title to '{titleTmp.text}', and preserved 3 table rows.");
            }

            // Restore clean initial state (5.0V, original 20Ω resistor, switch OFF, wires in tray)
            liveGraph.ClearGraph();
            battery.SetVoltage(5.0f);
            station.MainCircuitSlot.RemoveResistor();
            station.HolderSlots[0].TryPlace(res10);
            station.ParkingSlot.RemoveResistor();
            station.MainCircuitSlot.TryPlace(resOrig);
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, false);
            WireTrayRestorer.RestoreWireTray();
            engine.EvaluateCircuit();

            EditorUtility.SetDirty(battery);
            EditorUtility.SetDirty(ammeter);
            EditorUtility.SetDirty(voltmeter);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("==========================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL AMMETER & VOLTMETER CONTROL TESTS PASSED! (0 Failures) ===");
            }
            else
            {
                Debug.LogError($"=== VERIFICATION FAILED WITH {failures} FAILURES! ===");
            }
            Debug.Log("==========================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
    }
}
