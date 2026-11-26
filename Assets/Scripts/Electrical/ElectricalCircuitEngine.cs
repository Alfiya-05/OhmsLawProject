using System;
using System.Collections.Generic;
using UnityEngine;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Instruments;
using FinalOhmsLaw.Education;

namespace FinalOhmsLaw.Electrical
{
    public class ElectricalCircuitEngine : MonoBehaviour
    {
        public static ElectricalCircuitEngine Instance { get; private set; }

        [Header("Components")]
        [SerializeField] private BatteryComponent battery;
        [SerializeField] private SwitchLever knifeSwitch;
        [SerializeField] private FixedResistorComponent fixedResistor;
        [SerializeField] private RheostatKnob rheostat;
        [SerializeField] private DigitalMeterDisplay ammeter;
        [SerializeField] private DigitalMeterDisplay voltmeter;
        [SerializeField] private ResistorStationController resistorStation;
        [SerializeField] private InterchangeableResistor activeInterchangeableResistor;

        [Header("Whiteboard Displays")]
        [SerializeField] private CircuitDiagramDisplay circuitDiagram;
        [SerializeField] private LiveGraphDisplay liveGraph;

        [Header("Simulation State (Read-Only)")]
        [SerializeField] private bool isCircuitComplete = false;
        [SerializeField] private float totalResistance = 40.0f;
        [SerializeField] private float currentAmperes = 0.0f;
        [SerializeField] private float currentMilliamps = 0.0f;
        [SerializeField] private float measuredVoltage = 0.0f;
        [SerializeField] private float supplyVoltage = 5.0f;

        public bool IsCircuitComplete => isCircuitComplete;
        public float TotalResistance => totalResistance;
        public float CurrentAmperes => currentAmperes;
        public float CurrentMilliamps => currentMilliamps;
        public float MeasuredVoltage => measuredVoltage;
        public float SupplyVoltage => supplyVoltage;

        public BatteryComponent Battery => battery;
        public SwitchLever KnifeSwitch => knifeSwitch;
        public FixedResistorComponent FixedResistor => fixedResistor;
        public RheostatKnob Rheostat => rheostat;
        public DigitalMeterDisplay Ammeter => ammeter;
        public DigitalMeterDisplay Voltmeter => voltmeter;
        public ResistorStationController ResistorStation => resistorStation;
        public InterchangeableResistor ActiveInterchangeableResistor => activeInterchangeableResistor;

        public event Action<float, float, float, bool> OnCircuitStateUpdated;

        private readonly List<ProceduralWire> _activeWires = new List<ProceduralWire>();
        private bool _isInitialized = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            InitializeEngine();
        }

        public void InitializeEngine()
        {
            if (_isInitialized) return;

            FindSceneComponents();
            SubscribeEvents();
            _isInitialized = true;

            EvaluateCircuit();
            StartCoroutine(DelayedEvaluate());
        }

        private System.Collections.IEnumerator DelayedEvaluate()
        {
            yield return null;
            EvaluateCircuit();
        }

        public void RegisterWire(ProceduralWire wire)
        {
            if (wire != null && !_activeWires.Contains(wire))
            {
                _activeWires.Add(wire);
                wire.OnConnectionChanged += EvaluateCircuit;
            }
        }

        public void UnregisterWire(ProceduralWire wire)
        {
            if (wire != null && _activeWires.Contains(wire))
            {
                wire.OnConnectionChanged -= EvaluateCircuit;
                _activeWires.Remove(wire);
            }
        }

