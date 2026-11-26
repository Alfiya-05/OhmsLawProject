using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Electrical
{
    [RequireComponent(typeof(Rigidbody))]
    public class BatteryComponent : MonoBehaviour
    {
        public const float MinVoltage = 0.0f;
        public const float MaxVoltage = 12.0f;
        public const float VoltageStep = 0.5f;

        [Header("Electrical Specifications")]
        [SerializeField] private float voltage = 5.0f; // Default 5V DC supply

        [Header("Terminals")]
        [SerializeField] private TerminalSocket positiveTerminal;
        [SerializeField] private TerminalSocket negativeTerminal;

        [Header("Bay Placement")]
        [SerializeField] private bool isInstalledInBay = true;

        public float Voltage => voltage;
        public TerminalSocket PositiveTerminal
        {
            get
            {
                if (positiveTerminal == null) ResolveTerminals();
                return positiveTerminal;
            }
        }
        public TerminalSocket NegativeTerminal
        {
            get
            {
                if (negativeTerminal == null) ResolveTerminals();
                return negativeTerminal;
            }
        }
        public bool IsInstalledInBay => isInstalledInBay;

        public event Action<bool> OnInstalledStateChanged;
        public event Action<float> OnVoltageChanged;

        private XRGrabInteractable _grabInteractable;
        private Rigidbody _rigidbody;
        private ComponentPlacementSocket _baySocket;

        private void Awake()
        {
            _grabInteractable = GetComponent<XRGrabInteractable>();
            _rigidbody = GetComponent<Rigidbody>();
            if (_grabInteractable != null)
            {
                _grabInteractable.throwOnDetach = false;
                _grabInteractable.selectExited.AddListener(OnBatteryReleased);
            }

            _baySocket = UnityEngine.Object.FindFirstObjectByType<ComponentPlacementSocket>();
            ResolveTerminals();
            RemoveLegacyBatteryControls();
        }

        public void RemoveLegacyBatteryControls()
        {
            string[] legacyNames = { "Voltage_Display_Text", "Button_Voltage_Plus", "Button_Voltage_Minus" };
            foreach (var childName in legacyNames)
            {
                var child = transform.Find(childName);
                if (child != null)
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
        }

        public void IncreaseVoltage()
        {
            SetVoltage(voltage + VoltageStep);
        }

        public void DecreaseVoltage()
        {
            SetVoltage(voltage - VoltageStep);
        }

        public void SetVoltage(float newVoltage)
        {
            float clamped = Mathf.Clamp(Mathf.Round(newVoltage * 1000f) / 1000f, MinVoltage, MaxVoltage);
            bool changed = !Mathf.Approximately(voltage, clamped);
            voltage = clamped;

            if (changed)
            {
                Debug.Log($"[BatteryComponent] Voltage adjusted to {voltage:F2} V");
                OnVoltageChanged?.Invoke(voltage);
            }
        }

        private void ResolveTerminals()
        {
            if (positiveTerminal == null || negativeTerminal == null)
            {
                var sockets = UnityEngine.Object.FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
                foreach (var s in sockets)
                {
                    if (s.TerminalId == "Term_Battery_Pos" || s.name == "Term_Battery_Pos") positiveTerminal = s;
                    if (s.TerminalId == "Term_Battery_Neg" || s.name == "Term_Battery_Neg") negativeTerminal = s;
                }
            }
        }

        private void OnDestroy()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.selectExited.RemoveListener(OnBatteryReleased);
            }
        }

        public void SetupTerminals(TerminalSocket posTerm, TerminalSocket negTerm)
        {
            positiveTerminal = posTerm;
            negativeTerminal = negTerm;
        }

        public void SetInstalledState(bool installed)
        {
            if (isInstalledInBay == installed) return;
            isInstalledInBay = installed;
            OnInstalledStateChanged?.Invoke(isInstalledInBay);
            Debug.Log($"[BatteryComponent] Battery is installed in bay: {isInstalledInBay}");
        }

        private void OnBatteryReleased(SelectExitEventArgs args)
        {
            if (_baySocket == null)
            {
                _baySocket = UnityEngine.Object.FindFirstObjectByType<ComponentPlacementSocket>();
            }

            if (_baySocket != null && (_baySocket.CurrentPlacedObject == null || _baySocket.CurrentPlacedObject == gameObject) && _baySocket.IsWithinSnapDistance(transform.position))
            {
                _baySocket.PlaceComponent(gameObject);
            }
            else
            {
                if (isInstalledInBay)
                {
                    SetInstalledState(false);
                }
            }
        }
    }
}
