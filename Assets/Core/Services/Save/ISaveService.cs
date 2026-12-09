/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Define o contrato da persistência automática de gameplay.
 */
using System;

namespace SenacJam.Core.Services.Save
{
    public interface ISaveService
    {
        bool HasValidSave { get; }
        bool IsBusy { get; }
        bool IsDirty { get; }
        bool CreditsSeen { get; }
        bool IsRestoreInProgress { get; }
        event Action SaveStarted;
        event Action SaveCompleted;
        event Action<string> SaveSkipped;
        event Action<string> SaveFailed;
        event Action LoadCompleted;
        event Action<string> LoadFailed;

        void Initialize(string sceneId);
        void SetSnapshotProvider(Func<SaveData> provider);
        void SetRestoreHandler(Action<SaveData> handler);
        void SetRestoreValidator(Func<SaveData, bool> validator);
        bool LoadLatest();
        void RequestSave(string reason);
        bool SaveNow(string reason);
        void MarkWorldDirty();
        void MarkCreditsSeen();
        bool DeleteProgress();
        void BeginRestore();
        void EndRestore();
        bool IsInputBlocked { get; }
    }
}
