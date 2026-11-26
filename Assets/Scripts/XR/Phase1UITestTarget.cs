using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FinalOhmsLaw.XR
{
    public class Phase1UITestTarget : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Button triggerTestButton;
        [SerializeField] private Button locomotionModeButton;
        [SerializeField] private Button resetTestButton;

        [Header("Visual Feedback")]
        [SerializeField] private Image statusBadge;
        [SerializeField] private Color defaultColor = new Color(0.2f, 0.4f, 0.8f, 1f);
        [SerializeField] private Color successColor = new Color(0.1f, 0.7f, 0.3f, 1f);

        private int clickCount = 0;

        private void Start()
        {
            if (triggerTestButton != null)
                triggerTestButton.onClick.AddListener(OnTriggerButtonClicked);

            if (locomotionModeButton != null)
                locomotionModeButton.onClick.AddListener(OnLocomotionButtonClicked);

            if (resetTestButton != null)
                resetTestButton.onClick.AddListener(OnResetClicked);

            UpdateStatusUI("Ray Interaction Ready. Aim ray and press Trigger.");
        }

        private void OnTriggerButtonClicked()
        {
            clickCount++;
            if (statusBadge != null) statusBadge.color = successColor;
            UpdateStatusUI($"Trigger Click Verified! (Total Clicks: {clickCount})");
            Debug.Log($"[Phase1UITestTarget] Trigger Ray Click Verified. Count = {clickCount}");
        }

        private void OnLocomotionButtonClicked()
        {
            if (statusBadge != null) statusBadge.color = successColor;
            UpdateStatusUI("Locomotion Active: Left Stick Move | Right Stick Snap Turn");
            Debug.Log("[Phase1UITestTarget] Locomotion UI Button Clicked.");
        }

        private void OnResetClicked()
        {
            clickCount = 0;
            if (statusBadge != null) statusBadge.color = defaultColor;
            UpdateStatusUI("Interaction state reset. Ready for input.");
            Debug.Log("[Phase1UITestTarget] Interaction test reset.");
        }

        public void UpdateStatusUI(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }
    }
}
