using FMODUnity;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Robots;
using UnityEngine;

public class RobotFootstepAudio : MonoBehaviour
{
    [Header("Eventos de Passos FMOD")]
    [SerializeField] private EventReference passosA;
    [SerializeField] private EventReference passosV;
    [SerializeField] private EventReference passosAV;

    [Header("Proteção contra disparo duplo")]
    [SerializeField, Min(0f)]
    private float minStepInterval = 0.15f;

    private RobotMovement _movement;
    private float _lastStepTime = -10f;

    private void Awake()
    {
        _movement = GetComponent<RobotMovement>();
    }
    public void PlayStep()
    {
        if (Time.time - _lastStepTime < minStepInterval)
            return;

        EventReference selectedEvent = ResolveCurrentEvent();
        if (selectedEvent.IsNull)
            return;

        _lastStepTime = Time.time;
        RuntimeManager.PlayOneShotAttached(selectedEvent, gameObject);
    }

    private EventReference ResolveCurrentEvent()
    {
        if (_movement.Slot == CameraRobotSlot.A && HasCoupledRobot())
            return passosAV;

        return _movement.Slot == CameraRobotSlot.A ? passosA : passosV;
    }

    private bool HasCoupledRobot()
    {
        RobotMovement[] childRobots = GetComponentsInChildren<RobotMovement>(false);
        for (int i = 0; i < childRobots.Length; i++)
        {
            if (childRobots[i] != _movement && childRobots[i].Slot == CameraRobotSlot.V)
                return true;
        }
        return false;
    }
}
