/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Notifica mudanças no estado de pausa.
 */
using SenacJam.Core.Events;

namespace SenacJam.Core.Services.Pause
{
    public readonly struct PauseStateChangedEvent : EventBus.IEvent
    {
        public bool IsPaused { get; }

        public PauseStateChangedEvent(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }
}
