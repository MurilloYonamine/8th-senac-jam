/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida transições do estado global.
 */
using NUnit.Framework;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;

namespace SenacJam.Core.Tests
{
    public sealed class GameStateServiceTests
    {
        [Test]
        public void SuccessfulTransitionUpdatesHistoryAndPublishesEvent()
        {
            var bus = new EventBus();
            var service = new GameStateService(bus);
            int notifications = 0;
            GameStateChangedEvent received = default;
            bus.Subscribe<GameStateChangedEvent>(eventData =>
            {
                notifications++;
                received = eventData;
            });

            Assert.That(service.RequestStateChange(GameState.Playing), Is.True);
            Assert.That(service.CurrentState, Is.EqualTo(GameState.Playing));
            Assert.That(service.PreviousState, Is.EqualTo(GameState.None));
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(received.PreviousState, Is.EqualTo(GameState.None));
            Assert.That(received.NewState, Is.EqualTo(GameState.Playing));
        }

        [Test]
        public void InvalidAndRedundantTransitionsDoNotNotify()
        {
            var bus = new EventBus();
            var service = new GameStateService(bus);
            int notifications = 0;
            bus.Subscribe<GameStateChangedEvent>(_ => notifications++);

            Assert.That(service.RequestStateChange(GameState.Paused), Is.False);
            Assert.That(service.RequestStateChange(GameState.None), Is.False);
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void PausedGameCanOnlyResumeThroughPlayingOrExit()
        {
            var service = new GameStateService(new EventBus());
            service.RequestStateChange(GameState.Playing);
            Assert.That(service.RequestStateChange(GameState.Paused), Is.True);
            Assert.That(service.RequestStateChange(GameState.Loading), Is.True);

            Assert.That(service.PreviousState, Is.EqualTo(GameState.Paused));
            Assert.That(service.CurrentState, Is.EqualTo(GameState.Loading));
        }
    }
}
