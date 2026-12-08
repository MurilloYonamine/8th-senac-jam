/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Executa operações assíncronas com o SceneManager.
 */
using System;
using System.Threading.Tasks;
using SenacJam.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace SenacJam.Core.Services.Scene
{
    public sealed class SceneService : ISceneService, IDisposable
    {
        private readonly IEventBus _eventBus;
        private bool _operationInProgress;
        private bool _isLoading;
        private bool _isUnloading;
        private bool _disposed;

        public UnityScene ActiveScene
        {
            get
            {
                EnsureNotDisposed();
                return SceneManager.GetActiveScene();
            }
        }

        public bool IsLoading => _isLoading;
        public bool IsUnloading => _isUnloading;

        public SceneService(IEventBus eventBus)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public async Task<UnityScene> LoadAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            EnsureCanStartOperation(sceneName);
            _operationInProgress = true;
            _isLoading = true;

            try
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, mode);
                if (operation == null)
                    throw new InvalidOperationException($"Unity could not start loading scene '{sceneName}'.");

                PublishSafely(new SceneLoadStartedEvent(sceneName, mode));
                var completion = new TaskCompletionSource<UnityScene>();
                operation.completed += _ =>
                {
                    UnityScene loadedScene = SceneManager.GetSceneByName(sceneName);
                    if (!loadedScene.IsValid() || !loadedScene.isLoaded)
                    {
                        completion.TrySetException(
                            new InvalidOperationException($"Scene '{sceneName}' did not load successfully."));
                        return;
                    }

                    completion.TrySetResult(loadedScene);
                };

                UnityScene scene = await completion.Task;
                PublishSafely(new SceneLoadedEvent(sceneName, mode));
                return scene;
            }
            catch (Exception exception)
            {
                PublishSafely(new SceneOperationFailedEvent(sceneName, "Load", exception.Message));
                throw;
            }
            finally
            {
                _isLoading = false;
                _operationInProgress = false;
            }
        }

        public async Task UnloadAsync(string sceneName)
        {
            EnsureCanStartOperation(sceneName);
            _operationInProgress = true;
            _isUnloading = true;

            try
            {
                AsyncOperation operation = SceneManager.UnloadSceneAsync(sceneName);
                if (operation == null)
                    throw new InvalidOperationException($"Unity could not start unloading scene '{sceneName}'.");

                PublishSafely(new SceneUnloadStartedEvent(sceneName));
                var completion = new TaskCompletionSource<bool>();
                operation.completed += _ => completion.TrySetResult(true);
                await completion.Task;
                PublishSafely(new SceneUnloadedEvent(sceneName));
            }
            catch (Exception exception)
            {
                PublishSafely(new SceneOperationFailedEvent(sceneName, "Unload", exception.Message));
                throw;
            }
            finally
            {
                _isUnloading = false;
                _operationInProgress = false;
            }
        }

        public void Dispose()
        {
            _disposed = true;
        }

        private void EnsureCanStartOperation(string sceneName)
        {
            EnsureNotDisposed();
            if (string.IsNullOrWhiteSpace(sceneName))
                throw new ArgumentException("A scene name is required.", nameof(sceneName));
            if (_operationInProgress)
                throw new InvalidOperationException("A scene operation is already in progress.");
        }

        private void EnsureNotDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(SceneService));
        }

        private void PublishSafely<TEvent>(TEvent eventData) where TEvent : struct, EventBus.IEvent
        {
            try
            {
                _eventBus.Publish(eventData);
            }
            catch (AggregateException exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
