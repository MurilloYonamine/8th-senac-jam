using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;

namespace SenacJam.Gameplay.Robots
{
    /// <summary>
    /// Connect the existing door's opened event to BeginEscapeWindow; this component
    /// owns only the timed two-player exit condition, not door behavior.
    /// </summary>
    public sealed class RobotEscapeExit : MonoBehaviour
    {
        [SerializeField] private RobotObjectiveProgress progress;
        [SerializeField] private Transform robotA;
        [SerializeField] private Transform robotV;
        [SerializeField] private UnityEvent onVictory = new UnityEvent();

        public bool IsEscapeWindowOpen => _windowOpen;
        public bool IsComplete => _complete;
        public event System.Action Victory;
        public float RemainingSeconds => _windowOpen ? Mathf.Max(0f, _deadline - Time.time) : 0f;

        private bool _windowOpen;
        private bool _complete;
        private readonly HashSet<Collider> _robotAColliders = new HashSet<Collider>();
        private readonly HashSet<Collider> _robotVColliders = new HashSet<Collider>();
        private float _deadline;

        /// <summary>
        /// Wire to the existing door's opened event with the actual duration of that opening.
        /// The door must supply the same duration used by its own timer.
        /// </summary>
        public void BeginEscapeWindow(float doorOpenDuration)
        {
            if (_complete || progress == null || !progress.IsObjectiveCompleted
                || !progress.AreFinalButtonsActivated || doorOpenDuration <= 0f)
                return;

            _deadline = Time.time + doorOpenDuration;
            _robotAColliders.Clear();
            _robotVColliders.Clear();
            _windowOpen = true;
        }

        private void Update()
        {
            ExpireWindowIfNeeded();
        }

        private void OnTriggerEnter(Collider other)
        {
            // A trigger callback may arrive before Update on the expiration frame.
            ExpireWindowIfNeeded();
            if (!_windowOpen || _complete || other == null)
                return;

            Transform entrant = other.attachedRigidbody != null
                ? other.attachedRigidbody.transform
                : other.transform;
            if (BelongsTo(entrant, robotA))
                _robotAColliders.Add(other);
            if (BelongsTo(entrant, robotV))
                _robotVColliders.Add(other);

            if (_robotAColliders.Count > 0 && _robotVColliders.Count > 0)
            {
                _complete = true;
                _windowOpen = false;
                if (ServiceLocator.TryGet(out IGameStateService gameStateService))
                    gameStateService.RequestStateChange(GameState.GameOver);
                // TODO PEDRO: Coloca o audio aqui — vitória/conclusão da fuga.
                onVictory.Invoke();
                Victory?.Invoke();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            ExpireWindowIfNeeded();
            if (other == null)
                return;

            _robotAColliders.Remove(other);
            _robotVColliders.Remove(other);
        }

        public void RestartLevel()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void RestoreVictory()
        {
            _complete = true;
            _windowOpen = false;
            _robotAColliders.Clear();
            _robotVColliders.Clear();
        }

        private void ExpireWindowIfNeeded()
        {
            if (!_windowOpen || Time.time < _deadline)
                return;

            _windowOpen = false;
            _robotAColliders.Clear();
            _robotVColliders.Clear();
            progress?.AllowFinalDoorRetry();
        }

        private static bool BelongsTo(Transform entrant, Transform robot)
        {
            return robot != null && entrant != null
                && (entrant == robot || entrant.IsChildOf(robot));
        }
    }
}
