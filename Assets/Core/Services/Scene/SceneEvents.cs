/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Declara eventos do ciclo de carregamento de cenas.
 */
using SenacJam.Core.Events;
using UnityEngine.SceneManagement;

namespace SenacJam.Core.Services.Scene
{
    public readonly struct SceneLoadStartedEvent : EventBus.IEvent
    {
        public string SceneName { get; }
        public LoadSceneMode Mode { get; }

        public SceneLoadStartedEvent(string sceneName, LoadSceneMode mode)
        {
            SceneName = sceneName;
            Mode = mode;
        }
    }

    public readonly struct SceneLoadedEvent : EventBus.IEvent
    {
        public string SceneName { get; }
        public LoadSceneMode Mode { get; }

        public SceneLoadedEvent(string sceneName, LoadSceneMode mode)
        {
            SceneName = sceneName;
            Mode = mode;
        }
    }

    public readonly struct SceneUnloadStartedEvent : EventBus.IEvent
    {
        public string SceneName { get; }

        public SceneUnloadStartedEvent(string sceneName)
        {
            SceneName = sceneName;
        }
    }

    public readonly struct SceneUnloadedEvent : EventBus.IEvent
    {
        public string SceneName { get; }

        public SceneUnloadedEvent(string sceneName)
        {
            SceneName = sceneName;
        }
    }

    public readonly struct SceneOperationFailedEvent : EventBus.IEvent
    {
        public string SceneName { get; }
        public string Operation { get; }
        public string Error { get; }

        public SceneOperationFailedEvent(string sceneName, string operation, string error)
        {
            SceneName = sceneName;
            Operation = operation;
            Error = error;
        }
    }
}
