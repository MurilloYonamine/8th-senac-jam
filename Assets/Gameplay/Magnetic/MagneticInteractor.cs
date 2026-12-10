/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Encontra e ativa o alvo magnético compatível mais próximo.
 */
using System;
using System.Collections.Generic;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Pause;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticInteractor : MonoBehaviour, IPausable
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private CameraRobotSlot robotSlot;
        [SerializeField] private MagneticColor sourceColor = MagneticColor.Red;
        [SerializeField] private MagneticColor combinedColor = MagneticColor.Purple;
        [SerializeField, Min(0f)] private float interactionRadius = 2f;
        [SerializeField, Min(0f)] private float maxControlDistance = 6f;
        [SerializeField, Min(0f)] private float objectControlSpeed = 3f;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private Transform interactionOrigin;

        [Header("Feedback")]
        [SerializeField] private MagneticVFX magneticVfx;

        public MagneticColor SourceColor => _isCombined && robotSlot == CameraRobotSlot.A
            ? combinedColor
            : sourceColor;
        public bool IsCombined => _isCombined;
        public float InteractionRadius => interactionRadius;
        public bool IsInteracting => _activeTarget != null;

        public event Action<MagneticInteractionTarget> InteractionSucceeded;
        public event Action<MagneticInteractor, MagneticInteractionTarget> InteractionSucceededWith;
        public event Action<MagneticInteractionTarget> InteractionEnded;

        private InputAction _interactionAction;
        private InputAction _moveAction;
        private MagneticInteractionTarget _activeTarget;
        private ICameraService _cameraService;
        private Vector3 _lockedForward;
        private Vector3 _lockedRight;
        private bool _hasLockedBasis;
        private bool _isCombined;
        private bool _reportedMissingInputActions;
        private bool _isPaused;

        private void Awake()
        {
            if (magneticVfx == null)
                magneticVfx = GetComponentInChildren<MagneticVFX>(true);

            ConfigureInteractionAction();
        }

        private void OnEnable()
        {
            _interactionAction?.Enable();
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Register(this);
        }

        private void OnDisable()
        {
            _interactionAction?.Disable();
            EndInteraction();
            magneticVfx?.SetAvailableTarget(null);
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Unregister(this);
        }

        private void Update()
        {
            if (ServiceLocator.TryGet(out IGameStateService state) &&
                state.CurrentState != GameState.Playing)
            {
                EndInteraction();
                return;
            }

            if (_isPaused)
            {
                magneticVfx?.SetAvailableTarget(null);
                return;
            }

            if (_activeTarget != null)
            {
                if (_activeTarget.Cargo.IsAccepted ||
                    Vector3.Distance(GetInteractionOrigin(), _activeTarget.transform.position) > maxControlDistance)
                {
                    EndInteraction();
                    return;
                }

                if (_interactionAction != null && _interactionAction.WasPressedThisFrame())
                {
                    EndInteraction();
                    return;
                }

                ControlActiveTarget();
                return;
            }

            magneticVfx?.SetAvailableTarget(FindClosestCompatibleTarget());

            if (_interactionAction != null && _interactionAction.WasPressedThisFrame())
                TryInteract();
        }

        public void OnPause()
        {
            _isPaused = true;
            if (_activeTarget != null)
                _activeTarget.Move(Vector3.zero, Time.deltaTime);
            magneticVfx?.SetAvailableTarget(null);
        }

        public void OnResume()
        {
            _isPaused = false;
        }

        public void SetCombinedMode(bool combined)
        {
            if (_isCombined == combined)
                return;

            EndInteraction();
            _isCombined = combined;
            magneticVfx?.SetAvailableTarget(null);
            ConfigureInteractionAction();
        }

        public bool TryInteract()
        {
            if (_activeTarget != null)
                return false;

            MagneticInteractionTarget target = FindClosestCompatibleTarget();
            if (target == null || !target.TryInteract(this, SourceColor))
                return false;

            bool isInstantInteraction = target.IsInstantInteraction;
            if (!isInstantInteraction)
                _activeTarget = target;
            // TODO PEDRO: Coloca o audio aqui — feedback magnético A, V ou AV ao iniciar.
            InteractionSucceeded?.Invoke(target);
            InteractionSucceededWith?.Invoke(this, target);
            if (isInstantInteraction)
                InteractionEnded?.Invoke(target);
            return true;
        }

        public void EndInteraction()
        {
            if (_activeTarget == null)
                return;

            MagneticInteractionTarget target = _activeTarget;
            _activeTarget = null;
            ResetLockedBasis();
            if (target != null)
                target.EndInteraction(this);
            // TODO PEDRO: Coloca o audio aqui — fim/rejeição do loop magnético.
            InteractionEnded?.Invoke(target);
        }

        public MagneticInteractionTarget FindClosestCompatibleTarget()
        {
            Vector3 origin = GetInteractionOrigin();
            Collider[] colliders = Physics.OverlapSphere(origin, interactionRadius, targetLayers);
            MagneticInteractionTarget closestTarget = null;
            float closestDistance = float.PositiveInfinity;
            var visitedTargets = new HashSet<MagneticInteractionTarget>();

            for (int i = 0; i < colliders.Length; i++)
            {
                MagneticInteractionTarget target = colliders[i].GetComponentInParent<MagneticInteractionTarget>();

                bool shouldSkipTarget = target == null || !visitedTargets.Add(target) || !target.IsAvailable || !MagneticColorRules.CanInteract(SourceColor, target.RequiredColor);

                if (shouldSkipTarget) continue;

                float distance = (target.transform.position - origin).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closestTarget = target;
            }

            return closestTarget;
        }

        private void ConfigureInteractionAction()
        {
            _interactionAction?.Disable();
            _interactionAction = null;

            if (inputActions == null)
            {
                if (!_reportedMissingInputActions)
                {
                    Debug.LogError("Input Actions asset is required by MagneticInteractor.", this);
                    _reportedMissingInputActions = true;
                }

                return;
            }

            InputActionMap playerMap = inputActions.FindActionMap("Player", true);
            _moveAction = playerMap.FindAction(robotSlot == CameraRobotSlot.A ? "MoveA" : "MoveV", true);

            if (_isCombined && robotSlot == CameraRobotSlot.V)
                return;

            string actionName = _isCombined
                ? "MagneticAV"
                : robotSlot == CameraRobotSlot.A ? "MagneticA" : "MagneticV";
            _interactionAction = playerMap.FindAction(actionName, true);

            if (isActiveAndEnabled)
                _interactionAction.Enable();
        }

        private void ControlActiveTarget()
        {
            if (_moveAction == null || Time.deltaTime <= 0f)
                return;

            Vector3 input = _moveAction.ReadValue<Vector3>();
            Vector2 inputDirection = new Vector2(input.x, input.y + input.z);
            if (inputDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                _activeTarget.Move(Vector3.zero, Time.deltaTime);
                ResetLockedBasis();
                return;
            }

            if (!_hasLockedBasis)
            {
                _cameraService = ServiceLocator.TryGet(out ICameraService cameraService)
                    ? cameraService
                    : null;

                if (_cameraService == null ||
                    !_cameraService.TryGetMovementBasis(robotSlot, out _lockedForward, out _lockedRight))
                {
                    _activeTarget.Move(Vector3.zero, Time.deltaTime);
                    return;
                }

                _hasLockedBasis = true;
            }

            Vector3 movement = _lockedRight * inputDirection.x + _lockedForward * inputDirection.y;
            Vector3 clampedMovement = Vector3.ClampMagnitude(movement, 1f);
            _activeTarget.Move(clampedMovement * objectControlSpeed * Time.deltaTime, Time.deltaTime);
        }

        private void ResetLockedBasis()
        {
            _hasLockedBasis = false;
            _lockedForward = Vector3.zero;
            _lockedRight = Vector3.zero;
        }

        private Vector3 GetInteractionOrigin()
        {
            return interactionOrigin != null ? interactionOrigin.position : transform.position;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = GetInteractionOrigin();
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, interactionRadius);
        }
    }
}
