/*
 * Author: Murillo Gomes Yonamine
 * Date: 09/12/2026
 * Description: Aplica os efeitos externos do estado de combinação dos robôs.
 */
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Magnetic;
using UnityEngine;

namespace SenacJam.Gameplay.Robots
{
    [DisallowMultipleComponent]
    public sealed class RobotCombinationEffects : MonoBehaviour
    {
        private RobotCombinationController _controller;
        private Transform _robotA;
        private Transform _robotV;

        public void Initialize(
            RobotCombinationController controller,
            Transform robotA,
            Transform robotV)
        {
            Unsubscribe();

            _controller = controller;
            _robotA = robotA;
            _robotV = robotV;

            if (_controller == null)
                return;

            _controller.AnimationStateChanged += OnAnimationStateChanged;
            _controller.Combined += OnCombined;
            _controller.Separated += OnSeparated;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void OnAnimationStateChanged(bool animating)
        {
            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.SetZoneEvaluationSuspended(animating);
        }

        private void OnCombined()
        {
            SetMagneticCombinedMode(true);

            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.SetCombined(true);
        }

        private void OnSeparated()
        {
            SetMagneticCombinedMode(false);

            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.SetCombined(false);
        }

        private void SetMagneticCombinedMode(bool combined)
        {
            if (_robotA != null && _robotA.TryGetComponent(out MagneticInteractor interactorA))
                interactorA.SetCombinedMode(combined);

            if (_robotV != null && _robotV.TryGetComponent(out MagneticInteractor interactorV))
                interactorV.SetCombinedMode(combined);
        }

        private void Unsubscribe()
        {
            if (_controller == null)
                return;

            _controller.AnimationStateChanged -= OnAnimationStateChanged;
            _controller.Combined -= OnCombined;
            _controller.Separated -= OnSeparated;
            _controller = null;
        }
    }
}
