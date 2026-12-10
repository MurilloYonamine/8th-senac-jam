/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Compõe e mantém serviços durante a sessão.
 */
using System.Collections;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.Save;
using SenacJam.Core.Services.Scene;
using SenacJam.Core.Services.ServiceLocator;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SenacJam.Core.Bootstrap
{
    public sealed class GameBootstrapper : MonoBehaviour
    {
        private static GameBootstrapper _instance;

        private IEventBus _eventBus;
        private GameStateService _gameStateService;
        private SceneService _sceneService;
        private PauseService _pauseService;
        private SaveService _saveService;
        private IWorldPersistenceCoordinator _worldPersistence;
        private IStandbyController _standbyController;
        private StartupFadeOverlay _startupFade;
        private bool _initialized;
        private bool _startupComplete;
        private bool _startupRoutineStarted;
        private bool _shuttingDown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSubsystem()
        {
            if (_instance != null)
            {
                GameBootstrapper previous = _instance;
                previous.Shutdown();
                DestroyImmediate(previous.gameObject);
            }

            _instance = null;
            ServiceLocator.Clear();
            Time.timeScale = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateBeforeSceneLoad()
        {
            if (_instance != null) return;

            var bootstrapObject = new GameObject(nameof(GameBootstrapper));
            StartupFadeOverlay.Create();
            bootstrapObject.AddComponent<GameBootstrapper>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureStartupFade();

            try
            {
                ComposeServices();
                SceneManager.sceneLoaded += OnSceneLoaded;
                Application.quitting += OnApplicationQuitting;
                _initialized = true;
            }
            catch
            {
                Shutdown();
                throw;
            }
        }

        private void OnDestroy()
        {
            if (_instance != this) return;

            Shutdown();
            _instance = null;
        }

        private void ComposeServices()
        {
            _eventBus = new EventBus();
            _gameStateService = new GameStateService(_eventBus);
            _sceneService = new SceneService(_eventBus);
            _pauseService = new PauseService(_gameStateService, _eventBus);
            _saveService = new SaveService(_eventBus);
            ServiceLocator.Register<IEventBus>(_eventBus);
            ServiceLocator.Register<IGameStateService>(_gameStateService);
            ServiceLocator.Register<ISceneService>(_sceneService);
            ServiceLocator.Register<IPauseService>(_pauseService);
            ServiceLocator.Register<ISaveService>(_saveService);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _startupComplete = false;
            _startupRoutineStarted = false;
            _shuttingDown = false;
            Time.timeScale = 0f;
            EnsureStartupFade();
            _gameStateService?.RequestStateChange(GameState.Loading);
            ResolveSceneIntegrations();
            _worldPersistence?.Configure(_saveService, scene.name);
            BeginGameplayStartup();
        }

        private void Start()
        {
            BeginGameplayStartup();
        }

        private void BeginGameplayStartup()
        {
            if (_startupComplete || !_initialized || _startupRoutineStarted) return;

            EnsureStartupFade();
            ResolveSceneIntegrations();
            _startupRoutineStarted = true;
            StartCoroutine(EnterGameplayAfterSceneStart());
        }

        private void ResolveSceneIntegrations()
        {
            _worldPersistence = null;
            _standbyController = null;
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (_worldPersistence == null &&
                    behaviour is IWorldPersistenceCoordinator persistence)
                    _worldPersistence = persistence;
                if (_standbyController == null &&
                    behaviour is IStandbyController standby)
                    _standbyController = standby;
            }
        }

        private IEnumerator EnterGameplayAfterSceneStart()
        {
            yield return null;

            if (_startupComplete || _gameStateService == null)
                yield break;

            while (_saveService != null &&
                   (_saveService.IsRestoreInProgress || _saveService.IsBusy))
                yield return null;

            _gameStateService.RequestStateChange(GameState.Loading);
            yield return null;
            _standbyController?.Begin();
            _startupComplete = true;
            _startupFade?.FadeOut();
        }

        private void EnsureStartupFade()
        {
            _startupFade = StartupFadeOverlay.Instance;
            if (_startupFade == null)
                _startupFade = FindFirstObjectByType<StartupFadeOverlay>(
                    FindObjectsInactive.Include);
            if (_startupFade == null)
                _startupFade = StartupFadeOverlay.Create();
        }

        private void OnApplicationQuitting()
        {
            if (_saveService != null && !_saveService.IsBusy)
                _saveService.SaveNow("application-quit");
            Shutdown();
        }

        private void Shutdown()
        {
            if (_shuttingDown) return;

            _shuttingDown = true;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.quitting -= OnApplicationQuitting;

            _pauseService?.Dispose();
            _sceneService?.Dispose();
            _eventBus?.Clear();
            ServiceLocator.Clear();

            _pauseService = null;
            _sceneService = null;
            _gameStateService = null;
            _saveService = null;
            _worldPersistence = null;
            _standbyController = null;
            _eventBus = null;
            _initialized = false;
            _startupComplete = false;
            _startupRoutineStarted = false;
            Time.timeScale = 1f;
        }
    }
}
