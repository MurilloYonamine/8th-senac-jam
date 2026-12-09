/*
 * Autor: Murillo Gomes Yonamine
 * Data: 08/12/2026
 * Descrição: Integra a apresentação do menu aos serviços de pausa e entrada.
 */
using SenacJam.Core.Events;
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.ServiceLocator;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PauseMenuAnimator animator;
        [SerializeField] private InputActionReference pauseAction;

        private IPauseService _pauseService;
        private IEventBus _eventBus;
        private InputAction _activePauseAction;
        private bool _enabledPauseAction;

        private void Awake()
        {
            ResolveServices();
        }

        private void OnEnable()
        {
            ResolveServices();

            if (_eventBus != null)
                _eventBus.Subscribe<PauseStateChangedEvent>(OnPauseStateChanged);

            _activePauseAction = pauseAction != null ? pauseAction.action : null;
            if (_activePauseAction != null)
            {
                _activePauseAction.performed += OnPausePerformed;
                _enabledPauseAction = !_activePauseAction.enabled;
                if (_enabledPauseAction) _activePauseAction.Enable();
            }

            SynchronizeVisualState();
        }

        private void OnDisable()
        {
            if (_activePauseAction != null)
            {
                _activePauseAction.performed -= OnPausePerformed;
                if (_enabledPauseAction) _activePauseAction.Disable();
            }

            _activePauseAction = null;
            _enabledPauseAction = false;
            _eventBus?.Unsubscribe<PauseStateChangedEvent>(OnPauseStateChanged);
        }

        public void TogglePause()
        {
            if (!TryResolvePauseService()) return;

            if (_pauseService.IsPaused)
                Resume();
            else
                _pauseService.Pause();
        }

        public void Resume()
        {
            if (!TryResolvePauseService() || !_pauseService.IsPaused) return;

            if (animator != null)
                animator.Close(ResumeAfterClose);
            else
                _pauseService.Resume();
        }

        private void OnPausePerformed(InputAction.CallbackContext context) => TogglePause();

        private void OnPauseStateChanged(PauseStateChangedEvent state)
        {
            if (animator == null) return;

            if (state.IsPaused)
                animator.Open();
            else
                animator.Close();
        }

        private void ResumeAfterClose()
        {
            if (_pauseService != null && _pauseService.IsPaused)
                _pauseService.Resume();
        }

        private void SynchronizeVisualState()
        {
            if (animator == null) return;

            if (_pauseService != null && _pauseService.IsPaused)
                animator.Open();
            else
                animator.Close();
        }

        private bool TryResolvePauseService()
        {
            if (_pauseService != null) return true;

            return ServiceLocator.TryGet(out _pauseService);
        }

        private void ResolveServices()
        {
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                _pauseService = pauseService;
            if (ServiceLocator.TryGet(out IEventBus eventBus))
                _eventBus = eventBus;
        }
    }
}
