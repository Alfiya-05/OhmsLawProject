using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Electrical;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FinalOhmsLaw.XR.Editor
{
    public static class RheostatInteractionVerifier
    {
        public static void RunRheostatInteractionTest()
        {
            Debug.Log("=================================================");
            Debug.Log("=== FOCUSED RHEOSTAT INTERACTION VERIFICATION ===");
            Debug.Log("=================================================");

            string scenePath = "Assets/Scenes/OhmLab.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("FATAL: Failed to open scene at " + scenePath);
                EditorApplication.Exit(1);
                return;
            }

            int failures = 0;

            // 1. Find RheostatComponent and RheostatKnob
            var rheoKnob = UnityEngine.Object.FindFirstObjectByType<RheostatKnob>();
            if (rheoKnob == null)
            {
                Debug.LogError("FAIL: RheostatKnob component not found in OhmLab.unity!");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("PASS [1]: RheostatKnob component found on GameObject: " + rheoKnob.gameObject.name);

            // 2. Find AdjustmentKnob child
            var knobTransform = rheoKnob.transform.Find("AdjustmentKnob");
            if (knobTransform == null)
            {
                Debug.LogError("FAIL: AdjustmentKnob child transform not found under Rheostat!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [2]: AdjustmentKnob found at localPosition={knobTransform.localPosition}, localScale={knobTransform.localScale}");
            }

            // 3. Verify XRSimpleInteractable and Rigidbody configuration
            var legacyGrab = knobTransform != null ? knobTransform.GetComponent<XRGrabInteractable>() : null;
            if (legacyGrab != null)
            {
                Debug.LogError("FAIL: AdjustmentKnob still has XRGrabInteractable attached! It must be replaced with XRSimpleInteractable.");
                failures++;
            }
            else
            {
                Debug.Log("PASS [3a]: XRGrabInteractable successfully removed from AdjustmentKnob (prevents grab-following/attachment).");
            }

            var simple = rheoKnob.SimpleInteractable;
            if (simple == null && knobTransform != null)
            {
                simple = knobTransform.GetComponent<XRSimpleInteractable>();
            }

            if (simple == null)
            {
                Debug.LogError("FAIL: XRSimpleInteractable not found on AdjustmentKnob!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [3b]: XRSimpleInteractable correctly attached to {simple.gameObject.name}.");
                if (simple.colliders.Count == 0 && knobTransform.GetComponent<Collider>() == null)
                {
                    Debug.LogError("FAIL: No collider found on AdjustmentKnob for XR selection!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [3c]: Physical collider preserved on AdjustmentKnob for Grip selection.");
                }
            }

            var rb = rheoKnob.KnobRigidbody;
            if (rb == null && knobTransform != null)
            {
                rb = knobTransform.GetComponent<Rigidbody>();
            }

            if (rb == null)
            {
                Debug.LogError("FAIL: Rigidbody not found on AdjustmentKnob!");
                failures++;
            }
            else
            {
                if (!rb.isKinematic)
                {
                    Debug.LogError("FAIL: Rigidbody.isKinematic must be TRUE!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [3d]: Rigidbody.isKinematic is TRUE (physics cannot displace knob).");
                }
            }

            // 4. Verify base components are NOT grabbable
            var rootGrab = rheoKnob.GetComponent<XRGrabInteractable>();
            if (rootGrab != null)
            {
                Debug.LogError("FAIL: Rheostat root GameObject must NOT have XRGrabInteractable!");
                failures++;
            }
            else
            {
                Debug.Log("PASS [4]: Rheostat root is stationary and cannot be moved or grabbed.");
            }

            // 5. Test 5-point resistance to rotation mapping
            // Specifications:
            // 0°   -> 10 Ω
            // 30°  -> 20 Ω (default)
            // 90°  -> 40 Ω
            // 150° -> 60 Ω
            // 270° -> 100 Ω
            float[] checkAngles = { 0f, 30f, 90f, 150f, 270f };
            float[] checkResistances = { 10f, 20f, 40f, 60f, 100f };

            Vector3 initialMountPos = knobTransform != null ? knobTransform.localPosition : Vector3.zero;

            for (int i = 0; i < checkAngles.Length; i++)
            {
                float targetAngle = checkAngles[i];
                float targetR = checkResistances[i];

                rheoKnob.SetResistance(targetR);

                float currentAngle = rheoKnob.CurrentAngle;
                float currentR = rheoKnob.Resistance;

                if (Mathf.Abs(currentAngle - targetAngle) > 0.2f)
                {
                    Debug.LogError($"FAIL: At R={targetR}Ω, expected angle={targetAngle}°, got {currentAngle}°");
                    failures++;
                }
                else if (Mathf.Abs(currentR - targetR) > 0.01f)
                {
                    Debug.LogError($"FAIL: Expected resistance={targetR}Ω, got {currentR}Ω");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [5.{i+1}]: Checkpoint {targetAngle,3}° -> {targetR,3} Ω mapped accurately (actual angle: {currentAngle:F2}°, actual R: {currentR:F2} Ω).");
                }

                // Verify mounting position did not budge
                if (knobTransform != null)
                {
                    float posDelta = Vector3.Distance(knobTransform.localPosition, initialMountPos);
                    if (posDelta > 0.0001f)
                    {
                        Debug.LogError($"FAIL: Knob translated during rotation! Delta = {posDelta}");
                        failures++;
                    }
                }
            }

            // 6. Test rotary limits / clamping [0°, 270°]
            // Clamping below 0°
            rheoKnob.SetResistance(10f); // Reset to 0°
            rheoKnob.RotateKnobDelta(-100f);
            if (Mathf.Abs(rheoKnob.CurrentAngle - 0f) > 0.01f || Mathf.Abs(rheoKnob.Resistance - 10f) > 0.01f)
            {
                Debug.LogError($"FAIL: Knob did not clamp at 0° / 10Ω! Angle={rheoKnob.CurrentAngle}, R={rheoKnob.Resistance}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [6a]: Rotation clamped at lower bound: Angle={rheoKnob.CurrentAngle:F1}°, R={rheoKnob.Resistance:F1} Ω.");
            }

            // Clamping above 270°
            rheoKnob.RotateKnobDelta(500f);
            if (Mathf.Abs(rheoKnob.CurrentAngle - 270f) > 0.01f || Mathf.Abs(rheoKnob.Resistance - 100f) > 0.01f)
            {
                Debug.LogError($"FAIL: Knob did not clamp at 270° / 100Ω! Angle={rheoKnob.CurrentAngle}, R={rheoKnob.Resistance}");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [6b]: Rotation clamped at upper bound: Angle={rheoKnob.CurrentAngle:F1}°, R={rheoKnob.Resistance:F1} Ω.");
            }

            // 7. Verify OnResistanceChanged event and circuit engine response
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine != null)
            {
                engine.InitializeEngine();
                bool eventFired = false;
                float reportedR = 0f;
                rheoKnob.OnResistanceChanged += (r) => {
                    eventFired = true;
                    reportedR = r;
                    engine.EvaluateCircuit();
                };

                rheoKnob.SetResistance(20f);
                if (!eventFired || Mathf.Abs(reportedR - 20f) > 0.01f)
                {
                    Debug.LogError("FAIL: OnResistanceChanged did not fire with 20Ω!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [7a]: OnResistanceChanged event fired cleanly with R={reportedR} Ω.");
                    Debug.Log($"PASS [7b]: Engine evaluated circuit: Current={engine.CurrentMilliamps:F2} mA, Complete={engine.IsCircuitComplete}");
                }
            }

            Debug.Log("=================================================");
            Debug.Log($"=== RHEOSTAT TEST COMPLETED: Total Failures = {failures} ===");
            Debug.Log("=================================================");

            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
    }
}
