using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;
using FinalOhmsLaw.Education;
using FinalOhmsLaw.Audio;

namespace FinalOhmsLaw.Interaction
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class RecordButtonDesk : MonoBehaviour
    {
        [SerializeField] private LiveGraphDisplay liveGraph;
        [SerializeField] private MeshRenderer buttonCapRenderer;
        [SerializeField] private Color normalColor = new Color(0.15f, 0.65f, 0.95f);
        [SerializeField] private Color pressedSuccessColor = new Color(0.1f, 0.9f, 0.3f);
        [SerializeField] private Color pressedFailColor = new Color(0.9f, 0.2f, 0.15f);

        private XRSimpleInteractable _interactable;
        private Material _dynamicMat;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            if (_interactable != null)
            {
                _interactable.selectEntered.AddListener(OnButtonPressed);
            }

            if (buttonCapRenderer == null)
            {
                buttonCapRenderer = GetComponent<MeshRenderer>();
            }

            if (buttonCapRenderer != null)
            {
                _dynamicMat = buttonCapRenderer.material;
                SetColor(normalColor);
            }

            if (liveGraph == null)
            {
                liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
            }

            EnsureButtonLabel();
        }

        private void EnsureButtonLabel()
        {
            var existingLabel = transform.Find("Label_RecordReading");
            if (existingLabel == null)
            {
                var labelObj = new GameObject("Label_RecordReading");
                labelObj.transform.SetParent(transform, false);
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

        private void OnDestroy()
        {
            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnButtonPressed);
            }

            if (_dynamicMat != null)
            {
                Destroy(_dynamicMat);
            }
        }

        private void OnButtonPressed(SelectEnterEventArgs args)
        {
            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetSwitchClackClip(), transform.position, 0.7f);

            bool success = false;
            if (ExperimentManager.Instance != null)
            {
                success = ExperimentManager.Instance.TryRecordReading();
            }
            else
            {
                if (liveGraph == null)
                {
                    liveGraph = UnityEngine.Object.FindFirstObjectByType<LiveGraphDisplay>();
                }
                if (liveGraph != null)
                {
                    success = liveGraph.TryRecordCurrentMeasurement();
                }
            }

            SetColor(success ? pressedSuccessColor : pressedFailColor);
            Invoke(nameof(ResetColor), 0.35f);
        }

        private void ResetColor()
        {
            SetColor(normalColor);
        }

        private void SetColor(Color c)
        {
            if (_dynamicMat != null)
            {
                _dynamicMat.color = c;
            }
        }
    }
}
