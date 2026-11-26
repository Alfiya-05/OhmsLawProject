using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using FinalOhmsLaw.Audio;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Electrical
{
    public class ResistorStationController : MonoBehaviour
    {
        public static ResistorStationController Instance { get; private set; }

        [Header("Station Slots")]
        [SerializeField] private List<ResistorSlot> holderSlots = new List<ResistorSlot>();
        [SerializeField] private ResistorSlot parkingSlot;
        [SerializeField] private ResistorSlot circuitInstallationSlot;
        [SerializeField] private ResistorSlot mainCircuitSlot;

        [Header("Resistors")]
        [SerializeField] private List<InterchangeableResistor> allResistors = new List<InterchangeableResistor>();

        [Header("Interaction State")]
        [SerializeField] private InterchangeableResistor heldResistor = null;
        [SerializeField] private Transform holdAttachPoint;

        [Header("Runtime Diagnostics (Play Mode)")]
        [SerializeField] private bool showDiagnostics = true;

        public IReadOnlyList<ResistorSlot> HolderSlots => holderSlots;
        public ResistorSlot ParkingSlot => parkingSlot;
        public ResistorSlot CircuitInstallationSlot => circuitInstallationSlot;
        public ResistorSlot MainCircuitSlot => mainCircuitSlot;
        public IReadOnlyList<InterchangeableResistor> AllResistors => allResistors;
        public InterchangeableResistor HeldResistor => heldResistor;
        public bool IsHoldingResistor => heldResistor != null;
        public bool IsWaitingForGripRelease => _waitingForGripRelease;
        public bool IsTransitioning => _isTransitioning;

        public event Action<InterchangeableResistor> OnResistorSelected;
        public event Action<InterchangeableResistor, ResistorSlot> OnResistorPlacedInSlot;

        // Hover tracking
        private ResistorSlot _hoveredSlot = null;
        private InterchangeableResistor _hoveredResistor = null;
        private Transform _hoveringInteractorTransform = null;
        private IXRSelectInteractor _hoveringInteractor = null;

        // Input tracking for Grip (Select) debouncing and release gating
        private InputAction _gripAction;
        private int _lastGripFrame = -1;
        private float _lastInteractionTimestamp = -10f;
        private const float InteractionDebounceSeconds = 0.25f;
        private bool _prevRightGrip = false;
        private bool _prevLeftGrip = false;
        private bool _waitingForGripRelease = false;
        private bool _isTransitioning = false;
        private float _lastInputDetectedTime = -10f;
        private string _lastInputDetectedSource = "None";
        private string _lastInteractionResult = "READY";

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) Destroy(this);

            if (holdAttachPoint == null)
            {
                var attachObj = new GameObject("ResistorHoldAttach");
                attachObj.transform.SetParent(transform, false);
                attachObj.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                holdAttachPoint = attachObj.transform;
            }

            if (mainCircuitSlot == null)
            {
                var fixedRes = UnityEngine.Object.FindFirstObjectByType<FixedResistorComponent>();
                if (fixedRes != null)
                {
                    fixedRes.ResolveSlot();
                    mainCircuitSlot = fixedRes.Slot;
                }
            }

            // Auto-resolve slots in scene
            var allSlotsInScene = UnityEngine.Object.FindObjectsByType<ResistorSlot>(FindObjectsSortMode.None);
            foreach (var s in allSlotsInScene)
            {
                if (s == null) continue;
                if (s.Type == ResistorSlotType.Parking && parkingSlot == null) parkingSlot = s;
                else if (s.Type == ResistorSlotType.CircuitInstallation)
                {
                    if (s.SlotName == "Main_Circuit_Slot" && mainCircuitSlot == null) mainCircuitSlot = s;
                    else if (circuitInstallationSlot == null) circuitInstallationSlot = s;
                }
            }

            // Auto-resolve resistors in scene
            var allResInScene = UnityEngine.Object.FindObjectsByType<InterchangeableResistor>(FindObjectsSortMode.None);
            foreach (var r in allResInScene)
            {
                if (r != null && !allResistors.Contains(r))
                {
                    allResistors.Add(r);
                }
            }

            SetupGripInputAction();
            SetupInteractables();
        }

        private void Start()
        {
            ConfigureInteractors();
        }

        private void OnEnable()
        {
            _gripAction?.Enable();
            ConfigureInteractors();
        }

        private void OnDisable()
        {
            _gripAction?.Disable();
        }

        private void OnDestroy()
        {
            if (_gripAction != null)
            {
                _gripAction.Dispose();
                _gripAction = null;
            }
        }

        public void ConfigureInteractors()
        {
            var rayInteractors = UnityEngine.Object.FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None);
            foreach (var ri in rayInteractors)
            {
                if (ri == null) continue;
                ri.raycastTriggerInteraction = QueryTriggerInteraction.Collide;
            }
        }

        private void SetupGripInputAction()
        {
            if (_gripAction == null)
            {
                _gripAction = new InputAction("ResistorGrip", InputActionType.Button);

                // Meta Quest Touch / Quest 3S Touch Plus Grip bindings
                _gripAction.AddBinding("<QuestTouchPlusController>{RightHand}/gripButton");
                _gripAction.AddBinding("<QuestTouchPlusController>{LeftHand}/gripButton");
                _gripAction.AddBinding("<OculusTouchController>{RightHand}/gripButton");
                _gripAction.AddBinding("<OculusTouchController>{LeftHand}/gripButton");
                _gripAction.AddBinding("<XRController>{RightHand}/gripButton");
                _gripAction.AddBinding("<XRController>{LeftHand}/gripButton");

                // Continuous grip axis with press threshold
                _gripAction.AddBinding("<QuestTouchPlusController>{RightHand}/grip").WithInteraction("press(pressPoint=0.2)");
                _gripAction.AddBinding("<QuestTouchPlusController>{LeftHand}/grip").WithInteraction("press(pressPoint=0.2)");
                _gripAction.AddBinding("<OculusTouchController>{RightHand}/grip").WithInteraction("press(pressPoint=0.2)");
                _gripAction.AddBinding("<OculusTouchController>{LeftHand}/grip").WithInteraction("press(pressPoint=0.2)");
                _gripAction.AddBinding("<XRController>{RightHand}/grip").WithInteraction("press(pressPoint=0.2)");
                _gripAction.AddBinding("<XRController>{LeftHand}/grip").WithInteraction("press(pressPoint=0.2)");

                // Desktop / Play Mode editor fallbacks
                _gripAction.AddBinding("<Keyboard>/g");
            }
        }

        private void Update()
        {
            // Debounce / Release Gating: Require physical Grip release before permitting another resistor interaction
            if (_waitingForGripRelease)
            {
                if (!IsAnyGripPhysicallyHeld())
                {
                    _waitingForGripRelease = false;
                }
            }
            else if ((_hoveredResistor != null || _hoveredSlot != null) && !IsInteractorBusyWithWireOrPlug(_hoveringInteractor))
            {
                // Fallback polling ONLY when hovering a resistor or slot and NOT interacting with a wire/plug
                if (_lastGripFrame != Time.frameCount && CheckDirectGripInput())
                {
                    HandleGripInput(_hoveringInteractorTransform, _hoveringInteractor);
                }
            }
        }

        public bool IsAnyGripPhysicallyHeld()
        {
            if (_gripAction != null)
            {
                try
                {
                    float val = _gripAction.ReadValue<float>();
                    if (val > 0.15f) return true;
                }
                catch { }
            }

            var rightHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            if (rightHand.isValid)
            {
                if (rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool rightBtn) && rightBtn)
                    return true;
                if (rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float rightAxis) && rightAxis > 0.15f)
                    return true;
            }

            var leftHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
            if (leftHand.isValid)
            {
                if (leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool leftBtn) && leftBtn)
                    return true;
                if (leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float leftAxis) && leftAxis > 0.15f)
                    return true;
            }

            if (Keyboard.current != null && Keyboard.current.gKey.isPressed) return true;

            return false;
        }

        private bool CheckDirectGripInput()
        {
            if (_gripAction != null && _gripAction.WasPressedThisFrame())
            {
                _lastInputDetectedSource = "GripAction.WasPressedThisFrame";
                return true;
            }

            var rightHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            if (rightHand.isValid && rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool rightPressed))
            {
                if (rightPressed && !_prevRightGrip)
                {
                    _prevRightGrip = true;
                    _lastInputDetectedSource = "XRNode.RightHand.gripButton";
                    return true;
                }
                if (!rightPressed) _prevRightGrip = false;
            }

            var leftHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
            if (leftHand.isValid && leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool leftPressed))
            {
                if (leftPressed && !_prevLeftGrip)
                {
                    _prevLeftGrip = true;
                    _lastInputDetectedSource = "XRNode.LeftHand.gripButton";
                    return true;
                }
                if (!leftPressed) _prevLeftGrip = false;
            }

            return false;
        }

        public void ResetGripReleaseGate()
        {
            _waitingForGripRelease = false;
        }

        private bool IsInteractorBusyWithWireOrPlug(IXRSelectInteractor interactor)
        {
            if (interactor == null) return false;

            foreach (var sel in interactor.interactablesSelected)
            {
                if (sel is Component comp &&
                    (comp.GetComponent<WirePlug>() != null || comp.GetComponent<ProceduralWire>() != null))
                {
                    return true;
                }
            }

            if (interactor is IXRHoverInteractor hoverInteractor)
            {
                foreach (var hov in hoverInteractor.interactablesHovered)
                {
                    if (hov is XRGrabInteractable grab &&
                        (grab.GetComponent<WirePlug>() != null || grab.GetComponent<ProceduralWire>() != null))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void HandleGripInput(Transform interactorTransform = null, IXRSelectInteractor interactor = null)
        {
            if (_waitingForGripRelease) return;
            if (_isTransitioning) return;
            if (Time.time - _lastInteractionTimestamp < InteractionDebounceSeconds) return;
            if (_lastGripFrame == Time.frameCount) return;
            if (IsInteractorBusyWithWireOrPlug(interactor)) return;

            _lastGripFrame = Time.frameCount;
            _lastInputDetectedTime = Time.time;
            _lastInteractionTimestamp = Time.time;
            _waitingForGripRelease = true;

            OnGripAction(interactorTransform, interactor);
        }

        private void ResolveHoveredTargets(out ResistorSlot resolvedSlot, out InterchangeableResistor resolvedRes, out Transform interactorTransform)
        {
            resolvedSlot = _hoveredSlot;
            resolvedRes = _hoveredResistor;
            interactorTransform = _hoveringInteractorTransform;

            if (resolvedSlot != null || resolvedRes != null) return;

            var interactors = UnityEngine.Object.FindObjectsByType<XRBaseInputInteractor>(FindObjectsSortMode.None);
            foreach (var interactor in interactors)
            {
                if (interactor == null || !interactor.isActiveAndEnabled) continue;
                if (IsInteractorBusyWithWireOrPlug(interactor)) continue;

                foreach (var h in interactor.interactablesHovered)
                {
                    if (h is XRSimpleInteractable simple)
                    {
                        var res = simple.GetComponent<InterchangeableResistor>();
                        if (res != null)
                        {
                            resolvedRes = res;
                            interactorTransform = interactor.transform;
                            return;
                        }
                        var slot = simple.GetComponent<ResistorSlot>();
                        if (slot != null)
                        {
                            resolvedSlot = slot;
                            interactorTransform = interactor.transform;
                            return;
                        }
                    }
                }
            }
        }

        public void OnGripAction(Transform interactorTransform = null, IXRSelectInteractor interactor = null)
        {
            if (_isTransitioning) return;
            if (IsInteractorBusyWithWireOrPlug(interactor)) return;

            ResolveHoveredTargets(out var targetSlot, out var targetRes, out var detectedTransform);
            var transformToUse = interactorTransform != null ? interactorTransform : detectedTransform;

            if (heldResistor != null)
            {
                // PLACEMENT MODE
                if (targetSlot != null)
                {
                    GripSlot(targetSlot, transformToUse);
                }
                else if (targetRes != null && targetRes != heldResistor)
                {
                    GripResistor(targetRes, transformToUse);
                }
                else
                {
                    _lastInteractionResult = "AIM AT A SLOT TO PLACE";
                }
            }
            else
            {
                // PICKUP MODE
                if (targetRes != null)
                {
                    GripResistor(targetRes, transformToUse);
                }
                else if (targetSlot != null)
                {
                    GripSlot(targetSlot, transformToUse);
                }
                else
                {
                    _lastInteractionResult = "AIM AT A RESISTOR TO PICK UP";
                }
            }
        }

        public void RegisterSlots(List<ResistorSlot> holders, ResistorSlot parking, ResistorSlot circuitSlot)
        {
            holderSlots = holders;
            parkingSlot = parking;
            circuitInstallationSlot = circuitSlot;
            SetupInteractables();
        }

        public void RegisterResistors(List<InterchangeableResistor> resistors)
        {
            allResistors = resistors;
            SetupInteractables();
        }

        private void SetupInteractables()
        {
            // Resistors and Slots respond to GRIP (XRI Select) via target-specific XRSimpleInteractable.
            // Wires and banana plugs keep their separate XRGrabInteractable components untouched.
            int defaultLayerMask = InteractionLayerMask.GetMask("Default");

            foreach (var slot in GetAllSlots())
            {
                if (slot == null) continue;
                var interactable = slot.GetComponent<XRSimpleInteractable>();
                if (interactable == null)
                {
                    interactable = slot.gameObject.AddComponent<XRSimpleInteractable>();
                }

                interactable.interactionLayers = defaultLayerMask;

                var col = slot.GetComponent<Collider>();
                if (col != null && !interactable.colliders.Contains(col))
                {
                    interactable.colliders.Add(col);
                }

                interactable.selectEntered.RemoveAllListeners();
                interactable.selectExited.RemoveAllListeners();
                interactable.activated.RemoveAllListeners();
                interactable.firstHoverEntered.RemoveAllListeners();
                interactable.lastHoverExited.RemoveAllListeners();

                // Grip (Select) event in XRI 3.x
                interactable.selectEntered.AddListener((args) =>
                {
                    _hoveredSlot = slot;
                    _hoveringInteractorTransform = args?.interactorObject?.transform;
                    _hoveringInteractor = args?.interactorObject;
                    _lastInputDetectedSource = "XRI.selectEntered(Slot)";
                    HandleGripInput(args?.interactorObject?.transform, args?.interactorObject);
                });

                // Hover tracking & visual highlight
                interactable.firstHoverEntered.AddListener((args) =>
                {
                    _hoveredSlot = slot;
                    _hoveringInteractorTransform = args?.interactorObject?.transform;
                    _hoveringInteractor = args?.interactorObject as IXRSelectInteractor;
                    slot.SetHighlight(true);
                });

                interactable.lastHoverExited.AddListener((args) =>
                {
                    if (_hoveredSlot == slot)
                    {
                        _hoveredSlot = null;
                        if (_hoveredResistor == null)
                        {
                            _hoveringInteractorTransform = null;
                            _hoveringInteractor = null;
                        }
                    }
                    slot.SetHighlight(false);
                });
            }

            foreach (var res in allResistors)
            {
                if (res == null) continue;
                var interactable = res.GetComponent<XRSimpleInteractable>();
                if (interactable == null)
                {
                    interactable = res.gameObject.AddComponent<XRSimpleInteractable>();
                }

                interactable.interactionLayers = defaultLayerMask;

                var col = res.GetComponent<Collider>();
                if (col != null && !interactable.colliders.Contains(col))
                {
                    interactable.colliders.Add(col);
                }

                interactable.selectEntered.RemoveAllListeners();
                interactable.selectExited.RemoveAllListeners();
                interactable.activated.RemoveAllListeners();
                interactable.firstHoverEntered.RemoveAllListeners();
                interactable.lastHoverExited.RemoveAllListeners();

                // Grip (Select) event in XRI 3.x
                interactable.selectEntered.AddListener((args) =>
                {
                    if (heldResistor != res)
                    {
                        _hoveredResistor = res;
                    }
                    _hoveringInteractorTransform = args?.interactorObject?.transform;
                    _hoveringInteractor = args?.interactorObject;
                    _lastInputDetectedSource = "XRI.selectEntered(Resistor)";
                    HandleGripInput(args?.interactorObject?.transform, args?.interactorObject);
                });

                // Hover tracking: do not track hover if this resistor is currently held
                interactable.firstHoverEntered.AddListener((args) =>
                {
                    if (heldResistor != res)
                    {
                        _hoveredResistor = res;
                        _hoveringInteractorTransform = args?.interactorObject?.transform;
                        _hoveringInteractor = args?.interactorObject as IXRSelectInteractor;
                    }
                });

                interactable.lastHoverExited.AddListener((args) =>
                {
                    if (_hoveredResistor == res)
                    {
                        _hoveredResistor = null;
                        if (_hoveredSlot == null)
                        {
                            _hoveringInteractorTransform = null;
                            _hoveringInteractor = null;
                        }
                    }
                });
            }
        }

        private IEnumerable<ResistorSlot> GetAllSlots()
        {
            if (holderSlots != null)
            {
                foreach (var h in holderSlots) if (h != null) yield return h;
            }
            if (parkingSlot != null) yield return parkingSlot;
            if (circuitInstallationSlot != null) yield return circuitInstallationSlot;
            if (mainCircuitSlot != null && mainCircuitSlot != circuitInstallationSlot) yield return mainCircuitSlot;
        }

        public void GripResistor(InterchangeableResistor res, Transform interactorTransform = null)
        {
            if (res == null || _isTransitioning) return;

            if (heldResistor == null)
            {
                PickUpResistor(res, interactorTransform);
            }
            else if (heldResistor == res)
            {
                if (parkingSlot != null && parkingSlot.IsEmpty)
                {
                    PlaceHeldResistor(parkingSlot);
                }
            }
            else
            {
                _lastInteractionResult = "SLOT OCCUPIED";
                PlayFailFeedback();
            }
        }

        public void GripSlot(ResistorSlot slot, Transform interactorTransform = null)
        {
            if (slot == null || _isTransitioning) return;

            if (heldResistor != null)
            {
                if (slot.IsEmpty)
                {
                    PlaceHeldResistor(slot);
                }
                else
                {
                    _lastInteractionResult = $"SLOT {slot.SlotName} IS OCCUPIED";
                    PlayFailFeedback();
                }
            }
            else
            {
                if (!slot.IsEmpty)
                {
                    PickUpResistor(slot.OccupyingResistor, interactorTransform);
                }
            }
        }

        public void PickUpResistor(InterchangeableResistor res, Transform interactorTransform = null)
        {
            if (res == null || _isTransitioning) return;
            if (res.State == ResistorState.Placing) return;

            _isTransitioning = true;
            try
            {
                var oldSlot = res.CurrentSlot;
                if (oldSlot != null)
                {
                    oldSlot.RemoveResistor();
                }

                heldResistor = res;
                res.SetState(ResistorState.Held);

                var rb = res.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.constraints = RigidbodyConstraints.FreezeAll;
                    rb.interpolation = RigidbodyInterpolation.None;
                    rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                }

                // Disable held resistor collider and interactable so it does not block controller raycasts
                var col = res.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                var interactable = res.GetComponent<XRSimpleInteractable>();
                if (interactable != null) interactable.enabled = false;

                if (_hoveredResistor == res)
                {
                    _hoveredResistor = null;
                    if (_hoveredSlot == null)
                    {
                        _hoveringInteractorTransform = null;
                        _hoveringInteractor = null;
                    }
                }

                if (interactorTransform != null)
                {
                    res.transform.SetParent(interactorTransform, true);
                    res.transform.localPosition = new Vector3(0f, 0f, 0.12f);
                    res.transform.localRotation = Quaternion.identity;
                }
                else if (holdAttachPoint != null)
                {
                    res.transform.SetParent(holdAttachPoint, true);
                    res.transform.localPosition = Vector3.zero;
                    res.transform.localRotation = Quaternion.identity;
                }

                Physics.SyncTransforms();

                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), res.transform.position, 0.6f);
                OnResistorSelected?.Invoke(res);

                _lastInteractionResult = $"PICKED UP {res.name} ({res.Resistance}Ω)";

                if (oldSlot == circuitInstallationSlot || oldSlot == mainCircuitSlot)
                {
                    NotifyCircuitEngine();
                }
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public bool PlaceHeldResistor(ResistorSlot slot)
        {
            if (_isTransitioning) return false;
            if (heldResistor == null || slot == null || !slot.IsEmpty)
            {
                _lastInteractionResult = slot != null && !slot.IsEmpty ? $"SLOT {slot.SlotName} OCCUPIED" : "NO HELD RESISTOR";
                PlayFailFeedback();
                return false;
            }

            _isTransitioning = true;
            var placing = heldResistor;
            try
            {
                placing.transform.SetParent(null, true);
                heldResistor = null;

                bool placed = slot.TryPlace(placing);
                if (placed)
                {
                    var col = placing.GetComponent<Collider>();
                    if (col != null) col.enabled = true;
                    var interactable = placing.GetComponent<XRSimpleInteractable>();
                    if (interactable != null) interactable.enabled = true;

                    ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), placing.transform.position, 0.8f);
                    OnResistorPlacedInSlot?.Invoke(placing, slot);

                    _lastInteractionResult = $"PLACED {placing.name} in {slot.SlotName}";

                    if (slot == circuitInstallationSlot || slot == mainCircuitSlot)
                    {
                        NotifyCircuitEngine();
                    }
                    return true;
                }
                else
                {
                    heldResistor = placing;
                    _lastInteractionResult = $"FAILED TO PLACE in {slot.SlotName}";
                    PlayFailFeedback();
                    return false;
                }
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public void SetMainCircuitSlot(ResistorSlot slot)
        {
            mainCircuitSlot = slot;
            SetupInteractables();
        }

        public void RegisterResistor(InterchangeableResistor res)
        {
            if (res != null && !allResistors.Contains(res))
            {
                allResistors.Add(res);
                SetupInteractables();
            }
        }

        public void ClearHeldResistor()
        {
            if (heldResistor != null)
            {
                var col = heldResistor.GetComponent<Collider>();
                if (col != null) col.enabled = true;
                var interactable = heldResistor.GetComponent<XRSimpleInteractable>();
                if (interactable != null) interactable.enabled = true;
                heldResistor = null;
            }
        }

        private void NotifyCircuitEngine()
        {
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine != null)
            {
                engine.EvaluateCircuit();
            }
        }

        private void PlayFailFeedback()
        {
            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetSwitchClackClip(), transform.position, 0.4f);
        }

        private void OnGUI()
        {
            if (!showDiagnostics) return;

            GUI.color = Color.white;
            var rect = new Rect(20, 20, 440, 260);
            GUI.Box(rect, "=== RESISTOR VR INTERACTION DIAGNOSTICS ===");

            var labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            bool gripActive = Time.time - _lastInputDetectedTime < 0.35f;
            labelStyle.normal.textColor = gripActive ? Color.green : (_waitingForGripRelease ? new Color(1f, 0.6f, 0f) : Color.white);
            string gripStatusStr = gripActive ? $"PRESSED ({_lastInputDetectedSource})" : (_waitingForGripRelease ? "WAITING FOR RELEASE" : "IDLE");
            GUI.Label(new Rect(30, 45, 420, 22), $"Grip State: {gripStatusStr}", labelStyle);

            labelStyle.normal.textColor = _isTransitioning ? Color.magenta : Color.gray;
            GUI.Label(new Rect(30, 70, 420, 22), $"Transition Lock: {(_isTransitioning ? "LOCKED (Moving)" : "UNLOCKED (Ready)")}", labelStyle);

            labelStyle.normal.textColor = _hoveredResistor != null ? Color.cyan : Color.gray;
            GUI.Label(new Rect(30, 95, 420, 22), $"Hover Resistor: {(_hoveredResistor != null ? $"{_hoveredResistor.name} [{_hoveredResistor.State}]" : "None")}", labelStyle);

            labelStyle.normal.textColor = _hoveredSlot != null ? Color.yellow : Color.gray;
            GUI.Label(new Rect(30, 120, 420, 22), $"Hover Slot: {(_hoveredSlot != null ? _hoveredSlot.SlotName : "None")}", labelStyle);

            labelStyle.normal.textColor = heldResistor != null ? Color.magenta : Color.white;
            GUI.Label(new Rect(30, 145, 420, 22), $"Held Resistor: {(heldResistor != null ? $"{heldResistor.name} ({heldResistor.Resistance}Ω) [{heldResistor.State}]" : "None")}", labelStyle);

            labelStyle.normal.textColor = Color.green;
            GUI.Label(new Rect(30, 175, 420, 22), $"Last Result: {_lastInteractionResult}", labelStyle);

            var hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Italic
            };
            hintStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            GUI.Label(new Rect(30, 205, 420, 20), "Grip: Pick/Place Resistors & Grab Wires", hintStyle);
            GUI.Label(new Rect(30, 225, 420, 20), "Single Action per Grip Press (Full Release Required)", hintStyle);
        }
    }
}
