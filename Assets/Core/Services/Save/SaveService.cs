/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Coordena snapshots, autosave, carregamento e recuperação.
 */
using System;
using System.Collections.Generic;
using SenacJam.Core.Events;
using UnityEngine;

namespace SenacJam.Core.Services.Save
{
    public sealed class SaveService : ISaveService
    {
        private readonly IEventBus _eventBus;
        private readonly SaveFileStorage _storage;
        private SaveData _lastSafeSnapshot;
        private string _sceneId;
        private bool _initialized;
        private bool _dirty;
        private bool _restoreInProgress;
        private bool _operationInProgress;
        private bool _hasValidSave;
        private bool _creditsSeen;
        private string _pendingSaveReason;
        private Func<SaveData> _snapshotProvider;
        private Action<SaveData> _restoreHandler;
        private Func<SaveData, bool> _restoreValidator;

        public bool HasValidSave => _hasValidSave;
        public bool IsBusy => _operationInProgress;
        public bool IsDirty => _dirty;
        public bool CreditsSeen => _creditsSeen;
        public bool IsRestoreInProgress => _restoreInProgress;
        public bool IsInputBlocked => _restoreInProgress;

        public event Action SaveStarted;
        public event Action SaveCompleted;
        public event Action<string> SaveSkipped;
        public event Action<string> SaveFailed;
        public event Action LoadCompleted;
        public event Action<string> LoadFailed;

        public SaveService(IEventBus eventBus, SaveFileStorage storage = null)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _storage = storage ?? new SaveFileStorage();
        }

        public void SetSnapshotProvider(Func<SaveData> provider)
        {
            _snapshotProvider = provider;
        }

        public void SetRestoreHandler(Action<SaveData> handler)
        {
            _restoreHandler = handler;
        }

        public void SetRestoreValidator(Func<SaveData, bool> validator)
        {
            _restoreValidator = validator;
        }

        public void Initialize(string sceneId)
        {
            _sceneId = sceneId;
            _initialized = true;
            _dirty = false;
            _pendingSaveReason = null;
            _hasValidSave = false;
            _creditsSeen = false;
            _lastSafeSnapshot = SaveData.CreateInitial(sceneId);
        }

        public bool LoadLatest()
        {
            if (!_initialized) return false;
            BeginRestore();
            try
            {
                if (TryLoadCompatible(_storage.TryRead, out SaveData loaded) ||
                    TryLoadCompatible(_storage.TryReadBackup, out loaded))
                {
                    _lastSafeSnapshot = loaded;
                    _creditsSeen = loaded.creditsSeen;
                    _hasValidSave = true;
                    _restoreHandler?.Invoke(loaded);
                    LoadCompleted?.Invoke();
                    _eventBus.Publish(new LoadCompletedEvent(_sceneId));
                    return true;
                }

                _lastSafeSnapshot = SaveData.CreateInitial(_sceneId);
                _hasValidSave = false;
                _restoreHandler?.Invoke(_lastSafeSnapshot);
                LoadFailed?.Invoke("Nenhum save válido encontrado; usando estado inicial.");
                _eventBus.Publish(new LoadFailedEvent(_sceneId, "Estado inicial."));
                return false;
            }
            finally
            {
                EndRestore();
            }
        }

        public void RequestSave(string reason)
        {
            _dirty = true;
            _pendingSaveReason = string.IsNullOrWhiteSpace(reason) ? "pending" : reason;
            if (!_restoreInProgress)
                SaveNow(_pendingSaveReason);
        }

