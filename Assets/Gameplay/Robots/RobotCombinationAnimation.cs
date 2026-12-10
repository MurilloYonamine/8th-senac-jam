/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Anima a combinação e a separação dos robôs A e V.
 */
using System;
using DG.Tweening;
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.ServiceLocator;
using UnityEngine;

namespace SenacJam.Gameplay.Robots
{
    [DisallowMultipleComponent]
    public sealed class RobotCombinationAnimation : MonoBehaviour, IPausable
    {
        private enum AnimationKind
        {
            None,
            Combine,
            Separate
        }

        [Header("Animação")]
        [SerializeField] private Transform visualA;
        [SerializeField] private Transform visualV;
        [SerializeField, Min(0.01f)] private float totalDuration = 0.5f;
        [SerializeField, Min(0f)] private float anticipationDuration = 0.1f;
        [SerializeField, Range(0f, 0.3f)] private float anticipationScale = 0.08f;
        [SerializeField, Min(0f)] private float jumpHeight = 0.65f;
        [SerializeField, Min(0f)] private float landingDuration = 0.08f;
        [SerializeField, Range(0f, 0.3f)] private float landingScale = 0.06f;
        [SerializeField] private Vector3 jumpTilt = new Vector3(0f, 0f, 8f);
        [SerializeField, Tooltip("Partes visuais do Robô V ocultadas enquanto ele estiver sobre o Robô A.")]
        private GameObject[] upperPartsToDisableWhenCombined = Array.Empty<GameObject>();

        private Transform _robotA;
        private Transform _robotV;
        private Transform _lowerRobot;
        private Transform _upperRobot;
        private Transform _upperVisual;
        private Transform _originalVParent;
        private Vector3 _separationOffset;
        private const int SeparationSearchRings = 4;
        private const float SeparationContactTolerance = 0.02f;
        private Vector3 _initialRobotAPosition;
        private Vector3 _initialRobotVPosition;
        private Vector3 _initialUpperPosition;
        private Vector3 _targetPosition;
        private Vector3 _combinedBaseLocalPosition;
        private Vector3 _combinedPositionOffset;
        private Vector3 _visualInitialScale;
        private Quaternion _visualInitialRotation;
        private Collider[] _upperCollidersForSeparation;
        private Collider[] _upperColliders;
        private bool[] _colliderEnabledStates;
        private Rigidbody _lowerBody;
        private Rigidbody _upperBody;
        private bool _lowerWasKinematic;
        private bool _upperWasKinematic;
        private RobotMovement _movementA;
        private RobotMovement _movementV;
        private bool _movementAWasEnabled;
        private bool _movementVWasEnabled;
        private bool[] _upperPartInitialStates = Array.Empty<bool>();
        private Sequence _sequence;
        private AnimationKind _kind;
        private bool _isPaused;

        public event Action<bool> CombineFinished;
        public event Action<bool> SeparationFinished;

        private void Awake()
        {
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Register(this);
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Unregister(this);

            Cancel();
            RestoreBodyStates();
        }

        private void OnDisable()
        {
            Cancel();
        }

        public bool PlayCombine(Transform robotA, Transform robotV, Vector3 combinedPositionOffset)
        {
            if (_kind != AnimationKind.None || robotA == null || robotV == null)
                return false;

            _robotA = robotA;
            _robotV = robotV;
            _lowerRobot = robotA;
            _upperRobot = robotV;
            _separationOffset = _lowerRobot.InverseTransformPoint(_upperRobot.position);
            _initialRobotAPosition = robotA.position;
            _initialRobotVPosition = robotV.position;
            _initialUpperPosition = _upperRobot.position;
            _combinedBaseLocalPosition = _lowerRobot.InverseTransformPoint(
                GetLandingPosition(_lowerRobot, _upperRobot));
            _combinedPositionOffset = combinedPositionOffset;
            _targetPosition = _lowerRobot.TransformPoint(
                _combinedBaseLocalPosition + _combinedPositionOffset);
            _separationOffset = _combinedBaseLocalPosition + _combinedPositionOffset;
            _originalVParent = robotV.parent;

            BeginAnimation(AnimationKind.Combine);
            return true;
        }

