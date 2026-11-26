using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Education;
using FinalOhmsLaw.Instruments;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.XR.Editor
{
    public static class Phase4BVerifier
    {
        public static void RunPhase4BVerification()
        {
            Debug.Log("=================================================");
            Debug.Log("=== PHASE 4B EXPERIMENT & MEASUREMENT VERIFICATION ===");
            Debug.Log("=================================================");

            string scenePath = "Assets/Scenes/OhmLab.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("FATAL: Failed to open scene at " + scenePath);
                EditorApplication.Exit(1);
                return;
            }

            int failures = 0;

            // 1. Initialize Electrical Engine and Components
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine == null)
            {
                Debug.LogError("FAIL: ElectricalCircuitEngine not found!");
                EditorApplication.Exit(1);
                return;
            }
            engine.InitializeEngine();
            Debug.Log("PASS [1]: ElectricalCircuitEngine found and initialized.");

            var battery = UnityEngine.Object.FindFirstObjectByType<BatteryComponent>();
            var batteryBay = UnityEngine.Object.FindFirstObjectByType<ComponentPlacementSocket>();
            var knifeSwitch = UnityEngine.Object.FindFirstObjectByType<SwitchLever>();
            var fixedResistor = UnityEngine.Object.FindFirstObjectByType<FixedResistorComponent>();
            var rheostat = UnityEngine.Object.FindFirstObjectByType<RheostatKnob>();
            if (rheostat != null) rheostat.SetupInteractable();

            var liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
            var deskButton = UnityEngine.Object.FindFirstObjectByType<RecordButtonDesk>();

            var expMgr = UnityEngine.Object.FindFirstObjectByType<ExperimentManager>();
            if (expMgr == null)
            {
                var expMgrObj = new GameObject("ExperimentManager");
                expMgr = expMgrObj.AddComponent<ExperimentManager>();
            }
            expMgr.Initialize();

            var wires = UnityEngine.Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Array.Sort(wires, (a, b) => string.CompareOrdinal(a.name, b.name));

            DigitalMeterDisplay ammeter = null;
            DigitalMeterDisplay voltmeter = null;
            var meters = UnityEngine.Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) ammeter = m;
                if (m.Type == MeterType.Voltmeter) voltmeter = m;
            }

            // Helper: Disconnect all wires
            Action disconnectAll = () => {
                foreach (var w in wires)
                {
                    if (w.PlugA != null && w.PlugA.IsConnected) w.PlugA.DetachFromSocket();
                    if (w.PlugB != null && w.PlugB.IsConnected) w.PlugB.DetachFromSocket();
                }
                engine.EvaluateCircuit();
            };

            // Helper: Connect full circuit
            Action connectFullCircuit = () => {
                disconnectAll();
                if (batteryBay != null && battery != null) batteryBay.PlaceComponent(battery.gameObject);
                if (wires.Length >= 7)
                {
                    // Wire 1 Red: Battery (+) -> Switch In
                    wires[0].PlugA.SnapToSocket(battery.PositiveTerminal, force: true);
                    wires[0].PlugB.SnapToSocket(knifeSwitch.TerminalIn, force: true);

                    // Wire 2 Orange: Switch Out -> Fixed Resistor A
                    wires[1].PlugA.SnapToSocket(knifeSwitch.TerminalOut, force: true);
                    wires[1].PlugB.SnapToSocket(fixedResistor.TerminalA, force: true);

                    // Wire 3 Green: Fixed Resistor B -> Rheostat In
                    wires[2].PlugA.SnapToSocket(fixedResistor.TerminalB, force: true);
                    wires[2].PlugB.SnapToSocket(rheostat.TerminalIn, force: true);

                    // Wire 4 Blue: Rheostat Out -> Ammeter (+)
                    wires[3].PlugA.SnapToSocket(rheostat.TerminalOut, force: true);
                    wires[3].PlugB.SnapToSocket(ammeter.PositiveTerminal, force: true);

                    // Wire 5 Black: Ammeter (-) -> Battery (-)
                    wires[4].PlugA.SnapToSocket(ammeter.NegativeTerminal, force: true);
                    wires[4].PlugB.SnapToSocket(battery.NegativeTerminal, force: true);

                    // Wire 6 Purple: Voltmeter (+) -> Fixed Resistor A2
                    wires[5].PlugA.SnapToSocket(voltmeter.PositiveTerminal, force: true);
                    wires[5].PlugB.SnapToSocket(fixedResistor.TerminalA2, force: true);

                    // Wire 7 Cyan: Voltmeter (-) -> Fixed Resistor B
                    wires[6].PlugA.SnapToSocket(voltmeter.NegativeTerminal, force: true);
                    wires[6].PlugB.SnapToSocket(fixedResistor.TerminalB, force: true);
                }
                engine.EvaluateCircuit();
            };

            // TEST 1: Invalid / Open Circuit Cannot Record Measurements
            disconnectAll();
            liveGraph.ClearGraph();
            bool recInvalid = liveGraph.TryRecordCurrentMeasurement();
            if (recInvalid || liveGraph.PointCount != 0)
            {
                Debug.LogError("FAIL: Disconnected circuit must NOT record any measurements!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 1]: Disconnected circuit successfully rejected measurement recording.");
            }

            // TEST 2: Open Switch Produces No Valid Measurement
            connectFullCircuit();
            knifeSwitch.SetSwitchState(false);
            engine.EvaluateCircuit();
            bool recSwitchOff = liveGraph.TryRecordCurrentMeasurement();
            if (recSwitchOff || liveGraph.PointCount != 0)
            {
                Debug.LogError("FAIL: Open switch must NOT allow measurement recording!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 2]: Open knife switch successfully prevented measurement recording.");
            }

            // TEST 3: Incomplete Circuit (Battery Removed) Cannot Record Measurements
            knifeSwitch.SetSwitchState(true);
            batteryBay.RemoveComponent();
            battery.SetInstalledState(false);
            engine.EvaluateCircuit();
            bool recNoBat = liveGraph.TryRecordCurrentMeasurement();
            if (recNoBat || liveGraph.PointCount != 0)
            {
                Debug.LogError("FAIL: Missing battery must NOT allow measurement recording!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 3]: Removed battery successfully prevented measurement recording.");
            }

            // TEST 4: Complete Circuit Produces Valid Readings
            batteryBay.PlaceComponent(battery.gameObject);
            battery.SetInstalledState(true);
            knifeSwitch.SetSwitchState(true);
            rheostat.SetResistance(20f); // Total R = 20 + 20 = 40 Ω, I = 125 mA
            engine.EvaluateCircuit();

            // Set timestamp far back to bypass debounce in batch test
            var propTime = typeof(LiveGraphDisplay).GetField("_lastRecordTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propTime != null) propTime.SetValue(liveGraph, -100f);

            bool recValid = liveGraph.TryRecordCurrentMeasurement();
            if (!recValid || liveGraph.PointCount != 1)
            {
                Debug.LogError($"FAIL: Complete circuit failed to record reading! Success={recValid}, Count={liveGraph.PointCount}");
                failures++;
            }
            else
            {
                var pt = liveGraph.RecordedMeasurements[0];
                Debug.Log($"PASS [TEST 4]: Valid reading #1 recorded: Rheostat={pt.variableResistance}Ω, Current={pt.currentMilliamps}mA, Voltage={pt.voltage}V");
                if (Mathf.Abs(pt.currentMilliamps - 125.0f) > 0.5f)
                {
                    Debug.LogError($"FAIL: Expected 125.0mA, recorded {pt.currentMilliamps}mA");
                    failures++;
                }
            }

            // TEST 5: Rheostat Adjustment Changes Recorded Current
            // Point 2: Rheostat = 10 Ω (Total = 30 Ω -> 166.67 mA)
            rheostat.SetResistance(10f);
            engine.EvaluateCircuit();
            if (propTime != null) propTime.SetValue(liveGraph, -100f);
            bool recPoint2 = liveGraph.TryRecordCurrentMeasurement();

            // Point 3: Rheostat = 60 Ω (Total = 80 Ω -> 62.50 mA)
            rheostat.SetResistance(60f);
            engine.EvaluateCircuit();
            if (propTime != null) propTime.SetValue(liveGraph, -100f);
            bool recPoint3 = liveGraph.TryRecordCurrentMeasurement();

            if (!recPoint2 || !recPoint3 || liveGraph.PointCount != 3)
            {
                Debug.LogError($"FAIL: Rheostat variation recording failed! Count={liveGraph.PointCount}");
                failures++;
            }
            else
            {
                var m2 = liveGraph.RecordedMeasurements[1];
                var m3 = liveGraph.RecordedMeasurements[2];
                Debug.Log($"PASS [TEST 5a]: Point #2 at 10Ω recorded: I={m2.currentMilliamps:F2}mA, V={m2.voltage:F2}V");
                Debug.Log($"PASS [TEST 5b]: Point #3 at 60Ω recorded: I={m3.currentMilliamps:F2}mA, V={m3.voltage:F2}V");
                if (Mathf.Abs(m2.currentMilliamps - 166.67f) > 1.0f || Mathf.Abs(m3.currentMilliamps - 62.50f) > 1.0f)
                {
                    Debug.LogError("FAIL: Recorded current does not match theoretical Ohm's Law values!");
                    failures++;
                }
            }

            // TEST 6: Recorded Measurements Appear in Table
            var tableDisplay = expMgr != null ? expMgr.MeasurementTable : null;
            if (tableDisplay == null) tableDisplay = UnityEngine.Object.FindFirstObjectByType<MeasurementTableDisplay>();
            if (tableDisplay == null)
            {
                Debug.LogError("FAIL: MeasurementTableDisplay component not found!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 6]: MeasurementTableDisplay found. RowCount={tableDisplay.RowCount}");
                if (tableDisplay.RowCount != 3)
                {
                    Debug.LogError($"FAIL: Table expected 3 rows, has {tableDisplay.RowCount}");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [TEST 6b]: Table display rows match recorded measurements.");
                }
            }

            // TEST 7: Graph Plots Actual Recorded Measurements
            var pointsContainer = liveGraph.transform.Find("PlotArea/PointsContainer");
            if (pointsContainer == null)
            {
                pointsContainer = GameObject.Find("PointsContainer")?.transform;
            }
            if (pointsContainer != null)
            {
                int markerCount = pointsContainer.childCount;
                Debug.Log($"PASS [TEST 7]: Graph marker container has {markerCount} data point markers.");
                if (markerCount != 3)
                {
                    Debug.LogError($"FAIL: Expected 3 graph markers, found {markerCount}");
                    failures++;
                }
            }
            else
            {
                Debug.LogWarning("WARN: PointsContainer not found by path.");
            }

            // TEST 8: Clear Measurements Removes Recorded Entries and Graph Points
            liveGraph.ClearGraph();
            if (liveGraph.PointCount != 0 || (tableDisplay != null && tableDisplay.RowCount != 0))
            {
                Debug.LogError("FAIL: ClearGraph did not clear all recorded measurements and table rows!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 8]: Clear Measurements successfully emptied table rows and graph points.");
            }

            // TEST 9: Three Valid Readings Enable Experiment Completion
            // Progressively record 1, 2, 3 readings and verify completion status
            rheostat.SetResistance(20f);
            engine.EvaluateCircuit();
            if (propTime != null) propTime.SetValue(liveGraph, -100f);
            liveGraph.TryRecordCurrentMeasurement();
            if (expMgr != null && expMgr.IsExperimentComplete)
            {
                Debug.LogError("FAIL: Experiment should NOT be complete with only 1 reading!");
                failures++;
            }

            rheostat.SetResistance(40f);
            engine.EvaluateCircuit();
            if (propTime != null) propTime.SetValue(liveGraph, -100f);
            liveGraph.TryRecordCurrentMeasurement();
            if (expMgr != null && expMgr.IsExperimentComplete)
            {
                Debug.LogError("FAIL: Experiment should NOT be complete with only 2 readings!");
                failures++;
            }

            rheostat.SetResistance(80f);
            engine.EvaluateCircuit();
            if (propTime != null) propTime.SetValue(liveGraph, -100f);
            liveGraph.TryRecordCurrentMeasurement();
            if (expMgr != null && !expMgr.IsExperimentComplete)
            {
                Debug.LogError("FAIL: Experiment MUST be marked complete with 3 valid readings!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 9]: Experiment Completion successfully verified: 3 readings recorded, IsComplete=True.");
            }

            // TEST 10: Existing Rheostat Interaction Remains Functional
            if (rheostat.SimpleInteractable == null)
            {
                Debug.LogError("FAIL: RheostatKnob must retain XRSimpleInteractable!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 10a]: RheostatKnob retains XRSimpleInteractable.");
            }

            if (!rheostat.KnobRigidbody.isKinematic)
            {
                Debug.LogError("FAIL: Rheostat knob Rigidbody must be kinematic!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST 10b]: Rheostat knob Rigidbody is kinematic and constrained.");
            }

            Debug.Log("=================================================");
            Debug.Log($"=== PHASE 4B VERIFICATION COMPLETED: Total Failures = {failures} ===");
            Debug.Log("=================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
    }
}
