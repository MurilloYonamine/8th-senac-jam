using System.Collections;
using System.Collections.Generic;
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Puzzles
{
    [Serializable]
    public sealed class PuzzleDoorCountdownEvent : UnityEvent<float> { }

    /// <summary>Timed, pressure-controlled door. Multiple pressure sources can share one door.</summary>
    public sealed class PuzzleDoor : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float closeDelay = 3f;
        [SerializeField, Min(0f)] private float configuredOpenDuration = 3f;
        [SerializeField, Min(0f)] private float verticalOpenDistance = 5f;
        [SerializeField, Min(0f)] private float verticalOpenDuration = 1.5f;
        [SerializeField] private PressureButton[] permanentPressureButtons = Array.Empty<PressureButton>();
        [SerializeField] private Animator animator;
        [SerializeField] private string animatorOpenParameter = "Open";
        [SerializeField] private UnityEvent onOpened;
        [SerializeField] private UnityEvent onClosed;
        [SerializeField] private PuzzleDoorCountdownEvent onCloseCountdown;

        private readonly HashSet<UnityEngine.Object> _pressureSources =
            new HashSet<UnityEngine.Object>();
        private Coroutine _closeRoutine;
        private Tween _movementTween;
        private Vector3 _closedLocalPosition;
        private bool _isOpen;
        private bool _isPermanent;
        private bool _hasClosedLocalPosition;
        private bool _restoring;

        public bool IsOpen => _isOpen;
        public bool IsPermanent => _isPermanent;
        public bool IsHeldByPressure => _pressureSources.Count > 0;
        public bool IsTemporaryCountdownActive => _closeRoutine != null;
        public event Action Opened;
        public event Action Closed;
        public event Action<PuzzleDoor> OpenedWith;
        public event Action<PuzzleDoor> ClosedWith;

        /// <summary>
        /// Clears transient and permanent state before a persistence snapshot is applied.
        /// The saved state is applied immediately afterwards by WorldPersistenceCoordinator.
        /// </summary>
        public void ResetForRestore()
        {
            _restoring = true;
            _isPermanent = false;
            _pressureSources.Clear();
            CancelClose();
            SetOpen(false);
        }

        public void RestorePermanent()
        {
            _isPermanent = true;
            _pressureSources.Clear();
            CancelClose();
            SetOpen(true);
        }

        public void FinishRestore() => _restoring = false;

        /// <summary>Opens this door until the scene/object is reset.</summary>
        public void OpenPermanently()
        {
            _isPermanent = true;
            _pressureSources.Clear();
            CancelClose();
            SetOpen(true);
            onCloseCountdown?.Invoke(0f);
        }

        /// <summary>Opens for the requested duration; a later request restarts the timer.</summary>
        public void OpenForConfiguredDuration()
        {
            OpenForDuration(configuredOpenDuration);
        }

        /// <summary>Opens for the requested duration; a later request restarts the timer.</summary>
        public void OpenForDuration(float duration)
        {
            if (_isPermanent)
                return;

            CancelClose();
            SetOpen(true);
            _closeRoutine = StartCoroutine(CloseAfter(Mathf.Max(0f, duration)));
        }

        /// <summary>Register/release a distinct button source. Door closes only after all release.</summary>
        public void SetPressureSource(UnityEngine.Object source, bool pressed)
        {
            if (source == null || _isPermanent)
                return;

            if (pressed)
            {
                _pressureSources.Add(source);
                CancelClose();
                if (HasPermanentPressureRequirement)
                {
                    if (ArePermanentPressureButtonsPressed())
                        OpenPermanently();
                    return;
                }

                SetOpen(true);
                onCloseCountdown?.Invoke(0f);
                return;
            }

            _pressureSources.Remove(source);
            if (_pressureSources.Count == 0 && _isOpen && _closeRoutine == null)
                _closeRoutine = StartCoroutine(CloseAfter(closeDelay));
        }

        private IEnumerator CloseAfter(float duration)
        {
            float remaining = duration;
            while (remaining > 0f)
            {
                onCloseCountdown?.Invoke(remaining);
                yield return null;
                remaining -= Time.deltaTime;
                if (_pressureSources.Count > 0 || _isPermanent)
                {
                    _closeRoutine = null;
                    yield break;
                }
            }

            _closeRoutine = null;
            if (_pressureSources.Count == 0 && !_isPermanent)
                SetOpen(false);
        }

        private void CancelClose()
        {
            if (_closeRoutine == null)
                return;
            StopCoroutine(_closeRoutine);
            _closeRoutine = null;
        }

        private void SetOpen(bool open)
        {
            bool changed = _isOpen != open;
            _isOpen = open;
            // TODO PEDRO: Coloca o audio aqui — porta de ferro abrindo/fechando.
            if (animator != null && !string.IsNullOrEmpty(animatorOpenParameter))
                animator.SetBool(animatorOpenParameter, open);

            if (_restoring)
            {
                _movementTween?.Kill();
                transform.localPosition = _closedLocalPosition + (open ? Vector3.up * verticalOpenDistance : Vector3.zero);
                return;
            }
            AnimateVertically(open);
            if (!changed)
                return;

            if (open)
            {
                onOpened?.Invoke();
                Opened?.Invoke();
                OpenedWith?.Invoke(this);
            }
            else
            {
                onClosed?.Invoke();
                Closed?.Invoke();
                ClosedWith?.Invoke(this);
            }
        }

        private void Awake()
        {
            _closedLocalPosition = transform.localPosition;
            _hasClosedLocalPosition = true;
        }

        private bool HasPermanentPressureRequirement =>
            permanentPressureButtons != null && permanentPressureButtons.Length > 0;

        private bool ArePermanentPressureButtonsPressed()
        {
            for (int i = 0; i < permanentPressureButtons.Length; i++)
            {
                if (permanentPressureButtons[i] == null ||
                    !permanentPressureButtons[i].IsPressed)
                    return false;
            }

            return true;
        }

        private void AnimateVertically(bool open)
        {
            if (!_hasClosedLocalPosition)
            {
                _closedLocalPosition = transform.localPosition;
                _hasClosedLocalPosition = true;
            }

            Vector3 destination = _closedLocalPosition +
                (open ? Vector3.up * verticalOpenDistance : Vector3.zero);
            if (Vector3.SqrMagnitude(transform.localPosition - destination) < 0.0001f)
            {
                _movementTween?.Kill();
                _movementTween = null;
                return;
            }

            _movementTween?.Kill();
            _movementTween = transform.DOLocalMove(destination, verticalOpenDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() => _movementTween = null);
        }

        private void OnDisable()
        {
            CancelClose();
            _movementTween?.Kill();
            _movementTween = null;
            _pressureSources.Clear();
        }
    }
}
