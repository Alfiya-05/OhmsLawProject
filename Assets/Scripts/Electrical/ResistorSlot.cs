using System;
using UnityEngine;

namespace FinalOhmsLaw.Electrical
{
    public enum ResistorSlotType
    {
        Holder,
        Parking,
        CircuitInstallation
    }

    public class ResistorSlot : MonoBehaviour
    {
        [Header("Slot Identity")]
        [SerializeField] private ResistorSlotType slotType = ResistorSlotType.Holder;
        [SerializeField] private string slotName = "Slot_1";
        [SerializeField] private Transform snapPoint;

        [Header("State")]
        [SerializeField] private InterchangeableResistor occupyingResistor;

        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer cradleRenderer;
        [SerializeField] private Color normalColor = new Color(0.25f, 0.28f, 0.32f);
        [SerializeField] private Color hoverColor = new Color(0.2f, 0.8f, 1.0f);

        public ResistorSlotType Type => slotType;
        public string SlotName => slotName;
        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;
        public InterchangeableResistor OccupyingResistor => occupyingResistor;
        public bool IsEmpty => occupyingResistor == null;

        public event Action<InterchangeableResistor> OnResistorPlaced;
        public event Action<InterchangeableResistor> OnResistorRemoved;

        private Material _dynamicMat;

        private void Awake()
        {
            if (snapPoint == null)
            {
                var snap = transform.Find("SnapPoint");
                snapPoint = snap != null ? snap : transform;
            }

            if (cradleRenderer != null)
            {
                _dynamicMat = cradleRenderer.material;
                SetCradleColor(normalColor);
            }
        }

        public void SetHighlight(bool isHovered)
        {
            SetCradleColor(isHovered ? hoverColor : normalColor);
        }

        private void SetCradleColor(Color c)
        {
            if (_dynamicMat != null)
            {
                _dynamicMat.color = c;
            }
        }

        public bool TryPlace(InterchangeableResistor resistor)
        {
            if (resistor == null || occupyingResistor != null)
            {
                return false;
            }

            // 1. Transition state to Placing
            resistor.SetState(ResistorState.Placing);
            occupyingResistor = resistor;

            var targetSnap = SnapPoint != null ? SnapPoint : transform;

            // 2. Stop controller-following: clear any parent hierarchy
            resistor.transform.SetParent(null, true);

            // 3. Reparent to target snap point
            resistor.transform.SetParent(targetSnap, false);
            resistor.transform.localPosition = Vector3.zero;
            resistor.transform.localRotation = Quaternion.identity;

            // 4. Configure Rigidbody: completely freeze in place with zero velocity to prevent physical twitch
            var rb = resistor.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                rb.constraints = RigidbodyConstraints.FreezeAll;
                rb.position = targetSnap.position;
                rb.rotation = targetSnap.rotation;
            }

            // 5. Suppress collision between slot collider and occupying resistor collider
            var slotCol = GetComponent<Collider>();
            var resCol = resistor.GetComponent<Collider>();
            if (slotCol != null && resCol != null)
            {
                Physics.IgnoreCollision(slotCol, resCol, true);
            }

            Physics.SyncTransforms();

            // 6. Settle into final state based on slot type
            ResistorState finalState = slotType switch
            {
                ResistorSlotType.Holder => ResistorState.InRack,
                ResistorSlotType.Parking => ResistorState.Parked,
                ResistorSlotType.CircuitInstallation => ResistorState.Installed,
                _ => ResistorState.InRack
            };
            resistor.SetState(finalState);
            resistor.AssignSlot(this);

            OnResistorPlaced?.Invoke(resistor);
            return true;
        }

        public InterchangeableResistor RemoveResistor()
        {
            if (occupyingResistor == null)
            {
                return null;
            }

            var removed = occupyingResistor;
            occupyingResistor = null;

            // Re-enable collision between slot collider and resistor
            var slotCol = GetComponent<Collider>();
            var resCol = removed.GetComponent<Collider>();
            if (slotCol != null && resCol != null)
            {
                Physics.IgnoreCollision(slotCol, resCol, false);
            }

            removed.AssignSlot(null);

            OnResistorRemoved?.Invoke(removed);
            return removed;
        }

        public void SetInitialResistor(InterchangeableResistor resistor)
        {
            occupyingResistor = resistor;
            if (resistor != null)
            {
                var targetSnap = SnapPoint != null ? SnapPoint : transform;
                resistor.transform.SetParent(targetSnap, false);
                resistor.transform.localPosition = Vector3.zero;
                resistor.transform.localRotation = Quaternion.identity;

                var rb = resistor.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.interpolation = RigidbodyInterpolation.None;
                    rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    rb.constraints = RigidbodyConstraints.FreezeAll;
                    rb.position = targetSnap.position;
                    rb.rotation = targetSnap.rotation;
                }

                var slotCol = GetComponent<Collider>();
                var resCol = resistor.GetComponent<Collider>();
                if (slotCol != null && resCol != null)
                {
                    Physics.IgnoreCollision(slotCol, resCol, true);
                }

                ResistorState finalState = slotType switch
                {
                    ResistorSlotType.Holder => ResistorState.InRack,
                    ResistorSlotType.Parking => ResistorState.Parked,
                    ResistorSlotType.CircuitInstallation => ResistorState.Installed,
                    _ => ResistorState.InRack
                };
                resistor.SetState(finalState);
                resistor.AssignSlot(this);
            }
        }
    }
}
