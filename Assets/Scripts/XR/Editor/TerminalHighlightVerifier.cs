using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class TerminalHighlightVerifier
    {
        private struct HighlightSpec
        {
            public string WireName;
            public string Term1;
            public string Term2;
        }

        public static void RunVerification()
        {
            Debug.Log("==========================================================");
            Debug.Log("=== TERMINAL HIGHLIGHTING PER-WIRE VERIFICATION ===");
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

            var allSockets = UnityEngine.Object.FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
            var socketById = new Dictionary<string, TerminalSocket>();
            foreach (var s in allSockets)
            {
                if (s != null && !socketById.ContainsKey(s.TerminalId))
                {
                    socketById[s.TerminalId] = s;
                }
            }

            var specs = new HighlightSpec[]
            {
                new HighlightSpec { WireName = "Wire_1_Red",    Term1 = "Term_Battery_Pos",   Term2 = "Term_Switch_In" },
                new HighlightSpec { WireName = "Wire_2_Orange", Term1 = "Term_Switch_Out",    Term2 = "Term_Resistor_A" },
                new HighlightSpec { WireName = "Wire_4_Blue",   Term1 = "Term_Resistor_B",    Term2 = "Term_Ammeter_Pos" },
                new HighlightSpec { WireName = "Wire_5_Black",  Term1 = "Term_Ammeter_Neg",   Term2 = "Term_Battery_Neg" },
                new HighlightSpec { WireName = "Wire_6_Purple", Term1 = "Term_Voltmeter_Pos", Term2 = "Term_Resistor_A2" },
                new HighlightSpec { WireName = "Wire_7_Cyan",   Term1 = "Term_Voltmeter_Neg", Term2 = "Term_Resistor_B2" },
            };

            foreach (var spec in specs)
            {
                var wire = GameObject.Find(spec.WireName)?.GetComponent<ProceduralWire>();
                if (wire == null || wire.PlugA == null || wire.PlugB == null)
                {
                    Debug.LogError($"FAIL: Wire '{spec.WireName}' or plugs missing!");
                    failures++;
                    continue;
                }

                // 1. Grab PlugA -> ONLY Term1 & Term2 should highlight
                wire.PlugA.SetGrabbed(true);
                VerifyExactHighlights(allSockets, new[] { spec.Term1, spec.Term2 }, $"{spec.WireName} (Held PlugA)", ref failures);

                // 2. Release PlugA -> ALL terminals should clear
                wire.PlugA.SetGrabbed(false);
                VerifyExactHighlights(allSockets, Array.Empty<string>(), $"{spec.WireName} (Released)", ref failures);

                // 3. Connect PlugA to Term1, then grab PlugB -> ONLY Term2 should highlight!
                var sock1 = socketById[spec.Term1];
                var sock2 = socketById[spec.Term2];
                wire.PlugA.SnapToSocket(sock1, force: false);
                wire.PlugB.SetGrabbed(true);
                VerifyExactHighlights(allSockets, new[] { spec.Term2 }, $"{spec.WireName} (PlugA Connected -> Held PlugB)", ref failures);
                wire.PlugB.SetGrabbed(false);

                // 4. Connect PlugB to Term2 -> both connected, locked, 0 highlighted
                wire.PlugB.SnapToSocket(sock2, force: false);
                wire.SetGrabbed(true); // Should be blocked because locked, and 0 highlighted
                if (!wire.IsLocked)
                {
                    Debug.LogError($"FAIL [{spec.WireName}]: Wire did not lock after connecting both correct terminals!");
                    failures++;
                }
                VerifyExactHighlights(allSockets, Array.Empty<string>(), $"{spec.WireName} (Both Connected & Locked)", ref failures);

                // Clean up for next wire
                wire.PlugA.DetachFromSocket(force: true);
                wire.PlugB.DetachFromSocket(force: true);
                wire.UpdateLockState();
            }

            // 5. Switch directly from Red wire to Purple wire -> Purple terminals only!
            var redWire = GameObject.Find("Wire_1_Red")?.GetComponent<ProceduralWire>();
            var purpleWire = GameObject.Find("Wire_6_Purple")?.GetComponent<ProceduralWire>();
            redWire.PlugA.SetGrabbed(true);
            VerifyExactHighlights(allSockets, new[] { "Term_Battery_Pos", "Term_Switch_In" }, "Switch Check (Red)", ref failures);
            purpleWire.PlugA.SetGrabbed(true);
            VerifyExactHighlights(allSockets, new[] { "Term_Voltmeter_Pos", "Term_Resistor_A2" }, "Switch Check (Purple)", ref failures);
            redWire.PlugA.SetGrabbed(false);
            purpleWire.PlugA.SetGrabbed(false);
            VerifyExactHighlights(allSockets, Array.Empty<string>(), "Switch Check (All Released)", ref failures);

            // Restore clean tray state
            WireTrayRestorer.RestoreWireTray();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("==========================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL TERMINAL HIGHLIGHTING TESTS PASSED! (0 Failures) ===");
            }
            else
            {
                Debug.LogError($"=== TERMINAL HIGHLIGHTING VERIFICATION FAILED WITH {failures} FAILURES! ===");
            }
            Debug.Log("==========================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        private static void VerifyExactHighlights(TerminalSocket[] allSockets, string[] expectedIds, string label, ref int failures)
        {
            var expectedSet = new HashSet<string>(expectedIds);
            var actualHighlighted = new List<string>();
            bool mismatch = false;

            foreach (var s in allSockets)
            {
                if (s == null) continue;
                bool shouldBeHighlighted = expectedSet.Contains(s.TerminalId);
                if (s.IsGuidanceActive)
                {
                    actualHighlighted.Add(s.TerminalId);
                }
                if (s.IsGuidanceActive != shouldBeHighlighted)
                {
                    Debug.LogError($"FAIL [{label}]: Socket '{s.TerminalId}' IsGuidanceActive={s.IsGuidanceActive}, expected {shouldBeHighlighted}!");
                    mismatch = true;
                    failures++;
                }
            }

            if (!mismatch)
            {
                Debug.Log($"PASS [{label}]: Highlighted=[{string.Join(", ", actualHighlighted)}] (Exact match).");
            }
        }
    }
}
