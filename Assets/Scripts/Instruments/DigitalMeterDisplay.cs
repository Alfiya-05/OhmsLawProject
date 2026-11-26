using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Instruments
{
    public enum MeterType
    {
        Ammeter,
        Voltmeter
    }

    public class DigitalMeterDisplay : MonoBehaviour
    {
        public const float CurrentStepAmps = 0.010f; // 10 mA increments
        public const float VoltageStepVolts = 0.5f;  // 0.5 V increments

        [Header("Meter Configuration")]
        [SerializeField] private MeterType meterType = MeterType.Ammeter;
        [SerializeField] private string meterLabel = "DIGITAL AMMETER";

        [Header("Display Readouts")]
        [SerializeField] private TextMeshPro mainValueText;
        [SerializeField] private TextMeshPro secondaryValueText;
        [SerializeField] private TextMeshPro statusText;
        [SerializeField] private MeshRenderer powerLedRenderer;

        [Header("Terminals")]
        [SerializeField] private TerminalSocket positiveTerminal;
        [SerializeField] private TerminalSocket negativeTerminal;

        [Header("Interactive Controls")]
        [SerializeField] private MeterControlButton plusButton;
        [SerializeField] private MeterControlButton minusButton;

        public MeterType Type => meterType;
        public string MeterLabel => meterLabel;
        public TerminalSocket PositiveTerminal => positiveTerminal;
        public TerminalSocket NegativeTerminal => negativeTerminal;
        public MeterControlButton PlusButton => plusButton;
        public MeterControlButton MinusButton => minusButton;

        public float DisplayedValue => _displayedValue;
        public float DisplayedMilliamps => _displayedValue * 1000f;
        public bool IsCircuitActive => _isCircuitActive;
        public string MainText => mainValueText != null ? mainValueText.text : string.Empty;
        public string SecondaryText => secondaryValueText != null ? secondaryValueText.text : string.Empty;

        private Material _ledMat;
        private float _displayedValue = 0f;
        private bool _isCircuitActive = false;

        private void Awake()
        {
            if (powerLedRenderer != null)
            {
                _ledMat = powerLedRenderer.material;
            }

            EnsureControlButtons();
            SetDisplayValue(0f, false);
        }

        public void EnsureControlButtons()
        {
            string plusName = (meterType == MeterType.Ammeter) ? "Button_Current_Plus" : "Button_Voltage_Plus";
            string minusName = (meterType == MeterType.Ammeter) ? "Button_Current_Minus" : "Button_Voltage_Minus";

            if (minusButton == null)
            {
                var existingMinus = transform.Find(minusName);
                if (existingMinus != null)
                {
                    minusButton = existingMinus.GetComponent<MeterControlButton>();
                }
                else
                {
                    // Mounted cleanly on the top-front ledge of the meter cabinet, facing the user
                    minusButton = CreateMeterButton(
                        minusName,
                        "-",
                        new Vector3(-0.055f, 0.176f, -0.055f),
                        new Color(0.85f, 0.25f, 0.20f),
                        -1f);
                }
            }

            if (plusButton == null)
            {
                var existingPlus = transform.Find(plusName);
                if (existingPlus != null)
                {
                    plusButton = existingPlus.GetComponent<MeterControlButton>();
                }
                else
                {
                    plusButton = CreateMeterButton(
                        plusName,
                        "+",
                        new Vector3(0.055f, 0.176f, -0.055f),
                        new Color(0.15f, 0.75f, 0.30f),
                        +1f);
                }
            }
        }

        private MeterControlButton CreateMeterButton(string objName, string symbol, Vector3 localPos, Color btnColor, float sign)
        {
            var btnObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            btnObj.name = objName;
            btnObj.transform.SetParent(transform, false);
            btnObj.transform.localPosition = localPos;
            btnObj.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            btnObj.transform.localScale = new Vector3(0.044f, 0.032f, 0.022f);

            var rend = btnObj.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.color = btnColor;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", btnColor);
                    rend.sharedMaterial = mat;
                }
            }

            var rb = btnObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;

            var col = btnObj.GetComponent<BoxCollider>();
            if (col != null) col.isTrigger = false;

            var interactable = btnObj.AddComponent<XRSimpleInteractable>();
            if (col != null && !interactable.colliders.Contains(col))
            {
                interactable.colliders.Add(col);
            }

            var stepBtn = btnObj.AddComponent<MeterControlButton>();
            stepBtn.Configure(this, sign);

            var lblObj = new GameObject("Symbol");
            lblObj.transform.SetParent(btnObj.transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            lblObj.transform.localRotation = Quaternion.identity;
            lblObj.transform.localScale = new Vector3(0.24f, 0.33f, 1.0f);

            var tmp = lblObj.AddComponent<TextMeshPro>();
            tmp.text = symbol;
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return stepBtn;
        }

        public bool OnControlButtonPressed(float sign)
        {
            var engine = ElectricalCircuitEngine.Instance ?? UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            if (engine == null || engine.Battery == null) return false;

            if (meterType == MeterType.Voltmeter)
            {
                float deltaV = sign * VoltageStepVolts;
                engine.Battery.SetVoltage(engine.Battery.Voltage + deltaV);
                return true;
            }
            else // Ammeter: adjust target current in 10mA increments
            {
                if (!engine.IsCircuitComplete || engine.TotalResistance <= 0.01f)
                {
                    Debug.LogWarning("[DigitalMeterDisplay] Ammeter current adjustment disabled: circuit is incomplete or no resistor is installed.");
                    return false;
                }

                float deltaI = sign * CurrentStepAmps;
                float targetCurrentA = Mathf.Max(0f, engine.CurrentAmperes + deltaI);
                float requiredVoltage = Mathf.Clamp(targetCurrentA * engine.TotalResistance, BatteryComponent.MinVoltage, BatteryComponent.MaxVoltage);
                engine.Battery.SetVoltage(requiredVoltage);
                return true;
            }
        }

        public void SetupTerminals(TerminalSocket posTerm, TerminalSocket negTerm)
        {
            positiveTerminal = posTerm;
            negativeTerminal = negTerm;
        }

        public void SetupReadouts(TextMeshPro main, TextMeshPro secondary, TextMeshPro status)
        {
            mainValueText = main;
            secondaryValueText = secondary;
            statusText = status;
            SetDisplayValue(0f, false);
        }

        public void SetDisplayValue(float value, bool isCircuitActive, string warning = null)
        {
            _displayedValue = value;
            _isCircuitActive = isCircuitActive;

            if (mainValueText != null)
            {
                if (meterType == MeterType.Ammeter)
                {
                    float mA = value * 1000f;
                    if (!isCircuitActive || value <= 0.0001f)
                    {
                        mainValueText.text = "0.00 mA";
                    }
                    else
                    {
                        mainValueText.text = $"{mA:F2} mA";
                    }
                }
                else // Voltmeter
                {
                    if (!isCircuitActive || value <= 0.005f)
                    {
                        mainValueText.text = "0.00 V";
                    }
                    else
                    {
                        mainValueText.text = $"{value:F2} V";
                    }
                }
            }

            if (secondaryValueText != null)
            {
                if (meterType == MeterType.Ammeter)
                {
                    secondaryValueText.text = isCircuitActive ? $"{value:F3} A" : "0.000 A";
                }
                else
                {
                    secondaryValueText.text = isCircuitActive ? "DC VOLTAGE" : "STANDBY";
                }
            }

            if (statusText != null)
            {
                if (!string.IsNullOrEmpty(warning))
                {
                    statusText.text = warning;
                    statusText.color = new Color(1f, 0.3f, 0.2f);
                }
                else
                {
                    statusText.text = isCircuitActive ? "MEASURING" : "READY";
                    statusText.color = isCircuitActive ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.7f, 0.7f, 0.7f);
                }
            }

            if (_ledMat != null)
            {
                Color ledColor = isCircuitActive ? new Color(0.1f, 0.9f, 0.2f) : new Color(0.3f, 0.1f, 0.1f);
                _ledMat.color = ledColor;
                if (_ledMat.HasProperty("_EmissionColor"))
                {
                    _ledMat.SetColor("_EmissionColor", isCircuitActive ? ledColor * 1.5f : Color.black);
                    if (isCircuitActive) _ledMat.EnableKeyword("_EMISSION");
                    else _ledMat.DisableKeyword("_EMISSION");
                }
            }
        }

        private void OnDestroy()
        {
            if (_ledMat != null)
            {
                Destroy(_ledMat);
            }
        }
    }
}
