using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Education
{
    [System.Serializable]
    public struct MeasurementPoint
    {
        public float totalResistance;   // Ohms
        public float currentMilliamps;  // mA
        public float voltage;           // Volts across fixed resistor (V_R = I * R_fixed) for Ohm's Law graph
        public float voltmeterVoltage;  // Volts measured by physical voltmeter

        public MeasurementPoint(float r, float i, float v)
        {
            totalResistance = r;
            currentMilliamps = i;
            voltage = v;
            voltmeterVoltage = 5.0f;
        }

        public MeasurementPoint(float r, float i, float vFixed, float vVoltmeter)
        {
            totalResistance = r;
            currentMilliamps = i;
            voltage = vFixed;
            voltmeterVoltage = vVoltmeter;
        }
    }

    public class LiveGraphDisplay : MonoBehaviour
    {
        [Header("Graph Coordinate Limits (Ohm's Law V vs I)")]
        [SerializeField] private float minCurrentA = 0f;
        [SerializeField] private float maxCurrentA = 0.20f; // 0 to 200 mA (0.20 A)
        [SerializeField] private float minVoltageV = 0f;
        [SerializeField] private float maxVoltageV = 5.0f;  // 0 to 5.0 Volts

        [Header("UI Rects")]
        [SerializeField] private RectTransform graphPlotArea;
        [SerializeField] private RectTransform pointsContainer;
        [SerializeField] private RectTransform linesContainer;

        [Header("Readout & Status")]
        [SerializeField] private TMP_Text liveReadoutText;
        [SerializeField] private TMP_Text pointsCountText;
        [SerializeField] private TMP_Text lastRecordedText;
        [SerializeField] private TMP_Text graphTitleText;
        [SerializeField] private TMP_Text graphSubtitleText;
        [SerializeField] private TMP_Text labelAxisX;
        [SerializeField] private TMP_Text labelAxisY;

        [Header("Buttons")]
        [SerializeField] private Button recordButton;
        [SerializeField] private Button clearButton;

        public IReadOnlyList<MeasurementPoint> RecordedPoints => _recordedPoints;
        public IReadOnlyList<ExperimentMeasurement> RecordedMeasurements => _recordedMeasurements;
        public int PointCount => _recordedMeasurements.Count;
        public float MeasuredSlopeOhms { get; private set; } = 0f;
        public float TrackedResistorOhms => _trackedGraphResistance;

        public event Action<MeasurementPoint> OnPointRecorded;
        public event Action<ExperimentMeasurement> OnExperimentMeasurementRecorded;
        public event Action OnGraphCleared;

        private readonly List<MeasurementPoint> _recordedPoints = new List<MeasurementPoint>();
        private readonly List<ExperimentMeasurement> _recordedMeasurements = new List<ExperimentMeasurement>();
        private readonly List<GameObject> _spawnedMarkers = new List<GameObject>();
        private readonly List<GameObject> _spawnedLines = new List<GameObject>();

        private InterchangeableResistor _trackedGraphResistor = null;
        private float _trackedGraphResistance = 20f;
        private float _lastTotalR = 40f;
        private float _lastCurrentMA = 0f;
        private float _lastVoltage = 0f;
        private bool _isLiveActive = false;
        private float _lastRecordTimestamp = -10f;
        private const float DebounceCooldownSeconds = 0.5f;

        private void Awake()
        {
            if (recordButton != null)
            {
                recordButton.onClick.AddListener(RecordCurrentMeasurement);
            }

            if (clearButton != null)
            {
                clearButton.onClick.AddListener(ClearGraph);
            }

            ConfigureOhmLawAxesLabels();
            UpdateGraphHeader();
        }

        public void Setup(
            RectTransform plotArea, RectTransform pContainer, RectTransform lContainer,
            TMP_Text liveReadout, TMP_Text countText, TMP_Text lastRec,
            Button recBtn, Button clrBtn)
        {
            graphPlotArea = plotArea;
            pointsContainer = pContainer;
            linesContainer = lContainer;
            liveReadoutText = liveReadout;
            pointsCountText = countText;
            lastRecordedText = lastRec;
            recordButton = recBtn;
            clearButton = clrBtn;

            if (recordButton != null)
            {
                recordButton.onClick.RemoveAllListeners();
                recordButton.onClick.AddListener(RecordCurrentMeasurement);
            }

            if (clearButton != null)
            {
                clearButton.onClick.RemoveAllListeners();
                clearButton.onClick.AddListener(ClearGraph);
            }

            ConfigureOhmLawAxesLabels();
            UpdateGraphHeader();
        }

        private void ConfigureOhmLawAxesLabels()
        {
            // Dynamically discover or update titles and axis labels for V-I Ohm's Law
            if (graphTitleText == null)
            {
                var title = transform.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) graphTitleText = title;
            }
            if (graphTitleText != null)
            {
                graphTitleText.text = "OHM'S LAW: V vs I (FIXED RESISTOR 20 Ω)";
            }

            if (graphSubtitleText == null)
            {
                var sub = transform.Find("Subtitle")?.GetComponent<TMP_Text>();
                if (sub != null) graphSubtitleText = sub;
            }
            if (graphSubtitleText != null)
            {
                graphSubtitleText.text = "X-axis: Current I (A) | Y-axis: Resistor Voltage V_R (V) | Slope: R = 20.0 Ω";
            }

            if (graphPlotArea != null)
            {
                if (labelAxisX == null)
                {
                    labelAxisX = graphPlotArea.Find("Label_X")?.GetComponent<TMP_Text>();
                }
                if (labelAxisX != null)
                {
                    labelAxisX.text = "Current I (A)";
                }

                if (labelAxisY == null)
                {
                    labelAxisY = graphPlotArea.Find("Label_Y")?.GetComponent<TMP_Text>();
                }
                if (labelAxisY != null)
                {
                    labelAxisY.text = "Voltage V_R (V) [Fixed 20 Ω]";
                }

                // Update Y ticks (1.0 V to 5.0 V)
                // Existing scene objects: TickY_50, TickY_100, TickY_150, TickY_200, TickY_250
                float[] vVals = { 1.0f, 2.0f, 3.0f, 4.0f, 5.0f };
                string[] yTickNames = { "TickY_50", "TickY_100", "TickY_150", "TickY_200", "TickY_250" };
                for (int i = 0; i < yTickNames.Length; i++)
                {
                    var tick = graphPlotArea.Find(yTickNames[i])?.GetComponent<TMP_Text>();
                    if (tick != null)
                    {
                        tick.text = $"{vVals[i]:F1} V";
                    }
                }

                // Update X ticks and GridX positions (0.00 A to 0.20 A)
                // Scene plotRt is 800x520 (x from -400 to +400).
                (string tickName, string gridName, float xPos, string tickText)[] xTicks = {
                    ("TickX_120", "GridX_120", -400f, "0.00 A"),
                    ("TickX_20",  "GridX_20",  -240f, "0.04 A"),
                    ("TickX_40",  "GridX_40",  -80f,  "0.08 A"),
                    ("TickX_60",  "GridX_60",  +80f,  "0.12 A"),
                    ("TickX_80",  "GridX_80",  +240f, "0.16 A"),
                    ("TickX_100", "GridX_100", +400f, "0.20 A")
                };

                foreach (var xt in xTicks)
                {
                    var tick = graphPlotArea.Find(xt.tickName)?.GetComponent<TMP_Text>();
                    if (tick != null)
                    {
                        tick.text = xt.tickText;
                        var trt = tick.GetComponent<RectTransform>();
                        if (trt != null)
                        {
                            trt.anchoredPosition3D = new Vector3(xt.xPos, -275f, -1.5f);
                        }
                    }

                    var grid = graphPlotArea.Find(xt.gridName);
                    if (grid != null)
                    {
                        var grt = grid.GetComponent<RectTransform>();
                        if (grt != null)
                        {
                            grt.anchoredPosition3D = new Vector3(xt.xPos, 0f, -0.5f);
                        }
                    }
                }
            }
        }

        public void UpdateLiveValues(float totalR, float currentMA, float voltage, bool active, float fixedRVoltage = -1f)
        {
            _lastTotalR = totalR;
            _lastCurrentMA = currentMA;
            _lastVoltage = voltage;
            _isLiveActive = active;

            float currentA = currentMA / 1000f;
            float vFixed = (fixedRVoltage >= 0f) ? fixedRVoltage : (currentA * 20.0f);

            if (liveReadoutText != null)
            {
                if (active && currentMA > 0.01f)
                {
                    liveReadoutText.text = $"LIVE: I = {currentA:F3} A | V_R = {vFixed:F2} V | V_meter = {voltage:F2} V | R = {totalR:F1} Ω";
                    liveReadoutText.color = new Color(0.1f, 1.0f, 0.3f);
                }
                else
                {
                    liveReadoutText.text = $"STANDBY: R = {totalR:F1} Ω | I = 0.000 A (Circuit Inactive)";
                    liveReadoutText.color = new Color(0.8f, 0.8f, 0.8f);
                }
            }

            if (recordButton != null)
            {
                recordButton.interactable = active && currentMA > 0.01f;
            }
        }

        public void RecordCurrentMeasurement()
        {
            TryRecordCurrentMeasurement();
        }

        public bool TryRecordCurrentMeasurement()
        {
            // Debounce check: prevent accidental duplicate recordings if pressed in rapid succession
            if (Time.time - _lastRecordTimestamp < DebounceCooldownSeconds)
            {
                Debug.LogWarning("[LiveGraphDisplay] Debounce active: ignoring rapid duplicate record request.");
                return false;
            }

            var engine = ElectricalCircuitEngine.Instance;
            if (engine == null)
            {
                engine = UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            }

            if (engine != null)
            {
                _lastTotalR = engine.TotalResistance;
                _lastCurrentMA = engine.CurrentMilliamps;
                _lastVoltage = engine.MeasuredVoltage;
                _isLiveActive = engine.IsCircuitComplete;
            }

            // Validation Rule:
            // Only record readings when:
            // 1. Battery is installed in bay
            // 2. Knife switch is ON (closed)
            // 3. Series circuit is complete
            // 4. Electrical solver confirms a valid active current (> 0.01 mA)
            bool batteryValid = engine != null && engine.Battery != null && engine.Battery.IsInstalledInBay;
            bool switchValid = engine != null && engine.KnifeSwitch != null && engine.KnifeSwitch.IsClosed;
            bool circuitValid = _isLiveActive && _lastCurrentMA > 0.01f;

            if (!batteryValid || !switchValid || !circuitValid)
            {
                Debug.LogWarning($"[LiveGraphDisplay] Cannot record measurement: BatteryValid={batteryValid}, SwitchValid={switchValid}, CircuitValid={circuitValid}, Current={_lastCurrentMA:F2}mA");
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetErrorClip(), transform.position, 0.6f);
                return false;
            }

            _lastRecordTimestamp = Time.time;

            int expNum = _recordedMeasurements.Count + 1;
            float vSupply = (engine != null && engine.Battery != null) ? engine.Battery.Voltage : 5.0f;
            float rFixed = (engine != null && engine.FixedResistor != null) ? engine.FixedResistor.Resistance : 20.0f;
            float rSelected = 0.0f;
            if (engine != null)
            {
                if (engine.ActiveInterchangeableResistor != null)
                {
                    rSelected = engine.ActiveInterchangeableResistor.Resistance;
                }
                else if (engine.Rheostat != null)
                {
                    rSelected = engine.Rheostat.Resistance;
                }
            }
            string timeStr = DateTime.Now.ToString("HH:mm:ss");

            float vFixed = (engine != null) ? engine.CalculateFixedResistorVoltage() : ((_lastCurrentMA / 1000f) * rFixed);

            var measurement = new ExperimentMeasurement(expNum, vSupply, rFixed, rSelected, _lastTotalR, _lastCurrentMA, _lastVoltage, vFixed, timeStr);
            _recordedMeasurements.Add(measurement);

            var pt = new MeasurementPoint(_lastTotalR, _lastCurrentMA, vFixed, _lastVoltage);
            _recordedPoints.Add(pt);

            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), transform.position, 0.7f);
            RedrawGraph();

            if (lastRecordedText != null)
            {
                string rInfo = (rSelected > 0.01f) ? $" (R_selected = {rSelected:F0} Ω)" : $" (R = {rFixed:F0} Ω)";
                lastRecordedText.text = $"RECORDED #{expNum}: I = {(_lastCurrentMA / 1000f):F3} A, V_R = {vFixed:F2} V{rInfo}";
            }

            OnPointRecorded?.Invoke(pt);
            OnExperimentMeasurementRecorded?.Invoke(measurement);

            Debug.Log($"[LiveGraphDisplay] Successfully recorded {measurement}");
            return true;
        }

        public void OnActiveResistorObserved(InterchangeableResistor activeRes, float totalR)
        {
            if (activeRes == null) return;

            if (_trackedGraphResistor == null)
            {
                _trackedGraphResistor = activeRes;
                _trackedGraphResistance = activeRes.Resistance;
                UpdateGraphTitleForResistor(_trackedGraphResistance);
                return;
            }

            if (activeRes != _trackedGraphResistor)
            {
                _trackedGraphResistor = activeRes;
                _trackedGraphResistance = activeRes.Resistance;
                ClearGraphForNewResistor(_trackedGraphResistance);
            }
        }

        public void ClearGraphForNewResistor(float newResistanceOhms)
        {
            _recordedPoints.Clear();
            _recordedMeasurements.Clear();
            ClearVisualMarkers();
            MeasuredSlopeOhms = 0f;

            if (lastRecordedText != null)
            {
                lastRecordedText.text = $"RESISTOR {newResistanceOhms:F0} Ω SELECTED — RECORD READINGS";
            }

            UpdateGraphTitleForResistor(newResistanceOhms);
            UpdateGraphHeader();
            // Intentionally do NOT invoke OnGraphCleared so MeasurementTableDisplay retains previous readings.
            Debug.Log($"[LiveGraphDisplay] Resistor changed to {newResistanceOhms:F0} Ω: graph cleared, table preserved.");
        }

        private void UpdateGraphTitleForResistor(float resistanceOhms)
        {
            if (graphTitleText == null)
            {
                var title = transform.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) graphTitleText = title;
            }
            if (graphTitleText != null)
            {
                graphTitleText.text = $"OHM'S LAW: V vs I (RESISTOR {resistanceOhms:F0} Ω)";
            }

            if (graphSubtitleText == null)
            {
                var sub = transform.Find("Subtitle")?.GetComponent<TMP_Text>();
                if (sub != null) graphSubtitleText = sub;
            }
            if (graphSubtitleText != null)
            {
                string slopeStr = MeasuredSlopeOhms > 0.01f ? $"{MeasuredSlopeOhms:F1} Ω" : "--";
                graphSubtitleText.text = $"X-axis: Current I (A) | Y-axis: Voltage V (V) | Measured Slope: {slopeStr}";
            }

            if (graphPlotArea != null)
            {
                if (labelAxisY == null) labelAxisY = graphPlotArea.Find("Label_Y")?.GetComponent<TMP_Text>();
                if (labelAxisY != null)
                {
                    labelAxisY.text = $"Voltage V (V) [{resistanceOhms:F0} Ω]";
                }
            }
        }

        public void ClearGraph()
        {
            _recordedPoints.Clear();
            _recordedMeasurements.Clear();
            ClearVisualMarkers();
            MeasuredSlopeOhms = 0f;

            if (lastRecordedText != null)
            {
                lastRecordedText.text = "NO MEASUREMENTS RECORDED YET";
            }

            UpdateGraphTitleForResistor(_trackedGraphResistance);
            UpdateGraphHeader();
            OnGraphCleared?.Invoke();
            Debug.Log("[LiveGraphDisplay] Graph cleared.");
        }

        public void RecordMeasurementDirect(ExperimentMeasurement measurement)
        {
            _recordedMeasurements.Add(measurement);
            float vFixed = (measurement.fixedResistorVoltage > 0.001f) 
                ? measurement.fixedResistorVoltage 
                : (measurement.currentAmperes * (measurement.fixedResistance > 0f ? measurement.fixedResistance : 20f));
            var pt = new MeasurementPoint(measurement.totalResistance, measurement.currentMilliamps, vFixed, measurement.voltage);
            _recordedPoints.Add(pt);
            RedrawGraph();
            OnExperimentMeasurementRecorded?.Invoke(measurement);
        }

        private void EnsurePlotContainers()
        {
            if (graphPlotArea == null) return;

            if (pointsContainer == null)
            {
                var pc = graphPlotArea.Find("PointsContainer");
                if (pc != null) pointsContainer = pc.GetComponent<RectTransform>();
            }

            if (linesContainer == null)
            {
                var lc = graphPlotArea.Find("LinesContainer");
                if (lc != null) linesContainer = lc.GetComponent<RectTransform>();
            }

            if (pointsContainer != null)
            {
                pointsContainer.SetParent(graphPlotArea, false);
                pointsContainer.anchorMin = Vector2.zero;
                pointsContainer.anchorMax = Vector2.one;
                pointsContainer.offsetMin = Vector2.zero;
                pointsContainer.offsetMax = Vector2.zero;
                pointsContainer.pivot = Vector2.zero;
                pointsContainer.anchoredPosition3D = new Vector3(0f, 0f, -0.05f);
                pointsContainer.localRotation = Quaternion.identity;
                pointsContainer.localScale = Vector3.one;
            }

            if (linesContainer != null)
            {
                linesContainer.SetParent(graphPlotArea, false);
                linesContainer.anchorMin = Vector2.zero;
                linesContainer.anchorMax = Vector2.one;
                linesContainer.offsetMin = Vector2.zero;
                linesContainer.offsetMax = Vector2.zero;
                linesContainer.pivot = Vector2.zero;
                linesContainer.anchoredPosition3D = new Vector3(0f, 0f, -0.02f);
                linesContainer.localRotation = Quaternion.identity;
                linesContainer.localScale = Vector3.one;
            }
        }

        private void RedrawGraph()
        {
            ClearVisualMarkers();
            UpdateGraphHeader();
            EnsurePlotContainers();

            if (graphPlotArea == null || pointsContainer == null) return;

            float width = graphPlotArea.rect.width;
            float height = graphPlotArea.rect.height;

            // Internal padding inside the 800x520 plot area
            // Ensures markers and labels never touch or exceed graph boundaries
            float padLeft = 40f;
            float padRight = 40f;
            float padBottom = 35f;
            float padTop = 35f;

            float usableWidth = width - (padLeft + padRight);
            float usableHeight = height - (padBottom + padTop);

            // Sort points by Current (A) for Ohm's Law V-I curve
            var sorted = new List<ExperimentMeasurement>(_recordedMeasurements);
            sorted.Sort((a, b) => a.currentAmperes.CompareTo(b.currentAmperes));

            // Compute slope R = sum(I * V) / sum(I^2) and dynamic axis bounds
            float sumIV = 0f;
            float sumI2 = 0f;
            float peakI = maxCurrentA;
            float peakV = maxVoltageV;
            foreach (var m in sorted)
            {
                float vPt = (m.fixedResistorVoltage > 0.001f) ? m.fixedResistorVoltage : (m.currentAmperes * (m.fixedResistance > 0f ? m.fixedResistance : _trackedGraphResistance));
                sumIV += m.currentAmperes * vPt;
                sumI2 += m.currentAmperes * m.currentAmperes;
                if (m.currentAmperes > peakI) peakI = m.currentAmperes * 1.15f;
                if (vPt > peakV) peakV = vPt * 1.15f;
            }
            MeasuredSlopeOhms = (sumI2 > 1e-8f) ? (sumIV / sumI2) : 0f;
            UpdateGraphTitleForResistor(_trackedGraphResistance);

            Vector2[] screenPoints = new Vector2[sorted.Count];

            // 1. Draw Data Point Markers: X = Current (A), Y = Voltage (V)
            for (int i = 0; i < sorted.Count; i++)
            {
                var m = sorted[i];

                // Graph X: Current in Amperes
                float nx = Mathf.Clamp01(Mathf.InverseLerp(minCurrentA, peakI, m.currentAmperes));

                // Graph Y: Voltage across resistor (V = I * R)
                float vGraph = (m.fixedResistorVoltage > 0.001f) ? m.fixedResistorVoltage : (m.currentAmperes * (m.fixedResistance > 0f ? m.fixedResistance : _trackedGraphResistance));
                float ny = Mathf.Clamp01(Mathf.InverseLerp(minVoltageV, peakV, vGraph));

                float px = padLeft + nx * usableWidth;
                float py = padBottom + ny * usableHeight;
                screenPoints[i] = new Vector2(px, py);

                // Create marker dot
                var marker = new GameObject($"Point_{m.experimentNumber}");
                marker.transform.SetParent(pointsContainer, false);
                var rt = marker.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition3D = new Vector3(px, py, -1f);
                rt.sizeDelta = new Vector2(20f, 20f);

                var img = marker.AddComponent<Image>();
                img.color = new Color(1.0f, 0.85f, 0.1f, 1.0f); // Bright yellow dot

                // Coordinate label with dark background pill, positioned to prevent overlapping
                var labelObj = new GameObject("Label");
                labelObj.transform.SetParent(marker.transform, false);
                var lrt = labelObj.AddComponent<RectTransform>();

                float labelW = 145f;
                float labelH = 26f;
                lrt.sizeDelta = new Vector2(labelW, labelH);

                // Alternate placement side along diagonal: even index above-left, odd index below-right
                float targetOffsetX = (i % 2 == 0) ? -45f : 45f;
                float targetOffsetY = (i % 2 == 0) ? 28f : -28f;

                // Clamp to keep label strictly inside plot area [10, width - 10] and [10, height - 10]
                float absX = px + targetOffsetX;
                float absY = py + targetOffsetY;

                if (absX - labelW * 0.5f < 10f) targetOffsetX = (10f + labelW * 0.5f) - px;
                else if (absX + labelW * 0.5f > width - 10f) targetOffsetX = (width - 10f - labelW * 0.5f) - px;

                if (absY - labelH * 0.5f < 10f) targetOffsetY = (10f + labelH * 0.5f) - py;
                else if (absY + labelH * 0.5f > height - 10f) targetOffsetY = (height - 10f - labelH * 0.5f) - py;

                lrt.anchoredPosition3D = new Vector3(targetOffsetX, targetOffsetY, -1f);

                // Background pill for crisp contrast against gridlines
                var bgImg = labelObj.AddComponent<Image>();
                bgImg.color = new Color(0.06f, 0.09f, 0.13f, 0.90f);

                var textObj = new GameObject("Text");
                textObj.transform.SetParent(labelObj.transform, false);
                var trt = textObj.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                var lbl = textObj.AddComponent<TextMeshProUGUI>();
                lbl.text = $"#{m.experimentNumber}: {m.currentAmperes:F3} A, {vGraph:F2} V";
                lbl.fontSize = 13;
                lbl.fontStyle = FontStyles.Bold;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.color = Color.white;

                _spawnedMarkers.Add(marker);
            }

            // 2. Draw Polyline between consecutive sorted points
            if (linesContainer != null && sorted.Count > 1)
            {
                for (int i = 0; i < sorted.Count - 1; i++)
                {
                    Vector2 pA = screenPoints[i];
                    Vector2 pB = screenPoints[i + 1];

                    var lineObj = new GameObject($"Line_{i}");
                    lineObj.transform.SetParent(linesContainer, false);
                    var lrt = lineObj.AddComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.zero;
                    lrt.pivot = new Vector2(0.5f, 0.5f);

                    Vector2 mid = (pA + pB) * 0.5f;
                    lrt.anchoredPosition3D = new Vector3(mid.x, mid.y, -0.5f);

                    Vector2 diff = pB - pA;
                    float dist = diff.magnitude;
                    float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                    lrt.sizeDelta = new Vector2(dist, 4f);
                    lrt.localRotation = Quaternion.Euler(0f, 0f, angle);

                    var img = lineObj.AddComponent<Image>();
                    img.color = new Color(0.2f, 0.85f, 1.0f, 0.85f); // Cyan connection line

                    _spawnedLines.Add(lineObj);
                }
            }
        }

        private void ClearVisualMarkers()
        {
            foreach (var m in _spawnedMarkers)
            {
                if (m != null)
                {
                    if (Application.isPlaying) Destroy(m);
                    else DestroyImmediate(m);
                }
            }
            _spawnedMarkers.Clear();

            foreach (var l in _spawnedLines)
            {
                if (l != null)
                {
                    if (Application.isPlaying) Destroy(l);
                    else DestroyImmediate(l);
                }
            }
            _spawnedLines.Clear();
        }

        private void UpdateGraphHeader()
        {
            if (pointsCountText != null)
            {
                pointsCountText.text = $"RECORDED READINGS: {_recordedMeasurements.Count}";
            }
        }
    }
}
