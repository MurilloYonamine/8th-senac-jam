/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Contrato de uma entidade que participa do snapshot do mundo.
 */
namespace SenacJam.Core.Services.Save
{
    public interface ISaveable
    {
        string SaveId { get; }
        void Capture(SaveData data);
        void Restore(SaveData data);
        bool IsSafeToSave { get; }
    }
}
