/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Ponto de integração entre robôs e o sistema de câmeras.
 */
using UnityEngine;

namespace SenacJam.CameraSystem
{
    public sealed class CameraSubject : MonoBehaviour
    {
        [SerializeField] private CameraRobotSlot slot;

        public CameraRobotSlot Slot => slot;
        public bool IsCombined { get; private set; }

        private void OnEnable()
        {
            CameraService service = FindFirstObjectByType<CameraService>();
            if (service != null)
                service.RegisterSubject(this);
        }

        private void OnDisable()
        {
            CameraService service = FindFirstObjectByType<CameraService>();
            if (service != null)
                service.UnregisterSubject(this);
        }

        public void SetSlot(CameraRobotSlot value)
        {
            slot = value;
        }

        public void SetCombined(bool combined)
        {
            IsCombined = combined;
        }
    }
}
