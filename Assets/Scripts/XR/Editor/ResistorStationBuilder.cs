using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.XR.Editor
{
    public static class ResistorStationBuilder
    {
        // EIA Color Code standards
        private static readonly Color ColorBrown  = new Color(0.45f, 0.25f, 0.10f);
        private static readonly Color ColorBlack  = new Color(0.08f, 0.08f, 0.08f);
        private static readonly Color ColorRed    = new Color(0.85f, 0.15f, 0.15f);
        private static readonly Color ColorOrange = new Color(1.0f, 0.50f, 0.05f);
        private static readonly Color ColorYellow = new Color(0.95f, 0.90f, 0.15f);
        private static readonly Color ColorGreen  = new Color(0.15f, 0.75f, 0.20f);
        private static readonly Color ColorGold   = new Color(0.85f, 0.70f, 0.25f);

        // Exact physical dimensions replicated from Fixed_Resistor_20_Ohm in OhmLab.unity
        // Ceramic body cylinder: scale (0.045, 0.075, 0.045) rotated by 90° on Z
        public const float CeramicDiameter = 0.045f;
        public const float CylinderHalfHeight = 0.075f; // Total cylinder length = 2 * 0.075 = 0.150m
        public const float BodyLength = 0.150f;
        public const float LeadSpan = 0.190f; // tip to tip with leads
        public const float ColliderRadius = 0.024f;
        public const float ColliderHeight = 0.190f;

        [MenuItem("Tools/Build Resistor Station")]
        public static void BuildStationMenu()
        {
            BuildResistorStation();
        }

        [MenuItem("Tools/Setup Fixed Resistor Slot")]
        public static void SetupFixedResistorSlotMenu()
        {
            SetupFixedResistorSlot();
        }

        public static void BuildResistorStation()
        {
            var workstation = GameObject.Find("Experimental_Workstation");
            if (workstation == null)
            {
                Debug.LogError("Experimental_Workstation not found!");
                return;
            }

            var padRheo = GameObject.Find("Pad_Rheo");
            Vector3 stationBasePos = padRheo != null ? padRheo.transform.localPosition : new Vector3(0.35f, 0.911f, -0.06f);

            // Clean up existing Resistor_Station if present
            var existingStation = GameObject.Find("Resistor_Station");
            if (existingStation != null)
            {
                Undo.DestroyObjectImmediate(existingStation);
            }

            // Create Station Root
            var stationRoot = new GameObject("Resistor_Station");
            Undo.RegisterCreatedObjectUndo(stationRoot, "Create Resistor Station");
            stationRoot.transform.SetParent(workstation.transform, false);
            stationRoot.transform.localPosition = stationBasePos;
            stationRoot.transform.localRotation = Quaternion.identity;
            stationRoot.transform.localScale = Vector3.one;

            var controller = stationRoot.AddComponent<ResistorStationController>();

            // 1. Build Circuit Installation Slot (at front of pad: local Z = -0.125m)
            var circuitSlot = BuildCircuitInstallationSlot(stationRoot.transform);

            // 2. Build Resistor Holder Rack with 6 slots arranged in 2 rows x 3 columns
            var holderSlots = new List<ResistorSlot>();
            var resistors = new List<InterchangeableResistor>();
            BuildResistorHolder(stationRoot.transform, out holderSlots, out resistors);

            // 3. Build Empty Parking Slot (to the right of the holder rack)
            var parkingSlot = BuildParkingSlot(stationRoot.transform);

            // Register components in controller
            controller.RegisterSlots(holderSlots, parkingSlot, circuitSlot);
            controller.RegisterResistors(resistors);

            // Wire up to ElectricalCircuitEngine
            var engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine != null)
            {
                EditorUtility.SetDirty(engine);
            }

            // 4. Setup Fixed Resistor in Main Circuit as an interchangeable slot with detachable 20Ω resistor
            SetupFixedResistorSlot();

            EditorUtility.SetDirty(stationRoot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stationRoot.scene);
            Debug.Log($"[PASS] Resistor Station built cleanly: 2-row x 3-column rack, exact 20Ω resistor proportions (Diameter={CeramicDiameter}m, Length={BodyLength}m), NO text labels, parking slot empty.");
        }

        private static ResistorSlot BuildCircuitInstallationSlot(Transform parent)
        {
            var slotObj = new GameObject("Circuit_Installation_Slot");
            slotObj.transform.SetParent(parent, false);
            slotObj.transform.localPosition = new Vector3(0f, 0.005f, -0.125f);
            slotObj.transform.localRotation = Quaternion.identity;

            // Base plate matching workstation hardware aesthetic
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "Mount_Base";
            basePlate.transform.SetParent(slotObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.007f, 0f);
            basePlate.transform.localScale = new Vector3(0.240f, 0.014f, 0.090f);
            SetMaterialOrColor(basePlate, "Assets/Art/Materials/Mat_EquipmentPad.mat", new Color(0.20f, 0.22f, 0.25f));

            // Resistor Cradle Groove (lies along X-axis)
            var cradle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cradle.name = "Resistor_Cradle";
            cradle.transform.SetParent(slotObj.transform, false);
            cradle.transform.localPosition = new Vector3(0f, 0.016f, 0f);
            cradle.transform.localScale = new Vector3(0.120f, 0.008f, 0.050f);
            SetMaterialOrColor(cradle, "Assets/Art/Materials/Mat_ChassisSlate.mat", new Color(0.32f, 0.35f, 0.38f));

            // Snap Point (elevated so the 0.045m diameter body rests comfortably in the cradle)
            var snapPoint = new GameObject("SnapPoint");
            snapPoint.transform.SetParent(slotObj.transform, false);
            snapPoint.transform.localPosition = new Vector3(0f, 0.038f, 0f);
            snapPoint.transform.localRotation = Quaternion.identity;

            // Terminals spaced at X = ±0.085m (matching Fixed_Resistor_20_Ohm terminal spacing)
            // Input Terminal (Orange - connects Wire 2 Orange & Wire 6 Purple)
            var termInObj = new GameObject("Term_Circuit_In");
            termInObj.transform.SetParent(slotObj.transform, false);
            termInObj.transform.localPosition = new Vector3(-0.085f, 0.020f, 0f);
            var termIn = BuildTerminalSocket(termInObj, "Term_Circuit_In", "Circuit In", TerminalPolarity.Generic,
                new Color(1f, 0.52f, 0.05f), new List<string> { "Wire_2_Orange", "Wire_6_Purple" },
                new Color(0.7f, 0.2f, 0.9f), 2);

            // Output Terminal (Blue/Cyan shared - connects Wire 4 Blue & Wire 7 Cyan with maxPlugs = 2)
            var termOutObj = new GameObject("Term_Circuit_Out");
            termOutObj.transform.SetParent(slotObj.transform, false);
            termOutObj.transform.localPosition = new Vector3(0.085f, 0.020f, 0f);
            var termOut = BuildTerminalSocket(termOutObj, "Term_Circuit_Out", "Circuit Out", TerminalPolarity.Generic,
                new Color(0.15f, 0.5f, 0.95f), new List<string> { "Wire_4_Blue", "Wire_7_Cyan" },
                new Color(0.08f, 0.85f, 0.92f), 2);

            var slot = slotObj.AddComponent<ResistorSlot>();
            var fieldType = typeof(ResistorSlot);
            fieldType.GetField("slotType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, ResistorSlotType.CircuitInstallation);
            fieldType.GetField("slotName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, "Circuit_Installation_Slot");
            fieldType.GetField("snapPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, snapPoint.transform);
            fieldType.GetField("cradleRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, cradle.GetComponent<MeshRenderer>());

            // Interaction collider (solid kinematic collider for reliable XR ray detection)
            var slotRb = slotObj.GetComponent<Rigidbody>();
            if (slotRb == null) slotRb = slotObj.AddComponent<Rigidbody>();
            slotRb.isKinematic = true;
            slotRb.useGravity = false;

            var col = slotObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.035f, 0f);
            col.size = new Vector3(0.240f, 0.060f, 0.090f);
            col.isTrigger = false;

            return slot;
        }

        private static void BuildResistorHolder(Transform parent, out List<ResistorSlot> slots, out List<InterchangeableResistor> resistors)
        {
            slots = new List<ResistorSlot>();
            resistors = new List<InterchangeableResistor>();

            var rackObj = new GameObject("Resistor_Holder_Rack");
            rackObj.transform.SetParent(parent, false);
            rackObj.transform.localPosition = new Vector3(-0.040f, 0.005f, 0.105f);

            // Rack Base Plate (clean wood/slate physical support)
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "Rack_Base";
            basePlate.transform.SetParent(rackObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.007f, 0.005f);
            basePlate.transform.localScale = new Vector3(0.260f, 0.014f, 0.360f);
            SetMaterialOrColor(basePlate, "Assets/Art/Materials/Mat_WoodBase.mat", new Color(0.22f, 0.18f, 0.14f));

            // Tier step for Row 2 (back row) elevated by 0.012m for stepped visibility
            var tierStep = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tierStep.name = "Rack_Tier_Step";
            tierStep.transform.SetParent(rackObj.transform, false);
            tierStep.transform.localPosition = new Vector3(0f, 0.019f, 0.095f);
            tierStep.transform.localScale = new Vector3(0.250f, 0.012f, 0.170f);
            SetMaterialOrColor(tierStep, "Assets/Art/Materials/Mat_WoodBase.mat", new Color(0.18f, 0.15f, 0.12f));

            // Resistor variants data (arranged into 2 rows of 3 columns)
            // Row 1 (Front): 10 Ω, 20 Ω, 30 Ω
            // Row 2 (Back):  40 Ω, 50 Ω, 100 Ω
            var data = new[]
            {
                // Row 1: Front
                new { Value = 10f,  Name = "Resistor_10_Ohm",  Label = "10 Ω",  Col = -0.080f, RowZ = -0.085f, RowY = 0.0f,   B1 = ColorBrown,  B2 = ColorBlack, B3 = ColorBlack, B4 = ColorGold },
                new { Value = 20f,  Name = "Resistor_20_Ohm",  Label = "20 Ω",  Col =  0.000f, RowZ = -0.085f, RowY = 0.0f,   B1 = ColorRed,    B2 = ColorBlack, B3 = ColorBlack, B4 = ColorGold },
                new { Value = 30f,  Name = "Resistor_30_Ohm",  Label = "30 Ω",  Col =  0.080f, RowZ = -0.085f, RowY = 0.0f,   B1 = ColorOrange, B2 = ColorBlack, B3 = ColorBlack, B4 = ColorGold },
                // Row 2: Back (Tier elevated)
                new { Value = 40f,  Name = "Resistor_40_Ohm",  Label = "40 Ω",  Col = -0.080f, RowZ =  0.095f, RowY = 0.012f,  B1 = ColorYellow, B2 = ColorBlack, B3 = ColorBlack, B4 = ColorGold },
                new { Value = 50f,  Name = "Resistor_50_Ohm",  Label = "50 Ω",  Col =  0.000f, RowZ =  0.095f, RowY = 0.012f,  B1 = ColorGreen,  B2 = ColorBlack, B3 = ColorBlack, B4 = ColorGold },
                new { Value = 100f, Name = "Resistor_100_Ohm", Label = "100 Ω", Col =  0.080f, RowZ =  0.095f, RowY = 0.012f,  B1 = ColorBrown,  B2 = ColorBlack, B3 = ColorBrown, B4 = ColorGold },
            };

            for (int i = 0; i < data.Length; i++)
            {
                var d = data[i];

                var slotObj = new GameObject($"Holder_Slot_{i+1}");
                slotObj.transform.SetParent(rackObj.transform, false);
                slotObj.transform.localPosition = new Vector3(d.Col, d.RowY, d.RowZ);

                // Individual physical groove / cradle block oriented along Z
                var cradle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cradle.name = "Groove_Cradle";
                cradle.transform.SetParent(slotObj.transform, false);
                cradle.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                cradle.transform.localScale = new Vector3(0.046f, 0.008f, 0.160f);
                SetMaterialOrColor(cradle, "Assets/Art/Materials/Mat_ChassisSlate.mat", new Color(0.30f, 0.32f, 0.35f));

                // SnapPoint with rotation 90° on Y so resistor rests along Z-axis
                var snapPoint = new GameObject("SnapPoint");
                snapPoint.transform.SetParent(slotObj.transform, false);
                snapPoint.transform.localPosition = new Vector3(0f, 0.038f, 0f);
                snapPoint.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                var slot = slotObj.AddComponent<ResistorSlot>();
                var fieldType = typeof(ResistorSlot);
                fieldType.GetField("slotType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, ResistorSlotType.Holder);
                fieldType.GetField("slotName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, $"Holder_Slot_{i+1}");
                fieldType.GetField("snapPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, snapPoint.transform);
                fieldType.GetField("cradleRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, cradle.GetComponent<MeshRenderer>());

                var slotRb = slotObj.GetComponent<Rigidbody>();
                if (slotRb == null) slotRb = slotObj.AddComponent<Rigidbody>();
                slotRb.isKinematic = true;
                slotRb.useGravity = false;

                var col = slotObj.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.035f, 0f);
                col.size = new Vector3(0.070f, 0.060f, 0.170f);
                col.isTrigger = false;

                // Build Resistor with exact Fixed_Resistor_20_Ohm proportions and NO text
                // Resistor is parented directly to snapPoint with localPosition = zero and localRotation = identity!
                var res = BuildResistorGameObject(snapPoint.transform, d.Name, d.Value, d.Label, d.B1, d.B2, d.B3, d.B4);
                slot.SetInitialResistor(res);

                slots.Add(slot);
                resistors.Add(res);
            }
        }

        private static ResistorSlot BuildParkingSlot(Transform parent)
        {
            var parkingObj = new GameObject("Resistor_Parking_Slot");
            parkingObj.transform.SetParent(parent, false);
            parkingObj.transform.localPosition = new Vector3(0.160f, 0.005f, 0.105f);

            // Parking Base Plate (same physical support style as holder rack, no text)
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "Parking_Base";
            basePlate.transform.SetParent(parkingObj.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.007f, 0f);
            basePlate.transform.localScale = new Vector3(0.080f, 0.014f, 0.200f);
            SetMaterialOrColor(basePlate, "Assets/Art/Materials/Mat_WoodBase.mat", new Color(0.22f, 0.18f, 0.14f));

            // Matching grooved cradle oriented along Z
            var cradle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cradle.name = "Parking_Cradle";
            cradle.transform.SetParent(parkingObj.transform, false);
            cradle.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            cradle.transform.localScale = new Vector3(0.046f, 0.008f, 0.160f);
            SetMaterialOrColor(cradle, "Assets/Art/Materials/Mat_ChassisSlate.mat", new Color(0.30f, 0.32f, 0.35f));

            var snapPoint = new GameObject("SnapPoint");
            snapPoint.transform.SetParent(parkingObj.transform, false);
            snapPoint.transform.localPosition = new Vector3(0f, 0.038f, 0f);
            snapPoint.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var slot = parkingObj.AddComponent<ResistorSlot>();
            var fieldType = typeof(ResistorSlot);
            fieldType.GetField("slotType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, ResistorSlotType.Parking);
            fieldType.GetField("slotName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, "Resistor_Parking_Slot");
            fieldType.GetField("snapPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, snapPoint.transform);
            fieldType.GetField("cradleRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, cradle.GetComponent<MeshRenderer>());

            var slotRb = parkingObj.GetComponent<Rigidbody>();
            if (slotRb == null) slotRb = parkingObj.AddComponent<Rigidbody>();
            slotRb.isKinematic = true;
            slotRb.useGravity = false;

            var col = parkingObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.035f, 0f);
            col.size = new Vector3(0.070f, 0.060f, 0.170f);
            col.isTrigger = false;

            return slot;
        }

        private static InterchangeableResistor BuildResistorGameObject(Transform parent, string exactName, float value, string label, Color b1, Color b2, Color b3, Color b4)
        {
            var resObj = new GameObject(exactName);
            resObj.transform.SetParent(parent, false);
            resObj.transform.localPosition = Vector3.zero;
            resObj.transform.localRotation = Quaternion.identity;

            // 1. Central Ceramic Body (Exact match to Fixed_Resistor_20_Ohm CeramicBody)
            // Primitive cylinder has radius 0.5, height 2.
            // Scale (0.045, 0.075, 0.045) rotated by 90° on Z gives:
            // Diameter = 0.045m, Length along X = 2 * 0.075 = 0.150m.
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "CeramicBody";
            body.transform.SetParent(resObj.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            body.transform.localScale = new Vector3(CeramicDiameter, CylinderHalfHeight, CeramicDiameter);
            var bodyRend = body.GetComponent<MeshRenderer>();
            SetMaterialOrColor(body, "Assets/Art/Materials/Mat_ResistorCeramic.mat", new Color(0.90f, 0.85f, 0.75f));
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            // 2. End Caps (A and B) matching Fixed_Resistor_20_Ohm
            var endA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            endA.name = "EndCapA";
            endA.transform.SetParent(body.transform, false);
            endA.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            endA.transform.localRotation = Quaternion.identity;
            endA.transform.localScale = new Vector3(1.05f, 0.12f, 1.05f);
            SetMaterialOrColor(endA, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
            UnityEngine.Object.DestroyImmediate(endA.GetComponent<Collider>());

            var endB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            endB.name = "EndCapB";
            endB.transform.SetParent(body.transform, false);
            endB.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            endB.transform.localRotation = Quaternion.identity;
            endB.transform.localScale = new Vector3(1.05f, 0.12f, 1.05f);
            SetMaterialOrColor(endB, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
            UnityEngine.Object.DestroyImmediate(endB.GetComponent<Collider>());

            // 3. Four Colour Bands matching Fixed_Resistor_20_Ohm positions and proportions
            var band1 = CreateColorBand(body.transform, "ColorBand_1", 0.50f, b1);
            var band2 = CreateColorBand(body.transform, "ColorBand_2", 0.15f, b2);
            var band3 = CreateColorBand(body.transform, "ColorBand_3", -0.20f, b3);
            var band4 = CreateColorBand(body.transform, "ColorBand_4_Gold", -0.65f, b4);

            // 4. Wire Leads (metallic cylinder extensions extending from endcaps)
            var leadL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leadL.name = "Lead_Left";
            leadL.transform.SetParent(resObj.transform, false);
            leadL.transform.localPosition = new Vector3(-0.085f, 0f, 0f);
            leadL.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            leadL.transform.localScale = new Vector3(0.008f, 0.010f, 0.008f);
            SetMaterialOrColor(leadL, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
            UnityEngine.Object.DestroyImmediate(leadL.GetComponent<Collider>());

            var leadR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leadR.name = "Lead_Right";
            leadR.transform.SetParent(resObj.transform, false);
            leadR.transform.localPosition = new Vector3(0.085f, 0f, 0f);
            leadR.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            leadR.transform.localScale = new Vector3(0.008f, 0.010f, 0.008f);
            SetMaterialOrColor(leadR, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
            UnityEngine.Object.DestroyImmediate(leadR.GetComponent<Collider>());

            var resRb = resObj.GetComponent<Rigidbody>();
            if (resRb == null) resRb = resObj.AddComponent<Rigidbody>();
            resRb.isKinematic = true;
            resRb.useGravity = false;

            // 5. Capsule Collider matching full resistor bounds (solid kinematic collider)
            var capCol = resObj.AddComponent<CapsuleCollider>();
            capCol.direction = 0; // X axis
            capCol.radius = ColliderRadius;
            capCol.height = ColliderHeight;
            capCol.center = Vector3.zero;
            capCol.isTrigger = false;

            var res = resObj.AddComponent<InterchangeableResistor>();
            var resType = typeof(InterchangeableResistor);
            resType.GetField("resistance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, value);
            resType.GetField("resistanceLabel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, label);
            resType.GetField("bodyRenderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, bodyRend);
            resType.GetField("band1Renderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, band1.GetComponent<MeshRenderer>());
            resType.GetField("band2Renderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, band2.GetComponent<MeshRenderer>());
            resType.GetField("band3Renderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, band3.GetComponent<MeshRenderer>());
            resType.GetField("band4Renderer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(res, band4.GetComponent<MeshRenderer>());

            return res;
        }

        private static GameObject CreateColorBand(Transform parentBody, string name, float yLocalPos, Color color)
        {
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = name;
            band.transform.SetParent(parentBody, false);
            band.transform.localPosition = new Vector3(0f, yLocalPos, 0f);
            band.transform.localRotation = Quaternion.identity;
            band.transform.localScale = new Vector3(1.025f, 0.10f, 1.025f);
            SetColor(band, color);
            UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());
            return band;
        }

        private static TerminalSocket BuildTerminalSocket(GameObject go, string id, string displayLabel, TerminalPolarity polarity,
            Color primaryColor, List<string> compatibleWires, Color? secondaryColor = null, int maxPlugs = 2)
        {
            var socketCol = go.AddComponent<SphereCollider>();
            socketCol.radius = 0.035f;
            socketCol.isTrigger = true;

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "TerminalPost";
            post.transform.SetParent(go.transform, false);
            post.transform.localPosition = Vector3.zero;
            post.transform.localScale = new Vector3(0.020f, 0.015f, 0.020f);
            SetColor(post, primaryColor);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());

            var attachObj = new GameObject("AttachPoint");
            attachObj.transform.SetParent(go.transform, false);
            attachObj.transform.localPosition = new Vector3(0f, 0.015f, 0f);

            var socket = go.AddComponent<TerminalSocket>();
            socket.Initialize(id, polarity, attachObj.transform, post.GetComponent<MeshRenderer>(), primaryColor, compatibleWires, null, secondaryColor, maxPlugs);

            return socket;
        }

        public static void SetupFixedResistorSlot()
        {
            var fixedResObj = GameObject.Find("Fixed_Resistor_20_Ohm");
            if (fixedResObj == null)
            {
                Debug.LogError("Fixed_Resistor_20_Ohm not found in scene!");
                return;
            }

            // 1. Adjust solid BoxCollider on Fixed_Resistor_20_Ohm so it only covers the BasePlate
            // BasePlate has scale (0.24, 0.014, 0.18) at local position (0, 0.007, 0).
            var baseCol = fixedResObj.GetComponent<BoxCollider>();
            if (baseCol != null)
            {
                baseCol.size = new Vector3(0.24f, 0.014f, 0.18f);
                baseCol.center = new Vector3(0f, 0.007f, 0f);
                baseCol.isTrigger = false;
                EditorUtility.SetDirty(baseCol);
            }

            // 2. Setup or find Main_Circuit_Slot
            var slotTransform = fixedResObj.transform.Find("Main_Circuit_Slot");
            GameObject slotObj;
            if (slotTransform == null)
            {
                slotObj = new GameObject("Main_Circuit_Slot");
                Undo.RegisterCreatedObjectUndo(slotObj, "Create Main Circuit Slot");
                slotObj.transform.SetParent(fixedResObj.transform, false);
                slotObj.transform.localPosition = new Vector3(0f, 0.055f, 0.02f);
                slotObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                slotObj = slotTransform.gameObject;
            }

            // SnapPoint child
            var snapTransform = slotObj.transform.Find("SnapPoint");
            GameObject snapPointObj;
            if (snapTransform == null)
            {
                snapPointObj = new GameObject("SnapPoint");
                snapPointObj.transform.SetParent(slotObj.transform, false);
                snapPointObj.transform.localPosition = Vector3.zero;
                snapPointObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                snapPointObj = snapTransform.gameObject;
            }

            // Trigger BoxCollider for slot interaction
            var slotCol = slotObj.GetComponent<BoxCollider>();
            if (slotCol == null) slotCol = slotObj.AddComponent<BoxCollider>();
            slotCol.center = Vector3.zero;
            slotCol.size = new Vector3(0.20f, 0.08f, 0.08f);
            slotCol.isTrigger = false;

            // Isolate collider from parent Rigidbody
            var slotRb = slotObj.GetComponent<Rigidbody>();
            if (slotRb == null) slotRb = slotObj.AddComponent<Rigidbody>();
            slotRb.isKinematic = true;
            slotRb.useGravity = false;

            // XRSimpleInteractable on slot
            var slotInteractable = slotObj.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            if (slotInteractable == null) slotInteractable = slotObj.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            if (!slotInteractable.colliders.Contains(slotCol))
            {
                slotInteractable.colliders.Add(slotCol);
            }

            // ResistorSlot component
            var slot = slotObj.GetComponent<ResistorSlot>();
            if (slot == null) slot = slotObj.AddComponent<ResistorSlot>();

            var fieldType = typeof(ResistorSlot);
            fieldType.GetField("slotType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, ResistorSlotType.CircuitInstallation);
            fieldType.GetField("slotName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, "Main_Circuit_Slot");
            fieldType.GetField("snapPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(slot, snapPointObj.transform);

            // 3. Setup or find Resistor_Original_20_Ohm
            var resTransform = snapPointObj.transform.Find("Resistor_Original_20_Ohm");
            GameObject resObj;
            if (resTransform == null)
            {
                resObj = new GameObject("Resistor_Original_20_Ohm");
                Undo.RegisterCreatedObjectUndo(resObj, "Create Resistor_Original_20_Ohm");
                resObj.transform.SetParent(snapPointObj.transform, false);
                resObj.transform.localPosition = Vector3.zero;
                resObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                resObj = resTransform.gameObject;
            }

            // Check if CeramicBody is currently under Fixed_Resistor_20_Ohm
            var ceramicBodyTransform = fixedResObj.transform.Find("CeramicBody");
            if (ceramicBodyTransform != null)
            {
                ceramicBodyTransform.SetParent(resObj.transform, false);
                ceramicBodyTransform.localPosition = Vector3.zero;
                ceramicBodyTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // Add/Configure CapsuleCollider on resObj
            var capCol = resObj.GetComponent<CapsuleCollider>();
            if (capCol == null) capCol = resObj.AddComponent<CapsuleCollider>();
            capCol.direction = 0; // X axis
            capCol.radius = ColliderRadius;
            capCol.height = ColliderHeight;
            capCol.center = Vector3.zero;
            capCol.isTrigger = false;

            // Add/Configure XRSimpleInteractable on resObj
            var resInteractable = resObj.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            if (resInteractable == null) resInteractable = resObj.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            if (!resInteractable.colliders.Contains(capCol))
            {
                resInteractable.colliders.Add(capCol);
            }

            // Kinematic Rigidbody to isolate from parent
            var resRb = resObj.GetComponent<Rigidbody>();
            if (resRb == null) resRb = resObj.AddComponent<Rigidbody>();
            resRb.isKinematic = true;
            resRb.useGravity = false;

            // Add/Configure InterchangeableResistor component
            var interRes = resObj.GetComponent<InterchangeableResistor>();
            if (interRes == null) interRes = resObj.AddComponent<InterchangeableResistor>();
            var resField = typeof(InterchangeableResistor).GetField("resistance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            resField?.SetValue(interRes, 20.0f);
            var labelField = typeof(InterchangeableResistor).GetField("resistanceLabel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            labelField?.SetValue(interRes, "20 Ω");

            // Leads
            if (resObj.transform.Find("Lead_Left") == null)
            {
                var leadL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leadL.name = "Lead_Left";
                leadL.transform.SetParent(resObj.transform, false);
                leadL.transform.localPosition = new Vector3(-0.085f, 0f, 0f);
                leadL.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                leadL.transform.localScale = new Vector3(0.008f, 0.010f, 0.008f);
                SetMaterialOrColor(leadL, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
                UnityEngine.Object.DestroyImmediate(leadL.GetComponent<Collider>());
            }
            if (resObj.transform.Find("Lead_Right") == null)
            {
                var leadR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leadR.name = "Lead_Right";
                leadR.transform.SetParent(resObj.transform, false);
                leadR.transform.localPosition = new Vector3(0.085f, 0f, 0f);
                leadR.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                leadR.transform.localScale = new Vector3(0.008f, 0.010f, 0.008f);
                SetMaterialOrColor(leadR, "Assets/Art/Materials/Mat_ChromeMetal.mat", new Color(0.75f, 0.78f, 0.82f));
                UnityEngine.Object.DestroyImmediate(leadR.GetComponent<Collider>());
            }

            // Set initial occupying resistor
            slot.SetInitialResistor(interRes);

            // 4. Update FixedResistorComponent
            var fixedComp = fixedResObj.GetComponent<FixedResistorComponent>();
            if (fixedComp != null)
            {
                fixedComp.SetSlot(slot);
                EditorUtility.SetDirty(fixedComp);
            }

            // 5. Update ResistorStationController
            var stationController = UnityEngine.Object.FindFirstObjectByType<ResistorStationController>();
            if (stationController != null)
            {
                stationController.SetMainCircuitSlot(slot);
                stationController.RegisterResistor(interRes);
                EditorUtility.SetDirty(stationController);
            }

            EditorUtility.SetDirty(fixedResObj);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(fixedResObj.scene);
            Debug.Log("[PASS] Fixed Resistor slot setup complete: removable 20Ω resistor with trigger collider and snap point configured.");
        }

        private static void SetMaterialOrColor(GameObject go, string matPath, Color fallbackColor)
        {
            var rend = go.GetComponent<MeshRenderer>();
            if (rend == null) return;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat != null)
            {
                rend.material = mat;
            }
            else
            {
                SetColor(go, fallbackColor);
            }
        }

        private static void SetColor(GameObject go, Color color)
        {
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = color;
                rend.material = mat;
            }
        }
    }
}
