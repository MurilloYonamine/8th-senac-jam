/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Eventos do ciclo de persistência publicados no EventBus.
 */
using SenacJam.Core.Events;

namespace SenacJam.Core.Services.Save
{
    public readonly struct SaveStartedEvent : EventBus.IEvent
    {
        public string Reason { get; }
        public SaveStartedEvent(string reason) => Reason = reason;
    }

    public readonly struct SaveCompletedEvent : EventBus.IEvent
    {
        public string SceneId { get; }
        public SaveCompletedEvent(string sceneId) => SceneId = sceneId;
    }

    public readonly struct SaveFailedEvent : EventBus.IEvent
    {
        public string Reason { get; }
        public string Error { get; }
        public SaveFailedEvent(string reason, string error) { Reason = reason; Error = error; }
    }

    public readonly struct LoadCompletedEvent : EventBus.IEvent
    {
        public string SceneId { get; }
        public LoadCompletedEvent(string sceneId) => SceneId = sceneId;
    }

    public readonly struct LoadFailedEvent : EventBus.IEvent
    {
        public string SceneId { get; }
        public string Error { get; }
        public LoadFailedEvent(string sceneId, string error) { SceneId = sceneId; Error = error; }
    }
}
