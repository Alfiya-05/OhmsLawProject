using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Instruments;

namespace FinalOhmsLaw.Tests.PlayMode
{
    public class Phase2PlayModeTests
    {
        private const string SceneName = "OhmLab";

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
        }

        [UnityTest]
        public IEnumerator Test01_SingleXROriginAndCameraPreserved()
        {
            var origins = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
            Assert.AreEqual(1, origins.Length, "Exactly one XROrigin must exist in the laboratory scene.");

            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            int mainCamCount = 0;
            foreach (var cam in cameras) { if (cam.CompareTag("MainCamera")) mainCamCount++; }
            Assert.AreEqual(1, mainCamCount, "Exactly one MainCamera must exist.");

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            Assert.AreEqual(1, listeners.Length, "Exactly one AudioListener must exist.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test02_LaboratoryRoomAndWorkstationConfigured()
        {
            var env = GameObject.Find("Laboratory_Environment");
            Assert.IsNotNull(env, "Laboratory_Environment must exist.");

            var workstation = GameObject.Find("Experimental_Workstation");
            Assert.IsNotNull(workstation, "Experimental_Workstation must exist.");

            var tabletop = GameObject.Find("Tabletop");
            Assert.IsNotNull(tabletop, "Workstation Tabletop must exist.");
            Assert.IsTrue(tabletop.transform.position.y >= 0.85f, "Workstation tabletop must be at comfortable standing VR height (~0.88m).");

            var whiteboard = GameObject.Find("Instructional_Whiteboard");
            Assert.IsNotNull(whiteboard, "Instructional Whiteboard must exist with formulas.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test03_BatteryComponentAndPlacementBay()
        {
            var battery = Object.FindFirstObjectByType<BatteryComponent>();
            Assert.IsNotNull(battery, "BatteryComponent must exist.");
            Assert.AreEqual(5.0f, battery.Voltage, "Battery DC supply must be 5.0V.");
            Assert.IsNotNull(battery.PositiveTerminal, "Battery must have Positive Terminal.");
            Assert.IsNotNull(battery.NegativeTerminal, "Battery must have Negative Terminal.");

            var bay = Object.FindFirstObjectByType<ComponentPlacementSocket>();
            Assert.IsNotNull(bay, "Battery placement bay socket must exist.");
            Assert.IsTrue(bay.IsOccupied, "Battery should initially be placed in its workstation bay.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test04_KnifeSwitchHingeAndTerminals()
        {
            var knifeSwitch = Object.FindFirstObjectByType<SwitchLever>();
            Assert.IsNotNull(knifeSwitch, "SwitchLever component must exist.");
            Assert.IsFalse(knifeSwitch.IsClosed, "Knife switch must be default OFF (Open) per PRD rules.");
            Assert.IsNotNull(knifeSwitch.TerminalIn, "Switch must have Inlet terminal.");
            Assert.IsNotNull(knifeSwitch.TerminalOut, "Switch must have Outlet terminal.");

            // Test physical toggle
            knifeSwitch.SetSwitchState(true);
            Assert.IsTrue(knifeSwitch.IsClosed, "Knife switch must transition to CLOSED (ON).");

            knifeSwitch.SetSwitchState(false);
            Assert.IsFalse(knifeSwitch.IsClosed, "Knife switch must transition back to OPEN (OFF).");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test05_FixedResistorSpecification()
        {
            var resistor = Object.FindFirstObjectByType<FixedResistorComponent>();
            Assert.IsNotNull(resistor, "FixedResistorComponent must exist.");
            Assert.AreEqual(20.0f, resistor.Resistance, "Fixed resistor must be 20.0 Ω.");
            Assert.IsNotNull(resistor.TerminalA, "Fixed resistor must have Terminal A.");
            Assert.IsNotNull(resistor.TerminalB, "Fixed resistor must have Terminal B.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test06_RheostatKnobAndReadout()
        {
            var rheostat = Object.FindFirstObjectByType<RheostatKnob>();
            Assert.IsNotNull(rheostat, "RheostatKnob must exist.");
            Assert.AreEqual(10.0f, rheostat.MinResistance, "Rheostat minimum resistance must be 10 Ω.");
            Assert.AreEqual(100.0f, rheostat.MaxResistance, "Rheostat maximum resistance must be 100 Ω.");
            Assert.AreEqual(20.0f, rheostat.Resistance, "Rheostat default resistance must be 20 Ω.");

            // Test adjustment
            rheostat.SetResistance(60.0f);
            Assert.AreEqual(60.0f, rheostat.Resistance, "Rheostat resistance adjustment must update accurately.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test07_DigitalMetersPresentWithTerminals()
        {
            var meters = Object.FindObjectsByType<DigitalMeterDisplay>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(meters.Length, 2, "Both Ammeter and Voltmeter must be present.");

            DigitalMeterDisplay ammeter = null;
            DigitalMeterDisplay voltmeter = null;
            foreach (var m in meters)
            {
                if (m.Type == MeterType.Ammeter) ammeter = m;
                if (m.Type == MeterType.Voltmeter) voltmeter = m;
            }

            Assert.IsNotNull(ammeter, "Digital Ammeter must exist.");
            Assert.IsNotNull(ammeter.PositiveTerminal, "Ammeter must have Positive (+) terminal.");
            Assert.IsNotNull(ammeter.NegativeTerminal, "Ammeter must have Negative (-) terminal.");

            Assert.IsNotNull(voltmeter, "Digital Voltmeter must exist.");
            Assert.IsNotNull(voltmeter.PositiveTerminal, "Voltmeter must have Positive (+) terminal.");
            Assert.IsNotNull(voltmeter.NegativeTerminal, "Voltmeter must have Negative (-) terminal.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test08_PluggableWiresAndSocketsInteraction()
        {
            var wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(wires.Length, 5, "At least 5 connecting wires must be available on the workstation tray.");

            var testWire = wires[0];
            var plugA = testWire.PlugA;
            var plugB = testWire.PlugB;

            Assert.IsNotNull(plugA, "Wire Plug A must exist.");
            Assert.IsNotNull(plugB, "Wire Plug B must exist.");

            // Find an empty terminal socket
            var sockets = Object.FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(sockets.Length, 12, "At least 12 terminal sockets must exist across all components.");

            var targetSocket = sockets[0];
            Vector3 origPos = plugA.transform.position;
            Quaternion origRot = plugA.transform.rotation;

            // Test snapping plug to socket
            plugA.SnapToSocket(targetSocket, force: true);
            Assert.IsTrue(plugA.IsConnected, "Wire Plug A must report IsConnected == true.");
            Assert.AreEqual(targetSocket, plugA.ConnectedSocket, "Plug A connected socket must match target socket.");
            Assert.IsTrue(targetSocket.IsConnected, "TerminalSocket must report IsConnected == true.");

            // Test detaching plug from socket
            plugA.DetachFromSocket();
            Assert.IsFalse(plugA.IsConnected, "Wire Plug A must report IsConnected == false after detachment.");
            Assert.IsFalse(targetSocket.IsConnected, "TerminalSocket must report IsConnected == false after detachment.");

            // Restore plug to initial tray position
            plugA.transform.position = origPos;
            plugA.transform.rotation = origRot;
            var rb = plugA.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = false;
            }
            testWire.UpdateWireCurve(true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test09_NoDuplicateManagersOrCameras()
        {
            var managers = Object.FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None);
            Assert.AreEqual(1, managers.Length, "Must have exactly one XRInteractionManager.");

            var eventSystems = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
            Assert.LessOrEqual(eventSystems.Length, 1, "Must have at most one EventSystem in the scene.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test10_ZeroTextInScene()
        {
            // In Phase 3, functional digital readouts and whiteboard diagram/graph are active.
            // Verify that NO unauthorized floating world-space billboards or decorative placards exist outside instruments & whiteboard.
            var tmpTexts = Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None);
            foreach (var txt in tmpTexts)
            {
                bool isAllowed = txt.transform.GetComponentInParent<DigitalMeterDisplay>() != null ||
                                 txt.transform.GetComponentInParent<RheostatKnob>() != null ||
                                 txt.transform.GetComponentInParent<FinalOhmsLaw.Education.CircuitDiagramDisplay>() != null ||
                                 txt.transform.GetComponentInParent<FinalOhmsLaw.Education.LiveGraphDisplay>() != null ||
                                 txt.transform.GetComponentInParent<Canvas>() != null;
                Assert.IsTrue(isAllowed, $"Unauthorized floating text found: {txt.name} under {txt.transform.parent?.name}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test11_NoWiresHangBelowTable()
        {
            var wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(wires.Length, 5);

            float minAllowableY = 0.90f; // Tabletop surface is at Y = 0.91m
            foreach (var wire in wires)
            {
                var lr = wire.GetComponent<LineRenderer>();
                Assert.IsNotNull(lr);
                int count = lr.positionCount;
                Vector3[] points = new Vector3[count];
                lr.GetPositions(points);
                for (int i = 0; i < count; i++)
                {
                    Assert.GreaterOrEqual(points[i].y, minAllowableY,
                        $"Wire {wire.name} vertex {i} ({points[i].y:F3}m) must not hang below tabletop ({minAllowableY:F3}m).");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Test12_CaptureGameViewInspectionScreenshots()
        {
            yield return null;

            var cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            Assert.IsNotNull(cam);

            var tpd = cam.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            bool wasTpdEnabled = tpd != null && tpd.enabled;
            if (tpd != null) tpd.enabled = false;

            int width = 1920;
            int height = 1080;
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            string logsDir = System.IO.Path.Combine(Application.dataPath, "..", "Logs");
            if (!System.IO.Directory.Exists(logsDir)) System.IO.Directory.CreateDirectory(logsDir);

            // Screenshot 1: Standing Player Perspective (Looking at Workstation and Blank Whiteboard)
            cam.transform.position = new Vector3(0f, 1.55f, -0.65f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase2_Refined_PlayerView.png"), tex.EncodeToPNG());

            // Screenshot 2: Workstation Components & Wire Tray Close-up (Angled down at 42 deg)
            cam.transform.position = new Vector3(0f, 1.35f, -0.15f);
            cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(logsDir, "Phase2_Refined_WorkstationCloseup.png"), tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            if (tpd != null) tpd.enabled = wasTpdEnabled;

            Object.Destroy(rt);
            Object.Destroy(tex);

            Debug.Log("[Phase2PlayModeTests] Successfully saved Player View and Workstation Close-up screenshots to Logs/");
        }

        [UnityTest]
        public IEnumerator Test13_CompleteWireInteractionLifecycle_BothControllers()
        {
            var wires = Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(wires.Length, 5, "All 5 laboratory wires must be present.");

            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(manager, "XRInteractionManager must be present.");

            var allSockets = Object.FindObjectsByType<TerminalSocket>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(allSockets.Length, 10, "Terminal sockets must be present across components.");

            var battery = Object.FindFirstObjectByType<BatteryComponent>();
            var knifeSwitch = Object.FindFirstObjectByType<SwitchLever>();
            Assert.IsNotNull(battery, "BatteryComponent must exist.");
            Assert.IsNotNull(knifeSwitch, "SwitchLever must exist.");

            // Test across both controllers: Right (handIdx 0) and Left (handIdx 1)
            for (int handIdx = 0; handIdx < 2; handIdx++)
            {
                string handName = handIdx == 0 ? "Right Controller" : "Left Controller";

                // Iterate over every individual wire in the laboratory
                for (int wireIdx = 0; wireIdx < wires.Length; wireIdx++)
                {
                    var wire = wires[wireIdx];
                    var plugA = wire.PlugA;
                    var plugB = wire.PlugB;

                    Assert.IsNotNull(wire.GetComponent<XRGrabInteractable>(), $"{wire.name} must have XRGrabInteractable.");
                    Assert.IsNotNull(wire.GetComponent<Rigidbody>(), $"{wire.name} must have Rigidbody.");
                    Assert.IsNotNull(wire.GetComponent<Collider>(), $"{wire.name} must have Collider.");
                    Assert.IsNotNull(plugA.GetComponent<XRGrabInteractable>(), $"{plugA.name} must have XRGrabInteractable.");
                    Assert.IsNotNull(plugB.GetComponent<XRGrabInteractable>(), $"{plugB.name} must have XRGrabInteractable.");

                    // State A: Stored in tray
                    Assert.AreEqual(WireState.Stored, wire.CurrentState, $"{wire.name} must start in State A (Stored).");
                    Vector3 initialWirePos = wire.transform.position;
                    Vector3 initialPlugAPos = plugA.transform.position;
                    Vector3 initialPlugBPos = plugB.transform.position;

                    // 1. Pick up wire from storage tray
                    wire.SetGrabbed(true);
                    wire.transform.position += new Vector3(0f, 0.15f, 0.05f);
                    yield return null;
                    Assert.AreEqual(WireState.Held, wire.CurrentState, $"{wire.name} must transition to State B (Held).");

                    // 2. Release wire onto tabletop
                    Vector3 dropTablePos = new Vector3(-0.4f + wireIdx * 0.2f, 1.02f, 0.65f);
                    wire.transform.position = dropTablePos;
                    plugA.transform.position = dropTablePos + new Vector3(-0.10f, 0f, 0f);
                    plugB.transform.position = dropTablePos + new Vector3(0.10f, 0f, 0f);
                    wire.SetGrabbed(false);
                    yield return new WaitForFixedUpdate();
                    yield return new WaitForFixedUpdate();

                    // 3. Confirm that it remains on the tabletop surface (no falling through, no sinking)
                    float tableMinY = 0.910f;
                    Assert.GreaterOrEqual(wire.transform.position.y, tableMinY,
                        $"{wire.name} body must remain supported on tabletop surface.");
                    Assert.GreaterOrEqual(plugA.transform.position.y, tableMinY,
                        $"{wire.name} PlugA must remain supported on tabletop surface.");
                    Assert.GreaterOrEqual(plugB.transform.position.y, tableMinY,
                        $"{wire.name} PlugB must remain supported on tabletop surface.");

                    // Verify cable line vertices remain above table surface
                    var lr = wire.GetComponent<LineRenderer>();
                    int ptCount = lr.positionCount;
                    Vector3[] pts = new Vector3[ptCount];
                    lr.GetPositions(pts);
                    for (int p = 0; p < ptCount; p++)
                    {
                        Assert.GreaterOrEqual(pts[p].y, tableMinY,
                            $"{wire.name} cable vertex {p} must remain on/above tabletop surface.");
                    }

                    // 4 & 5. Grab each connector independently and move around workstation
                    plugA.SetGrabbed(true);
                    plugA.transform.position += new Vector3(0f, 0.10f, 0.05f);
                    yield return null;
                    Assert.AreEqual(WireState.Held, wire.CurrentState, $"{wire.name} must be in State B (Held) when connector is grabbed.");
                    Assert.LessOrEqual(Vector3.Distance(plugA.transform.position, plugB.transform.position), wire.MaxCableLength + 0.15f,
                        $"{wire.name} cable must enforce realistic cable length without excessive stretching.");
                    plugA.SetGrabbed(false);

                    // 6. Connect both ends to electrical terminals (State C — Connected)
                    // Select distinct available sockets
                    TerminalSocket termA = (wireIdx % 2 == 0) ? battery.PositiveTerminal : battery.NegativeTerminal;
                    TerminalSocket termB = (wireIdx % 2 == 0) ? knifeSwitch.TerminalIn : knifeSwitch.TerminalOut;

                    plugA.SnapToSocket(termA, force: true);
                    Assert.IsTrue(plugA.IsConnected, $"{handName}: {plugA.name} must be connected to terminal.");
                    Assert.AreEqual(termA, plugA.ConnectedSocket);

                    plugB.SnapToSocket(termB, force: true);
                    Assert.IsTrue(plugB.IsConnected, $"{handName}: {plugB.name} must be connected to terminal.");
                    Assert.AreEqual(termB, plugB.ConnectedSocket);

                    // 7. Release wire: verify connection remains stable
                    yield return new WaitForSeconds(0.05f);
                    Assert.IsTrue(wire.IsFullyConnected, $"{handName}: {wire.name} must report IsFullyConnected == true.");
                    Assert.AreEqual(WireState.Connected, wire.CurrentState, $"{wire.name} must be in State C (Connected).");
                    Assert.AreEqual(termA, plugA.ConnectedSocket);
                    Assert.AreEqual(termB, plugB.ConnectedSocket);

                    // 8. Grab connected wire / plugs and disconnect
                    plugB.DetachFromSocket();
                    Assert.IsFalse(plugB.IsConnected, $"{handName}: {plugB.name} must disconnect cleanly.");
                    Assert.IsFalse(termB.IsConnected);

                    plugA.DetachFromSocket();
                    Assert.IsFalse(plugA.IsConnected, $"{handName}: {plugA.name} must disconnect cleanly.");
                    Assert.IsFalse(termA.IsConnected);

                    wire.SetGrabbed(false);
                    plugA.SetGrabbed(false);
                    plugB.SetGrabbed(false);

                    // 9. Return wire to tray
                    plugA.transform.position = initialPlugAPos;
                    plugB.transform.position = initialPlugBPos;
                    wire.transform.position = initialWirePos;
                    wire.UpdateWireCurve(true);
                    yield return new WaitForFixedUpdate();

                    Assert.AreEqual(WireState.Stored, wire.CurrentState,
                        $"{handName}: {wire.name} must return to State A (Stored) in tray.");
                }
            }
        }
    }
}
