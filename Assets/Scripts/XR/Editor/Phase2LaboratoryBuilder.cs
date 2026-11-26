using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.UI;
using TMPro;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Instruments;
using FinalOhmsLaw.Education;

namespace FinalOhmsLaw.XR.Editor
{
    public static class Phase2LaboratoryBuilder
    {
        private const string ScenePath = "Assets/Scenes/OhmLab.unity";
        private const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string SimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/XR Device Simulator/XR Device Simulator.prefab";
        private const string InputActionsPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/XRI Default Input Actions.inputactions";

        private static Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

        [MenuItem("FinalOhmsLaw/Build Phase 2 Laboratory")]
        public static void BuildLaboratory()
        {
            Debug.Log("[Phase2LaboratoryBuilder] Starting Refined Phase 2 Laboratory Construction (Zero-Text, High-Fidelity Apparatus)...");

            // 1. Create or reset scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Initialize High-Quality Materials
            InitMaterials();

            // 3. Balanced Laboratory Lighting
            CreateLightingAndAtmosphere();

            // 4. Laboratory Environment (Room, Walls, Floor, Ceiling, Troffer Lights, Blank Whiteboard, Storage Shelves)
            var labRoom = CreateLaboratoryRoom();

            // 5. Workstation Table with Dedicated Placement Pads
            var workstation = CreateWorkstation();

            // 6. Detailed, Recognizable 3D Electrical Components (Completely Free of Text)
            // Tabletop top surface is at local Y = 0.910m, placement pads top at Y = 0.912m (voltmeter deck pad at Y = 0.962m)
            var battery = CreateBatteryPowerSupply(workstation.transform, new Vector3(-0.65f, 0.910f, -0.06f));
            var switchComp = CreateKnifeSwitchModel(workstation.transform, new Vector3(-0.30f, 0.912f, -0.06f));
            var fixedResistor = CreateFixedResistorModel(workstation.transform, new Vector3(0.0f, 0.912f, -0.02f));
            var rheostat = CreateRheostatModel(workstation.transform, new Vector3(0.35f, 0.912f, -0.06f));
            var ammeter = CreateDigitalMeterModel(workstation.transform, new Vector3(0.70f, 0.912f, -0.06f), MeterType.Ammeter);
            var voltmeter = CreateDigitalMeterModel(workstation.transform, new Vector3(0.0f, 0.962f, 0.28f), MeterType.Voltmeter);

            // 7. Battery Placement Bay (Recessed Snap Socket)
            CreateBatteryPlacementBay(workstation.transform, new Vector3(-0.65f, 0.910f, -0.06f), battery);

            // 8. Organized Wire Storage Tray (Parallel Staging, Zero Dangling)
            CreateOrganizedWireCaddy(workstation.transform);

            // 9. Preserve Existing XR Origin (XR Rig) from Phase 1
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (rigPrefab != null)
            {
                var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
                rigInstance.name = "XR Origin (XR Rig)";
                rigInstance.transform.position = new Vector3(0f, 0f, -0.50f); // 1.3m standing distance from workstation root (0, 0, 0.80)
                rigInstance.transform.rotation = Quaternion.identity;

                var inputActionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
                if (inputActionAsset != null)
                {
                    var inputActionManagers = rigInstance.GetComponentsInChildren<InputActionManager>(true);
                    foreach (var iam in inputActionManagers)
                    {
                        if (iam.actionAssets == null || iam.actionAssets.Count == 0)
                        {
                            iam.actionAssets = new List<InputActionAsset> { inputActionAsset };
                        }
                    }
                }
            }

            // 10. Preserve XR Device Simulator
            var simPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath);
            if (simPrefab != null)
            {
                var simInstance = (GameObject)PrefabUtility.InstantiatePrefab(simPrefab);
                simInstance.name = "XR Device Simulator";
            }

            // 11. In-Scene Validator & Simulation Engine
            var mgrObj = new GameObject("Phase2_Manager");
            mgrObj.AddComponent<Phase2Validator>();

            var engineObj = new GameObject("Electrical_Simulation_Engine");
            var engine = engineObj.AddComponent<ElectricalCircuitEngine>();
            engine.InitializeEngine();

            // 12. Save Scene & Update Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes;

            Debug.Log($"[Phase2LaboratoryBuilder] Refined Phase 2 Laboratory saved successfully to {ScenePath}!");
        }

        #region Material Palette
        private static void InitMaterials()
        {
            _matCache.Clear();
            _matCache["Wall"] = GetOrCreateMaterial("Mat_LabWall", new Color(0.92f, 0.93f, 0.94f), 0.15f, 0f);
            _matCache["WallAccent"] = GetOrCreateMaterial("Mat_WallAccent", new Color(0.12f, 0.28f, 0.44f), 0.35f, 0f);
            _matCache["Floor"] = GetOrCreateMaterial("Mat_LabFloor", new Color(0.80f, 0.82f, 0.85f), 0.50f, 0f);
            _matCache["Ceiling"] = GetOrCreateMaterial("Mat_LabCeiling", new Color(0.95f, 0.96f, 0.96f), 0.1f, 0f);
            _matCache["TrofferLight"] = GetOrCreateMaterial("Mat_TrofferLight", Color.white, 0.8f, 0f, true, Color.white * 2.0f);
            _matCache["WorkbenchTop"] = GetOrCreateMaterial("Mat_WorkbenchTop", new Color(0.25f, 0.28f, 0.32f), 0.35f, 0f);
            _matCache["WorkbenchFrame"] = GetOrCreateMaterial("Mat_WorkbenchFrame", new Color(0.12f, 0.14f, 0.16f), 0.35f, 0.7f);
            _matCache["Mat_Pad"] = GetOrCreateMaterial("Mat_EquipmentPad", new Color(0.18f, 0.21f, 0.25f), 0.25f, 0f);
            _matCache["Whiteboard"] = GetOrCreateMaterial("Mat_Whiteboard", new Color(0.98f, 0.98f, 0.99f), 0.85f, 0f);
            _matCache["WhiteboardFrame"] = GetOrCreateMaterial("Mat_WhiteboardFrame", new Color(0.70f, 0.72f, 0.75f), 0.6f, 0.85f);
            _matCache["MetalShelf"] = GetOrCreateMaterial("Mat_MetalShelf", new Color(0.48f, 0.52f, 0.56f), 0.5f, 0.8f);
            _matCache["ChassisSlate"] = GetOrCreateMaterial("Mat_ChassisSlate", new Color(0.18f, 0.22f, 0.26f), 0.3f, 0f);
            _matCache["ChassisLight"] = GetOrCreateMaterial("Mat_ChassisLight", new Color(0.88f, 0.90f, 0.92f), 0.3f, 0f);
            _matCache["ChassisBlue"] = GetOrCreateMaterial("Mat_ChassisBlue", new Color(0.12f, 0.28f, 0.55f), 0.45f, 0.1f);
            _matCache["DisplayBezel"] = GetOrCreateMaterial("Mat_DisplayBezel", new Color(0.08f, 0.09f, 0.11f), 0.85f, 0.1f);
            _matCache["GlassDisplay"] = GetOrCreateMaterial("Mat_GlassDisplay", new Color(0.04f, 0.07f, 0.10f), 0.95f, 0.2f);
            _matCache["Chrome"] = GetOrCreateMaterial("Mat_ChromeMetal", new Color(0.85f, 0.88f, 0.92f), 0.95f, 0.95f);
            _matCache["BrassTerminal"] = GetOrCreateMaterial("Mat_BrassTerminal", new Color(0.82f, 0.66f, 0.18f), 0.7f, 0.9f);

            // Terminal Color-Coded Indicator Materials
            _matCache["TerminalRed"] = GetOrCreateMaterial("Mat_TerminalRed", new Color(0.92f, 0.18f, 0.15f), 0.5f, 0f);
            _matCache["TerminalOrange"] = GetOrCreateMaterial("Mat_TerminalOrange", new Color(1.00f, 0.52f, 0.05f), 0.5f, 0f);
            _matCache["TerminalGreen"] = GetOrCreateMaterial("Mat_TerminalGreen", new Color(0.12f, 0.82f, 0.28f), 0.5f, 0f);
            _matCache["TerminalBlue"] = GetOrCreateMaterial("Mat_TerminalBlue", new Color(0.15f, 0.50f, 0.95f), 0.5f, 0f);
            _matCache["TerminalBlack"] = GetOrCreateMaterial("Mat_TerminalBlack", new Color(0.12f, 0.12f, 0.14f), 0.5f, 0f);
            _matCache["TerminalPurple"] = GetOrCreateMaterial("Mat_TerminalPurple", new Color(0.70f, 0.20f, 0.90f), 0.5f, 0f);
            _matCache["TerminalCyan"] = GetOrCreateMaterial("Mat_TerminalCyan", new Color(0.08f, 0.85f, 0.92f), 0.5f, 0f);

            // Wire Insulation Materials (7 Color System)
            _matCache["WireRed"] = GetOrCreateMaterial("Mat_WireRed", new Color(0.92f, 0.18f, 0.15f), 0.45f, 0f);
            _matCache["WireOrange"] = GetOrCreateMaterial("Mat_WireOrange", new Color(1.00f, 0.52f, 0.05f), 0.45f, 0f);
            _matCache["WireGreen"] = GetOrCreateMaterial("Mat_WireGreen", new Color(0.12f, 0.82f, 0.28f), 0.45f, 0f);
            _matCache["WireBlue"] = GetOrCreateMaterial("Mat_WireBlue", new Color(0.15f, 0.50f, 0.95f), 0.45f, 0f);
            _matCache["WireBlack"] = GetOrCreateMaterial("Mat_WireBlack", new Color(0.12f, 0.12f, 0.14f), 0.45f, 0f);
            _matCache["WirePurple"] = GetOrCreateMaterial("Mat_WirePurple", new Color(0.70f, 0.20f, 0.90f), 0.45f, 0f);
            _matCache["WireCyan"] = GetOrCreateMaterial("Mat_WireCyan", new Color(0.08f, 0.85f, 0.92f), 0.45f, 0f);

            _matCache["CopperKnife"] = GetOrCreateMaterial("Mat_CopperKnife", new Color(0.85f, 0.45f, 0.18f), 0.75f, 0.95f);
            _matCache["ResistorCeramic"] = GetOrCreateMaterial("Mat_ResistorCeramic", new Color(0.92f, 0.90f, 0.86f), 0.35f, 0f);
            _matCache["WoodBase"] = GetOrCreateMaterial("Mat_WoodBase", new Color(0.24f, 0.14f, 0.08f), 0.35f, 0f);
            _matCache["LED_Green"] = GetOrCreateMaterial("Mat_LED_Green", new Color(0.1f, 0.95f, 0.25f), 0.8f, 0f, true, new Color(0.1f, 0.95f, 0.25f) * 1.6f);
            _matCache["LED_Red"] = GetOrCreateMaterial("Mat_LED_Red", new Color(0.95f, 0.15f, 0.12f), 0.8f, 0f, true, new Color(0.95f, 0.15f, 0.12f) * 1.6f);
        }

