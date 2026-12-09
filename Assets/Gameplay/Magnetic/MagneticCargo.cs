/*
 * Description: Transporte físico opcional para caixas e peças magnéticas.
 */
using System;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Magnetic
{
    [Serializable]
    public sealed class MagneticCargoAcceptedEvent : UnityEvent { }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(MagneticInteractionTarget))]
    public sealed class MagneticCargo : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float maxSpeed = 3f;
        [SerializeField, Min(0.1f)] private float maxAcceleration = 24f;
        [SerializeField] private Transform plannedDestination;
        [SerializeField, Min(0f)] private float destinationTolerance = 0.2f;

        [Header("Feedback")]
        [SerializeField] private MagneticCargoAcceptedEvent onAccepted = new MagneticCargoAcceptedEvent();

        public Rigidbody Body => _body;
        public bool IsAccepted { get; private set; }
        public Transform PlannedDestination => plannedDestination;
        public event Action<MagneticCargo> Accepted;

        public void RestoreState(Vector3 position, Quaternion rotation, bool accepted, Transform socketPoint = null)
        {
            EndMagnetControl();
            if (accepted)
            {
                _body.constraints = RigidbodyConstraints.FreezeAll;
                _body.position = socketPoint != null ? socketPoint.position : position;
                _body.rotation = socketPoint != null ? socketPoint.rotation : rotation;
                IsAccepted = true;
            }
            else
            {
                _body.constraints = _constraintsBeforeAcceptance;
                _body.position = position;
                _body.rotation = rotation;
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                IsAccepted = false;
            }
            Physics.SyncTransforms();
        }

        private Rigidbody _body;
        private Vector3 _desiredVelocity;
        private bool _isMagneticallyControlled;
        private RigidbodyConstraints _constraintsBeforeAcceptance;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            if (!_isMagneticallyControlled || IsAccepted || _body.isKinematic)
                return;

            Vector3 velocityDelta = _desiredVelocity - _body.linearVelocity;
            Vector3 acceleration = Vector3.ClampMagnitude(
                velocityDelta / Mathf.Max(Time.fixedDeltaTime, 0.0001f),
                maxAcceleration);
            _body.AddForce(acceleration, ForceMode.Acceleration);
        }

        public void BeginMagnetControl()
        {
            if (IsAccepted)
                return;

            // TODO PEDRO: Coloca o audio aqui — ferro sendo arrastado, com variações.
            _isMagneticallyControlled = true;
            _desiredVelocity = Vector3.zero;
            _body.WakeUp();
        }

        /// <summary>
        /// Converts the existing interactor's per-frame displacement into a
        /// collision-aware Rigidbody velocity intent.
        /// </summary>
        public void SetMovementIntent(Vector3 displacement, float deltaTime)
        {
            if (!_isMagneticallyControlled || IsAccepted || deltaTime <= 0f)
                return;

            _desiredVelocity = Vector3.ClampMagnitude(displacement / deltaTime, maxSpeed);
        }

        public void EndMagnetControl()
        {
            // TODO PEDRO: Coloca o audio aqui — fim do arrasto/soltura magnética.
            _isMagneticallyControlled = false;
            _desiredVelocity = Vector3.zero;
        }

        /// <summary>
        /// Snaps matching cargo to a planned socket and freezes it in place.
        /// Its Rigidbody remains present so pressure-button trigger volumes can
        /// continue to detect the box as weight.
        /// </summary>
        public bool TryAcceptDestination(Transform destination, MagneticColor acceptedColor)
        {
            MagneticInteractionTarget target = GetComponent<MagneticInteractionTarget>();
            if (destination == null || target == null || IsAccepted ||
                !MagneticColorRules.CanInteract(target.RequiredColor, acceptedColor))
                return false;

            if (plannedDestination != null && plannedDestination != destination)
                return false;
            if (Vector3.Distance(transform.position, destination.position) > destinationTolerance)
                return false;

            EndMagnetControl();
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _constraintsBeforeAcceptance = _body.constraints;
            _body.constraints = RigidbodyConstraints.FreezeAll;
            _body.position = destination.position;
            _body.rotation = destination.rotation;
            IsAccepted = true;
            // TODO PEDRO: Coloca o audio aqui — encaixe/sucesso do objeto magnético.
            onAccepted.Invoke();
            Accepted?.Invoke(this);
            return true;
        }

        public void ResetDestination()
        {
            if (!IsAccepted)
                return;

            _body.constraints = _constraintsBeforeAcceptance;
            IsAccepted = false;
        }
    }
}
