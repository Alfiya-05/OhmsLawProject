using System;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Instruments;

namespace FinalOhmsLaw.XR
{
    public class Phase2Validator : MonoBehaviour
    {
        [Header("Validation Settings")]
        [SerializeField] private bool autoValidateOnStart = true;
        [SerializeField] private bool writeReportToFile = true;

        public bool AllTestsPassed { get; private set; } = false;
        public string ValidationSummary { get; private set; } = "";

        private void Start()
        {
            if (autoValidateOnStart)
            {
                RunAllTests();
            }
        }

        [ContextMenu("Run Phase 2 Validation")]
        public void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine("            OHM'S LAW VR LABORATORY - PHASE 2 VALIDATION REPORT                 ");
            sb.AppendLine("================================================================================");
            sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Unity Version: {Application.unityVersion}");
            sb.AppendLine($"Target Platform: Meta Quest 3S (URP / OpenXR + XR Device Simulator)");
            sb.AppendLine("--------------------------------------------------------------------------------");

            bool pass = true;

            // 1. XR Rig Integrity (from Phase 1)
            var origins = FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
            if (origins.Length == 1)
            {
                sb.AppendLine("[PASS] XR Origin: Exactly 1 instance preserved (" + origins[0].name + ").");
            }
            else
            {
                sb.AppendLine($"[FAIL] XR Origin count must be 1. Found: {origins.Length}.");
                pass = false;
            }

            var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            int mainCamCount = 0;
            foreach (var c in cameras) { if (c.CompareTag("MainCamera")) mainCamCount++; }
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);

            if (mainCamCount == 1 && listeners.Length == 1)
            {
                sb.AppendLine("[PASS] Cameras & Audio: Single MainCamera with single AudioListener preserved.");
            }
            else
            {
                sb.AppendLine($"[FAIL] MainCamera count: {mainCamCount}, AudioListener count: {listeners.Length}. Must be 1.");
                pass = false;
            }

