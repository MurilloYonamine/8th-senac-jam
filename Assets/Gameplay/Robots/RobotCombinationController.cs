/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Coordena os inputs e a combinação temporária dos robôs A e V.
 */
using System;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Save;
using SenacJam.Core.Services.ServiceLocator;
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
        [Header("Posição quando combinado")]
        [SerializeField, Tooltip("Deslocamento local do Robô V em relação ao Robô A. Pode ser alterado durante o Play Mode.")]
        private Vector3 combinedPositionOffset;
        [SerializeField] private UnityEvent onCombined = new UnityEvent();
        [SerializeField] private UnityEvent onSeparated = new UnityEvent();

        public bool IsCombined => _session != null && _session.IsCombined;
        public bool IsAnimating => _isAnimating;
        public float RemainingCombineTime => _session != null ? _session.RemainingTime : 0f;

        public event Action Combined;
        public event Action Separated;
        public event Action<bool> AnimationStateChanged;

        private InputAction _combine;
        private RobotCombinationSession _session;
        private bool _isAnimating;
        private RobotCombinationEffects _effects;

        private void Awake()
        {
            _session = new RobotCombinationSession(combineDuration, combineDistance);
            ConfigureInputActions();
            if (combinationAnimation == null)
                combinationAnimation = GetComponent<RobotCombinationAnimation>();

            _effects = GetComponent<RobotCombinationEffects>();
            if (_effects == null)
                _effects = gameObject.AddComponent<RobotCombinationEffects>();
            _effects.Initialize(this, robotA, robotV);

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
            if (ServiceLocator.TryGet(out IGameStateService state) &&
                state.CurrentState != GameState.Playing)
                return;

            bool shouldSkipUpdate = robotA == null || robotV == null || _session == null;
            if (shouldSkipUpdate) return;

            if (_combine != null && _combine.WasPressedThisFrame())
            {
                // TODO PEDRO: Coloca o audio aqui — beep comum do comando de combinação A/V.
                ToggleCombination();
            }

            if (!_isAnimating && _session.Tick(Time.deltaTime))
                Separate();

            if (!_isAnimating && _session.IsCombined && combinationAnimation != null)
                combinationAnimation.SetCombinedPositionOffset(robotA, robotV, combinedPositionOffset);
        }

        public void Configure(InputActionAsset actions, Transform robotATransform, Transform robotVTransform)
        {
            _combine?.Disable();

            inputActions = actions;
            robotA = robotATransform;
            robotV = robotVTransform;
            _effects?.Initialize(this, robotA, robotV);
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

            if (ServiceLocator.TryGet(out ISaveService saveService))
                saveService.SaveNow("before-combination");

            _isAnimating = true;
            AnimationStateChanged?.Invoke(true);
            if (!combinationAnimation.PlayCombine(robotA, robotV, combinedPositionOffset))
            {
                _isAnimating = false;
                AnimationStateChanged?.Invoke(false);
                return false;
            }

            return true;
        }

        public void RestoreCombined(float remainingTime)
        {
            if (robotA == null || robotV == null || _session == null)
                return;
            _isAnimating = false;
            _session.RestoreCombined(remainingTime);
            robotV.SetParent(robotA, true);
        }

        private void OnCombineAnimationFinished(bool completed)
        {
            if (!_isAnimating)
                return;

            _isAnimating = false;
            if (completed && _session.BeginCombine())
            {
                robotV.SetParent(robotA, true);
                // TODO PEDRO: Coloca o audio aqui — transformação/união do AV e beep de confirmação.
                // TODO PEDRO: Coloca o audio aqui — tic-tac enquanto o AV permanece combinado.
                onCombined.Invoke();
                Combined?.Invoke();
                AnimationStateChanged?.Invoke(false);
                return;
            }

            AnimationStateChanged?.Invoke(false);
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
            AnimationStateChanged?.Invoke(true);
            if (!combinationAnimation.PlaySeparation())
            {
                _isAnimating = false;
                AnimationStateChanged?.Invoke(false);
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

            // TODO PEDRO: Coloca o audio aqui — desmontagem do AV e beep de separação.
            onSeparated.Invoke();
            Separated?.Invoke();
            AnimationStateChanged?.Invoke(false);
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

    }
}
