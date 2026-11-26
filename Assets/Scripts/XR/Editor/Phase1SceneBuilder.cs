using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FinalOhmsLaw.XR.Editor
{
    public static class Phase1SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/OhmLab.unity";
        private const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string SimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/XR Device Simulator/XR Device Simulator.prefab";
        private const string InputActionsPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/XRI Default Input Actions.inputactions";

        [MenuItem("FinalOhmsLaw/Build Phase 1 Scene")]
        public static void BuildScene()
        {
            Debug.Log("[Phase1SceneBuilder] Starting Phase 1 Scene Generation...");

            // 1. Create or open scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Lighting & Sky
            var lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.98f, 0.92f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 3. Materials
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMat.color = new Color(0.22f, 0.25f, 0.28f);
            floorMat.SetFloat("_Smoothness", 0.3f);
            AssetDatabase.CreateAsset(floorMat, "Assets/Art/Materials/LabFloor_Temp.mat");

            var tableMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            tableMat.color = new Color(0.85f, 0.87f, 0.90f);
            tableMat.SetFloat("_Smoothness", 0.4f);
            AssetDatabase.CreateAsset(tableMat, "Assets/Art/Materials/Workbench_Temp.mat");

            var grabMat1 = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            grabMat1.color = new Color(0.12f, 0.53f, 0.90f);
            grabMat1.SetFloat("_Smoothness", 0.6f);
            AssetDatabase.CreateAsset(grabMat1, "Assets/Art/Materials/TestGrabBlue.mat");

            var grabMat2 = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            grabMat2.color = new Color(0.95f, 0.45f, 0.10f);
            grabMat2.SetFloat("_Smoothness", 0.6f);
            AssetDatabase.CreateAsset(grabMat2, "Assets/Art/Materials/TestGrabOrange.mat");

            // 4. Laboratory Floor
            var floorObj = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorObj.name = "Laboratory_Floor";
            floorObj.transform.position = Vector3.zero;
            floorObj.transform.localScale = new Vector3(3f, 1f, 3f); // 30m x 30m
            floorObj.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // 5. Workbench
            var tableObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableObj.name = "Experimental_Workbench";
            tableObj.transform.position = new Vector3(0f, 0.45f, 1.2f);
            tableObj.transform.localScale = new Vector3(1.8f, 0.9f, 0.9f);
            tableObj.GetComponent<MeshRenderer>().sharedMaterial = tableMat;

            // 6. Direct Grabbable Test Objects
            var cubeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeObj.name = "Test_Grabbable_Cube";
            cubeObj.transform.position = new Vector3(-0.35f, 0.98f, 1.15f);
            cubeObj.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
            cubeObj.GetComponent<MeshRenderer>().sharedMaterial = grabMat1;
            var rbCube = cubeObj.AddComponent<Rigidbody>();
            rbCube.mass = 0.5f;
            rbCube.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grabCube = cubeObj.AddComponent<XRGrabInteractable>();
            grabCube.movementType = XRBaseInteractable.MovementType.VelocityTracking;

            var cylObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylObj.name = "Test_Grabbable_Cylinder";
            cylObj.transform.position = new Vector3(0.35f, 0.98f, 1.15f);
            cylObj.transform.localScale = new Vector3(0.1f, 0.08f, 0.1f);
            cylObj.GetComponent<MeshRenderer>().sharedMaterial = grabMat2;
            var rbCyl = cylObj.AddComponent<Rigidbody>();
            rbCyl.mass = 0.5f;
            rbCyl.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grabCyl = cylObj.AddComponent<XRGrabInteractable>();
            grabCyl.movementType = XRBaseInteractable.MovementType.VelocityTracking;

            // 7. World-Space UI Test Canvas (Trigger Ray Interaction)
            var canvasObj = new GameObject("Phase1_Test_Canvas");
            canvasObj.transform.position = new Vector3(0f, 1.55f, 1.8f);
            canvasObj.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0015f);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = canvas.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(800f, 500f);

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;

            canvasObj.AddComponent<GraphicRaycaster>();
            canvasObj.AddComponent<TrackedDeviceGraphicRaycaster>();

            // Background Panel
            var panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            var panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.1f, 0.12f, 0.16f, 0.92f);
            var panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.sizeDelta = Vector2.zero;

            // Title
            var titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(panelObj.transform, false);
            var titleTMP = titleObj.AddComponent<TextMeshProUGUI>();
            titleTMP.text = "OHM'S LAW VR LABORATORY";
            titleTMP.fontSize = 32;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.color = Color.white;
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchoredPosition = new Vector2(0f, 180f);
            titleRect.sizeDelta = new Vector2(760f, 60f);

            // Subtitle
            var subObj = new GameObject("SubtitleText");
            subObj.transform.SetParent(panelObj.transform, false);
            var subTMP = subObj.AddComponent<TextMeshProUGUI>();
            subTMP.text = "Phase 1: XR Foundation, Locomotion & Interaction Verification";
            subTMP.fontSize = 20;
            subTMP.alignment = TextAlignmentOptions.Center;
            subTMP.color = new Color(0.7f, 0.8f, 0.95f);
            var subRect = subObj.GetComponent<RectTransform>();
            subRect.anchoredPosition = new Vector2(0f, 130f);
            subRect.sizeDelta = new Vector2(760f, 40f);

            // Status Badge Image
            var badgeObj = new GameObject("StatusBadge");
            badgeObj.transform.SetParent(panelObj.transform, false);
            var badgeImg = badgeObj.AddComponent<Image>();
            badgeImg.color = new Color(0.2f, 0.45f, 0.85f);
            var badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.anchoredPosition = new Vector2(0f, 50f);
            badgeRect.sizeDelta = new Vector2(720f, 60f);

            // Status Text
            var statusTextObj = new GameObject("StatusText");
            statusTextObj.transform.SetParent(badgeObj.transform, false);
            var statusTMP = statusTextObj.AddComponent<TextMeshProUGUI>();
            statusTMP.text = "Aim controller ray at buttons and press Trigger.";
            statusTMP.fontSize = 20;
            statusTMP.alignment = TextAlignmentOptions.Center;
            statusTMP.color = Color.white;
            var statusRect = statusTextObj.GetComponent<RectTransform>();
            statusRect.anchorMin = Vector2.zero;
            statusRect.anchorMax = Vector2.one;
            statusRect.sizeDelta = Vector2.zero;

            // Trigger Button
            var btn1Obj = CreateUIButton(panelObj.transform, "Button_TestTrigger", "Test Trigger Ray Click", new Vector2(-180f, -60f), new Vector2(300f, 55f));
            var btn2Obj = CreateUIButton(panelObj.transform, "Button_Locomotion", "Locomotion Info", new Vector2(180f, -60f), new Vector2(300f, 55f));
            var btn3Obj = CreateUIButton(panelObj.transform, "Button_Reset", "Reset Test", new Vector2(0f, -140f), new Vector2(250f, 45f));

            var uiHandler = canvasObj.AddComponent<Phase1UITestTarget>();
            var propStatus = typeof(Phase1UITestTarget).GetField("statusText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propStatus != null) propStatus.SetValue(uiHandler, statusTMP);

            var propBadge = typeof(Phase1UITestTarget).GetField("statusBadge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propBadge != null) propBadge.SetValue(uiHandler, badgeImg);

            var propBtn1 = typeof(Phase1UITestTarget).GetField("triggerTestButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propBtn1 != null) propBtn1.SetValue(uiHandler, btn1Obj.GetComponent<Button>());

            var propBtn2 = typeof(Phase1UITestTarget).GetField("locomotionModeButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propBtn2 != null) propBtn2.SetValue(uiHandler, btn2Obj.GetComponent<Button>());

            var propBtn3 = typeof(Phase1UITestTarget).GetField("resetTestButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propBtn3 != null) propBtn3.SetValue(uiHandler, btn3Obj.GetComponent<Button>());

            // 8. Instantiate XR Origin (XR Rig) Prefab
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (rigPrefab == null)
            {
                Debug.LogError($"[Phase1SceneBuilder] Could not find XR Rig prefab at {RigPrefabPath}");
                return;
            }
            var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rigInstance.name = "XR Origin (XR Rig)";
            rigInstance.transform.position = Vector3.zero;
            rigInstance.transform.rotation = Quaternion.identity;

            // Ensure Input Action Asset is assigned to InputActionManager
            var inputActionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputActionAsset != null)
            {
                var inputActionManagers = rigInstance.GetComponentsInChildren<InputActionManager>(true);
                foreach (var iam in inputActionManagers)
                {
                    if (iam.actionAssets == null || iam.actionAssets.Count == 0)
                    {
                        iam.actionAssets = new System.Collections.Generic.List<InputActionAsset> { inputActionAsset };
                    }
                }
            }

            // 9. Instantiate XR Device Simulator Prefab
            var simPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath);
            if (simPrefab != null)
            {
                var simInstance = (GameObject)PrefabUtility.InstantiatePrefab(simPrefab);
                simInstance.name = "XR Device Simulator";
            }

            // 10. Management & Validation GameObject
            var mgrObj = new GameObject("Phase1_Manager");
            mgrObj.AddComponent<Phase1Validator>();

            // 11. Save Scene & Configure Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // Configure EditorBuildSettings to include OhmLab.unity
            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes;

            Debug.Log($"[Phase1SceneBuilder] Phase 1 Scene successfully built and saved to {ScenePath}. Build settings updated.");
        }

        private static GameObject CreateUIButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            var btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            var img = btnObj.AddComponent<Image>();
            img.color = new Color(0.18f, 0.45f, 0.75f);

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.18f, 0.45f, 0.75f);
            colors.highlightedColor = new Color(0.28f, 0.58f, 0.95f);
            colors.pressedColor = new Color(0.10f, 0.35f, 0.65f);
            colors.selectedColor = new Color(0.28f, 0.58f, 0.95f);
            btn.colors = colors;

            var rect = btnObj.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 18;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            return btnObj;
        }
    }
}