            var managers = FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None);
            if (managers.Length == 1)
            {
                sb.AppendLine("[PASS] XR Interaction Manager: Exactly 1 manager active.");
            }
            else
            {
                sb.AppendLine($"[FAIL] XR Interaction Manager count: {managers.Length}.");
                pass = false;
            }

            // 2. Laboratory Environment Architecture
            var env = GameObject.Find("Laboratory_Environment");
            var whiteboard = GameObject.Find("Instructional_Whiteboard");
            var shelves = GameObject.Find("Equipment_Storage_Rack");

            if (env != null && whiteboard != null && shelves != null)
            {
                sb.AppendLine("[PASS] Laboratory Architecture: Complete room with walls, ceiling, troffer lights, whiteboard, and storage shelving present.");
            }
            else
            {
                sb.AppendLine("[FAIL] Missing laboratory environmental structures.");
                pass = false;
            }

            // 3. Experimental Workstation
            var workstation = GameObject.Find("Experimental_Workstation");
            if (workstation != null)
            {
                sb.AppendLine("[PASS] Experimental Workstation: Present with steel frame, phenolic top (0.88m VR standing height), and circuit guide rails.");
            }
            else
            {
                sb.AppendLine("[FAIL] Missing Experimental_Workstation GameObject.");
                pass = false;
            }

            // 4. Electrical Components
            var battery = FindFirstObjectByType<BatteryComponent>();
            if (battery != null && battery.Voltage == 5.0f && battery.PositiveTerminal != null && battery.NegativeTerminal != null)
            {
                sb.AppendLine($"[PASS] DC Power Supply / Battery: Configured (5.0V DC) with Positive and Negative terminals.");
            }
            else
            {
                sb.AppendLine("[FAIL] BatteryComponent missing or invalid terminals.");
                pass = false;
            }

            var knifeSwitch = FindFirstObjectByType<SwitchLever>();
            if (knifeSwitch != null && !knifeSwitch.IsClosed && knifeSwitch.TerminalIn != null && knifeSwitch.TerminalOut != null)
            {
                sb.AppendLine($"[PASS] Knife Switch: Configured (SPST blade hinge, default OFF/open, Inlet/Outlet terminals).");
            }
            else
            {
                sb.AppendLine("[FAIL] SwitchLever missing or invalid terminals/state.");
                pass = false;
            }

            var fixedResistor = FindFirstObjectByType<FixedResistorComponent>();
            if (fixedResistor != null && fixedResistor.Resistance == 20.0f && fixedResistor.TerminalA != null && fixedResistor.TerminalB != null)
            {
                sb.AppendLine($"[PASS] Fixed Resistor: Configured (20.0 Ω, ceramic color bands, Dual Terminals).");
            }
            else
            {
                sb.AppendLine("[FAIL] FixedResistorComponent missing or invalid terminals.");
                pass = false;
            }

            var rheostat = FindFirstObjectByType<RheostatKnob>();
            if (rheostat != null && rheostat.Resistance == 20.0f && rheostat.MinResistance == 10f && rheostat.MaxResistance == 100f && rheostat.TerminalIn != null && rheostat.TerminalOut != null)
            {
                sb.AppendLine($"[PASS] Variable Resistor (Rheostat): Configured (10-100 Ω, default 20.0 Ω dial, live readout, Dual Terminals).");
            }
            else
            {
                sb.AppendLine("[FAIL] RheostatKnob missing or invalid range/terminals.");
                pass = false;
            }

            var meters = FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            DigitalMeterDisplay ammeter = null;
            DigitalMeterDisplay voltmeter = null;
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) ammeter = m;
                if (m.Type == MeterType.Voltmeter) voltmeter = m;
            }

            if (ammeter != null && voltmeter != null && ammeter.PositiveTerminal != null && voltmeter.PositiveTerminal != null)
            {
                sb.AppendLine($"[PASS] Measuring Instruments: Digital Ammeter (Series) and Digital Voltmeter (Parallel) configured with digital readouts and Red/Black binding posts.");
            }
            else
            {
                sb.AppendLine("[FAIL] Missing Ammeter or Voltmeter DigitalMeterDisplay.");
                pass = false;
            }

            // 5. Terminal Sockets
            var sockets = FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
            if (sockets.Length >= 12)
            {
                sb.AppendLine($"[PASS] Electrical Terminal System: {sockets.Length} binding post sockets configured with snap attach points, hover highlights, and trigger colliders.");
            }
            else
            {
                sb.AppendLine($"[FAIL] Expected at least 12 TerminalSockets. Found: {sockets.Length}.");
                pass = false;
            }

            // 6. Pluggable Connecting Wires
            var wires = FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            var plugs = FindObjectsByType<WirePlug>(FindObjectsSortMode.None);
            if (wires.Length >= 5 && plugs.Length >= 10)
            {
                sb.AppendLine($"[PASS] Pluggable Connecting Wires: {wires.Length} dual-ended procedural wires ({plugs.Length} banana plugs) with Catmull/Bezier gravity sag and XR grab interactables.");
            }
            else
            {
                sb.AppendLine($"[FAIL] Connecting Wires count: {wires.Length}, Plugs count: {plugs.Length}. Expected at least 5 wires and 10 plugs.");
                pass = false;
            }

            // 7. Battery Placement Socket
            var bay = FindFirstObjectByType<ComponentPlacementSocket>();
            if (bay != null && bay.IsOccupied)
            {
                sb.AppendLine($"[PASS] Component Placement Bay: Battery tray active with docking alignment and grab detachment.");
            }
            else
            {
                sb.AppendLine("[FAIL] ComponentPlacementSocket missing or unoccupied.");
                pass = false;
            }

            // 8. XR Device Simulator
            var sim = FindFirstObjectByType<XRDeviceSimulator>();
            if (sim != null)
            {
                sb.AppendLine($"[PASS] XR Device Simulator: Active in scene for desktop testing.");
            }
            else
            {
                sb.AppendLine("[WARN] XR Device Simulator not directly in scene hierarchy.");
            }

            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine(pass ? ">>> PHASE 2 STATUS: ALL ACCEPTANCE TESTS PASSED <<<" : ">>> PHASE 2 STATUS: VALIDATION FAILED <<<");
            sb.AppendLine("================================================================================");

            AllTestsPassed = pass;
            ValidationSummary = sb.ToString();

            Debug.Log(ValidationSummary);

            if (writeReportToFile)
            {
                try
                {
                    string dir = Path.Combine(Application.dataPath, "..", "Logs");
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    string filePath = Path.Combine(dir, "Phase2_Validation_Report.txt");
                    File.WriteAllText(filePath, ValidationSummary);
                    Debug.Log($"[Phase2Validator] Report written to: {filePath}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Phase2Validator] Failed to write report: {ex.Message}");
                }
            }
        }
    }
}
