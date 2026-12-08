/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Define operações de inscrição e publicação de eventos.
 */
using System;

namespace SenacJam.Core.Events
{
    public interface IEventBus
    {
        void Subscribe<TEvent>(Action<TEvent> subscriber) where TEvent : struct, EventBus.IEvent;
        void Unsubscribe<TEvent>(Action<TEvent> subscriber) where TEvent : struct, EventBus.IEvent;
        void Publish<TEvent>(TEvent eventData) where TEvent : struct, EventBus.IEvent;
        void Clear();
    }
}
