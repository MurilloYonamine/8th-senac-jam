/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Distribui eventos tipados de forma síncrona.
 */
using System;
using System.Collections.Generic;

namespace SenacJam.Core.Events
{
    public sealed class EventBus : IEventBus
    {
        public interface IEvent { }
        private interface IChannel { }

        private sealed class Channel<TEvent> : IChannel where TEvent : struct, IEvent
        {
            private Action<TEvent>[] _subscribers = Array.Empty<Action<TEvent>>();

            public void Subscribe(Action<TEvent> subscriber)
            {
                var updated = new Action<TEvent>[_subscribers.Length + 1];
                Array.Copy(_subscribers, updated, _subscribers.Length);
                updated[updated.Length - 1] = subscriber;
                _subscribers = updated;
            }

            public void Unsubscribe(Action<TEvent> subscriber)
            {
                int index = Array.IndexOf(_subscribers, subscriber);
                if (index < 0) return;

                var updated = new Action<TEvent>[_subscribers.Length - 1];
                if (index > 0) Array.Copy(_subscribers, 0, updated, 0, index);
                if (index < _subscribers.Length - 1) Array.Copy(_subscribers, index + 1, updated, index, _subscribers.Length - index - 1);
                _subscribers = updated;
            }

            public void Publish(TEvent eventData)
            {
                Action<TEvent>[] snapshot = _subscribers;
                List<Exception> exceptions = null;

                for (int i = 0; i < snapshot.Length; i++)
                {
                    try
                    {
                        snapshot[i](eventData);
                    }
                    catch (Exception exception)
                    {
                        exceptions ??= new List<Exception>();
                        exceptions.Add(exception);
                    }
                }

                if (exceptions != null)
                    throw new AggregateException("One or more event subscribers failed.", exceptions);
            }
        }

        private readonly Dictionary<Type, IChannel> _channels = new Dictionary<Type, IChannel>();

        public void Subscribe<TEvent>(Action<TEvent> subscriber) where TEvent : struct, IEvent
        {
            if (subscriber == null)
                throw new ArgumentNullException(nameof(subscriber));

            GetOrCreateChannel<TEvent>().Subscribe(subscriber);
        }

        public void Unsubscribe<TEvent>(Action<TEvent> subscriber) where TEvent : struct, IEvent
        {
            if (subscriber == null)
                throw new ArgumentNullException(nameof(subscriber));

            if (_channels.TryGetValue(typeof(TEvent), out IChannel channel))
                ((Channel<TEvent>)channel).Unsubscribe(subscriber);
        }

        public void Publish<TEvent>(TEvent eventData) where TEvent : struct, IEvent
        {
            if (_channels.TryGetValue(typeof(TEvent), out IChannel channel))
                ((Channel<TEvent>)channel).Publish(eventData);
        }

        public void Clear()
        {
            _channels.Clear();
        }

        private Channel<TEvent> GetOrCreateChannel<TEvent>() where TEvent : struct, IEvent
        {
            Type eventType = typeof(TEvent);
            if (!_channels.TryGetValue(eventType, out IChannel channel))
            {
                var created = new Channel<TEvent>();
                _channels.Add(eventType, created);
                return created;
            }

            return (Channel<TEvent>)channel;
        }
    }
}
