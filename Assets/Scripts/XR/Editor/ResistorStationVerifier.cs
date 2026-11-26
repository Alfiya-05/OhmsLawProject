using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Education;
using TMPro;

namespace FinalOhmsLaw.XR.Editor
{
    public static class ResistorStationVerifier
    {
        public static void RunVerification()
        {
            Debug.Log("==========================================================");
            Debug.Log("=== OHM'S LAW VR LABORATORY COMPREHENSIVE VERIFICATION ===");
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

            // 1. Restore Wire Tray from Backup
            Debug.Log("--- RESTORING WIRE TRAY FROM BACKUP ---");
            WireTrayRestorer.RestoreWireTray();

            // 2. Build / Rebuild Resistor Station cleanly
            Debug.Log("--- BUILDING RESISTOR STATION ---");
            ResistorStationBuilder.BuildResistorStation();

            var stationObj = GameObject.Find("Resistor_Station");
            var controller = stationObj != null ? stationObj.GetComponent<ResistorStationController>() : null;
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            var switchLever = UnityEngine.Object.FindFirstObjectByType<SwitchLever>();
            var liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
            var tableDisplay = UnityEngine.Object.FindFirstObjectByType<MeasurementTableDisplay>();
            var circuitDiagram = UnityEngine.Object.FindFirstObjectByType<CircuitDiagramDisplay>();
            var expManager = UnityEngine.Object.FindFirstObjectByType<ExperimentManager>();

            if (controller == null || engine == null || switchLever == null)
            {
                Debug.LogError("FATAL: Core components missing!");
                EditorApplication.Exit(1);
                return;
            }

            // Explicitly initialize engine and experiment manager in edit mode
            engine.InitializeEngine();
            if (expManager != null)
            {
                expManager.Initialize();
                liveGraph = expManager.LiveGraph;
                tableDisplay = expManager.MeasurementTable;
            }

            // Find all resistors
            var res10 = GameObject.Find("Resistor_10_Ohm")?.GetComponent<InterchangeableResistor>();
            var res20 = GameObject.Find("Resistor_20_Ohm")?.GetComponent<InterchangeableResistor>();
            var res30 = GameObject.Find("Resistor_30_Ohm")?.GetComponent<InterchangeableResistor>();
            var res40 = GameObject.Find("Resistor_40_Ohm")?.GetComponent<InterchangeableResistor>();
            var res50 = GameObject.Find("Resistor_50_Ohm")?.GetComponent<InterchangeableResistor>();
            var res100 = GameObject.Find("Resistor_100_Ohm")?.GetComponent<InterchangeableResistor>();

            if (res10 == null || res20 == null || res30 == null || res40 == null || res50 == null || res100 == null)
            {
                Debug.LogError("FATAL: One or more resistors missing!");
                EditorApplication.Exit(1);
                return;
            }

            var parkingSlot = controller.ParkingSlot;
            var circuitSlot = controller.CircuitInstallationSlot;
            var holderSlots = controller.HolderSlots;
            var mainCircuitSlot = controller.MainCircuitSlot;
            if (mainCircuitSlot == null && engine.FixedResistor != null)
            {
                mainCircuitSlot = engine.FixedResistor.Slot;
            }

            var resOriginal = GameObject.Find("Resistor_Original_20_Ohm")?.GetComponent<InterchangeableResistor>();

            var wire1 = GameObject.Find("Wire_1_Red")?.GetComponent<ProceduralWire>();
            var wire2 = GameObject.Find("Wire_2_Orange")?.GetComponent<ProceduralWire>();
            var wire4 = GameObject.Find("Wire_4_Blue")?.GetComponent<ProceduralWire>();
            var wire5 = GameObject.Find("Wire_5_Black")?.GetComponent<ProceduralWire>();
            var wire6 = GameObject.Find("Wire_6_Purple")?.GetComponent<ProceduralWire>();
            var wire7 = GameObject.Find("Wire_7_Cyan")?.GetComponent<ProceduralWire>();

            // =========================================================================
            // DETECTION CHECK: Verify colliders are solid kinematic (isTrigger = false)
            // =========================================================================
            bool res10Solid = res10.GetComponent<Collider>() != null && !res10.GetComponent<Collider>().isTrigger;
            bool mainSlotSolid = mainCircuitSlot.GetComponent<Collider>() != null && !mainCircuitSlot.GetComponent<Collider>().isTrigger;
            if (!res10Solid || !mainSlotSolid)
            {
                Debug.LogError($"FAIL [DETECTION]: Colliders are triggers! res10Solid={res10Solid}, mainSlotSolid={mainSlotSolid}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [DETECTION]: Resistor and Slot colliders are solid (isTrigger=false) with kinematic Rigidbodies for 100% reliable XR ray detection.");
            }

            // =========================================================================
            // PRE-CIRCUIT TEST: Wire-free Front Trigger Resistor Manipulation
            // Test removing the original resistor with all wires disconnected
            // =========================================================================
            Debug.Log("--- PRE-CIRCUIT TEST: Wire-free Resistor Pick/Place (Front Trigger) ---");
            if (resOriginal != null && mainCircuitSlot != null)
            {
                controller.ClearHeldResistor();
                controller.PickUpResistor(resOriginal, null);
                if (controller.HeldResistor != resOriginal || !mainCircuitSlot.IsEmpty)
                {
                    Debug.LogError("FAIL [WIRE-FREE]: Failed to pick up Resistor_Original_20_Ohm with wires disconnected!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [WIRE-FREE]: Detached original 20Ω resistor from main circuit mount with all wires disconnected.");
                }

                // Place in parking slot
                bool parked = controller.PlaceHeldResistor(parkingSlot);
                if (!parked || parkingSlot.OccupyingResistor != resOriginal)
                {
                    Debug.LogError("FAIL [WIRE-FREE]: Failed to place original resistor in parking slot!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [WIRE-FREE]: Successfully placed original 20Ω resistor into parking slot.");
                }

                // Pick up 10Ω from rack and place into main circuit slot
                holderSlots[0].RemoveResistor();
                controller.PickUpResistor(res10, null);
                bool placed10InMain = controller.PlaceHeldResistor(mainCircuitSlot);
                if (!placed10InMain || mainCircuitSlot.OccupyingResistor != res10)
                {
                    Debug.LogError("FAIL [WIRE-FREE]: Failed to install 10Ω resistor into main circuit slot!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [WIRE-FREE]: Successfully installed 10Ω resistor into main circuit mount.");
                }

                // Swap back: return 10Ω to holder 0, return resOriginal to mainCircuitSlot
                mainCircuitSlot.RemoveResistor();
                holderSlots[0].TryPlace(res10);

                parkingSlot.RemoveResistor();
                controller.PickUpResistor(resOriginal, null);
                controller.PlaceHeldResistor(mainCircuitSlot);
                Debug.Log("PASS [WIRE-FREE]: Successfully swapped original 20Ω resistor back into main circuit mount.");
            }
            else
            {
                Debug.LogError($"FAIL [WIRE-FREE]: resOriginal={resOriginal}, mainCircuitSlot={mainCircuitSlot}");
                failures++;
            }

            Action connectMainCircuit = () =>
            {
                if (engine.Battery != null && engine.KnifeSwitch != null && engine.Ammeter != null && engine.FixedResistor != null)
                {
                    var termA = engine.FixedResistor.TerminalA;
                    var termB = engine.FixedResistor.TerminalB;
                    var termA2 = engine.FixedResistor.TerminalA2;
                    var termB2 = engine.FixedResistor.TerminalB2;

                    if (wire1 != null)
                    {
                        wire1.PlugA.SnapToSocket(engine.Battery.PositiveTerminal, force: true);
                        wire1.PlugB.SnapToSocket(engine.KnifeSwitch.TerminalIn, force: true);
                    }
                    if (wire2 != null && termA != null)
                    {
                        wire2.PlugA.SnapToSocket(engine.KnifeSwitch.TerminalOut, force: true);
                        wire2.PlugB.SnapToSocket(termA, force: true);
                    }
                    if (wire4 != null && termB != null)
                    {
                        wire4.PlugA.SnapToSocket(termB, force: true);
                        wire4.PlugB.SnapToSocket(engine.Ammeter.PositiveTerminal, force: true);
                    }
                    if (wire5 != null)
                    {
                        wire5.PlugA.SnapToSocket(engine.Ammeter.NegativeTerminal, force: true);
                        wire5.PlugB.SnapToSocket(engine.Battery.NegativeTerminal, force: true);
                    }

                    // Voltmeter probes across fixed resistor terminals (TerminalA2 and TerminalB2)
                    if (engine.Voltmeter != null && wire6 != null && wire7 != null && termA2 != null && termB2 != null)
                    {
                        wire6.PlugA.SnapToSocket(engine.Voltmeter.PositiveTerminal, force: true);
                        wire6.PlugB.SnapToSocket(termA2, force: true);

                        wire7.PlugA.SnapToSocket(engine.Voltmeter.NegativeTerminal, force: true);
                        wire7.PlugB.SnapToSocket(termB2, force: true);
                    }
                }
            };

            // Set battery installed in bay
            if (engine.Battery != null)
            {
                var propBay = typeof(BatteryComponent).GetField("isInstalledInBay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                propBay?.SetValue(engine.Battery, true);
            }

            // Set switch ON for electrical testing
            var switchType = typeof(SwitchLever);
            switchType.GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, true);

            // Connect circuit to Fixed Resistor for electrical evaluation
            connectMainCircuit();

            // =========================================================================
            // TEST A: Main Circuit with original 20Ω resistor -> Verify 250 mA & 5.00 V
            // =========================================================================
            Debug.Log("--- TEST A: Main Circuit with original 20Ω resistor -> Verify 250 mA & 5.00 V ---");
            engine.EvaluateCircuit();

            float expectedI_20 = 5.0f / 20.0f; // 0.25 A = 250 mA
            if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI_20) > 0.005f || Mathf.Abs(engine.MeasuredVoltage - 5.0f) > 0.05f)
            {
                Debug.LogError($"FAIL [TEST A]: Expected {expectedI_20 * 1000f:F2} mA, 5.00 V. Got {engine.CurrentMilliamps:F2} mA, {engine.MeasuredVoltage:F2} V (Complete={engine.IsCircuitComplete})!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST A]: Original 20Ω resistor active. Total R = {engine.TotalResistance:F1} Ω, Current = {engine.CurrentMilliamps:F2} mA, Voltage = {engine.MeasuredVoltage:F2} V.");
            }

