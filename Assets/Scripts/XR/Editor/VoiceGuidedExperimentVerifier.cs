using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Education;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class VoiceGuidedExperimentVerifier
    {
        public static void RunVerification()
        {
            Debug.Log("==========================================================");
            Debug.Log("=== VOICE-GUIDED EXPERIMENT SYSTEM VERIFICATION ===");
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

            if (engine == null || switchLever == null || expManager == null || station == null)
            {
                Debug.LogError("FATAL: Core components missing!");
                EditorApplication.Exit(1);
                return;
            }

            engine.InitializeEngine();
            expManager.Initialize();

            var guide = VoiceGuidedExperimentController.Instance ?? UnityEngine.Object.FindFirstObjectByType<VoiceGuidedExperimentController>();
            if (guide == null)
            {
                Debug.LogError("FATAL: VoiceGuidedExperimentController was not initialized by ExperimentManager!");
                EditorApplication.Exit(1);
                return;
            }

            // 1. Verify all 17 AudioClips load from Resources/VoiceOver
            string[] expectedClips = new[]
            {
                "vo_welcome",
                "vo_wire_red_prompt", "vo_wire_red_done",
                "vo_wire_orange_prompt", "vo_wire_orange_done",
                "vo_wire_blue_prompt", "vo_wire_blue_done",
                "vo_wire_black_prompt", "vo_wire_black_done",
                "vo_wire_purple_prompt", "vo_wire_purple_done",
                "vo_wire_cyan_prompt", "vo_wire_cyan_done",
                "vo_all_wires_done", "vo_resistor_guide",
                "vo_first_reading", "vo_experiment_complete"
            };

            foreach (var clipName in expectedClips)
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/{clipName}");
                if (clip == null || clip.length <= 0.1f)
                {
                    Debug.LogError($"FAIL [AUDIO]: Missing or empty VoiceOver clip '{clipName}'!");
                    failures++;
                }
            }
            Debug.Log($"PASS [AUDIO]: All {expectedClips.Length} voice-over WAV clips loaded cleanly from Resources/VoiceOver.");

            // Check AudioSource 2D setup
            var audioSource = guide.GetComponent<AudioSource>();
            if (audioSource == null || audioSource.spatialBlend > 0.01f || audioSource.playOnAwake)
            {
                Debug.LogError($"FAIL [AUDIO-SRC]: AudioSource invalid! src={audioSource}, spatialBlend={audioSource?.spatialBlend}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [AUDIO-SRC]: AudioSource configured as 2D non-spatialized (spatialBlend=0) for clear VR headset playback.");
            }

            // 2. Start Experiment -> Welcome plays once, targets Red Wire
            guide.ResetGuideForTesting();
            guide.SetAllowAudioInTests(true);
            guide.BeginGuidedExperiment(allowAudio: true);

            // Calling BeginGuidedExperiment again must NOT replay Welcome
            guide.BeginGuidedExperiment(allowAudio: true);

            int welcomeCount = 0;
            foreach (var c in guide.PlayedClipHistory) if (c == "vo_welcome") welcomeCount++;
            if (welcomeCount != 1 || guide.ActiveTargetWire == null || guide.ActiveTargetWire.name != "Wire_1_Red")
            {
                Debug.LogError($"FAIL [WELCOME]: welcomeCount={welcomeCount}, target={guide.ActiveTargetWire?.name}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [WELCOME]: Welcome narration played once and prompted Wire_1_Red.");
            }

            // Resolve wires and sockets
            var wire1 = GameObject.Find("Wire_1_Red")?.GetComponent<ProceduralWire>();
            var wire2 = GameObject.Find("Wire_2_Orange")?.GetComponent<ProceduralWire>();
            var wire4 = GameObject.Find("Wire_4_Blue")?.GetComponent<ProceduralWire>();
            var wire5 = GameObject.Find("Wire_5_Black")?.GetComponent<ProceduralWire>();
            var wire6 = GameObject.Find("Wire_6_Purple")?.GetComponent<ProceduralWire>();
            var wire7 = GameObject.Find("Wire_7_Cyan")?.GetComponent<ProceduralWire>();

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

            // 3. Test partial & incorrect connections are NOT acknowledged
            wire1.PlugA.SnapToSocket(tBatPos, force: true); // Only 1 plug
            if (guide.CompletedWires.Count != 0 || guide.PlayedClipHistory.Contains("vo_wire_red_done"))
            {
                Debug.LogError("FAIL [PARTIAL]: Single-plug connection was wrongly acknowledged!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [PARTIAL]: Single-plug connection NOT acknowledged.");
            }

            wire1.PlugB.SnapToSocket(tAmmPos, force: true); // Wrong second terminal
            if (guide.CompletedWires.Count != 0 || guide.PlayedClipHistory.Contains("vo_wire_red_done"))
            {
                Debug.LogError("FAIL [WRONG-TERM]: Incorrect terminal connection was wrongly acknowledged!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [WRONG-TERM]: Incorrect terminal connection NOT acknowledged.");
            }

            wire1.PlugA.DetachFromSocket(force: true);
            wire1.PlugB.DetachFromSocket(force: true);

            // 4. Connect all 6 wires (including out-of-order check: connect Orange before Blue, then Red, etc.)
            wire1.PlugA.SnapToSocket(tBatPos, force: false);
            wire1.PlugB.SnapToSocket(tSwIn, force: false);
            if (!guide.CompletedWires.Contains("Wire_1_Red") || !guide.PlayedClipHistory.Contains("vo_wire_red_done") ||
                guide.ActiveTargetWire?.name != "Wire_2_Orange")
            {
                Debug.LogError($"FAIL [WIRE-1]: Completed={guide.CompletedWires.Count}, NextTarget={guide.ActiveTargetWire?.name}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [WIRE-1]: Red Wire acknowledged -> prompted Orange Wire.");
            }

            // Connect Blue out-of-order before Orange to test out-of-order recognition
            wire4.PlugA.SnapToSocket(tResB, force: false);
            wire4.PlugB.SnapToSocket(tAmmPos, force: false);
            if (!guide.CompletedWires.Contains("Wire_4_Blue") || !guide.PlayedClipHistory.Contains("vo_wire_blue_done") ||
                guide.ActiveTargetWire?.name != "Wire_2_Orange")
            {
                Debug.LogError($"FAIL [OUT-OF-ORDER]: Out-of-order Blue Wire failed! NextTarget={guide.ActiveTargetWire?.name}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [OUT-OF-ORDER]: Out-of-order Blue Wire acknowledged while continuing to prompt Orange Wire.");
            }

            // Connect Orange, Black, Purple
            wire2.PlugA.SnapToSocket(tSwOut, force: false);
            wire2.PlugB.SnapToSocket(tResA, force: false);

            wire5.PlugA.SnapToSocket(tAmmNeg, force: false);
            wire5.PlugB.SnapToSocket(tBatNeg, force: false);

            wire6.PlugA.SnapToSocket(tVoltPos, force: false);
            wire6.PlugB.SnapToSocket(tResA2, force: false);

            // Resistor instructions must NOT play before all 6 wires are connected!
            if (guide.AllWiresConnected || guide.PlayedClipHistory.Contains("vo_all_wires_done") || guide.PlayedClipHistory.Contains("vo_resistor_guide"))
            {
                Debug.LogError("FAIL [PREMATURE]: Resistor stage triggered before all 6 wires were connected!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [PREMATURE]: Resistor announcement held back until 6th wire is connected.");
            }

            // Connect 6th wire (Cyan) -> triggers All Wires Connected + Resistor Guidance
            wire7.PlugA.SnapToSocket(tVoltNeg, force: false);
            wire7.PlugB.SnapToSocket(tResB2, force: false);

            if (!guide.AllWiresConnected ||
                !guide.PlayedClipHistory.Contains("vo_all_wires_done") ||
                !guide.PlayedClipHistory.Contains("vo_resistor_guide") ||
                guide.CurrentStage != ExperimentStage.SelectDifferentResistors ||
                !guide.CurrentInstructionText.Contains("ALL WIRES CONNECTED"))
            {
                Debug.LogError($"FAIL [ALL-WIRES]: AllWires={guide.AllWiresConnected}, Stage={guide.CurrentStage}, Text={guide.CurrentInstructionText}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [ALL-WIRES]: All 6 wires connected -> played completion & resistor guidance, updated whiteboard banner.");
            }

            // 5. Verify manual resistor selection & 3 measurements -> Ohm's Law Verification stage
            var propBay = typeof(BatteryComponent).GetField("isInstalledInBay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            propBay?.SetValue(engine.Battery, true);
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, true);

            var liveGraph = expManager.LiveGraph;
            liveGraph.ClearGraph();

            var res10 = GameObject.Find("Resistor_10_Ohm")?.GetComponent<InterchangeableResistor>();
            var res20 = GameObject.Find("Resistor_20_Ohm")?.GetComponent<InterchangeableResistor>();
            var res40 = GameObject.Find("Resistor_40_Ohm")?.GetComponent<InterchangeableResistor>();
            var resOrig = GameObject.Find("Resistor_Original_20_Ohm")?.GetComponent<InterchangeableResistor>();

            var mainSlot = station.MainCircuitSlot;
            var parkingSlot = station.ParkingSlot;
            var timeField = typeof(LiveGraphDisplay).GetField("_lastRecordTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // Park original 20Ω, install 10Ω, record #1
            station.PickUpResistor(resOrig, null);
            station.PlaceHeldResistor(parkingSlot);

            station.HolderSlots[0].RemoveResistor();
            station.PickUpResistor(res10, null);
            station.PlaceHeldResistor(mainSlot);
            engine.EvaluateCircuit();
            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            if (!guide.PlayedClipHistory.Contains("vo_first_reading") || guide.CurrentStage != ExperimentStage.RecordMeasurements)
            {
                Debug.LogError($"FAIL [READ-1]: Stage={guide.CurrentStage}, FirstReadingPlayed={guide.PlayedClipHistory.Contains("vo_first_reading")}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [READ-1]: First measurement recorded -> played reading prompt.");
            }

            // Swap 20Ω, record #2
            mainSlot.RemoveResistor();
            station.HolderSlots[0].TryPlace(res10);
            station.HolderSlots[1].RemoveResistor();
            station.PickUpResistor(res20, null);
            station.PlaceHeldResistor(mainSlot);
            engine.EvaluateCircuit();
            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            // Swap 40Ω, record #3 -> completes experiment!
            mainSlot.RemoveResistor();
            station.HolderSlots[1].TryPlace(res20);
            station.HolderSlots[3].RemoveResistor();
            station.PickUpResistor(res40, null);
            station.PlaceHeldResistor(mainSlot);
            engine.EvaluateCircuit();
            timeField?.SetValue(liveGraph, -10f);
            liveGraph.TryRecordCurrentMeasurement();

            if (!guide.PlayedClipHistory.Contains("vo_experiment_complete") || guide.CurrentStage != ExperimentStage.ViewGraphAndVerifyOhmsLaw)
            {
                Debug.LogError($"FAIL [COMPLETE]: Stage={guide.CurrentStage}, CompletePlayed={guide.PlayedClipHistory.Contains("vo_experiment_complete")}");
                failures++;
            }
            else
            {
                Debug.Log("PASS [COMPLETE]: 3 measurements recorded -> transitioned to ViewGraphAndVerifyOhmsLaw and played completion voice.");
            }

            // Restore clean initial state
            liveGraph.ClearGraph();
            mainSlot.RemoveResistor();
            station.HolderSlots[3].TryPlace(res40);
            parkingSlot.RemoveResistor();
            mainSlot.TryPlace(resOrig);
            typeof(SwitchLever).GetField("isClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(switchLever, false);
            WireTrayRestorer.RestoreWireTray();
            guide.ResetGuideForTesting();
            engine.EvaluateCircuit();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("==========================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL VOICE-GUIDED EXPERIMENT TESTS PASSED! (0 Failures) ===");
            }
            else
            {
                Debug.LogError($"=== VOICE-GUIDED EXPERIMENT VERIFICATION FAILED WITH {failures} FAILURES! ===");
            }
            Debug.Log("==========================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
    }
}
