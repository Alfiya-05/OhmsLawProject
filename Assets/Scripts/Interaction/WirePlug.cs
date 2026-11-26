using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.Interaction
{
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class WirePlug : MonoBehaviour
    {
        [Header("Plug Identity")]
        [SerializeField] private string plugId = "Plug_A";
        [SerializeField] private ProceduralWire parentWire;
        [SerializeField] private Color plugColor = Color.red;

        [Header("State")]
        [SerializeField] private TerminalSocket connectedSocket;

        public string PlugId => plugId;
        public ProceduralWire ParentWire => parentWire;
        public TerminalSocket ConnectedSocket => connectedSocket;
        public bool IsConnected => connectedSocket != null;
        public bool IsGrabbed => _isGrabbed;
        public bool IsLocked => parentWire != null && parentWire.IsLocked;

        public event Action<TerminalSocket> OnConnectedToSocket;
        public event Action<TerminalSocket> OnDisconnectedFromSocket;

        private XRGrabInteractable _grabInteractable;
        private Rigidbody _rigidbody;
        private CapsuleCollider _capsuleCollider;
        private TerminalSocket _hoveredSocket;
        private bool _isGrabbed = false;

        private void Awake()
        {
            _grabInteractable = GetComponent<XRGrabInteractable>();
            _rigidbody = GetComponent<Rigidbody>();
            _capsuleCollider = GetComponent<CapsuleCollider>();

            connectedSocket = null;

            SetupPhysics();
            SetupGrabInteractable();
        }

        private void Start()
        {
            UpdateHandleVisual();
        }

        public void UpdateHandleVisual()
        {
            var handle = transform.Find("InsulatorHandle");
            if (handle != null)
            {
                var mr = handle.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    var mpb = new MaterialPropertyBlock();
                    mr.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", plugColor);
                    mpb.SetColor("_Color", plugColor);
                    mr.SetPropertyBlock(mpb);

                    if (mr.sharedMaterial != null)
                    {
                        if (mr.sharedMaterial.HasProperty("_BaseColor")) mr.sharedMaterial.SetColor("_BaseColor", plugColor);
                        if (mr.sharedMaterial.HasProperty("_Color")) mr.sharedMaterial.SetColor("_Color", plugColor);
                    }
                }
            }
        }

        private void SetupPhysics()
        {
            if (_rigidbody != null)
            {
                _rigidbody.mass = 0.15f;
                _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                _rigidbody.linearDamping = 3.0f;
                _rigidbody.angularDamping = 3.0f;
                _rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                _rigidbody.isKinematic = connectedSocket != null;
                _rigidbody.useGravity = connectedSocket == null;
            }

            if (_capsuleCollider != null)
            {
                _capsuleCollider.radius = 0.014f;
                _capsuleCollider.height = 0.060f;
                _capsuleCollider.center = new Vector3(0f, 0.005f, 0f);
                _capsuleCollider.direction = 1; // Y axis
            }
        }

        private void SetupGrabInteractable()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.movementType = XRBaseInteractable.MovementType.Instantaneous;
                _grabInteractable.throwOnDetach = false;
                _grabInteractable.selectEntered.AddListener(OnGrabbed);
                _grabInteractable.selectExited.AddListener(OnReleased);
            }
        }

        public void Initialize(ProceduralWire wire, string id, Color color)
        {
            parentWire = wire;
            plugId = id;
            plugColor = color;
            UpdateHandleVisual();
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (IsLocked) return;
            SetGrabbed(true);
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (IsLocked)
            {
                _isGrabbed = false;
                return;
            }
            SetGrabbed(false);

            // Check if we can snap to a hovered socket or nearest socket in snap range
            if (_hoveredSocket != null && _hoveredSocket.IsWithinSnapDistance(transform.position))
            {
                SnapToSocket(_hoveredSocket);
            }
            else
            {
                var nearby = FindNearbySocket(transform.position, 0.08f);
                if (nearby != null)
                {
                    SnapToSocket(nearby);
                }
                else
                {
                    // Released freely on table or in tray
                    if (connectedSocket != null)
                    {
                        DetachFromSocket();
                    }
                    if (_rigidbody != null)
                    {
                        _rigidbody.isKinematic = false;
                        _rigidbody.useGravity = true;
                        _rigidbody.linearVelocity = Vector3.zero;
                        _rigidbody.angularVelocity = Vector3.zero;
                    }
                }
            }
        }

        public void SetGrabbed(bool grabbed)
        {
            if (grabbed && IsLocked) return;
            _isGrabbed = grabbed;
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }

            if (grabbed && connectedSocket != null)
            {
                DetachFromSocket();
            }

            TerminalSocket.HighlightTargetsForWire(parentWire, grabbed);
        }

        private void FixedUpdate()
        {
            // Table elevation safety clamp:
            // When plug is free (not connected and not held), ensure it stays above the table surface
            if (!IsConnected && !_isGrabbed)
            {
                Vector3 currentPos = transform.position;
                float minSurfaceY = ProceduralWire.GetTableSurfaceY(currentPos.x, currentPos.z) + 0.025f;
                if (currentPos.y < minSurfaceY)
                {
                    currentPos.y = minSurfaceY;
                    transform.position = currentPos;
                    if (_rigidbody != null && _rigidbody.linearVelocity.y < 0f)
                    {
                        _rigidbody.linearVelocity = new Vector3(_rigidbody.linearVelocity.x, 0f, _rigidbody.linearVelocity.z);
                    }
                }
            }
        }

        public void SetLocked(bool locked)
        {
            if (_grabInteractable == null) _grabInteractable = GetComponent<XRGrabInteractable>();
            if (_grabInteractable != null)
            {
                _grabInteractable.enabled = !locked;
            }

            if (locked)
            {
                _isGrabbed = false;
                if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
                if (_rigidbody != null)
                {
                    _rigidbody.linearVelocity = Vector3.zero;
                    _rigidbody.angularVelocity = Vector3.zero;
                    _rigidbody.isKinematic = true;
                    _rigidbody.useGravity = false;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isGrabbed || IsLocked) return;
            var socket = other.GetComponent<TerminalSocket>();
            if (socket != null && (!socket.IsFull || socket.ContainsPlug(this)))
            {
                _hoveredSocket = socket;
                socket.OnPlugHoverEnter(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var socket = other.GetComponent<TerminalSocket>();
            if (socket != null && socket == _hoveredSocket)
            {
                socket.OnPlugHoverExit(this);
                _hoveredSocket = null;
            }
        }

        public bool SnapToSocket(TerminalSocket socket, bool force = false)
        {
            if (socket == null) return false;
            if (!force && IsLocked) return false;

            if (connectedSocket != null && connectedSocket != socket)
            {
                connectedSocket.Disconnect(false, force);
            }

            connectedSocket = socket;
            bool ok = socket.TryConnect(this, force);
            if (!ok)
            {
                connectedSocket = null;
                return false;
            }

            // Snap transform into socket attach point (supports primary or secondary stacked position)
            transform.position = socket.GetSnapPosition(this);
            transform.rotation = socket.AttachPoint.rotation;

            if (_rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
            }

            OnConnectedToSocket?.Invoke(socket);
            if (parentWire != null)
            {
                parentWire.OnPlugStateChanged();
            }
            return true;
        }

        public void DetachFromSocket(bool force = false)
        {
            if (connectedSocket == null) return;
            if (!force && IsLocked)
            {
                Debug.LogWarning($"[WirePlug] Detach blocked: {name} is locked in {connectedSocket.TerminalId}.");
                return;
            }

            var oldSocket = connectedSocket;
            connectedSocket = null;
            oldSocket.DisconnectPlug(this, false, force);

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.useGravity = true;
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }

            OnDisconnectedFromSocket?.Invoke(oldSocket);
            if (parentWire != null)
            {
                parentWire.OnPlugStateChanged();
            }
        }

        public void OnSocketDisconnected()
        {
            connectedSocket = null;
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.useGravity = true;
            }

            if (parentWire != null)
            {
                parentWire.OnPlugStateChanged();
            }
        }

        private TerminalSocket FindNearbySocket(Vector3 position, float radius)
        {
            var hits = Physics.OverlapSphere(position, radius);
            TerminalSocket best = null;
            float bestDist = float.MaxValue;

            foreach (var h in hits)
            {
                var s = h.GetComponent<TerminalSocket>();
                if (s != null && (!s.IsConnected || s.CurrentPlug == this))
                {
                    float d = Vector3.Distance(s.AttachPoint.position, position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = s;
                    }
                }
            }
            return best;
        }

        private void OnDestroy()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.selectEntered.RemoveListener(OnGrabbed);
                _grabInteractable.selectExited.RemoveListener(OnReleased);
            }
        }
    }
}
