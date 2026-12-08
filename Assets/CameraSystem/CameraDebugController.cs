using System.Collections.Generic;
using UnityEngine;

namespace SenacJam.CameraSystem
{
    /// <summary>
    /// Ferramenta de teste para navegar rapidamente pelas câmeras fixas no Editor/Development Build.
    /// </summary>
    public sealed class CameraDebugController : MonoBehaviour
    {
        [SerializeField] private CameraService cameraService;
        [SerializeField] private CameraSubject subjectA;
        [SerializeField] private CameraSubject subjectV;
        [SerializeField] private CameraZone[] zones;
        [SerializeField] private bool showOverlay = true;

        private readonly List<CameraZone> _orderedZones = new List<CameraZone>();
        private int selectedZone;

        private void Awake()
        {
            if (cameraService == null)
                cameraService = GetComponent<CameraService>();

            if (subjectA == null || subjectV == null)
            {
                CameraSubject[] subjects = GetComponentsInChildren<CameraSubject>(true);
                for (int i = 0; i < subjects.Length; i++)
                {
                    if (subjects[i].Slot == CameraRobotSlot.A) subjectA = subjects[i];
                    if (subjects[i].Slot == CameraRobotSlot.V) subjectV = subjects[i];
                }
            }

            if (zones == null || zones.Length == 0)
                zones = GetComponentsInChildren<CameraZone>(true);

            _orderedZones.Clear();
            _orderedZones.AddRange(zones);
            _orderedZones.Sort((left, right) =>
            {
                int order = ZoneOrder(left.ZoneId).CompareTo(ZoneOrder(right.ZoneId));
                return order != 0 ? order : string.CompareOrdinal(left.ZoneId, right.ZoneId);
            });
        }

        private void SelectSharedZone(int index)
        {
            if (!TryGetZone(index, out CameraZone zone)) return;
            selectedZone = index;

            MoveSubject(subjectA, zone);
            MoveSubject(subjectV, zone);
            subjectA.SetCombined(false);
            subjectV.SetCombined(false);
            cameraService.SetCombined(false);
        }

        private void SetSplitPreview(int indexA, int indexV)
        {
            if (!TryGetZone(indexA, out CameraZone zoneA) ||
                !TryGetZone(indexV, out CameraZone zoneV)) return;

            MoveSubject(subjectA, zoneA);
            MoveSubject(subjectV, zoneV);
            subjectA.SetCombined(false);
            subjectV.SetCombined(false);
            cameraService.SetCombined(false);
        }

        private void SetCombinedPreview()
        {
            cameraService.SetCombined(true);
        }

        private void ResetSplitPreview()
        {
            SetSplitPreview(1, 2);
        }

        private bool TryGetZone(int index, out CameraZone zone)
        {
            zone = null;
            if (index < 0 || index >= _orderedZones.Count) return false;
            zone = _orderedZones[index];
            return zone != null && zone.DetectionVolume != null;
        }

        private static int ZoneOrder(string zoneId)
        {
            switch (zoneId)
            {
                case "Entrance": return 0;
                case "LeftRoom": return 1;
                case "RightRoom": return 2;
                case "CentralHall": return 3;
                case "RearWarehouse": return 4;
                default: return 100;
            }
        }

        private static void MoveSubject(CameraSubject subject, CameraZone zone)
        {
            if (subject != null)
                subject.transform.position = zone.DetectionVolume.bounds.center;
        }

        private void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Event.current.type == EventType.KeyDown)
            {
                switch (Event.current.keyCode)
                {
                    case KeyCode.Alpha1: SelectSharedZone(0); break;
                    case KeyCode.Alpha2: SelectSharedZone(1); break;
                    case KeyCode.Alpha3: SelectSharedZone(2); break;
                    case KeyCode.Alpha4: SelectSharedZone(3); break;
                    case KeyCode.Alpha5: SelectSharedZone(4); break;
                    case KeyCode.RightArrow: SelectSharedZone((selectedZone + 1) % _orderedZones.Count); break;
                    case KeyCode.LeftArrow: SelectSharedZone((selectedZone + _orderedZones.Count - 1) % _orderedZones.Count); break;
                    case KeyCode.S: SetSplitPreview(1, 2); break;
                    case KeyCode.C: SetCombinedPreview(); break;
                    case KeyCode.R: ResetSplitPreview(); break;
                    default: return;
                }
                Event.current.Use();
            }

            if (!showOverlay || cameraService == null) return;

            GUI.Box(new Rect(12f, 12f, 340f, 106f), string.Empty);
            GUI.Label(new Rect(24f, 20f, 320f, 20f), "CAMERA DEBUG");
            GUI.Label(new Rect(24f, 42f, 320f, 20f), "← / →: todas as câmeras | S: Split");
            GUI.Label(new Rect(24f, 62f, 320f, 20f), "C: Combined | R: reset Split");
            GUI.Label(new Rect(24f, 82f, 320f, 20f), $"{cameraService.CurrentMode}: {cameraService.CurrentZoneA?.ZoneId}");
#endif
        }
    }
}
