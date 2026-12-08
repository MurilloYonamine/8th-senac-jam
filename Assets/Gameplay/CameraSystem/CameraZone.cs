/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Região de detecção e enquadramentos Cinemachine de uma área.
 */
using Unity.Cinemachine;
using UnityEngine;

namespace SenacJam.Gameplay.CameraSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CameraZone : MonoBehaviour
    {
        [SerializeField] private string zoneId = "Zone";
        [SerializeField] private int priority;
        [SerializeField] private BoxCollider detectionVolume;
        [Header("Enquadramentos")]
        [SerializeField] private CinemachineCamera sharedCamera;
        [SerializeField] private CinemachineCamera splitCameraA;
        [SerializeField] private CinemachineCamera splitCameraV;
        [SerializeField] private Color gizmoColor = new Color(0.15f, 0.55f, 0.95f, 0.2f);

        public string ZoneId => zoneId;
        public int Priority => priority;
        public BoxCollider DetectionVolume => detectionVolume;
        public CinemachineCamera SharedCamera => sharedCamera;
        public CinemachineCamera SplitCameraA => splitCameraA;
        public CinemachineCamera SplitCameraV => splitCameraV;

        private void Reset()
        {
            detectionVolume = GetComponent<BoxCollider>();
            detectionVolume.isTrigger = true;
        }

        private void Awake()
        {
            if (detectionVolume == null)
                detectionVolume = GetComponent<BoxCollider>();

            detectionVolume.isTrigger = true;
        }

        public bool Contains(Vector3 worldPosition)
        {
            return detectionVolume != null && detectionVolume.bounds.Contains(worldPosition);
        }

        public void Configure(string id, int zonePriority, BoxCollider volume, CinemachineCamera shared, CinemachineCamera splitA, CinemachineCamera splitV)
        {
            zoneId = id;
            priority = zonePriority;
            detectionVolume = volume;
            sharedCamera = shared;
            splitCameraA = splitA;
            splitCameraV = splitV;
        }

        private void OnDrawGizmosSelected()
        {
            BoxCollider volume = detectionVolume != null ? detectionVolume : GetComponent<BoxCollider>();
            if (volume == null) return;

            Gizmos.color = gizmoColor;
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(volume.center, volume.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.9f);
            Gizmos.DrawWireCube(volume.center, volume.size);
            Gizmos.matrix = oldMatrix;
        }
    }
}
