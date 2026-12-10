using UnityEngine;
using FMODUnity;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Gameplay.Robots;

[DisallowMultipleComponent]
[RequireComponent(typeof(RobotMovement))]
public class RobotFirstMoveBeep : MonoBehaviour
{
    [Header("Evento Beep FMOD")]
    [SerializeField] private EventReference wakeBeepEvent;

    [Header("Ajuste de Sensibilidade")]
    [SerializeField, Min(0.001f)]
    private float minMoveThreshold = 0.05f;

    private RobotMovement _movement;
    private float _accumulatedDistance;
    private bool _hasPlayed;

    private void Awake()
    {
        _movement = GetComponent<RobotMovement>();
    }

    private void OnEnable()
    {
        if (!_hasPlayed)
            _movement.MovementApplied += OnMovementApplied;
    }

    private void OnDisable()
    {
        _movement.MovementApplied -= OnMovementApplied;
    }

    private void OnMovementApplied(float distanceMoved)
    {
        if (_hasPlayed)
            return;

        if (ServiceLocator.TryGet(out IGameStateService state) && state.CurrentState != GameState.Playing)
            return;

        _accumulatedDistance += distanceMoved;
        if (_accumulatedDistance < minMoveThreshold)
            return;

        _hasPlayed = true;
        _movement.MovementApplied -= OnMovementApplied;

        if (!wakeBeepEvent.IsNull)
            RuntimeManager.PlayOneShotAttached(wakeBeepEvent, gameObject);
    }

}
