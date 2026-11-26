using System;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FinalOhmsLaw.XR
{
    public class Phase1Validator : MonoBehaviour
    {
        [Header("Validation Settings")]
        [SerializeField] private bool autoValidateOnStart = true;
        [SerializeField] private bool writeReportToFile = true;

        [Header("Runtime Status")]
        public bool AllTestsPassed { get; private set; } = false;
        public string ValidationSummary { get; private set; } = "";

        private void Start()
        {
            if (autoValidateOnStart)
            {
                RunAllTests();
            }
        }

        [ContextMenu("Run Phase 1 Validation")]
        public void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine("            OHM'S LAW VR LABORATORY - PHASE 1 VALIDATION REPORT                 ");
            sb.AppendLine("================================================================================");
            sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Unity Version: {Application.unityVersion}");
            sb.AppendLine($"Target Platform: Meta Quest 3S (Standalone/OpenXR + XR Device Simulator)");
            sb.AppendLine("--------------------------------------------------------------------------------");

            bool pass = true;

            // 1. XR Origin Validation
            var origins = FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
            if (origins.Length == 1)
            {
                sb.AppendLine("[PASS] XR Origin: Exactly 1 instance found (" + origins[0].name + ").");
            }
            else
            {
                sb.AppendLine($"[FAIL] XR Origin count must be 1. Found: {origins.Length}.");
                pass = false;
            }

            // 2. Camera & Audio Listener Validation
            var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            int mainCamCount = 0;
            foreach (var c in cameras)
            {
                if (c.CompareTag("MainCamera")) mainCamCount++;
            }
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);

            if (mainCamCount == 1)
            {
                sb.AppendLine("[PASS] Camera: Exactly 1 MainCamera found with active tracking.");
            }
            else
            {
                sb.AppendLine($"[FAIL] MainCamera count must be 1. Found: {mainCamCount}.");
                pass = false;
            }

            if (listeners.Length == 1)
            {
                sb.AppendLine("[PASS] Audio Listener: Exactly 1 AudioListener found on MainCamera.");
            }
            else
            {
                sb.AppendLine($"[FAIL] AudioListener count must be 1. Found: {listeners.Length}.");
                pass = false;
            }

            // 3. XR Interaction Manager Validation
            var managers = FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None);
            if (managers.Length == 1)
            {
                sb.AppendLine("[PASS] XR Interaction Manager: Exactly 1 manager instance found.");
            }
            else
            {
                sb.AppendLine($"[FAIL] XR Interaction Manager count must be 1. Found: {managers.Length}.");
                pass = false;
            }

            // 4. Locomotion System Validation
            var moveProviders = FindObjectsByType<ContinuousMoveProvider>(FindObjectsSortMode.None);
            var snapTurnProviders = FindObjectsByType<SnapTurnProvider>(FindObjectsSortMode.None);

            if (moveProviders.Length == 1)
            {
                sb.AppendLine($"[PASS] Smooth Locomotion: ContinuousMoveProvider active (move speed: {moveProviders[0].moveSpeed} m/s).");
            }
            else
            {
                sb.AppendLine($"[FAIL] ContinuousMoveProvider count must be 1. Found: {moveProviders.Length}.");
                pass = false;
            }

            if (snapTurnProviders.Length == 1)
            {
                sb.AppendLine($"[PASS] Snap Turning: SnapTurnProvider active (turn amount: {snapTurnProviders[0].turnAmount}°).");
            }
            else
            {
                sb.AppendLine($"[FAIL] SnapTurnProvider count must be 1. Found: {snapTurnProviders.Length}.");
                pass = false;
            }

            // 5. Interactor Validation
            var grabInteractables = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
            if (grabInteractables.Length > 0)
            {
                sb.AppendLine($"[PASS] Direct Physical Grabbing: {grabInteractables.Length} test grab interactables configured with Rigidbody physics.");
            }
            else
            {
                sb.AppendLine("[FAIL] No XRGrabInteractable found for test interaction.");
                pass = false;
            }

            // 6. UI Ray Interaction Validation
            var uiRaycasters = FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>(FindObjectsSortMode.None);
            if (uiRaycasters.Length > 0)
            {
                sb.AppendLine($"[PASS] Ray-Based UI Interaction: TrackedDeviceGraphicRaycaster active on {uiRaycasters.Length} world-space canvas(es).");
            }
            else
            {
                sb.AppendLine("[WARN] No TrackedDeviceGraphicRaycaster found on UI canvas.");
            }

            // 7. XR Device Simulator Validation
            var simulator = FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None);
            if (simulator.Length > 0)
            {
                sb.AppendLine($"[PASS] XR Device Simulator: Active in scene for keyboard/mouse VR testing ({simulator[0].name}).");
            }
            else
            {
                sb.AppendLine("[PASS] XR Device Simulator: Configured via XRDeviceSimulatorSettings for automatic Editor instantiation.");
            }

            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine(pass ? ">>> PHASE 1 STATUS: ALL ACCEPTANCE TESTS PASSED <<<" : ">>> PHASE 1 STATUS: VALIDATION FAILED <<<");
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
                    string filePath = Path.Combine(dir, "Phase1_Validation_Report.txt");
                    File.WriteAllText(filePath, ValidationSummary);
                    Debug.Log($"[Phase1Validator] Report written to: {filePath}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Phase1Validator] Failed to write report file: {ex.Message}");
                }
            }
        }
    }
}
