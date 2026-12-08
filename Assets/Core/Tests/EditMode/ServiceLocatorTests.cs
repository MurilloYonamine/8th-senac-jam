/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida registro e resolução de serviços.
 */
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SenacJam.Core.Services.ServiceLocator;

namespace SenacJam.Core.Tests
{
    public sealed class ServiceLocatorTests
    {
        private interface ITestService
        {
            int Value { get; }
        }

        private sealed class TestService : ITestService
        {
            public int Value { get; }

            public TestService(int value)
            {
                Value = value;
            }
        }

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
        }

        [Test]
        public void RegisterAndResolveUsesInterfaceKey()
        {
            var service = new TestService(7);

            ServiceLocator.Register<ITestService>(service);

            Assert.That(ServiceLocator.Get<ITestService>(), Is.SameAs(service));
            Assert.That(ServiceLocator.TryGet(out ITestService resolved), Is.True);
            Assert.That(resolved.Value, Is.EqualTo(7));
        }

        [Test]
        public void DuplicateRegistrationThrowsUnlessReplacementIsRequested()
        {
            ServiceLocator.Register<ITestService>(new TestService(1));
            Assert.Throws<InvalidOperationException>(
                () => ServiceLocator.Register<ITestService>(new TestService(2)));

            var replacement = new TestService(3);
            ServiceLocator.Register<ITestService>(replacement, replaceExisting: true);

            Assert.That(ServiceLocator.Get<ITestService>(), Is.SameAs(replacement));
        }

        [Test]
        public void MissingServiceCanBeCheckedOrThrowsWhenResolved()
        {
            Assert.That(ServiceLocator.TryGet(out ITestService service), Is.False);
            Assert.That(service, Is.Null);
            Assert.Throws<KeyNotFoundException>(() => ServiceLocator.Get<ITestService>());
        }

        [Test]
        public void UnregisterAndClearRemoveRegistrations()
        {
            ServiceLocator.Register<ITestService>(new TestService(1));

            Assert.That(ServiceLocator.Unregister<ITestService>(), Is.True);
            Assert.That(ServiceLocator.Unregister<ITestService>(), Is.False);
            ServiceLocator.Register<ITestService>(new TestService(2));
            ServiceLocator.Clear();

            Assert.That(ServiceLocator.TryGet(out ITestService _), Is.False);
        }
    }
}
