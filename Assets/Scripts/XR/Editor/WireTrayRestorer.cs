using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class WireTrayRestorer
    {
        // Exact local transforms from D:\Unity\FinalOhmsLawProject_BACKUP_23_NOV_2026\Assets\Scenes\OhmLab.unity
        // Under parent: Connecting_Wires_Tray (local Pos: (0, 0.912, -0.36), Rot: identity)
        private struct WireTrayData
        {
            public string WireName;
            public string PlugAName;
            public string PlugBName;
            public float X;
            public float Y;
            public float SpanZ; // ±SpanZ
        }

        private static readonly WireTrayData[] TrayWires = new WireTrayData[]
        {
            new WireTrayData { WireName = "Wire_1_Red",    PlugAName = "Wire_1_Red_PlugA",    PlugBName = "Wire_1_Red_PlugB",    X = -0.375f, Y = 0.041f, SpanZ = 0.045f },
            new WireTrayData { WireName = "Wire_2_Orange", PlugAName = "Wire_2_Orange_PlugA", PlugBName = "Wire_2_Orange_PlugB", X = -0.250f, Y = 0.041f, SpanZ = 0.045f },
            new WireTrayData { WireName = "Wire_4_Blue",   PlugAName = "Wire_4_Blue_PlugA",   PlugBName = "Wire_4_Blue_PlugB",   X =  0.000f, Y = 0.041f, SpanZ = 0.045f },
            new WireTrayData { WireName = "Wire_5_Black",  PlugAName = "Wire_5_Black_PlugA",  PlugBName = "Wire_5_Black_PlugB",  X =  0.125f, Y = 0.041f, SpanZ = 0.045f },
            new WireTrayData { WireName = "Wire_6_Purple", PlugAName = "Wire_6_Purple_PlugA", PlugBName = "Wire_6_Purple_PlugB", X =  0.250f, Y = 0.041f, SpanZ = 0.045f },
            new WireTrayData { WireName = "Wire_7_Cyan",   PlugAName = "Wire_7_Cyan_PlugA",   PlugBName = "Wire_7_Cyan_PlugB",   X =  0.375f, Y = 0.041f, SpanZ = 0.045f },
        };

        [MenuItem("Tools/Restore Wire Tray Layout")]
        public static void RestoreWireTray()
        {
            var trayObj = GameObject.Find("Connecting_Wires_Tray");
            if (trayObj == null)
            {
                Debug.LogError("Connecting_Wires_Tray not found in scene!");
                return;
            }

            foreach (var data in TrayWires)
            {
                var wireObj = GameObject.Find(data.WireName);
                if (wireObj == null)
                {
                    Debug.LogWarning($"Wire GameObject '{data.WireName}' not found!");
                    continue;
                }

                // Ensure parented to tray
                if (wireObj.transform.parent != trayObj.transform)
                {
                    wireObj.transform.SetParent(trayObj.transform, false);
                }

                // Set Wire Root Transform
                wireObj.transform.localPosition = new Vector3(data.X, data.Y, 0f);
                wireObj.transform.localRotation = Quaternion.identity;
                wireObj.transform.localScale = Vector3.one;

                var wireComp = wireObj.GetComponent<ProceduralWire>();

                // Plugs
                var plugAObj = GameObject.Find(data.PlugAName);
                if (plugAObj == null && wireComp != null && wireComp.PlugA != null) plugAObj = wireComp.PlugA.gameObject;

                var plugBObj = GameObject.Find(data.PlugBName);
                if (plugBObj == null && wireComp != null && wireComp.PlugB != null) plugBObj = wireComp.PlugB.gameObject;

                if (plugAObj != null)
                {
                    if (plugAObj.transform.parent != trayObj.transform)
                    {
                        plugAObj.transform.SetParent(trayObj.transform, false);
                    }
                    plugAObj.transform.localPosition = new Vector3(data.X, data.Y, data.SpanZ);
                    plugAObj.transform.localRotation = Quaternion.identity;
                    plugAObj.transform.localScale = Vector3.one;

                    var pAComp = plugAObj.GetComponent<WirePlug>();
                    if (pAComp != null)
                    {
                        pAComp.DetachFromSocket(force: true);
                        var propSocket = typeof(WirePlug).GetField("connectedSocket", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        propSocket?.SetValue(pAComp, null);

                        var rb = plugAObj.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                            rb.isKinematic = true;
                            rb.useGravity = false;
                        }
                    }
                }

                if (plugBObj != null)
                {
                    if (plugBObj.transform.parent != trayObj.transform)
                    {
                        plugBObj.transform.SetParent(trayObj.transform, false);
                    }
                    plugBObj.transform.localPosition = new Vector3(data.X, data.Y, -data.SpanZ);
                    plugBObj.transform.localRotation = Quaternion.identity;
                    plugBObj.transform.localScale = Vector3.one;

                    var pBComp = plugBObj.GetComponent<WirePlug>();
                    if (pBComp != null)
                    {
                        pBComp.DetachFromSocket(force: true);
                        var propSocket = typeof(WirePlug).GetField("connectedSocket", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        propSocket?.SetValue(pBComp, null);

                        var rb = plugBObj.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                            rb.isKinematic = true;
                            rb.useGravity = false;
                        }
                    }
                }

                if (wireComp != null)
                {
                    wireComp.UpdateLockState();
                    wireComp.UpdateWireCurve(true);
                    EditorUtility.SetDirty(wireComp);
                }

                EditorUtility.SetDirty(wireObj);
            }

            Debug.Log("[PASS] Wire tray arrangement restored cleanly from backup parameters.");
        }
    }
}
