using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Instruments
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class MeterControlButton : MonoBehaviour
    {
        [SerializeField] private DigitalMeterDisplay targetMeter;
        [SerializeField] private float stepSign = 1f; // +1 for Plus, -1 for Minus

        private XRSimpleInteractable _interactable;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.constraints = RigidbodyConstraints.FreezeAll;
            }

            if (targetMeter == null)
            {
                targetMeter = GetComponentInParent<DigitalMeterDisplay>();
            }

            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnButtonPressed);
                _interactable.selectEntered.AddListener(OnButtonPressed);
            }
        }

        public void Configure(DigitalMeterDisplay meter, float sign)
        {
            targetMeter = meter;
            stepSign = sign >= 0f ? 1f : -1f;
        }

        public void Press()
        {
            if (targetMeter == null)
            {
                targetMeter = GetComponentInParent<DigitalMeterDisplay>();
            }
            if (targetMeter == null) return;

            bool success = targetMeter.OnControlButtonPressed(stepSign);
            if (success)
            {
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetKnobTickClip(), transform.position, 0.7f);
            }
            else
            {
                ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetErrorClip(), transform.position, 0.4f);
            }
        }

        private void OnButtonPressed(SelectEnterEventArgs args)
        {
            Press();
        }

        private void OnDestroy()
        {
            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnButtonPressed);
            }
        }
    }
}
