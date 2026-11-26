using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Education
{
    public class MeasurementTableDisplay : MonoBehaviour
    {
        [Header("Containers")]
        [SerializeField] private RectTransform tableContainer;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private TMP_Text statusSummaryText;
        [SerializeField] private TMP_Text guidanceStepText;
        [SerializeField] private GameObject completionBannerObj;
        [SerializeField] private TMP_Text completionText;

        [Header("Buttons")]
        [SerializeField] private Button recordButton;
        [SerializeField] private Button clearButton;

        [Header("Styling")]
        [SerializeField] private Color headerColor = new Color(0.15f, 0.20f, 0.26f, 1.0f);
        [SerializeField] private Color rowColorEven = new Color(0.12f, 0.15f, 0.19f, 0.95f);
        [SerializeField] private Color rowColorOdd = new Color(0.16f, 0.20f, 0.25f, 0.95f);
        [SerializeField] private Color accentYellow = new Color(1.0f, 0.85f, 0.2f, 1.0f);
        [SerializeField] private Color accentGreen = new Color(0.2f, 0.95f, 0.35f, 1.0f);

        public IReadOnlyList<ExperimentMeasurement> Measurements => _measurements;
        public int RowCount => _measurements.Count;
        public bool IsExperimentCompleted => _measurements.Count >= 3;

        private readonly List<ExperimentMeasurement> _measurements = new List<ExperimentMeasurement>();
        private readonly List<GameObject> _spawnedRowObjects = new List<GameObject>();

        private LiveGraphDisplay _liveGraph;
        private ElectricalCircuitEngine _engine;
        private float _lastRecordTime = -10f;
        private const float DebounceCooldownSeconds = 0.5f;
        private bool _isInitialized = false;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            if (_liveGraph == null)
            {
                _liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
            }
            if (_engine == null)
            {
                _engine = ElectricalCircuitEngine.Instance;
                if (_engine == null)
                {
                    _engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
                }
            }

            if (recordButton != null)
            {
                recordButton.onClick.RemoveListener(OnRecordClicked);
                recordButton.onClick.AddListener(OnRecordClicked);
            }

            if (clearButton != null)
            {
                clearButton.onClick.RemoveListener(ClearTable);
                clearButton.onClick.AddListener(ClearTable);
            }

            if (_liveGraph != null)
            {
                _liveGraph.OnExperimentMeasurementRecorded -= AddMeasurement;
                _liveGraph.OnExperimentMeasurementRecorded += AddMeasurement;
                _liveGraph.OnGraphCleared -= ClearTableInternal;
                _liveGraph.OnGraphCleared += ClearTableInternal;
            }

            if (_engine != null)
            {
                _engine.OnCircuitStateUpdated -= HandleCircuitStateUpdated;
                _engine.OnCircuitStateUpdated += HandleCircuitStateUpdated;

                if (recordButton != null)
                {
                    recordButton.interactable = _engine.IsCircuitComplete && (_engine.CurrentMilliamps > 0.01f);
                }
            }

            UpdateGuidanceText();
            UpdateStatusSummary();
        }

        private void Start()
        {
            Initialize();
        }

        private void OnDestroy()
        {
            if (_liveGraph != null)
            {
                _liveGraph.OnExperimentMeasurementRecorded -= AddMeasurement;
                _liveGraph.OnGraphCleared -= ClearTableInternal;
            }

            if (_engine != null)
            {
                _engine.OnCircuitStateUpdated -= HandleCircuitStateUpdated;
            }
        }

        public void Setup(
            RectTransform container,
            RectTransform rContainer,
            TMP_Text summary,
            TMP_Text guidance,
            GameObject completionObj,
            TMP_Text compText,
            Button recBtn,
            Button clrBtn)
        {
            tableContainer = container;
            rowsContainer = rContainer;
            statusSummaryText = summary;
            guidanceStepText = guidance;
            completionBannerObj = completionObj;
            completionText = compText;
            recordButton = recBtn;
            clearButton = clrBtn;

            if (recordButton != null)
            {
                recordButton.onClick.RemoveAllListeners();
                recordButton.onClick.AddListener(OnRecordClicked);
            }

            if (clearButton != null)
            {
                clearButton.onClick.RemoveAllListeners();
                clearButton.onClick.AddListener(ClearTable);
            }

            _isInitialized = false;
            Initialize();
        }

        public void OnRecordClicked()
        {
            if (Time.time - _lastRecordTime < DebounceCooldownSeconds)
            {
                Debug.LogWarning("[MeasurementTableDisplay] Debounce active: duplicate record prevented.");
                return;
            }

            if (_liveGraph != null)
            {
                bool success = _liveGraph.TryRecordCurrentMeasurement();
                if (success)
                {
                    _lastRecordTime = Time.time;
                }
            }
            else if (_engine != null)
            {
                bool batteryValid = _engine.Battery != null && _engine.Battery.IsInstalledInBay;
                bool switchValid = _engine.KnifeSwitch != null && _engine.KnifeSwitch.IsClosed;
                bool circuitValid = _engine.IsCircuitComplete && _engine.CurrentMilliamps > 0.01f;

                if (!batteryValid || !switchValid || !circuitValid)
                {
                    ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetErrorClip(), transform.position, 0.6f);
                    return;
                }

                _lastRecordTime = Time.time;
                int num = _measurements.Count + 1;
                float vSupply = _engine.Battery != null ? _engine.Battery.Voltage : 5.0f;
                float rFixed = _engine.FixedResistor != null ? _engine.FixedResistor.Resistance : 20.0f;
                float rSelected = 0.0f;
                if (_engine.ActiveInterchangeableResistor != null)
                {
                    rSelected = _engine.ActiveInterchangeableResistor.Resistance;
                }
                else if (_engine.Rheostat != null)
                {
                    rSelected = _engine.Rheostat.Resistance;
                }
                float rTotal = _engine.TotalResistance;
                float i_mA = _engine.CurrentMilliamps;
                float vMeas = _engine.MeasuredVoltage;
                string timeStr = DateTime.Now.ToString("HH:mm:ss");

                var m = new ExperimentMeasurement(num, vSupply, rFixed, rSelected, rTotal, i_mA, vMeas, timeStr);
                AddMeasurement(m);
            }
        }

        public void AddMeasurement(ExperimentMeasurement m)
        {
            _measurements.Add(m);
            SpawnTableRow(m);
            UpdateStatusSummary();
            UpdateGuidanceText();

            if (_measurements.Count >= 3)
            {
                ShowCompletion();
            }
        }

        public void ClearTable()
        {
            if (_liveGraph != null)
            {
                _liveGraph.ClearGraph();
            }
            else
            {
                ClearTableInternal();
            }
        }

        private void ClearTableInternal()
        {
            _measurements.Clear();
            foreach (var r in _spawnedRowObjects)
            {
                if (r != null)
                {
                    if (Application.isPlaying) Destroy(r);
                    else DestroyImmediate(r);
                }
            }
            _spawnedRowObjects.Clear();

            if (completionBannerObj != null)
            {
                completionBannerObj.SetActive(false);
            }

            UpdateStatusSummary();
            UpdateGuidanceText();
        }

        private void SpawnTableRow(ExperimentMeasurement m)
        {
            if (rowsContainer == null) return;

            int index = _measurements.Count - 1;
            var rowObj = new GameObject($"Row_{m.experimentNumber}");
            rowObj.transform.SetParent(rowsContainer, false);

            var rt = rowObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(rowsContainer.rect.width > 10f ? rowsContainer.rect.width : 760f, 34f);

            var rowImg = rowObj.AddComponent<Image>();
            rowImg.color = (index % 2 == 0) ? rowColorEven : rowColorOdd;

            // 4 Columns: No. | Selected Resistor (Ω) | Current (mA) | Voltage (V)
            CreateCell(rt, "Cell_No", $"#{m.experimentNumber}", new Vector2(-280f, 0f), new Vector2(80f, 30f), accentYellow, TextAlignmentOptions.Center);
            CreateCell(rt, "Cell_Rheo", m.variableResistance > 0.01f ? $"{m.variableResistance:F0} Ω" : "--", new Vector2(-120f, 0f), new Vector2(160f, 30f), Color.white, TextAlignmentOptions.Center);
            CreateCell(rt, "Cell_Current", $"{m.currentMilliamps:F1} mA", new Vector2(80f, 0f), new Vector2(160f, 30f), accentGreen, TextAlignmentOptions.Center);
            CreateCell(rt, "Cell_Voltage", $"{m.voltage:F2} V", new Vector2(260f, 0f), new Vector2(140f, 30f), new Color(0.3f, 0.85f, 1.0f), TextAlignmentOptions.Center);

            _spawnedRowObjects.Add(rowObj);
        }

        private TMP_Text CreateCell(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color color, TextAlignmentOptions align)
        {
            var cellObj = new GameObject(name);
            cellObj.transform.SetParent(parent, false);
            var rt = cellObj.AddComponent<RectTransform>();
            rt.anchoredPosition3D = new Vector3(pos.x, pos.y, -1f);
            rt.sizeDelta = size;

            var tmp = cellObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 18;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = color;
            return tmp;
        }

        private void UpdateStatusSummary()
        {
            if (statusSummaryText != null)
            {
                if (_measurements.Count >= 3)
                {
                    statusSummaryText.text = $"RECORDED READINGS: {_measurements.Count} (COMPLETE — Minimum 3 Valid Readings Verified)";
                    statusSummaryText.color = accentGreen;
                }
                else
                {
                    statusSummaryText.text = $"RECORDED READINGS: {_measurements.Count} / 3 (Record at least 3 distinct readings to complete)";
                    statusSummaryText.color = accentYellow;
                }
            }
        }

        private void HandleCircuitStateUpdated(float currentA, float totalR, float voltage, bool isComplete)
        {
            UpdateGuidanceText();
            if (recordButton != null)
            {
                recordButton.interactable = isComplete && (currentA * 1000f > 0.01f);
            }
        }

        public void UpdateGuidanceText()
        {
            if (guidanceStepText == null) return;

            var voiceGuide = VoiceGuidedExperimentController.Instance ?? UnityEngine.Object.FindFirstObjectByType<VoiceGuidedExperimentController>();
            if (voiceGuide != null && !string.IsNullOrEmpty(voiceGuide.CurrentInstructionText))
            {
                guidanceStepText.text = voiceGuide.CurrentInstructionText;
                if (_measurements.Count >= 3 || voiceGuide.AllWiresConnected)
                {
                    guidanceStepText.color = accentGreen;
                }
                else
                {
                    guidanceStepText.color = new Color(0.35f, 0.90f, 1.0f);
                }
                return;
            }

            if (_engine == null)
            {
                _engine = ElectricalCircuitEngine.Instance;
                if (_engine == null) _engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            }

            if (_engine == null)
            {
                guidanceStepText.text = "Step 1: Assemble the circuit manually using laboratory wires.";
                return;
            }

            bool batteryIn = _engine.Battery != null && _engine.Battery.IsInstalledInBay;
            bool switchOn = _engine.KnifeSwitch != null && _engine.KnifeSwitch.IsClosed;
            bool complete = _engine.IsCircuitComplete;
            int count = _measurements.Count;

            if (!batteryIn)
            {
                guidanceStepText.text = "STEP 2: Place the 5V battery pack into the workstation battery dock.";
                guidanceStepText.color = new Color(1.0f, 0.7f, 0.2f);
            }
            else if (!complete && switchOn)
            {
                guidanceStepText.text = "STEP 1: Connect the 5 series wires between Battery, Switch, Resistors, and Ammeter.";
                guidanceStepText.color = new Color(1.0f, 0.5f, 0.3f);
            }
            else if (!switchOn)
            {
                guidanceStepText.text = "STEP 3: Close the knife switch to power the series circuit.";
                guidanceStepText.color = new Color(0.9f, 0.85f, 0.3f);
            }
            else if (count == 0)
            {
                if (_engine.Rheostat != null)
                    guidanceStepText.text = "STEP 4–6: Circuit active! Rotate rheostat knob, observe ammeter & voltmeter, then press 'Record Reading'.";
                else
                    guidanceStepText.text = "STEP 4–6: Circuit active! Observe ammeter & voltmeter, then press 'Record Reading'.";
                guidanceStepText.color = accentGreen;
            }
            else if (count < 3)
            {
                if (_engine.Rheostat != null)
                    guidanceStepText.text = $"STEP 7: Adjust rheostat to a new value and press 'Record Reading' ({count}/3 recorded).";
                else
                    guidanceStepText.text = $"STEP 7: Press 'Record Reading' on the desk button ({count}/3 recorded).";
                guidanceStepText.color = accentYellow;
            }
            else
            {
                guidanceStepText.text = "STEP 8: Experiment Complete! Review your recorded measurement table and V-I graph.";
                guidanceStepText.color = accentGreen;
            }
        }

        private void ShowCompletion()
        {
            if (completionBannerObj != null)
            {
                completionBannerObj.SetActive(true);
            }

            if (completionText != null)
            {
                completionText.text = "★ EXPERIMENT COMPLETE! ★\n3+ valid measurement points recorded. Ohm's Law (V = I · R) verified.";
            }

            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetConfirmationClip(), transform.position, 1.0f);
        }
    }
}