        public void SetCombinedPositionOffset(
            Transform robotA,
            Transform robotV,
            Vector3 combinedPositionOffset)
        {
            if (robotA == null || robotV == null || robotV.parent != robotA)
                return;

            if (_robotA == null || _robotV == null)
            {
                _robotA = robotA;
                _robotV = robotV;
                _lowerRobot = robotA;
                _upperRobot = robotV;
                _combinedBaseLocalPosition = robotA.InverseTransformPoint(robotV.position);
            }

            _combinedPositionOffset = combinedPositionOffset;
            Vector3 localPosition = _combinedBaseLocalPosition + _combinedPositionOffset;
            robotV.localPosition = localPosition;
            _separationOffset = localPosition;
        }

        public bool PlaySeparation()
        {
            if (_kind != AnimationKind.None || _robotA == null || _robotV == null || _lowerRobot == null || _upperRobot == null)
                return false;

            SetUpperPartsHidden(false);
            _initialRobotAPosition = _robotA.position;
            _initialRobotVPosition = _robotV.position;
            _originalVParent = _robotV.parent;
            _initialUpperPosition = _upperRobot.position;
            _upperCollidersForSeparation = _upperRobot.GetComponentsInChildren<Collider>();
            _targetPosition = FindSeparationPosition(_lowerRobot.TransformPoint(_separationOffset));

            BeginAnimation(AnimationKind.Separate);
            if (_robotV.parent != null)
                _robotV.SetParent(null, true);

            Physics.SyncTransforms();
            return true;
        }

        private Vector3 FindSeparationPosition(Vector3 preferredPosition)
        {
            Physics.SyncTransforms();
            if (IsSeparationPositionClear(preferredPosition))
                return preferredPosition;

            Bounds bounds = GetBounds(_upperRobot);
            float step = Mathf.Max(bounds.extents.x, bounds.extents.z) * 2f;
            step = Mathf.Max(step, 0.25f);

            for (int ring = 1; ring <= SeparationSearchRings; ring++)
            {
                float radius = step * ring;
                for (int direction = 0; direction < 8; direction++)
                {
                    float angle = direction * (Mathf.PI / 4f);
                    Vector3 candidate = preferredPosition + new Vector3(
                        Mathf.Cos(angle) * radius,
                        0f,
                        Mathf.Sin(angle) * radius);
                    if (IsSeparationPositionClear(candidate))
                        return candidate;
                }
            }

            // Keep the robot at its known occupied position rather than moving it into a wall.
            return _upperRobot.position;
        }

        private bool IsSeparationPositionClear(Vector3 candidatePosition)
        {
            Vector3 offset = candidatePosition - _upperRobot.position;
            for (int i = 0; i < _upperCollidersForSeparation.Length; i++)
            {
                Collider ownCollider = _upperCollidersForSeparation[i];
                if (ownCollider == null || !ownCollider.enabled || ownCollider.isTrigger)
                    continue;

                Bounds bounds = ownCollider.bounds;
                Vector3 halfExtents = Vector3.Max(
                    bounds.extents - Vector3.one * SeparationContactTolerance,
                    Vector3.one * 0.001f);
                Collider[] overlaps = Physics.OverlapBox(
                    bounds.center + offset,
                    halfExtents,
                    Quaternion.identity,
                    Physics.AllLayers,
                    QueryTriggerInteraction.Ignore);

                for (int overlapIndex = 0; overlapIndex < overlaps.Length; overlapIndex++)
                {
                    Collider overlap = overlaps[overlapIndex];
                    if (IsRobotCollider(overlap))
                        continue;

                    bool penetrates = Physics.ComputePenetration(
                        ownCollider,
                        ownCollider.transform.position + offset,
                        ownCollider.transform.rotation,
                        overlap,
                        overlap.transform.position,
                        overlap.transform.rotation,
                        out _,
                        out float penetrationDepth);
                    if (!penetrates)
                    {
                        if (!SupportsPenetrationTest(ownCollider) && !SupportsPenetrationTest(overlap))
                            return false;
                        continue;
                    }

                    if (penetrationDepth > SeparationContactTolerance)
                        return false;
                }
            }

            return true;
        }

