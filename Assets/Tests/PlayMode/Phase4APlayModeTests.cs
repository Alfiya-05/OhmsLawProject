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
    public class Phase4APlayModeTests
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
            Assert.IsNotNull(_engine, "ElectricalCircuitEngine must exist in the scene.");
            _engine.InitializeEngine();

            _battery = Object.FindFirstObjectByType<BatteryComponent>();
            _batteryBay = Object.FindFirstObjectByType<ComponentPlacementSocket>();
            _switch = Object.FindFirstObjectByType<SwitchLever>();
            _fixedResistor = Object.FindFirstObjectByType<FixedResistorComponent>();
            _rheostat = Object.FindFirstObjectByType<RheostatKnob>();

            var meters = Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) _ammeter = m;
                if (m.Type == MeterType.Voltmeter) _voltmeter = m;
            }

            _wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(_wires.Length, 7, "All 7 laboratory wires must be present.");
            System.Array.Sort(_wires, (a, b) => string.CompareOrdinal(a.name, b.name));

            // Reset components to default state
            DisconnectAllWires();
            if (_batteryBay != null && _battery != null)
            {
                _batteryBay.PlaceComponent(_battery.gameObject);
            }
            if (_switch != null)
            {
                _switch.SetSwitchState(false);
            }
            if (_rheostat != null)
            {
                _rheostat.SetResistance(20f);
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

            // Wire 6 Purple: Voltmeter (+) -> Fixed Resistor A2 (measures across 20Ω fixed resistor)
            _wires[5].PlugA.SnapToSocket(_voltmeter.PositiveTerminal, force: true);
            _wires[5].PlugB.SnapToSocket(_fixedResistor.TerminalA2, force: true);

            // Wire 7 Cyan: Voltmeter (-) -> Fixed Resistor B
            _wires[6].PlugA.SnapToSocket(_voltmeter.NegativeTerminal, force: true);
            _wires[6].PlugB.SnapToSocket(_fixedResistor.TerminalB, force: true);

            _engine.EvaluateCircuit();
        }

        // Test 1: Rheostat minimum resistance: 10Ω
        [UnityTest]
        public IEnumerator Test01_RheostatMinimumResistance_10Ohms()
        {
            Assert.AreEqual(10f, _rheostat.MinResistance, "Rheostat minimum resistance specification must be 10 Ω.");

            // Setting below minimum must clamp to 10Ω
            _rheostat.SetResistance(0f);
            yield return null;
            Assert.AreEqual(10f, _rheostat.Resistance, 0.001f, "Rheostat resistance must clamp at minimum 10 Ω.");

            _rheostat.SetResistance(10f);
            yield return null;
            Assert.AreEqual(10f, _rheostat.Resistance, 0.001f);
        }

        // Test 2: Rheostat maximum resistance: 100Ω
        [UnityTest]
        public IEnumerator Test02_RheostatMaximumResistance_100Ohms()
        {
            Assert.AreEqual(100f, _rheostat.MaxResistance, "Rheostat maximum resistance specification must be 100 Ω.");

            // Setting above maximum must clamp to 100Ω
            _rheostat.SetResistance(200f);
            yield return null;
            Assert.AreEqual(100f, _rheostat.Resistance, 0.001f, "Rheostat resistance must clamp at maximum 100 Ω.");

            _rheostat.SetResistance(100f);
            yield return null;
            Assert.AreEqual(100f, _rheostat.Resistance, 0.001f);
        }

        // Test 3: Rheostat default resistance: 20Ω
        [UnityTest]
        public IEnumerator Test03_RheostatDefaultResistance_20Ohms()
        {
            var freshRheostat = Object.FindFirstObjectByType<RheostatKnob>();
            Assert.IsNotNull(freshRheostat);
            // Default resistance at start must be 20Ω
            Assert.AreEqual(20f, freshRheostat.Resistance, 0.001f, "Rheostat initial resistance must be 20 Ω.");
            yield return null;
        }

        // Test 4: Correct current at 10Ω rheostat resistance: 166.67mA
        [UnityTest]
        public IEnumerator Test04_CorrectCurrentAt10Ohms_166_67mA()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(10f);
            yield return null;

            // Total R = 20 + 10 = 30 Ω; I = 5.0 / 30 = 0.166667 A = 166.67 mA
            float expectedMA = (5.0f / 30.0f) * 1000f; // 166.667 mA
            Assert.AreEqual(0.16667f, _engine.CurrentAmperes, 0.001f);
            Assert.AreEqual(expectedMA, _engine.CurrentMilliamps, 0.1f);
            Assert.AreEqual(expectedMA, _ammeter.DisplayedMilliamps, 0.1f);
            StringAssert.Contains("166.67 mA", _ammeter.MainText, "Ammeter display must show 166.67 mA at 10Ω rheostat resistance.");
        }

        // Test 5: Correct current at 20Ω rheostat resistance: 125mA
        [UnityTest]
        public IEnumerator Test05_CorrectCurrentAt20Ohms_125mA()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            yield return null;

            // Total R = 20 + 20 = 40 Ω; I = 5.0 / 40 = 0.125 A = 125.0 mA
            Assert.AreEqual(0.125f, _engine.CurrentAmperes, 0.001f);
            Assert.AreEqual(125.0f, _engine.CurrentMilliamps, 0.1f);
            Assert.AreEqual(125.0f, _ammeter.DisplayedMilliamps, 0.1f);
            StringAssert.Contains("125.00 mA", _ammeter.MainText, "Ammeter display must show 125.00 mA at 20Ω rheostat resistance.");
        }

        // Test 6: Correct current at 40Ω rheostat resistance: 83.33mA
        [UnityTest]
        public IEnumerator Test06_CorrectCurrentAt40Ohms_83_33mA()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(40f);
            yield return null;

            // Total R = 20 + 40 = 60 Ω; I = 5.0 / 60 = 0.083333 A = 83.33 mA
            float expectedMA = (5.0f / 60.0f) * 1000f; // 83.333 mA
            Assert.AreEqual(0.08333f, _engine.CurrentAmperes, 0.001f);
            Assert.AreEqual(expectedMA, _engine.CurrentMilliamps, 0.1f);
            Assert.AreEqual(expectedMA, _ammeter.DisplayedMilliamps, 0.1f);
            StringAssert.Contains("83.33 mA", _ammeter.MainText, "Ammeter display must show 83.33 mA at 40Ω rheostat resistance.");
        }

        // Test 7: Correct current at 60Ω rheostat resistance: 62.50mA
        [UnityTest]
        public IEnumerator Test07_CorrectCurrentAt60Ohms_62_50mA()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(60f);
            yield return null;

            // Total R = 20 + 60 = 80 Ω; I = 5.0 / 80 = 0.0625 A = 62.50 mA
            float expectedMA = (5.0f / 80.0f) * 1000f; // 62.50 mA
            Assert.AreEqual(0.0625f, _engine.CurrentAmperes, 0.001f);
            Assert.AreEqual(expectedMA, _engine.CurrentMilliamps, 0.1f);
            Assert.AreEqual(expectedMA, _ammeter.DisplayedMilliamps, 0.1f);
            StringAssert.Contains("62.50 mA", _ammeter.MainText, "Ammeter display must show 62.50 mA at 60Ω rheostat resistance.");
        }

        // Test 8: Correct current at 100Ω rheostat resistance: 41.67mA
        [UnityTest]
        public IEnumerator Test08_CurrentAt100Ohms_41_67mA()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(100f);
            yield return null;

            // Total R = 20 + 100 = 120 Ω; I = 5.0 / 120 = 0.041667 A = 41.67 mA
            float expectedMA = (5.0f / 120.0f) * 1000f; // 41.667 mA
            Assert.AreEqual(0.04167f, _engine.CurrentAmperes, 0.001f);
            Assert.AreEqual(expectedMA, _engine.CurrentMilliamps, 0.1f);
            Assert.AreEqual(expectedMA, _ammeter.DisplayedMilliamps, 0.1f);
            StringAssert.Contains("41.67 mA", _ammeter.MainText, "Ammeter display must show 41.67 mA at 100Ω rheostat resistance.");
        }

        // Test 9: Ammeter updates automatically when resistance changes
        [UnityTest]
        public IEnumerator Test09_AmmeterUpdatesWhenResistanceChanges()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);

            // Step through resistances, verify ammeter automatically updates without manual polling
            float[] testR = { 10f, 20f, 30f, 50f, 75f, 100f };
            foreach (float r in testR)
            {
                _rheostat.SetResistance(r);
                yield return null;

                float expectedI = 5.0f / (20.0f + r);
                float expectedMA = expectedI * 1000f;

                Assert.AreEqual(expectedI, _engine.CurrentAmperes, 0.001f, $"CurrentAmperes must update for R={r}Ω");
                Assert.AreEqual(expectedI, _ammeter.DisplayedValue, 0.001f, $"Ammeter DisplayedValue must update for R={r}Ω");
                Assert.AreEqual(expectedMA, _ammeter.DisplayedMilliamps, 0.2f, $"Ammeter DisplayedMilliamps must update for R={r}Ω");
            }
        }

        // Test 10: Voltmeter updates correctly across fixed resistor and combination
        [UnityTest]
        public IEnumerator Test10_VoltmeterUpdatesCorrectly()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);

            // 1. Across Fixed Resistor (20Ω): V = I * 20Ω
            _rheostat.SetResistance(20f); // I = 0.125 A -> V = 2.50 V
            yield return null;
            Assert.AreEqual(2.50f, _engine.MeasuredVoltage, 0.05f, "Voltmeter across 20Ω fixed resistor at R_rheo=20Ω must measure 2.50 V.");
            Assert.AreEqual(2.50f, _voltmeter.DisplayedValue, 0.05f);
            StringAssert.Contains("2.50 V", _voltmeter.MainText);

            _rheostat.SetResistance(10f); // I = 0.16667 A -> V = 0.16667 * 20 = 3.33 V
            yield return null;
            Assert.AreEqual(3.33f, _engine.MeasuredVoltage, 0.05f, "Voltmeter across 20Ω fixed resistor at R_rheo=10Ω must measure 3.33 V.");

            _rheostat.SetResistance(60f); // I = 0.0625 A -> V = 0.0625 * 20 = 1.25 V
            yield return null;
            Assert.AreEqual(1.25f, _engine.MeasuredVoltage, 0.05f, "Voltmeter across 20Ω fixed resistor at R_rheo=60Ω must measure 1.25 V.");

            // 2. Across Entire Resistor Combination (Fixed + Rheostat): V = Supply Voltage = 5.00 V
            // Move Wire 7 (Voltmeter -) to Rheostat Out2
            _wires[6].PlugB.SnapToSocket(_rheostat.TerminalOut2, force: true);
            _engine.EvaluateCircuit();
            yield return null;
            Assert.AreEqual(5.00f, _engine.MeasuredVoltage, 0.05f, "Voltmeter across complete resistor combination must measure 5.00 V.");
            Assert.AreEqual(5.00f, _voltmeter.DisplayedValue, 0.05f);
            StringAssert.Contains("5.00 V", _voltmeter.MainText);

            // 3. Disconnected Voltmeter Probes -> Must read 0.00 V
            _wires[5].PlugA.DetachFromSocket();
            _wires[6].PlugA.DetachFromSocket();
            _engine.EvaluateCircuit();
            yield return null;
            Assert.AreEqual(0.0f, _engine.MeasuredVoltage, 0.001f, "Disconnected voltmeter probes must measure 0 V.");
            Assert.AreEqual(0.0f, _voltmeter.DisplayedValue, 0.001f);
            StringAssert.Contains("0.00 V", _voltmeter.MainText);
            StringAssert.Contains("STANDBY", _voltmeter.SecondaryText);
        }

        // Test 11: Switch OFF produces zero current
        [UnityTest]
        public IEnumerator Test11_SwitchOffProducesZeroCurrent()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            yield return null;
            Assert.Greater(_engine.CurrentAmperes, 0.01f);

            // Switch OFF
            _switch.SetSwitchState(false);
            yield return null;

            Assert.IsFalse(_switch.IsClosed, "Switch must report IsClosed == false.");
            Assert.IsFalse(_engine.IsCircuitComplete, "Circuit must become incomplete when switch is opened.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must be 0 when switch is OFF.");
            Assert.AreEqual(0.0f, _engine.CurrentMilliamps, "Current (mA) must be 0 when switch is OFF.");
            Assert.AreEqual(0.0f, _ammeter.DisplayedValue, "Ammeter must display 0 when switch is OFF.");
            StringAssert.Contains("0.00 mA", _ammeter.MainText);
            Assert.IsFalse(_ammeter.IsCircuitActive);
        }

        // Test 12: Incomplete circuit produces zero current
        [UnityTest]
        public IEnumerator Test12_IncompleteCircuitProducesZeroCurrent()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            yield return null;
            Assert.IsTrue(_engine.IsCircuitComplete);

            // Disconnect series wire 3 (Fixed Resistor -> Rheostat)
            _wires[2].PlugA.DetachFromSocket();
            yield return null;

            Assert.IsFalse(_engine.IsCircuitComplete, "Circuit must be incomplete when series wire is disconnected.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must drop to 0 when wire is disconnected.");
            Assert.AreEqual(0.0f, _ammeter.DisplayedValue, "Ammeter must read 0 for incomplete circuit.");
            StringAssert.Contains("0.00 mA", _ammeter.MainText);

            // Reconnect wire 3 -> current must restore
            _wires[2].PlugA.SnapToSocket(_fixedResistor.TerminalB, force: true);
            yield return null;

            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit must restore when wire is reconnected.");
            Assert.AreEqual(0.125f, _engine.CurrentAmperes, 0.001f);
            StringAssert.Contains("125.00 mA", _ammeter.MainText);
        }

        // Test 13: Battery removal produces zero current
        [UnityTest]
        public IEnumerator Test13_BatteryRemovalProducesZeroCurrent()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            yield return null;
            Assert.IsTrue(_engine.IsCircuitComplete);

            // Remove battery from workstation bay
            _batteryBay.RemoveComponent();
            _battery.SetInstalledState(false);
            yield return null;

            Assert.IsFalse(_battery.IsInstalledInBay, "Battery must report IsInstalledInBay == false.");
            Assert.IsFalse(_engine.IsCircuitComplete, "Circuit must be incomplete when battery is removed.");
            Assert.AreEqual(0.0f, _engine.CurrentAmperes, "Current must drop to 0 when battery is removed.");
            Assert.AreEqual(0.0f, _ammeter.DisplayedValue, "Ammeter must read 0 when battery is removed.");
            StringAssert.Contains("0.00 mA", _ammeter.MainText);

            // Place battery back in bay
            _batteryBay.PlaceComponent(_battery.gameObject);
            yield return null;

            Assert.IsTrue(_battery.IsInstalledInBay);
            Assert.IsTrue(_engine.IsCircuitComplete, "Circuit must restore when battery is docked.");
            Assert.AreEqual(0.125f, _engine.CurrentAmperes, 0.001f);
        }

        // Test 14: Rheostat knob XR Grab Interactable configuration, mounting stability, and angle clamping
        [UnityTest]
        public IEnumerator Test14_RheostatKnobXRGrabInteractableConfigured()
        {
            Assert.IsNotNull(_rheostat.GrabInteractable, "Rheostat knob must have XRGrabInteractable configured.");
            Assert.IsNotNull(_rheostat.KnobRigidbody, "Rheostat knob must have a Rigidbody attached.");

            // Verify the knob stays strictly at its mounting position
            var knobTransform = _rheostat.transform.Find("AdjustmentKnob");
            Assert.IsNotNull(knobTransform, "AdjustmentKnob transform must exist under Rheostat.");

            Vector3 initialPos = knobTransform.localPosition;

            // Rotate knob by angles and verify position remains anchored
            _rheostat.RotateKnobDelta(45f);
            yield return null;
            Assert.AreEqual(initialPos.x, knobTransform.localPosition.x, 0.001f, "Knob must not translate along X.");
            Assert.AreEqual(initialPos.y, knobTransform.localPosition.y, 0.001f, "Knob must not translate along Y.");
            Assert.AreEqual(initialPos.z, knobTransform.localPosition.z, 0.001f, "Knob must not translate along Z.");

            // Verify resistance mapping
            _rheostat.SetResistance(10f);
            Assert.AreEqual(0f, _rheostat.CurrentAngle, 0.01f, "Knob angle at 10Ω must be 0 degrees.");

            _rheostat.SetResistance(100f);
            Assert.AreEqual(270f, _rheostat.CurrentAngle, 0.01f, "Knob angle at 100Ω must be 270 degrees.");

            _rheostat.SetResistance(20f);
            Assert.AreEqual(30f, _rheostat.CurrentAngle, 0.1f, "Knob angle at default 20Ω must be 30 degrees (1/9 of 270°).");

            // Verify Rheostat base and resistance body are NOT grabbable
            var baseGrab = _rheostat.GetComponent<XRGrabInteractable>();
            Assert.IsNull(baseGrab, "Rheostat root object must NOT have XRGrabInteractable.");
            var standAGrab = _rheostat.transform.Find("StandA")?.GetComponent<XRGrabInteractable>();
            Assert.IsNull(standAGrab, "StandA must NOT have XRGrabInteractable.");
            var coreGrab = _rheostat.transform.Find("PorcelainCore")?.GetComponent<XRGrabInteractable>();
            Assert.IsNull(coreGrab, "PorcelainCore must NOT have XRGrabInteractable.");

            // Verify knob interaction colliders are bounded to the physical knob (no oversized structure)
            Assert.AreEqual(1, _rheostat.GrabInteractable.colliders.Count, "AdjustmentKnob XRGrabInteractable must explicitly contain only the knob collider.");
            var pointerNeedle = knobTransform.Find("PointerNeedle");
            Assert.IsNotNull(pointerNeedle, "Pointer needle indicator must exist on rotary adjustment knob.");
            var dialPlate = _rheostat.transform.Find("DialScalePlate");
            Assert.IsNotNull(dialPlate, "Dial scale plate must exist under rotary adjustment knob.");

            // Verify knob sizing & alignment proportions
            var coreTransform = _rheostat.transform.Find("PorcelainCore");
            Assert.IsNotNull(coreTransform, "PorcelainCore must exist.");
            float bodyDiameter = coreTransform.localScale.x; // 0.065m
            float knobDiameter = knobTransform.localScale.x; // 0.042m
            Assert.Less(knobDiameter, bodyDiameter, "Knob diameter must be clearly smaller than the rheostat cylindrical body.");
            Assert.GreaterOrEqual(knobDiameter, 0.035f, "Knob diameter must preserve a comfortable VR grip size (>= 35mm).");
            Assert.LessOrEqual(knobTransform.localPosition.y, 0.143f, "Knob must be seated directly on dial plate / slider carriage without floating gap.");
        }

        // Test 15: Capture visual inspection screenshots of live meters and interactive rheostat
        [UnityTest]
        public IEnumerator Test15_CapturePhase4AInspectionScreenshots()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            _rheostat.SetResistance(20f);
            _engine.EvaluateCircuit();
            yield return null;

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

            // Screenshot 1: Standing Player Perspective (Viewing live digital meters, closed circuit, and whiteboard)
            cam.transform.position = new Vector3(0f, 1.55f, -0.65f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] bytes1 = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase4A_PlayerView.png"), bytes1);
            if (System.IO.Directory.Exists(artifactDir))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifactDir, "Phase4A_PlayerView.png"), bytes1);
            }

            // Screenshot 2: Workstation Close-Up (Focused on Digital Ammeter, Voltmeter, and Rheostat Dial)
            cam.transform.position = new Vector3(0.35f, 1.30f, 0.05f);
            cam.transform.rotation = Quaternion.Euler(38f, -15f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] bytes2 = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase4A_MetersCloseup.png"), bytes2);
            if (System.IO.Directory.Exists(artifactDir))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifactDir, "Phase4A_MetersCloseup.png"), bytes2);
            }

            // Screenshot 3: Rheostat Close-Up (Focused on rotary dial, pointer needle, and calibrated scale)
            cam.transform.position = new Vector3(0.35f, 1.15f, -0.22f);
            cam.transform.rotation = Quaternion.Euler(32f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] bytes3 = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase4A_RheostatCloseup.png"), bytes3);
            if (System.IO.Directory.Exists(artifactDir))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(artifactDir, "Phase4A_RheostatCloseup.png"), bytes3);
            }

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            if (tpd != null) tpd.enabled = wasTpdEnabled;

            Object.Destroy(rt);
            Object.Destroy(tex);

            Debug.Log("[Phase4APlayModeTests] Successfully captured Phase 4A Player View and Meters Close-up screenshots.");
            yield return null;
        }

        // Test 16: Comprehensive rotary interaction, 5-point resistance mapping, and mechanical anchoring
        [UnityTest]
        public IEnumerator Test16_RheostatKnobRotationAndResistanceMappingVerification()
        {
            ConnectFullCircuit();
            _switch.SetSwitchState(true);
            yield return null;

            var interactable = _rheostat.Interactable;
            Assert.IsNotNull(interactable, "AdjustmentKnob must have interactable.");
            Assert.IsTrue(interactable is XRSimpleInteractable, "AdjustmentKnob must use XRSimpleInteractable so the knob never follows or attaches to the VR controller.");
            Assert.IsTrue(_rheostat.KnobRigidbody.isKinematic, "Knob Rigidbody must be kinematic so physics engine cannot displace it.");

            var knobTransform = _rheostat.transform.Find("AdjustmentKnob");
            Vector3 mountPos = knobTransform.localPosition;

            // Mapping checkpoints: 0° -> 10Ω, 30° -> 20Ω, 90° -> 40Ω, 150° -> 60Ω, 270° -> 100Ω
            float[] testAngles = { 0f, 30f, 90f, 150f, 270f };
            float[] expectedResistances = { 10f, 20f, 40f, 60f, 100f };
            float[] expectedCurrents = { 0.16667f, 0.125f, 0.08333f, 0.0625f, 0.04167f };

            for (int i = 0; i < testAngles.Length; i++)
            {
                float angle = testAngles[i];
                float expectedR = expectedResistances[i];
                float expectedI = expectedCurrents[i];

                _rheostat.SetResistance(expectedR);
                yield return null;

                Assert.AreEqual(angle, _rheostat.CurrentAngle, 0.15f, $"Knob angle at {expectedR}Ω must be {angle}°.");
                Assert.AreEqual(expectedR, _rheostat.Resistance, 0.01f, $"Resistance at {angle}° must be {expectedR}Ω.");
                Assert.AreEqual(expectedI, _engine.CurrentAmperes, 0.002f, $"Circuit current at {expectedR}Ω must be {expectedI}A.");

                // Verify knob mounting position is strictly preserved
                Assert.AreEqual(mountPos.x, knobTransform.localPosition.x, 0.001f, "Knob must not translate along X.");
                Assert.AreEqual(mountPos.y, knobTransform.localPosition.y, 0.001f, "Knob must not translate along Y.");
                Assert.AreEqual(mountPos.z, knobTransform.localPosition.z, 0.001f, "Knob must not translate along Z.");
            }

            // Test rotary clamping:
            // Delta below 0° must clamp to 0° (10Ω)
            _rheostat.RotateKnobDelta(-100f);
            yield return null;
            Assert.AreEqual(0f, _rheostat.CurrentAngle, 0.01f, "Knob angle cannot go below 0°.");
            Assert.AreEqual(10f, _rheostat.Resistance, 0.01f, "Resistance cannot go below 10Ω.");

            // Delta above 270° must clamp to 270° (100Ω)
            _rheostat.RotateKnobDelta(500f);
            yield return null;
            Assert.AreEqual(270f, _rheostat.CurrentAngle, 0.01f, "Knob angle cannot exceed 270°.");
            Assert.AreEqual(100f, _rheostat.Resistance, 0.01f, "Resistance cannot exceed 100Ω.");

            // Default state restoration: 30° -> 20Ω
            _rheostat.SetResistance(20f);
            yield return null;
            Assert.AreEqual(30f, _rheostat.CurrentAngle, 0.1f, "Default state must be 30° at 20Ω.");
            Assert.AreEqual(0.125f, _engine.CurrentAmperes, 0.001f, "Default current must be 125mA.");
        }
    }
}
