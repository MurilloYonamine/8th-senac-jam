/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida e publica transições do estado global.
 */
using System;
using SenacJam.Core.Events;

namespace SenacJam.Core.Services.GameState
{
    public sealed class GameStateService : IGameStateService
    {
        private readonly IEventBus _eventBus;

        public GameState CurrentState { get; private set; } = GameState.None;
        public GameState PreviousState { get; private set; } = GameState.None;

        public GameStateService(IEventBus eventBus)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public bool RequestStateChange(GameState newState)
        {
            if (newState == CurrentState || !IsValidTransition(CurrentState, newState))
                return false;

            GameState oldState = CurrentState;
            PreviousState = oldState;
            CurrentState = newState;
            _eventBus.Publish(new GameStateChangedEvent(oldState, newState));
            return true;
        }

        private static bool IsValidTransition(GameState current, GameState next)
        {
            switch (current)
            {
                case GameState.None:
                    return next == GameState.Loading || next == GameState.Playing;
                case GameState.Loading:
                    return next == GameState.Standby || next == GameState.Playing || next == GameState.GameOver;
                case GameState.Standby:
                    return next == GameState.WakingUp || next == GameState.Loading || next == GameState.GameOver;
                case GameState.WakingUp:
                    return next == GameState.Playing || next == GameState.Loading || next == GameState.GameOver;
                case GameState.Playing:
                    return next == GameState.Loading || next == GameState.Paused || next == GameState.GameOver;
                case GameState.Paused:
                    return next == GameState.Playing || next == GameState.Loading || next == GameState.GameOver;
                case GameState.GameOver:
                    return next == GameState.Loading || next == GameState.Playing;
                default:
                    throw new ArgumentOutOfRangeException(nameof(current), current, "Unknown game state.");
            }
        }
    }
}