        private bool IsRobotCollider(Collider collider)
        {
            Transform colliderTransform = collider.transform;
            return IsPartOfRobot(colliderTransform, _robotA)
                || IsPartOfRobot(colliderTransform, _robotV);
        }

        private static bool IsPartOfRobot(Transform candidate, Transform robot)
        {
            return robot != null
                && (candidate == robot || candidate.IsChildOf(robot));
        }

        private static bool SupportsPenetrationTest(Collider collider)
        {
            return collider is BoxCollider
                || collider is SphereCollider
                || collider is CapsuleCollider
                || (collider is MeshCollider meshCollider && meshCollider.convex);
        }

        public void Cancel()
        {
            if (_kind == AnimationKind.None)
                return;

            if (_sequence != null && _sequence.IsActive())
            {
                _sequence.Kill();
            }
            else
            {
                Finish(false);
            }
        }

        public void OnPause()
        {
            _isPaused = true;
            if (_sequence != null && _sequence.IsActive())
                _sequence.Pause();
        }

        public void OnResume()
        {
            _isPaused = false;
            if (_sequence != null && _sequence.IsActive())
                _sequence.Play();
        }

        private void BeginAnimation(AnimationKind kind)
        {
            _kind = kind;
            _movementA = _robotA.GetComponent<RobotMovement>();
            _movementV = _robotV.GetComponent<RobotMovement>();
            _movementAWasEnabled = _movementA != null && _movementA.enabled;
            _movementVWasEnabled = _movementV != null && _movementV.enabled;

            if (_movementA != null) _movementA.enabled = false;
            if (_movementV != null) _movementV.enabled = false;

            _upperVisual = _upperRobot == _robotA ? visualA : visualV;
            if (_upperVisual == null)
                _upperVisual = _upperRobot.Find("Visual");
            if (_upperVisual == null)
                _upperVisual = _upperRobot;
            _visualInitialScale = _upperVisual.localScale;
            _visualInitialRotation = _upperVisual.localRotation;

            _lowerBody = _lowerRobot.GetComponent<Rigidbody>();
            _upperBody = _upperRobot.GetComponent<Rigidbody>();
            if (kind == AnimationKind.Combine)
            {
                _lowerWasKinematic = _lowerBody != null && _lowerBody.isKinematic;
                _upperWasKinematic = _upperBody != null && _upperBody.isKinematic;
            }

            if (_lowerBody != null)
            {
                _lowerBody.isKinematic = true;
            }
            if (_upperBody != null)
            {
                _upperBody.isKinematic = true;
            }

            _upperColliders = _upperRobot.GetComponentsInChildren<Collider>();
            _colliderEnabledStates = new bool[_upperColliders.Length];
            for (int i = 0; i < _upperColliders.Length; i++)
            {
                _colliderEnabledStates[i] = _upperColliders[i].enabled;
                _upperColliders[i].enabled = false;
            }

            BuildSequence();
        }

        private void BuildSequence()
        {
            float animationDuration = Mathf.Max(0.1f, totalDuration);
            float anticipationTime = Mathf.Min(anticipationDuration, animationDuration * 0.4f);
            float landingTime = Mathf.Min(landingDuration, animationDuration * 0.4f);
            float jumpDuration = animationDuration - anticipationTime - landingTime;
            float tiltDirection = _kind == AnimationKind.Combine ? 1f : -1f;
            Vector3 anticipatedScale = _visualInitialScale * (1f - anticipationScale);

            _sequence = DOTween.Sequence();
            _sequence.Append(_upperVisual.DOScale(anticipatedScale, anticipationTime).SetEase(Ease.OutQuad));
            _sequence.Append(_upperRobot.DOJump(_targetPosition, jumpHeight, 1, jumpDuration).SetEase(Ease.Linear));
            _sequence.Join(_upperVisual.DOLocalRotate(
                _visualInitialRotation.eulerAngles + jumpTilt * tiltDirection,
                jumpDuration * 0.5f).SetEase(Ease.OutSine));
            _sequence.Append(_upperVisual.DOScale(_visualInitialScale * (1f + landingScale), landingTime * 0.4f));
            _sequence.Join(_upperVisual.DOLocalRotate(_visualInitialRotation.eulerAngles, landingTime * 0.4f).SetEase(Ease.OutSine));
            _sequence.Append(_upperVisual.DOScale(_visualInitialScale, landingTime * 0.6f).SetEase(Ease.OutBack));
            _sequence.OnComplete(() => Finish(true));
            _sequence.OnKill(() =>
            {
                if (_kind != AnimationKind.None)
                    Finish(false);
            });

            if (_isPaused)
                _sequence.Pause();
        }