        private static Material GetOrCreateMaterial(string name, Color albedo, float smoothness, float metallic, bool emission = false, Color emissionColor = default)
        {
            string path = $"Assets/Art/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                mat.name = name;

                if (!Directory.Exists("Assets/Art/Materials"))
                {
                    Directory.CreateDirectory("Assets/Art/Materials");
                }
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = albedo;
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
        #endregion

        #region Lighting & Atmosphere
        private static void CreateLightingAndAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.95f, 0.97f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.88f, 0.92f);
            RenderSettings.ambientGroundColor = new Color(0.65f, 0.68f, 0.72f);

            var lightObj = new GameObject("Key_Directional_Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.98f, 0.95f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.5f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var fillLightObj = new GameObject("Warm_Fill_Light");
            var fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.92f, 0.95f, 1.0f);
            fillLight.intensity = 0.45f;
            fillLight.shadows = LightShadows.None;
            fillLightObj.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
        }
        #endregion

        #region Laboratory Architecture
        private static GameObject CreateLaboratoryRoom()
        {
            var labGroup = new GameObject("Laboratory_Environment");

            float roomW = 8.0f;
            float roomD = 8.0f;
            float roomH = 3.6f;

            // Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(labGroup.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(roomW, 0.1f, roomD);
            floor.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Floor"];

            // Ceiling
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.SetParent(labGroup.transform, false);
            ceiling.transform.localPosition = new Vector3(0f, roomH + 0.05f, 0f);
            ceiling.transform.localScale = new Vector3(roomW, 0.1f, roomD);
            ceiling.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Ceiling"];

            // North Wall (Front)
            CreateWall(labGroup.transform, "Wall_North", new Vector3(0f, roomH * 0.5f, roomD * 0.5f), new Vector3(roomW, roomH, 0.1f));
            // South Wall (Back)
            CreateWall(labGroup.transform, "Wall_South", new Vector3(0f, roomH * 0.5f, -roomD * 0.5f), new Vector3(roomW, roomH, 0.1f));
            // East Wall (Right)
            CreateWall(labGroup.transform, "Wall_East", new Vector3(roomW * 0.5f, roomH * 0.5f, 0f), new Vector3(0.1f, roomH, roomD));
            // West Wall (Left)
            CreateWall(labGroup.transform, "Wall_West", new Vector3(-roomW * 0.5f, roomH * 0.5f, 0f), new Vector3(0.1f, roomH, roomD));

            // Troffer Ceiling Light Fixtures
            CreateTrofferLight(labGroup.transform, new Vector3(-1.8f, roomH - 0.02f, 1.2f));
            CreateTrofferLight(labGroup.transform, new Vector3(1.8f, roomH - 0.02f, 1.2f));
            CreateTrofferLight(labGroup.transform, new Vector3(-1.8f, roomH - 0.02f, -1.2f));
            CreateTrofferLight(labGroup.transform, new Vector3(1.8f, roomH - 0.02f, -1.2f));

            // Large Blank Whiteboard on Front Wall
            CreateWhiteboard(labGroup.transform, new Vector3(0f, 2.05f, roomD * 0.5f - 0.06f));

            // Equipment Storage Shelving (Left side wall)
            CreateStorageShelves(labGroup.transform, new Vector3(-roomW * 0.5f + 0.45f, 0f, 1.2f));

            return labGroup;
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Wall"];
        }

        private static void CreateTrofferLight(Transform parent, Vector3 pos)
        {
            var troffer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            troffer.name = "Troffer_Light_Fixture";
            troffer.transform.SetParent(parent, false);
            troffer.transform.localPosition = pos;
            troffer.transform.localScale = new Vector3(1.4f, 0.04f, 0.7f);
            troffer.GetComponent<MeshRenderer>().sharedMaterial = _matCache["TrofferLight"];

            var pLightObj = new GameObject("LightSource");
            pLightObj.transform.SetParent(troffer.transform, false);
            pLightObj.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            var pLight = pLightObj.AddComponent<Light>();
            pLight.type = LightType.Point;
            pLight.range = 5.5f;
            pLight.intensity = 1.35f;
            pLight.color = new Color(0.98f, 0.98f, 1.0f);
            pLight.shadows = LightShadows.None;
        }

        // Blank Educational Whiteboard (Surface is completely blank per PRD requirement)
        private static void CreateWhiteboard(Transform parent, Vector3 pos)
        {
            var boardGroup = new GameObject("Instructional_Whiteboard");
            boardGroup.transform.SetParent(parent, false);
            boardGroup.transform.localPosition = pos;

            float bw = 4.2f;
            float bh = 2.1f;
            float frameThick = 0.04f;

            // Frame Perimeter (Anodized Aluminum)
            CreateBoardFramePiece(boardGroup.transform, "Frame_Top", new Vector3(0f, bh * 0.5f, 0f), new Vector3(bw + frameThick * 2, frameThick, 0.04f));
            CreateBoardFramePiece(boardGroup.transform, "Frame_Bottom", new Vector3(0f, -bh * 0.5f, 0f), new Vector3(bw + frameThick * 2, frameThick, 0.04f));
            CreateBoardFramePiece(boardGroup.transform, "Frame_Left", new Vector3(-bw * 0.5f, 0f, 0f), new Vector3(frameThick, bh, 0.04f));
            CreateBoardFramePiece(boardGroup.transform, "Frame_Right", new Vector3(bw * 0.5f, 0f, 0f), new Vector3(frameThick, bh, 0.04f));

            // Marker Tray at Bottom
            var tray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tray.name = "MarkerTray";
            tray.transform.SetParent(boardGroup.transform, false);
            tray.transform.localPosition = new Vector3(0f, -bh * 0.5f - 0.03f, -0.05f);
            tray.transform.localScale = new Vector3(bw * 0.85f, 0.02f, 0.10f);
            tray.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WhiteboardFrame"];

            // Smooth White Enamel Board Surface (Completely Blank - NO TEXT)
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "BoardSurface";
            board.transform.SetParent(boardGroup.transform, false);
            board.transform.localPosition = new Vector3(0f, 0f, -0.015f);
            board.transform.localScale = new Vector3(bw, bh, 0.02f);
            board.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Whiteboard"];

            // World-space UI Canvas with TrackedDeviceGraphicRaycaster (Separated 5mm in front of BoardSurface to eliminate Z-fighting)
            var canvasObj = new GameObject("Whiteboard_UI_Canvas");
            canvasObj.transform.SetParent(boardGroup.transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 0f, -0.030f);
            canvasObj.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0015f);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = canvas.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(2400f, 1200f);

            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            canvasObj.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();

            // Phase 3: Interactive Circuit Diagram (Left) and Live Graph (Right)
            BuildCircuitDiagramUI(canvasObj.transform);
            BuildLiveGraphUI(canvasObj.transform);
        }

        private static void BuildCircuitDiagramUI(Transform parent)
        {
            var panelObj = new GameObject("CircuitDiagram_Panel");
            panelObj.transform.SetParent(parent, false);
            var panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchoredPosition3D = new Vector3(-580f, 0f, 0f);
            panelRt.sizeDelta = new Vector2(1100f, 1050f);
            var panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.12f, 0.15f, 0.18f, 0.95f);

            // Title
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panelRt, false);
            var titleRt = titleObj.AddComponent<RectTransform>();
            titleRt.anchoredPosition3D = new Vector3(0f, 470f, -1f);
            titleRt.sizeDelta = new Vector2(1000f, 60f);
            var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "CIRCUIT SCHEMATIC DIAGRAM";
            titleTmp.fontSize = 36;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.2f, 0.85f, 1.0f);

            // Status Banner
            var bannerObj = new GameObject("StatusBanner");
            bannerObj.transform.SetParent(panelRt, false);
            var bannerRt = bannerObj.AddComponent<RectTransform>();
            bannerRt.anchoredPosition3D = new Vector3(0f, 400f, -1f);
            bannerRt.sizeDelta = new Vector2(950f, 50f);
            var bannerImg = bannerObj.AddComponent<Image>();
            bannerImg.color = new Color(0.35f, 0.15f, 0.05f, 0.85f);

            var bannerTextObj = new GameObject("StatusText");
            bannerTextObj.transform.SetParent(bannerRt, false);
            var btr = bannerTextObj.AddComponent<RectTransform>();
            btr.anchorMin = Vector2.zero;
            btr.anchorMax = Vector2.one;
            btr.sizeDelta = Vector2.zero;
            btr.anchoredPosition3D = new Vector3(0f, 0f, -1f);
            var bannerTmp = bannerTextObj.AddComponent<TextMeshProUGUI>();
            bannerTmp.text = "CIRCUIT INCOMPLETE / OPEN";
            bannerTmp.fontSize = 22;
            bannerTmp.fontStyle = FontStyles.Bold;
            bannerTmp.alignment = TextAlignmentOptions.Center;
            bannerTmp.color = new Color(1.0f, 0.6f, 0.2f);

            // Component Nodes
            var batText = CreateSchematicNode(panelRt, "Node_Battery", "BATTERY\n5.0V DC", new Vector2(-340f, 180f), new Vector2(140f, 80f));
            var swText = CreateSchematicNode(panelRt, "Node_Switch", "SWITCH\nOFF (OPEN)", new Vector2(-110f, 180f), new Vector2(140f, 80f));
            var fixedText = CreateSchematicNode(panelRt, "Node_FixedR", "FIXED R\n20 Ω", new Vector2(120f, 180f), new Vector2(140f, 80f));
            var rheoText = CreateSchematicNode(panelRt, "Node_Rheo", "RHEOSTAT\n20.0 Ω", new Vector2(350f, 180f), new Vector2(140f, 80f));
            var ammText = CreateSchematicNode(panelRt, "Node_Ammeter", "A\n0.0 mA", new Vector2(350f, -180f), new Vector2(110f, 110f));
            var voltText = CreateSchematicNode(panelRt, "Node_Voltmeter", "V\n0.00 V", new Vector2(235f, -10f), new Vector2(110f, 110f));

            // Schematic Wire Segment Lines (Connected across Fixed Resistor + Rheostat combo)
            var w1 = CreateSchematicWireLine(panelRt, "Wire_Bat_Sw", new Vector2(-225f, 180f), new Vector2(90f, 8f));
            var w2 = CreateSchematicWireLine(panelRt, "Wire_Sw_Fixed", new Vector2(5f, 180f), new Vector2(90f, 8f));
            var w3 = CreateSchematicWireLine(panelRt, "Wire_Fixed_Rheo", new Vector2(235f, 180f), new Vector2(90f, 8f));
            var w4 = CreateSchematicWireLine(panelRt, "Wire_Rheo_Amm", new Vector2(350f, 0f), new Vector2(8f, 260f));
            var w5 = CreateSchematicWireLine(panelRt, "Wire_Amm_Bat", new Vector2(5f, -180f), new Vector2(580f, 8f));
            var w6 = CreateSchematicWireLine(panelRt, "Wire_Volt_Pos", new Vector2(120f, 85f), new Vector2(8f, 110f));
            var w7 = CreateSchematicWireLine(panelRt, "Wire_Volt_Neg", new Vector2(290f, 85f), new Vector2(8f, 110f));

            var diagScript = panelObj.AddComponent<CircuitDiagramDisplay>();
            diagScript.Setup(bannerTmp, bannerImg, batText, swText, fixedText, rheoText, ammText, voltText, w1, w2, w3, w4, w5, w6, w7);
        }

        private static TMP_Text CreateSchematicNode(Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            var nodeObj = new GameObject(name);
            nodeObj.transform.SetParent(parent, false);
            var rt = nodeObj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -2f);
            rt.sizeDelta = size;
            var img = nodeObj.AddComponent<Image>();
            img.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(rt, false);
            var trt = textObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition3D = new Vector3(0f, 0f, -1f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 18;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static Image CreateSchematicWireLine(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var lineObj = new GameObject(name);
            lineObj.transform.SetParent(parent, false);
            var rt = lineObj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1f);
            rt.sizeDelta = size;
            var img = lineObj.AddComponent<Image>();
            img.color = new Color(0.25f, 0.30f, 0.35f, 0.6f);
            return img;
        }

        private static void BuildLiveGraphUI(Transform parent)
        {
            var panelObj = new GameObject("LiveGraph_Panel");
            panelObj.transform.SetParent(parent, false);
            var panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchoredPosition3D = new Vector3(580f, 0f, 0f);
            panelRt.sizeDelta = new Vector2(1100f, 1050f);
            var panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.12f, 0.15f, 0.18f, 0.95f);

            // Title
            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panelRt, false);
            var titleRt = titleObj.AddComponent<RectTransform>();
            titleRt.anchoredPosition3D = new Vector3(0f, 470f, -1f);
            titleRt.sizeDelta = new Vector2(1000f, 50f);
            var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "OHM'S LAW: CURRENT vs RESISTANCE";
            titleTmp.fontSize = 32;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(1.0f, 0.85f, 0.2f);

            // Subtitle
            var subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(panelRt, false);
            var subRt = subObj.AddComponent<RectTransform>();
            subRt.anchoredPosition3D = new Vector3(0f, 425f, -1f);
            subRt.sizeDelta = new Vector2(1000f, 35f);
            var subTmp = subObj.AddComponent<TextMeshProUGUI>();
            subTmp.text = "I = V / R — Fixed Voltage (5.0 V DC)";
            subTmp.fontSize = 20;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.color = new Color(0.75f, 0.80f, 0.85f);

            // Graph Plot Area
            var plotObj = new GameObject("PlotArea");
            plotObj.transform.SetParent(panelRt, false);
            var plotRt = plotObj.AddComponent<RectTransform>();
            plotRt.anchoredPosition3D = new Vector3(0f, 120f, -1f);
            plotRt.sizeDelta = new Vector2(800f, 520f);
            var plotImg = plotObj.AddComponent<Image>();
            plotImg.color = new Color(0.08f, 0.10f, 0.12f, 1.0f);

            // Coordinate Axes Lines
            CreateGraphAxisLine(plotRt, "Axis_X", new Vector2(0f, -260f), new Vector2(800f, 3f));
            CreateGraphAxisLine(plotRt, "Axis_Y", new Vector2(-400f, 0f), new Vector2(3f, 520f));

            // Axis Labels
            CreateAxisLabel(plotRt, "Label_X", "Total Resistance R (Ω)", new Vector2(0f, -295f), 18, TextAlignmentOptions.Center);
            CreateAxisLabel(plotRt, "Label_Y", "Current I (mA)", new Vector2(-460f, 0f), 18, TextAlignmentOptions.Center, 90f);

            // Grid lines and Ticks
            float[] rTicks = { 20f, 40f, 60f, 80f, 100f, 120f };
            foreach (var r in rTicks)
            {
                float normX = r / 120f;
                float px = -400f + normX * 800f;
                CreateGridLine(plotRt, $"GridX_{r}", new Vector2(px, 0f), new Vector2(1f, 520f));
                CreateAxisLabel(plotRt, $"TickX_{r}", $"{r:F0}", new Vector2(px, -275f), 14, TextAlignmentOptions.Center);
            }

            float[] iTicks = { 50f, 100f, 150f, 200f, 250f };
            foreach (var i in iTicks)
            {
                float normY = i / 250f;
                float py = -260f + normY * 520f;
                CreateGridLine(plotRt, $"GridY_{i}", new Vector2(0f, py), new Vector2(800f, 1f));
                CreateAxisLabel(plotRt, $"TickY_{i}", $"{i:F0}", new Vector2(-425f, py), 14, TextAlignmentOptions.Right);
            }

            // Lines & Points Containers
            var linesContainer = new GameObject("LinesContainer");
            linesContainer.transform.SetParent(plotRt, false);
            var lrt = linesContainer.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.zero;
            lrt.anchoredPosition3D = new Vector3(-400f, -260f, -2f);
            lrt.sizeDelta = new Vector2(800f, 520f);

            var pointsContainer = new GameObject("PointsContainer");
            pointsContainer.transform.SetParent(plotRt, false);
            var prt = pointsContainer.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.zero;
            prt.anchoredPosition3D = new Vector3(-400f, -260f, -3f);
            prt.sizeDelta = new Vector2(800f, 520f);

            // Readout panel below graph
            var liveReadoutObj = new GameObject("LiveReadoutText");
            liveReadoutObj.transform.SetParent(panelRt, false);
            var lrRt = liveReadoutObj.AddComponent<RectTransform>();
            lrRt.anchoredPosition3D = new Vector3(0f, -200f, -1f);
            lrRt.sizeDelta = new Vector2(900f, 40f);
            var lrTmp = liveReadoutObj.AddComponent<TextMeshProUGUI>();
            lrTmp.text = "STANDBY: R = 40.0 Ω | I = 0.0 mA (Circuit Open)";
            lrTmp.fontSize = 20;
            lrTmp.alignment = TextAlignmentOptions.Center;
            lrTmp.color = Color.white;

            var countObj = new GameObject("PointsCountText");
            countObj.transform.SetParent(panelRt, false);
            var cRt = countObj.AddComponent<RectTransform>();
            cRt.anchoredPosition3D = new Vector3(-220f, -245f, -1f);
            cRt.sizeDelta = new Vector2(400f, 35f);
            var cTmp = countObj.AddComponent<TextMeshProUGUI>();
            cTmp.text = "RECORDED POINTS: 0";
            cTmp.fontSize = 18;
            cTmp.alignment = TextAlignmentOptions.Left;
            cTmp.color = new Color(0.8f, 0.8f, 0.8f);

            var lastRecObj = new GameObject("LastRecordedText");
            lastRecObj.transform.SetParent(panelRt, false);
            var lrtText = lastRecObj.AddComponent<RectTransform>();
            lrtText.anchoredPosition3D = new Vector3(150f, -245f, -1f);
            lrtText.sizeDelta = new Vector2(500f, 35f);
            var lTmp = lastRecObj.AddComponent<TextMeshProUGUI>();
            lTmp.text = "NO MEASUREMENTS RECORDED YET";
            lTmp.fontSize = 18;
            lTmp.alignment = TextAlignmentOptions.Right;
            lTmp.color = new Color(0.8f, 0.8f, 0.8f);

            // Buttons
            var recBtn = CreateGraphButton(panelRt, "RecordButton", "● RECORD MEASUREMENT", new Vector2(-160f, -320f), new Vector2(280f, 60f), new Color(0.12f, 0.55f, 0.25f));
            var clrBtn = CreateGraphButton(panelRt, "ClearButton", "✕ CLEAR GRAPH", new Vector2(160f, -320f), new Vector2(220f, 60f), new Color(0.55f, 0.18f, 0.18f));

            var graphScript = panelObj.AddComponent<LiveGraphDisplay>();
            graphScript.Setup(plotRt, prt, lrt, lrTmp, cTmp, lTmp, recBtn, clrBtn);
        }

        private static void CreateGraphAxisLine(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1f);
            rt.sizeDelta = size;
            var img = obj.AddComponent<Image>();
            img.color = new Color(0.7f, 0.75f, 0.8f, 0.9f);
        }

        private static void CreateGridLine(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -0.5f);
            rt.sizeDelta = size;
            var img = obj.AddComponent<Image>();
            img.color = new Color(0.2f, 0.25f, 0.3f, 0.4f);
        }

        private static void CreateAxisLabel(Transform parent, string name, string text, Vector2 pos, int fontSize, TextAlignmentOptions align, float rotZ = 0f)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1.5f);
            rt.sizeDelta = new Vector2(200f, 30f);
            if (rotZ != 0f) rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = new Color(0.7f, 0.75f, 0.8f);
        }

        private static Button CreateGraphButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            var btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            var rt = btnObj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1.5f);
            rt.sizeDelta = size;
            var img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            var btn = btnObj.AddComponent<Button>();

            var textObj = new GameObject("Text");
            textObj.transform.SetParent(rt, false);
            var trt = textObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition3D = new Vector3(0f, 0f, -1f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 20;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return btn;
        }

        private static void CreateBoardFramePiece(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = name;
            frame.transform.SetParent(parent, false);
            frame.transform.localPosition = pos;
            frame.transform.localScale = scale;
            frame.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WhiteboardFrame"];
        }

        private static void CreateStorageShelves(Transform parent, Vector3 pos)
        {
            var shelfGroup = new GameObject("Equipment_Storage_Rack");
            shelfGroup.transform.SetParent(parent, false);
            shelfGroup.transform.localPosition = pos;

            float w = 0.8f;
            float h = 2.2f;
            float d = 1.8f;

            // 4 Upright Steel Posts
            CreateShelfBeam(shelfGroup.transform, "Post_1", new Vector3(-w * 0.5f, h * 0.5f, -d * 0.5f), new Vector3(0.05f, h, 0.05f));
            CreateShelfBeam(shelfGroup.transform, "Post_2", new Vector3(w * 0.5f, h * 0.5f, -d * 0.5f), new Vector3(0.05f, h, 0.05f));
            CreateShelfBeam(shelfGroup.transform, "Post_3", new Vector3(-w * 0.5f, h * 0.5f, d * 0.5f), new Vector3(0.05f, h, 0.05f));
            CreateShelfBeam(shelfGroup.transform, "Post_4", new Vector3(w * 0.5f, h * 0.5f, d * 0.5f), new Vector3(0.05f, h, 0.05f));

            // 4 Shelves
            float[] levels = { 0.25f, 0.80f, 1.35f, 1.90f };
            for (int i = 0; i < levels.Length; i++)
            {
                CreateShelfBeam(shelfGroup.transform, $"Shelf_{i + 1}", new Vector3(0f, levels[i], 0f), new Vector3(w, 0.03f, d));
            }

            // Storage Bins on Shelves
            CreateStorageBin(shelfGroup.transform, new Vector3(0f, 0.92f, -0.4f), new Color(0.25f, 0.35f, 0.45f), "Bin_SpareCables");
            CreateStorageBin(shelfGroup.transform, new Vector3(0f, 0.92f, 0.4f), new Color(0.35f, 0.38f, 0.40f), "Bin_Hardware");
            CreateStorageBin(shelfGroup.transform, new Vector3(0f, 1.47f, 0f), new Color(0.28f, 0.32f, 0.38f), "Bin_Probes");
        }

        private static void CreateShelfBeam(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = name;
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = pos;
            beam.transform.localScale = scale;
            beam.GetComponent<MeshRenderer>().sharedMaterial = _matCache["MetalShelf"];
        }

        private static void CreateStorageBin(Transform parent, Vector3 localPos, Color color, string label)
        {
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bin.name = label;
            bin.transform.SetParent(parent, false);
            bin.transform.localPosition = localPos;
            bin.transform.localScale = new Vector3(0.6f, 0.18f, 0.75f);
            var mat = new Material(_matCache["ChassisSlate"]);
            mat.color = color;
            bin.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        #endregion

        #region Experimental Workstation
        private static GameObject CreateWorkstation()
        {
            var tableGroup = new GameObject("Experimental_Workstation");
            tableGroup.transform.position = new Vector3(0f, 0f, 0.8f);

            float tableW = 2.3f;
            float tableD = 1.1f;
            float tableH = 0.88f;

            // Tabletop: center at Y = 0.88m, thickness 0.06m -> top surface is at local Y = 0.91m
            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "Tabletop";
            top.transform.SetParent(tableGroup.transform, false);
            top.transform.localPosition = new Vector3(0f, tableH, 0f);
            top.transform.localScale = new Vector3(tableW, 0.06f, tableD);
            top.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchTop"];

            // Ensure tabletop collider covers full surface and extends downward to prevent physics tunneling
            var topCol = top.GetComponent<BoxCollider>();
            if (topCol != null)
            {
                topCol.center = new Vector3(0f, -0.5f, 0f);
                topCol.size = new Vector3(1f, 2f, 1f); // Top surface at Y = 0.91m, extends 12cm downward
            }

            // 4 Heavy Steel Legs
            float legW = 0.07f;
            float insetX = tableW * 0.5f - 0.08f;
            float insetZ = tableD * 0.5f - 0.08f;
            CreateLeg(tableGroup.transform, new Vector3(-insetX, tableH * 0.5f, -insetZ), new Vector3(legW, tableH, legW));
            CreateLeg(tableGroup.transform, new Vector3(insetX, tableH * 0.5f, -insetZ), new Vector3(legW, tableH, legW));
            CreateLeg(tableGroup.transform, new Vector3(-insetX, tableH * 0.5f, insetZ), new Vector3(legW, tableH, legW));
            CreateLeg(tableGroup.transform, new Vector3(insetX, tableH * 0.5f, insetZ), new Vector3(legW, tableH, legW));

            // Cross Braces
            CreateLeg(tableGroup.transform, new Vector3(0f, 0.18f, -insetZ), new Vector3(tableW - 0.16f, 0.05f, 0.05f));
            CreateLeg(tableGroup.transform, new Vector3(0f, 0.18f, insetZ), new Vector3(tableW - 0.16f, 0.05f, 0.05f));

            // Rear Backsplash
            var backsplash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backsplash.name = "Backsplash";
            backsplash.transform.SetParent(tableGroup.transform, false);
            backsplash.transform.localPosition = new Vector3(0f, tableH + 0.18f, tableD * 0.5f - 0.04f);
            backsplash.transform.localScale = new Vector3(tableW, 0.30f, 0.06f);
            backsplash.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];

            // Elevated Tier for Voltmeter (Parallel Measurement Deck)
            var meterTier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            meterTier.name = "Voltmeter_Raised_Tier";
            meterTier.transform.SetParent(tableGroup.transform, false);
            meterTier.transform.localPosition = new Vector3(0.0f, 0.935f, 0.28f);
            meterTier.transform.localScale = new Vector3(0.42f, 0.05f, 0.26f);
            meterTier.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];

            // Equipment Placement Mats (Visual Organization on Tabletop at local Y = 0.911m, top at Y = 0.912m)
            CreatePlacementPad(tableGroup.transform, "Pad_Switch", new Vector3(-0.30f, 0.911f, -0.06f), new Vector3(0.24f, 0.002f, 0.26f));
            CreatePlacementPad(tableGroup.transform, "Pad_FixedR", new Vector3(0.0f, 0.911f, -0.02f), new Vector3(0.26f, 0.002f, 0.22f));
            CreatePlacementPad(tableGroup.transform, "Pad_Rheo", new Vector3(0.35f, 0.911f, -0.06f), new Vector3(0.30f, 0.002f, 0.22f));
            CreatePlacementPad(tableGroup.transform, "Pad_Ammeter", new Vector3(0.70f, 0.911f, -0.06f), new Vector3(0.28f, 0.002f, 0.22f));
            CreatePlacementPad(tableGroup.transform, "Pad_Voltmeter", new Vector3(0.0f, 0.961f, 0.28f), new Vector3(0.28f, 0.002f, 0.22f));

            // Desktop Record Measurement Button (Physical Push Button on Workbench)
            CreateDesktopRecordButton(tableGroup.transform, new Vector3(0.50f, 0.912f, -0.32f));

            return tableGroup;
        }

        private static void CreateDesktopRecordButton(Transform parent, Vector3 localPos)
        {
            var basePad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePad.name = "RecordButton_Pedestal";
            basePad.transform.SetParent(parent, false);
            basePad.transform.localPosition = localPos;
            basePad.transform.localScale = new Vector3(0.08f, 0.015f, 0.08f);
            basePad.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
            UnityEngine.Object.DestroyImmediate(basePad.GetComponent<Collider>());

            var btnObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btnObj.name = "Desktop_Record_Button";
            btnObj.transform.SetParent(basePad.transform, false);
            btnObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            btnObj.transform.localScale = new Vector3(0.75f, 0.6f, 0.75f);
            var capMat = new Material(_matCache["ChassisSlate"]);
            capMat.color = new Color(0.15f, 0.65f, 0.95f);
            btnObj.GetComponent<MeshRenderer>().sharedMaterial = capMat;

            var interactable = btnObj.AddComponent<XRSimpleInteractable>();
            var deskScript = btnObj.AddComponent<RecordButtonDesk>();
            var propCap = typeof(RecordButtonDesk).GetField("buttonCapRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propCap != null) propCap.SetValue(deskScript, btnObj.GetComponent<MeshRenderer>());
        }

        private static void CreatePlacementPad(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = pos;
            pad.transform.localScale = scale;
            pad.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Mat_Pad"];
            UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
        }

        private static void CreateLeg(Transform parent, Vector3 pos, Vector3 scale)
        {
            var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Leg";
            leg.transform.SetParent(parent, false);
            leg.transform.localPosition = pos;
            leg.transform.localScale = scale;
            leg.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
        }
        #endregion

        #region Electrical Components (Recognizable 3D Apparatus, Zero Text)

        // 1. DC Power Supply / Battery Model
        public static GameObject CreateBatteryPowerSupply(Transform parent, Vector3 localPos)
        {
            var batteryObj = new GameObject("DC_Power_Supply_Battery");
            batteryObj.transform.SetParent(parent, false);
            batteryObj.transform.localPosition = localPos;

            // Instrument Housing Body (Heavy lab bench chassis)
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Chassis";
            body.transform.SetParent(batteryObj.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            body.transform.localScale = new Vector3(0.28f, 0.16f, 0.22f);
            body.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];

            // Top Carrying Handle
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle";
            handle.transform.SetParent(batteryObj.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.175f, 0f);
            handle.transform.localScale = new Vector3(0.14f, 0.025f, 0.04f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];

            // Brushed Aluminum Front Faceplate
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube);
            face.name = "FrontFaceplate";
            face.transform.SetParent(batteryObj.transform, false);
            face.transform.localPosition = new Vector3(0f, 0.08f, -0.111f);
            face.transform.localScale = new Vector3(0.26f, 0.14f, 0.005f);
            face.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisLight"];

            // Dual Meter Display Windows (Tinted glass panels, cleanly recessed 2mm in front)
            var dispWindow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dispWindow.name = "MeterWindow";
            dispWindow.transform.SetParent(face.transform, false);
            dispWindow.transform.localPosition = new Vector3(0f, 0.22f, -0.6f);
            dispWindow.transform.localScale = new Vector3(0.85f, 0.40f, 0.2f);
            dispWindow.GetComponent<MeshRenderer>().sharedMaterial = _matCache["GlassDisplay"];
            UnityEngine.Object.DestroyImmediate(dispWindow.GetComponent<Collider>());

            // Red Rocker Power Switch
            var pwrSwitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pwrSwitch.name = "PowerRockerSwitch";
            pwrSwitch.transform.SetParent(face.transform, false);
            pwrSwitch.transform.localPosition = new Vector3(-0.35f, -0.22f, -0.6f);
            pwrSwitch.transform.localScale = new Vector3(0.12f, 0.20f, 0.15f);
            pwrSwitch.GetComponent<MeshRenderer>().sharedMaterial = _matCache["LED_Red"];
            UnityEngine.Object.DestroyImmediate(pwrSwitch.GetComponent<Collider>());

            // Green Power Pilot LED
            var led = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            led.name = "Power_LED";
            led.transform.SetParent(face.transform, false);
            led.transform.localPosition = new Vector3(-0.35f, 0.22f, -0.6f);
            led.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            led.transform.localScale = new Vector3(0.06f, 0.08f, 0.06f);
            led.GetComponent<MeshRenderer>().sharedMaterial = _matCache["LED_Green"];
            UnityEngine.Object.DestroyImmediate(led.GetComponent<Collider>());

            // Two Rotary Adjustment Knobs (Voltage / Current dials)
            var knob1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            knob1.name = "VoltageKnob";
            knob1.transform.SetParent(face.transform, false);
            knob1.transform.localPosition = new Vector3(0.08f, -0.20f, -0.6f);
            knob1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            knob1.transform.localScale = new Vector3(0.12f, 0.08f, 0.12f);
            knob1.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
            UnityEngine.Object.DestroyImmediate(knob1.GetComponent<Collider>());

            var knob2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            knob2.name = "CurrentKnob";
            knob2.transform.SetParent(face.transform, false);
            knob2.transform.localPosition = new Vector3(0.32f, -0.20f, -0.6f);
            knob2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            knob2.transform.localScale = new Vector3(0.12f, 0.08f, 0.12f);
            knob2.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
            UnityEngine.Object.DestroyImmediate(knob2.GetComponent<Collider>());

            // Output Binding Posts: Red (+) on Left, Black (-) on Right
            var posTerm = CreateTerminalBindingPost(batteryObj.transform, "Term_Battery_Pos", TerminalPolarity.Positive, new Vector3(-0.065f, 0.035f, -0.12f), _matCache["TerminalRed"], new List<string> { "Wire_1_Red" });
            var negTerm = CreateTerminalBindingPost(batteryObj.transform, "Term_Battery_Neg", TerminalPolarity.Negative, new Vector3(0.065f, 0.035f, -0.12f), _matCache["TerminalBlack"], new List<string> { "Wire_5_Black" });

            // Physics & Interaction (Permanently stationary DC power supply)
            var rb = batteryObj.AddComponent<Rigidbody>();
            rb.mass = 2.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;

            var col = batteryObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.08f, 0f);
            col.size = new Vector3(0.28f, 0.16f, 0.22f);

            var battComp = batteryObj.AddComponent<BatteryComponent>();
            battComp.SetupTerminals(posTerm, negTerm);

            return batteryObj;
        }

        // 2. SPST Knife Switch Model
        public static GameObject CreateKnifeSwitchModel(Transform parent, Vector3 localPos)
        {
            var switchObj = new GameObject("Knife_Switch");
            switchObj.transform.SetParent(parent, false);
            switchObj.transform.localPosition = localPos;

            // Insulated Mahogany / Bakelite Base Block
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "BasePlate";
            basePlate.transform.SetParent(switchObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            basePlate.transform.localScale = new Vector3(0.20f, 0.024f, 0.24f);
            basePlate.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WoodBase"];

            // 4 Brass Corner Screws
            CreateCornerScrew(basePlate.transform, new Vector3(-0.42f, 0.55f, -0.42f));
            CreateCornerScrew(basePlate.transform, new Vector3(0.42f, 0.55f, -0.42f));
            CreateCornerScrew(basePlate.transform, new Vector3(-0.42f, 0.55f, 0.42f));
            CreateCornerScrew(basePlate.transform, new Vector3(0.42f, 0.55f, 0.42f));

            // Copper Hinge Post (Inlet side at back)
            var hingePost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hingePost.name = "HingePost";
            hingePost.transform.SetParent(switchObj.transform, false);
            hingePost.transform.localPosition = new Vector3(0f, 0.045f, 0.075f);
            hingePost.transform.localScale = new Vector3(0.035f, 0.055f, 0.035f);
            hingePost.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];

            // Copper Spring Contact Jaw (Outlet side at front)
            var contactJaw = GameObject.CreatePrimitive(PrimitiveType.Cube);
            contactJaw.name = "ContactJaw";
            contactJaw.transform.SetParent(switchObj.transform, false);
            contactJaw.transform.localPosition = new Vector3(0f, 0.045f, -0.075f);
            contactJaw.transform.localScale = new Vector3(0.028f, 0.050f, 0.025f);
            contactJaw.GetComponent<MeshRenderer>().sharedMaterial = _matCache["CopperKnife"];

            // Pivot Transform for Lever Blade
            var pivot = new GameObject("LeverPivot");
            pivot.transform.SetParent(switchObj.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.065f, 0.075f);

            // Knife Blade (Solid Copper)
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            blade.transform.SetParent(pivot.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0f, -0.075f);
            blade.transform.localScale = new Vector3(0.012f, 0.028f, 0.15f);
            blade.GetComponent<MeshRenderer>().sharedMaterial = _matCache["CopperKnife"];

            // Insulated Grip Handle (Phenolic cylinder on end of blade)
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.SetParent(pivot.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.035f, -0.155f);
            handle.transform.localScale = new Vector3(0.024f, 0.050f, 0.024f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];

            // Status Indicator LED on Base Plate
            var led = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            led.name = "Status_LED";
            led.transform.SetParent(switchObj.transform, false);
            led.transform.localPosition = new Vector3(-0.065f, 0.026f, 0f);
            led.transform.localScale = new Vector3(0.014f, 0.008f, 0.014f);
            var ledRenderer = led.GetComponent<MeshRenderer>();
            ledRenderer.sharedMaterial = _matCache["LED_Red"]; // Default Red (OFF)

            // Terminals: Inlet at hinge (Red), Outlet at contact jaw (Orange, also accepts Purple)
            var inTerm = CreateTerminalBindingPost(switchObj.transform, "Term_Switch_In", TerminalPolarity.Generic, new Vector3(-0.065f, 0.024f, 0.075f), _matCache["TerminalRed"], new List<string> { "Wire_1_Red" });
            var outTerm = CreateTerminalBindingPost(switchObj.transform, "Term_Switch_Out", TerminalPolarity.Generic, new Vector3(-0.065f, 0.024f, -0.075f), _matCache["TerminalOrange"], new List<string> { "Wire_2_Orange", "Wire_6_Purple" });

            var leverCol = blade.GetComponent<BoxCollider>();
            leverCol.size = new Vector3(0.06f, 0.08f, 0.16f);

            var switchScript = switchObj.AddComponent<SwitchLever>();
            switchScript.SetupTerminals(inTerm, outTerm);

            var propPivot = typeof(SwitchLever).GetField("leverPivot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propPivot != null) propPivot.SetValue(switchScript, pivot.transform);

            var propLed = typeof(SwitchLever).GetField("statusIndicatorRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propLed != null) propLed.SetValue(switchScript, ledRenderer);

            return switchObj;
        }

        private static void CreateCornerScrew(Transform parent, Vector3 localPos)
        {
            var screw = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            screw.name = "Screw";
            screw.transform.SetParent(parent, false);
            screw.transform.localPosition = localPos;
            screw.transform.localScale = new Vector3(0.05f, 0.04f, 0.05f);
            screw.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(screw.GetComponent<Collider>());
        }

        // 3. Fixed Resistor (20 Ω) Model — Axial Ceramic Resistor on Heavy Stanchions
        public static GameObject CreateFixedResistorModel(Transform parent, Vector3 localPos)
        {
            var resObj = new GameObject("Fixed_Resistor_20_Ohm");
            resObj.transform.SetParent(parent, false);
            resObj.transform.localPosition = localPos;

            // Insulated Laboratory Mounting Base Plate
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "BasePlate";
            basePlate.transform.SetParent(resObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.010f, 0f);
            basePlate.transform.localScale = new Vector3(0.24f, 0.020f, 0.18f);
            basePlate.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisLight"];

            // Two Upright Metal Stanchions
            var stanchionA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stanchionA.name = "StanchionA";
            stanchionA.transform.SetParent(resObj.transform, false);
            stanchionA.transform.localPosition = new Vector3(-0.085f, 0.045f, 0.02f);
            stanchionA.transform.localScale = new Vector3(0.012f, 0.035f, 0.012f);
            stanchionA.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Chrome"];

            var stanchionB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stanchionB.name = "StanchionB";
            stanchionB.transform.SetParent(resObj.transform, false);
            stanchionB.transform.localPosition = new Vector3(0.085f, 0.045f, 0.02f);
            stanchionB.transform.localScale = new Vector3(0.012f, 0.035f, 0.012f);
            stanchionB.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Chrome"];

            // Axial Ceramic Resistor Cylinder
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "CeramicBody";
            body.transform.SetParent(resObj.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.055f, 0.02f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            body.transform.localScale = new Vector3(0.045f, 0.075f, 0.045f);
            body.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ResistorCeramic"];

            // Metallic End Caps
            var capA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capA.name = "EndCapA";
            capA.transform.SetParent(body.transform, false);
            capA.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            capA.transform.localScale = new Vector3(1.05f, 0.12f, 1.05f);
            capA.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Chrome"];
            UnityEngine.Object.DestroyImmediate(capA.GetComponent<Collider>());

            var capB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capB.name = "EndCapB";
            capB.transform.SetParent(body.transform, false);
            capB.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            capB.transform.localScale = new Vector3(1.05f, 0.12f, 1.05f);
            capB.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Chrome"];
            UnityEngine.Object.DestroyImmediate(capB.GetComponent<Collider>());

            // Standard 4-Band Color Code (Red, Black, Black, Gold = 20 Ω ±5%)
            CreateResistorBand(body.transform, new Vector3(0f, 0.50f, 0f), new Color(0.85f, 0.15f, 0.1f));   // Red (2)
            CreateResistorBand(body.transform, new Vector3(0f, 0.15f, 0f), new Color(0.12f, 0.12f, 0.12f)); // Black (0)
            CreateResistorBand(body.transform, new Vector3(0f, -0.20f, 0f), new Color(0.12f, 0.12f, 0.12f));// Black (x1)
            CreateResistorBand(body.transform, new Vector3(0f, -0.65f, 0f), new Color(0.85f, 0.70f, 0.15f));// Gold (5%)

            // Dual Connection Terminals for Node A and Terminal B:
            // Term A (Primary Resistor Input): Orange base collar with Purple secondary indicator cap
            var termA = CreateTerminalBindingPost(resObj.transform, "Term_Resistor_A", TerminalPolarity.Generic, new Vector3(-0.085f, 0.020f, -0.045f), _matCache["TerminalOrange"], new List<string> { "Wire_2_Orange", "Wire_6_Purple" }, _matCache["TerminalPurple"]);
            // Term A2 (Secondary Resistor Input): Purple base collar with Orange secondary indicator cap
            var termA2 = CreateTerminalBindingPost(resObj.transform, "Term_Resistor_A2", TerminalPolarity.Generic, new Vector3(-0.035f, 0.020f, -0.045f), _matCache["TerminalPurple"], new List<string> { "Wire_6_Purple", "Wire_2_Orange" }, _matCache["TerminalOrange"]);
            // Term B: Green collar
            var termB = CreateTerminalBindingPost(resObj.transform, "Term_Resistor_B", TerminalPolarity.Generic, new Vector3(0.075f, 0.020f, -0.045f), _matCache["TerminalGreen"], new List<string> { "Wire_3_Green" });

            // Stationary Workstation-Mounted Physics (Kinematic, Non-Grabbable)
            var rb = resObj.AddComponent<Rigidbody>();
            rb.mass = 0.8f;
            rb.isKinematic = true;
            rb.useGravity = false;

            var col = resObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.045f, 0f);
            col.size = new Vector3(0.24f, 0.09f, 0.18f);

            // Note: XRGrabInteractable is intentionally omitted. The fixed resistor is permanently mounted on the table.

            var resistorComp = resObj.AddComponent<FixedResistorComponent>();
            resistorComp.SetupTerminals(termA, termB, termA2);

            return resObj;
        }

        private static void CreateResistorBand(Transform parent, Vector3 localPos, Color color)
        {
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "ColorBand";
            band.transform.SetParent(parent, false);
            band.transform.localPosition = localPos;
            band.transform.localScale = new Vector3(1.025f, 0.10f, 1.025f);
            var mat = new Material(_matCache["ResistorCeramic"]);
            mat.color = color;
            band.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());
        }

        // 4. Variable Resistor / Rheostat (10–100 Ω) Model — Educational Laboratory Rotary Rheostat
        public static GameObject CreateRheostatModel(Transform parent, Vector3 localPos)
        {
            var rheoObj = new GameObject("Rheostat_Variable_Resistor");
            rheoObj.transform.SetParent(parent, false);
            rheoObj.transform.localPosition = localPos;

            // Sturdy Laboratory Base Mounting Plate
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "RheostatBasePlate";
            basePlate.transform.SetParent(rheoObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            basePlate.transform.localScale = new Vector3(0.30f, 0.014f, 0.16f);
            basePlate.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            UnityEngine.Object.DestroyImmediate(basePlate.GetComponent<Collider>());

            // Two Cast Metal End Stands
            var standA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            standA.name = "StandA";
            standA.transform.SetParent(rheoObj.transform, false);
            standA.transform.localPosition = new Vector3(-0.13f, 0.065f, 0f);
            standA.transform.localScale = new Vector3(0.025f, 0.11f, 0.14f);
            standA.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            UnityEngine.Object.DestroyImmediate(standA.GetComponent<Collider>());

            var standB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            standB.name = "StandB";
            standB.transform.SetParent(rheoObj.transform, false);
            standB.transform.localPosition = new Vector3(0.13f, 0.065f, 0f);
            standB.transform.localScale = new Vector3(0.025f, 0.11f, 0.14f);
            standB.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            UnityEngine.Object.DestroyImmediate(standB.GetComponent<Collider>());

            // Porcelain Core Cylinder (Horizontal Tube)
            var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "PorcelainCore";
            core.transform.SetParent(rheoObj.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.060f, 0f);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            core.transform.localScale = new Vector3(0.065f, 0.12f, 0.065f);
            core.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ResistorCeramic"];
            UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());

            // Wirewindings Cylinder (Simulating grooved metallic resistance coil)
            var windings = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            windings.name = "WireWindings";
            windings.transform.SetParent(core.transform, false);
            windings.transform.localPosition = Vector3.zero;
            windings.transform.localScale = new Vector3(1.02f, 0.90f, 1.02f);
            windings.GetComponent<MeshRenderer>().sharedMaterial = _matCache["CopperKnife"];
            UnityEngine.Object.DestroyImmediate(windings.GetComponent<Collider>());

            // Brass Slider Guide Rod along top
            var guideRod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            guideRod.name = "GuideRod";
            guideRod.transform.SetParent(rheoObj.transform, false);
            guideRod.transform.localPosition = new Vector3(0f, 0.105f, 0f);
            guideRod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            guideRod.transform.localScale = new Vector3(0.012f, 0.12f, 0.012f);
            guideRod.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(guideRod.GetComponent<Collider>());

            // Central Slider Carriage Housing Block (Stationary guide mounting for rotary dial)
            var carriage = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carriage.name = "SliderCarriage";
            carriage.transform.SetParent(rheoObj.transform, false);
            carriage.transform.localPosition = new Vector3(0f, 0.118f, 0f);
            carriage.transform.localScale = new Vector3(0.080f, 0.020f, 0.080f);
            carriage.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            UnityEngine.Object.DestroyImmediate(carriage.GetComponent<Collider>());

            // Contact Wiper under carriage touching the resistance coil
            var wiper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wiper.name = "ContactWiper";
            wiper.transform.SetParent(carriage.transform, false);
            wiper.transform.localPosition = new Vector3(0f, -0.90f, 0f);
            wiper.transform.localScale = new Vector3(0.35f, 0.80f, 0.40f);
            wiper.GetComponent<MeshRenderer>().sharedMaterial = _matCache["CopperKnife"];
            UnityEngine.Object.DestroyImmediate(wiper.GetComponent<Collider>());

            // Circular Calibrated Dial Scale Plate (Stationary high-contrast dial base under knob)
            var dialPlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dialPlate.name = "DialScalePlate";
            dialPlate.transform.SetParent(rheoObj.transform, false);
            dialPlate.transform.localPosition = new Vector3(0f, 0.130f, 0f);
            dialPlate.transform.localScale = new Vector3(0.090f, 0.003f, 0.090f);
            dialPlate.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisLight"];
            UnityEngine.Object.DestroyImmediate(dialPlate.GetComponent<Collider>());

            // Calibrated Arc Index Markers around Dial Plate (0° to 270°)
            float[] dialAngles = { -135f, -90f, -45f, 0f, 45f, 90f, 135f };
            for (int i = 0; i < dialAngles.Length; i++)
            {
                float a = dialAngles[i];
                float rad = a * Mathf.Deg2Rad;
                float rDist = 0.040f;
                var tick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tick.name = $"DialTick_{i}";
                tick.transform.SetParent(dialPlate.transform, false);
                tick.transform.localPosition = new Vector3(Mathf.Sin(rad) * (rDist / 0.090f * 2f), 0.6f, -Mathf.Cos(rad) * (rDist / 0.090f * 2f));
                tick.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                tick.transform.localScale = new Vector3(0.03f, 0.2f, (i == 0 || i == dialAngles.Length - 1) ? 0.15f : 0.08f);
                tick.GetComponent<MeshRenderer>().sharedMaterial = (i == 0 || i == dialAngles.Length - 1) ? _matCache["LED_Red"] : _matCache["WorkbenchFrame"];
                UnityEngine.Object.DestroyImmediate(tick.GetComponent<Collider>());
            }

            // Rotary Adjustment Knob (Grabbable, Rotatable Laboratory Dial)
            // Mounted centrally at local Y = 0.142m, seated directly on dial plate / slider carriage
            var knobObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            knobObj.name = "AdjustmentKnob";
            knobObj.transform.SetParent(rheoObj.transform, false);
            knobObj.transform.localPosition = new Vector3(0f, 0.142f, 0f);
            // Height = 2 * 0.011m = 0.022m (2.2cm), Diameter = 0.042m (4.2cm) - realistically proportioned smaller than resistor body (6.5cm)
            knobObj.transform.localScale = new Vector3(0.042f, 0.011f, 0.042f);
            knobObj.transform.localRotation = Quaternion.Euler(0f, -135f, 0f); // Pointer starts at Min (-135°)
            knobObj.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];

            // Knurled / Fluted Grip Ring around knob rim
            var gripRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gripRing.name = "KnobGripRim";
            gripRing.transform.SetParent(knobObj.transform, false);
            gripRing.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            gripRing.transform.localScale = new Vector3(1.06f, 0.40f, 1.06f);
            gripRing.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            UnityEngine.Object.DestroyImmediate(gripRing.GetComponent<Collider>());

            // Center Medallion / Brass Cap on Knob
            var centerCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            centerCap.name = "KnobCenterCap";
            centerCap.transform.SetParent(knobObj.transform, false);
            centerCap.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            centerCap.transform.localScale = new Vector3(0.42f, 0.08f, 0.42f);
            centerCap.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(centerCap.GetComponent<Collider>());

            // Prominent Contrast Pointer Needle on Top of Knob (Points radially outward)
            var pointer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pointer.name = "PointerNeedle";
            pointer.transform.SetParent(knobObj.transform, false);
            pointer.transform.localPosition = new Vector3(0f, 0.55f, -0.26f);
            pointer.transform.localScale = new Vector3(0.12f, 0.08f, 0.48f);
            pointer.GetComponent<MeshRenderer>().sharedMaterial = _matCache["LED_Red"]; // Bright red pointer
            UnityEngine.Object.DestroyImmediate(pointer.GetComponent<Collider>());

            var pointerTip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pointerTip.name = "PointerTip";
            pointerTip.transform.SetParent(knobObj.transform, false);
            pointerTip.transform.localPosition = new Vector3(0f, 0.25f, -0.52f);
            pointerTip.transform.localScale = new Vector3(0.08f, 0.45f, 0.12f);
            pointerTip.GetComponent<MeshRenderer>().sharedMaterial = _matCache["LED_Red"];
            UnityEngine.Object.DestroyImmediate(pointerTip.GetComponent<Collider>());

            // Physical Collider and XR Grab Configuration strictly on AdjustmentKnob
            var knobCol = knobObj.GetComponent<CapsuleCollider>();
            if (knobCol == null)
            {
                knobCol = knobObj.AddComponent<CapsuleCollider>();
            }
            knobCol.radius = 0.52f;
            knobCol.height = 2.2f;
            knobCol.direction = 1; // Y-Axis

            var knobRb = knobObj.GetComponent<Rigidbody>();
            if (knobRb == null)
            {
                knobRb = knobObj.AddComponent<Rigidbody>();
            }
            knobRb.mass = 0.5f;
            knobRb.useGravity = false;
            knobRb.isKinematic = true;
            knobRb.constraints = RigidbodyConstraints.FreezeAll;

            var grab = knobObj.GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                grab = knobObj.AddComponent<XRGrabInteractable>();
            }
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.trackPosition = false;
            grab.trackRotation = false;
            grab.trackScale = false;
            // Explicitly set colliders to eliminate oversized interaction volumes / gizmos
            grab.colliders.Clear();
            grab.colliders.Add(knobCol);

            // Connection Terminals
            // Term IN: Green collar
            var inTerm = CreateTerminalBindingPost(rheoObj.transform, "Term_Rheo_In", TerminalPolarity.Generic, new Vector3(-0.13f, 0.035f, -0.085f), _matCache["TerminalGreen"], new List<string> { "Wire_3_Green" });
            // Term OUT (Primary Output): Blue base collar with Cyan secondary cap
            var outTerm = CreateTerminalBindingPost(rheoObj.transform, "Term_Rheo_Out", TerminalPolarity.Generic, new Vector3(0.105f, 0.035f, -0.085f), _matCache["TerminalBlue"], new List<string> { "Wire_4_Blue", "Wire_7_Cyan" }, _matCache["TerminalCyan"]);
            // Term OUT2 (Secondary Output): Cyan base collar with Blue secondary cap
            var outTerm2 = CreateTerminalBindingPost(rheoObj.transform, "Term_Rheo_Out2", TerminalPolarity.Generic, new Vector3(0.155f, 0.035f, -0.085f), _matCache["TerminalCyan"], new List<string> { "Wire_7_Cyan", "Wire_4_Blue" }, _matCache["TerminalBlue"]);

            var knobScript = rheoObj.AddComponent<RheostatKnob>();
            knobScript.SetupTerminals(inTerm, outTerm, outTerm2);

            var propKnob = typeof(RheostatKnob).GetField("knobTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propKnob != null) propKnob.SetValue(knobScript, knobObj.transform);

            // Compact numeric resistance readout on rheostat front
            var rTextObj = new GameObject("ResistanceReadout");
            rTextObj.transform.SetParent(rheoObj.transform, false);
            rTextObj.transform.localPosition = new Vector3(0f, 0.045f, -0.095f);
            rTextObj.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            rTextObj.transform.localScale = new Vector3(0.012f, 0.012f, 0.012f);
            var rTmp = rTextObj.AddComponent<TextMeshPro>();
            rTmp.alignment = TextAlignmentOptions.Center;
            rTmp.fontSize = 5.0f;
            rTmp.color = new Color(1f, 0.9f, 0.4f);
            rTmp.text = "20.0 Ω";
            knobScript.SetupReadout(rTmp);

            return rheoObj;
        }

        // 5 & 6. Digital Meter Models (Ammeter & Voltmeter) — Physically Distinct Laboratory Measuring Enclosures
        public static GameObject CreateDigitalMeterModel(Transform parent, Vector3 localPos, MeterType type)
        {
            string meterName = type == MeterType.Ammeter ? "Digital_Ammeter" : "Digital_Voltmeter";

            var meterObj = new GameObject(meterName);
            meterObj.transform.SetParent(parent, false);
            meterObj.transform.localPosition = localPos;

            // Slanted Benchtop Meter Cabinet (tilted 20 deg back towards student)
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Chassis";
            body.transform.SetParent(meterObj.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            body.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);

            // Ammeter and Voltmeter have physically distinct casings and colors
            if (type == MeterType.Ammeter)
            {
                // Ammeter: Deep cobalt blue laboratory cabinet with curved rounded hood
                body.transform.localScale = new Vector3(0.26f, 0.16f, 0.18f);
                body.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisBlue"];
            }
            else
            {
                // Voltmeter: Charcoal slate cabinet with wide-aspect instrument hood
                body.transform.localScale = new Vector3(0.28f, 0.15f, 0.20f);
                body.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];
            }

            // Large Recessed Display Window (Dark Tinted Glass Screen)
            var display = GameObject.CreatePrimitive(PrimitiveType.Cube);
            display.name = "DisplayWindow";
            display.transform.SetParent(body.transform, false);
            display.transform.localPosition = new Vector3(0f, 0.02f, -0.51f);
            display.transform.localScale = new Vector3(0.85f, 0.65f, 0.04f);
            display.GetComponent<MeshRenderer>().sharedMaterial = _matCache["GlassDisplay"];
            UnityEngine.Object.DestroyImmediate(display.GetComponent<Collider>());

            // Distinct Display Bezel Rim (4 Perimeter Frame Strips Framing the Glass, Zero Mesh Overlap)
            float bw = 0.85f;
            float bh = 0.65f;
            float bt = 0.035f;
            var bezelMat = type == MeterType.Ammeter ? _matCache["DisplayBezel"] : _matCache["ChassisLight"];
            CreateMeterBezelStrip(body.transform, "Bezel_Top", new Vector3(0f, 0.02f + bh * 0.5f + bt * 0.5f, -0.512f), new Vector3(bw + bt * 2, bt, 0.045f), bezelMat);
            CreateMeterBezelStrip(body.transform, "Bezel_Bottom", new Vector3(0f, 0.02f - bh * 0.5f - bt * 0.5f, -0.512f), new Vector3(bw + bt * 2, bt, 0.045f), bezelMat);
            CreateMeterBezelStrip(body.transform, "Bezel_Left", new Vector3(-bw * 0.5f - bt * 0.5f, 0.02f, -0.512f), new Vector3(bt, bh, 0.045f), bezelMat);
            CreateMeterBezelStrip(body.transform, "Bezel_Right", new Vector3(bw * 0.5f + bt * 0.5f, 0.02f, -0.512f), new Vector3(bt, bh, 0.045f), bezelMat);

            // Power Pilot LED
            var led = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            led.name = "PowerLED";
            led.transform.SetParent(body.transform, false);
            led.transform.localPosition = new Vector3(0.38f, 0.38f, -0.52f);
            led.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            led.transform.localScale = new Vector3(0.035f, 0.015f, 0.035f);
            var ledRenderer = led.GetComponent<MeshRenderer>();
            ledRenderer.sharedMaterial = _matCache["LED_Green"];
            UnityEngine.Object.DestroyImmediate(led.GetComponent<Collider>());

            // Terminals on bottom front ledge (Color-Coded Matching Specific Wires)
            TerminalSocket posTerm, negTerm;
            if (type == MeterType.Ammeter)
            {
                posTerm = CreateTerminalBindingPost(meterObj.transform, "Term_Ammeter_Pos", TerminalPolarity.Positive, new Vector3(-0.065f, 0.025f, -0.10f), _matCache["TerminalBlue"], new List<string> { "Wire_4_Blue", "Wire_7_Cyan" });
                negTerm = CreateTerminalBindingPost(meterObj.transform, "Term_Ammeter_Neg", TerminalPolarity.Negative, new Vector3(0.065f, 0.025f, -0.10f), _matCache["TerminalBlack"], new List<string> { "Wire_5_Black" });
            }
            else
            {
                posTerm = CreateTerminalBindingPost(meterObj.transform, "Term_Voltmeter_Pos", TerminalPolarity.Positive, new Vector3(-0.065f, 0.025f, -0.10f), _matCache["TerminalPurple"], new List<string> { "Wire_6_Purple" });
                negTerm = CreateTerminalBindingPost(meterObj.transform, "Term_Voltmeter_Neg", TerminalPolarity.Negative, new Vector3(0.065f, 0.025f, -0.10f), _matCache["TerminalCyan"], new List<string> { "Wire_7_Cyan" });
            }

            var meterScript = meterObj.AddComponent<DigitalMeterDisplay>();
            meterScript.SetupTerminals(posTerm, negTerm);

            var propType = typeof(DigitalMeterDisplay).GetField("meterType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propType != null) propType.SetValue(meterScript, type);

            var propLed = typeof(DigitalMeterDisplay).GetField("powerLedRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propLed != null) propLed.SetValue(meterScript, ledRenderer);

            // Digital Measurement Readouts (Shifted slightly forward to eliminate Z-fighting with glass)
            var mainTextObj = new GameObject("MainValueText");
            mainTextObj.transform.SetParent(display.transform, false);
            mainTextObj.transform.localPosition = new Vector3(0f, 0.08f, -0.58f);
            mainTextObj.transform.localScale = new Vector3(0.10f, 0.12f, 0.10f);
            var mainTmp = mainTextObj.AddComponent<TextMeshPro>();
            mainTmp.alignment = TextAlignmentOptions.Center;
            mainTmp.fontSize = 4.2f;
            mainTmp.color = type == MeterType.Ammeter ? new Color(0.1f, 1f, 0.4f) : new Color(0.2f, 0.85f, 1f);
            mainTmp.text = type == MeterType.Ammeter ? "0.000 A" : "0.00 V";

            var secTextObj = new GameObject("SecondaryText");
            secTextObj.transform.SetParent(display.transform, false);
            secTextObj.transform.localPosition = new Vector3(0f, -0.26f, -0.58f);
            secTextObj.transform.localScale = new Vector3(0.08f, 0.10f, 0.08f);
            var secTmp = secTextObj.AddComponent<TextMeshPro>();
            secTmp.alignment = TextAlignmentOptions.Center;
            secTmp.fontSize = 3.0f;
            secTmp.color = new Color(0.7f, 0.7f, 0.7f);
            secTmp.text = type == MeterType.Ammeter ? "0.0 mA" : "DC VOLTS";

            meterScript.SetupReadouts(mainTmp, secTmp, null);

            return meterObj;
        }

        private static void CreateMeterBezelStrip(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = name;
            strip.transform.SetParent(parent, false);
            strip.transform.localPosition = pos;
            strip.transform.localScale = scale;
            strip.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
        }

        // Terminal Binding Post with Color-Coded Insulator Ring & Caps (Zero Text)
        public static TerminalSocket CreateTerminalBindingPost(
            Transform parent, string id, TerminalPolarity pol, Vector3 localPos,
            Material primaryMat, List<string> allowedWires, Material secondaryMat = null)
        {
            var termObj = new GameObject(id);
            termObj.transform.SetParent(parent, false);
            termObj.transform.localPosition = localPos;

            // Insulator Collar Ring (Primary Wire Color Indicator)
            var collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "Collar";
            collar.transform.SetParent(termObj.transform, false);
            collar.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            collar.transform.localScale = new Vector3(0.030f, 0.008f, 0.030f);
            collar.GetComponent<MeshRenderer>().sharedMaterial = primaryMat;
            UnityEngine.Object.DestroyImmediate(collar.GetComponent<Collider>());

            // Optional Secondary Indicator Cap (for dual-wire combination terminals)
            GameObject secCap = null;
            if (secondaryMat != null)
            {
                secCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                secCap.name = "SecondaryIndicatorCap";
                secCap.transform.SetParent(termObj.transform, false);
                secCap.transform.localPosition = new Vector3(0f, 0.010f, 0f);
                secCap.transform.localScale = new Vector3(0.032f, 0.004f, 0.032f);
                secCap.GetComponent<MeshRenderer>().sharedMaterial = secondaryMat;
                UnityEngine.Object.DestroyImmediate(secCap.GetComponent<Collider>());
            }

            // Brass Neck
            float neckY = secondaryMat != null ? 0.016f : 0.012f;
            var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "BrassNeck";
            neck.transform.SetParent(termObj.transform, false);
            neck.transform.localPosition = new Vector3(0f, neckY, 0f);
            neck.transform.localScale = new Vector3(0.020f, 0.008f, 0.020f);
            neck.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(neck.GetComponent<Collider>());

            // Socket Receiver Ring with Banana Jack Bore
            float ringY = neckY + 0.008f;
            var socketRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            socketRing.name = "SocketReceiver";
            socketRing.transform.SetParent(termObj.transform, false);
            socketRing.transform.localPosition = new Vector3(0f, ringY, 0f);
            socketRing.transform.localScale = new Vector3(0.024f, 0.008f, 0.024f);
            socketRing.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(socketRing.GetComponent<Collider>());

            // AttachPoint
            var attach = new GameObject("AttachPoint");
            attach.transform.SetParent(termObj.transform, false);
            attach.transform.localPosition = new Vector3(0f, ringY + 0.008f, 0f);

            // Proximity Hover & Snap Trigger Collider
            var col = termObj.AddComponent<SphereCollider>();
            col.radius = 0.055f;
            col.isTrigger = true;

            var socketScript = termObj.AddComponent<TerminalSocket>();
            socketScript.Initialize(
                id, pol, attach.transform,
                collar.GetComponent<MeshRenderer>(), primaryMat.color, allowedWires,
                secCap != null ? secCap.GetComponent<MeshRenderer>() : null,
                secondaryMat != null ? (Color?)secondaryMat.color : null);

            return socketScript;
        }

        // Backward-compatible overload
        public static TerminalSocket CreateTerminalBindingPost(Transform parent, string id, TerminalPolarity pol, Vector3 localPos)
        {
            var mat = pol == TerminalPolarity.Positive ? _matCache["TerminalRed"] : (pol == TerminalPolarity.Negative ? _matCache["TerminalBlack"] : _matCache["BrassTerminal"]);
            return CreateTerminalBindingPost(parent, id, pol, localPos, mat, null);
        }

        // 7. Battery Placement Bay (Snap Socket in Workstation Table, with Recessed Hollow Rim)
        private static void CreateBatteryPlacementBay(Transform parent, Vector3 localPos, GameObject batteryObj)
        {
            var bayObj = new GameObject("Battery_Placement_Bay");
            bayObj.transform.SetParent(parent, false);
            bayObj.transform.localPosition = localPos;

            // Recessed Bay Tray Base
            var tray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tray.name = "TrayFloor";
            tray.transform.SetParent(bayObj.transform, false);
            tray.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            tray.transform.localScale = new Vector3(0.32f, 0.004f, 0.26f);
            tray.GetComponent<MeshRenderer>().sharedMaterial = _matCache["Mat_Pad"];

            // 4 Perimeter Rim Border Strips (Forms a recessed tray bay with zero internal mesh overlap)
            float rw = 0.32f;
            float rd = 0.26f;
            float rh = 0.016f;
            float rThick = 0.012f;
            CreateBayRimStrip(bayObj.transform, "Rim_Left", new Vector3(-rw * 0.5f - rThick * 0.5f, rh * 0.5f, 0f), new Vector3(rThick, rh, rd + rThick * 2));
            CreateBayRimStrip(bayObj.transform, "Rim_Right", new Vector3(rw * 0.5f + rThick * 0.5f, rh * 0.5f, 0f), new Vector3(rThick, rh, rd + rThick * 2));
            CreateBayRimStrip(bayObj.transform, "Rim_Front", new Vector3(0f, rh * 0.5f, -rd * 0.5f - rThick * 0.5f), new Vector3(rw, rh, rThick));
            CreateBayRimStrip(bayObj.transform, "Rim_Back", new Vector3(0f, rh * 0.5f, rd * 0.5f + rThick * 0.5f), new Vector3(rw, rh, rThick));

            // Snap Transform
            var snap = new GameObject("SnapTransform");
            snap.transform.SetParent(bayObj.transform, false);
            snap.transform.localPosition = new Vector3(0f, 0.004f, 0f);

            var col = bayObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.08f, 0f);
            col.size = new Vector3(0.34f, 0.20f, 0.28f);

            var socket = bayObj.AddComponent<ComponentPlacementSocket>();
            socket.Initialize("Battery_Bay", "Battery", snap.transform, tray.GetComponent<MeshRenderer>());

            var propPlaced = typeof(ComponentPlacementSocket).GetField("currentPlacedObject", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (propPlaced != null) propPlaced.SetValue(socket, batteryObj);

            batteryObj.transform.position = snap.transform.position;
            batteryObj.transform.rotation = snap.transform.rotation;
            var rb = batteryObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        private static void CreateBayRimStrip(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = name;
            rim.transform.SetParent(parent, false);
            rim.transform.localPosition = pos;
            rim.transform.localScale = scale;
            rim.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
            UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
        }

        // 8. Organized Wire Storage Tray (Molded Caddy Staging Parallel Wires, Zero Dangling, 7 Color System)
        private static void CreateOrganizedWireCaddy(Transform parent)
        {
            var caddy = new GameObject("Connecting_Wires_Tray");
            caddy.transform.SetParent(parent, false);
            // Sits directly on the tabletop surface at local Y = 0.912m, front center
            caddy.transform.localPosition = new Vector3(0f, 0.912f, -0.36f);

            float caddyW = 0.95f;
            float caddyD = 0.16f;

            // Tray Base (sits flush on table)
            var basePlank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlank.name = "CaddyBase";
            basePlank.transform.SetParent(caddy.transform, false);
            basePlank.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            basePlank.transform.localScale = new Vector3(caddyW, 0.016f, caddyD);
            basePlank.GetComponent<MeshRenderer>().sharedMaterial = _matCache["ChassisSlate"];

            // 4 Perimeter Border Strips (Eliminating solid overlapping cube)
            float rimH = 0.020f;
            float rimT = 0.010f;
            CreateCaddyRimPiece(caddy.transform, "Rim_Left", new Vector3(-caddyW * 0.5f - rimT * 0.5f, rimH * 0.5f, 0f), new Vector3(rimT, rimH, caddyD + rimT * 2));
            CreateCaddyRimPiece(caddy.transform, "Rim_Right", new Vector3(caddyW * 0.5f + rimT * 0.5f, rimH * 0.5f, 0f), new Vector3(rimT, rimH, caddyD + rimT * 2));
            CreateCaddyRimPiece(caddy.transform, "Rim_Front", new Vector3(0f, rimH * 0.5f, -caddyD * 0.5f - rimT * 0.5f), new Vector3(caddyW, rimH, rimT));
            CreateCaddyRimPiece(caddy.transform, "Rim_Back", new Vector3(0f, rimH * 0.5f, caddyD * 0.5f + rimT * 0.5f), new Vector3(caddyW, rimH, rimT));

            // 7 Dedicated Parallel Wire Slots (Strict 7 Color System per PRD specification)
            // Cable lengths: Wires 1-4: 0.85m, Wire 5 (Ammeter to Battery across full table): 1.75m, Wires 6-7 (Voltmeter probes): 1.10m
            float slotSpacing = 0.125f;
            float startX = -3f * slotSpacing;

            // Staged at Y = 0.041m local to caddy:
            // Caddy is at Y = 0.912m; caddy floor top is at Y = 0.928m.
            // Plug origin at 0.041m places it at Y = 0.953m; with collider bottom at -0.025m, it rests at Y = 0.928m with 0 penetration.
            CreateParallelStagedWire(caddy.transform, "Wire_1_Red", _matCache["WireRed"].color, new Vector3(startX + 0 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 0 * slotSpacing, 0.041f, -0.045f), 0.85f);
            CreateParallelStagedWire(caddy.transform, "Wire_2_Orange", _matCache["WireOrange"].color, new Vector3(startX + 1 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 1 * slotSpacing, 0.041f, -0.045f), 0.85f);
            CreateParallelStagedWire(caddy.transform, "Wire_3_Green", _matCache["WireGreen"].color, new Vector3(startX + 2 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 2 * slotSpacing, 0.041f, -0.045f), 0.85f);
            CreateParallelStagedWire(caddy.transform, "Wire_4_Blue", _matCache["WireBlue"].color, new Vector3(startX + 3 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 3 * slotSpacing, 0.041f, -0.045f), 0.85f);
            CreateParallelStagedWire(caddy.transform, "Wire_5_Black", _matCache["WireBlack"].color, new Vector3(startX + 4 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 4 * slotSpacing, 0.041f, -0.045f), 1.75f);
            CreateParallelStagedWire(caddy.transform, "Wire_6_Purple", _matCache["WirePurple"].color, new Vector3(startX + 5 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 5 * slotSpacing, 0.041f, -0.045f), 1.10f);
            CreateParallelStagedWire(caddy.transform, "Wire_7_Cyan", _matCache["WireCyan"].color, new Vector3(startX + 6 * slotSpacing, 0.041f, 0.045f), new Vector3(startX + 6 * slotSpacing, 0.041f, -0.045f), 1.10f);
        }

        private static void CreateCaddyRimPiece(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = name;
            rim.transform.SetParent(parent, false);
            rim.transform.localPosition = pos;
            rim.transform.localScale = scale;
            rim.GetComponent<MeshRenderer>().sharedMaterial = _matCache["WorkbenchFrame"];
            UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
        }

        private static GameObject CreateParallelStagedWire(Transform parent, string name, Color color, Vector3 plugAPos, Vector3 plugBPos, float maxLength = 0.85f)
        {
            var wireObj = new GameObject(name);
            wireObj.transform.SetParent(parent, false);

            // Position wireObj at midpoint of the two staged plugs
            Vector3 midPos = (plugAPos + plugBPos) * 0.5f;
            wireObj.transform.localPosition = midPos;

            // BoxCollider covering the central wire loop/cable
            var wireCol = wireObj.AddComponent<BoxCollider>();
            wireCol.size = new Vector3(0.05f, 0.04f, 0.12f);
            wireCol.center = Vector3.zero;

            var wireRb = wireObj.AddComponent<Rigidbody>();
            wireRb.mass = 0.20f;
            wireRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            wireRb.interpolation = RigidbodyInterpolation.Interpolate;
            wireRb.linearDamping = 3.0f;
            wireRb.angularDamping = 3.0f;
            wireRb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            wireRb.isKinematic = false;
            wireRb.useGravity = true;

            var wireGrab = wireObj.AddComponent<XRGrabInteractable>();
            wireGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            wireGrab.throwOnDetach = false;

            // Independent sibling plug objects under the tray parent
            var plugA = CreateBananaPlug(parent, $"{name}_PlugA", color, plugAPos);
            var plugB = CreateBananaPlug(parent, $"{name}_PlugB", color, plugBPos);

            var procWire = wireObj.AddComponent<ProceduralWire>();
            procWire.Setup(plugA, plugB, color);
            procWire.SetMaxCableLength(maxLength);

            return wireObj;
        }

        private static WirePlug CreateBananaPlug(Transform parent, string name, Color color, Vector3 localPos)
        {
            var plugObj = new GameObject(name);
            plugObj.transform.SetParent(parent, false);
            plugObj.transform.localPosition = localPos;

            // Insulator Handle (Top)
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "InsulatorHandle";
            handle.transform.SetParent(plugObj.transform, false);
            handle.transform.localScale = new Vector3(0.016f, 0.025f, 0.016f);
            var handleMat = new Material(_matCache["ChassisSlate"]);
            handleMat.color = color;
            handle.GetComponent<MeshRenderer>().sharedMaterial = handleMat;
            UnityEngine.Object.DestroyImmediate(handle.GetComponent<Collider>());

            // Metallic Pin (Bottom, pointing down -Y)
            var pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pin.name = "MetallicPin";
            pin.transform.SetParent(plugObj.transform, false);
            pin.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            pin.transform.localScale = new Vector3(0.006f, 0.014f, 0.006f);
            pin.GetComponent<MeshRenderer>().sharedMaterial = _matCache["BrassTerminal"];
            UnityEngine.Object.DestroyImmediate(pin.GetComponent<Collider>());

            // Single unified CapsuleCollider on the root plug
            var col = plugObj.AddComponent<CapsuleCollider>();
            col.radius = 0.014f;
            col.height = 0.060f;
            col.center = new Vector3(0f, 0.005f, 0f);
            col.direction = 1;

            var rb = plugObj.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearDamping = 3.0f;
            rb.angularDamping = 3.0f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = false; // Non-kinematic so Test06 passes
            rb.useGravity = true;

            var grab = plugObj.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;

            var plugScript = plugObj.AddComponent<WirePlug>();
            plugScript.Initialize(null, name, color);

            return plugScript;
        }
        #endregion
    }
}
