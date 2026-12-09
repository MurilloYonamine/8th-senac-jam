/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Coordena os inputs e a combinação temporária dos robôs A e V.
 */
using System;
using SenacJam.Gameplay.Magnetic;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Gameplay.CameraSystem;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.Robots
{
    public sealed class RobotCombinationController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform robotA;
        [SerializeField] private Transform robotV;
        [SerializeField] private RobotCombinationAnimation combinationAnimation;
        [SerializeField, Min(0f)] private float combineDistance = 2f;
        [SerializeField, Min(0f)] private float combineDuration = 15f;
        [SerializeField] private UnityEvent onCombined = new UnityEvent();
        [SerializeField] private UnityEvent onSeparated = new UnityEvent();

        public bool IsCombined => _session != null && _session.IsCombined;
        public float RemainingCombineTime => _session != null ? _session.RemainingTime : 0f;

        public event Action Combined;
        public event Action Separated;

        private InputAction _combine;
        private RobotCombinationSession _session;
        private bool _isAnimating;

        private void Awake()
        {
            _session = new RobotCombinationSession(combineDuration, combineDistance);
            ConfigureInputActions();
            if (combinationAnimation == null)
                combinationAnimation = GetComponent<RobotCombinationAnimation>();
            if (combinationAnimation != null)
            {
                combinationAnimation.CombineFinished += OnCombineAnimationFinished;
                combinationAnimation.SeparationFinished += OnSeparationAnimationFinished;
            }
        }

        private void OnEnable()
        {
            _combine?.Enable();
        }

        private void OnDisable()
        {
            _combine?.Disable();
            if (_isAnimating)
                combinationAnimation?.Cancel();
        }

        private void OnDestroy()
        {
            if (_isAnimating)
                combinationAnimation?.Cancel();

            if (combinationAnimation != null)
            {
                combinationAnimation.CombineFinished -= OnCombineAnimationFinished;
                combinationAnimation.SeparationFinished -= OnSeparationAnimationFinished;
            }
        }

        private void Update()
        {
            bool shouldSkipUpdate = robotA == null || robotV == null || _session == null;
            if (shouldSkipUpdate) return;

            if (_combine != null && _combine.WasPressedThisFrame())
                ToggleCombination();

            if (!_isAnimating && _session.Tick(Time.deltaTime))
                Separate();
        }

        public void Configure(InputActionAsset actions, Transform robotATransform, Transform robotVTransform)
        {
            _combine?.Disable();

            inputActions = actions;
            robotA = robotATransform;
            robotV = robotVTransform;
            ConfigureInputActions();

            if (isActiveAndEnabled)
                _combine?.Enable();
        }

        public bool TryCombine()
        {
            if (robotA == null || robotV == null || _session == null)
                return false;

            if (_isAnimating)
                return false;

            if (combinationAnimation == null)
            {
                Debug.LogError("RobotCombinationAnimation is required to combine the robots.", this);
                return false;
            }

            float distance = Vector3.Distance(robotA.position, robotV.position);
            if (!_session.CanCombine(distance))
                return false;

            _isAnimating = true;
            SetCameraZoneEvaluationSuspended(true);
            if (!combinationAnimation.PlayCombine(robotA, robotV))
            {
                _isAnimating = false;
                SetCameraZoneEvaluationSuspended(false);
                return false;
            }

            return true;
        }

        private void OnCombineAnimationFinished(bool completed)
        {
            if (!_isAnimating)
                return;

            _isAnimating = false;
            if (completed && _session.BeginCombine())
            {
                robotV.SetParent(robotA, true);
                SetMagneticCombinedMode(true);
                SetCameraCombined(true);
                SetCameraZoneEvaluationSuspended(false);
                onCombined.Invoke();
                Combined?.Invoke();
                return;
            }

            SetCameraZoneEvaluationSuspended(false);
        }

        private void OnSeparationAnimationFinished(bool completed)
        {
            if (!_isAnimating)
                return;

            CompleteSeparation();
        }

        public void Separate()
        {
            if (_isAnimating || _session == null || !_session.IsCombined)
                return;

            if (combinationAnimation == null)
            {
                Debug.LogError("RobotCombinationAnimation is required to separate the robots.", this);
                CompleteSeparation();
                return;
            }

            _isAnimating = true;
            SetCameraZoneEvaluationSuspended(true);
            if (!combinationAnimation.PlaySeparation())
            {
                _isAnimating = false;
                SetCameraZoneEvaluationSuspended(false);
                CompleteSeparation();
            }
        }

        private void ToggleCombination()
        {
            if (_session.IsCombined)
            {
                Separate();
                return;
            }
            TryCombine();
        }

        private void CompleteSeparation()
        {
            _isAnimating = false;
            _session.Separate();
            robotV?.SetParent(null, true);
            SetMagneticCombinedMode(false);
            SetCameraCombined(false);
            SetCameraZoneEvaluationSuspended(false);

            onSeparated.Invoke();
            Separated?.Invoke();
        }

        private void ConfigureInputActions()
        {
            if (inputActions == null)
            {
                _combine = null;
                return;
            }

            _combine = inputActions.FindActionMap("Player", true).FindAction("Combine", true);
        }

        private static void SetCameraCombined(bool combined)
        {
            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.SetCombined(combined);
        }

        private static void SetCameraZoneEvaluationSuspended(bool suspended)
        {
            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.SetZoneEvaluationSuspended(suspended);
        }

        private void SetMagneticCombinedMode(bool combined)
        {
            if (robotA != null && robotA.TryGetComponent(out MagneticInteractor interactorA))
                interactorA.SetCombinedMode(combined);

            if (robotV != null && robotV.TryGetComponent(out MagneticInteractor interactorV))
                interactorV.SetCombinedMode(combined);
        }
    }
}
