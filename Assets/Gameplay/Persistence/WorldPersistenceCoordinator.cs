/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Conecta o SaveService às entidades espaciais básicas da cena.
 */
using System;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Magnetic;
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
        private float _nextAutosave;
        private Vector3 _lastA;
        private Vector3 _lastV;
        private bool _configured;

        public void Configure(ISaveService saveService, string sceneId)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _robotA = null;
            _robotV = null;
            _combination = FindFirstObjectByType<RobotCombinationController>();

            RobotMovement[] robots = FindObjectsByType<RobotMovement>(FindObjectsSortMode.None);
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
                _combination.Combined += OnCombinationChanged;
                _combination.Separated += OnCombinationChanged;
            }

            _saveService.Initialize(sceneId);
            _saveService.SetSnapshotProvider(Capture);
            _saveService.SetRestoreHandler(Restore);
            _configured = true;
            _nextAutosave = Time.unscaledTime + autosaveInterval;

            if (!_saveService.LoadLatest())
                _saveService.SaveNow("initial-world");
        }

        private void Update()
        {
            if (!_configured || Time.unscaledTime < _nextAutosave)
                return;

            _nextAutosave = Time.unscaledTime + autosaveInterval;
            SaveIfChanged("periodic");
        }

        public void SaveIfChanged(string reason)
        {
            SaveData snapshot = Capture();
            if (snapshot.robotA.valid && snapshot.robotV.valid &&
                snapshot.robotA.position.ToVector3() == _lastA &&
                snapshot.robotV.position.ToVector3() == _lastV)
                return;

            _lastA = snapshot.robotA.position.ToVector3();
            _lastV = snapshot.robotV.position.ToVector3();
            _saveService.SaveNow(reason);
        }

        private void OnProgressChanged(int collected, int required) =>
            _saveService.RequestSave("part-collected");

        private void OnObjectiveCompleted() =>
            _saveService.RequestSave("objective-completed");

        private void OnLeverActivated() =>
            _saveService.RequestSave("lever-activated");

        private void OnCargoAccepted(MagneticCargo cargo) =>
            _saveService.RequestSave("cargo-accepted");

        private SaveData Capture()
        {
            SaveData data = SaveData.CreateInitial(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            CaptureRobot(_robotA, data.robotA, "robot-a");
            CaptureRobot(_robotV, data.robotV, "robot-v");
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
                    valid = true
                };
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
            data.isGameCompleted = data.objectiveCompleted && data.finalButtonsActivated;
            if (_combination != null)
            {
                data.robotsCombined = _combination.IsCombined;
                data.combinationRemainingTime = _combination.RemainingCombineTime;
            }
            foreach (PressureButton button in _pressureButtons)
                if (button != null && button.IsPressed && TryGetId(button, out string buttonId))
                    data.pressedPressureButtonIds.Add(buttonId);
            return data;
        }

        private static void CaptureRobot(RobotMovement robot, RobotSaveState state, string identity)
        {
            state.identity = identity;
            if (robot == null) return;

            Rigidbody body = robot.Body != null ? robot.Body : robot.GetComponent<Rigidbody>();
            state.position = new Vector3Data(body != null ? body.position : robot.transform.position);
            state.rotation = new QuaternionData(body != null ? body.rotation : robot.transform.rotation);
            state.valid = state.position.IsFinite && state.rotation.IsFinite;
        }

        private void Restore(SaveData data)
        {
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
                    state.accepted, socketPoint);
            }
            RestoreRobot(_robotA, data.robotA);
            RestoreRobot(_robotV, data.robotV);
            if (_combination != null && data.robotsCombined)
                _combination.RestoreCombined(data.combinationRemainingTime);
            foreach (PressureButton button in _pressureButtons)
                if (button != null && TryGetId(button, out string buttonId) &&
                    data.pressedPressureButtonIds.Contains(buttonId))
                    button.RestorePressed();
            _lastA = _robotA != null ? _robotA.transform.position : Vector3.zero;
            _lastV = _robotV != null ? _robotV.transform.position : Vector3.zero;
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
                body.velocity = Vector3.zero;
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
