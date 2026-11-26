using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Interaction
{
    public class SwitchLever : MonoBehaviour
    {
        [Header("Hinge Motion")]
        [SerializeField] private Transform leverPivot;
        [SerializeField] private Vector3 rotationAxis = Vector3.right;
        [SerializeField] private float closedAngle = 0f;
        [SerializeField] private float openAngle = 50f;
        [SerializeField] private float snapSpeed = 12f;

        [Header("State")]
        [SerializeField] private bool isClosed = false; // Default OFF per PRD rule!

        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer statusIndicatorRenderer;
        [SerializeField] private Color onColor = new Color(0.1f, 0.9f, 0.2f);
        [SerializeField] private Color offColor = new Color(0.9f, 0.15f, 0.1f);

        [Header("Interaction Sockets")]
        [SerializeField] private TerminalSocket terminalIn;
        [SerializeField] private TerminalSocket terminalOut;

        public bool IsClosed => isClosed;
        public TerminalSocket TerminalIn => terminalIn;
        public TerminalSocket TerminalOut => terminalOut;

        public event Action<bool> OnSwitchStateChanged;

        private float _currentAngle;
        private float _targetAngle;
        private XRSimpleInteractable _interactable;
        private Material _indicatorMat;

        private void Awake()
        {
            if (leverPivot == null) leverPivot = transform;

            _targetAngle = isClosed ? closedAngle : openAngle;
            _currentAngle = _targetAngle;
            ApplyRotation(_currentAngle);

            _interactable = GetComponentInChildren<XRSimpleInteractable>();
            if (_interactable == null)
            {
                _interactable = gameObject.AddComponent<XRSimpleInteractable>();
            }

            _interactable.selectEntered.AddListener(OnInteract);

            if (statusIndicatorRenderer != null)
            {
                _indicatorMat = statusIndicatorRenderer.material;
                UpdateIndicatorVisual();
            }
        }

        public void SetupTerminals(TerminalSocket inTerm, TerminalSocket outTerm)
        {
            terminalIn = inTerm;
            terminalOut = outTerm;
        }

        private void OnInteract(SelectEnterEventArgs args)
        {
            ToggleSwitch();
        }

        public void ToggleSwitch()
        {
            SetSwitchState(!isClosed);
        }

        public void SetSwitchState(bool closed)
        {
            if (isClosed == closed) return;

            isClosed = closed;
            _targetAngle = isClosed ? closedAngle : openAngle;

            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetSwitchClackClip(), transform.position, 0.8f);
            UpdateIndicatorVisual();

            OnSwitchStateChanged?.Invoke(isClosed);
            Debug.Log($"[SwitchLever] Switch is now: {(isClosed ? "CLOSED (ON)" : "OPEN (OFF)")}");
        }

        private void Update()
        {
            if (Mathf.Abs(_currentAngle - _targetAngle) > 0.1f)
            {
                _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, snapSpeed * 100f * Time.deltaTime);
                ApplyRotation(_currentAngle);
            }
        }

        private void ApplyRotation(float angle)
        {
            if (leverPivot != null)
            {
                leverPivot.localRotation = Quaternion.AngleAxis(angle, rotationAxis);
            }
        }

        private void UpdateIndicatorVisual()
        {
            if (_indicatorMat != null)
            {
                _indicatorMat.color = isClosed ? onColor : offColor;
                if (_indicatorMat.HasProperty("_EmissionColor"))
                {
                    _indicatorMat.SetColor("_EmissionColor", (isClosed ? onColor : offColor) * 0.7f);
                    _indicatorMat.EnableKeyword("_EMISSION");
                }
            }
        }

        private void OnDestroy()
        {
            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnInteract);
            }
            if (_indicatorMat != null)
            {
                Destroy(_indicatorMat);
            }
        }
    }
}
