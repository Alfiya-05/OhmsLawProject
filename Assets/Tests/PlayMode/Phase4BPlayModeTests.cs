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
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.Tests.PlayMode
{
    public class Phase4BPlayModeTests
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
        private LiveGraphDisplay _liveGraph;
        private RecordButtonDesk _deskRecordButton;
        private ExperimentManager _expManager;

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
            yield return new WaitForSeconds(0.15f);

            _engine = Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            Assert.IsNotNull(_engine, "ElectricalCircuitEngine must exist in scene.");
            _engine.InitializeEngine();

            _battery = Object.FindFirstObjectByType<BatteryComponent>();
            _batteryBay = Object.FindFirstObjectByType<ComponentPlacementSocket>();
            _switch = Object.FindFirstObjectByType<SwitchLever>();
            _fixedResistor = Object.FindFirstObjectByType<FixedResistorComponent>();
            _rheostat = Object.FindFirstObjectByType<RheostatKnob>();
            _liveGraph = Object.FindFirstObjectByType<LiveGraphDisplay>();
            _deskRecordButton = Object.FindFirstObjectByType<RecordButtonDesk>();
            _expManager = Object.FindFirstObjectByType<ExperimentManager>();

            var meters = Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) _ammeter = m;
                if (m.Type == MeterType.Voltmeter) _voltmeter = m;
            }

            _wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            System.Array.Sort(_wires, (a, b) => string.CompareOrdinal(a.name, b.name));

            // Reset state
            DisconnectAllWires();
            if (_batteryBay != null && _battery != null)
            {
                _batteryBay.PlaceComponent(_battery.gameObject);
                _battery.SetInstalledState(true);
            }
            if (_switch != null)
            {
                _switch.SetSwitchState(false);
            }
            if (_rheostat != null)
            {
                _rheostat.SetResistance(20f);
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

        private void ConnectFullCircuit()
        {
            DisconnectAllWires();
            if (_batteryBay != null && _battery != null)
            {
                _batteryBay.PlaceComponent(_battery.gameObject);
                _battery.SetInstalledState(true);
            }

            // Wire 1 Red: Battery (+) -> Switch In
            _wires[0].PlugA.SnapToSocket(_battery.PositiveTerminal, force: true);
            _wires[0].PlugB.SnapToSocket(_switch.TerminalIn, force: true);

            // Wire 2 Orange: Switch Out -> Fixed Resistor A
            _wires[1].PlugA.SnapToSocket(_switch.TerminalOut, force: true);
            _wires[1].PlugB.SnapToSocket(_fixedResistor.TerminalA, force: true);

            // Wire 3 Green: Fixed Resistor B -> Rheostat In
            _wires[2].PlugA.SnapToSocket(_fixedResistor.TerminalB, force: true);
            _wires[2].PlugB.SnapToSocket(_rheostat.TerminalIn, force: true);

            // Wire 4 Blue: Rheostat Out -> Ammeter (+)
            _wires[3].PlugA.SnapToSocket(_rheostat.TerminalOut, force: true);
            _wires[3].PlugB.SnapToSocket(_ammeter.PositiveTerminal, force: true);

            // Wire 5 Black: Ammeter (-) -> Battery (-)
            _wires[4].PlugA.SnapToSocket(_ammeter.NegativeTerminal, force: true);
            _wires[4].PlugB.SnapToSocket(_battery.NegativeTerminal, force: true);

            // Wire 6 Purple: Voltmeter (+) -> Fixed Resistor A2
            _wires[5].PlugA.SnapToSocket(_voltmeter.PositiveTerminal, force: true);
            _wires[5].PlugB.SnapToSocket(_fixedResistor.TerminalA2, force: true);

            // Wire 7 Cyan: Voltmeter (-) -> Fixed Resistor B
            _wires[6].PlugA.SnapToSocket(_voltmeter.NegativeTerminal, force: true);
            _wires[6].PlugB.SnapToSocket(_fixedResistor.TerminalB, force: true);

            _engine.EvaluateCircuit();
        }

        private void ResetDebounce()
        {
            var propTime = typeof(LiveGraphDisplay).GetField("_lastRecordTimestamp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propTime != null && _liveGraph != null)
            {
                propTime.SetValue(_liveGraph, -100f);
            }
        }

        // Test 1: Invalid / Disconnected circuit cannot record measurements
        [UnityTest]
        public IEnumerator Test01_InvalidCircuitCannotRecordMeasurements()
        {
            DisconnectAllWires();
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            bool result = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsFalse(result, "Disconnected circuit must NOT record measurements.");
            Assert.AreEqual(0, _liveGraph.PointCount, "No points should be recorded for disconnected circuit.");
        }

        // Test 2: Open switch produces no valid measurement
        [UnityTest]
        public IEnumerator Test02_OpenSwitchProducesNoValidMeasurement()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(false);
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            bool result = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsFalse(result, "Circuit with open switch must NOT record measurements.");
            Assert.AreEqual(0, _liveGraph.PointCount);
        }

        // Test 3: Incomplete circuit (battery removed) cannot record measurements
        [UnityTest]
        public IEnumerator Test03_IncompleteCircuitCannotRecordMeasurements()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _batteryBay.RemoveComponent();
            _battery.SetInstalledState(false);
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            bool result = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsFalse(result, "Circuit with missing battery must NOT record measurements.");
            Assert.AreEqual(0, _liveGraph.PointCount);
        }

        // Test 4: Complete circuit produces valid readings
        [UnityTest]
        public IEnumerator Test04_CompleteCircuitProducesValidReadings()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            bool result = _liveGraph.TryRecordCurrentMeasurement();
            Assert.IsTrue(result, "Complete energized circuit must record a valid reading.");
            Assert.AreEqual(1, _liveGraph.PointCount);

            var pt = _liveGraph.RecordedMeasurements[0];
            Assert.AreEqual(1, pt.experimentNumber);
            Assert.AreEqual(5.0f, pt.supplyVoltage, 0.01f);
            Assert.AreEqual(20.0f, pt.fixedResistance, 0.01f);
            Assert.AreEqual(20.0f, pt.variableResistance, 0.01f);
            Assert.AreEqual(40.0f, pt.totalResistance, 0.01f);
            Assert.AreEqual(125.0f, pt.currentMilliamps, 0.5f);
            Assert.AreEqual(2.50f, pt.voltage, 0.05f);
        }

        // Test 5: Rheostat adjustment changes recorded current
        [UnityTest]
        public IEnumerator Test05_RheostatAdjustmentChangesRecordedCurrent()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);

            // Reading 1: 10 Ω rheostat (Total = 30 Ω -> 166.67 mA)
            _rheostat.SetResistance(10f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();

            // Reading 2: 40 Ω rheostat (Total = 60 Ω -> 83.33 mA)
            _rheostat.SetResistance(40f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();

            // Reading 3: 100 Ω rheostat (Total = 120 Ω -> 41.67 mA)
            _rheostat.SetResistance(100f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();

            Assert.AreEqual(3, _liveGraph.PointCount);
            var m1 = _liveGraph.RecordedMeasurements[0];
            var m2 = _liveGraph.RecordedMeasurements[1];
            var m3 = _liveGraph.RecordedMeasurements[2];

            Assert.AreEqual(166.67f, m1.currentMilliamps, 1.0f);
            Assert.AreEqual(83.33f, m2.currentMilliamps, 1.0f);
            Assert.AreEqual(41.67f, m3.currentMilliamps, 1.0f);
        }

        // Test 6: Recorded measurements appear in table
        [UnityTest]
        public IEnumerator Test06_RecordedMeasurementsAppearInTable()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            _engine.EvaluateCircuit();
            yield return null;

            var table = Object.FindFirstObjectByType<MeasurementTableDisplay>();
            Assert.IsNotNull(table, "MeasurementTableDisplay must exist in scene.");

            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();
            yield return null;

            Assert.AreEqual(1, table.RowCount, "Table must have 1 row after recording.");
            Assert.AreEqual(20f, table.Measurements[0].variableResistance, 0.01f);
        }

        // Test 7: Graph plots actual recorded measurements
        [UnityTest]
        public IEnumerator Test07_GraphPlotsActualRecordedMeasurements()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();
            yield return null;

            Assert.AreEqual(1, _liveGraph.RecordedPoints.Count);
            Assert.AreEqual(125.0f, _liveGraph.RecordedPoints[0].currentMilliamps, 0.5f);
        }

        // Test 8: Clear Measurements removes recorded entries and graph points
        [UnityTest]
        public IEnumerator Test08_ClearMeasurementsRemovesRecordedEntriesAndGraphPoints()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            _engine.EvaluateCircuit();
            yield return null;

            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();
            Assert.AreEqual(1, _liveGraph.PointCount);

            _liveGraph.ClearGraph();
            yield return null;

            Assert.AreEqual(0, _liveGraph.PointCount, "PointCount must be 0 after ClearGraph.");
            Assert.AreEqual(0, _liveGraph.RecordedPoints.Count);
            Assert.AreEqual(0, _liveGraph.RecordedMeasurements.Count);
        }

        // Test 9: Three valid readings enable experiment completion
        [UnityTest]
        public IEnumerator Test09_ThreeValidReadingsEnableExperimentCompletion()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);

            // 1 reading
            _rheostat.SetResistance(10f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();

            var mgr = Object.FindFirstObjectByType<ExperimentManager>();
            if (mgr != null) Assert.IsFalse(mgr.IsExperimentComplete);

            // 2 readings
            _rheostat.SetResistance(30f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();
            if (mgr != null) Assert.IsFalse(mgr.IsExperimentComplete);

            // 3 readings
            _rheostat.SetResistance(60f);
            _engine.EvaluateCircuit();
            yield return null;
            ResetDebounce();
            _liveGraph.TryRecordCurrentMeasurement();
            if (mgr != null) Assert.IsTrue(mgr.IsExperimentComplete, "Experiment must be marked complete with 3 valid readings.");
        }

        // Test 10: Existing rheostat interaction remains functional
        [UnityTest]
        public IEnumerator Test10_ExistingRheostatInteractionRemainsFunctional()
        {
            Assert.IsNotNull(_rheostat.SimpleInteractable, "Rheostat knob must retain XRSimpleInteractable.");
            Assert.IsTrue(_rheostat.KnobRigidbody.isKinematic, "Rheostat knob Rigidbody must remain kinematic.");

            _rheostat.SetResistance(10f);
            Assert.AreEqual(0f, _rheostat.CurrentAngle, 0.01f);

            _rheostat.SetResistance(100f);
            Assert.AreEqual(270f, _rheostat.CurrentAngle, 0.01f);

            yield return null;
        }
    }
}
