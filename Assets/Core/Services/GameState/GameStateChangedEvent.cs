/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Representa uma mudança de estado global.
 */
using SenacJam.Core.Events;

namespace SenacJam.Core.Services.GameState
{
    public readonly struct GameStateChangedEvent : EventBus.IEvent
    {
        public GameState PreviousState { get; }
        public GameState NewState { get; }

        public GameStateChangedEvent(GameState previousState, GameState newState)
        {
            PreviousState = previousState;
            NewState = newState;
        }
    }
}
