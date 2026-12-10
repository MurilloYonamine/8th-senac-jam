/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Conecta o SaveService às entidades espaciais básicas da cena.
 */
using System;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Magnetic;
using SenacJam.Gameplay.OpeningSequence;
using SenacJam.Gameplay.Puzzles;
using SenacJam.Gameplay.Robots;
using UnityEngine;

namespace SenacJam.Gameplay.Persistence
{
    [DisallowMultipleComponent]
    public sealed class WorldPersistenceCoordinator : MonoBehaviour, IWorldPersistenceCoordinator
    {
        [SerializeField, Min(1f)] private float autosaveInterval = 30f;

        private ISaveService _saveService;
        private RobotMovement _robotA;
        private RobotMovement _robotV;
        private RobotCombinationController _combination;
        private RobotPartCollectible[] _parts = Array.Empty<RobotPartCollectible>();
        private RobotObjectiveProgress[] _objectives = Array.Empty<RobotObjectiveProgress>();
        private ColorLever[] _levers = Array.Empty<ColorLever>();
        private PuzzleDoor[] _doors = Array.Empty<PuzzleDoor>();
        private MagneticCargo[] _cargo = Array.Empty<MagneticCargo>();
        private MagneticSocket[] _sockets = Array.Empty<MagneticSocket>();
        private PressureButton[] _pressureButtons = Array.Empty<PressureButton>();
        private MagneticInteractor[] _interactors = Array.Empty<MagneticInteractor>();
        private RobotEscapeExit[] _escapeExits = Array.Empty<RobotEscapeExit>();
        private OpeningSequenceController _openingSequence;
        private float _nextAutosave;
        private float _nextRetry;
        private Vector3 _lastA;
        private Vector3 _lastV;
        private SaveData _lastSuccessfulSnapshot;
        private bool _configured;
        private bool _restoringFallback;

        public void Configure(ISaveService saveService, string sceneId)
        {
            Unsubscribe();
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _robotA = null;
            _robotV = null;
            _combination = FindFirstObjectByType<RobotCombinationController>();
            _openingSequence = FindFirstObjectByType<OpeningSequenceController>();
            _lastSuccessfulSnapshot = null;
            _nextRetry = 0f;

            RobotMovement[] robots = FindObjectsByType<RobotMovement>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (RobotMovement robot in robots)
            {
                if (robot.Slot == CameraRobotSlot.A) _robotA = robot;
                else if (robot.Slot == CameraRobotSlot.V) _robotV = robot;
            }
            _parts = FindObjectsByType<RobotPartCollectible>(FindObjectsSortMode.None);
            _objectives = FindObjectsByType<RobotObjectiveProgress>(FindObjectsSortMode.None);
            _levers = FindObjectsByType<ColorLever>(FindObjectsSortMode.None);
            _doors = FindObjectsByType<PuzzleDoor>(FindObjectsSortMode.None);
            _cargo = FindObjectsByType<MagneticCargo>(FindObjectsSortMode.None);
            _sockets = FindObjectsByType<MagneticSocket>(FindObjectsSortMode.None);
            _pressureButtons = FindObjectsByType<PressureButton>(FindObjectsSortMode.None);
            _interactors = FindObjectsByType<MagneticInteractor>(FindObjectsSortMode.None);
            _escapeExits = FindObjectsByType<RobotEscapeExit>(FindObjectsSortMode.None);
            foreach (RobotObjectiveProgress objective in _objectives)
            {
                objective.ProgressChanged += OnProgressChanged;
                objective.ObjectiveCompleted += OnObjectiveCompleted;
            }
            foreach (ColorLever lever in _levers)
                lever.Activated += OnLeverActivated;
            foreach (MagneticSocket socket in _sockets)
                socket.CargoAccepted += OnCargoAccepted;
            if (_combination != null)
            {
                _combination.Separated += OnCombinationChanged;
            }
            foreach (RobotEscapeExit exit in _escapeExits)
                if (exit != null)
                    exit.Victory += OnVictory;

            _saveService.Initialize(sceneId);
            _saveService.SetSnapshotProvider(Capture);
            _saveService.SetRestoreHandler(Restore);
            _saveService.SetRestoreValidator(ValidateWorldSnapshot);
            _saveService.SaveCompleted += OnSaveCompleted;
            _configured = true;
            _nextAutosave = Time.unscaledTime + autosaveInterval;

            _saveService.LoadLatest();
        }

