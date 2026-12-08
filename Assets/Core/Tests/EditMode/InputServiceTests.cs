/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida os contextos de entrada por estado.
 */
using NUnit.Framework;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Input;
using SenacJam.Core.Services.Pause;

namespace SenacJam.Core.Tests
{
    public sealed class InputServiceTests
    {
        private EventBus _eventBus;
        private GameStateService _gameState;
        private PauseService _pauseService;
        private InputService _inputService;

        [SetUp]
        public void SetUp()
        {
            _eventBus = new EventBus();
            _gameState = new GameStateService(_eventBus);
            _pauseService = new PauseService(_gameState, _eventBus, useTimeScale: false);
            _inputService = new InputService(_gameState, _pauseService, _eventBus);
        }

        [TearDown]
        public void TearDown()
        {
            _inputService?.Dispose();
            _pauseService?.Dispose();
            _eventBus?.Clear();
        }

        [Test]
        public void GameplayPauseAndGameOverEnableTheirExpectedActionMaps()
        {
            AssertMaps(false, false, false);

            _gameState.RequestStateChange(GameState.Playing);
            AssertMaps(true, false, true);

            _gameState.RequestStateChange(GameState.Paused);
            AssertMaps(false, true, true);

            _gameState.RequestStateChange(GameState.GameOver);
            AssertMaps(false, true, false);

            _gameState.RequestStateChange(GameState.Loading);
            AssertMaps(false, false, false);
        }

        private void AssertMaps(bool gameplay, bool ui, bool global)
        {
            Assert.That(_inputService.IsGameplayEnabled, Is.EqualTo(gameplay));
            Assert.That(_inputService.IsUiEnabled, Is.EqualTo(ui));
            Assert.That(_inputService.IsGlobalEnabled, Is.EqualTo(global));
        }
    }
}
