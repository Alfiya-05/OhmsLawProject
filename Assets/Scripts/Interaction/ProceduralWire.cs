using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.Interaction
{
    public enum WireState
    {
        Stored,     // State A: resting in wire storage tray
        Held,       // State B: grabbed by VR controller (either wire body or plug)
        Connected   // State C: one or both plugs docked in sockets
    }

    [RequireComponent(typeof(LineRenderer))]
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BoxCollider))]
    public class ProceduralWire : MonoBehaviour
    {
        [Header("Endpoints")]
        [SerializeField] private WirePlug plugA;
        [SerializeField] private WirePlug plugB;

        [Header("Appearance")]
        [SerializeField] private Material wireMaterial;
        [SerializeField] private Color wireColor = Color.red;
        [SerializeField] private float wireRadius = 0.007f; // 7mm
        [SerializeField] private int segmentCount = 24;
        [SerializeField] private float sagFactor = 0.20f;
        [SerializeField] private float maxCableLength = 0.72f;

        public WirePlug PlugA => plugA;
        public WirePlug PlugB => plugB;
        public Color WireColor => wireColor;
        public Material WireMaterial => wireMaterial;
        public bool IsFullyConnected => plugA != null && plugA.IsConnected && plugB != null && plugB.IsConnected;
        public bool IsAnyConnected => (plugA != null && plugA.IsConnected) || (plugB != null && plugB.IsConnected);
        public bool IsGrabbed => _isGrabbed;
        public bool IsLocked => isLocked;
        public float MaxCableLength => maxCableLength;

        [Header("Lock State")]
        [SerializeField] private bool isLocked = false;

        public void SetMaxCableLength(float length)
        {
            maxCableLength = Mathf.Max(0.2f, length);
        }

        public WireState CurrentState
        {
            get
            {
                if (_isGrabbed || (plugA != null && plugA.IsGrabbed) || (plugB != null && plugB.IsGrabbed))
                    return WireState.Held;
                if (IsFullyConnected || (plugA != null && plugA.IsConnected) || (plugB != null && plugB.IsConnected))
                    return WireState.Connected;
                return WireState.Stored;
            }
        }

        public event Action OnConnectionChanged;
        public event Action<bool> OnLockStateChanged;

        private LineRenderer _lineRenderer;
        private XRGrabInteractable _grabInteractable;
        private Rigidbody _rigidbody;
        private BoxCollider _wireCollider;

        private Vector3[] _curvePoints;
        private Vector3 _lastPosA;
        private Vector3 _lastPosB;
        private bool _isGrabbed = false;
        private Vector3 _offsetA;
        private Vector3 _offsetB;

        public static float GetTableSurfaceY(float x, float z)
        {
            // Workstation bounds: X in [-1.20, 1.20], Z in [0.20, 1.40]
            if (x >= -1.20f && x <= 1.20f && z >= 0.20f && z <= 1.40f)
            {
                // Voltmeter cabinet & elevated deck (X: [-0.22, 0.22], Z: [0.95, 1.25])
                if (x >= -0.22f && x <= 0.22f && z >= 0.95f && z <= 1.25f)
                {
                    if (x >= -0.16f && x <= 0.16f && z >= 0.98f && z <= 1.20f)
                        return 1.060f; // Top of voltmeter enclosure
                    return 0.960f;     // Voltmeter elevated shelf
                }

                // Battery Power Supply chassis (X: [-0.80, -0.50], Z: [0.68, 0.92])
                if (x >= -0.80f && x <= -0.50f && z >= 0.68f && z <= 0.92f)
                    return 1.040f;

                // Switch Base (X: [-0.46, -0.24], Z: [0.68, 0.92])
                if (x >= -0.46f && x <= -0.24f && z >= 0.68f && z <= 0.92f)
                    return 0.950f;

                // Fixed Resistor (X: [-0.14, 0.14], Z: [0.70, 0.90])
                if (x >= -0.14f && x <= 0.14f && z >= 0.70f && z <= 0.90f)
                    return 0.965f;

                // Rheostat (X: [0.20, 0.50], Z: [0.70, 0.92])
                if (x >= 0.20f && x <= 0.50f && z >= 0.70f && z <= 0.92f)
                    return 0.985f;

                // Ammeter Cabinet (X: [0.55, 0.85], Z: [0.68, 0.92])
                if (x >= 0.55f && x <= 0.85f && z >= 0.68f && z <= 0.92f)
                    return 1.040f;

                // Wire caddy tray (X: [-0.50, 0.50], Z: [0.35, 0.53])
                if (x >= -0.50f && x <= 0.50f && z >= 0.35f && z <= 0.53f)
                    return 0.928f;

                // General tabletop
                return 0.910f;
            }
            return 0.0f; // Floor level
        }

        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            _grabInteractable = GetComponent<XRGrabInteractable>();
            _rigidbody = GetComponent<Rigidbody>();
            _wireCollider = GetComponent<BoxCollider>();
            _curvePoints = new Vector3[segmentCount];

            FindPlugsIfMissing();
            SetupPhysicsProperties();
            SetupGrabInteractable();
            SetupLineRenderer();
        }

        private void OnEnable()
        {
            FindPlugsIfMissing();
            if (_lineRenderer != null)
            {
                _lineRenderer.enabled = true;
            }
            UpdateWireCurve(true);
        }

        private void Start()
        {
            FindPlugsIfMissing();
            SetupLineRenderer();
            UpdateLockState();
            UpdateWireCurve(true);
        }

        private void FindPlugsIfMissing()
        {
            if (plugA != null && plugB != null) return;

            var allPlugs = UnityEngine.Object.FindObjectsByType<WirePlug>(FindObjectsSortMode.None);
            foreach (var p in allPlugs)
            {
                if (p.ParentWire == this)
                {
                    if (plugA == null && (p.name.EndsWith("PlugA") || p.PlugId.EndsWith("A") || p.name.Contains("_PlugA"))) plugA = p;
                    else if (plugB == null && (p.name.EndsWith("PlugB") || p.PlugId.EndsWith("B") || p.name.Contains("_PlugB"))) plugB = p;
                }
            }

            if (plugA == null || plugB == null)
            {
                string wireName = gameObject.name;
                foreach (var p in allPlugs)
                {
                    if (plugA == null && p.name == $"{wireName}_PlugA") plugA = p;
                    else if (plugB == null && p.name == $"{wireName}_PlugB") plugB = p;
                }
            }
        }

        private void SetupPhysicsProperties()
        {
            if (_rigidbody != null)
            {
                _rigidbody.mass = 0.20f;
                _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                _rigidbody.linearDamping = 3.0f;
                _rigidbody.angularDamping = 3.0f;
                _rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                _rigidbody.isKinematic = false;
                _rigidbody.useGravity = true;
            }

            if (_wireCollider != null)
            {
                _wireCollider.size = new Vector3(0.05f, 0.04f, 0.12f);
                _wireCollider.center = Vector3.zero;
            }
        }

        private void SetupGrabInteractable()
        {
            if (_grabInteractable == null) return;
            _grabInteractable.movementType = XRBaseInteractable.MovementType.Instantaneous;
            _grabInteractable.throwOnDetach = false;
            _grabInteractable.selectEntered.AddListener(OnWireGrabbed);
            _grabInteractable.selectExited.AddListener(OnWireReleased);
        }

        private void OnDestroy()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.selectEntered.RemoveListener(OnWireGrabbed);
                _grabInteractable.selectExited.RemoveListener(OnWireReleased);
            }
        }

        public void Setup(WirePlug a, WirePlug b, Color col)
        {
            plugA = a;
            plugB = b;
            wireColor = col;

            if (plugA != null)
            {
                plugA.Initialize(this, plugA.PlugId, col);
                var colA = plugA.GetComponent<Collider>();
                if (colA != null && _wireCollider != null)
                {
                    Physics.IgnoreCollision(_wireCollider, colA, true);
                }
            }

            if (plugB != null)
            {
                plugB.Initialize(this, plugB.PlugId, col);
                var colB = plugB.GetComponent<Collider>();
                if (colB != null && _wireCollider != null)
                {
                    Physics.IgnoreCollision(_wireCollider, colB, true);
                }
            }

            SetupLineRenderer();
            UpdateWireCurve(true);
        }

        private void SetupLineRenderer()
        {
            if (_lineRenderer == null) return;
            _lineRenderer.enabled = true;
            _lineRenderer.positionCount = segmentCount;
            float thickness = Mathf.Clamp(wireRadius * 2f, 0.008f, 0.012f);
            _lineRenderer.startWidth = thickness;
            _lineRenderer.endWidth = thickness;
            _lineRenderer.widthMultiplier = 1.0f;
            _lineRenderer.alignment = LineAlignment.View;
            _lineRenderer.useWorldSpace = true;
            _lineRenderer.numCapVertices = 4;
            _lineRenderer.numCornerVertices = 4;

            // 1. If serialized wireMaterial is set, ensure it is assigned to lineRenderer
            if (wireMaterial != null && _lineRenderer.sharedMaterial != wireMaterial)
            {
                _lineRenderer.sharedMaterial = wireMaterial;
            }

            // 2. Check if LineRenderer already has a valid non-default material
            Material activeMat = _lineRenderer.sharedMaterial;
            bool needsMaterial = (activeMat == null || activeMat.name.Contains("Default") || activeMat.shader == null || !activeMat.shader.isSupported);

            if (needsMaterial)
            {
                Shader uShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (uShader == null) uShader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (uShader == null) uShader = Shader.Find("Universal Render Pipeline/Lit");
                if (uShader == null) uShader = Shader.Find("Unlit/Color");
                if (uShader == null)
                {
                    var mr = UnityEngine.Object.FindFirstObjectByType<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null) uShader = mr.sharedMaterial.shader;
                }

                if (uShader != null)
                {
                    activeMat = new Material(uShader);
                    activeMat.name = $"WireMat_{wireColor}";
                    _lineRenderer.material = activeMat;
                }
            }

            // 3. Apply color via MaterialPropertyBlock AND material properties (BaseColor & Color)
            var mpb = new MaterialPropertyBlock();
            _lineRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", wireColor);
            mpb.SetColor("_Color", wireColor);
            _lineRenderer.SetPropertyBlock(mpb);

            if (activeMat != null)
            {
                if (activeMat.HasProperty("_BaseColor")) activeMat.SetColor("_BaseColor", wireColor);
                if (activeMat.HasProperty("_Color")) activeMat.SetColor("_Color", wireColor);
                if (activeMat.HasProperty("_Smoothness")) activeMat.SetFloat("_Smoothness", 0.5f);
            }
        }

        private void OnWireGrabbed(SelectEnterEventArgs args)
        {
            if (isLocked) return;
            SetGrabbed(true);
        }

        private void OnWireReleased(SelectExitEventArgs args)
        {
            if (isLocked)
            {
                _isGrabbed = false;
                return;
            }
            SetGrabbed(false);
        }

        public void SetGrabbed(bool grabbed)
        {
            if (grabbed && isLocked) return;
            _isGrabbed = grabbed;

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }

            TerminalSocket.HighlightTargetsForWire(this, grabbed);

            if (grabbed)
            {
                if (plugA != null)
                {
                    _offsetA = plugA.transform.position - transform.position;
                }
                if (plugB != null)
                {
                    _offsetB = plugB.transform.position - transform.position;
                }
            }
            else
            {
                if (plugA != null && !plugA.IsConnected)
                {
                    var rbA = plugA.GetComponent<Rigidbody>();
                    if (rbA != null)
                    {
                        rbA.linearVelocity = Vector3.zero;
                        rbA.angularVelocity = Vector3.zero;
                    }
                }

                if (plugB != null && !plugB.IsConnected)
                {
                    var rbB = plugB.GetComponent<Rigidbody>();
                    if (rbB != null)
                    {
                        rbB.linearVelocity = Vector3.zero;
                        rbB.angularVelocity = Vector3.zero;
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (plugA == null || plugB == null) return;

            Vector3 posA = plugA.transform.position;
            Vector3 posB = plugB.transform.position;

            // State B (Held via Central Wire Grab Handle):
            if (_isGrabbed && !isLocked)
            {
                // Plug A movement and pull-to-detach
                if (!plugA.IsConnected && !plugA.IsGrabbed)
                {
                    Vector3 targetPosA = transform.position + _offsetA;
                    float minYA = GetTableSurfaceY(targetPosA.x, targetPosA.z) + 0.025f;
                    if (targetPosA.y < minYA) targetPosA.y = minYA;

                    plugA.transform.position = targetPosA;
                    var rbA = plugA.GetComponent<Rigidbody>();
                    if (rbA != null)
                    {
                        rbA.linearVelocity = Vector3.zero;
                        rbA.angularVelocity = Vector3.zero;
                    }
                }
                else if (plugA.IsConnected && plugA.ConnectedSocket != null)
                {
                    float dist = Vector3.Distance(transform.position, plugA.ConnectedSocket.AttachPoint.position);
                    if (dist > 0.28f)
                    {
                        plugA.DetachFromSocket();
                        _offsetA = plugA.transform.position - transform.position;
                    }
                }

                // Plug B movement and pull-to-detach
                if (!plugB.IsConnected && !plugB.IsGrabbed)
                {
                    Vector3 targetPosB = transform.position + _offsetB;
                    float minYB = GetTableSurfaceY(targetPosB.x, targetPosB.z) + 0.025f;
                    if (targetPosB.y < minYB) targetPosB.y = minYB;

                    plugB.transform.position = targetPosB;
                    var rbB = plugB.GetComponent<Rigidbody>();
                    if (rbB != null)
                    {
                        rbB.linearVelocity = Vector3.zero;
                        rbB.angularVelocity = Vector3.zero;
                    }
                }
                else if (plugB.IsConnected && plugB.ConnectedSocket != null)
                {
                    float dist = Vector3.Distance(transform.position, plugB.ConnectedSocket.AttachPoint.position);
                    if (dist > 0.28f)
                    {
                        plugB.DetachFromSocket();
                        _offsetB = plugB.transform.position - transform.position;
                    }
                }
            }
            else
            {
                // Maximum Cable Length Constraint:
                // If user holds plugA, and plugB is resting unconnected, dragging plugA past max distance drags plugB
                float currentDist = Vector3.Distance(posA, posB);
                if (currentDist > maxCableLength)
                {
                    if (plugA.IsGrabbed && !plugB.IsGrabbed && !plugB.IsConnected)
                    {
                        Vector3 pullDir = (posA - posB).normalized;
                        Vector3 targetPosB = posA - pullDir * maxCableLength;
                        float minYB = GetTableSurfaceY(targetPosB.x, targetPosB.z) + 0.025f;
                        if (targetPosB.y < minYB) targetPosB.y = minYB;
                        plugB.transform.position = targetPosB;
                        var rbB = plugB.GetComponent<Rigidbody>();
                        if (rbB != null) rbB.linearVelocity = Vector3.zero;
                    }
                    else if (plugB.IsGrabbed && !plugA.IsGrabbed && !plugA.IsConnected)
                    {
                        Vector3 pullDir = (posB - posA).normalized;
                        Vector3 targetPosA = posB - pullDir * maxCableLength;
                        float minYA = GetTableSurfaceY(targetPosA.x, targetPosA.z) + 0.025f;
                        if (targetPosA.y < minYA) targetPosA.y = minYA;
                        plugA.transform.position = targetPosA;
                        var rbA = plugA.GetComponent<Rigidbody>();
                        if (rbA != null) rbA.linearVelocity = Vector3.zero;
                    }
                    else if (!isLocked && plugA.IsConnected && plugB.IsGrabbed)
                    {
                        // Pull-to-detach plugA from terminal if student walks too far away
                        if (currentDist > maxCableLength + 0.12f)
                        {
                            plugA.DetachFromSocket();
                        }
                    }
                    else if (!isLocked && plugB.IsConnected && plugA.IsGrabbed)
                    {
                        // Pull-to-detach plugB from terminal if student walks too far away
                        if (currentDist > maxCableLength + 0.12f)
                        {
                            plugB.DetachFromSocket();
                        }
                    }
                    else if (plugA.IsGrabbed && plugB.IsGrabbed)
                    {
                        // Both plugs held simultaneously: prevent stretching beyond maxCableLength
                        Vector3 center = (posA + posB) * 0.5f;
                        Vector3 dir = (posA - posB).normalized;
                        plugA.transform.position = center + dir * (maxCableLength * 0.5f);
                        plugB.transform.position = center - dir * (maxCableLength * 0.5f);
                    }
                }

                // Update Central Wire Collider & Transform along the cable span
                Vector3 midPoint = (posA + posB) * 0.5f;
                float minMidY = GetTableSurfaceY(midPoint.x, midPoint.z) + 0.020f;
                if (midPoint.y < minMidY) midPoint.y = minMidY;

                // Move wire transform smoothly without accumulating downward velocity
                if (_rigidbody != null)
                {
                    _rigidbody.linearVelocity = Vector3.zero;
                    _rigidbody.angularVelocity = Vector3.zero;
                    _rigidbody.MovePosition(midPoint);
                }
                else
                {
                    transform.position = midPoint;
                }

                // Orient and scale the BoxCollider along the cable span
                Vector3 span = posB - posA;
                float spanDist = span.magnitude;
                if (spanDist > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(span.normalized, Vector3.up);
                }

                if (_wireCollider != null)
                {
                    float colLength = Mathf.Clamp(spanDist * 0.70f, 0.08f, 0.70f);
                    _wireCollider.size = new Vector3(0.045f, 0.035f, colLength);
                    _wireCollider.center = Vector3.zero;
                }
            }
        }

        private void LateUpdate()
        {
            if (plugA == null || plugB == null) return;

            Vector3 posA = plugA.transform.position;
            Vector3 posB = plugB.transform.position;

            if ((posA - _lastPosA).sqrMagnitude > 0.00001f || (posB - _lastPosB).sqrMagnitude > 0.00001f || _isGrabbed)
            {
                UpdateWireCurve(false);
                _lastPosA = posA;
                _lastPosB = posB;
            }
        }

        public void UpdateWireCurve(bool force)
        {
            if (plugA == null || plugB == null)
            {
                FindPlugsIfMissing();
            }
            if (plugA == null || plugB == null || _lineRenderer == null) return;

            if (_curvePoints == null || _curvePoints.Length != segmentCount)
            {
                _curvePoints = new Vector3[segmentCount];
            }

            _lineRenderer.enabled = true;
            _lineRenderer.positionCount = segmentCount;

            Vector3 p0 = plugA.transform.position;
            Vector3 p3 = plugB.transform.position;

            float dist = Vector3.Distance(p0, p3);

            // Exit tangents point upward along plug handle (+up)
            Vector3 dirA = plugA.transform.up;
            Vector3 dirB = plugB.transform.up;

            if (dirA.y < 0.2f) dirA = Vector3.up;
            if (dirB.y < 0.2f) dirB = Vector3.up;

            // When wire is stretched near maxCableLength, tangent length reduces slightly so it straightens naturally
            float stretchRatio = Mathf.Clamp01(dist / maxCableLength);
            float tangentLength = Mathf.Lerp(Mathf.Clamp(dist * 0.25f, 0.03f, 0.15f), 0.02f, stretchRatio * 0.7f);

            // Slack calculation:
            // If dist is small relative to maxCableLength, wire has more slack/sag.
            // If dist is near maxCableLength, sag approaches 0.
            float slack = Mathf.Max(0f, maxCableLength - dist);
            float naturalSag = Mathf.Clamp(slack * 0.30f + dist * 0.05f, 0.01f, 0.22f);

            float avgX = (p0.x + p3.x) * 0.5f;
            float avgZ = (p0.z + p3.z) * 0.5f;
            float tableSurfaceY = GetTableSurfaceY(avgX, avgZ);
            float clearance = Mathf.Min(p0.y, p3.y) - tableSurfaceY;

            float maxAllowableSag = Mathf.Max(0f, clearance - 0.015f);
            float effectiveSag = Mathf.Min(naturalSag, maxAllowableSag);

            Vector3 p1 = p0 + dirA * tangentLength + Vector3.down * effectiveSag;
            Vector3 p2 = p3 + dirB * tangentLength + Vector3.down * effectiveSag;

            for (int i = 0; i < segmentCount; i++)
            {
                float t = (float)i / (segmentCount - 1);
                Vector3 pt = CalculateCubicBezier(p0, p1, p2, p3, t);

                // Absolute collision guarantee:
                // No point of the cable curve can EVER penetrate below the tabletop or tray surface!
                float surfaceUnderPt = GetTableSurfaceY(pt.x, pt.z) + wireRadius;
                if (pt.y < surfaceUnderPt)
                {
                    pt.y = surfaceUnderPt;
                }

                _curvePoints[i] = pt;
            }

            _lineRenderer.SetPositions(_curvePoints);
            _lastPosA = p0;
            _lastPosB = p3;
        }

        private Vector3 CalculateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            Vector3 p = uuu * p0;
            p += 3f * uu * t * p1;
            p += 3f * u * tt * p2;
            p += ttt * p3;
            return p;
        }

        public bool IsCorrectlyConnected()
        {
            if (plugA == null || plugB == null) return false;
            if (!plugA.IsConnected || !plugB.IsConnected) return false;

            var socketA = plugA.ConnectedSocket;
            var socketB = plugB.ConnectedSocket;
            if (socketA == null || socketB == null || socketA == socketB) return false;

            // Both sockets must list this wire as compatible
            if (!socketA.IsCompatibleWith(plugA) || !socketB.IsCompatibleWith(plugB))
            {
                return false;
            }

            // Validate the exact intended terminal pair for this wire colour/name
            return IsValidTerminalPair(gameObject.name, socketA.TerminalId, socketB.TerminalId);
        }

        private static bool IsValidTerminalPair(string wireName, string idA, string idB)
        {
            if (string.IsNullOrEmpty(wireName) || string.IsNullOrEmpty(idA) || string.IsNullOrEmpty(idB))
                return false;

            switch (wireName)
            {
                case "Wire_1_Red":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Battery_Pos",
                        s => s == "Term_Switch_In");

                case "Wire_2_Orange":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Switch_Out",
                        s => s == "Term_Resistor_A" || s == "Term_Resistor_A2" || s == "Term_Circuit_In");

                case "Wire_4_Blue":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Ammeter_Pos",
                        s => s == "Term_Resistor_B" || s == "Term_Resistor_B2" || s == "Term_Circuit_Out");

                case "Wire_5_Black":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Ammeter_Neg",
                        s => s == "Term_Battery_Neg");

                case "Wire_6_Purple":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Voltmeter_Pos",
                        s => s == "Term_Resistor_A2" || s == "Term_Resistor_A");

                case "Wire_7_Cyan":
                    return MatchesPair(idA, idB,
                        s => s == "Term_Voltmeter_Neg",
                        s => s == "Term_Resistor_B2" || s == "Term_Resistor_B");

                default:
                    return false;
            }
        }

        private static bool MatchesPair(string idA, string idB, Func<string, bool> matchFirst, Func<string, bool> matchSecond)
        {
            return (matchFirst(idA) && matchSecond(idB)) || (matchFirst(idB) && matchSecond(idA));
        }

        public void UpdateLockState()
        {
            bool shouldLock = IsCorrectlyConnected();
            SetLocked(shouldLock);
        }

        public void SetLocked(bool locked)
        {
            bool changed = (isLocked != locked);
            isLocked = locked;
            if (isLocked)
            {
                _isGrabbed = false;
            }

            ApplyLockToInteractables(isLocked);

            if (changed)
            {
                Debug.Log($"[ProceduralWire] '{gameObject.name}' lock state changed -> {(isLocked ? "LOCKED" : "UNLOCKED")}");
                OnLockStateChanged?.Invoke(isLocked);
            }
        }

        private void ApplyLockToInteractables(bool locked)
        {
            if (_grabInteractable == null) _grabInteractable = GetComponent<XRGrabInteractable>();
            if (_grabInteractable != null)
            {
                _grabInteractable.enabled = !locked;
            }

            if (plugA != null) plugA.SetLocked(locked);
            if (plugB != null) plugB.SetLocked(locked);
        }

        public void SetGuidanceHighlight(bool active)
        {
            if (_lineRenderer == null) _lineRenderer = GetComponent<LineRenderer>();
            if (_lineRenderer == null) return;

            float baseThickness = Mathf.Clamp(wireRadius * 2f, 0.008f, 0.012f);
            float thickness = active ? baseThickness * 1.35f : baseThickness;
            _lineRenderer.startWidth = thickness;
            _lineRenderer.endWidth = thickness;

            var mpb = new MaterialPropertyBlock();
            _lineRenderer.GetPropertyBlock(mpb);
            Color c = active ? Color.Lerp(wireColor, Color.white, 0.35f) : wireColor;
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            _lineRenderer.SetPropertyBlock(mpb);
        }

        public void OnPlugStateChanged()
        {
            UpdateLockState();
            UpdateWireCurve(true);
            OnConnectionChanged?.Invoke();
        }
    }
}
