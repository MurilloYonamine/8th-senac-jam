/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Coordena a abertura interativa sem bloquear a gameplay.
 */
using System;
using System.Collections.Generic;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Save;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Magnetic;
using SenacJam.Gameplay.Puzzles;
using SenacJam.Gameplay.Robots;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    public sealed class OpeningSequenceController : MonoBehaviour
    {
        [SerializeField] private OpeningSequenceDefinition definition;
        [SerializeField] private OpeningStagePresentation[] presentations = Array.Empty<OpeningStagePresentation>();
        [SerializeField, Min(0f)] private float defaultMovementDistance = 2f;
        [SerializeField] private bool logProgress;

        private readonly HashSet<string> _completedStageIds = new HashSet<string>();
        private readonly HashSet<string> _satisfiedConditions = new HashSet<string>();
        private IEventBus _eventBus;
        private IGameStateService _gameState;
        private ISaveService _saveService;
        private RobotMovement _robotA;
        private RobotMovement _robotV;
        private RobotCombinationController _combination;
        private ColorLever[] _levers = Array.Empty<ColorLever>();
        private PressureButton[] _pressureButtons = Array.Empty<PressureButton>();
        private PuzzleDoor[] _doors = Array.Empty<PuzzleDoor>();
        private MagneticInteractor[] _interactors = Array.Empty<MagneticInteractor>();
        private OpeningStagePresentation _activePresentation;
        private float _distanceA;
        private float _distanceV;
        private float _stageStartedAt;
        private int _currentStageIndex;
        private bool _started;
        private bool _isCompleted;
        private bool _restored;

        public bool IsCompleted => _isCompleted;
        public bool IsCombined => _combination != null && _combination.IsCombined;
        public int CurrentStageIndex => _currentStageIndex;

        private void Awake()
        {
            presentations = presentations ?? Array.Empty<OpeningStagePresentation>();
            _eventBus = ServiceLocator.TryGet(out IEventBus eventBus) ? eventBus : null;
            _saveService = ServiceLocator.TryGet(out ISaveService saveService) ? saveService : null;
            if (_eventBus != null)
                _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out IGameStateService state) &&
                state.CurrentState == GameState.Playing)
                Begin();
        }

        private void Update()
        {
            if (!_started || _isCompleted || _activePresentation == null)
                return;

            OpeningStage stage = CurrentStage;
            if (stage == null)
                return;

            TryCompleteCurrent(stage);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
                _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            UnsubscribeGameplay();
        }

        public void Begin()
        {
            if (_started || _isCompleted || definition == null)
                return;

            if (!_restored)
                _restored = true;
            if (_isCompleted)
                return;

            ResolveGameplay();
            SubscribeGameplay();
            SeedPermanentConditions();
            _started = true;
            ActivateCurrentStage();
        }

        public OpeningSequenceSaveState CaptureProgress()
        {
            var state = new OpeningSequenceSaveState
            {
                sequenceId = definition != null ? definition.SequenceId : string.Empty,
                currentStageIndex = _currentStageIndex,
                isCompleted = _isCompleted
            };
            state.completedStageIds.AddRange(_completedStageIds);
            return state;
        }

        public void RestoreProgress(OpeningSequenceSaveState state)
        {
            if (_restored || state == null || definition == null ||
                !string.Equals(state.sequenceId, definition.SequenceId, StringComparison.Ordinal))
            {
                _restored = true;
                return;
            }

            _completedStageIds.Clear();
            for (int i = 0; i < state.completedStageIds.Count; i++)
                if (!string.IsNullOrWhiteSpace(state.completedStageIds[i]))
                    _completedStageIds.Add(state.completedStageIds[i]);

            _currentStageIndex = Mathf.Clamp(
                state.currentStageIndex, 0, definition.Stages.Count);
            _isCompleted = state.isCompleted;
            _restored = true;
        }

        public void NotifyRegionEntered(string regionId, OpeningRegionRequirement requirement)
        {
            if (string.IsNullOrWhiteSpace(regionId))
                return;

            _satisfiedConditions.Add(ConditionKey(
                OpeningStageConditionType.EnterRegion, regionId, requirement));
            TryCompleteCurrent(CurrentStage);
        }

        private void OnGameStateChanged(GameStateChangedEvent change)
        {
            if (change.NewState == GameState.Playing)
            {
                Begin();
                _activePresentation?.SetPaused(false);
            }
            else if (change.NewState == GameState.Paused)
            {
                _activePresentation?.SetPaused(true);
            }
        }

        private void ResolveGameplay()
        {
            RobotMovement[] robots = FindObjectsByType<RobotMovement>(FindObjectsSortMode.None);
            for (int i = 0; i < robots.Length; i++)
            {
                if (robots[i].Slot == CameraRobotSlot.A) _robotA = robots[i];
                if (robots[i].Slot == CameraRobotSlot.V) _robotV = robots[i];
            }

            _combination = FindFirstObjectByType<RobotCombinationController>();
            _levers = FindObjectsByType<ColorLever>(FindObjectsSortMode.None);
            _pressureButtons = FindObjectsByType<PressureButton>(FindObjectsSortMode.None);
            _doors = FindObjectsByType<PuzzleDoor>(FindObjectsSortMode.None);
            _interactors = FindObjectsByType<MagneticInteractor>(FindObjectsSortMode.None);
        }

        private void SubscribeGameplay()
        {
            if (_robotA != null) _robotA.MovementApplied += OnRobotAMoved;
            if (_robotV != null) _robotV.MovementApplied += OnRobotVMoved;
            if (_combination != null) _combination.Combined += OnCombined;
            for (int i = 0; i < _interactors.Length; i++)
                if (_interactors[i] != null)
                    _interactors[i].InteractionSucceededWith += OnMagneticInteraction;
            for (int i = 0; i < _levers.Length; i++)
                if (_levers[i] != null)
                    _levers[i].ActivatedWith += OnLeverActivated;
            for (int i = 0; i < _pressureButtons.Length; i++)
                if (_pressureButtons[i] != null)
                    _pressureButtons[i].PressedWith += OnPressureButtonPressed;
            for (int i = 0; i < _doors.Length; i++)
                if (_doors[i] != null)
                    _doors[i].OpenedWith += OnDoorOpened;
        }

        private void UnsubscribeGameplay()
        {
            if (_robotA != null) _robotA.MovementApplied -= OnRobotAMoved;
            if (_robotV != null) _robotV.MovementApplied -= OnRobotVMoved;
            if (_combination != null) _combination.Combined -= OnCombined;
            for (int i = 0; i < _interactors.Length; i++)
                if (_interactors[i] != null)
                    _interactors[i].InteractionSucceededWith -= OnMagneticInteraction;
            for (int i = 0; i < _levers.Length; i++)
                if (_levers[i] != null)
                    _levers[i].ActivatedWith -= OnLeverActivated;
            for (int i = 0; i < _pressureButtons.Length; i++)
                if (_pressureButtons[i] != null)
                    _pressureButtons[i].PressedWith -= OnPressureButtonPressed;
            for (int i = 0; i < _doors.Length; i++)
                if (_doors[i] != null)
                    _doors[i].OpenedWith -= OnDoorOpened;
        }

        private void SeedPermanentConditions()
        {
            for (int i = 0; i < _levers.Length; i++)
                if (_levers[i] != null && _levers[i].IsActivated)
                    MarkTargetCondition(OpeningStageConditionType.LeverActivated, _levers[i].gameObject);
            for (int i = 0; i < _pressureButtons.Length; i++)
                if (_pressureButtons[i] != null && _pressureButtons[i].IsPressed)
                    MarkTargetCondition(OpeningStageConditionType.PressureButtonPressed, _pressureButtons[i].gameObject);
            for (int i = 0; i < _doors.Length; i++)
                if (_doors[i] != null && _doors[i].IsOpen)
                    MarkTargetCondition(OpeningStageConditionType.DoorOpened, _doors[i].gameObject);
            if (IsCombined)
                _satisfiedConditions.Add(ConditionKey(
                    OpeningStageConditionType.CombineAV, string.Empty, OpeningRegionRequirement.AnyRobot));
        }

        private void OnRobotAMoved(float distance)
        {
            _distanceA += distance;
            TryCompleteCurrent(CurrentStage);
        }

        private void OnRobotVMoved(float distance)
        {
            _distanceV += distance;
            TryCompleteCurrent(CurrentStage);
        }

        private void OnCombined()
        {
            _satisfiedConditions.Add(ConditionKey(
                OpeningStageConditionType.CombineAV, string.Empty, OpeningRegionRequirement.AnyRobot));
            TryCompleteCurrent(CurrentStage);
        }

        private void OnMagneticInteraction(
            MagneticInteractor interactor, MagneticInteractionTarget target)
        {
            if (target == null) return;
            OpeningStageConditionType type = interactor.IsCombined
                ? OpeningStageConditionType.MagneticAV
                : interactor.GetComponent<RobotMovement>()?.Slot == CameraRobotSlot.A
                    ? OpeningStageConditionType.MagneticA
                    : OpeningStageConditionType.MagneticV;
            MarkTargetCondition(type, target.gameObject);
            TryCompleteCurrent(CurrentStage);
        }

        private void OnLeverActivated(ColorLever lever)
        {
            MarkTargetCondition(OpeningStageConditionType.LeverActivated, lever.gameObject);
            TryCompleteCurrent(CurrentStage);
        }

        private void OnPressureButtonPressed(PressureButton button)
        {
            MarkTargetCondition(OpeningStageConditionType.PressureButtonPressed, button.gameObject);
            TryCompleteCurrent(CurrentStage);
        }

        private void OnDoorOpened(PuzzleDoor door)
        {
            MarkTargetCondition(OpeningStageConditionType.DoorOpened, door.gameObject);
            TryCompleteCurrent(CurrentStage);
        }

        private void MarkTargetCondition(OpeningStageConditionType type, GameObject target)
        {
            string id = GetPersistentId(target);
            _satisfiedConditions.Add(ConditionKey(type, id, OpeningRegionRequirement.AnyRobot));
            _satisfiedConditions.Add(ConditionKey(
                type, string.Empty, OpeningRegionRequirement.AnyRobot));
        }

        private void ActivateCurrentStage()
        {
            if (CurrentStage == null)
            {
                CompleteSequence();
                return;
            }

            _stageStartedAt = Time.unscaledTime;
            _activePresentation?.Hide();
            _activePresentation = FindPresentation(CurrentStage.Id);
            _activePresentation?.Show(CurrentStage);
            TryCompleteCurrent(CurrentStage);
        }

        private void TryCompleteCurrent(OpeningStage stage)
        {
            if (!_started || stage == null || !IsConditionSatisfied(stage.Condition))
                return;

            if (stage.WaitForMinimumPresentation &&
                Time.unscaledTime - _stageStartedAt < stage.MinimumPresentationTime)
                return;

            CompleteCurrentStage(stage);
        }

        private bool IsConditionSatisfied(OpeningStageCondition condition)
        {
            if (condition == null || condition.IsAutomatic)
                return true;

            float required = condition.RequiredDistance > 0f
                ? condition.RequiredDistance
                : defaultMovementDistance;
            switch (condition.Type)
            {
                case OpeningStageConditionType.MoveA:
                    return _distanceA >= required;
                case OpeningStageConditionType.MoveV:
                    return _distanceV >= required;
                case OpeningStageConditionType.MoveBoth:
                    return _distanceA >= required && _distanceV >= required;
                default:
                    return _satisfiedConditions.Contains(ConditionKey(
                        condition.Type, condition.TargetId, condition.RegionRequirement));
            }
        }

        private void CompleteCurrentStage(OpeningStage stage)
        {
            if (!_completedStageIds.Add(stage.Id))
                return;

            if (logProgress)
                Debug.Log($"[OpeningSequence] Etapa concluída: {stage.Id}", this);
            _activePresentation?.Hide();
            _currentStageIndex++;
            if (_currentStageIndex >= definition.Stages.Count)
            {
                CompleteSequence();
                return;
            }

            _saveService?.RequestSave("opening-stage-completed");
            ActivateCurrentStage();
        }

        private void CompleteSequence()
        {
            _isCompleted = true;
            _activePresentation?.Hide();
            _saveService?.RequestSave("opening-completed");
        }

        private OpeningStage CurrentStage =>
            definition != null && _currentStageIndex >= 0 &&
            _currentStageIndex < definition.Stages.Count
                ? definition.Stages[_currentStageIndex]
                : null;

        private OpeningStagePresentation FindPresentation(string stageId)
        {
            for (int i = 0; i < presentations.Length; i++)
                if (presentations[i] != null && presentations[i].StageId == stageId)
                    return presentations[i];
            return null;
        }

        private static string ConditionKey(
            OpeningStageConditionType type, string targetId, OpeningRegionRequirement requirement) =>
            $"{type}|{targetId}|{requirement}";

        private static string GetPersistentId(GameObject target) =>
            target != null ? target.GetComponent<SaveableEntity>()?.PersistentId ?? string.Empty : string.Empty;
    }
}