    private void Update()
        {
            if (!_configured)
                return;

            if (ServiceLocator.TryGet(out IGameStateService gameState) &&
                gameState.CurrentState == GameState.Playing &&
                _saveService.IsDirty && !_saveService.IsBusy)
                if (Time.unscaledTime >= _nextRetry)
                {
                    if (_saveService.SaveNow("pending-safe-state"))
                        _nextRetry = 0f;
                    else
                        _nextRetry = Time.unscaledTime + 0.5f;
                }

            if (ServiceLocator.TryGet(out IGameStateService readyState) &&
                readyState.CurrentState == GameState.Playing &&
                !_saveService.HasValidSave && !_saveService.IsDirty &&
                !_saveService.IsBusy)
                _saveService.SaveNow("initial-world");

            if (!ServiceLocator.TryGet(out IGameStateService state) ||
                (state.CurrentState != GameState.Playing &&
                 state.CurrentState != GameState.Paused) ||
                Time.unscaledTime < _nextAutosave)
                return;

            _nextAutosave = Time.unscaledTime + autosaveInterval;
            SaveIfChanged("periodic");
        }

        public void SaveIfChanged(string reason)
        {
            SaveData snapshot = Capture();
            if (snapshot == null ||
                (_lastSuccessfulSnapshot != null &&
                 AreEquivalent(snapshot, _lastSuccessfulSnapshot)))
                return;

            if (_saveService.SaveNow(reason))
            {
                _lastA = snapshot.robotA.position.ToVector3();
                _lastV = snapshot.robotV.position.ToVector3();
                _lastSuccessfulSnapshot = SaveSerializer.Clone(snapshot);
            }
        }

        private void OnProgressChanged(int collected, int required) =>
            _saveService.RequestSave("part-collected");

        private void OnObjectiveCompleted() =>
            _saveService.RequestSave("objective-completed");

        private void OnLeverActivated() =>
            _saveService.RequestSave("lever-activated");

        private void OnCargoAccepted(MagneticCargo cargo) =>
            _saveService.RequestSave("cargo-accepted");

        private SaveData Capture() => CaptureWorld(true);

