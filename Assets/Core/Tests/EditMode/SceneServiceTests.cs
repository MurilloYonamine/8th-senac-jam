/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Valida consultas e ciclo do serviço de cenas.
 */
using NUnit.Framework;
using SenacJam.Core.Events;
using SenacJam.Core.Services.Scene;

namespace SenacJam.Core.Tests
{
    public sealed class SceneServiceTests
    {
        [Test]
        public void ReportsActiveSceneAndStartsWithoutOperations()
        {
            var service = new SceneService(new EventBus());

            Assert.That(service.ActiveScene.IsValid(), Is.True);
            Assert.That(service.IsLoading, Is.False);
            Assert.That(service.IsUnloading, Is.False);

            service.Dispose();
        }

        [Test]
        public void DisposedServiceRejectsSceneQueries()
        {
            var service = new SceneService(new EventBus());
            service.Dispose();

            Assert.Throws<System.ObjectDisposedException>(() => _ = service.ActiveScene);
        }
    }
}
