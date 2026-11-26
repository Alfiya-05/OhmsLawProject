using UnityEngine;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Electrical
{
    [RequireComponent(typeof(Rigidbody))]
    public class FixedResistorComponent : MonoBehaviour
    {
        [Header("Electrical Specifications")]
        [SerializeField] private float resistance = 20.0f; // 20 ohms per PRD

        [Header("Terminals")]
        [SerializeField] private TerminalSocket terminalA;
        [SerializeField] private TerminalSocket terminalA2;
        [SerializeField] private TerminalSocket terminalB;
        [SerializeField] private TerminalSocket terminalB2;

        [Header("Interchangeable Resistor Slot")]
        [SerializeField] private ResistorSlot resistorSlot;

        public ResistorSlot Slot => resistorSlot;
        public bool HasResistor => resistorSlot == null || !resistorSlot.IsEmpty;
        public float Resistance
        {
            get
            {
                if (resistorSlot != null)
                {
                    return !resistorSlot.IsEmpty ? resistorSlot.OccupyingResistor.Resistance : 0.0f;
                }
                return resistance;
            }
        }
        public TerminalSocket TerminalA => terminalA;
        public TerminalSocket TerminalA2
        {
            get
            {
                if (terminalA2 == null)
                {
                    ResolveTerminals();
                }
                return terminalA2 != null ? terminalA2 : terminalA;
            }
        }
        public TerminalSocket TerminalB => terminalB;
        public TerminalSocket TerminalB2
        {
            get
            {
                if (terminalB2 == null)
                {
                    ResolveTerminals();
                }
                return terminalB2 != null ? terminalB2 : terminalB;
            }
        }

        private Rigidbody _rigidbody;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
            }

            ResolveTerminals();
            ResolveSlot();
        }

        public void ResolveSlot()
        {
            if (resistorSlot == null)
            {
                resistorSlot = GetComponentInChildren<ResistorSlot>();
            }
        }

        public void SetSlot(ResistorSlot slot)
        {
            resistorSlot = slot;
        }

        private void ResolveTerminals()
        {
            if (terminalA == null || terminalA2 == null || terminalB == null || terminalB2 == null)
            {
                var sockets = GetComponentsInChildren<TerminalSocket>(true);
                foreach (var s in sockets)
                {
                    if (s.name == "Term_Resistor_A" && terminalA == null) terminalA = s;
                    else if (s.name == "Term_Resistor_A2") terminalA2 = s;
                    else if (s.name == "Term_Resistor_B" && terminalB == null) terminalB = s;
                    else if (s.name == "Term_Resistor_B2") terminalB2 = s;
                }
            }
        }

        public void SetupTerminals(TerminalSocket termA, TerminalSocket termB, TerminalSocket termA2 = null, TerminalSocket termB2 = null)
        {
            terminalA = termA;
            terminalB = termB;
            terminalA2 = termA2;
            terminalB2 = termB2;
        }
    }
}
