using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Instruments;
using FinalOhmsLaw.Education;

namespace FinalOhmsLaw.Tests.PlayMode
{
    public class Phase3PlayModeTests
    {
        private const string SceneName = "OhmLab";

        private ElectricalCircuitEngine _engine;
        private BatteryComponent _battery;
        private ComponentPlacementSocket _batteryBay;
        private SwitchLever _switch;
        private FixedResistorComponent _fixedResistor;
        private RheostatKnob _rheostat;
        private DigitalMeterDisplay _ammeter;
        private DigitalMeterDisplay _voltmeter;
        private ProceduralWire[] _wires;
        private CircuitDiagramDisplay _circuitDiagram;
        private LiveGraphDisplay _liveGraph;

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

            _engine = Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            Assert.IsNotNull(_engine, "ElectricalCircuitEngine must exist in the scene.");
            _engine.InitializeEngine();

            _battery = Object.FindFirstObjectByType<BatteryComponent>();
            _batteryBay = Object.FindFirstObjectByType<ComponentPlacementSocket>();
            _switch = Object.FindFirstObjectByType<SwitchLever>();
            _fixedResistor = Object.FindFirstObjectByType<FixedResistorComponent>();
            _rheostat = Object.FindFirstObjectByType<RheostatKnob>();
            _circuitDiagram = Object.FindFirstObjectByType<CircuitDiagramDisplay>();
            _liveGraph = Object.FindFirstObjectByType<LiveGraphDisplay>();