        private void FindSceneComponents()
        {
            if (battery == null) battery = UnityEngine.Object.FindFirstObjectByType<BatteryComponent>();
            if (knifeSwitch == null) knifeSwitch = UnityEngine.Object.FindFirstObjectByType<SwitchLever>();
            if (fixedResistor == null) fixedResistor = UnityEngine.Object.FindFirstObjectByType<FixedResistorComponent>();
            if (rheostat == null) rheostat = UnityEngine.Object.FindFirstObjectByType<RheostatKnob>();
            if (resistorStation == null) resistorStation = UnityEngine.Object.FindFirstObjectByType<ResistorStationController>();

            var meters = UnityEngine.Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter && ammeter == null) ammeter = m;
                if (m.Type == MeterType.Voltmeter && voltmeter == null) voltmeter = m;
            }

            if (circuitDiagram == null) circuitDiagram = UnityEngine.Object.FindFirstObjectByType<CircuitDiagramDisplay>();
            if (liveGraph == null) liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();

            if (FinalOhmsLaw.Education.ExperimentManager.Instance == null)
            {
                var expMgr = UnityEngine.Object.FindFirstObjectByType<FinalOhmsLaw.Education.ExperimentManager>();
                if (expMgr == null)
                {
                    var expMgrObj = new GameObject("ExperimentManager");
                    expMgrObj.AddComponent<FinalOhmsLaw.Education.ExperimentManager>();
                }
            }

            var wires = UnityEngine.Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            _activeWires.Clear();
            foreach (var w in wires)
            {
                RegisterWire(w);
            }
        }

        private void SubscribeEvents()
        {
            if (knifeSwitch != null)
            {
                knifeSwitch.OnSwitchStateChanged += (closed) => EvaluateCircuit();
            }

            if (rheostat != null)
            {
                rheostat.OnResistanceChanged += (r) => EvaluateCircuit();
            }

            if (battery != null)
            {
                battery.OnInstalledStateChanged += (installed) => EvaluateCircuit();
                battery.OnVoltageChanged += (v) => EvaluateCircuit();
            }
        }

        public void EvaluateCircuit()
        {
            if (battery == null) FindSceneComponents();
            if (resistorStation == null) resistorStation = UnityEngine.Object.FindFirstObjectByType<ResistorStationController>();

            supplyVoltage = (battery != null) ? battery.Voltage : 5.0f;
            float rFixed = (fixedResistor != null) ? fixedResistor.Resistance : 20.0f;

            // Check if an interchangeable resistor is installed in the circuit slot
            InterchangeableResistor installedResistor = null;
            if (fixedResistor != null && fixedResistor.Slot != null && !fixedResistor.Slot.IsEmpty)
            {
                installedResistor = fixedResistor.Slot.OccupyingResistor;
            }
            else if (resistorStation != null && resistorStation.CircuitInstallationSlot != null)
            {
                installedResistor = resistorStation.CircuitInstallationSlot.OccupyingResistor;
            }
            activeInterchangeableResistor = installedResistor;

            float rSelected = (installedResistor != null) ? installedResistor.Resistance : 0f;
            float rRheo = (rheostat != null) ? rheostat.Resistance : 0.0f;

            bool isStationPresent = (resistorStation != null);
            if (fixedResistor != null && fixedResistor.Slot != null)
            {
                // When fixed resistor has an interchangeable slot:
                // Its installed resistor IS the circuit resistor. Base 20Ω is NOT added twice!
                totalResistance = fixedResistor.Resistance;
                if (resistorStation != null && resistorStation.CircuitInstallationSlot != null &&
                    resistorStation.CircuitInstallationSlot != fixedResistor.Slot &&
                    !resistorStation.CircuitInstallationSlot.IsEmpty)
                {
                    totalResistance += resistorStation.CircuitInstallationSlot.OccupyingResistor.Resistance;
                }
            }
            else if (isStationPresent)
            {
                totalResistance = rFixed + rSelected;
            }
            else
            {
                totalResistance = rFixed + rRheo;
            }

            // 1. Series Circuit Topological Validation
            bool seriesComplete = ValidateSeriesCircuit(out HashSet<ProceduralWire> seriesWires);

            // If fixed resistor has an interchangeable slot and it is empty, circuit is incomplete!
            if (fixedResistor != null && fixedResistor.Slot != null && !fixedResistor.HasResistor)
            {
                seriesComplete = false;
            }

            // If interchangeable resistor station is present without fixed resistor slot, station slot must be filled
            if (isStationPresent && installedResistor == null && (fixedResistor == null || fixedResistor.Slot == null))
            {
                seriesComplete = false;
            }

            isCircuitComplete = seriesComplete;

            if (isCircuitComplete)
            {
                currentAmperes = totalResistance > 0f ? (supplyVoltage / totalResistance) : 0f;
                currentMilliamps = currentAmperes * 1000f;
            }
            else
            {
                currentAmperes = 0.0f;
                currentMilliamps = 0.0f;
            }

            // 2. Parallel Voltmeter Potential Difference Calculation
            float rVar = (fixedResistor != null && fixedResistor.Slot != null) ? 0f : (isStationPresent ? rSelected : rRheo);
            measuredVoltage = CalculateVoltmeterVoltage(isCircuitComplete, currentAmperes, rFixed, rVar);

            // 3. Update Meters
            if (ammeter != null)
            {
                ammeter.SetDisplayValue(currentAmperes, isCircuitComplete);
            }

            if (voltmeter != null)
            {
                voltmeter.SetDisplayValue(measuredVoltage, measuredVoltage > 0.005f);
            }

            // 4. Update Whiteboard Diagram & Live Graph
            if (circuitDiagram != null)
            {
                circuitDiagram.UpdateDiagram(this, seriesWires);
            }

            if (liveGraph != null)
            {
                liveGraph.OnActiveResistorObserved(activeInterchangeableResistor, totalResistance);
                liveGraph.UpdateLiveValues(totalResistance, currentMilliamps, measuredVoltage, isCircuitComplete, CalculateFixedResistorVoltage());
            }

            OnCircuitStateUpdated?.Invoke(currentAmperes, totalResistance, measuredVoltage, isCircuitComplete);
        }

        private bool ValidateSeriesCircuit(out HashSet<ProceduralWire> seriesWires)
        {
            seriesWires = new HashSet<ProceduralWire>();

            // Condition A: Battery must exist and be installed in placement bay
            if (battery == null || !battery.IsInstalledInBay || battery.Voltage < 0f)
            {
                return false;
            }

            // Condition B: Switch must exist and be in closed ON position
            if (knifeSwitch == null || !knifeSwitch.IsClosed)
            {
                return false;
            }

            // Condition C: Ammeter must exist
            if (ammeter == null)
            {
                return false;
            }

            // Condition D: Fixed resistor must have a resistor installed if slotted
            if (fixedResistor != null && !fixedResistor.HasResistor)
            {
                return false;
            }

            // Find circuit installation terminals if station exists
            TerminalSocket circuitTermIn = null;
            TerminalSocket circuitTermOut = null;
            if (resistorStation != null && resistorStation.CircuitInstallationSlot != null)
            {
                var termSockets = resistorStation.CircuitInstallationSlot.GetComponentsInChildren<TerminalSocket>();
                foreach (var ts in termSockets)
                {
                    if (ts.name.Contains("In") || ts.TerminalId.Contains("In")) circuitTermIn = ts;
                    if (ts.name.Contains("Out") || ts.TerminalId.Contains("Out")) circuitTermOut = ts;
                }
            }

            // Link 1: Battery (+) -> Switch (In or Out)
            TerminalSocket socketSwEntry = null;
            ProceduralWire wire1 = null;
            foreach (var conn in GetAllConnectedSockets(battery.PositiveTerminal))
            {
                if (knifeSwitch != null && (conn.target == knifeSwitch.TerminalIn || conn.target == knifeSwitch.TerminalOut))
                {
                    socketSwEntry = conn.target;
                    wire1 = conn.wire;
                    break;
                }
            }
            if (socketSwEntry == null) return false;
            if (wire1 != null) seriesWires.Add(wire1);
            var socketSwExit = (socketSwEntry == knifeSwitch.TerminalIn) ? knifeSwitch.TerminalOut : knifeSwitch.TerminalIn;

            // Link 2: Switch (Exit) -> Resistor Entry
            // Accepts Circuit Installation Slot Term_Circuit_In or Fixed Resistor Node A
            TerminalSocket socketREntry = null;
            ProceduralWire wire2 = null;
            foreach (var conn in GetAllConnectedSockets(socketSwExit))
            {
                if (circuitTermIn != null && conn.target == circuitTermIn)
                {
                    socketREntry = conn.target;
                    wire2 = conn.wire;
                    break;
                }

                if (fixedResistor != null && (conn.target == fixedResistor.TerminalA || conn.target == fixedResistor.TerminalA2 ||
                                              conn.target == fixedResistor.TerminalB || conn.target == fixedResistor.TerminalB2))
                {
                    socketREntry = conn.target;
                    wire2 = conn.wire;
                    break;
                }
            }
            if (socketREntry == null) return false;
            if (wire2 != null) seriesWires.Add(wire2);

            // Link 3: Resistor Exit -> Ammeter
            TerminalSocket socketAmmEntry = null;
            ProceduralWire wireToAmmeter = null;

            if (socketREntry == circuitTermIn)
            {
                // Flow is through Interchangeable Resistor Station:
                // Term_Circuit_In -> [Installed Resistor] -> Term_Circuit_Out -> Ammeter Pos
                if (circuitTermOut != null)
                {
                    foreach (var conn in GetAllConnectedSockets(circuitTermOut))
                    {
                        if (ammeter != null && (conn.target == ammeter.PositiveTerminal || conn.target == ammeter.NegativeTerminal))
                        {
                            socketAmmEntry = conn.target;
                            wireToAmmeter = conn.wire;
                            break;
                        }
                    }
                }
            }
            else
            {
                // Flow is through Fixed Resistor (and optionally through station or directly to ammeter)
                bool enteredNodeA = (socketREntry == fixedResistor.TerminalA || socketREntry == fixedResistor.TerminalA2);
                var resistorExitSockets = new List<TerminalSocket>();
                if (enteredNodeA)
                {
                    if (fixedResistor.TerminalB != null) resistorExitSockets.Add(fixedResistor.TerminalB);
                    if (fixedResistor.TerminalB2 != null && fixedResistor.TerminalB2 != fixedResistor.TerminalB)
                        resistorExitSockets.Add(fixedResistor.TerminalB2);
                }
                else
                {
                    if (fixedResistor.TerminalA != null) resistorExitSockets.Add(fixedResistor.TerminalA);
                    if (fixedResistor.TerminalA2 != null && fixedResistor.TerminalA2 != fixedResistor.TerminalA)
                        resistorExitSockets.Add(fixedResistor.TerminalA2);
                }

                // Check connection to circuitTermIn first if station is present
                if (circuitTermIn != null && circuitTermOut != null)
                {
                    foreach (var exitSock in resistorExitSockets)
                    {
                        foreach (var conn in GetAllConnectedSockets(exitSock))
                        {
                            if (conn.target == circuitTermIn)
                            {
                                // Connected through station
                                foreach (var outConn in GetAllConnectedSockets(circuitTermOut))
                                {
                                    if (ammeter != null && (outConn.target == ammeter.PositiveTerminal || outConn.target == ammeter.NegativeTerminal))
                                    {
                                        socketAmmEntry = outConn.target;
                                        wireToAmmeter = outConn.wire;
                                        break;
                                    }
                                }
                                break;
                            }
                        }
                        if (socketAmmEntry != null) break;
                    }
                }

                // Direct connection from Fixed Resistor to Ammeter (fallback)
                if (socketAmmEntry == null)
                {
                    foreach (var exitSock in resistorExitSockets)
                    {
                        foreach (var conn in GetAllConnectedSockets(exitSock))
                        {
                            if (ammeter != null && (conn.target == ammeter.PositiveTerminal || conn.target == ammeter.NegativeTerminal))
                            {
                                socketAmmEntry = conn.target;
                                wireToAmmeter = conn.wire;
                                break;
                            }
                        }
                        if (socketAmmEntry != null) break;
                    }
                }
            }

            if (socketAmmEntry == null) return false;
            if (wireToAmmeter != null) seriesWires.Add(wireToAmmeter);
            var socketAmmExit = (socketAmmEntry == ammeter.PositiveTerminal) ? ammeter.NegativeTerminal : ammeter.PositiveTerminal;

            // Link 4: Ammeter (Exit) -> Battery (-)
            TerminalSocket socketBatNeg = null;
            ProceduralWire wire5 = null;
            foreach (var conn in GetAllConnectedSockets(socketAmmExit))
            {
                if (battery != null && conn.target == battery.NegativeTerminal)
                {
                    socketBatNeg = conn.target;
                    wire5 = conn.wire;
                    break;
                }
            }
            if (socketBatNeg == null) return false;
            if (wire5 != null) seriesWires.Add(wire5);

            return true;
        }

        /// <summary>
        /// Calculates the actual electrical potential difference across the two terminals of the fixed resistor.
        /// </summary>
        public float CalculateFixedResistorVoltage()
        {
            if (!isCircuitComplete) return 0.0f;
            if (fixedResistor != null)
            {
                return currentAmperes * fixedResistor.Resistance;
            }
            if (activeInterchangeableResistor != null)
            {
                return currentAmperes * activeInterchangeableResistor.Resistance;
            }
            return 0.0f;
        }

        public float FixedResistorVoltage => CalculateFixedResistorVoltage();

        private float CalculateVoltmeterVoltage(bool circuitActive, float I, float rFixed, float rVariable)
        {
            if (voltmeter == null) return 0.0f;

            var termPos = voltmeter.PositiveTerminal;
            var termNeg = voltmeter.NegativeTerminal;

            var nodePosSocket = FindConnectedSocket(termPos, out _);
            var nodeNegSocket = FindConnectedSocket(termNeg, out _);

            if (nodePosSocket == null || nodeNegSocket == null)
            {
                return 0.0f; // Floating probes
            }

            if (nodePosSocket == nodeNegSocket)
            {
                return 0.0f; // Shorted to same terminal
            }

            // Direct battery measurement
            if (battery != null && battery.IsInstalledInBay)
            {
                if ((nodePosSocket == battery.PositiveTerminal && nodeNegSocket == battery.NegativeTerminal) ||
                    (nodePosSocket == battery.NegativeTerminal && nodeNegSocket == battery.PositiveTerminal))
                {
                    return battery.Voltage;
                }
            }

            if (!circuitActive)
            {
                // Open circuit across switch
                if (knifeSwitch != null && !knifeSwitch.IsClosed)
                {
                    if ((nodePosSocket == knifeSwitch.TerminalIn && nodeNegSocket == knifeSwitch.TerminalOut) ||
                        (nodePosSocket == knifeSwitch.TerminalOut && nodeNegSocket == knifeSwitch.TerminalIn))
                    {
                        return supplyVoltage;
                    }
                }
                return 0.0f;
            }

            // Active circuit potential evaluation
            float vPos = GetNodePotential(nodePosSocket, I, rFixed, rVariable);
            float vNeg = GetNodePotential(nodeNegSocket, I, rFixed, rVariable);

            return Mathf.Abs(vPos - vNeg);
        }

        private float GetNodePotential(TerminalSocket socket, float I, float rFixed, float rVariable)
        {
            if (socket == null) return 0f;

            // Ground reference: Battery (-) = 0V
            if (battery != null && socket == battery.NegativeTerminal) return 0f;

            // Ammeter nodes (ideal ammeter drop = 0V)
            if (ammeter != null)
            {
                if (socket == ammeter.NegativeTerminal || socket == ammeter.PositiveTerminal) return 0f;
            }

            // Circuit Installation Output terminal (connected to Ammeter Pos) = 0V
            if (resistorStation != null && resistorStation.CircuitInstallationSlot != null)
            {
                var termSockets = resistorStation.CircuitInstallationSlot.GetComponentsInChildren<TerminalSocket>();
                foreach (var ts in termSockets)
                {
                    if (ts.name.Contains("Out") || ts.TerminalId.Contains("Out"))
                    {
                        if (socket == ts) return 0f;
                    }
                    if (ts.name.Contains("In") || ts.TerminalId.Contains("In"))
                    {
                        if (socket == ts)
                        {
                            // Drop across interchangeable resistor: V = I * R_selected
                            float rSel = (activeInterchangeableResistor != null) ? activeInterchangeableResistor.Resistance : rVariable;
                            return I * rSel;
                        }
                    }
                }
            }

            // Rheostat Out = 0V
            if (rheostat != null && (socket == rheostat.TerminalOut || socket == rheostat.TerminalOut2)) return 0f;

            // Rheostat In = potential after rheostat drop: I * rRheo
            if (rheostat != null && socket == rheostat.TerminalIn) return I * rVariable;

            // Fixed Resistor Out (Node B: TerminalB and TerminalB2)
            if (fixedResistor != null && (socket == fixedResistor.TerminalB || socket == fixedResistor.TerminalB2)) return I * rVariable;

            // Fixed Resistor In (Node A: TerminalA and TerminalA2)
            if (fixedResistor != null && (socket == fixedResistor.TerminalA || socket == fixedResistor.TerminalA2)) return I * (rVariable + rFixed);

            // Switch Out = SupplyVoltage (5.0V)
            if (knifeSwitch != null && socket == knifeSwitch.TerminalOut) return supplyVoltage;

            // Switch In / Battery (+) = SupplyVoltage (5.0V)
            if (knifeSwitch != null && socket == knifeSwitch.TerminalIn) return supplyVoltage;
            if (battery != null && socket == battery.PositiveTerminal) return supplyVoltage;

            return 0f;
        }
