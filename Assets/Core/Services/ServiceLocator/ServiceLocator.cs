/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Registra serviços por contrato sem buscas na cena.
 */
using System;
using System.Collections.Generic;

namespace SenacJam.Core.Services.ServiceLocator
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<TService>(TService service, bool replaceExisting = false) where TService : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));

            Type serviceType = typeof(TService);
            if (Services.ContainsKey(serviceType))
            {
                if (!replaceExisting)
                {
                    throw new InvalidOperationException($"A service for {serviceType.FullName} is already registered.");
                }
                Services[serviceType] = service;
                return;
            }

            Services.Add(serviceType, service);
        }

        public static TService Get<TService>() where TService : class
        {
            if (TryGet(out TService service)) return service;

            throw new KeyNotFoundException($"No service is registered for {typeof(TService).FullName}.");
        }

        public static bool TryGet<TService>(out TService service) where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out object instance))
            {
                service = (TService)instance;
                return true;
            }

            service = null;
            return false;
        }

        public static bool Unregister<TService>() where TService : class
        {
            return Services.Remove(typeof(TService));
        }

        public static void Clear()
        {
            Services.Clear();
        }
    }
}
