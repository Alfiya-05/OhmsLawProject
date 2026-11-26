using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace FinalOhmsLaw.XR
{
    /// <summary>
    /// Runtime diagnostics for VR controller tracking, input actions, and interaction events on Meta Quest 3S.
    /// Provides concise status logging on startup and state changes without spamming every frame.
    /// </summary>
    public class VRInteractionDiagnostics : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool logOnStateChangeOnly = true;

        [Header("Monitored Actions")]
        [SerializeField] private InputActionReference leftSelectAction;
        [SerializeField] private InputActionReference rightSelectAction;
        [SerializeField] private InputActionReference leftActivateAction;
        [SerializeField] private InputActionReference rightActivateAction;

        private XRInteractionManager m_Manager;
        private bool m_LeftSelectState;
        private bool m_RightSelectState;
        private bool m_LeftActivateState;
        private bool m_RightActivateState;

        private void Start()
        {
            m_Manager = FindFirstObjectByType<XRInteractionManager>();
            Debug.Log($"[VRDiagnostics] XRInteractionManager: {(m_Manager != null ? m_Manager.name + " (Active)" : "NOT FOUND")}");

            // Check Input Devices
            var inputDevices = InputSystem.devices;
            int xrDeviceCount = 0;
            foreach (var dev in inputDevices)
            {
                if (dev is TrackedDevice)
                {
                    xrDeviceCount++;
                    Debug.Log($"[VRDiagnostics] Detected XR Device: {dev.displayName} ({dev.layout}, {dev.path})");
                }
            }
            Debug.Log($"[VRDiagnostics] Total Tracked XR Devices: {xrDeviceCount}");

            // Subscribe to select events on all interactors
            var allInteractors = FindObjectsByType<XRBaseInputInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var interactor in allInteractors)
            {
                interactor.selectEntered.AddListener(OnSelectEntered);
                interactor.selectExited.AddListener(OnSelectExited);
                Debug.Log($"[VRDiagnostics] Monitoring Interactor: {interactor.name} ({interactor.GetType().Name})");
            }
        }

        private void OnDestroy()
        {
            var allInteractors = FindObjectsByType<XRBaseInputInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var interactor in allInteractors)
            {
                interactor.selectEntered.RemoveListener(OnSelectEntered);
                interactor.selectExited.RemoveListener(OnSelectExited);
            }
        }

        private void Update()
        {
            if (!logOnStateChangeOnly) return;

            CheckActionChange(leftSelectAction, ref m_LeftSelectState, "Left Grip (Select)");
            CheckActionChange(rightSelectAction, ref m_RightSelectState, "Right Grip (Select)");
            CheckActionChange(leftActivateAction, ref m_LeftActivateState, "Left Trigger (Activate)");
            CheckActionChange(rightActivateAction, ref m_RightActivateState, "Right Trigger (Activate)");
        }

        private void CheckActionChange(InputActionReference actionRef, ref bool currentState, string label)
        {
            if (actionRef == null || actionRef.action == null) return;
            var action = actionRef.action;

            bool isPressed = action.IsPressed();
            if (isPressed != currentState)
            {
                currentState = isPressed;
                float val = 0f;
                try { val = action.ReadValue<float>(); } catch { val = isPressed ? 1f : 0f; }
                Debug.Log($"[VRDiagnostics] {label} State Changed: {(isPressed ? "PRESSED" : "RELEASED")} (Value: {val:F2})");
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            Debug.Log($"[VRDiagnostics] [SELECT ENTER] Interactor: {args.interactorObject.transform.name} -> Grabbed: {args.interactableObject.transform.name}");
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            Debug.Log($"[VRDiagnostics] [SELECT EXIT] Interactor: {args.interactorObject.transform.name} -> Released: {args.interactableObject.transform.name}");
        }
    }
}
