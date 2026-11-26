using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Interaction
{
    public enum TerminalPolarity
    {
        Generic,
        Positive,
        Negative
    }

    [RequireComponent(typeof(Collider))]
    public class TerminalSocket : MonoBehaviour
    {
        [Header("Terminal Identity")]
        [SerializeField] private string terminalId = "Terminal_0";
        [SerializeField] private string label = "Term";
        [SerializeField] private TerminalPolarity polarity = TerminalPolarity.Generic;
        [SerializeField] private GameObject parentComponent;

        [Header("Color-Coding & Wire Matching")]
        [SerializeField] private Color primaryColor = new Color(0.85f, 0.7f, 0.2f);
        [SerializeField] private Color secondaryColor = Color.clear;
        [SerializeField] private bool hasSecondaryIndicator = false;
        [SerializeField] private List<string> compatibleWireNames = new List<string>();

        [Header("Connection Settings")]
        [SerializeField] private Transform attachPoint;
        [SerializeField] private float snapDistance = 0.08f;
        [SerializeField] private float detachPullDistance = 0.15f;
        [SerializeField] private int maxPlugs = 2; // Supports piggyback / parallel connections

        [Header("Visual Feedback Renderers")]
        [SerializeField] private MeshRenderer primaryRenderer;
        [SerializeField] private MeshRenderer secondaryRenderer;
        [SerializeField] private Color hoverValidColor = new Color(0.2f, 0.95f, 0.35f);
        [SerializeField] private Color hoverInvalidColor = new Color(0.95f, 0.20f, 0.15f);

        public string TerminalId => terminalId;
        public string Label => label;
        public TerminalPolarity Polarity => polarity;
        public GameObject ParentComponent => parentComponent != null ? parentComponent : (transform.parent != null ? transform.parent.gameObject : gameObject);
        public Transform AttachPoint => attachPoint != null ? attachPoint : transform;
        public int MaxPlugs => maxPlugs;
        public Color PrimaryColor => primaryColor;
        public Color SecondaryColor => secondaryColor;
        public bool HasSecondaryIndicator => hasSecondaryIndicator;
        public IReadOnlyList<string> CompatibleWireNames => compatibleWireNames;

        public WirePlug CurrentPlug => _connectedPlugs.Count > 0 ? _connectedPlugs[0] : null;
        public IReadOnlyList<WirePlug> ConnectedPlugs => _connectedPlugs;
        public bool IsConnected => _connectedPlugs.Count > 0;
        public bool IsFull => _connectedPlugs.Count >= maxPlugs;
        public bool IsGuidanceActive => _isGuidanceActive;
        public bool IsHovered => _isHovered;
        public bool ContainsPlug(WirePlug plug) => plug != null && _connectedPlugs.Contains(plug);

        public event Action<WirePlug> OnPlugConnected;
        public event Action<WirePlug> OnPlugDisconnected;

        private readonly List<WirePlug> _connectedPlugs = new List<WirePlug>();
        private Material _primaryDynamicMat;
        private Material _secondaryDynamicMat;
        private bool _isHovered = false;
        private bool _isGuidanceActive = false;
        private Coroutine _flashRoutine;

        private static readonly List<TerminalSocket> _allSockets = new List<TerminalSocket>();
        public static IReadOnlyList<TerminalSocket> AllSockets => _allSockets;

        private void OnEnable()
        {
            if (!_allSockets.Contains(this)) _allSockets.Add(this);
        }

        private void OnDisable()
        {
            _allSockets.Remove(this);
        }

        private void Awake()
        {
            if (attachPoint == null)
            {
                var existingAttach = transform.Find("AttachPoint");
                if (existingAttach != null)
                {
                    attachPoint = existingAttach;
                }
                else
                {
                    var newAttach = new GameObject("AttachPoint");
                    newAttach.transform.SetParent(transform, false);
                    newAttach.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                    attachPoint = newAttach.transform;
                }
            }

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            SetupMaterials();
            ResetToNormalColors();
        }

        private void SetupMaterials()
        {
            if (primaryRenderer == null)
            {
                primaryRenderer = GetComponentInChildren<MeshRenderer>();
            }

            if (primaryRenderer != null && _primaryDynamicMat == null)
            {
                _primaryDynamicMat = primaryRenderer.material;
                _primaryDynamicMat.EnableKeyword("_EMISSION");
            }

            if (secondaryRenderer != null && _secondaryDynamicMat == null)
            {
                _secondaryDynamicMat = secondaryRenderer.material;
                _secondaryDynamicMat.EnableKeyword("_EMISSION");
            }
        }

        public void SetTerminalInfo(string id, string displayLabel, TerminalPolarity pol, GameObject parentComp = null)
        {
            terminalId = id;
            label = displayLabel;
            polarity = pol;
            if (parentComp != null) parentComponent = parentComp;
        }

        // Backward-compatible overload
        public void Initialize(string id, TerminalPolarity pol, Transform attach, MeshRenderer highlight, int maxConnections = 2)
        {
            Initialize(id, pol, attach, highlight, pol == TerminalPolarity.Positive ? Color.red : (pol == TerminalPolarity.Negative ? Color.black : new Color(0.85f, 0.7f, 0.2f)), null, null, null, maxConnections);
        }

        // Full color-coded initialization
        public void Initialize(string id, TerminalPolarity pol, Transform attach, MeshRenderer primaryRend, Color primColor, List<string> allowedWires, MeshRenderer secRend = null, Color? secColor = null, int maxConnections = 2)
        {
            terminalId = id;
            label = id;
            polarity = pol;
            attachPoint = attach;
            primaryRenderer = primaryRend;
            primaryColor = primColor;
            compatibleWireNames = allowedWires != null ? new List<string>(allowedWires) : new List<string>();
            maxPlugs = maxConnections;

            if (secRend != null && secColor.HasValue)
            {
                secondaryRenderer = secRend;
                secondaryColor = secColor.Value;
                hasSecondaryIndicator = true;
            }
            else
            {
                secondaryRenderer = null;
                secondaryColor = Color.clear;
                hasSecondaryIndicator = false;
            }

            SetupMaterials();
            ResetToNormalColors();
            if (transform.parent != null) parentComponent = transform.parent.gameObject;
        }

        public Vector3 GetSnapPosition(WirePlug plug)
        {
            int index = _connectedPlugs.IndexOf(plug);
            if (index < 0) index = _connectedPlugs.Count;
            // Primary plug docks at attachPoint, secondary piggyback plug docks 0.035m above
            return AttachPoint.position + AttachPoint.up * (index * 0.035f);
        }

        public bool IsCompatibleWith(WirePlug plug)
        {
            if (plug == null) return false;
            if (compatibleWireNames == null || compatibleWireNames.Count == 0) return true;
            if (plug.ParentWire == null) return true;
            return compatibleWireNames.Contains(plug.ParentWire.name) || compatibleWireNames.Contains(plug.ParentWire.gameObject.name);
        }

        public void SetGuidanceHighlight(bool active, Color wireColor)
        {
            _isGuidanceActive = active;
            if (_isHovered) return;

            if (active)
            {
                SetIndicatorEmission(wireColor * 1.5f);
            }
            else
            {
                ResetToNormalColors();
            }
        }

        public void OnPlugHoverEnter(WirePlug plug)
        {
            if (plug == null) return;
            if (IsFull && !_connectedPlugs.Contains(plug)) return;

            _isHovered = true;
            bool compatible = IsCompatibleWith(plug);

            if (compatible)
            {
                SetIndicatorColor(hoverValidColor);
                SetIndicatorEmission(hoverValidColor * 1.8f);
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetHoverClip(), transform.position, 0.35f);
            }
            else
            {
                SetIndicatorColor(hoverInvalidColor);
                SetIndicatorEmission(hoverInvalidColor * 2.0f);
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetErrorClip(), transform.position, 0.40f);
            }
        }

        public void OnPlugHoverExit(WirePlug plug)
        {
            if (!_isHovered) return;
            _isHovered = false;
            ResetToNormalColors();
        }

        public bool TryConnect(WirePlug plug, bool bypassCompatibility = false)
        {
            if (plug == null) return false;
            if (_connectedPlugs.Contains(plug)) return true;
            if (IsFull) return false;

            if (!bypassCompatibility && !IsCompatibleWith(plug))
            {
                Debug.LogWarning($"[TerminalSocket] Connection rejected: {plug.name} ({plug.ParentWire?.name}) is incompatible with {TerminalId}.");
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetErrorClip(), transform.position, 0.6f);
                TriggerWarningFlash();
                return false;
            }

            _connectedPlugs.Add(plug);
            _isHovered = false;
            ResetToNormalColors();

            // Confirmation sound and visual flash
            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), transform.position, 0.7f);
            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetConfirmationClip(), transform.position, 0.5f);
            PlayConfirmationEffect();

            OnPlugConnected?.Invoke(plug);
            Debug.Log($"[TerminalSocket] Connected: {TerminalId} <--> {plug.name} (Total plugs: {_connectedPlugs.Count}/{maxPlugs})");
            return true;
        }

        public void PlayConfirmationEffect()
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(ConfirmationFlashRoutine());
        }

        private IEnumerator ConfirmationFlashRoutine()
        {
            Color flashColor = Color.white;
            float duration = 0.35f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                Color current = Color.Lerp(flashColor, primaryColor, t);
                SetIndicatorColor(current);
                SetIndicatorEmission(Color.Lerp(Color.white * 2.0f, Color.black, t));
                yield return null;
            }

            ResetToNormalColors();
            _flashRoutine = null;
        }

        public void TriggerWarningFlash()
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(WarningFlashRoutine());
        }

        private IEnumerator WarningFlashRoutine()
        {
            Color warn = hoverInvalidColor;
            for (int i = 0; i < 2; i++)
            {
                SetIndicatorColor(warn);
                SetIndicatorEmission(warn * 2.5f);
                yield return new WaitForSeconds(0.1f);
                ResetToNormalColors();
                yield return new WaitForSeconds(0.1f);
            }
            _flashRoutine = null;
        }

        public void Disconnect(bool notifyPlug = true, bool force = false)
        {
            if (_connectedPlugs.Count == 0) return;
            var plug = _connectedPlugs[_connectedPlugs.Count - 1];
            DisconnectPlug(plug, notifyPlug, force);
        }

        public void DisconnectPlug(WirePlug plug, bool notifyPlug = true, bool force = false)
        {
            if (plug == null || !_connectedPlugs.Contains(plug)) return;
            if (!force && plug.IsLocked)
            {
                Debug.LogWarning($"[TerminalSocket] Disconnect blocked: {plug.name} is locked in {TerminalId}.");
                return;
            }

            _connectedPlugs.Remove(plug);
            _isHovered = false;
            ResetToNormalColors();

            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), transform.position, 0.5f);
            if (notifyPlug && plug.ConnectedSocket == this)
            {
                plug.OnSocketDisconnected();
            }

            OnPlugDisconnected?.Invoke(plug);
            Debug.Log($"[TerminalSocket] Disconnected plug: {plug.name} from {TerminalId} (Remaining: {_connectedPlugs.Count})");
        }

        public bool IsWithinSnapDistance(Vector3 plugPos)
        {
            return Vector3.Distance(AttachPoint.position, plugPos) <= snapDistance;
        }

        public bool ShouldDetach(Vector3 plugPos)
        {
            return Vector3.Distance(AttachPoint.position, plugPos) > detachPullDistance;
        }

        private void SetIndicatorColor(Color c)
        {
            if (_primaryDynamicMat != null)
            {
                _primaryDynamicMat.color = c;
            }
            if (_secondaryDynamicMat != null)
            {
                _secondaryDynamicMat.color = c;
            }
        }

        private void SetIndicatorEmission(Color c)
        {
            if (_primaryDynamicMat != null)
            {
                _primaryDynamicMat.SetColor("_EmissionColor", c);
            }
            if (_secondaryDynamicMat != null)
            {
                _secondaryDynamicMat.SetColor("_EmissionColor", c);
            }
        }

        private void ResetToNormalColors()
        {
            if (_primaryDynamicMat != null)
            {
                _primaryDynamicMat.color = primaryColor;
                _primaryDynamicMat.SetColor("_EmissionColor", _isGuidanceActive ? primaryColor * 1.5f : Color.black);
            }

            if (_secondaryDynamicMat != null)
            {
                _secondaryDynamicMat.color = hasSecondaryIndicator ? secondaryColor : primaryColor;
                _secondaryDynamicMat.SetColor("_EmissionColor", _isGuidanceActive ? secondaryColor * 1.5f : Color.black);
            }
        }

        public static void HighlightTargetsForWire(ProceduralWire wire, bool active)
        {
            if (_allSockets.Count == 0)
            {
                var found = UnityEngine.Object.FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
                foreach (var s in found)
                {
                    if (s != null && !_allSockets.Contains(s)) _allSockets.Add(s);
                }
            }

            if (!active || wire == null || wire.IsFullyConnected)
            {
                foreach (var socket in _allSockets)
                {
                    if (socket != null) socket.SetGuidanceHighlight(false, Color.clear);
                }
                return;
            }

            GetIntendedTerminalPair(wire.name, out string term1, out string term2);

            bool plugAConnected = wire.PlugA != null && wire.PlugA.IsConnected && wire.PlugA.ConnectedSocket != null;
            bool plugBConnected = wire.PlugB != null && wire.PlugB.IsConnected && wire.PlugB.ConnectedSocket != null;
            string connectedIdA = plugAConnected ? wire.PlugA.ConnectedSocket.TerminalId : null;
            string connectedIdB = plugBConnected ? wire.PlugB.ConnectedSocket.TerminalId : null;

            foreach (var socket in _allSockets)
            {
                if (socket == null) continue;

                bool isTarget = false;
                if (!string.IsNullOrEmpty(term1) && !string.IsNullOrEmpty(term2))
                {
                    bool matchesPair = (socket.TerminalId == term1 || socket.TerminalId == term2);
                    bool compatible = socket.compatibleWireNames.Contains(wire.name) || socket.compatibleWireNames.Contains(wire.gameObject.name);
                    bool alreadyConnectedHere = (plugAConnected && wire.PlugA.ConnectedSocket == socket) ||
                                                (plugBConnected && wire.PlugB.ConnectedSocket == socket);

                    bool sameSideAsConnected = false;
                    if (plugAConnected && !plugBConnected)
                    {
                        sameSideAsConnected = IsSameEndpointSide(wire.name, connectedIdA, socket.TerminalId);
                    }
                    else if (plugBConnected && !plugAConnected)
                    {
                        sameSideAsConnected = IsSameEndpointSide(wire.name, connectedIdB, socket.TerminalId);
                    }

                    if (matchesPair && compatible && !alreadyConnectedHere && !sameSideAsConnected && !socket.IsFull)
                    {
                        isTarget = true;
                    }
                }

                if (isTarget)
                {
                    socket.SetGuidanceHighlight(true, wire.WireColor);
                }
                else
                {
                    socket.SetGuidanceHighlight(false, Color.clear);
                }
            }
        }

        private static void GetIntendedTerminalPair(string wireName, out string term1, out string term2)
        {
            switch (wireName)
            {
                case "Wire_1_Red":
                    term1 = "Term_Battery_Pos";
                    term2 = "Term_Switch_In";
                    break;
                case "Wire_2_Orange":
                    term1 = "Term_Switch_Out";
                    term2 = "Term_Resistor_A";
                    break;
                case "Wire_4_Blue":
                    term1 = "Term_Resistor_B";
                    term2 = "Term_Ammeter_Pos";
                    break;
                case "Wire_5_Black":
                    term1 = "Term_Ammeter_Neg";
                    term2 = "Term_Battery_Neg";
                    break;
                case "Wire_6_Purple":
                    term1 = "Term_Voltmeter_Pos";
                    term2 = "Term_Resistor_A2";
                    break;
                case "Wire_7_Cyan":
                    term1 = "Term_Voltmeter_Neg";
                    term2 = "Term_Resistor_B2";
                    break;
                default:
                    term1 = null;
                    term2 = null;
                    break;
            }
        }

        private static bool IsSameEndpointSide(string wireName, string connectedId, string candidateId)
        {
            if (string.IsNullOrEmpty(connectedId) || string.IsNullOrEmpty(candidateId)) return false;
            if (connectedId == candidateId) return true;

            switch (wireName)
            {
                case "Wire_2_Orange":
                    return IsNodeATerminal(connectedId) && IsNodeATerminal(candidateId);
                case "Wire_4_Blue":
                    return IsNodeBTerminal(connectedId) && IsNodeBTerminal(candidateId);
                case "Wire_6_Purple":
                    return IsNodeATerminal(connectedId) && IsNodeATerminal(candidateId);
                case "Wire_7_Cyan":
                    return IsNodeBTerminal(connectedId) && IsNodeBTerminal(candidateId);
                default:
                    return false;
            }
        }

        private static bool IsNodeATerminal(string id)
        {
            return id == "Term_Resistor_A" || id == "Term_Resistor_A2" || id == "Term_Circuit_In";
        }

        private static bool IsNodeBTerminal(string id)
        {
            return id == "Term_Resistor_B" || id == "Term_Resistor_B2" || id == "Term_Circuit_Out";
        }

        private void OnDestroy()
        {
            _allSockets.Remove(this);
            if (_primaryDynamicMat != null)
            {
                Destroy(_primaryDynamicMat);
            }
            if (_secondaryDynamicMat != null)
            {
                Destroy(_secondaryDynamicMat);
            }
        }
    }
}
