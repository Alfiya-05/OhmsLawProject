using System;
using UnityEngine;

namespace FinalOhmsLaw.Electrical
{
    public enum ResistorState
    {
        InRack,
        Held,
        Placing,
        Installed,
        Parked
    }

    public class InterchangeableResistor : MonoBehaviour
    {
        [Header("Resistance Specification")]
        [SerializeField] private float resistance = 10f;
        [SerializeField] private string resistanceLabel = "10 Ω";

        [Header("Visual Components")]
        [SerializeField] private MeshRenderer bodyRenderer;
        [SerializeField] private MeshRenderer band1Renderer;
        [SerializeField] private MeshRenderer band2Renderer;
        [SerializeField] private MeshRenderer band3Renderer;
        [SerializeField] private MeshRenderer band4Renderer;

        [Header("State")]
        [SerializeField] private ResistorSlot currentSlot;
        [SerializeField] private ResistorState state = ResistorState.InRack;

        public float Resistance => resistance;
        public string ResistanceLabel => resistanceLabel;
        public ResistorSlot CurrentSlot => currentSlot;
        public ResistorState State => state;

        public bool IsInRack => state == ResistorState.InRack;
        public bool IsHeld => state == ResistorState.Held;
        public bool IsPlacing => state == ResistorState.Placing;
        public bool IsInstalled => state == ResistorState.Installed;
        public bool IsParked => state == ResistorState.Parked;

        // Backward compatibility properties
        public bool IsInstalledInCircuit => state == ResistorState.Installed || (currentSlot != null && currentSlot.Type == ResistorSlotType.CircuitInstallation);
        public bool IsInParkingSlot => state == ResistorState.Parked || (currentSlot != null && currentSlot.Type == ResistorSlotType.Parking);
        public bool IsInHolder => state == ResistorState.InRack || (currentSlot != null && currentSlot.Type == ResistorSlotType.Holder);

        public event Action<ResistorSlot> OnSlotChanged;
        public event Action<ResistorState> OnStateChanged;

        public void Configure(float resValue, string label, Color band1, Color band2, Color band3, Color band4)
        {
            resistance = resValue;
            resistanceLabel = label;

            SetBandColor(band1Renderer, band1);
            SetBandColor(band2Renderer, band2);
            SetBandColor(band3Renderer, band3);
            SetBandColor(band4Renderer, band4);
        }

        private void SetBandColor(MeshRenderer rend, Color col)
        {
            if (rend != null)
            {
                rend.material.color = col;
            }
        }

        public void SetState(ResistorState newState)
        {
            if (state != newState)
            {
                state = newState;
                OnStateChanged?.Invoke(state);
            }
        }

        public void AssignSlot(ResistorSlot slot)
        {
            currentSlot = slot;
            OnSlotChanged?.Invoke(slot);
        }

        public void SnapToTransform(Transform targetTransform)
        {
            if (targetTransform == null) return;
            transform.position = targetTransform.position;
            transform.rotation = targetTransform.rotation;
        }
    }
}
