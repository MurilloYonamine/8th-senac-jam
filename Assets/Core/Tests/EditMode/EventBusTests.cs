/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida publicação e isolamento de eventos.
 */
using System;
using NUnit.Framework;
using SenacJam.Core.Events;

namespace SenacJam.Core.Tests
{
    public sealed class EventBusTests
    {
        private readonly struct FirstEvent : EventBus.IEvent
        {
            public int Value { get; }

            public FirstEvent(int value)
            {
                Value = value;
            }
        }

        private readonly struct SecondEvent : EventBus.IEvent
        {
        }

        [Test]
        public void PublishesToMultipleSubscribersWithoutMixingEventTypes()
        {
            var bus = new EventBus();
            int total = 0;
            int secondCount = 0;
            bus.Subscribe<FirstEvent>(eventData => total += eventData.Value);
            bus.Subscribe<FirstEvent>(eventData => total += eventData.Value * 2);
            bus.Subscribe<SecondEvent>(_ => secondCount++);

            bus.Publish(new FirstEvent(4));

            Assert.That(total, Is.EqualTo(12));
            Assert.That(secondCount, Is.Zero);
        }

        [Test]
        public void SubscriptionChangesDuringPublishAffectTheNextPublish()
        {
            var bus = new EventBus();
            int secondSubscriberCalls = 0;
            Action<FirstEvent> secondSubscriber = _ => secondSubscriberCalls++;
            bus.Subscribe<FirstEvent>(_ => bus.Unsubscribe(secondSubscriber));
            bus.Subscribe(secondSubscriber);

            bus.Publish(new FirstEvent(1));
            bus.Publish(new FirstEvent(1));

            Assert.That(secondSubscriberCalls, Is.EqualTo(1));
        }

        [Test]
        public void ContinuesAfterSubscriberExceptionsThenThrowsAggregate()
        {
            var bus = new EventBus();
            int calls = 0;
            bus.Subscribe<FirstEvent>(_ => throw new InvalidOperationException("subscriber failure"));
            bus.Subscribe<FirstEvent>(_ => calls++);

            Assert.Throws<AggregateException>(() => bus.Publish(new FirstEvent(1)));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void ClearRemovesAllSubscribers()
        {
            var bus = new EventBus();
            int calls = 0;
            bus.Subscribe<FirstEvent>(_ => calls++);
            bus.Clear();

            bus.Publish(new FirstEvent(1));

            Assert.That(calls, Is.Zero);
        }
    }
}
