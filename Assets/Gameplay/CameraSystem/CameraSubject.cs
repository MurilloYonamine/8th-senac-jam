/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Ponto de integração entre robôs e o sistema de câmeras.
 */
using SenacJam.Core.Services.ServiceLocator;
using UnityEngine;

namespace SenacJam.Gameplay.CameraSystem
{
    public sealed class CameraSubject : MonoBehaviour
    {
        private ICameraService cameraService;
        [SerializeField] private CameraRobotSlot slot;

        public CameraRobotSlot Slot => slot;
        public bool IsCombined { get; private set; }

        private void Start()
        {
            cameraService = ServiceLocator.Get<ICameraService>();
            cameraService?.RegisterSubject(this);
        }

        private void OnDisable()
        {
            cameraService?.UnregisterSubject(this);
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