        private void Finish(bool completed)
        {
            AnimationKind finishedKind = _kind;
            if (finishedKind == AnimationKind.None)
                return;

            if (completed)
                _upperRobot.position = _targetPosition;
            else if (finishedKind == AnimationKind.Combine)
                _upperRobot.position = _initialUpperPosition;
            else
            {
                _robotA.position = _initialRobotAPosition;
                if (_robotV.parent != _originalVParent)
                    _robotV.SetParent(_originalVParent, true);
                _robotV.position = _initialRobotVPosition;
            }

            _upperVisual.localScale = _visualInitialScale;
            _upperVisual.localRotation = _visualInitialRotation;
            if (completed && finishedKind == AnimationKind.Combine)
            {
                SetUpperPartsHidden(true);
            }
            else if (finishedKind == AnimationKind.Separate || !completed)
            {
                SetUpperPartsHidden(false);
            }

            for (int i = 0; i < _upperColliders.Length; i++)
                _upperColliders[i].enabled = _colliderEnabledStates[i];

            bool keepBodiesKinematic = completed && finishedKind == AnimationKind.Combine;
            if (!keepBodiesKinematic)
                RestoreBodyStates();
            else
            {
                // O A continua controlável; o V fica preso como parte superior.
                if (_lowerBody != null)
                    _lowerBody.isKinematic = _lowerWasKinematic;
                if (_upperBody != null)
                    _upperBody.isKinematic = true;
            }

            if (_movementA != null) _movementA.enabled = _movementAWasEnabled;
            if (_movementV != null) _movementV.enabled = _movementVWasEnabled;

            _sequence = null;
            _kind = AnimationKind.None;
            if (finishedKind == AnimationKind.Combine)
                CombineFinished?.Invoke(completed);
            else
                SeparationFinished?.Invoke(completed);
        }

        private void RestoreBodyStates()
        {
            if (_lowerBody != null)
                _lowerBody.isKinematic = _lowerWasKinematic;
            if (_upperBody != null)
                _upperBody.isKinematic = _upperWasKinematic;
        }

        private void SetUpperPartsHidden(bool hidden)
        {
            if (upperPartsToDisableWhenCombined == null ||
                upperPartsToDisableWhenCombined.Length == 0)
                return;

            if (hidden)
            {
                _upperPartInitialStates = new bool[upperPartsToDisableWhenCombined.Length];
                for (int i = 0; i < upperPartsToDisableWhenCombined.Length; i++)
                {
                    GameObject part = upperPartsToDisableWhenCombined[i];
                    if (part == null)
                        continue;

                    _upperPartInitialStates[i] = part.activeSelf;
                    part.SetActive(false);
                }
                return;
            }

            for (int i = 0; i < upperPartsToDisableWhenCombined.Length; i++)
            {
                GameObject part = upperPartsToDisableWhenCombined[i];
                if (part == null || _upperPartInitialStates == null ||
                    i >= _upperPartInitialStates.Length)
                    continue;

                part.SetActive(_upperPartInitialStates[i]);
            }
        }

        private static Vector3 GetLandingPosition(Transform lowerRobot, Transform upperRobot)
        {
            Bounds lowerBounds = GetBounds(lowerRobot);
            Bounds upperBounds = GetBounds(upperRobot);
            Vector3 target = upperRobot.position;
            target.x += lowerBounds.center.x - upperBounds.center.x;
            target.z += lowerBounds.center.z - upperBounds.center.z;
            target.y += lowerBounds.max.y - upperBounds.min.y;
            return target;
        }

        private static Bounds GetBounds(Transform robot)
        {
            Collider collider = robot.GetComponentInChildren<Collider>();
            if (collider != null)
                return collider.bounds;

            return new Bounds(robot.position, robot.lossyScale);
        }
    }
}
