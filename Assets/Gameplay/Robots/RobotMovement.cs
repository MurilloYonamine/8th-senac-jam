/*
 * Author: Murillo Gomes Yonamine
 * Date: 09/12/2026
 * Description: Aplica movimento relativo à câmera, orienta o robô e sincroniza sua animação.
 */
using System;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Core.Services.GameState;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Magnetic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.Robots
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RobotMovement : MonoBehaviour
    {
        private const float DirectionEpsilon = 0.000001f;

        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private CameraRobotSlot slot;
        [SerializeField, Min(0f)] private float moveSpeed = 3f;
        [SerializeField, Tooltip("Animator do robô. Se vazio, procura um Animator nos filhos.")]
        private Animator animator;
        [SerializeField, Tooltip("Parâmetro float compartilhado pelos controladores dos robôs.")]
        private string animationSpeedParameter = "Speed";
        [SerializeField, Tooltip("Visual que deve olhar para a direção do deslocamento.")]
        private Transform rotationTarget;
        [SerializeField, Min(0f), Tooltip("Velocidade de rotação do visual em graus por segundo.")]
        private float rotationSpeed = 720f;
        [SerializeField, Tooltip("Correção horizontal da frente do modelo, em graus.")]
        private float rotationOffsetY;
        [SerializeField] private bool showGizmos;

        private InputAction _moveAction;
        private bool _hasLockedBasis;
        private bool _hasLiveBasis;
        private Vector3 _lockedForward;
        private Vector3 _lockedRight;
        private Vector3 _liveForward;
        private Vector3 _liveRight;
        private Vector3 _lastMovement;
        private ICameraService _cameraService;
        private RobotMovement _parentMovement;
        private MagneticInteractor _magneticInteractor;
        private Rigidbody _body;
        private Vector3 _pendingMovement;
        private Vector3 _lastObservedBodyPosition;
        private bool _hasObservedBodyPosition;
        private int _animationSpeedParameterHash;

        public CameraRobotSlot Slot => slot;
        public Rigidbody Body => _body;
        public Transform RotationTarget => rotationTarget != null ? rotationTarget : transform;
        public event Action<float> MovementApplied;

        private void Awake()
        {
            RefreshParentMovement();
            _magneticInteractor = GetComponent<MagneticInteractor>();
            _body = GetComponent<Rigidbody>();
            // O movimento é aplicado por MovePosition; detecção discreta pode
            // atravessar os colliders finos das paredes em passos consecutivos.
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _lastObservedBodyPosition = _body.position;
            _hasObservedBodyPosition = true;
            ResolveAnimator();
            if (rotationTarget == null)
                rotationTarget = animator != null ? animator.transform : transform;
            ConfigureInputAction();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _pendingMovement = Vector3.zero;
            _hasObservedBodyPosition = false;
            SetAnimationSpeed(0f);
            ResetDirectionLock();
        }

        private void OnTransformParentChanged()
        {
            RefreshParentMovement();
            ResetDirectionLock();
        }

        private void OnTransformChildrenChanged()
        {
            ResetDirectionLock();
        }

        private void Update()
        {
            if (ServiceLocator.TryGet(out IGameStateService state) &&
                state.CurrentState != GameState.Playing)
            {
                ResetDirectionLock();
                _pendingMovement = Vector3.zero;
                return;
            }

            if (slot == CameraRobotSlot.V && _parentMovement != null)
            {
                ResetDirectionLock();
                _pendingMovement = Vector3.zero;
                return;
            }

            if (_magneticInteractor != null && _magneticInteractor.IsInteracting)
            {
                ResetDirectionLock();
                _pendingMovement = Vector3.zero;
                return;
            }

            _cameraService = ServiceLocator.TryGet(out ICameraService cameraService)
                ? cameraService
                : null;

            _hasLiveBasis = _cameraService != null
                && _cameraService.TryGetMovementBasis(slot, out _liveForward, out _liveRight);

            Vector3 input = _moveAction != null ? _moveAction.ReadValue<Vector3>() : Vector3.zero;
            Vector2 inputDirection = new Vector2(input.x, input.y + input.z);
            if (Time.deltaTime <= 0f || inputDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                ResetDirectionLock();
                _pendingMovement = Vector3.zero;
                return;
            }

            if (!_hasLockedBasis)
            {
                if (!_hasLiveBasis)
                    return;

                _lockedForward = _liveForward;
                _lockedRight = _liveRight;
                _hasLockedBasis = true;
            }

            Vector3 movement = _lockedRight * inputDirection.x + _lockedForward * inputDirection.y;
            _lastMovement = Vector3.ClampMagnitude(movement, 1f);
            _pendingMovement = _lastMovement;
        }

        private void FixedUpdate()
        {
            if (_body == null)
                return;

            if (_body.isKinematic)
            {
                SetAnimationSpeed(0f);
                return;
            }

            float actualSpeed = 0f;
            if (!_hasObservedBodyPosition)
            {
                _lastObservedBodyPosition = _body.position;
                _hasObservedBodyPosition = true;
            }
            else
            {
                Vector3 actualDisplacement = _body.position - _lastObservedBodyPosition;
                _lastObservedBodyPosition = _body.position;
                actualSpeed = Time.fixedDeltaTime > 0f
                    ? actualDisplacement.magnitude / Time.fixedDeltaTime
                    : 0f;
                RotateTowardsMovement(actualDisplacement);
                if (actualDisplacement.sqrMagnitude > DirectionEpsilon)
                    MovementApplied?.Invoke(actualDisplacement.magnitude);
            }
            SetAnimationSpeed(actualSpeed);

            if (_pendingMovement.sqrMagnitude <= Mathf.Epsilon)
            {
                _body.linearVelocity = new Vector3(0f, _body.linearVelocity.y, 0f);
                return;
            }

            Vector3 velocity = _pendingMovement * moveSpeed;
            // TODO PEDRO: Coloca o audio aqui — passos A, V e AV, sincronizados com o movimento.
            _body.linearVelocity = new Vector3(velocity.x, _body.linearVelocity.y, velocity.z);
        }

        private void RotateTowardsMovement(Vector3 actualDisplacement)
        {
            if (rotationTarget == null || rotationSpeed <= 0f)
                return;

            Vector3 horizontalMovement = Vector3.ProjectOnPlane(actualDisplacement, Vector3.up);
            if (horizontalMovement.sqrMagnitude <= DirectionEpsilon)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(horizontalMovement.normalized, Vector3.up);
            targetRotation *= Quaternion.Euler(0f, rotationOffsetY, 0f);
            rotationTarget.rotation = Quaternion.RotateTowards(
                rotationTarget.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime);
        }

        private void ResolveAnimator()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);

            _animationSpeedParameterHash = Animator.StringToHash(animationSpeedParameter);
            if (animator == null || string.IsNullOrWhiteSpace(animationSpeedParameter))
                return;

            bool hasParameter = false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == _animationSpeedParameterHash &&
                    parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasParameter = true;
                    break;
                }
            }

            if (!hasParameter)
            {
                Debug.LogWarning(
                    $"O Animator de {name} não possui um parâmetro float '{animationSpeedParameter}'.",
                    animator);
                animator = null;
            }
        }

        private void SetAnimationSpeed(float actualSpeed)
        {
            if (animator == null)
                return;

            float normalizedSpeed = moveSpeed > DirectionEpsilon
                ? actualSpeed / moveSpeed
                : actualSpeed;
            animator.SetFloat(_animationSpeedParameterHash, Mathf.Clamp01(normalizedSpeed));
        }

        private void RefreshParentMovement()
        {
            _parentMovement = transform.parent != null ? transform.parent.GetComponent<RobotMovement>() : null;
        }

        private void ConfigureInputAction()
        {
            if (inputActions == null) return;

            string actionName = slot == CameraRobotSlot.A ? "MoveA" : "MoveV";
            _moveAction = inputActions.FindActionMap("Player", true).FindAction(actionName, true);
        }

        private void ResetDirectionLock()
        {
            _hasLockedBasis = false;
            _lockedForward = Vector3.zero;
            _lockedRight = Vector3.zero;
            _lastMovement = Vector3.zero;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            Vector3 origin = transform.position;
            bool cameraChanged = _hasLockedBasis && _hasLiveBasis
                && (Vector3.Dot(_lockedForward, _liveForward) < 0.999f
                    || Vector3.Dot(_lockedRight, _liveRight) < 0.999f);

            Gizmos.color = cameraChanged ? Color.magenta : Color.cyan;
            DrawDirection(origin, _hasLockedBasis ? _lockedForward : _liveForward);
            Gizmos.color = cameraChanged ? Color.magenta : Color.yellow;
            DrawDirection(origin, _hasLockedBasis ? _lockedRight : _liveRight);
            Gizmos.color = Color.green;
            DrawDirection(origin, _lastMovement);

            if (cameraChanged)
            {
                Gizmos.color = Color.gray;
                DrawDirection(origin, _liveForward);
                DrawDirection(origin, _liveRight);
            }
        }

        private static void DrawDirection(Vector3 origin, Vector3 direction)
        {
            if (direction.sqrMagnitude <= DirectionEpsilon)
                return;

            Vector3 end = origin + direction.normalized;
            Gizmos.DrawLine(origin, end);
            Gizmos.DrawSphere(end, 0.05f);
        }
    }
}