        public bool SaveNow(string reason)
        {
            if (!_initialized || _restoreInProgress || _operationInProgress)
                return false;

            _operationInProgress = true;
            SaveStarted?.Invoke();
            _eventBus.Publish(new SaveStartedEvent(reason));
            try
            {
                SaveData snapshot = CaptureSnapshot();
                if (snapshot == null)
                {
                    SaveFailed?.Invoke("Snapshot inseguro; gravação adiada.");
                    return false;
                }
                if (!_dirty && _lastSafeSnapshot != null &&
                    AreEquivalent(snapshot, _lastSafeSnapshot))
                {
                    SaveSkipped?.Invoke("Estado já salvo.");
                    return true;
                }
                string json = SaveSerializer.Serialize(snapshot);
                if (!_storage.TryWrite(json, out string error))
                    throw new InvalidOperationException(error);

                _lastSafeSnapshot = snapshot;
                _hasValidSave = true;
                _dirty = false;
                _pendingSaveReason = null;
                SaveCompleted?.Invoke();
                _eventBus.Publish(new SaveCompletedEvent(snapshot.sceneId));
                return true;
            }
            catch (Exception exception)
            {
                SaveFailed?.Invoke(exception.Message);
                _eventBus.Publish(new SaveFailedEvent(reason, exception.Message));
                return false;
            }
            finally
            {
                _operationInProgress = false;
            }
        }

        public void MarkWorldDirty() => _dirty = true;

        public void MarkCreditsSeen()
        {
            _creditsSeen = true;
            _dirty = true;
            _pendingSaveReason ??= "credits-seen";
        }

        public bool DeleteProgress()
        {
            if (_operationInProgress) return false;
            bool deleted = _storage.DeleteProgress(out string error);
            if (!deleted)
            {
                SaveFailed?.Invoke(error);
                return false;
            }

            _lastSafeSnapshot = SaveData.CreateInitial(_sceneId);
            _hasValidSave = false;
            _creditsSeen = false;
            _dirty = false;
            _pendingSaveReason = null;
            return true;
        }

        public void BeginRestore() => _restoreInProgress = true;
        public void EndRestore()
        {
            _restoreInProgress = false;
            if (_dirty && _initialized && !_operationInProgress)
                SaveNow(string.IsNullOrWhiteSpace(_pendingSaveReason)
                    ? "pending-after-restore"
                    : _pendingSaveReason);
        }

        private SaveData CaptureSnapshot()
        {
            SaveData data = _snapshotProvider?.Invoke();
            if (data == null)
                return null;
            SaveData safeCopy = SaveSerializer.Clone(data) ?? SaveData.CreateInitial(_sceneId);
            safeCopy.sceneId = _sceneId;
            safeCopy.creditsSeen |= _creditsSeen;
            safeCopy.lastSavedAtUtc = DateTime.UtcNow.ToString("O");
            return safeCopy;
        }

        private static bool AreEquivalent(SaveData left, SaveData right)
        {
            string leftTime = left.lastSavedAtUtc;
            string rightTime = right.lastSavedAtUtc;
            left.lastSavedAtUtc = null;
            right.lastSavedAtUtc = null;
            string leftJson = JsonUtility.ToJson(left);
            string rightJson = JsonUtility.ToJson(right);
            left.lastSavedAtUtc = leftTime;
            right.lastSavedAtUtc = rightTime;
            return string.Equals(leftJson, rightJson, StringComparison.Ordinal);
        }

        private delegate bool ReadFile(out string json, out string error);

        private bool TryLoadCompatible(ReadFile read, out SaveData data)
        {
            data = null;
            if (!read(out string json, out _))
                return false;

            if (!SaveSerializer.TryDeserialize(json, out data, out string validationError))
            {
                Debug.LogWarning($"[SaveService] Save rejeitado: {validationError}");
                return false;
            }

            if (!string.Equals(data.sceneId, _sceneId, StringComparison.Ordinal))
            {
                Debug.LogWarning(
                    $"[SaveService] Save rejeitado: cena '{data.sceneId}' não corresponde a '{_sceneId}'.");
                return false;
            }

            if (_restoreValidator != null && !_restoreValidator(data))
            {
                Debug.LogWarning("[SaveService] Save rejeitado: snapshot incompatível com o estado atual da cena.");
                return false;
            }

            return true;
        }
    }
}
