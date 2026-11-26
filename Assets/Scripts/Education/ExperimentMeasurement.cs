using System;

namespace FinalOhmsLaw.Education
{
    [System.Serializable]
    public struct ExperimentMeasurement
    {
        public int experimentNumber;
        public float supplyVoltage;       // e.g. 5.0 V
        public float fixedResistance;      // e.g. 20.0 Ω
        public float variableResistance;   // Rheostat Ω (10.0 - 100.0 Ω)
        public float totalResistance;      // Fixed + Variable (30.0 - 120.0 Ω)
        public float currentMilliamps;     // Ammeter current in mA
        public float currentAmperes => currentMilliamps / 1000f; // Current in A
        public float voltage;              // Volts measured across voltmeter (circuit load voltage ~5V)
        public float fixedResistorVoltage; // Voltage across fixed 20Ω resistor (V_R = I * R_fixed) for Ohm's Law graph
        public string timestamp;           // Formatted timestamp string

        public ExperimentMeasurement(
            int number,
            float vSupply,
            float rFixed,
            float rRheo,
            float rTotal,
            float i_mA,
            float vMeas,
            string timeString)
        {
            experimentNumber = number;
            supplyVoltage = vSupply;
            fixedResistance = rFixed;
            variableResistance = rRheo;
            totalResistance = rTotal;
            currentMilliamps = i_mA;
            voltage = vMeas;
            fixedResistorVoltage = (i_mA / 1000f) * rFixed;
            timestamp = timeString;
        }

        public ExperimentMeasurement(
            int number,
            float vSupply,
            float rFixed,
            float rRheo,
            float rTotal,
            float i_mA,
            float vMeas,
            float vFixed,
            string timeString)
        {
            experimentNumber = number;
            supplyVoltage = vSupply;
            fixedResistance = rFixed;
            variableResistance = rRheo;
            totalResistance = rTotal;
            currentMilliamps = i_mA;
            voltage = vMeas;
            fixedResistorVoltage = vFixed;
            timestamp = timeString;
        }

        public override string ToString()
        {
            return $"#{experimentNumber}: R_rheo={variableResistance:F1}Ω, I={currentMilliamps:F1}mA ({currentAmperes:F3}A), V_fixed={fixedResistorVoltage:F2}V, V_voltmeter={voltage:F2}V (at {timestamp})";
        }
    }
}
