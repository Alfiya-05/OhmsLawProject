using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Education
{
    public class ExperimentManager : MonoBehaviour
    {
        public static ExperimentManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private LiveGraphDisplay liveGraph;
        [SerializeField] private MeasurementTableDisplay measurementTable;
        [SerializeField] private RecordButtonDesk deskRecordButton;
        [SerializeField] private ElectricalCircuitEngine circuitEngine;

        public LiveGraphDisplay LiveGraph => liveGraph;
        public MeasurementTableDisplay MeasurementTable => measurementTable;
        public IReadOnlyList<ExperimentMeasurement> Measurements => (liveGraph != null) ? liveGraph.RecordedMeasurements : _fallbackMeasurements;
        public int MeasurementCount => (liveGraph != null) ? liveGraph.PointCount : _fallbackMeasurements.Count;
        public bool IsExperimentComplete => MeasurementCount >= 3;

        public event Action<ExperimentMeasurement> OnMeasurementRecorded;
        public event Action OnMeasurementsCleared;
        public event Action OnExperimentCompleted;

        private readonly List<ExperimentMeasurement> _fallbackMeasurements = new List<ExperimentMeasurement>();
        private bool _wasCompleted = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            Initialize();
        }

        public void Initialize()
        {
            ResolveReferences();
            EnsureEventSystemAndCamera();
            EnsureVoiceGuide();
            SetupWhiteboardMeasurementTable();
            SetupDeskTablet();
            SetupDeskButtonLabel();
            SubscribeEvents();
        }

        private void EnsureVoiceGuide()
        {
            var guide = VoiceGuidedExperimentController.Instance ?? UnityEngine.Object.FindFirstObjectByType<VoiceGuidedExperimentController>();
            if (guide == null)
            {
                guide = gameObject.AddComponent<VoiceGuidedExperimentController>();
            }
            guide.Initialize();
        }

        private void EnsureEventSystemAndCamera()
        {
            var es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esObj = new GameObject("XR_EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<XRUIInputModule>();
                Debug.Log("[ExperimentManager] Created runtime XR_EventSystem with XRUIInputModule.");
            }
            else
            {
                var xrModule = es.GetComponent<XRUIInputModule>();
                if (xrModule == null)
                {
                    es.gameObject.AddComponent<XRUIInputModule>();
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = GameObject.FindWithTag("MainCamera");
                if (camObj != null) mainCam = camObj.GetComponent<Camera>();
            }
            if (mainCam == null)
            {
                mainCam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            }

            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c.renderMode == RenderMode.WorldSpace)
                {
                    if (c.worldCamera == null && mainCam != null)
                    {
                        c.worldCamera = mainCam;
                    }
                    var gr = c.GetComponent<GraphicRaycaster>();
                    if (gr != null)
                    {
                        gr.ignoreReversedGraphics = false;
                    }
                }
            }
        }

        private void Start()
        {
            ResolveReferences();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            UnsubscribeEvents();
        }

        private void ResolveReferences()
        {
            if (circuitEngine == null)
            {
                circuitEngine = ElectricalCircuitEngine.Instance;
                if (circuitEngine == null) circuitEngine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            }

            if (liveGraph == null)
            {
                liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
            }

            if (measurementTable == null)
            {
                measurementTable = UnityEngine.Object.FindFirstObjectByType<MeasurementTableDisplay>();
            }

            if (deskRecordButton == null)
            {
                deskRecordButton = UnityEngine.Object.FindFirstObjectByType<RecordButtonDesk>();
            }
        }

        private void SubscribeEvents()
        {
            if (liveGraph != null)
            {
                liveGraph.OnExperimentMeasurementRecorded += HandleMeasurementRecorded;
                liveGraph.OnGraphCleared += HandleGraphCleared;
            }
        }

        private void UnsubscribeEvents()
        {
            if (liveGraph != null)
            {
                liveGraph.OnExperimentMeasurementRecorded -= HandleMeasurementRecorded;
                liveGraph.OnGraphCleared -= HandleGraphCleared;
            }
        }

        public bool TryRecordReading()
        {
            ResolveReferences();
            if (liveGraph != null)
            {
                return liveGraph.TryRecordCurrentMeasurement();
            }

            return false;
        }

        public void ClearMeasurements()
        {
            ResolveReferences();
            if (liveGraph != null)
            {
                liveGraph.ClearGraph();
            }
            else if (measurementTable != null)
            {
                measurementTable.ClearTable();
            }
        }

        private void HandleMeasurementRecorded(ExperimentMeasurement m)
        {
            OnMeasurementRecorded?.Invoke(m);

            if (MeasurementCount >= 3 && !_wasCompleted)
            {
                _wasCompleted = true;
                OnExperimentCompleted?.Invoke();
                Debug.Log("[ExperimentManager] ★ Experiment Completed: 3+ valid measurements recorded! ★");
            }
        }

        private void HandleGraphCleared()
        {
            _wasCompleted = false;
            OnMeasurementsCleared?.Invoke();
        }

        private void SetupDeskButtonLabel()
        {
            if (deskRecordButton == null)
            {
                deskRecordButton = UnityEngine.Object.FindFirstObjectByType<RecordButtonDesk>();
            }

            if (deskRecordButton != null)
            {
                var existingLabel = deskRecordButton.transform.Find("Label_RecordReading");
                if (existingLabel == null)
                {
                    var labelObj = new GameObject("Label_RecordReading");
                    labelObj.transform.SetParent(deskRecordButton.transform, false);
                    labelObj.transform.localPosition = new Vector3(0f, 0.45f, 0.45f);
                    labelObj.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                    labelObj.transform.localScale = Vector3.one * 0.08f;

                    var tmp = labelObj.AddComponent<TextMeshPro>();
                    tmp.text = "Record Reading";
                    tmp.fontSize = 24;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(0.2f, 0.95f, 0.4f);
                }
            }
        }

        private void SetupWhiteboardMeasurementTable()
        {
            if (measurementTable != null) return;

            // Search for LiveGraph_Panel on Whiteboard
            var liveGraphPanel = GameObject.Find("LiveGraph_Panel");
            if (liveGraphPanel == null) return;

            var tablePanelObj = new GameObject("MeasurementTable_Panel");
            tablePanelObj.transform.SetParent(liveGraphPanel.transform, false);

            var panelRt = tablePanelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition3D = new Vector3(0f, -330f, -1f); // Shifted upward by 80 units (+12cm in world space) to clear workstation components
            panelRt.sizeDelta = new Vector2(980f, 260f);

            var bgImg = tablePanelObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.13f, 0.17f, 0.95f);
            bgImg.raycastTarget = false;

            // Title / Summary Header
            var summaryObj = new GameObject("TableSummaryText");
            summaryObj.transform.SetParent(panelRt, false);
            var sumRt = summaryObj.AddComponent<RectTransform>();
            sumRt.anchoredPosition3D = new Vector3(0f, 105f, -1f);
            sumRt.sizeDelta = new Vector2(940f, 26f);
            var sumTmp = summaryObj.AddComponent<TextMeshProUGUI>();
            sumTmp.text = "RECORDED READINGS: 0 / 3 (Minimum 3 required for completion)";
            sumTmp.fontSize = 17;
            sumTmp.fontStyle = FontStyles.Bold;
            sumTmp.alignment = TextAlignmentOptions.Center;
            sumTmp.color = new Color(1.0f, 0.85f, 0.2f);

            // Guidance Text Banner
            var guideObj = new GameObject("GuidanceBannerText");
            guideObj.transform.SetParent(panelRt, false);
            var gRt = guideObj.AddComponent<RectTransform>();
            gRt.anchoredPosition3D = new Vector3(0f, 80f, -1f);
            gRt.sizeDelta = new Vector2(940f, 22f);
            var gTmp = guideObj.AddComponent<TextMeshProUGUI>();
            gTmp.text = "Step 1: Connect series circuit and close switch to begin.";
            gTmp.fontSize = 15;
            gTmp.alignment = TextAlignmentOptions.Center;
            gTmp.color = new Color(0.3f, 0.9f, 0.4f);

            // Table Header Bar: | No. | Selected Resistor (Ω) | Current (mA) | Voltage (V) |
            var headerObj = new GameObject("TableHeaderBar");
            headerObj.transform.SetParent(panelRt, false);
            var hRt = headerObj.AddComponent<RectTransform>();
            hRt.anchoredPosition3D = new Vector3(0f, 55f, -1f);
            hRt.sizeDelta = new Vector2(940f, 26f);
            var hImg = headerObj.AddComponent<Image>();
            hImg.color = new Color(0.18f, 0.22f, 0.28f, 1.0f);

            CreateHeaderLabel(hRt, "H_No", "No.", new Vector2(-350f, 0f), 90f);
            CreateHeaderLabel(hRt, "H_Rheo", "Selected Resistor (Ω)", new Vector2(-120f, 0f), 220f);
            CreateHeaderLabel(hRt, "H_Current", "Current (mA)", new Vector2(130f, 0f), 220f);
            CreateHeaderLabel(hRt, "H_Voltage", "Voltage (V)", new Vector2(360f, 0f), 180f);

            // Rows Container
            var rowsObj = new GameObject("RowsContainer");
            rowsObj.transform.SetParent(panelRt, false);
            var rowsRt = rowsObj.AddComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 1f);
            rowsRt.anchoredPosition3D = new Vector3(0f, 40f, -1f);
            rowsRt.sizeDelta = new Vector2(940f, 100f);

            var vlg = rowsObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 3f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Completion Banner
            var compObj = new GameObject("CompletionBanner");
            compObj.transform.SetParent(panelRt, false);
            var cRt = compObj.AddComponent<RectTransform>();
            cRt.anchoredPosition3D = new Vector3(0f, 0f, -5f);
            cRt.sizeDelta = new Vector2(960f, 75f);
            var cImg = compObj.AddComponent<Image>();
            cImg.color = new Color(0.08f, 0.45f, 0.20f, 0.98f);

            var compTextObj = new GameObject("CompletionText");
            compTextObj.transform.SetParent(compObj.transform, false);
            var ctRt = compTextObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.sizeDelta = Vector2.zero;
            ctRt.anchoredPosition3D = new Vector3(0f, 0f, -1f);

            var compTmp = compTextObj.AddComponent<TextMeshProUGUI>();
            compTmp.text = "★ EXPERIMENT COMPLETE! ★\n3+ valid measurements recorded. Ohm's Law (V = I · R) verified.";
            compTmp.fontSize = 20;
            compTmp.fontStyle = FontStyles.Bold;
            compTmp.alignment = TextAlignmentOptions.Center;
            compTmp.color = Color.white;
            compObj.SetActive(false);

            // Wire up Buttons from LiveGraph_Panel
            Button recBtn = liveGraphPanel.transform.Find("RecordButton")?.GetComponent<Button>();
            Button clrBtn = liveGraphPanel.transform.Find("ClearButton")?.GetComponent<Button>();

            if (recBtn != null)
            {
                recBtn.transform.SetParent(panelRt, false);
                recBtn.transform.SetAsLastSibling();
                var rRt = recBtn.GetComponent<RectTransform>();
                rRt.anchoredPosition3D = new Vector3(-160f, -92f, -2f);
                rRt.sizeDelta = new Vector2(280f, 42f);
            }

            if (clrBtn != null)
            {
                clrBtn.transform.SetParent(panelRt, false);
                clrBtn.transform.SetAsLastSibling();
                var cBtnRt = clrBtn.GetComponent<RectTransform>();
                cBtnRt.anchoredPosition3D = new Vector3(160f, -92f, -2f);
                cBtnRt.sizeDelta = new Vector2(220f, 42f);
            }

            measurementTable = tablePanelObj.AddComponent<MeasurementTableDisplay>();
            measurementTable.Setup(panelRt, rowsRt, sumTmp, gTmp, compObj, compTmp, recBtn, clrBtn);
        }

        private void CreateHeaderLabel(Transform parent, string name, string text, Vector2 pos, float width)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1f);
            rt.sizeDelta = new Vector2(width, 28f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 17;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.85f, 0.90f, 0.95f);
        }

        private void SetupDeskTablet()
        {
            var workstation = GameObject.Find("Experimental_Workstation");
            if (workstation == null) return;

            var existingTablet = workstation.transform.Find("Lab_Measurement_Table") ?? workstation.transform.Find("Lab_Measurement_Tablet");
            if (existingTablet != null) return;

            var tabletObj = new GameObject("Lab_Measurement_Table");
            tabletObj.transform.SetParent(workstation.transform, false);
            // Placed on left side of tabletop, tilted up at 35 degrees toward the player, elevated to clear workstation components
            tabletObj.transform.localPosition = new Vector3(-0.45f, 1.10f, 0.20f);
            tabletObj.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            tabletObj.transform.localScale = Vector3.one * 0.0006f;

            var canvas = tabletObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cRt = tabletObj.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(650f, 480f);

            tabletObj.AddComponent<GraphicRaycaster>();

            var bg = tabletObj.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.16f, 0.22f, 0.96f);

            // Tablet Title
            var titleObj = new GameObject("TabletTitle");
            titleObj.transform.SetParent(tabletObj.transform, false);
            var tRt = titleObj.AddComponent<RectTransform>();
            tRt.anchoredPosition3D = new Vector3(0f, 210f, -1f);
            tRt.sizeDelta = new Vector2(620f, 40f);
            var tTmp = titleObj.AddComponent<TextMeshProUGUI>();
            tTmp.text = "OHM'S LAW MEASUREMENT LOG";
            tTmp.fontSize = 24;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = new Color(1.0f, 0.85f, 0.2f);

            // Tablet Guidance Step Text
            var gObj = new GameObject("TabletGuidance");
            gObj.transform.SetParent(tabletObj.transform, false);
            var gRt = gObj.AddComponent<RectTransform>();
            gRt.anchoredPosition3D = new Vector3(0f, 175f, -1f);
            gRt.sizeDelta = new Vector2(620f, 30f);
            var gTmp = gObj.AddComponent<TextMeshProUGUI>();
            gTmp.text = "Step 1: Connect series circuit and close switch.";
            gTmp.fontSize = 18;
            gTmp.alignment = TextAlignmentOptions.Center;
            gTmp.color = new Color(0.3f, 0.95f, 0.45f);

            // Table Header Bar: | No. | Rheostat (Ω) | Current (mA) | Voltage (V) |
            var headerObj = new GameObject("TabletHeaderBar");
            headerObj.transform.SetParent(tabletObj.transform, false);
            var hRt = headerObj.AddComponent<RectTransform>();
            hRt.anchoredPosition3D = new Vector3(0f, 135f, -1f);
            hRt.sizeDelta = new Vector2(620f, 35f);
            var hImg = headerObj.AddComponent<Image>();
            hImg.color = new Color(0.18f, 0.24f, 0.32f, 1.0f);

            CreateHeaderLabel(hRt, "TH_No", "No.", new Vector2(-230f, 0f), 70f);
            CreateHeaderLabel(hRt, "TH_Rheo", "Selected Resistor", new Vector2(-80f, 0f), 150f);
            CreateHeaderLabel(hRt, "TH_Current", "Current", new Vector2(80f, 0f), 150f);
            CreateHeaderLabel(hRt, "TH_Voltage", "Voltage", new Vector2(230f, 0f), 130f);

            // Tablet Rows Container
            var rowsObj = new GameObject("TabletRowsContainer");
            rowsObj.transform.SetParent(tabletObj.transform, false);
            var rowsRt = rowsObj.AddComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 1f);
            rowsRt.anchoredPosition3D = new Vector3(0f, 115f, -1f);
            rowsRt.sizeDelta = new Vector2(620f, 260f);

            var vlg = rowsObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 3f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Summary text at bottom
            var sObj = new GameObject("TabletSummary");
            sObj.transform.SetParent(tabletObj.transform, false);
            var sRt = sObj.AddComponent<RectTransform>();
            sRt.anchoredPosition3D = new Vector3(0f, -200f, -1f);
            sRt.sizeDelta = new Vector2(600f, 30f);
            var sTmp = sObj.AddComponent<TextMeshProUGUI>();
            sTmp.text = "READINGS: 0 / 3 (Min. 3 to complete)";
            sTmp.fontSize = 18;
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.color = Color.white;

            // Completion Banner on tablet
            var compObj = new GameObject("TabletCompletion");
            compObj.transform.SetParent(tabletObj.transform, false);
            var compRt = compObj.AddComponent<RectTransform>();
            compRt.anchoredPosition3D = new Vector3(0f, -50f, -5f);
            compRt.sizeDelta = new Vector2(620f, 100f);
            var cImg = compObj.AddComponent<Image>();
            cImg.color = new Color(0.1f, 0.6f, 0.25f, 0.98f);

            var compTextObj = new GameObject("TabletCompletionText");
            compTextObj.transform.SetParent(compObj.transform, false);
            var ctRt = compTextObj.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.sizeDelta = Vector2.zero;
            ctRt.anchoredPosition3D = new Vector3(0f, 0f, -1f);

            var compTmp = compTextObj.AddComponent<TextMeshProUGUI>();
            compTmp.text = "★ EXPERIMENT COMPLETE! ★\nOhm's Law Verified (V = I · R)";
            compTmp.fontSize = 24;
            compTmp.fontStyle = FontStyles.Bold;
            compTmp.alignment = TextAlignmentOptions.Center;
            compTmp.color = Color.white;
            compObj.SetActive(false);

            var tabletDisplay = tabletObj.AddComponent<MeasurementTableDisplay>();
            tabletDisplay.Setup(cRt, rowsRt, sTmp, gTmp, compObj, compTmp, null, null);
        }
    }
}
