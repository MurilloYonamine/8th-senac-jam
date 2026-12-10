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
        private bool _robotACrossed;
        private bool _robotVCrossed;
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
            _robotACrossed = false;
            _robotVCrossed = false;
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
            if (BelongsTo(entrant, robotV))
                _robotVCrossed = true;
            else if (BelongsTo(entrant, robotA))
                _robotACrossed = true;

            if (_robotACrossed && _robotVCrossed)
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

        public void RestartLevel()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void RestoreVictory()
        {
            _complete = true;
            _windowOpen = false;
        }

        private void ExpireWindowIfNeeded()
        {
            if (!_windowOpen || Time.time < _deadline)
                return;

            _windowOpen = false;
            progress?.AllowFinalDoorRetry();
        }

        private static bool BelongsTo(Transform entrant, Transform robot)
        {
            return robot != null && entrant != null
                && (entrant == robot || entrant.IsChildOf(robot));
        }
    }
}