private IEnumerable<(TerminalSocket target, ProceduralWire wire)> GetAllConnectedSockets(TerminalSocket startSocket)
        {
            if (startSocket == null) yield break;

            foreach (var wire in _activeWires)
            {
                if (wire == null) continue;

                if (wire.PlugA != null && wire.PlugA.ConnectedSocket == startSocket)
                {
                    if (wire.PlugB != null && wire.PlugB.ConnectedSocket != null)
                    {
                        yield return (wire.PlugB.ConnectedSocket, wire);
                    }
                }
                else if (wire.PlugB != null && wire.PlugB.ConnectedSocket == startSocket)
                {
                    if (wire.PlugA != null && wire.PlugA.ConnectedSocket != null)
                    {
                        yield return (wire.PlugA.ConnectedSocket, wire);
                    }
                }
            }
        }

        private TerminalSocket FindConnectedSocket(TerminalSocket startSocket, out ProceduralWire wireUsed)
        {
            wireUsed = null;
            if (startSocket == null) return null;

            foreach (var wire in _activeWires)
            {
                if (wire == null) continue;

                if (wire.PlugA != null && wire.PlugA.ConnectedSocket == startSocket)
                {
                    if (wire.PlugB != null && wire.PlugB.ConnectedSocket != null)
                    {
                        wireUsed = wire;
                        return wire.PlugB.ConnectedSocket;
                    }
                }
                else if (wire.PlugB != null && wire.PlugB.ConnectedSocket == startSocket)
                {
                    if (wire.PlugA != null && wire.PlugA.ConnectedSocket != null)
                    {
                        wireUsed = wire;
                        return wire.PlugA.ConnectedSocket;
                    }
                }
            }

            return null;
        }
    }
}
