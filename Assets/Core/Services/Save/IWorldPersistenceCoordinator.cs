/*
 * Autor: Murillo Gomes Yonamine
 * Data: 10/12/2026
 * Descrição: Contrato Core para integrar persistência sem dependência de Gameplay.
 */
namespace SenacJam.Core.Services.Save
{
    public interface IWorldPersistenceCoordinator
    {
        void Configure(ISaveService saveService, string sceneId);
        void SaveIfChanged(string reason);
    }
}