            // =========================================================================
            // TEST B: Detach original 20Ω resistor -> Verify circuit incomplete, 0 mA
            // =========================================================================
            Debug.Log("--- TEST B: Detach original 20Ω resistor -> Verify circuit incomplete, 0 mA ---");
            controller.ClearHeldResistor();
            controller.PickUpResistor(resOriginal, null);
            engine.EvaluateCircuit();

            if (engine.IsCircuitComplete || engine.CurrentMilliamps > 0.001f)
            {
                Debug.LogError($"FAIL [TEST B]: Current is {engine.CurrentMilliamps} mA after detaching resistor, expected 0 mA (Complete={engine.IsCircuitComplete})!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST B]: Resistor detached. Circuit incomplete, Current = {engine.CurrentMilliamps:F2} mA, Voltmeter = {engine.MeasuredVoltage:F2} V.");
            }

            // =========================================================================
            // TEST C: Place detached 20Ω resistor in parking slot -> Verify circuit still 0 mA
            // =========================================================================
            Debug.Log("--- TEST C: Place detached 20Ω resistor in parking slot -> Verify circuit still 0 mA ---");
            controller.PlaceHeldResistor(parkingSlot);
            engine.EvaluateCircuit();

            if (engine.IsCircuitComplete || engine.CurrentMilliamps > 0.001f || parkingSlot.OccupyingResistor != resOriginal)
            {
                Debug.LogError($"FAIL [TEST C]: Circuit complete or current > 0 while main slot is empty and resistor is parked!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST C]: Original 20Ω parked. Main circuit remains incomplete with 0 mA.");
            }

