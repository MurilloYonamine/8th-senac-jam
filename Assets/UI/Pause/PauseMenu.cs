/*
 * Autor: Murillo Gomes Yonamine
 * Descrição: Comanda os botões e as telas do menu de pausa.
 */
using System.Collections.Generic;
using SenacJam.Core.Events;
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Core.Services.Save;
using SenacJam.Core.Services.Scene;
using SenacJam.Core.Services.GameState;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using FMODUnity;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PauseMenuAnimator animator;
        [SerializeField] private InputActionReference pauseAction;
        [SerializeField] private PauseAudioOptions audioOptions;
        [SerializeField] private GameObject creditsScreen;
        [SerializeField] private GameObject optionsScreen;
        [SerializeField] private GameObject newGameScreen;
        [SerializeField] private Button newGameConfirmButton;
        [SerializeField] private Button newGameCancelButton;

        [Header("Eventos FMOD")]
        [SerializeField] private EventReference uiPausaEvent;
        [SerializeField] private EventReference uiDespausaEvent;

        private readonly List<Button> _menuButtons = new List<Button>();
        private IPauseService _pauseService;
        private IEventBus _eventBus;
        private ISaveService _saveService;
        private ISceneService _sceneService;
        private InputAction _activePauseAction;
        private bool _enabledPauseAction;
        private bool _isStartingNewGame;
        private GameObject _currentScreen;

        private void Awake()
        {
            ResolveServices();
            ConfigureButtons();
            ConfigureScreens();
            SetMenuButtons(true);
        }

        private void OnEnable()
        {
            ResolveServices();
            _eventBus?.Subscribe<PauseStateChangedEvent>(OnPauseStateChanged);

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
            if (ServiceLocator.TryGet(out IGameStateService gameState) &&
                (gameState.CurrentState == GameState.Standby ||
                 gameState.CurrentState == GameState.WakingUp ||
                 gameState.CurrentState == GameState.Loading))
                return;
            if (!TryResolvePauseService()) return;
            if (_pauseService.IsPaused) Resume();
            else
            {
                if (!uiPausaEvent.IsNull)
                    RuntimeManager.PlayOneShot(uiPausaEvent);
                _pauseService.Pause();
                _pauseService.Pause();
            }
        }

        public void Resume()
        {
            HideScreen();
            if (!TryResolvePauseService() || !_pauseService.IsPaused) return;
            RuntimeManager.PlayOneShot(uiDespausaEvent);
            animator?.Close(ResumeAfterClose);
            if (animator == null) _pauseService.Resume();
        }

        public void OpenCredits()
        {
            _saveService?.MarkCreditsSeen();
            ShowScreen(creditsScreen);
        }

        public void OpenOptions()
        {
            ShowScreen(optionsScreen);
        }

        public void Back()
        {
            HideScreen();
        }

        public void OpenNewGameConfirmation()
        {
            ShowScreen(newGameScreen);
            newGameCancelButton?.Select();
        }

        public void CancelNewGame()
        {
            HideScreen();
        }

        public async void ConfirmNewGame()
        {
            if (_isStartingNewGame)
                return;

            _isStartingNewGame = true;
            SetScreenButtons(newGameScreen, false);
            SetMenuButtons(false);
            if (ServiceLocator.TryGet(out IGameStateService gameState))
                gameState.RequestStateChange(GameState.Loading);
            Time.timeScale = 0f;
            if (!ServiceLocator.TryGet(out _saveService) || !_saveService.DeleteProgress())
            {
                Time.timeScale = 1f;
                _isStartingNewGame = false;
                SetScreenButtons(newGameScreen, true);
                SetMenuButtons(true);
                return;
            }

            HideScreen();
            if (!ServiceLocator.TryGet(out _sceneService))
            {
                _isStartingNewGame = false;
                return;
            }

            try
            {
                await _sceneService.LoadAsync(_sceneService.ActiveScene.name);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                Time.timeScale = 1f;
                _isStartingNewGame = false;
            }
        }

        public void Exit()
        {
            HideScreen();
            ServiceLocator.TryGet(out _saveService);
            _saveService?.SaveNow("exit");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ConfigureButtons()
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                string buttonName = button.gameObject.name.ToUpperInvariant();
                if (buttonName == "RESUME")
                    AddListener(button, Resume);
                else if (buttonName == "CREDITS")
                    AddListener(button, OpenCredits);
                else if (buttonName == "OPTIONS")
                    AddListener(button, OpenOptions);
                else if (buttonName == "NEW GAME" || buttonName == "NEWGAME")
                    AddListener(button, OpenNewGameConfirmation);
                else if (buttonName == "CONFIRM")
                    newGameConfirmButton = button;
                else if (buttonName == "CANCEL")
                    newGameCancelButton = button;
                else if (buttonName == "EXIT")
                    AddListener(button, Exit);
                else if (buttonName == "BACK")
                    AddListener(button, Back);
                else
                    continue;

                if (buttonName != "BACK" &&
                    buttonName != "CONFIRM" &&
                    buttonName != "CANCEL")
                    _menuButtons.Add(button);
            }
        }

        private void ConfigureScreens()
        {
            if (audioOptions != null)
                audioOptions.Initialize();
            PrepareScreen(creditsScreen);
            PrepareScreen(optionsScreen);
            PrepareScreen(newGameScreen);
            newGameConfirmButton?.onClick.AddListener(ConfirmNewGame);
            newGameCancelButton?.onClick.AddListener(CancelNewGame);
        }

        private void PrepareScreen(GameObject screen)
        {
            if (screen == null) return;
            screen.SetActive(false);
            if (screen.GetComponent<PauseScreenAnimator>() == null)
                screen.AddComponent<PauseScreenAnimator>();
            CanvasGroup group = screen.GetComponent<CanvasGroup>();
            if (group == null) return;
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        private void ShowScreen(GameObject screen)
        {
            if (screen == null) return;
            HideScreen();
            _currentScreen = screen;
            screen.SetActive(true);
            SetMenuButtons(false);
            PauseScreenAnimator screenAnimator = screen.GetComponent<PauseScreenAnimator>();
            if (screenAnimator != null)
                screenAnimator.Open();
            else
            {
                CanvasGroup group = screen.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    group.alpha = 1f;
                    group.interactable = true;
                    group.blocksRaycasts = true;
                }
            }
            SetScreenButtons(screen, true);
            SelectFirstButton(screen);
        }

        private void HideScreen()
        {
            if (_currentScreen != null)
            {
                GameObject screen = _currentScreen;
                _currentScreen = null;
                PauseScreenAnimator screenAnimator = screen.GetComponent<PauseScreenAnimator>();
                if (screenAnimator != null)
                    screenAnimator.Close(() =>
                    {
                        SetScreenButtons(screen, false);
                        screen.SetActive(false);
                    });
                else
                {
                    CanvasGroup group = screen.GetComponent<CanvasGroup>();
                    if (group == null)
                    {
                        screen.SetActive(false);
                        SetMenuButtons(true);
                        return;
                    }
                    group.interactable = false;
                    group.blocksRaycasts = false;
                    SetScreenButtons(screen, false);
                    screen.SetActive(false);
                }
            }
            SetMenuButtons(true);
        }

        private static void SetScreenButtons(GameObject screen, bool value)
        {
            if (screen == null)
                return;

            Button[] buttons = screen.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                button.interactable = value;
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    group.alpha = value ? 1f : 0f;
                    group.interactable = value;
                    group.blocksRaycasts = value;
                }
            }
        }

        private void SetMenuButtons(bool value)
        {
            for (int i = 0; i < _menuButtons.Count; i++)
            {
                Button button = _menuButtons[i];
                if (button == null) continue;
                button.interactable = value;
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    group.alpha = value ? 1f : 0f;
                    group.interactable = value;
                    group.blocksRaycasts = value;
                }
            }
        }

        private static void SelectFirstButton(GameObject screen)
        {
            Button button = screen.GetComponentInChildren<Button>(true);
            if (button != null && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.AddListener(action);
        }

        private void OnPausePerformed(InputAction.CallbackContext context) => TogglePause();

        private void OnPauseStateChanged(PauseStateChangedEvent state)
        {
            if (state.IsPaused) animator?.Open();
            else animator?.Close();
        }

        private void ResumeAfterClose()
        {
            if (_pauseService != null && _pauseService.IsPaused)
                _pauseService.Resume();
        }

        private void SynchronizeVisualState()
        {
            if (_pauseService != null && _pauseService.IsPaused) animator?.Open();
            else animator?.Close();
        }

        private bool TryResolvePauseService()
        {
            if (_pauseService != null) return true;
            return ServiceLocator.TryGet(out _pauseService);
        }

        private void ResolveServices()
        {
            ServiceLocator.TryGet(out _pauseService);
            ServiceLocator.TryGet(out _eventBus);
            ServiceLocator.TryGet(out _saveService);
            ServiceLocator.TryGet(out _sceneService);
        }
    }
}