        private SaveData CaptureWorld(bool enforceSafety)
        {
            if (enforceSafety && !IsWorldSafe())
                return null;

            SaveData data = SaveData.CreateInitial(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            data.openingSequence = _openingSequence != null
                ? _openingSequence.CaptureProgress()
                : new OpeningSequenceSaveState();
            if (!CaptureRobot(_robotA, data.robotA, "robot-a", enforceSafety) ||
                !CaptureRobot(_robotV, data.robotV, "robot-v", enforceSafety))
                return null;
            foreach (RobotPartCollectible part in _parts)
                if (part != null && part.IsCollected && !string.IsNullOrWhiteSpace(part.PartId))
                    data.collectedPartIds.Add(part.PartId);
            foreach (ColorLever lever in _levers)
                if (lever != null && lever.IsActivated && TryGetId(lever, out string leverId))
                    data.activatedLeverIds.Add(leverId);
            foreach (PuzzleDoor door in _doors)
                if (door != null && door.IsPermanent && TryGetId(door, out string doorId))
                    data.permanentlyOpenedDoorIds.Add(doorId);
            foreach (MagneticCargo cargo in _cargo)
            {
                if (cargo == null || !TryGetId(cargo, out string cargoId))
                    continue;
                var cargoData = new CargoSaveState
                {
                    identity = cargoId,
                    position = new Vector3Data(cargo.Body.position),
                    rotation = new QuaternionData(cargo.Body.rotation),
                    accepted = cargo.IsAccepted,
                    routeIndex = cargo.RouteIndex,
                    valid = true
                };
                if (!cargoData.position.IsFinite || !cargoData.rotation.IsFinite ||
                    !IsValidRotation(cargoData.rotation) ||
                    (enforceSafety && !IsPositionSafe(cargo.Body.position, cargo)))
                    return null;
                if (cargo.IsAccepted && cargo.PlannedDestination != null)
                    cargoData.socketId = FindSocketId(cargo.PlannedDestination);
                data.magneticCargo.Add(cargoData);
            }
            foreach (RobotObjectiveProgress objective in _objectives)
                if (objective != null)
                {
                    data.objectiveCompleted |= objective.IsObjectiveCompleted;
                    data.finalButtonsActivated |= objective.AreFinalButtonsActivated;
                }
            data.isGameCompleted = false;
            foreach (RobotEscapeExit exit in _escapeExits)
                if (exit != null && exit.IsComplete)
                    data.isGameCompleted = true;
            foreach (PressureButton button in _pressureButtons)
                if (button != null && button.IsPressed && TryGetId(button, out string buttonId))
                    data.pressedPressureButtonIds.Add(buttonId);
            return data;
        }

        private static bool CaptureRobot(
            RobotMovement robot, RobotSaveState state, string identity, bool enforceSafety)
        {
            state.identity = identity;
            if (robot == null) return false;

            Rigidbody body = robot.Body != null ? robot.Body : robot.GetComponent<Rigidbody>();
            state.position = new Vector3Data(body != null ? body.position : robot.transform.position);
            state.rotation = new QuaternionData(body != null ? body.rotation : robot.transform.rotation);
            state.valid = state.position.IsFinite && state.rotation.IsFinite &&
                (!enforceSafety || IsPositionSafe(state.position.ToVector3(), robot));
            return state.valid;
        }

        private void Restore(SaveData data)
        {
            SaveData rollback = !_restoringFallback ? CaptureWorld(false) : null;
            foreach (RobotPartCollectible part in _parts)
                if (part != null && data.collectedPartIds.Contains(part.PartId))
                    part.RestoreCollected();
            foreach (RobotObjectiveProgress objective in _objectives)
            {
                objective?.RestoreCollectedParts(data.collectedPartIds);
                objective?.RestoreFinalButtonsActivated(data.finalButtonsActivated);
            }
            foreach (ColorLever lever in _levers)
                if (lever != null && TryGetId(lever, out string leverId) &&
                    data.activatedLeverIds.Contains(leverId))
                    lever.RestoreActivated();
            foreach (PuzzleDoor door in _doors)
                door?.ResetForRestore();
            foreach (PuzzleDoor door in _doors)
                if (door != null && TryGetId(door, out string doorId) &&
                    data.permanentlyOpenedDoorIds.Contains(doorId))
                    door.RestorePermanent();
            foreach (MagneticCargo cargo in _cargo)
            {
                if (cargo == null || !TryGetId(cargo, out string cargoId))
                    continue;
                CargoSaveState state = data.magneticCargo.Find(item => item.identity == cargoId);
                if (state == null || !state.valid)
                    continue;
                Transform socketPoint = FindSocketPoint(state.socketId);
                cargo.RestoreState(state.position.ToVector3(), state.rotation.ToQuaternion(),
                    state.accepted, socketPoint, state.routeIndex);
            }
            RestoreRobot(_robotA, data.robotA);
            RestoreRobot(_robotV, data.robotV);
            foreach (PressureButton button in _pressureButtons)
                button?.RestorePressed();
            foreach (PuzzleDoor door in _doors)
                door?.FinishRestore();
            _openingSequence?.RestoreProgress(data.openingSequence);
            if (data.isGameCompleted)
                foreach (RobotEscapeExit exit in _escapeExits)
                    exit?.RestoreVictory();
            if (ServiceLocator.TryGet(out ICameraService cameraService))
                cameraService.RebuildAfterWorldRestore();
            if (!ValidateRestoredSpatialState() && rollback != null)
            {
                Debug.LogError("[SaveService] Restauração espacial inválida; revertendo para o estado anterior.");
                _restoringFallback = true;
                Restore(rollback);
                _restoringFallback = false;
                return;
            }
            _lastA = _robotA != null ? _robotA.transform.position : Vector3.zero;
            _lastV = _robotV != null ? _robotV.transform.position : Vector3.zero;
            _lastSuccessfulSnapshot = SaveSerializer.Clone(data);
        }

        private bool ValidateWorldSnapshot(SaveData data)
        {
            if (data == null || !data.robotA.valid || !data.robotV.valid ||
                !IsValidTransform(data.robotA.position, data.robotA.rotation) ||
                !IsValidTransform(data.robotV.position, data.robotV.rotation))
                return false;

            if (_openingSequence != null &&
                !_openingSequence.IsProgressValid(data.openingSequence))
                return false;

            var partIds = new System.Collections.Generic.HashSet<string>(
                StringComparer.Ordinal);
            foreach (RobotPartCollectible part in _parts)
                if (part != null && !string.IsNullOrWhiteSpace(part.PartId))
                    partIds.Add(part.PartId);
            foreach (string id in data.collectedPartIds)
                if (!partIds.Contains(id)) return false;

            if (!AllIdsExist(data.activatedLeverIds, _levers) ||
                !AllIdsExist(data.permanentlyOpenedDoorIds, _doors) ||
                !AllIdsExist(data.pressedPressureButtonIds, _pressureButtons))
                return false;

            var cargoIds = new System.Collections.Generic.HashSet<string>(
                StringComparer.Ordinal);
            foreach (MagneticCargo cargo in _cargo)
                if (cargo != null && TryGetId(cargo, out string id))
                    cargoIds.Add(id);
            var savedCargoIds = new System.Collections.Generic.HashSet<string>(
                StringComparer.Ordinal);
            foreach (CargoSaveState cargo in data.magneticCargo)
            {
                if (cargo == null || !cargoIds.Contains(cargo.identity) ||
                    !cargo.valid || !IsValidTransform(cargo.position, cargo.rotation))
                    return false;
                if (!savedCargoIds.Add(cargo.identity))
                    return false;
                if (cargo.accepted && FindSocketPoint(cargo.socketId) == null)
                    return false;
            }
            foreach (string id in cargoIds)
                if (!savedCargoIds.Contains(id))
                    return false;
            return savedCargoIds.Count == cargoIds.Count;
        }

        private static bool AllIdsExist<T>(System.Collections.Generic.List<string> ids, T[] components)
            where T : Component
        {
            foreach (string id in ids)
            {
                bool found = false;
                foreach (T component in components)
                    if (TryGetId(component, out string componentId) && componentId == id)
                    {
                        found = true;
                        break;
                    }
                if (!found) return false;
            }
            return true;
        }

        private MagneticCargo FindCargo(string id)
        {
            foreach (MagneticCargo cargo in _cargo)
                if (cargo != null && TryGetId(cargo, out string cargoId) && cargoId == id)
                    return cargo;
            return null;
        }

        private static bool TryGetId(Component component, out string id)
        {
            SaveableEntity entity = component != null
                ? component.GetComponent<SaveableEntity>()
                : null;
            id = entity != null ? entity.PersistentId : null;
            return !string.IsNullOrWhiteSpace(id);
        }

        private string FindSocketId(Transform destination)
        {
            foreach (MagneticSocket socket in _sockets)
                if (socket != null && socket.SnapPoint == destination)
                    return socket.PersistentId;
            return null;
        }

        private Transform FindSocketPoint(string socketId)
        {
            if (string.IsNullOrWhiteSpace(socketId))
                return null;
            foreach (MagneticSocket socket in _sockets)
                if (socket != null && socket.PersistentId == socketId)
                    return socket.SnapPoint;
            return null;
        }

        private void OnCombinationChanged() =>
            _saveService?.RequestSave("combination-changed");

        private void OnVictory() =>
            _saveService?.RequestSave("victory");

        private void OnSaveCompleted()
        {
            SaveData snapshot = Capture();
            if (snapshot != null)
                _lastSuccessfulSnapshot = SaveSerializer.Clone(snapshot);
        }

        private bool IsWorldSafe()
        {
            if (_combination != null && _combination.IsAnimating)
                return false;
            if (_combination != null && _combination.IsCombined)
                return false;
            foreach (MagneticInteractor interactor in _interactors)
                if (interactor != null && interactor.IsInteracting)
                    return false;
            foreach (PuzzleDoor door in _doors)
                if (door != null && door.IsOpen && !door.IsPermanent &&
                    !door.IsHeldByPressure && door.IsTemporaryCountdownActive)
                    return false;
            foreach (RobotEscapeExit exit in _escapeExits)
                if (exit != null && exit.IsEscapeWindowOpen)
                    return false;
            if (ServiceLocator.TryGet(out IGameStateService state) &&
                (state.CurrentState == GameState.Loading ||
                 state.CurrentState == GameState.Standby ||
                 state.CurrentState == GameState.WakingUp))
                return false;
            return true;
        }

        private static bool IsPositionSafe(Vector3 position, Component owner)
        {
            if (owner == null)
                return false;
            if (!IsFinite(position) || position.sqrMagnitude > 100000000f)
            {
                Debug.LogWarning(
                    $"[SaveService] Spatial validation failed for '{GetPersistenceLabel(owner)}': " +
                    $"invalid position {position}.",
                    owner);
                return false;
            }

            const float contactTolerance = 0.02f;
            Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>(true);
            if (ownerColliders.Length == 0)
            {
                Debug.LogWarning(
                    $"[SaveService] Spatial validation skipped '{GetPersistenceLabel(owner)}': no physical colliders.",
                    owner);
                return true;
            }

            Physics.SyncTransforms();
            Vector3 ownerOffset = position - owner.transform.position;
            foreach (Collider ownerCollider in ownerColliders)
            {
                if (ownerCollider == null || !ownerCollider.enabled || ownerCollider.isTrigger)
                    continue;

                Bounds bounds = ownerCollider.bounds;
                bounds.center += ownerOffset;
                Vector3 queryExtents = bounds.extents + Vector3.one * contactTolerance;
                Collider[] candidates = Physics.OverlapBox(
                    bounds.center,
                    queryExtents,
                    Quaternion.identity,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                foreach (Collider candidate in candidates)
                {
                    if (candidate == null || candidate == ownerCollider ||
                        candidate.isTrigger || BelongsTo(ownerCollider, candidate, owner.transform))
                        continue;

                    if (!Physics.ComputePenetration(
                            ownerCollider,
                            ownerCollider.transform.position + ownerOffset,
                            ownerCollider.transform.rotation,
                            candidate,
                            candidate.transform.position,
                            candidate.transform.rotation,
                            out Vector3 direction,
                            out float penetration))
                        continue;

                    if (penetration <= contactTolerance)
                        continue;

                    Debug.LogWarning(
                        $"[SaveService] Spatial validation failed for '{GetPersistenceLabel(owner)}' " +
                        $"at {position}. Collider '{ownerCollider.name}' penetrates " +
                        $"'{candidate.name}' by {penetration:F4}m " +
                        $"(direction {direction}). Conflicting entity: " +
                        $"'{GetPersistenceLabel(candidate)}'.",
                        owner);
                    return false;
                }
            }

            return true;
        }

        private static bool BelongsTo(Collider first, Collider second, Transform owner)
        {
            return second.transform == owner ||
                second.transform.IsChildOf(owner) ||
                owner.IsChildOf(second.transform) ||
                first.transform == second.transform ||
                first.transform.IsChildOf(second.transform) ||
                second.transform.IsChildOf(first.transform);
        }

        private static string GetPersistenceLabel(Component component)
        {
            if (component == null)
                return "<null>";

            SaveableEntity entity = component.GetComponentInParent<SaveableEntity>() ??
                component.GetComponentInChildren<SaveableEntity>(true);
            string id = entity != null ? entity.PersistentId : null;
            return string.IsNullOrWhiteSpace(id)
                ? component.name
                : $"{component.name} ({id})";
        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        private static bool IsValidTransform(Vector3Data position, QuaternionData rotation)
        {
            if (!position.IsFinite || !rotation.IsFinite)
                return false;
            return IsValidRotation(rotation) && position.ToVector3().sqrMagnitude <= 100000000f;
        }

        private static bool IsValidRotation(QuaternionData rotation)
        {
            float magnitude = rotation.x * rotation.x + rotation.y * rotation.y +
                rotation.z * rotation.z + rotation.w * rotation.w;
            return magnitude > 0.0001f && magnitude < 1.21f;
        }

        private bool ValidateRestoredSpatialState()
        {
            Physics.SyncTransforms();
            bool valid = true;
            if (_robotA == null)
            {
                Debug.LogWarning("[SaveService] Spatial validation failed: Robot A is missing.", this);
                valid = false;
            }
            else
                valid &= IsPositionSafe(_robotA.transform.position, _robotA);

            if (_robotV == null)
            {
                Debug.LogWarning("[SaveService] Spatial validation failed: Robot V is missing.", this);
                valid = false;
            }
            else
                valid &= IsPositionSafe(_robotV.transform.position, _robotV);

            foreach (MagneticCargo cargo in _cargo)
                if (cargo != null)
                    valid &= IsPositionSafe(cargo.transform.position, cargo);
            return valid;
        }

        private static bool AreEquivalent(SaveData left, SaveData right)
        {
            if (left == null || right == null) return false;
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

        private void Unsubscribe()
        {
            foreach (RobotObjectiveProgress objective in _objectives)
            {
                if (objective == null) continue;
                objective.ProgressChanged -= OnProgressChanged;
                objective.ObjectiveCompleted -= OnObjectiveCompleted;
            }
            foreach (ColorLever lever in _levers)
                if (lever != null) lever.Activated -= OnLeverActivated;
            foreach (MagneticSocket socket in _sockets)
                if (socket != null) socket.CargoAccepted -= OnCargoAccepted;
            if (_combination != null)
            {
                _combination.Separated -= OnCombinationChanged;
            }
            foreach (RobotEscapeExit exit in _escapeExits)
                if (exit != null)
                    exit.Victory -= OnVictory;
            if (_saveService != null)
                _saveService.SaveCompleted -= OnSaveCompleted;
            _configured = false;
        }

        private static void RestoreRobot(RobotMovement robot, RobotSaveState state)
        {
            if (robot == null || state == null || !state.valid ||
                !state.position.IsFinite || !state.rotation.IsFinite)
                return;

            Rigidbody body = robot.Body != null ? robot.Body : robot.GetComponent<Rigidbody>();
            Vector3 position = state.position.ToVector3();
            Quaternion rotation = state.rotation.ToQuaternion();
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = position;
                body.rotation = rotation;
                Physics.SyncTransforms();
            }
            else
            {
                robot.transform.SetPositionAndRotation(position, rotation);
            }
        }
    }
}
