/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida pausa e notificações de objetos.
 */
using System;
using NUnit.Framework;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Pause;
using UnityEngine;

namespace SenacJam.Core.Tests
{
    public sealed class PauseServiceTests
    {
        private sealed class TestPausable : IPausable
        {
            public int PauseCalls { get; private set; }
            public int ResumeCalls { get; private set; }
            public Action OnPauseAction { get; set; }

            public void OnPause()
            {
                PauseCalls++;
                OnPauseAction?.Invoke();
            }

            public void OnResume()
            {
                ResumeCalls++;
            }
        }

        private EventBus _eventBus;
        private GameStateService _gameState;
        private PauseService _pauseService;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            _eventBus = new EventBus();
            _gameState = new GameStateService(_eventBus);
            _gameState.RequestStateChange(GameState.Playing);
            _pauseService = new PauseService(_gameState, _eventBus);
        }

        [TearDown]
        public void TearDown()
        {
            _pauseService?.Dispose();
            Time.timeScale = 1f;
            _eventBus?.Clear();
        }

        [Test]
        public void PauseAndResumeSynchronizeStateAndRestoreTimeScale()
        {
            Time.timeScale = 0.75f;
            var pausable = new TestPausable();
            _pauseService.Register(pausable);

            _pauseService.Pause();

            Assert.That(_pauseService.IsPaused, Is.True);
            Assert.That(_gameState.CurrentState, Is.EqualTo(GameState.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(pausable.PauseCalls, Is.EqualTo(1));

            _gameState.RequestStateChange(GameState.Playing);

            Assert.That(_pauseService.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.75f));
            Assert.That(pausable.ResumeCalls, Is.EqualTo(1));
        }

        [Test]
        public void RegistrationWhilePausedNotifiesImmediatelyAndDuplicateIsIgnored()
        {
            _pauseService.Pause();
            var pausable = new TestPausable();

            _pauseService.Register(pausable);
            _pauseService.Register(pausable);

            Assert.That(pausable.PauseCalls, Is.EqualTo(1));
        }

        [Test]
        public void RegistrationChangesDuringNotificationUseSnapshot()
        {
            var first = new TestPausable();
            var second = new TestPausable();
            first.OnPauseAction = () => _pauseService.Unregister(second);
            _pauseService.Register(first);
            _pauseService.Register(second);

            _pauseService.Pause();

            Assert.That(first.PauseCalls, Is.EqualTo(1));
            Assert.That(second.PauseCalls, Is.EqualTo(1));
        }

        [Test]
        public void PauseEventsArePublishedForExternalStateChanges()
        {
            int pauseEvents = 0;
            _eventBus.Subscribe<PauseStateChangedEvent>(_ => pauseEvents++);

            _gameState.RequestStateChange(GameState.Paused);
            _gameState.RequestStateChange(GameState.Playing);

            Assert.That(pauseEvents, Is.EqualTo(2));
        }
    }
}
