/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Evento publicado quando a composição de câmeras muda.
 */
using SenacJam.Core.Events;

namespace SenacJam.Gameplay.CameraSystem
{
    public readonly struct CameraModeChangedEvent : EventBus.IEvent
    {
        public readonly CameraViewMode PreviousMode;
        public readonly CameraViewMode NewMode;

        public CameraModeChangedEvent(CameraViewMode previousMode, CameraViewMode newMode)
        {
            PreviousMode = previousMode;
            NewMode = newMode;
        }
    }
}
