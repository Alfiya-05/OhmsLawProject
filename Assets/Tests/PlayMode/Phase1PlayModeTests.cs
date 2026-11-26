using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FinalOhmsLaw.Tests.PlayMode
{
    public class Phase1PlayModeTests
    {
        private const string SceneName = "OhmLab";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (SceneManager.GetActiveScene().name != SceneName)
            {
                var asyncOp = SceneManager.LoadSceneAsync(SceneName);
                while (!asyncOp.isDone)
                {
                    yield return null;
                }
            }
            yield return new WaitForSeconds(0.2f);
        }

        [UnityTest]
        public IEnumerator Test01_ExactlyOneXROriginExists()
        {
            var origins = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
            Assert.AreEqual(1, origins.Length, "There must be exactly one XROrigin in the scene.");
            Assert.IsTrue(origins[0].gameObject.activeInHierarchy, "XROrigin GameObject must be active.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test02_ExactlyOneMainCameraAndAudioListener()
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            int mainCameraCount = 0;
            foreach (var cam in cameras)
            {
                if (cam.CompareTag("MainCamera"))
                {
                    mainCameraCount++;
                }
            }
            Assert.AreEqual(1, mainCameraCount, "There must be exactly one Camera tagged MainCamera.");

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            Assert.AreEqual(1, listeners.Length, "There must be exactly one AudioListener in the scene.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test03_ExactlyOneXRInteractionManager()
        {
            var managers = Object.FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None);
            Assert.AreEqual(1, managers.Length, "There must be exactly one XRInteractionManager.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test04_ControllersAndInteractorsConfigured()
        {
            var directInteractors = Object.FindObjectsByType<XRDirectInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var rayInteractors = Object.FindObjectsByType<XRRayInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var nearFarInteractors = Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int directOrNearFarCount = directInteractors.Length + nearFarInteractors.Length;
            Assert.GreaterOrEqual(directOrNearFarCount, 2, "There must be direct/near-far interactors for both hands.");

            int rayCount = rayInteractors.Length + nearFarInteractors.Length;
            Assert.GreaterOrEqual(rayCount, 2, "There must be ray interactors available for UI interaction.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test05_LocomotionProvidersConfiguredWithoutConflict()
        {
            var continuousMoves = Object.FindObjectsByType<ContinuousMoveProvider>(FindObjectsSortMode.None);
            Assert.AreEqual(1, continuousMoves.Length, "ContinuousMoveProvider must be present for smooth locomotion.");
            Assert.Greater(continuousMoves[0].moveSpeed, 0f, "Move speed must be greater than zero.");

            var snapTurns = Object.FindObjectsByType<SnapTurnProvider>(FindObjectsSortMode.None);
            Assert.AreEqual(1, snapTurns.Length, "SnapTurnProvider must be present for snap turning.");
            Assert.Greater(snapTurns[0].turnAmount, 0f, "Snap turn amount must be positive.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test06_DirectGrabbableObjectsConfiguredWithPhysics()
        {
            var grabbables = Object.FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(grabbables.Length, 2, "At least 2 grabbable test objects must exist on the workbench.");

            foreach (var grab in grabbables)
            {
                var rb = grab.GetComponent<Rigidbody>();
                Assert.IsNotNull(rb, $"Grabbable object {grab.name} must have a Rigidbody attached.");
                // Free objects (not docked in a placement bay or mounted apparatus) must not be kinematic
                if (grab.GetComponent<FinalOhmsLaw.Electrical.BatteryComponent>() == null && grab.GetComponentInParent<FinalOhmsLaw.Interaction.RheostatKnob>() == null)
                {
                    Assert.IsFalse(rb.isKinematic, $"Grabbable object {grab.name} Rigidbody should not be kinematic by default.");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test07_RayUIInteractionSystemConfigured()
        {
            var uiRaycasters = Object.FindObjectsByType<TrackedDeviceGraphicRaycaster>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(uiRaycasters.Length, 1, "World-space Canvas must have TrackedDeviceGraphicRaycaster for ray interaction.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test08_XRDeviceSimulatorConfigured()
        {
            var simulator = Object.FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(simulator.Length, 1, "XR Device Simulator must be present and active for testing in Play Mode.");
            yield return null;
        }
    }
}
