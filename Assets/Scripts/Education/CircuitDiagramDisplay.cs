using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Education
{
    public class CircuitDiagramDisplay : MonoBehaviour
    {
        [Header("Status Banner")]
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private Image statusBannerBg;

        [Header("Component Schematic Readouts")]
        [SerializeField] private TMP_Text batteryInfoText;
        [SerializeField] private TMP_Text switchInfoText;
        [SerializeField] private TMP_Text fixedResistorInfoText;
        [SerializeField] private TMP_Text rheostatInfoText;
        [SerializeField] private TMP_Text ammeterInfoText;
        [SerializeField] private TMP_Text voltmeterInfoText;

        [Header("Schematic Wire Segments")]
        [SerializeField] private Image wireBatToSwitch;
        [SerializeField] private Image wireSwitchToFixedR;
        [SerializeField] private Image wireFixedRToRheo;
        [SerializeField] private Image wireRheoToAmmeter;
        [SerializeField] private Image wireAmmeterToBat;
        [SerializeField] private Image wireVoltmeterTapPos;
        [SerializeField] private Image wireVoltmeterTapNeg;

        [Header("Colors")]
        [SerializeField] private Color activeCurrentColor = new Color(0.1f, 1.0f, 0.3f, 1.0f);
        [SerializeField] private Color connectedColor = new Color(0.2f, 0.8f, 1.0f, 1.0f);
        [SerializeField] private Color disconnectedColor = new Color(0.25f, 0.30f, 0.35f, 0.6f);
        [SerializeField] private Color colorWire1Red = new Color(0.92f, 0.18f, 0.15f);
        [SerializeField] private Color colorWire2Orange = new Color(1.00f, 0.52f, 0.05f);
        [SerializeField] private Color colorWire3Green = new Color(0.12f, 0.82f, 0.28f);
        [SerializeField] private Color colorWire4Blue = new Color(0.15f, 0.50f, 0.95f);
        [SerializeField] private Color colorWire5Black = new Color(0.85f, 0.85f, 0.85f);
        [SerializeField] private Color colorWire6Purple = new Color(0.70f, 0.20f, 0.90f);
        [SerializeField] private Color colorWire7Cyan = new Color(0.08f, 0.85f, 0.92f);
        [SerializeField] private Color openSwitchColor = new Color(1.0f, 0.3f, 0.2f, 1.0f);

        private float _pulseTimer = 0f;

        public void Setup(
            TMP_Text banner, Image bannerBg,
            TMP_Text batText, TMP_Text swText, TMP_Text fixedText, TMP_Text rheoText, TMP_Text ammText, TMP_Text voltText,
            Image w1, Image w2, Image w3, Image w4, Image w5, Image w6, Image w7)
        {
            statusBannerText = banner;
            statusBannerBg = bannerBg;
            batteryInfoText = batText;
            switchInfoText = swText;
            fixedResistorInfoText = fixedText;
            rheostatInfoText = rheoText;
            ammeterInfoText = ammText;
            voltmeterInfoText = voltText;

            wireBatToSwitch = w1;
            wireSwitchToFixedR = w2;
            wireFixedRToRheo = w3;
            wireRheoToAmmeter = w4;
            wireAmmeterToBat = w5;
            wireVoltmeterTapPos = w6;
            wireVoltmeterTapNeg = w7;
        }

        public void UpdateDiagram(ElectricalCircuitEngine engine, HashSet<ProceduralWire> seriesWires)
        {
            if (engine == null) return;

            bool complete = engine.IsCircuitComplete;
            float current = engine.CurrentAmperes;
            float currentMA = engine.CurrentMilliamps;
            float vMeas = engine.MeasuredVoltage;

            // Status Banner
            if (statusBannerText != null)
            {
                if (complete)
                {
                    statusBannerText.text = $"CIRCUIT ACTIVE — CURRENT: {currentMA:F1} mA";
                    statusBannerText.color = new Color(0.1f, 1.0f, 0.3f);
                }
                else
                {
                    bool batIn = engine.Battery != null && engine.Battery.IsInstalledInBay;
                    bool swClosed = engine.KnifeSwitch != null && engine.KnifeSwitch.IsClosed;

                    if (!batIn)
                        statusBannerText.text = "CIRCUIT INCOMPLETE — BATTERY REMOVED";
                    else if (!swClosed)
                        statusBannerText.text = "CIRCUIT OPEN — SWITCH IS OFF";
                    else
                        statusBannerText.text = "CIRCUIT INCOMPLETE — CONNECT WIRES IN SERIES";

                    statusBannerText.color = new Color(1.0f, 0.6f, 0.2f);
                }
            }

            if (statusBannerBg != null)
            {
                statusBannerBg.color = complete
                    ? new Color(0.05f, 0.35f, 0.15f, 0.85f)
                    : new Color(0.35f, 0.15f, 0.05f, 0.85f);
            }

            // Component Readouts on Schematic
            if (batteryInfoText != null)
            {
                bool batIn = engine.Battery != null && engine.Battery.IsInstalledInBay;
                batteryInfoText.text = batIn ? $"{engine.SupplyVoltage:F1}V DC" : "DISMOUNTED";
                batteryInfoText.color = batIn ? Color.white : new Color(1f, 0.4f, 0.3f);
            }

            if (switchInfoText != null && engine.KnifeSwitch != null)
            {
                bool swOn = engine.KnifeSwitch.IsClosed;
                switchInfoText.text = swOn ? "ON (CLOSED)" : "OFF (OPEN)";
                switchInfoText.color = swOn ? activeCurrentColor : openSwitchColor;
            }

            if (fixedResistorInfoText != null && engine.FixedResistor != null)
            {
                fixedResistorInfoText.text = $"{engine.FixedResistor.Resistance:F0} Ω";
            }

            if (rheostatInfoText != null)
            {
                if (engine.ActiveInterchangeableResistor != null)
                    rheostatInfoText.text = $"{engine.ActiveInterchangeableResistor.Resistance:F0} Ω";
                else if (engine.ResistorStation != null)
                    rheostatInfoText.text = "OPEN";
                else if (engine.Rheostat != null)
                    rheostatInfoText.text = $"{engine.Rheostat.Resistance:F1} Ω";
                else
                    rheostatInfoText.text = "OPEN";
            }

            if (ammeterInfoText != null)
            {
                ammeterInfoText.text = complete ? $"{currentMA:F1} mA" : "0.0 mA";
                ammeterInfoText.color = complete ? activeCurrentColor : Color.white;
            }

            if (voltmeterInfoText != null)
            {
                voltmeterInfoText.text = $"{vMeas:F2} V";
                voltmeterInfoText.color = vMeas > 0.01f ? connectedColor : Color.white;
            }

            // Connection Lines with Matching Wire Colors
            bool hasWire1 = false;
            bool hasWire2 = false;
            bool hasWire3 = false;
            bool hasWire4 = false;
            bool hasWire5 = false;

            if (seriesWires != null)
            {
                foreach (var w in seriesWires)
                {
                    if (w == null) continue;
                    string wname = w.gameObject.name;
                    if (wname.Contains("Wire_1") || wname.Contains("Red")) hasWire1 = true;
                    else if (wname.Contains("Wire_2") || wname.Contains("Orange")) hasWire2 = true;
                    else if (wname.Contains("Wire_3") || wname.Contains("Green")) hasWire3 = true;
                    else if (wname.Contains("Wire_4") || wname.Contains("Blue")) hasWire4 = true;
                    else if (wname.Contains("Wire_5") || wname.Contains("Black")) hasWire5 = true;
                }
            }

            SetWireColor(wireBatToSwitch, hasWire1 ? colorWire1Red : disconnectedColor);
            SetWireColor(wireSwitchToFixedR, hasWire2 ? colorWire2Orange : disconnectedColor);

            if (hasWire3)
            {
                SetWireColor(wireFixedRToRheo, colorWire3Green);
                SetWireColor(wireRheoToAmmeter, hasWire4 ? colorWire4Blue : disconnectedColor);
            }
            else
            {
                SetWireColor(wireFixedRToRheo, hasWire4 ? colorWire4Blue : disconnectedColor);
                SetWireColor(wireRheoToAmmeter, hasWire4 ? colorWire4Blue : disconnectedColor);
            }

            SetWireColor(wireAmmeterToBat, hasWire5 ? colorWire5Black : disconnectedColor);

            bool voltPosConnected = engine.Voltmeter != null && engine.Voltmeter.PositiveTerminal.IsConnected;
            bool voltNegConnected = engine.Voltmeter != null && engine.Voltmeter.NegativeTerminal.IsConnected;

            SetWireColor(wireVoltmeterTapPos, voltPosConnected ? colorWire6Purple : disconnectedColor);
            SetWireColor(wireVoltmeterTapNeg, voltNegConnected ? colorWire7Cyan : disconnectedColor);
        }

        private void SetWireColor(Image img, Color c)
        {
            if (img != null) img.color = c;
        }

        private void Update()
        {
            // Subtle current flow pulse
            if (ElectricalCircuitEngine.Instance != null && ElectricalCircuitEngine.Instance.IsCircuitComplete)
            {
                _pulseTimer += Time.deltaTime * 3f;
                float pulse = 0.80f + Mathf.PingPong(_pulseTimer, 0.40f);
                SetWireColor(wireBatToSwitch, colorWire1Red * pulse);
                SetWireColor(wireSwitchToFixedR, colorWire2Orange * pulse);
                Color rToAmmColor = (ElectricalCircuitEngine.Instance.Rheostat != null) ? colorWire3Green : colorWire4Blue;
                SetWireColor(wireFixedRToRheo, rToAmmColor * pulse);
                SetWireColor(wireRheoToAmmeter, colorWire4Blue * pulse);
                SetWireColor(wireAmmeterToBat, colorWire5Black * pulse);
            }
        }
    }
}
