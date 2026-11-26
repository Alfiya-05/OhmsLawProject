using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.XR.Editor
{
    public static class SceneIntegrityVerifier
    {
        public static void RunVerification()
        {
            Debug.Log("=== SCENE INTEGRITY VERIFICATION STARTED ===");

            string scenePath = "Assets/Scenes/OhmLab.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("FATAL: Failed to open scene at " + scenePath);
                EditorApplication.Exit(1);
                return;
            }

            int checkFailures = 0;

            // 1. Check ElectricalCircuitEngine
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine == null)
            {
                Debug.LogError("FAIL: ElectricalCircuitEngine not found in scene!");
                checkFailures++;
            }
            else
            {
                Debug.Log("PASS: ElectricalCircuitEngine found.");

                // Use reflection or serialized object to check battery field
                var so = new SerializedObject(engine);
                var batteryProp = so.FindProperty("battery");
                if (batteryProp == null || batteryProp.objectReferenceValue == null)
                {
                    Debug.LogError("FAIL: ElectricalCircuitEngine.battery is null or unassigned!");
                    checkFailures++;
                }
                else
                {
                    var batComp = batteryProp.objectReferenceValue as BatteryComponent;
                    Debug.Log($"PASS: ElectricalCircuitEngine.battery assigned to {batComp.gameObject.name} (Voltage: {batComp.Voltage}V)");
                }

                // Check other components
                var switchProp = so.FindProperty("knifeSwitch");
                var resistorProp = so.FindProperty("fixedResistor");
                var rheoProp = so.FindProperty("rheostat");
                var ammProp = so.FindProperty("ammeter");
                var voltProp = so.FindProperty("voltmeter");

                if (switchProp?.objectReferenceValue == null) { Debug.LogError("FAIL: knifeSwitch unassigned"); checkFailures++; }
                if (resistorProp?.objectReferenceValue == null) { Debug.LogError("FAIL: fixedResistor unassigned"); checkFailures++; }
                if (rheoProp?.objectReferenceValue == null) { Debug.LogError("FAIL: rheostat unassigned"); checkFailures++; }
                if (ammProp?.objectReferenceValue == null) { Debug.LogError("FAIL: ammeter unassigned"); checkFailures++; }
                if (voltProp?.objectReferenceValue == null) { Debug.LogError("FAIL: voltmeter unassigned"); checkFailures++; }

                // Test recalculation
                engine.EvaluateCircuit();
                Debug.Log($"Circuit state: Current={engine.CurrentMilliamps}mA, TotalR={engine.TotalResistance}ohm, Complete={engine.IsCircuitComplete}");
                if (Mathf.Abs(engine.CurrentMilliamps - 125.0f) > 0.5f)
                {
                    Debug.LogError($"FAIL: Expected default current ~125.0mA, got {engine.CurrentMilliamps}mA");
                    checkFailures++;
                }
                else
                {
                    Debug.Log("PASS: Circuit calculation matches expected 125.00 mA!");
                }
            }

            // 2. Check 7 ProceduralWires
            var wires = UnityEngine.Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            Debug.Log($"Found {wires.Length} ProceduralWire instances.");
            if (wires.Length != 7)
            {
                Debug.LogError($"FAIL: Expected 7 wires, found {wires.Length}");
                checkFailures++;
            }

            foreach (var w in wires)
            {
                var lr = w.GetComponent<LineRenderer>();
                if (lr == null)
                {
                    Debug.LogError($"FAIL: Wire {w.name} missing LineRenderer!");
                    checkFailures++;
                    continue;
                }

                if (!lr.enabled)
                {
                    Debug.LogError($"FAIL: Wire {w.name} LineRenderer disabled!");
                    checkFailures++;
                }

                if (lr.sharedMaterial == null)
                {
                    Debug.LogError($"FAIL: Wire {w.name} has null material!");
                    checkFailures++;
                }
                else
                {
                    string shaderName = lr.sharedMaterial.shader != null ? lr.sharedMaterial.shader.name : "null";
                    Debug.Log($"Wire {w.name}: Material={lr.sharedMaterial.name}, Shader={shaderName}");
                    if (!shaderName.Contains("Universal Render Pipeline/Unlit") && !shaderName.Contains("Unlit"))
                    {
                        Debug.LogWarning($"WARN: Wire {w.name} shader is {shaderName} (expected URP Unlit)");
                    }
                }

                if (w.PlugA == null || w.PlugB == null)
                {
                    Debug.LogError($"FAIL: Wire {w.name} has missing plug references!");
                    checkFailures++;
                }
            }

            // 3. Check 14 WirePlugs
            var plugs = UnityEngine.Object.FindObjectsByType<WirePlug>(FindObjectsSortMode.None);
            Debug.Log($"Found {plugs.Length} WirePlug instances.");
            if (plugs.Length != 14)
            {
                Debug.LogError($"FAIL: Expected 14 plugs, found {plugs.Length}");
                checkFailures++;
            }

            // 4. Check DC Power Supply (stationary)
            var dcSupply = GameObject.Find("DC_Power_Supply_Battery");
            if (dcSupply == null)
            {
                Debug.LogError("FAIL: DC_Power_Supply_Battery not found!");
                checkFailures++;
            }
            else
            {
                var grab = dcSupply.GetComponent<XRGrabInteractable>();
                if (grab != null)
                {
                    Debug.LogError("FAIL: DC_Power_Supply_Battery must not have XRGrabInteractable!");
                    checkFailures++;
                }
                else
                {
                    Debug.Log("PASS: DC_Power_Supply_Battery is stationary (no XRGrabInteractable).");
                }

                var rb = dcSupply.GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    Debug.LogError("FAIL: DC_Power_Supply_Battery Rigidbody must be kinematic!");
                    checkFailures++;
                }
            }

            // 5. Check Battery Pack (removable)
            var batteryPack = GameObject.Find("Battery_Pack");
            if (batteryPack == null)
            {
                Debug.LogError("FAIL: Battery_Pack not found!");
                checkFailures++;
            }
            else
            {
                var bComp = batteryPack.GetComponent<BatteryComponent>();
                var bGrab = batteryPack.GetComponent<XRGrabInteractable>();
                if (bComp == null || bGrab == null)
                {
                    Debug.LogError("FAIL: Battery_Pack missing BatteryComponent or XRGrabInteractable!");
                    checkFailures++;
                }
                else
                {
                    Debug.Log("PASS: Battery_Pack is present and grabbable/removable.");
                }
            }

            // 6. Check XR Origin
            var xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (xrOrigin != null)
            {
                Vector3 pos = xrOrigin.transform.position;
                Debug.Log($"PASS: XR Origin found at position: {pos}");
                if (Mathf.Abs(pos.x) > 0.05f || Mathf.Abs(pos.y) > 0.05f || Mathf.Abs(pos.z - (-0.50f)) > 0.05f)
                {
                    Debug.LogWarning($"WARN: XR Origin position {pos} differs from expected (0, 0, -0.50)");
                }
            }

            Debug.Log($"=== SCENE INTEGRITY VERIFICATION COMPLETED: Failures={checkFailures} ===");
            EditorApplication.Exit(checkFailures == 0 ? 0 : 1);
        }
    }
}
