using System;
using UnityEngine;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Interaction
{
    public class RheostatKnob : MonoBehaviour
    {
        [Header("Resistance Limits")]
        [SerializeField] private float minResistance = 10f;
        [SerializeField] private float maxResistance = 100f;
        [SerializeField] private float defaultResistance = 20f;

        [Header("Mechanical Dial")]
        [SerializeField] private Transform knobTransform;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private float maxAngle = 270f;

        [Header("Readout")]
        [SerializeField] private TMP_Text readoutText;

        [Header("Terminals")]
        [SerializeField] private TerminalSocket terminalIn;
        [SerializeField] private TerminalSocket terminalOut;
        [SerializeField] private TerminalSocket terminalOut2;

        public float Resistance { get; private set; }
        public float MinResistance => minResistance;
        public float MaxResistance => maxResistance;
        public TerminalSocket TerminalIn => terminalIn;
        public TerminalSocket TerminalOut => terminalOut;
        public TerminalSocket TerminalOut2
        {
            get
            {
                if (terminalOut2 == null)
                {
                    ResolveTerminals();
                }
                return terminalOut2 != null ? terminalOut2 : terminalOut;
            }
        }

        public XRSimpleInteractable SimpleInteractable
        {
            get
            {
                if (_interactable == null) SetupInteractable();
                return _interactable;
            }
        }
        public XRBaseInteractable Interactable => SimpleInteractable;
        public XRBaseInteractable GrabInteractable => SimpleInteractable;
        public Rigidbody KnobRigidbody
        {
            get
            {
                if (_rigidbody == null) SetupInteractable();
                return _rigidbody;
            }
        }
        public bool IsGrabbed => _isSelected;
        public bool IsSelected => _isSelected;
        public float CurrentAngle => _currentAngle;

        public event Action<float> OnResistanceChanged;

        private float _currentNormalized = 0f; // 0 to 1
        private float _currentAngle = 0f;
        private XRSimpleInteractable _interactable;
        private Rigidbody _rigidbody;
        private float _lastTickResistance = 0f;

        private bool _isSelected = false;
        private IXRSelectInteractor _currentInteractor;
        private Vector3 _lastInteractorPos;
        private Quaternion _lastInteractorRot;
        private Vector3 _initialKnobLocalPos;
        private Quaternion _initialKnobLocalRot;

        private void Awake()
        {
            if (knobTransform == null)
            {
                var child = transform.Find("AdjustmentKnob");
                if (child != null) knobTransform = child;
                else knobTransform = transform;
            }

            _initialKnobLocalPos = knobTransform.localPosition;
            _initialKnobLocalRot = knobTransform.localRotation;

            SetupInteractable();
            ResolveTerminals();
            SetResistance(defaultResistance);
        }

        public void SetupInteractable()
        {
            var targetObj = knobTransform != null ? knobTransform.gameObject : gameObject;

            // Remove any legacy XRGrabInteractable to ensure the knob never attaches to or follows the VR controller
            var legacyGrab = targetObj.GetComponent<XRGrabInteractable>();
            if (legacyGrab != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(legacyGrab);
                }
                else
                {
                    DestroyImmediate(legacyGrab);
                }
            }

            _rigidbody = targetObj.GetComponent<Rigidbody>();
            if (_rigidbody == null)
            {
                _rigidbody = targetObj.AddComponent<Rigidbody>();
            }
            _rigidbody.mass = 0.5f;
            _rigidbody.useGravity = false;
            _rigidbody.isKinematic = true;
            _rigidbody.constraints = RigidbodyConstraints.FreezeAll;

            _interactable = targetObj.GetComponent<XRSimpleInteractable>();
            if (_interactable == null)
            {
                _interactable = targetObj.AddComponent<XRSimpleInteractable>();
            }

            // Restrict interaction colliders strictly to the physical knob collider
            _interactable.colliders.Clear();
            var col = targetObj.GetComponent<Collider>();
            if (col != null)
            {
                _interactable.colliders.Add(col);
            }

            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.selectExited.RemoveListener(OnSelectExited);
            _interactable.selectEntered.AddListener(OnSelectEntered);
            _interactable.selectExited.AddListener(OnSelectExited);
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            _isSelected = true;
            _currentInteractor = args.interactorObject;
            if (_currentInteractor != null)
            {
                var baseInt = _currentInteractor as XRBaseInteractor;
                Transform tr = (baseInt != null && baseInt.attachTransform != null) ? baseInt.attachTransform : _currentInteractor.transform;
                _lastInteractorPos = tr.position;
                _lastInteractorRot = tr.rotation;
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            _isSelected = false;
            _currentInteractor = null;
        }

        private void Update()
        {
            if (knobTransform != null)
            {
                // Mounting constraint: rigidly preserve mounting position — never detach, translate, or fall off
                knobTransform.localPosition = _initialKnobLocalPos;
            }

            if (_isSelected && _currentInteractor != null && knobTransform != null)
            {
                var baseInt = _currentInteractor as XRBaseInteractor;
                Transform tr = (baseInt != null && baseInt.attachTransform != null) ? baseInt.attachTransform : _currentInteractor.transform;
                Vector3 interactorPos = tr.position;
                Quaternion interactorRot = tr.rotation;
                Vector3 upWorld = transform.TransformDirection(rotationAxis).normalized;
                Vector3 center = knobTransform.position;

                // 1. Controller positioning: tangential/angular sweep around knob center pivot
                Vector3 prevDir = Vector3.ProjectOnPlane(_lastInteractorPos - center, upWorld);
                Vector3 curDir = Vector3.ProjectOnPlane(interactorPos - center, upWorld);
                float sweepDelta = 0f;
                if (prevDir.sqrMagnitude > 0.0001f && curDir.sqrMagnitude > 0.0001f)
                {
                    sweepDelta = Vector3.SignedAngle(prevDir, curDir, upWorld);
                }

                // 2. Controller orientation: wrist rotation/twist around vertical axis
                // 2a. Direct quaternion twist around the knob rotation axis
                Quaternion frameRot = interactorRot * Quaternion.Inverse(_lastInteractorRot);
                Vector3 rotVec = new Vector3(frameRot.x, frameRot.y, frameRot.z);
                float proj = Vector3.Dot(rotVec, upWorld);
                float twistDelta = 2.0f * Mathf.Atan2(proj, frameRot.w) * Mathf.Rad2Deg;
                if (twistDelta > 180f) twistDelta -= 360f;
                else if (twistDelta < -180f) twistDelta += 360f;

                // 2b. Horizontal forward direction sweep (captures wrist roll/yaw when controller is held naturally tilted)
                Vector3 curFwd = Vector3.ProjectOnPlane(interactorRot * Vector3.forward, upWorld);
                Vector3 prevFwd = Vector3.ProjectOnPlane(_lastInteractorRot * Vector3.forward, upWorld);
                float fwdDelta = 0f;
                if (curFwd.sqrMagnitude > 0.01f && prevFwd.sqrMagnitude > 0.01f)
                {
                    fwdDelta = Vector3.SignedAngle(prevFwd, curFwd, upWorld);
                }

                // Pick best wrist rotation representation
                float wristDelta = Mathf.Abs(fwdDelta) > Mathf.Abs(twistDelta) ? fwdDelta : twistDelta;

                // Combine hand sweep and wrist rotation:
                // If hand is very close to pivot center (< 2.5 cm), hand sweep has pole singularity/jitter; use wrist rotation.
                // Otherwise pick the dominant intentional input (sweep or twist).
                float delta = 0f;
                float handDist = curDir.magnitude;
                if (handDist < 0.025f)
                {
                    delta = wristDelta;
                }
                else
                {
                    if (Mathf.Abs(sweepDelta) > 0.02f && Mathf.Abs(wristDelta) > 0.02f && Mathf.Sign(sweepDelta) == Mathf.Sign(wristDelta))
                    {
                        delta = Mathf.Abs(sweepDelta) > Mathf.Abs(wristDelta) ? sweepDelta : wristDelta;
                    }
                    else if (Mathf.Abs(sweepDelta) > 0.02f)
                    {
                        delta = sweepDelta;
                    }
                    else if (Mathf.Abs(wristDelta) > 0.02f)
                    {
                        delta = wristDelta;
                    }
                }

                delta = Mathf.Clamp(delta, -25f, 25f);

                if (Mathf.Abs(delta) > 0.01f)
                {
                    float targetAngle = Mathf.Clamp(_currentAngle + delta, 0f, maxAngle);
                    float newNorm = targetAngle / maxAngle;
                    SetNormalizedValue(newNorm);
                }

                _lastInteractorPos = interactorPos;
                _lastInteractorRot = interactorRot;
            }
        }

        private void ResolveTerminals()
        {
            if (terminalIn == null || terminalOut == null || terminalOut2 == null)
            {
                var sockets = GetComponentsInChildren<TerminalSocket>(true);
                foreach (var s in sockets)
                {
                    if (s.name == "Term_Rheo_In" && terminalIn == null) terminalIn = s;
                    else if (s.name == "Term_Rheo_Out" && terminalOut == null) terminalOut = s;
                    else if (s.name == "Term_Rheo_Out2") terminalOut2 = s;
                }
            }
        }

        public void SetupTerminals(TerminalSocket inTerm, TerminalSocket outTerm, TerminalSocket outTerm2 = null)
        {
            terminalIn = inTerm;
            terminalOut = outTerm;
            terminalOut2 = outTerm2;
        }

        public void SetupReadout(TMP_Text text)
        {
            readoutText = text;
            UpdateReadout();
        }

        public void SetResistance(float r)
        {
            Resistance = Mathf.Clamp(r, minResistance, maxResistance);
            _currentNormalized = (Resistance - minResistance) / (maxResistance - minResistance);
            _currentAngle = _currentNormalized * maxAngle;

            ApplyKnobAngle(_currentAngle);
            UpdateReadout();

            if (Mathf.Abs(Resistance - _lastTickResistance) >= 2f)
            {
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetKnobTickClip(), transform.position, 0.4f);
                _lastTickResistance = Resistance;
            }

            OnResistanceChanged?.Invoke(Resistance);
        }

        public void SetNormalizedValue(float norm)
        {
            norm = Mathf.Clamp01(norm);
            float r = Mathf.Lerp(minResistance, maxResistance, norm);
            SetResistance(r);
        }

        public void RotateKnobDelta(float deltaAngle)
        {
            float targetAngle = Mathf.Clamp(_currentAngle + deltaAngle, 0f, maxAngle);
            SetNormalizedValue(targetAngle / maxAngle);
        }

        private void ApplyKnobAngle(float angle)
        {
            if (knobTransform != null)
            {
                knobTransform.localRotation = _initialKnobLocalRot * Quaternion.AngleAxis(angle, rotationAxis);
            }
        }

        private void UpdateReadout()
        {
            if (readoutText != null)
            {
                readoutText.text = $"{Resistance:F1} Ω";
            }
        }

        private void OnDestroy()
        {
            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnSelectEntered);
                _interactable.selectExited.RemoveListener(OnSelectExited);
            }
        }
    }
}
