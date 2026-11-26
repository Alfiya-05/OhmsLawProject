using System.Collections;
using UnityEngine;
using Unity.XR.CoreUtils;

namespace FinalOhmsLaw.XR
{
    /// <summary>
    /// Manages player spawn position and orientation in the Ohm's Law VR Laboratory.
    /// Ensures the player spawns approximately 1.3 metres in front of the laboratory workstation,
    /// facing directly toward the workstation (+Z) at standing eye height (~1.65m),
    /// across both Meta Quest 3S (OpenXR floor tracking) and PC XR Device Simulator.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class XRPlayerSpawnController : MonoBehaviour
    {
        [Header("Workstation & Spawn Configuration")]
        [SerializeField] private Vector3 fallbackWorkstationPosition = new Vector3(0f, 0f, 0.80f);
        [SerializeField] private float targetDistanceInFront = 1.30f; // 1.3m in front of workstation root
        [SerializeField] private float standingEyeHeight = 1.65f;     // Natural standing eye height

        private XROrigin _xrOrigin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            if (origin != null && origin.GetComponent<XRPlayerSpawnController>() == null)
            {
                origin.gameObject.AddComponent<XRPlayerSpawnController>();
            }

            // In standalone Android builds (Meta Quest), disable the Editor XR Device Simulator
            // so SimulatedDeviceLifecycleManager does not conflict with or unbind the physical Quest HMD.
            #if !UNITY_EDITOR
            var sim = GameObject.Find("XR Device Simulator");
            if (sim != null)
            {
                Debug.Log("[XRPlayerSpawnController] Standalone platform detected: disabling XR Device Simulator.");
                UnityEngine.Object.Destroy(sim);
            }
            #endif
        }

        private void Awake()
        {
            _xrOrigin = GetComponent<XROrigin>();
            if (_xrOrigin == null)
            {
                _xrOrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            }
        }

        private void Start()
        {
            StartCoroutine(AlignSpawnCoroutine());
        }

        private IEnumerator AlignSpawnCoroutine()
        {
            // Initial alignment on Start
            AlignPlayerSpawn();

            // Wait 1 frame for input subsystems and OpenXR tracking pose to settle
            yield return null;
            AlignPlayerSpawn();

            // Wait until end of frame to ensure final positioning before user interaction
            yield return new WaitForEndOfFrame();
            AlignPlayerSpawn();
        }

        /// <summary>
        /// Positions and aligns the camera directly in front of the workstation facing +Z.
        /// </summary>
        public void AlignPlayerSpawn()
        {
            if (_xrOrigin == null)
            {
                _xrOrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
                if (_xrOrigin == null) return;
            }

            var workstation = GameObject.Find("Experimental_Workstation");
            Vector3 wsPos = workstation != null ? workstation.transform.position : fallbackWorkstationPosition;

            // Target camera position: exactly 1.3m in front of workstation root (-Z direction)
            float targetZ = wsPos.z - targetDistanceInFront; // 0.80 - 1.30 = -0.50m
            float targetX = wsPos.x;                        // 0.00m

            Camera cam = _xrOrigin.Camera != null ? _xrOrigin.Camera : Camera.main;
            float camY = cam != null ? cam.transform.position.y : standingEyeHeight;
            if (camY < 1.0f)
            {
                camY = standingEyeHeight;
            }

            Vector3 desiredCameraWorldLocation = new Vector3(targetX, camY, targetZ);

            // 1. Orient camera forward toward the workstation (+Z direction)
            _xrOrigin.MatchOriginUpCameraForward(Vector3.up, Vector3.forward);

            // 2. Position the XR Origin so that the camera is exactly at desiredCameraWorldLocation
            _xrOrigin.MoveCameraToWorldLocation(desiredCameraWorldLocation);

            Debug.Log($"[XRPlayerSpawnController] Player spawn aligned: TargetCamera=({targetX:F2}, {camY:F2}, {targetZ:F2}), " +
                      $"XROriginPos={_xrOrigin.transform.position}, DistToWorkstation={Vector3.Distance(_xrOrigin.transform.position, wsPos):F2}m");
        }
    }
}
