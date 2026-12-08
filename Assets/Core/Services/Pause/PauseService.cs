/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Sincroniza pausa, objetos registrados e tempo.
 */
using System;
using System.Collections.Generic;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using UnityEngine;
using GameStateEnum = SenacJam.Core.Services.GameState.GameState;

namespace SenacJam.Core.Services.Pause
{
    public sealed class PauseService : IPauseService, IDisposable
    {
        private readonly IGameStateService _gameStateService;
        private readonly IEventBus _eventBus;
        private readonly List<IPausable> _pausables = new List<IPausable>();
        private readonly bool _useTimeScale;
        private float _previousTimeScale = 1f;
        private bool _hasSavedTimeScale;
        private bool _disposed;

        public bool IsPaused => _gameStateService.CurrentState == GameStateEnum.Paused;

        public PauseService(IGameStateService gameStateService, IEventBus eventBus, bool useTimeScale = true)
        {
            _gameStateService = gameStateService ?? throw new ArgumentNullException(nameof(gameStateService));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _useTimeScale = useTimeScale;
            _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        public void Pause()
        {
            EnsureNotDisposed();
            _gameStateService.RequestStateChange(GameStateEnum.Paused);
        }

        public void Resume()
        {
            EnsureNotDisposed();
            _gameStateService.RequestStateChange(GameStateEnum.Playing);
        }

        public void TogglePause()
        {
            if (IsPaused)
            {
                Resume();
                return;
            }
            Pause();
        }

        public void Register(IPausable pausable)
        {
            EnsureNotDisposed();
            if (pausable == null) throw new ArgumentNullException(nameof(pausable));
            if (ContainsReference(pausable)) return;

            _pausables.Add(pausable);
            if (IsPaused) pausable.OnPause();
        }

        public void Unregister(IPausable pausable)
        {
            EnsureNotDisposed();
            if (pausable != null)
                _pausables.Remove(pausable);
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            if (IsPaused) NotifyPausables(paused: false);
            RestoreTimeScale();
            _pausables.Clear();
        }

        private void OnGameStateChanged(GameStateChangedEvent stateChange)
        {
            bool wasPaused = stateChange.PreviousState == GameStateEnum.Paused;
            bool isPaused = stateChange.NewState == GameStateEnum.Paused;
            if (wasPaused == isPaused) return;

            if (isPaused)
            {
                if (_useTimeScale)
                {
                    _previousTimeScale = Time.timeScale;
                    _hasSavedTimeScale = true;
                    Time.timeScale = 0f;
                }
            }
            else
            {
                RestoreTimeScale();
            }

            List<Exception> exceptions = NotifyPausables(isPaused);
            try
            {
                _eventBus.Publish(new PauseStateChangedEvent(isPaused));
            }
            catch (AggregateException exception)
            {
                exceptions ??= new List<Exception>();
                exceptions.AddRange(exception.InnerExceptions);
            }

            if (exceptions != null) throw new AggregateException("One or more pause listeners failed.", exceptions);
        }

        private List<Exception> NotifyPausables(bool paused)
        {
            IPausable[] snapshot = _pausables.ToArray();
            List<Exception> exceptions = null;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try
                {
                    if (paused)
                    {
                        snapshot[i].OnPause();
                    }
                    else
                    {
                        snapshot[i].OnResume();
                    }
                }
                catch (Exception exception)
                {
                    exceptions ??= new List<Exception>();
                    exceptions.Add(exception);
                }
            }

            return exceptions;
        }

        private void RestoreTimeScale()
        {
            if (!_useTimeScale || !_hasSavedTimeScale) return;

            Time.timeScale = _previousTimeScale;
            _hasSavedTimeScale = false;
        }

        private void EnsureNotDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(PauseService));
        }

        private bool ContainsReference(IPausable pausable)
        {
            for (int i = 0; i < _pausables.Count; i++)
            {
                if (ReferenceEquals(_pausables[i], pausable))
                    return true;
            }

            return false;
        }
    }
}
