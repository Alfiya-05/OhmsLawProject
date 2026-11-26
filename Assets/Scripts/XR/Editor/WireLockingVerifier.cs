using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class WireLockingVerifier
    {
        private struct WireTestSpec
        {
            public string WireName;
            public TerminalSocket CorrectA;
            public TerminalSocket CorrectB;
            public TerminalSocket WrongA;
            public TerminalSocket WrongB;
        }

        public static void RunVerification()
        {
            Debug.Log("==========================================================");
            Debug.Log("=== WIRE-LOCKING SYSTEM COMPREHENSIVE VERIFICATION ===");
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
            if (engine == null || switchLever == null)
            {
                Debug.LogError("FATAL: ElectricalCircuitEngine or SwitchLever missing!");
                EditorApplication.Exit(1);
                return;
            }
            engine.InitializeEngine();

            // Resolve all 6 wires
            var wire1 = GameObject.Find("Wire_1_Red")?.GetComponent<ProceduralWire>();
            var wire2 = GameObject.Find("Wire_2_Orange")?.GetComponent<ProceduralWire>();
            var wire4 = GameObject.Find("Wire_4_Blue")?.GetComponent<ProceduralWire>();
            var wire5 = GameObject.Find("Wire_5_Black")?.GetComponent<ProceduralWire>();
            var wire6 = GameObject.Find("Wire_6_Purple")?.GetComponent<ProceduralWire>();
            var wire7 = GameObject.Find("Wire_7_Cyan")?.GetComponent<ProceduralWire>();

            var allWires = new[] { wire1, wire2, wire4, wire5, wire6, wire7 };
            foreach (var w in allWires)
            {
                if (w == null || w.PlugA == null || w.PlugB == null)
                {
                    Debug.LogError($"FATAL: Missing wire or plugs!");
                    EditorApplication.Exit(1);
                    return;
                }
            }

            // Resolve terminals
            var tBatPos = engine.Battery.PositiveTerminal;
            var tBatNeg = engine.Battery.NegativeTerminal;
            var tSwIn = engine.KnifeSwitch.TerminalIn;
            var tSwOut = engine.KnifeSwitch.TerminalOut;
            var tResA = engine.FixedResistor.TerminalA;
            var tResA2 = engine.FixedResistor.TerminalA2;
            var tResB = engine.FixedResistor.TerminalB;
            var tResB2 = engine.FixedResistor.TerminalB2;
            var tAmmPos = engine.Ammeter.PositiveTerminal;
            var tAmmNeg = engine.Ammeter.NegativeTerminal;
            var tVoltPos = engine.Voltmeter.PositiveTerminal;
            var tVoltNeg = engine.Voltmeter.NegativeTerminal;

            var specs = new WireTestSpec[]
            {
                new WireTestSpec { WireName = "Wire_1_Red",    CorrectA = tBatPos,  CorrectB = tSwIn,   WrongA = tBatNeg,  WrongB = tAmmPos },
                new WireTestSpec { WireName = "Wire_2_Orange", CorrectA = tSwOut,   CorrectB = tResA,   WrongA = tResA,    WrongB = tResA2  }, // Wrong pair even though both compatible!
                new WireTestSpec { WireName = "Wire_4_Blue",   CorrectA = tResB,    CorrectB = tAmmPos, WrongA = tResB,    WrongB = tResB2  }, // Wrong pair even though both compatible!
                new WireTestSpec { WireName = "Wire_5_Black",  CorrectA = tAmmNeg,  CorrectB = tBatNeg, WrongA = tBatPos,  WrongB = tSwIn   },
                new WireTestSpec { WireName = "Wire_6_Purple", CorrectA = tVoltPos, CorrectB = tResA2,  WrongA = tSwOut,   WrongB = tResA   }, // Wrong pair even though both compatible!
                new WireTestSpec { WireName = "Wire_7_Cyan",   CorrectA = tVoltNeg, CorrectB = tResB2,  WrongA = tAmmPos,  WrongB = tResB   }, // Wrong pair even though both compatible!
            };

            // =========================================================================
            // TEST 1-6 PER WIRE (Independent Isolation Tests)
            // =========================================================================
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                var wire = allWires[i];
                Debug.Log($"--- TESTING WIRE LOCKING FOR {spec.WireName} ---");

                // 1. Both plugs disconnected -> removable
                if (!VerifyRemovable(wire, $"{spec.WireName} [1. Both Disconnected]", ref failures)) { }

                // 2. Only first plug (PlugA) connected -> removable
                wire.PlugA.SnapToSocket(spec.CorrectA, force: true);
                VerifyRemovable(wire, $"{spec.WireName} [2. Only PlugA Connected]", ref failures);
                wire.PlugA.DetachFromSocket(force: true);

                // 3. Only second plug (PlugB) connected -> removable
                wire.PlugB.SnapToSocket(spec.CorrectB, force: true);
                VerifyRemovable(wire, $"{spec.WireName} [3. Only PlugB Connected]", ref failures);
                wire.PlugB.DetachFromSocket(force: true);

                // 4. Both plugs connected to incorrect terminals -> removable
                wire.PlugA.SnapToSocket(spec.WrongA, force: true);
                wire.PlugB.SnapToSocket(spec.WrongB, force: true);
                VerifyRemovable(wire, $"{spec.WireName} [4. Incorrect Terminals]", ref failures);
                wire.PlugA.DetachFromSocket(force: true);
                wire.PlugB.DetachFromSocket(force: true);

                // 5. Both plugs connected to correct terminals -> locked
                wire.PlugA.SnapToSocket(spec.CorrectA, force: false);
                wire.PlugB.SnapToSocket(spec.CorrectB, force: false);
                VerifyLocked(wire, spec.CorrectA, spec.CorrectB, $"{spec.WireName} [5. Correct Terminals]", ref failures);

                // 6. Verify locking this wire did NOT accidentally lock any other wire
                for (int j = 0; j < allWires.Length; j++)
                {
                    if (j == i) continue;
                    if (allWires[j].IsLocked)
                    {
                        Debug.LogError($"FAIL [{spec.WireName} Isolation]: Locking {spec.WireName} accidentally locked {allWires[j].name}!");
                        failures++;
                    }
                }

                // Attempt to Grip / Detach / Release Grip on locked wire -> must remain locked & connected
                VerifyGripBlocked(wire, spec.CorrectA, spec.CorrectB, $"{spec.WireName} [6. Grip & Detach Blocked]", ref failures);

                // Reset this wire before next wire test
                wire.PlugA.DetachFromSocket(force: true);
                wire.PlugB.DetachFromSocket(force: true);
                wire.UpdateLockState();
            }

            // =========================================================================
            // TEST 7: ALL SIX WIRES CONNECTED SIMULTANEOUSLY + CIRCUIT EVALUATION
            // =========================================================================
            Debug.Log("--- TEST 7: All Six Wires Connected Simultaneously + Circuit Evaluation ---");
            for (int i = 0; i < specs.Length; i++)
            {
                allWires[i].PlugA.SnapToSocket(specs[i].CorrectA, force: false);
                allWires[i].PlugB.SnapToSocket(specs[i].CorrectB, force: false);
            }

            for (int i = 0; i < specs.Length; i++)
            {
                VerifyLocked(allWires[i], specs[i].CorrectA, specs[i].CorrectB, $"All-6 [{specs[i].WireName}]", ref failures);
                VerifyGripBlocked(allWires[i], specs[i].CorrectA, specs[i].CorrectB, $"All-6 Grip [{specs[i].WireName}]", ref failures);
            }

            // Set battery installed in bay and switch ON, then evaluate electrical circuit
            var propBay = typeof(BatteryComponent).GetField("isInstalledInBay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            propBay?.SetValue(engine.Battery, true);
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, true);

            engine.EvaluateCircuit();
            float expectedI = 5.0f / 20.0f; // 0.25 A = 250 mA
            if (!engine.IsCircuitComplete || Mathf.Abs(engine.CurrentAmperes - expectedI) > 0.005f || Mathf.Abs(engine.MeasuredVoltage - 5.0f) > 0.05f)
            {
                Debug.LogError($"FAIL [TEST 7 - Circuit]: Expected 250.00 mA, 5.00 V. Got {engine.CurrentMilliamps:F2} mA, {engine.MeasuredVoltage:F2} V (Complete={engine.IsCircuitComplete})!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [TEST 7 - Circuit]: All 6 wires locked & electrically active. Current={engine.CurrentMilliamps:F2} mA, Voltage={engine.MeasuredVoltage:F2} V.");
            }

            // =========================================================================
            // RESTORE CLEAN INITIAL STATE
            // =========================================================================
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, false);
            WireTrayRestorer.RestoreWireTray();
            engine.EvaluateCircuit();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("==========================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL WIRE-LOCKING TESTS PASSED SUCCESSFULLY! (0 Failures) ===");
            }
            else
            {
                Debug.LogError($"=== WIRE-LOCKING VERIFICATION FAILED WITH {failures} FAILURES! ===");
            }
            Debug.Log("==========================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        private static bool VerifyRemovable(ProceduralWire wire, string label, ref int failures)
        {
            var wireGrab = wire.GetComponent<XRGrabInteractable>();
            var plugAGrab = wire.PlugA.GetComponent<XRGrabInteractable>();
            var plugBGrab = wire.PlugB.GetComponent<XRGrabInteractable>();

            bool ok = !wire.IsLocked &&
                      !wire.PlugA.IsLocked &&
                      !wire.PlugB.IsLocked &&
                      (wireGrab != null && wireGrab.enabled) &&
                      (plugAGrab != null && plugAGrab.enabled) &&
                      (plugBGrab != null && plugBGrab.enabled);

            if (!ok)
            {
                Debug.LogError($"FAIL [{label}]: Expected removable! wire.IsLocked={wire.IsLocked}, wireGrab={wireGrab?.enabled}, plugAGrab={plugAGrab?.enabled}, plugBGrab={plugBGrab?.enabled}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [{label}]: Wire and both plugs remain unlocked and grabbable.");
            }
            return ok;
        }

        private static bool VerifyLocked(ProceduralWire wire, TerminalSocket expectedA, TerminalSocket expectedB, string label, ref int failures)
        {
            var wireGrab = wire.GetComponent<XRGrabInteractable>();
            var plugAGrab = wire.PlugA.GetComponent<XRGrabInteractable>();
            var plugBGrab = wire.PlugB.GetComponent<XRGrabInteractable>();

            bool ok = wire.IsLocked &&
                      wire.PlugA.IsLocked &&
                      wire.PlugB.IsLocked &&
                      wire.PlugA.ConnectedSocket == expectedA &&
                      wire.PlugB.ConnectedSocket == expectedB &&
                      (wireGrab != null && !wireGrab.enabled) &&
                      (plugAGrab != null && !plugAGrab.enabled) &&
                      (plugBGrab != null && !plugBGrab.enabled);

            if (!ok)
            {
                Debug.LogError($"FAIL [{label}]: Expected locked! wire.IsLocked={wire.IsLocked}, wireGrab={wireGrab?.enabled}, plugAGrab={plugAGrab?.enabled}, plugBGrab={plugBGrab?.enabled}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [{label}]: Wire locked; XRGrabInteractable disabled on wire and both plugs.");
            }
            return ok;
        }

        private static void VerifyGripBlocked(ProceduralWire wire, TerminalSocket expectedA, TerminalSocket expectedB, string label, ref int failures)
        {
            // Attempt Grip on central wire, PlugA, PlugB, plus release Grip, plus DetachFromSocket, plus TerminalSocket.DisconnectPlug
            wire.SetGrabbed(true);
            wire.PlugA.SetGrabbed(true);
            wire.PlugB.SetGrabbed(true);
            wire.PlugA.DetachFromSocket();
            wire.PlugB.DetachFromSocket();
            expectedA.DisconnectPlug(wire.PlugA);
            expectedB.DisconnectPlug(wire.PlugB);

            // Simulate Grip release
            var plugAOnReleased = typeof(WirePlug).GetMethod("OnReleased", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            plugAOnReleased?.Invoke(wire.PlugA, new object[] { new SelectExitEventArgs() });

            bool ok = wire.IsLocked &&
                      !wire.IsGrabbed &&
                      !wire.PlugA.IsGrabbed &&
                      !wire.PlugB.IsGrabbed &&
                      wire.PlugA.IsConnected &&
                      wire.PlugB.IsConnected &&
                      wire.PlugA.ConnectedSocket == expectedA &&
                      wire.PlugB.ConnectedSocket == expectedB;

            if (!ok)
            {
                Debug.LogError($"FAIL [{label}]: Locked wire was grabbed or disconnected! PlugAConn={wire.PlugA.IsConnected}, PlugBConn={wire.PlugB.IsConnected}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [{label}]: Grip, pull-to-detach, and Grip release blocked; wire remains connected and locked.");
            }
        }
    }
}
