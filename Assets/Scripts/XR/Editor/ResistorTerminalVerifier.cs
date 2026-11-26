using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class ResistorTerminalVerifier
    {
        public static void VerifyResistorTerminals()
        {
            Debug.Log("=================================================");
            Debug.Log("=== RESISTOR TERMINAL RECONFIGURATION VERIFICATION ===");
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

            // 1. Find Fixed Resistor
            var fixedResistor = UnityEngine.Object.FindFirstObjectByType<FixedResistorComponent>();
            if (fixedResistor == null)
            {
                Debug.LogError("FAIL: FixedResistorComponent not found in scene!");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"PASS [1]: Found FixedResistorComponent on GameObject '{fixedResistor.gameObject.name}'.");

            // 2. Check Green terminal is completely gone
            var sockets = fixedResistor.GetComponentsInChildren<TerminalSocket>(true);
            Debug.Log($"Found {sockets.Length} TerminalSocket components under Fixed Resistor.");

            bool hasGreenTerminal = false;
            foreach (var s in sockets)
            {
                // Green primary color check (green component > 0.7 while r < 0.3)
                if (s.PrimaryColor.g > 0.7f && s.PrimaryColor.r < 0.3f && s.PrimaryColor.b < 0.4f)
                {
                    Debug.LogError($"FAIL: Found green terminal '{s.name}' on fixed resistor!");
                    hasGreenTerminal = true;
                    failures++;
                }
            }
            if (!hasGreenTerminal)
            {
                Debug.Log("PASS [2]: No green terminal exists on the resistor.");
            }

            // 3. Check Blue Terminal (Term_Resistor_B)
            var termB = fixedResistor.TerminalB;
            if (termB == null)
            {
                Debug.LogError("FAIL: fixedResistor.TerminalB is null!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [3a]: TerminalB found: '{termB.name}' at localPos={termB.transform.localPosition}.");

                // Check position is at the previous green terminal position (0.075, 0.02, -0.045)
                var expectedPos = new Vector3(0.075f, 0.02f, -0.045f);
                if (Vector3.Distance(termB.transform.localPosition, expectedPos) > 0.005f)
                {
                    Debug.LogError($"FAIL: TerminalB position {termB.transform.localPosition} does not match expected {expectedPos}!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [3b]: TerminalB is at the exact position {expectedPos}.");
                }

                // Check Blue primary color (b > 0.8, r < 0.3)
                if (termB.PrimaryColor.b < 0.8f || termB.PrimaryColor.r > 0.3f)
                {
                    Debug.LogError($"FAIL: TerminalB color {termB.PrimaryColor} is not Blue!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [3c]: TerminalB has Blue primaryColor: {termB.PrimaryColor}.");
                }

                // Check working collider
                var col = termB.GetComponent<Collider>();
                if (col == null || !col.enabled || !col.isTrigger)
                {
                    Debug.LogError("FAIL: TerminalB missing or disabled trigger collider!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [3d]: TerminalB has working trigger collider of type {col.GetType().Name}.");
                }

                // Check compatible wires
                bool acceptsBlue = false;
                foreach (var w in termB.CompatibleWireNames)
                {
                    if (w == "Wire_4_Blue") acceptsBlue = true;
                }
                if (!acceptsBlue)
                {
                    Debug.LogError("FAIL: TerminalB does not list Wire_4_Blue in compatibleWireNames!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [3e]: TerminalB accepts Wire_4_Blue.");
                }
            }

            // 4. Check Cyan Terminal (Term_Resistor_B2)
            var termB2 = fixedResistor.TerminalB2;
            if (termB2 == null || termB2 == termB)
            {
                Debug.LogError("FAIL: fixedResistor.TerminalB2 is null or same instance as TerminalB!");
                failures++;
            }
            else
            {
                Debug.Log($"PASS [4a]: TerminalB2 found: '{termB2.name}' at localPos={termB2.transform.localPosition}.");

                // Check Cyan primary color (g > 0.7, b > 0.8, r < 0.2)
                if (termB2.PrimaryColor.b < 0.8f || termB2.PrimaryColor.g < 0.7f || termB2.PrimaryColor.r > 0.2f)
                {
                    Debug.LogError($"FAIL: TerminalB2 color {termB2.PrimaryColor} is not Cyan!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [4b]: TerminalB2 has Cyan primaryColor: {termB2.PrimaryColor}.");
                }

                // Check working collider
                var col = termB2.GetComponent<Collider>();
                if (col == null || !col.enabled || !col.isTrigger)
                {
                    Debug.LogError("FAIL: TerminalB2 missing or disabled trigger collider!");
                    failures++;
                }
                else
                {
                    Debug.Log($"PASS [4c]: TerminalB2 has working trigger collider of type {col.GetType().Name}.");
                }

                // Check compatible wires
                bool acceptsCyan = false;
                foreach (var w in termB2.CompatibleWireNames)
                {
                    if (w == "Wire_7_Cyan") acceptsCyan = true;
                }
                if (!acceptsCyan)
                {
                    Debug.LogError("FAIL: TerminalB2 does not list Wire_7_Cyan in compatibleWireNames!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [4d]: TerminalB2 accepts Wire_7_Cyan.");
                }
            }

            // 5. Check both terminals share the same electrical node
            if (termB != null && termB2 != null)
            {
                if (termB.ParentComponent != fixedResistor.gameObject || termB2.ParentComponent != fixedResistor.gameObject)
                {
                    Debug.LogError("FAIL: TerminalB or TerminalB2 ParentComponent does not point to Fixed_Resistor_20_Ohm!");
                    failures++;
                }
                else
                {
                    Debug.Log("PASS [5]: Both TerminalB and TerminalB2 belong to Fixed_Resistor_20_Ohm and share Node B.");
                }
            }

            // 6. Check that all 4 resistor terminals exist and are visible
            Debug.Log("Summary of all 4 Resistor Terminals:");
            Debug.Log($"  - Node A:  {fixedResistor.TerminalA.name} (Orange) at {fixedResistor.TerminalA.transform.localPosition}");
            Debug.Log($"  - Node A2: {fixedResistor.TerminalA2.name} (Purple) at {fixedResistor.TerminalA2.transform.localPosition}");
            Debug.Log($"  - Node B:  {fixedResistor.TerminalB.name} (Blue) at {fixedResistor.TerminalB.transform.localPosition}");
            Debug.Log($"  - Node B2: {fixedResistor.TerminalB2.name} (Cyan) at {fixedResistor.TerminalB2.transform.localPosition}");

            Debug.Log("=================================================");
            if (failures == 0)
            {
                Debug.Log("=== ALL RESISTOR TERMINAL RECONFIGURATION CHECKS PASSED! ===");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"=== FAILED WITH {failures} ERRORS ===");
                EditorApplication.Exit(1);
            }
        }
    }
}
