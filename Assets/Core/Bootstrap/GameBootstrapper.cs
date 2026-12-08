/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Compõe e mantém serviços durante a sessão.
 */
using System.Collections;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Input;
using SenacJam.Core.Services.Pause;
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
        private InputService _inputService;
        private bool _initialized;
        private bool _startupComplete;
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
            _inputService = new InputService(_gameStateService, _pauseService, _eventBus);

            ServiceLocator.Register<IEventBus>(_eventBus);
            ServiceLocator.Register<IGameStateService>(_gameStateService);
            ServiceLocator.Register<ISceneService>(_sceneService);
            ServiceLocator.Register<IPauseService>(_pauseService);
            ServiceLocator.Register<IInputService>(_inputService);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_startupComplete || !_initialized) return;

            StartCoroutine(EnterGameplayAfterSceneStart());
        }

        private IEnumerator EnterGameplayAfterSceneStart()
        {
            yield return null;

            if (_startupComplete || _gameStateService == null)
                yield break;

            _startupComplete = true;
            _gameStateService.RequestStateChange(GameState.Playing);
        }

        private void OnApplicationQuitting()
        {
            Shutdown();
        }

        private void Shutdown()
        {
            if (_shuttingDown) return;

            _shuttingDown = true;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.quitting -= OnApplicationQuitting;

            _inputService?.Dispose();
            _pauseService?.Dispose();
            _sceneService?.Dispose();
            _eventBus?.Clear();
            ServiceLocator.Clear();

            _inputService = null;
            _pauseService = null;
            _sceneService = null;
            _gameStateService = null;
            _eventBus = null;
            _initialized = false;
        }
    }
}
