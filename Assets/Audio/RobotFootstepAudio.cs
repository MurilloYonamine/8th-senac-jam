using FMODUnity;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Robots;
using UnityEngine;

public class RobotFootstepAudio : MonoBehaviour
{
    [Header("Eventos de Passos FMOD")]
    [SerializeField]
    private EventReference passosSozinho;

    [SerializeField]
    private EventReference passosAcoplado;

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

        EventReference selectedEvent = IsCoupled() ? passosAcoplado : passosSozinho;
        if (selectedEvent.IsNull)
            return;

        _lastStepTime = Time.time;
        RuntimeManager.PlayOneShotAttached(selectedEvent, gameObject);
    }

    private bool IsCoupled()
    {
        RobotMovement[] childRobots = GetComponentsInChildren<RobotMovement>(false);
        for (int i = 0; i < childRobots.Length; i++)
        {
            if (childRobots[i] != _movement)
                return true;
        }
        return false;
    }
}
