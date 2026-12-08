/*
 * Autor: Murillo Gomes Yonamine
 * Data: 08/12/2026
 * Descrição: Integra a apresentação do menu aos serviços de pausa e entrada.
 */
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Core.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PauseMenuAnimator animator;
        [SerializeField] private InputActionReference pauseAction;
        [SerializeField] private string menuSceneName = "MainMenu";

        private IPauseService _pauseService;
        private IEventBus _eventBus;

        private void Awake()
        {
            _pauseService = ServiceLocator.TryGet(out IPauseService service) ? service : null;
            ServiceLocator.TryGet(out _eventBus);
            if (pauseAction != null) pauseAction.action.Enable();
        }

        private void OnEnable()
        {
            if (_eventBus == null) ServiceLocator.TryGet(out _eventBus);
            if (pauseAction != null) pauseAction.action.performed += OnPausePerformed;
            _eventBus?.Subscribe<PauseStateChangedEvent>(OnPauseStateChanged);
        }

        private void OnDisable()
        {
            if (pauseAction != null) pauseAction.action.performed -= OnPausePerformed;
            _eventBus?.Unsubscribe<PauseStateChangedEvent>(OnPauseStateChanged);
        }

        private void Update()
        {
            if (pauseAction == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TogglePause();
        }

        public void TogglePause()
        {
            if (animator != null && animator.IsAnimating) return;
            if (_pauseService == null && !ServiceLocator.TryGet(out _pauseService)) return;
            _pauseService.TogglePause();
            if (_eventBus == null && animator != null)
            {
                if (_pauseService.IsPaused) animator.Open();
                else animator.Close();
            }
        }

        public void Resume()
        {
            if (_pauseService == null && !ServiceLocator.TryGet(out _pauseService)) return;
            if (_pauseService.IsPaused) _pauseService.Resume();
            if (_eventBus == null && animator != null) animator.Close();
        }

        public void LoadMainMenu()
        {
            Resume();
            if (!string.IsNullOrEmpty(menuSceneName) && Application.CanStreamedLevelBeLoaded(menuSceneName))
                SceneManager.LoadScene(menuSceneName);
        }

        private void OnPausePerformed(InputAction.CallbackContext context) => TogglePause();

        private void OnPauseStateChanged(PauseStateChangedEvent state)
        {
            if (animator == null || animator.IsAnimating) return;
            if (state.IsPaused) animator.Open();
            else animator.Close();
        }
    }
}