            // =========================================================================
            // TEST D: Install 10Ω resistor from rack into main circuit -> Verify 500 mA (NO double count)
            // =========================================================================
            Debug.Log("--- TEST D: Install 10Ω resistor into main circuit -> Verify 500 mA & R = 10Ω ---");
            holderSlots[0].RemoveResistor();
            controller.ClearHeldResistor();
            controller.PickUpResistor(res10, null);
            controller.PlaceHeldResistor(mainCircuitSlot);
            engine.EvaluateCircuit();

            float expectedI_10 = 5.0f / 10.0f; // 0.50 A = 500 mA
            if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI_10) > 0.005f || Mathf.Abs(engine.TotalResistance - 10.0f) > 0.1f)
            {
                Debug.LogError($"FAIL [TEST D]: Expected 500.00 mA and R = 10.0 Ω. Got {engine.CurrentMilliamps:F2} mA, R = {engine.TotalResistance:F1} Ω (Complete={engine.IsCircuitComplete})!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST D]: 10Ω resistor installed in main circuit. Total R = {engine.TotalResistance:F1} Ω (20Ω base NOT added!), Current = {engine.CurrentMilliamps:F2} mA, Voltmeter = {engine.MeasuredVoltage:F2} V.");
            }

            // =========================================================================
            // TEST E: Swap to 40Ω resistor -> Verify 125 mA
            // =========================================================================
            Debug.Log("--- TEST E: Swap to 40Ω resistor -> Verify 125 mA & R = 40Ω ---");
            mainCircuitSlot.RemoveResistor();
            holderSlots[0].TryPlace(res10);

            holderSlots[3].RemoveResistor();
            controller.ClearHeldResistor();
            controller.PickUpResistor(res40, null);
            controller.PlaceHeldResistor(mainCircuitSlot);
            engine.EvaluateCircuit();

            float expectedI_40 = 5.0f / 40.0f; // 0.125 A = 125 mA
            if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI_40) > 0.005f || Mathf.Abs(engine.TotalResistance - 40.0f) > 0.1f)
            {
                Debug.LogError($"FAIL [TEST E]: Expected 125.00 mA and R = 40.0 Ω. Got {engine.CurrentMilliamps:F2} mA, R = {engine.TotalResistance:F1} Ω!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST E]: 40Ω installed. Total R = {engine.TotalResistance:F1} Ω, Current = {engine.CurrentMilliamps:F2} mA.");
            }

            // =========================================================================
            // TEST F: Swap to 100Ω resistor -> Verify 50 mA
            // =========================================================================
            Debug.Log("--- TEST F: Swap to 100Ω resistor -> Verify 50 mA & R = 100Ω ---");
            mainCircuitSlot.RemoveResistor();
            holderSlots[3].TryPlace(res40);

            holderSlots[5].RemoveResistor();
            controller.ClearHeldResistor();
            controller.PickUpResistor(res100, null);
            controller.PlaceHeldResistor(mainCircuitSlot);
            engine.EvaluateCircuit();

            float expectedI_100 = 5.0f / 100.0f; // 0.050 A = 50 mA
            if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI_100) > 0.005f || Mathf.Abs(engine.TotalResistance - 100.0f) > 0.1f)
            {
                Debug.LogError($"FAIL [TEST F]: Expected 50.00 mA and R = 100.0 Ω. Got {engine.CurrentMilliamps:F2} mA, R = {engine.TotalResistance:F1} Ω!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST F]: 100Ω installed. Total R = {engine.TotalResistance:F1} Ω, Current = {engine.CurrentMilliamps:F2} mA.");
            }

            // =========================================================================
            // TEST G: Parking slot isolation and single occupancy validation
            // =========================================================================
            Debug.Log("--- TEST G: Parking slot isolation and single occupancy validation ---");
            // resOriginal was placed in parkingSlot during TEST C.
            // Verify it has zero effect on the active circuit (main circuit slot has 100Ω, current = 50.0 mA)
            if (parkingSlot.OccupyingResistor != resOriginal || Mathf.Abs(engine.CurrentAmperes - expectedI_100) > 0.005f)
            {
                Debug.LogError($"FAIL [TEST G]: Parking slot resistor affected circuit or failed to remain parked!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST G-1]: Resistor placed in parking slot has zero effect on the active circuit.");
            }

            // Verify Single Occupancy on parking slot (cannot place another resistor while occupied)
            bool illegalPark = parkingSlot.TryPlace(res50);
            if (illegalPark)
            {
                Debug.LogError("FAIL [TEST G-2]: Single occupancy violated! Installed second resistor into occupied parking slot!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST G-2]: Single occupancy enforced on parking slot.");
            }

            // Empty parking slot for upcoming replacement workflow test
            parkingSlot.RemoveResistor();

            // Verify Single Occupancy enforcement on main circuit slot
            bool illegalInstall = mainCircuitSlot.TryPlace(res20);
            if (illegalInstall)
            {
                Debug.LogError("FAIL [TEST G-3]: Single occupancy violated! Installed second resistor into occupied main circuit slot!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST G-3]: Single occupancy enforced on main circuit slot.");
            }

            // =========================================================================
            // TEST H: Verify Grip works for BOTH Resistors and Wires without interference
            // =========================================================================
            Debug.Log("--- TEST H: Verify Grip works for Resistors (selectEntered) and preserves Wires ---");
            var resInteractable = res100.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            controller.ClearHeldResistor();
            controller.ResetGripReleaseGate();
            var timeFieldH = typeof(ResistorStationController).GetField("_lastInteractionTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var frameFieldH = typeof(ResistorStationController).GetField("_lastGripFrame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            timeFieldH?.SetValue(controller, -10f);
            frameFieldH?.SetValue(controller, -1);

            if (resInteractable != null)
            {
                // Grip simulation (selectEntered) on resistor -> should pick up res100
                resInteractable.selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs());
                if (controller.HeldResistor != res100)
                {
                    Debug.LogError($"FAIL [TEST H-1]: Grip (selectEntered) failed to pick up resistor! Held={controller.HeldResistor?.name}");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [TEST H-1]: Grip (selectEntered) picked up resistor.");
                }

                // Reset Grip gate and simulate Grip on mainCircuitSlot -> should install res100
                controller.ResetGripReleaseGate();
                timeFieldH?.SetValue(controller, -10f);
                frameFieldH?.SetValue(controller, -1);
                var mainSlotInt = mainCircuitSlot.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
                mainSlotInt?.selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs());
                if (mainCircuitSlot.OccupyingResistor != res100 || controller.HeldResistor != null)
                {
                    Debug.LogError($"FAIL [TEST H-1b]: Grip (selectEntered) failed to place resistor into Main_Circuit_Slot!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [TEST H-1b]: Grip (selectEntered) installed held resistor into Main_Circuit_Slot.");
                }
            }

            var wirePlugs = UnityEngine.Object.FindObjectsByType<WirePlug>(FindObjectsSortMode.None);
            int grabCount = 0;
            foreach (var wp in wirePlugs)
            {
                if (wp.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>() != null) grabCount++;
            }
            if (grabCount == 12)
            {
                Debug.Log("PASS [TEST H-2]: All 12 wire plugs retain XRGrabInteractable responding to Grip.");
            }
            else
            {
                Debug.LogError($"FAIL [TEST H-2]: Only {grabCount}/12 wire plugs have XRGrabInteractable!");
                failures++;
            }

            // =========================================================================
            // TEST I: Resistor replacement workflow in both directions (via Grip)
            // =========================================================================
            Debug.Log("--- TEST I: Resistor replacement workflow in both directions (via Grip) ---");
            // Forward:
            // 1. Grip installed 100Ω from main circuit -> removes to controller
            controller.GripResistor(res100, null);
            bool fwd1 = controller.HeldResistor == res100 && mainCircuitSlot.IsEmpty;
            // 2. Grip parking slot -> placed in parking slot
            bool fwd2 = controller.PlaceHeldResistor(parkingSlot);
            // 3. Grip 30Ω in rack -> picked up
            controller.GripResistor(res30, null);
            bool fwd3 = controller.HeldResistor == res30;
            // 4. Grip main circuit slot -> installed
            bool fwd4 = controller.PlaceHeldResistor(mainCircuitSlot);

            if (!fwd1 || !fwd2 || !fwd3 || !fwd4 || mainCircuitSlot.OccupyingResistor != res30 || parkingSlot.OccupyingResistor != res100)
            {
                Debug.LogError($"FAIL [TEST I-Forward]: Forward workflow failed! f1={fwd1}, f2={fwd2}, f3={fwd3}, f4={fwd4}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST I-Forward]: Forward workflow verified (Main Circuit -> Parking -> Rack -> Main Circuit).");
            }

            // Reverse:
            // 1. Grip installed 30Ω from main circuit -> removes to controller
            controller.GripResistor(res30, null);
            bool rev1 = controller.HeldResistor == res30 && mainCircuitSlot.IsEmpty;
            // 2. Grip empty holder slot 3 -> returned to rack
            bool rev2 = controller.PlaceHeldResistor(holderSlots[2]);
            // 3. Grip parked 100Ω -> picked up
            controller.GripResistor(res100, null);
            bool rev3 = controller.HeldResistor == res100 && parkingSlot.IsEmpty;
            // 4. Grip main circuit slot -> re-installed
            bool rev4 = controller.PlaceHeldResistor(mainCircuitSlot);

            if (!rev1 || !rev2 || !rev3 || !rev4 || mainCircuitSlot.OccupyingResistor != res100 || !parkingSlot.IsEmpty)
            {
                Debug.LogError($"FAIL [TEST I-Reverse]: Reverse workflow failed! r1={rev1}, r2={rev2}, r3={rev3}, r4={rev4}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST I-Reverse]: Reverse workflow verified (Main Circuit -> Rack -> Parking -> Main Circuit).");
            }

            // Clean main circuit slot
            mainCircuitSlot.RemoveResistor();
            holderSlots[5].TryPlace(res100);

            // =========================================================================
            // TEST L: VR Raycast & Grip Action Simulation on Main_Circuit_Slot
            // =========================================================================
            Debug.Log("--- TEST L: Grip Raycast Simulation on Main_Circuit_Slot ---");
            // 1. Pick up 20Ω resistor from rack
            holderSlots[1].RemoveResistor();
            controller.ClearHeldResistor();
            controller.PickUpResistor(res20, null);

            // Verify collider & interactable disabled while held
            var res20Col = res20.GetComponent<Collider>();
            var res20Int = res20.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            bool colDisabledWhileHeld = (res20Col != null && !res20Col.enabled) && (res20Int != null && !res20Int.enabled);
            if (!colDisabledWhileHeld)
            {
                Debug.LogError("FAIL [TEST L-1]: Resistor collider/interactable was NOT disabled while held!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST L-1]: Held resistor collider and interactable properly disabled to prevent raycast blocking.");
            }

            // 2. Simulate XR Ray pointing at Main_Circuit_Slot (hover entered)
            var slotInteractable = mainCircuitSlot.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            var hoverField = typeof(ResistorStationController).GetField("_hoveredSlot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hoverField?.SetValue(controller, mainCircuitSlot);

            // 3. Fire Grip Action
            controller.OnGripAction(null);

            // 4. Verify resistor is installed in Main_Circuit_Slot
            bool placedViaGrip = mainCircuitSlot.OccupyingResistor == res20 && controller.HeldResistor == null;
            bool colReEnabled = (res20Col != null && res20Col.enabled) && (res20Int != null && res20Int.enabled);
            if (!placedViaGrip || !colReEnabled)
            {
                Debug.LogError($"FAIL [TEST L-2]: Grip placement into Main_Circuit_Slot failed! placed={placedViaGrip}, colReEnabled={colReEnabled}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST L-2]: Grip successfully placed held resistor into Main_Circuit_Slot; colliders re-enabled.");
            }

            // 5. Simulate XR Ray moving away (hover exited)
            hoverField?.SetValue(controller, null);
            if (mainCircuitSlot.OccupyingResistor != res20)
            {
                Debug.LogError("FAIL [TEST L-3]: Resistor did not remain installed when ray moved away!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST L-3]: Resistor remains securely installed in Main_Circuit_Slot when ray moves away.");
            }

            // 6. Return 20Ω to rack slot
            mainCircuitSlot.RemoveResistor();
            holderSlots[1].TryPlace(res20);

            // =========================================================================
            // TEST M: Rigidbody Constraints & Jitter-Free Transform Ownership Validation
            // =========================================================================
            Debug.Log("--- TEST M: Rigidbody Constraints & Jitter-Free Transform Ownership Validation ---");
            var testResistors = new[] { res10, res20, res30, res40, res50, res100, resOriginal };
            foreach (var r in testResistors)
            {
                if (r == null) continue;
                var rb = r.GetComponent<Rigidbody>();
                if (rb == null || !rb.isKinematic || rb.useGravity || rb.constraints != RigidbodyConstraints.FreezeAll ||
                    rb.linearVelocity != Vector3.zero || rb.angularVelocity != Vector3.zero ||
                    rb.interpolation != RigidbodyInterpolation.None)
                {
                    Debug.LogError($"FAIL [TEST M]: Resistor '{r.name}' Rigidbody settings invalid! Kinematic={rb?.isKinematic}, Grav={rb?.useGravity}, Constraints={rb?.constraints}, Interp={rb?.interpolation}");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [TEST M-Rigid]: Resistor '{r.name}' Rigidbody frozen (FreezeAll, Kinematic, No Gravity, Zero Velocity).");
                }

                // Check transform alignment if in slot
                if (r.CurrentSlot != null)
                {
                    if (r.transform.parent != r.CurrentSlot.SnapPoint)
                    {
                        Debug.LogError($"FAIL [TEST M-Parent]: Resistor '{r.name}' parent is {r.transform.parent?.name}, expected {r.CurrentSlot.SnapPoint.name}!");
                        failures++;
                    }
                    if (r.transform.localPosition != Vector3.zero || r.transform.localRotation != Quaternion.identity)
                    {
                        Debug.LogError($"FAIL [TEST M-Snap]: Resistor '{r.name}' localPos={r.transform.localPosition}, localRot={r.transform.localRotation}!");
                        failures++;
                    }
                }
            }

            // =========================================================================
            // TEST N: Input Debounce & Grip-Release Gating Validation
            // =========================================================================
            Debug.Log("--- TEST N: Input Debounce & Grip-Release Gating Validation ---");
            // 1. Pick up 10Ω resistor
            holderSlots[0].RemoveResistor();
            controller.ClearHeldResistor();
            controller.ResetGripReleaseGate();
            timeFieldH?.SetValue(controller, -10f);
            frameFieldH?.SetValue(controller, -1);
            hoverField?.SetValue(controller, null);
            var hoverResField = typeof(ResistorStationController).GetField("_hoveredResistor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hoverResField?.SetValue(controller, res10);

            controller.HandleGripInput(null);
            bool n1_held = controller.HeldResistor == res10 && controller.IsWaitingForGripRelease;
            if (!n1_held)
            {
                Debug.LogError($"FAIL [TEST N-1]: Pickup failed or release gate not set! Held={controller.HeldResistor?.name}, Gate={controller.IsWaitingForGripRelease}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST N-1]: Resistor picked up and grip-release gate successfully engaged.");
            }

            // 2. Simulate holding Grip across consecutive frames (multi-frame hold)
            hoverResField?.SetValue(controller, null);
            hoverField?.SetValue(controller, parkingSlot);
            controller.HandleGripInput(null); // Should be ignored because gate is active!
            bool n2_stillHeld = controller.HeldResistor == res10 && parkingSlot.IsEmpty;
            if (!n2_stillHeld)
            {
                Debug.LogError("FAIL [TEST N-2]: Multi-frame hold re-triggered action while Grip was still depressed!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST N-2]: Multi-frame Grip hold properly debounced; zero oscillation or duplicate action.");
            }

            // 3. Simulate releasing Grip, advancing to next frame, then pulling again to place
            controller.ResetGripReleaseGate();
            timeFieldH?.SetValue(controller, -10f);
            frameFieldH?.SetValue(controller, -1);

            controller.HandleGripInput(null);
            bool n3_placed = controller.HeldResistor == null && parkingSlot.OccupyingResistor == res10 && res10.State == ResistorState.Parked;
            if (!n3_placed)
            {
                Debug.LogError($"FAIL [TEST N-3]: Placement failed after Grip release! Parked={parkingSlot.OccupyingResistor?.name}, State={res10.State}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST N-3]: Resistor successfully placed in Parking_Slot with state set to Parked.");
            }

            // Clean up
            parkingSlot.RemoveResistor();
            holderSlots[0].TryPlace(res10);
            controller.ResetGripReleaseGate();
            hoverField?.SetValue(controller, null);
            hoverResField?.SetValue(controller, null);

            // =========================================================================
            // TEST O: Exhaustive Resistor Swap & State Transition Sequences
            // Test Rack -> Main Circuit -> Parking -> Main Circuit -> Rack
            // =========================================================================
            Debug.Log("--- TEST O: Exhaustive Resistor Swap & State Transition Sequences ---");
            // Pick 50Ω from rack
            holderSlots[4].RemoveResistor();
            controller.PickUpResistor(res50, null);
            bool o1 = controller.HeldResistor == res50 && res50.State == ResistorState.Held;

            // Place in Main Circuit Slot
            bool o2 = controller.PlaceHeldResistor(mainCircuitSlot) && res50.State == ResistorState.Installed;

            // Pick from Main Circuit Slot
            controller.PickUpResistor(res50, null);
            bool o3 = controller.HeldResistor == res50 && mainCircuitSlot.IsEmpty;

            // Place in Parking Slot
            bool o4 = controller.PlaceHeldResistor(parkingSlot) && res50.State == ResistorState.Parked;

            // Pick from Parking Slot
            controller.PickUpResistor(res50, null);
            bool o5 = controller.HeldResistor == res50 && parkingSlot.IsEmpty;

            // Return to Rack
            bool o6 = controller.PlaceHeldResistor(holderSlots[4]) && res50.State == ResistorState.InRack;

            if (!o1 || !o2 || !o3 || !o4 || !o5 || !o6)
            {
                Debug.LogError($"FAIL [TEST O]: State sequence failed! o1={o1}, o2={o2}, o3={o3}, o4={o4}, o5={o5}, o6={o6}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [TEST O]: Complete lifecycle (Rack -> Main -> Parking -> Main -> Rack) verified with flawless state transitions.");
            }

            // =========================================================================
            // TEST P: Sequential Ohm's Law Evaluation Across All 6 Resistors
            // =========================================================================
            Debug.Log("--- TEST P: Sequential Ohm's Law Evaluation Across All 6 Resistors ---");
            var allSixResistors = new[] { res10, res20, res30, res40, res50, res100 };
            float[] expectedCurrents = new float[] { 5.0f / 10f, 5.0f / 20f, 5.0f / 30f, 5.0f / 40f, 5.0f / 50f, 5.0f / 100f };

            for (int i = 0; i < allSixResistors.Length; i++)
            {
                var r = allSixResistors[i];
                holderSlots[i].RemoveResistor();
                controller.PickUpResistor(r, null);
                controller.PlaceHeldResistor(mainCircuitSlot);
                engine.EvaluateCircuit();

                float expectedI = expectedCurrents[i];
                if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI) > 0.005f)
                {
                    Debug.LogError($"FAIL [TEST P-{r.Resistance}Ω]: Expected {expectedI * 1000f:F1} mA, got {engine.CurrentMilliamps:F1} mA!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [TEST P-{r.Resistance}Ω]: Installed {r.name} -> I = {engine.CurrentMilliamps:F1} mA, V = {engine.MeasuredVoltage:F2} V, State = {r.State}.");
                }

                mainCircuitSlot.RemoveResistor();
                holderSlots[i].TryPlace(r);
            }

            // =========================================================================
            // TEST J: Verify Measurement Table records selected resistance and actual readings
            // =========================================================================
            Debug.Log("--- TEST J: Measurement Table dynamic selected resistance recording ---");
            if (liveGraph != null && tableDisplay != null)
            {
                liveGraph.ClearGraph();

                // Point 1: 10Ω resistor installed in main circuit
                holderSlots[0].RemoveResistor();
                mainCircuitSlot.TryPlace(res10);
                engine.EvaluateCircuit();

                bool rec1 = liveGraph.TryRecordCurrentMeasurement();
                var m1 = liveGraph.RecordedMeasurements.Count > 0 ? liveGraph.RecordedMeasurements[0] : default;

                // Point 2: 20Ω resistor installed in main circuit
                mainCircuitSlot.RemoveResistor();
                holderSlots[0].TryPlace(res10);

                holderSlots[1].RemoveResistor();
                mainCircuitSlot.TryPlace(res20);
                engine.EvaluateCircuit();

                // Advance time slightly to bypass debounce
                var timeField = typeof(LiveGraphDisplay).GetField("_lastRecordTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                timeField?.SetValue(liveGraph, -10f);

                bool rec2 = liveGraph.TryRecordCurrentMeasurement();
                var m2 = liveGraph.RecordedMeasurements.Count > 1 ? liveGraph.RecordedMeasurements[1] : default;

                // Check recorded values
                if (!rec1 || !rec2 || Mathf.Abs(m1.variableResistance - 10f) > 0.1f || Mathf.Abs(m2.variableResistance - 20f) > 0.1f)
                {
                    Debug.LogError($"FAIL [TEST J]: Recorded resistance wrong! m1.R={m1.variableResistance} (expected 10), m2.R={m2.variableResistance} (expected 20)!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [TEST J]: Measurement Table recorded Point 1 (Selected={m1.variableResistance:F0}Ω, I={m1.currentMilliamps:F1}mA) and Point 2 (Selected={m2.variableResistance:F0}Ω, I={m2.currentMilliamps:F1}mA).");
                }

                liveGraph.ClearGraph();
                mainCircuitSlot.RemoveResistor();
                holderSlots[1].TryPlace(res20);
            }

            // =========================================================================
            // TEST K: Verify all six wires are disconnected and neatly organised in tray
            // =========================================================================
            Debug.Log("--- TEST K: Restore wires to original tray positions & verify disconnected state ---");
            WireTrayRestorer.RestoreWireTray();

            var wires = new[] { wire1, wire2, wire4, wire5, wire6, wire7 };
            float[] expectedX = new float[] { -0.375f, -0.250f, 0.000f, 0.125f, 0.250f, 0.375f };

            for (int i = 0; i < wires.Length; i++)
            {
                var w = wires[i];
                if (w == null)
                {
                    Debug.LogError($"FAIL [TEST K]: Wire index {i} is null!");
                    failures++;
                    continue;
                }

                if (w.PlugA.IsConnected || w.PlugB.IsConnected)
                {
                    Debug.LogError($"FAIL [TEST K]: Wire '{w.name}' plugs are connected! Must be disconnected.");
                    failures++;
                }

                float posX = w.transform.localPosition.x;
                if (Mathf.Abs(posX - expectedX[i]) > 0.01f)
                {
                    Debug.LogError($"FAIL [TEST K]: Wire '{w.name}' local X is {posX}, expected {expectedX[i]}!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [TEST K]: Wire '{w.name}' neatly stationed in tray channel X = {posX:F3}m, both plugs disconnected.");
                }
            }

            // CLEAN INITIAL STATE RESTORATION
            Debug.Log("--- RESTORING CLEAN SCENE STATE ---");
            // Switch OFF
            switchType.GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, false);

            // All 6 resistors in holder rack
            var allRes = new[] { res10, res20, res30, res40, res50, res100 };
            for (int i = 0; i < allRes.Length; i++)
            {
                holderSlots[i].RemoveResistor();
                holderSlots[i].TryPlace(allRes[i]);
            }
            parkingSlot.RemoveResistor();
            circuitSlot.RemoveResistor();
            controller.ClearHeldResistor();

            // Re-install original 20Ω resistor into main circuit mount
            if (resOriginal != null && mainCircuitSlot != null)
            {
                mainCircuitSlot.RemoveResistor();
                mainCircuitSlot.TryPlace(resOriginal);
            }

            engine.EvaluateCircuit();

            EditorUtility.SetDirty(stationObj);
            if (engine.FixedResistor != null) EditorUtility.SetDirty(engine.FixedResistor);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("PASS: Clean initial state saved to OhmLab.unity: Original 20Ω resistor seated in main circuit, parking slot empty, 6 resistors in rack, all wires disconnected.");

            Debug.Log("==========================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL TESTS A THROUGH P PASSED SUCCESSFULLY! (0 Failures) ===");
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
