using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FinalOhmsLaw.Audio;
using FinalOhmsLaw.Electrical;

namespace FinalOhmsLaw.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class ComponentPlacementSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [SerializeField] private string socketId = "Bay_Battery";
        [SerializeField] private string acceptedTag = "Battery";
        [SerializeField] private Transform snapTransform;
        [SerializeField] private float snapDistance = 0.12f;

        [Header("Visual Outline")]
        [SerializeField] private MeshRenderer outlineRenderer;
        [SerializeField] private Color normalColor = new Color(0.3f, 0.4f, 0.5f, 0.4f);
        [SerializeField] private Color hoverColor = new Color(0.2f, 0.8f, 0.4f, 0.8f);

        [Header("Placed State")]
        [SerializeField] private GameObject currentPlacedObject;

        public string SocketId => socketId;
        public float SnapDistance => snapDistance;
        public GameObject CurrentPlacedObject => currentPlacedObject;
        public bool IsOccupied => currentPlacedObject != null;
        public bool IsWithinSnapDistance(Vector3 pos) => Vector3.Distance(snapTransform != null ? snapTransform.position : transform.position, pos) <= snapDistance;

        public event Action<GameObject> OnComponentPlaced;
        public event Action<GameObject> OnComponentRemoved;

        private Material _dynamicMat;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            if (snapTransform == null) snapTransform = transform;

            if (outlineRenderer != null)
            {
                _dynamicMat = outlineRenderer.material;
                SetOutlineColor(normalColor);
            }
        }

        private void Start()
        {
            if (currentPlacedObject != null)
            {
                PlaceComponent(currentPlacedObject);
            }
        }

        public void Initialize(string id, string accepted, Transform snap, MeshRenderer outline)
        {
            socketId = id;
            acceptedTag = accepted;
            snapTransform = snap;
            outlineRenderer = outline;
        }

        public void PlaceComponent(GameObject obj)
        {
            if (obj == null) return;
            currentPlacedObject = obj;

            var rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            obj.transform.position = snapTransform.position;
            obj.transform.rotation = snapTransform.rotation;

            var battery = obj.GetComponent<BatteryComponent>();
            if (battery != null)
            {
                battery.SetInstalledState(true);
            }

            // Subscribe to grab event to detect removal
            var grab = obj.GetComponent<XRGrabInteractable>();
            if (grab != null)
            {
                grab.selectEntered.AddListener(OnGrabbedWhilePlaced);
            }

            ProceduralAudioUtility.PlayClipAt(ProceduralAudioUtility.GetPlugSnapClip(), snapTransform.position, 0.6f);
            SetOutlineColor(normalColor);

            OnComponentPlaced?.Invoke(obj);
            Debug.Log($"[ComponentPlacementSocket] {obj.name} placed in {socketId}");
        }

        private void OnGrabbedWhilePlaced(SelectEnterEventArgs args)
        {
            if (currentPlacedObject == null) return;

            var obj = currentPlacedObject;
            currentPlacedObject = null;

            var grab = obj.GetComponent<XRGrabInteractable>();
            if (grab != null)
            {
                grab.selectEntered.RemoveListener(OnGrabbedWhilePlaced);
            }

            var battery = obj.GetComponent<BatteryComponent>();
            if (battery != null)
            {
                battery.SetInstalledState(false);
            }

            var rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
            }

            OnComponentRemoved?.Invoke(obj);
            Debug.Log($"[ComponentPlacementSocket] {obj.name} removed from {socketId}");
        }

        public void RemoveComponent()
        {
            if (currentPlacedObject == null) return;
            var obj = currentPlacedObject;
            currentPlacedObject = null;

            var battery = obj.GetComponent<BatteryComponent>();
            if (battery != null)
            {
                battery.SetInstalledState(false);
            }

            OnComponentRemoved?.Invoke(obj);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsOccupied) return;
            if (string.IsNullOrEmpty(acceptedTag) || other.name.Contains(acceptedTag) || other.GetComponent<BatteryComponent>() != null)
            {
                SetOutlineColor(hoverColor);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsOccupied)
            {
                SetOutlineColor(normalColor);
            }
        }

        private void SetOutlineColor(Color c)
        {
            if (_dynamicMat != null)
            {
                _dynamicMat.color = c;
            }
        }

        private void OnDestroy()
        {
            if (_dynamicMat != null)
            {
                Destroy(_dynamicMat);
            }
        }
    }
}