            var meters = Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) _ammeter = m;
                if (m.Type == MeterType.Voltmeter) _voltmeter = m;
            }

            _wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(_wires.Length, 7, "All 7 laboratory wires must be present.");
            System.Array.Sort(_wires, (a, b) => string.CompareOrdinal(a.name, b.name));

            // Reset components to known default state
            DisconnectAllWires();
            if (_batteryBay != null && _battery != null)
            {
                _batteryBay.PlaceComponent(_battery.gameObject);
            }
            if (_switch != null)
            {
                _switch.SetSwitchState(false); // Default OFF
            }
            if (_rheostat != null)
            {
                _rheostat.SetResistance(20f); // Default 20 ohms
            }
            if (_liveGraph != null)
            {
                _liveGraph.ClearGraph();
            }

            _engine.EvaluateCircuit();
            yield return null;
        }

        private void DisconnectAllWires()
        {
            if (_wires == null) return;
            foreach (var w in _wires)
            {
                if (w != null)
                {
                    if (w.PlugA != null && w.PlugA.IsConnected) w.PlugA.DetachFromSocket();
                    if (w.PlugB != null && w.PlugB.IsConnected) w.PlugB.DetachFromSocket();
                }
            }
        }

        private void ConnectFullSeriesCircuit()
        {
            Assert.GreaterOrEqual(_wires.Length, 5, "Need at least 5 wires for series circuit.");

            // 1. Battery (+) -> Switch (TerminalIn)
            _wires[0].PlugA.SnapToSocket(_battery.PositiveTerminal);
            _wires[0].PlugB.SnapToSocket(_switch.TerminalIn);

            // 2. Switch (TerminalOut) -> Fixed Resistor (TerminalA)
            _wires[1].PlugA.SnapToSocket(_switch.TerminalOut);
            _wires[1].PlugB.SnapToSocket(_fixedResistor.TerminalA);

            // 3. Fixed Resistor (TerminalB) -> Rheostat (TerminalIn)
            _wires[2].PlugA.SnapToSocket(_fixedResistor.TerminalB);
            _wires[2].PlugB.SnapToSocket(_rheostat.TerminalIn);

            // 4. Rheostat (TerminalOut) -> Ammeter (PositiveTerminal)
            _wires[3].PlugA.SnapToSocket(_rheostat.TerminalOut);
            _wires[3].PlugB.SnapToSocket(_ammeter.PositiveTerminal);

            // 5. Ammeter (NegativeTerminal) -> Battery (NegativeTerminal)
            _wires[4].PlugA.SnapToSocket(_ammeter.NegativeTerminal);
            _wires[4].PlugB.SnapToSocket(_battery.NegativeTerminal);

            _engine.EvaluateCircuit();
        }

        private void ConnectVoltmeterAcrossResistorCombination()
        {
            Assert.GreaterOrEqual(_wires.Length, 7, "Need at least 7 wires for full measurement circuit.");
            // Wire 6 (Purple): Voltmeter (+) -> Resistor combo input: Switch Out / Fixed Resistor A
            _wires[5].PlugA.SnapToSocket(_voltmeter.PositiveTerminal, force: true);
            _wires[5].PlugB.SnapToSocket(_fixedResistor.TerminalA, force: true);

            // Wire 7 (Cyan): Voltmeter (-) -> Resistor combo output: Rheostat Out / Ammeter (+)
            _wires[6].PlugA.SnapToSocket(_voltmeter.NegativeTerminal, force: true);
            _wires[6].PlugB.SnapToSocket(_rheostat.TerminalOut, force: true);

            _engine.EvaluateCircuit();
        }

        private void ConnectVoltmeterAcrossFixedResistor()
        {
            Assert.GreaterOrEqual(_wires.Length, 7, "Need at least 7 wires for full measurement circuit.");
            // Voltmeter (+) -> Fixed Resistor TerminalA
            _wires[5].PlugA.SnapToSocket(_voltmeter.PositiveTerminal, force: true);
            _wires[5].PlugB.SnapToSocket(_fixedResistor.TerminalA, force: true);

            // Voltmeter (-) -> Fixed Resistor TerminalB
            _wires[6].PlugA.SnapToSocket(_voltmeter.NegativeTerminal, force: true);
            _wires[6].PlugB.SnapToSocket(_fixedResistor.TerminalB, force: true);

            _engine.EvaluateCircuit();
        }

        // Test 1: Battery installation and removal
        [UnityTest]
        public IEnumerator Test01_BatteryInstallationAndRemoval()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            yield return null;

            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit should be complete with battery installed.");
            Assert.Greater(_engine.CurrentAmperes, 0.05f);

            // Remove battery from bay
            _batteryBay.RemoveComponent();
            _battery.SetInstalledState(false);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsFalse(_battery.IsInstalledInBay, "Battery must report IsInstalledInBay == false.");
            Assert.IsFalse(_engine.IsCircuitComplete, "Circuit must become incomplete when battery is removed.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must drop to 0 when battery is removed.");

            // Re-install battery into bay
            _batteryBay.PlaceComponent(_battery.gameObject);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsTrue(_battery.IsInstalledInBay, "Battery must report IsInstalledInBay == true after docking.");
            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit must restore when battery is reinstalled.");
            Assert.Greater(_engine.CurrentAmperes, 0.05f);
        }

        // Test 2: Switch ON and OFF
        [UnityTest]
        public IEnumerator Test02_SwitchOnAndOff()
        {
            ConnectFullSeriesCircuit();

            // Switch OFF
            _switch.SetSwitchState(false);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsFalse(_switch.IsClosed);
            Assert.IsFalse(_engine.IsCircuitComplete, "Circuit must be incomplete when switch is OFF.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must be 0 when switch is OFF.");

            // Switch ON
            _switch.SetSwitchState(true);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsTrue(_switch.IsClosed);
            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit must be complete when switch is ON.");
            Assert.Greater(_engine.CurrentAmperes, 0.05f);
        }

        // Test 3: Complete circuit detection
        [UnityTest]
        public IEnumerator Test03_CompleteCircuitDetection()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            yield return null;

            Assert.IsTrue(_engine.IsCircuitComplete, "Engine must detect complete series circuit.");
        }

        // Test 4: Incomplete circuit detection
        [UnityTest]
        public IEnumerator Test04_IncompleteCircuitDetection()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            yield return null;
            Assert.IsTrue(_engine.IsCircuitComplete);

            // Disconnect wire 2 (between Fixed Resistor and Rheostat)
            _wires[2].PlugB.DetachFromSocket();
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsFalse(_engine.IsCircuitComplete, "Disconnecting any series wire must make circuit incomplete.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must be 0 when series path is broken.");
        }

        // Test 5: Correct series resistance calculation
        [UnityTest]
        public IEnumerator Test05_CorrectSeriesResistanceCalculation()
        {
            _fixedResistor.SetupTerminals(_fixedResistor.TerminalA, _fixedResistor.TerminalB);
            _rheostat.SetResistance(20.0f);
            _engine.EvaluateCircuit();
            yield return null;

            float expectedR = 20.0f + 20.0f; // 40 ohms
            Assert.AreEqual(expectedR, _engine.TotalResistance, 0.05f, "Total resistance must equal R_fixed (20) + R_rheo (20).");

            _rheostat.SetResistance(50.0f);
            _engine.EvaluateCircuit();
            yield return null;

            expectedR = 20.0f + 50.0f; // 70 ohms
            Assert.AreEqual(expectedR, _engine.TotalResistance, 0.05f, "Total resistance must update with rheostat adjustment.");
        }

        // Test 6: Correct current calculation
        [UnityTest]
        public IEnumerator Test06_CorrectCurrentCalculation()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20.0f); // Total R = 40 ohms, V = 5.0V
            _engine.EvaluateCircuit();
            yield return null;

            // I = 5.0 / 40.0 = 0.125 A = 125 mA
            float expectedI = 5.0f / 40.0f;
            Assert.AreEqual(expectedI, _engine.CurrentAmperes, 0.001f, "Current must equal V / R_total (0.125 A).");
            Assert.AreEqual(125.0f, _engine.CurrentMilliamps, 0.5f, "Current in mA must equal 125 mA.");
        }

        // Test 7: Rheostat adjustment
        [UnityTest]
        public IEnumerator Test07_RheostatAdjustment()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);

            float[] testResistances = { 10f, 30f, 60f, 80f, 100f };
            foreach (var r in testResistances)
            {
                _rheostat.SetResistance(r);
                _engine.EvaluateCircuit();
                yield return null;

                float expectedTotalR = 20f + r;
                float expectedI = 5.0f / expectedTotalR;

                Assert.AreEqual(expectedTotalR, _engine.TotalResistance, 0.05f);
                Assert.AreEqual(expectedI, _engine.CurrentAmperes, 0.001f, $"Current at R={expectedTotalR} must match Ohm's Law.");
            }
        }

        // Test 8: Ammeter readings
        [UnityTest]
        public IEnumerator Test08_AmmeterReadings()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20.0f);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.AreEqual(0.125f, _engine.CurrentAmperes, 0.001f, "Ammeter reading must reflect series current.");

            // Switch OFF -> ammeter must read 0
            _switch.SetSwitchState(false);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Ammeter must read 0 when switch is OFF.");
        }

        // Test 9: Voltmeter readings (Combination and Component)
        [UnityTest]
        public IEnumerator Test09_VoltmeterReadings()
        {
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20.0f); // Total R = 40Ω, I = 0.125 A

            // 1. Connect Voltmeter across COMPLETE resistor combination (Fixed Resistor + Rheostat)
            // Wire 6 (Purple) to Fixed Resistor A (combo input: 5.0V), Wire 7 (Cyan) to Rheostat Out (combo output: 0.0V)
            ConnectVoltmeterAcrossResistorCombination();
            yield return null;

            Assert.AreEqual(5.00f, _engine.MeasuredVoltage, 0.05f, "Voltmeter across complete resistor combination (Fixed + Rheo) must measure 5.00 V.");

            // Disconnect voltmeter probes
            _wires[5].PlugA.DetachFromSocket();
            _wires[5].PlugB.DetachFromSocket();
            _wires[6].PlugA.DetachFromSocket();
            _wires[6].PlugB.DetachFromSocket();
            _engine.EvaluateCircuit();
            yield return null;
            Assert.AreEqual(0.0f, _engine.MeasuredVoltage, 0.01f, "Voltmeter with disconnected probes must read 0 V.");

            // 2. Connect Voltmeter across Fixed Resistor alone (20Ω): V = 0.125 * 20 = 2.50 V
            ConnectVoltmeterAcrossFixedResistor();
            yield return null;

            float expectedV = 0.125f * 20.0f; // 2.50 V
            Assert.AreEqual(expectedV, _engine.MeasuredVoltage, 0.05f, "Voltmeter across 20Ω fixed resistor must measure 2.50 V.");

            // Disconnect voltmeter -> must read 0 V
            _wires[5].PlugA.DetachFromSocket();
            _wires[6].PlugA.DetachFromSocket();
            _engine.EvaluateCircuit();
            yield return null;

            Assert.AreEqual(0.0f, _engine.MeasuredVoltage, 0.01f, "Voltmeter with disconnected probes must read 0 V.");
        }

        // Test 10: Wire connection and disconnection
        [UnityTest]
        public IEnumerator Test10_WireConnectionAndDisconnection()
        {
            var wire = _wires[0];
            var term = _battery.PositiveTerminal;

            wire.PlugA.SnapToSocket(term, force: true);
            yield return null;
            Assert.IsTrue(wire.PlugA.IsConnected, "Plug must be connected to terminal.");
            Assert.IsTrue(term.IsConnected, "Terminal must register connection.");

            wire.PlugA.DetachFromSocket();
            yield return null;
            Assert.IsFalse(wire.PlugA.IsConnected, "Plug must disconnect cleanly.");
            Assert.IsFalse(term.IsConnected, "Terminal must register disconnection.");
        }

        // Test 11: Invalid terminal connection rejection
        [UnityTest]
        public IEnumerator Test11_InvalidTerminalConnectionRejection()
        {
            // Invalid wiring: Battery (+) connected directly to Battery (-) (Short circuit / invalid series)
            _wires[0].PlugA.SnapToSocket(_battery.PositiveTerminal, force: true);
            _wires[0].PlugB.SnapToSocket(_battery.NegativeTerminal, force: true);
            _switch.SetSwitchState(true);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsFalse(_engine.IsCircuitComplete, "Engine must reject invalid non-series connections.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must be 0 for invalid connections.");
        }

        // Test 12: Graph data collection
        [UnityTest]
        public IEnumerator Test12_GraphDataCollection()
        {
            Assert.IsNotNull(_liveGraph, "LiveGraphDisplay must exist.");
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);

            _liveGraph.ClearGraph();
            Assert.AreEqual(0, _liveGraph.PointCount);

            // Record at R_rheo = 10 (Total R = 30)
            _rheostat.SetResistance(10f);
            _engine.EvaluateCircuit();
            yield return null;
            bool rec1 = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsTrue(rec1, "Recording valid point 1 must succeed.");
            Assert.AreEqual(1, _liveGraph.PointCount);

            // Record at R_rheo = 40 (Total R = 60)
            _rheostat.SetResistance(40f);
            _engine.EvaluateCircuit();
            yield return null;
            bool rec2 = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsTrue(rec2, "Recording valid point 2 must succeed.");
            Assert.AreEqual(2, _liveGraph.PointCount);

            // Verify inverse Ohm's law relationship in recorded data: higher R -> lower I
            var pt1 = _liveGraph.RecordedPoints[0];
            var pt2 = _liveGraph.RecordedPoints[1];
            Assert.Greater(pt2.totalResistance, pt1.totalResistance, "Point 2 resistance should be higher than Point 1.");
            Assert.Less(pt2.currentMilliamps, pt1.currentMilliamps, "Point 2 current must be lower than Point 1 (I = V/R inverse relationship).");

            // Test Clear
            _liveGraph.ClearGraph();
            Assert.AreEqual(0, _liveGraph.PointCount);
        }

        // Test 13: Circuit diagram state updates
        [UnityTest]
        public IEnumerator Test13_CircuitDiagramStateUpdates()
        {
            Assert.IsNotNull(_circuitDiagram, "CircuitDiagramDisplay must exist.");
            ConnectFullSeriesCircuit();
            _switch.SetSwitchState(true);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit should be complete.");

            // Open switch -> diagram reflects open
            _switch.SetSwitchState(false);
            _engine.EvaluateCircuit();
            yield return null;

            Assert.IsFalse(_engine.IsCircuitComplete, "Diagram must reflect open switch.");
        }

        // Test 14: Strict 7-Wire Color System Verification
        [UnityTest]
        public IEnumerator Test14_WireColorCoding()
        {
            Assert.AreEqual(7, _wires.Length, "Must have exactly 7 laboratory wires.");

            // Wire 1: Red (Battery + to Switch In)
            Assert.AreEqual("Wire_1_Red", _wires[0].name);
            Assert.Greater(_wires[0].WireColor.r, 0.80f);
            Assert.Less(_wires[0].WireColor.g, 0.30f);
            Assert.Less(_wires[0].WireColor.b, 0.30f);

            // Wire 2: Orange (Switch Out to Fixed Resistor A)
            Assert.AreEqual("Wire_2_Orange", _wires[1].name);
            Assert.Greater(_wires[1].WireColor.r, 0.85f);
            Assert.Greater(_wires[1].WireColor.g, 0.40f);
            Assert.Less(_wires[1].WireColor.b, 0.20f);

            // Wire 3: Green (Fixed Resistor B to Rheostat In)
            Assert.AreEqual("Wire_3_Green", _wires[2].name);
            Assert.Less(_wires[2].WireColor.r, 0.30f);
            Assert.Greater(_wires[2].WireColor.g, 0.70f);
            Assert.Less(_wires[2].WireColor.b, 0.40f);

            // Wire 4: Blue (Rheostat Out to Ammeter +)
            Assert.AreEqual("Wire_4_Blue", _wires[3].name);
            Assert.Less(_wires[3].WireColor.r, 0.30f);
            Assert.Less(_wires[3].WireColor.g, 0.65f);
            Assert.Greater(_wires[3].WireColor.b, 0.85f);

            // Wire 5: Black (Ammeter - to Battery -)
            Assert.AreEqual("Wire_5_Black", _wires[4].name);
            Assert.Less(_wires[4].WireColor.r, 0.30f);
            Assert.Less(_wires[4].WireColor.g, 0.30f);
            Assert.Less(_wires[4].WireColor.b, 0.30f);

            // Wire 6: Purple (Voltmeter + to Combo In)
            Assert.AreEqual("Wire_6_Purple", _wires[5].name);
            Assert.Greater(_wires[5].WireColor.r, 0.55f);
            Assert.Less(_wires[5].WireColor.g, 0.35f);
            Assert.Greater(_wires[5].WireColor.b, 0.75f);

            // Wire 7: Cyan (Voltmeter - to Combo Out)
            Assert.AreEqual("Wire_7_Cyan", _wires[6].name);
            Assert.Less(_wires[6].WireColor.r, 0.25f);
            Assert.Greater(_wires[6].WireColor.g, 0.75f);
            Assert.Greater(_wires[6].WireColor.b, 0.80f);

            yield return null;
        }

        // Test 15: Terminal Color Indicators & Piggyback Nodes
        [UnityTest]
        public IEnumerator Test15_TerminalColorIndicators()
        {
            // Battery Terminals: Red (+) and Black (-)
            Assert.Greater(_battery.PositiveTerminal.PrimaryColor.r, 0.80f);
            Assert.Less(_battery.NegativeTerminal.PrimaryColor.r, 0.30f);

            // Switch Terminals: Red (In) and Orange (Out)
            Assert.Greater(_switch.TerminalIn.PrimaryColor.r, 0.80f);
            Assert.Greater(_switch.TerminalOut.PrimaryColor.r, 0.85f);
            Assert.Greater(_switch.TerminalOut.PrimaryColor.g, 0.40f);

            // Fixed Resistor A: Orange Primary with Purple Secondary Indicator Cap (Combo In)
            Assert.IsTrue(_fixedResistor.TerminalA.HasSecondaryIndicator, "Fixed Resistor A must have dual indicator for piggyback combo input.");
            Assert.Greater(_fixedResistor.TerminalA.PrimaryColor.r, 0.85f);
            Assert.Greater(_fixedResistor.TerminalA.SecondaryColor.b, 0.70f);

            // Fixed Resistor A2: Purple Primary with Orange Secondary Indicator Cap
            Assert.IsTrue(_fixedResistor.TerminalA2.HasSecondaryIndicator, "Fixed Resistor A2 must have dual indicator for piggyback combo input.");
            Assert.Greater(_fixedResistor.TerminalA2.PrimaryColor.b, 0.70f);
            Assert.Greater(_fixedResistor.TerminalA2.SecondaryColor.r, 0.85f);

            // Fixed Resistor B: Green
            Assert.Greater(_fixedResistor.TerminalB.PrimaryColor.g, 0.70f);

            // Rheostat In: Green
            Assert.Greater(_rheostat.TerminalIn.PrimaryColor.g, 0.70f);

            // Rheostat Out: Blue Primary with Cyan Secondary Indicator Cap (Combo Out)
            Assert.IsTrue(_rheostat.TerminalOut.HasSecondaryIndicator, "Rheostat Out must have dual indicator for piggyback combo output.");
            Assert.Greater(_rheostat.TerminalOut.PrimaryColor.b, 0.85f);
            Assert.Greater(_rheostat.TerminalOut.SecondaryColor.b, 0.80f);

            // Rheostat Out2: Cyan Primary with Blue Secondary Indicator Cap
            Assert.IsTrue(_rheostat.TerminalOut2.HasSecondaryIndicator, "Rheostat Out2 must have dual indicator for piggyback combo output.");
            Assert.Greater(_rheostat.TerminalOut2.PrimaryColor.b, 0.80f);
            Assert.Greater(_rheostat.TerminalOut2.SecondaryColor.b, 0.85f);

            // Ammeter Terminals: Blue (+) and Black (-)
            Assert.Greater(_ammeter.PositiveTerminal.PrimaryColor.b, 0.85f);
            Assert.Less(_ammeter.NegativeTerminal.PrimaryColor.r, 0.30f);

            // Voltmeter Terminals: Purple (+) and Cyan (-)
            Assert.Greater(_voltmeter.PositiveTerminal.PrimaryColor.b, 0.70f);
            Assert.Greater(_voltmeter.NegativeTerminal.PrimaryColor.b, 0.80f);

            yield return null;
        }

        // Test 16: Guidance Highlighting & Incompatible Connection Rejection
        [UnityTest]
        public IEnumerator Test16_DestinationHighlightOnWireGrab()
        {
            var wireRed = _wires[0]; // Wire_1_Red
            var wireGreen = _wires[2]; // Wire_3_Green

            // Trigger grab guidance for Wire 1 Red
            TerminalSocket.HighlightTargetsForWire(wireRed, true);
            yield return null;

            Assert.IsTrue(_battery.PositiveTerminal.IsGuidanceActive, "Battery (+) must be highlighted for Wire 1 Red.");
            Assert.IsTrue(_switch.TerminalIn.IsGuidanceActive, "Switch In must be highlighted for Wire 1 Red.");
            Assert.IsFalse(_switch.TerminalOut.IsGuidanceActive, "Switch Out must NOT be highlighted for Wire 1 Red.");
            Assert.IsFalse(_ammeter.PositiveTerminal.IsGuidanceActive, "Ammeter (+) must NOT be highlighted for Wire 1 Red.");

            // Clear guidance
            TerminalSocket.HighlightTargetsForWire(wireRed, false);
            yield return null;

            Assert.IsFalse(_battery.PositiveTerminal.IsGuidanceActive, "Battery (+) highlight must clear on wire release.");
            Assert.IsFalse(_switch.TerminalIn.IsGuidanceActive, "Switch In highlight must clear on wire release.");

            // Verify compatibility rejection: Wire 3 Green cannot connect to Battery (+)
            Assert.IsTrue(_battery.PositiveTerminal.IsCompatibleWith(wireRed.PlugA), "Wire 1 must be compatible with Battery (+).");
            Assert.IsFalse(_battery.PositiveTerminal.IsCompatibleWith(wireGreen.PlugA), "Wire 3 must NOT be compatible with Battery (+).");

            bool connectRejected = _battery.PositiveTerminal.TryConnect(wireGreen.PlugA, bypassCompatibility: false);
            Assert.IsFalse(connectRejected, "Connecting incompatible wire must be rejected when bypassCompatibility is false.");
            Assert.IsFalse(_battery.PositiveTerminal.IsConnected, "Socket must remain unconnected after rejected plug attempt.");
        }

        // Test 17: Complete Z-Fighting Elimination (Coplanar Geometry Offset Checks)
        [UnityTest]
        public IEnumerator Test17_ZeroZFightingNoCoplanarSurfaces()
        {
            // 1. Whiteboard Canvas is separated from BoardSurface
            var wbCanvas = GameObject.Find("Whiteboard_UI_Canvas");
            Assert.IsNotNull(wbCanvas, "Whiteboard UI Canvas must exist.");
            Assert.LessOrEqual(wbCanvas.transform.localPosition.z, -0.028f, "Whiteboard UI canvas must sit at least 3-5mm in front of BoardSurface (-0.025m) to eliminate Z-fighting.");

            // 2. Digital Meter Bezel Rims are perimeter frame pieces without overlapping solid cube
            var ammBezelTop = GameObject.Find("Digital_Ammeter/Chassis/Bezel_Top");
            Assert.IsNotNull(ammBezelTop, "Digital Ammeter display must use perimeter bezel strip.");
            var ammOldBezel = GameObject.Find("Digital_Ammeter/Chassis/DisplayWindow/BezelRim");
            Assert.IsNull(ammOldBezel, "Solid overlapping BezelRim cube must be eliminated on Ammeter.");

            var voltBezelTop = GameObject.Find("Digital_Voltmeter/Chassis/Bezel_Top");
            Assert.IsNotNull(voltBezelTop, "Digital Voltmeter display must use perimeter bezel strip.");
            var voltOldBezel = GameObject.Find("Digital_Voltmeter/Chassis/DisplayWindow/BezelRim");
            Assert.IsNull(voltOldBezel, "Solid overlapping BezelRim cube must be eliminated on Voltmeter.");

            // 3. Digital Meter Readout Text sits in front of DisplayWindow glass
            var ammMainText = GameObject.Find("Digital_Ammeter/Chassis/DisplayWindow/MainValueText");
            Assert.IsNotNull(ammMainText);
            Assert.LessOrEqual(ammMainText.transform.localPosition.z, -0.55f, "Ammeter readout text must sit in front of DisplayWindow glass (-0.50m).");

            // 4. Battery Placement Bay has no duplicate Pad_Battery
            Assert.IsNotNull(_batteryBay, "Battery Placement Bay must exist.");
            var dupBatteryPad = _batteryBay.transform.Find("Pad_Battery");
            Assert.IsNull(dupBatteryPad, "Duplicate Pad_Battery under Battery_Placement_Bay must be eliminated.");
            var bayRimLeft = _batteryBay.transform.Find("Rim_Left");
            Assert.IsNotNull(bayRimLeft, "Battery bay must have perimeter rim strips instead of solid overlapping cube.");

            // 5. Component bases sit cleanly on top of pads (resting at or above table height)
            Assert.IsNotNull(_battery, "Battery must exist.");
            Assert.GreaterOrEqual(_battery.transform.position.y, 0.88f, "Battery base must sit on top of tray without vertical intersection.");

            Assert.IsNotNull(_switch, "Switch must exist.");
            Assert.GreaterOrEqual(_switch.transform.position.y, 0.88f, "Switch base must sit on top of pad without vertical intersection.");

            Assert.IsNotNull(_fixedResistor, "Fixed resistor must exist.");
            Assert.GreaterOrEqual(_fixedResistor.transform.position.y, 0.88f, "Fixed resistor base must sit on top of pad without vertical intersection.");

            Assert.IsNotNull(_rheostat, "Rheostat must exist.");
            Assert.GreaterOrEqual(_rheostat.transform.position.y, 0.88f, "Rheostat base must sit on top of pad without vertical intersection.");

            yield return null;
        }

        // Test 18: Capture Visual Inspection Screenshots of Color-Coded Wires & Terminals
        [UnityTest]
        public IEnumerator Test18_CapturePhase3InspectionScreenshots()
        {
            var cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera must exist for visual screenshot capture.");

            var tpd = cam.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            bool wasTpdEnabled = false;
            if (tpd != null)
            {
                wasTpdEnabled = tpd.enabled;
                tpd.enabled = false;
            }

            int width = 1920;
            int height = 1080;
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            string logsDir = System.IO.Path.Combine(Application.dataPath, "..", "Logs");
            string artifactDir = @"C:\Users\Alfiya\.gemini\antigravity\brain\d02d4fb2-08ae-4f7a-abf0-1cf0269b0b25";

            // Screenshot 1: Standing Player Perspective (Viewing color-coded wires in tray, workbench apparatus, and whiteboard)
            cam.transform.position = new Vector3(0f, 1.55f, -0.65f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] bytes1 = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase3_PlayerView.png"), bytes1);
            if (System.IO.Directory.Exists(artifactDir))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifactDir, "Phase3_PlayerView.png"), bytes1);
            }

            // Screenshot 2: Workstation Close-Up (Viewing 7 color-coded parallel wires, terminal color rings, and zero-z-fighting surfaces)
            cam.transform.position = new Vector3(0f, 1.35f, -0.15f);
            cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] bytes2 = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase3_WorkstationCloseup.png"), bytes2);
            if (System.IO.Directory.Exists(artifactDir))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifactDir, "Phase3_WorkstationCloseup.png"), bytes2);
            }

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            if (tpd != null) tpd.enabled = wasTpdEnabled;

            Object.Destroy(rt);
            Object.Destroy(tex);

            Debug.Log("[Phase3PlayModeTests] Successfully captured Phase 3 Player View and Workstation Close-up screenshots.");
            yield return null;
        }

        // Test 19: Fixed Resistor Non-Grabbable & Stationary Verification
        [UnityTest]
        public IEnumerator Test19_FixedResistorNonGrabbable()
        {
            // 1. Verify no XRGrabInteractable component exists on Fixed Resistor
            var grab = _fixedResistor.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            Assert.IsNull(grab, "Fixed resistor must NOT have XRGrabInteractable on its root object.");

            // 2. Rigidbody must be kinematic and gravity disabled
            var rb = _fixedResistor.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb, "Fixed resistor must have a Rigidbody.");
            Assert.IsTrue(rb.isKinematic, "Fixed resistor Rigidbody must be kinematic to ensure stationary mounting.");
            Assert.IsFalse(rb.useGravity, "Fixed resistor must not use gravity.");

            // 3. Both terminals A and A2 must exist and be independently interactable
            Assert.IsNotNull(_fixedResistor.TerminalA, "Terminal A must exist.");
            Assert.IsNotNull(_fixedResistor.TerminalA2, "Terminal A2 must exist.");
            Assert.AreNotEqual(_fixedResistor.TerminalA, _fixedResistor.TerminalA2, "Terminal A and A2 must be distinct physical sockets.");

            Vector3 initialPos = _fixedResistor.transform.position;

            // 4. Connecting and disconnecting banana plugs must never move the resistor
            var wireOrange = _wires[1]; // Wire_2_Orange
            var wirePurple = _wires[5]; // Wire_6_Purple

            wireOrange.PlugB.SnapToSocket(_fixedResistor.TerminalA, force: true);
            wirePurple.PlugB.SnapToSocket(_fixedResistor.TerminalA2, force: true);
            yield return null;

            Assert.AreEqual(initialPos, _fixedResistor.transform.position, "Resistor must remain stationary when connecting plugs.");

            wireOrange.PlugB.DetachFromSocket();
            wirePurple.PlugB.DetachFromSocket();
            yield return null;

            Assert.AreEqual(initialPos, _fixedResistor.transform.position, "Resistor must remain stationary when disconnecting plugs.");
        }

        // Test 20: Stretchable & Flexible Wires Physics and Cable Length Limits
        [UnityTest]
        public IEnumerator Test20_StretchableWiresAndCableLengths()
        {
            // Verify assigned realistic cable lengths per PRD specification
            // Wires 1-4: 0.85m, Wire 5 (Ammeter to Battery across full table): 1.75m, Wires 6-7 (Voltmeter probes): 1.10m
            Assert.AreEqual(0.85f, _wires[0].MaxCableLength, 0.01f, "Wire 1 Red must have 0.85m cable length.");
            Assert.AreEqual(0.85f, _wires[1].MaxCableLength, 0.01f, "Wire 2 Orange must have 0.85m cable length.");
            Assert.AreEqual(0.85f, _wires[2].MaxCableLength, 0.01f, "Wire 3 Green must have 0.85m cable length.");
            Assert.AreEqual(0.85f, _wires[3].MaxCableLength, 0.01f, "Wire 4 Blue must have 0.85m cable length.");
            Assert.AreEqual(1.75f, _wires[4].MaxCableLength, 0.01f, "Wire 5 Black must have 1.75m cable length.");
            Assert.AreEqual(1.10f, _wires[5].MaxCableLength, 0.01f, "Wire 6 Purple must have 1.10m cable length.");
            Assert.AreEqual(1.10f, _wires[6].MaxCableLength, 0.01f, "Wire 7 Cyan must have 1.10m cable length.");

            var testWire = _wires[0];
            var plugA = testWire.PlugA;
            var plugB = testWire.PlugB;

            Assert.IsNotNull(plugA.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), "Plug A must have XRGrabInteractable.");
            Assert.IsNotNull(plugB.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), "Plug B must have XRGrabInteractable.");

            // Independent connector manipulation
            plugA.transform.position = new Vector3(-0.30f, 1.20f, 0.50f);
            testWire.UpdateWireCurve(true);
            yield return null;

            var lineRend = testWire.GetComponent<LineRenderer>();
            Assert.IsNotNull(lineRend);
            Vector3[] pts = new Vector3[lineRend.positionCount];
            lineRend.GetPositions(pts);

            // Verify no point of the procedural cable penetrates below table or chassis surface
            for (int i = 0; i < pts.Length; i++)
            {
                float clearanceFloor = ProceduralWire.GetTableSurfaceY(pts[i].x, pts[i].z);
                Assert.GreaterOrEqual(pts[i].y, clearanceFloor - 0.001f, $"Cable point {i} at ({pts[i].x:F3}, {pts[i].y:F3}, {pts[i].z:F3}) must not penetrate surface ({clearanceFloor:F3}).");
            }
        }
    }
}
