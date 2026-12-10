using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SenacJam.Gameplay.Puzzles;

namespace SenacJam.Gameplay.Robots
{
    /// <summary>Tracks unique robot parts and gates the existing final-door event.</summary>
    public sealed class RobotObjectiveProgress : MonoBehaviour
    {
        [Serializable]
        public sealed class DurationEvent : UnityEvent<float> { }

        [SerializeField, Min(1)] private int requiredParts = 1;
        [SerializeField, Min(0.01f)] private float finalDoorDurationSeconds = 10f;
        [SerializeField] private PressureButton[] finalButtons = Array.Empty<PressureButton>();
        [SerializeField] private UnityEvent<int, int> onProgressChanged = new UnityEvent<int, int>();
        [SerializeField] private UnityEvent onObjectiveCompleted = new UnityEvent();
        [SerializeField] private DurationEvent onOpenFinalDoor = new DurationEvent();

        private readonly HashSet<string> _collectedParts = new HashSet<string>(StringComparer.Ordinal);
        private bool _finalButtonsActivated;
        private bool _objectiveCompleted;
        private bool _doorRequested;

        public int CollectedCount => _collectedParts.Count;
        public int RequiredCount => Mathf.Max(1, requiredParts);
        public bool IsObjectiveCompleted => _objectiveCompleted;
        public bool AreFinalButtonsActivated => _finalButtonsActivated;
        public float FinalDoorDurationSeconds => Mathf.Max(0.01f, finalDoorDurationSeconds);

        public event Action<int, int> ProgressChanged;
        public event Action ObjectiveCompleted;
        public event Action FinalDoorRequested;

        private void Update()
        {
            if (finalButtons.Length > 0)
                SetFinalButtonsActivated(Array.TrueForAll(finalButtons, button => button != null && button.IsPressed));
        }

        public bool CollectPart(string partId)
        {
            if (string.IsNullOrWhiteSpace(partId) || !_collectedParts.Add(partId.Trim()))
                return false;

            onProgressChanged.Invoke(CollectedCount, RequiredCount);
            ProgressChanged?.Invoke(CollectedCount, RequiredCount);
            if (!_objectiveCompleted && CollectedCount >= RequiredCount)
            {
                _objectiveCompleted = true;
                onObjectiveCompleted.Invoke();
                ObjectiveCompleted?.Invoke();
            }

            TryRequestDoor();
            return true;
        }

        public void RestoreCollectedParts(IEnumerable<string> partIds)
        {
            _collectedParts.Clear();
            if (partIds != null)
                foreach (string partId in partIds)
                    if (!string.IsNullOrWhiteSpace(partId))
                        _collectedParts.Add(partId.Trim());

            _objectiveCompleted = CollectedCount >= RequiredCount;
            _doorRequested = false;
        }

        /// <summary>Call when the level's three final buttons have been activated.</summary>
        public void SetFinalButtonsActivated(bool activated)
        {
            bool wasActivated = _finalButtonsActivated;
            _finalButtonsActivated = activated;
            if (activated && !wasActivated)
                TryRequestDoor();
        }

        public void RestoreFinalButtonsActivated(bool activated)
        {
            _finalButtonsActivated = activated;
            _doorRequested = false;
        }

        /// <summary>Allows the external button mechanism to request another door opening after it closes.</summary>
        public void AllowFinalDoorRetry()
        {
            _doorRequested = false;
        }

        /// <summary>
        /// Explicit retry hook for the external weight/button puzzle after a timed escape
        /// attempt expires; collected pieces and objective completion are retained.
        /// </summary>
        public void RetryFinalDoor()
        {
            _doorRequested = false;
            TryRequestDoor();
        }

        private void TryRequestDoor()
        {
            if (_doorRequested || !_objectiveCompleted || !_finalButtonsActivated)
                return;

            _doorRequested = true;
            onOpenFinalDoor.Invoke(FinalDoorDurationSeconds);
            FinalDoorRequested?.Invoke();
        }
    }
}
