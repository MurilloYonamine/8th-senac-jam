using FMODUnity;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Robots;
using UnityEngine;

public class RobotFootstepAudio : MonoBehaviour
{
    [Header("Eventos de Passos FMOD")]
    [SerializeField] private EventReference passosSozinho;
    [SerializeField] private EventReference passosAV;

    [Header("Referência de Combinação")]
    [SerializeField] private RobotCombinationController combinationController;
    [SerializeField] private bool isBaseRobotWhenCombined = true;

    [Header("Proteção contra disparo duplo")]
    [SerializeField, Min(0f)] private float minStepInterval = 0.15f;

    private RobotMovement _movement;
    private float _lastStepTime = -10f;

    private void Awake()
    {
        _movement = GetComponent<RobotMovement>();
        if (combinationController == null)
            combinationController = FindFirstObjectByType<RobotCombinationController>();
    }

    public void PlayStep()
    {
        if (Time.time - _lastStepTime < minStepInterval)
            return;

        bool isCombined = combinationController != null && combinationController.IsCombined;

        if (isCombined && !isBaseRobotWhenCombined)
            return;

        EventReference selectedEvent = isCombined ? passosAV : passosSozinho;
        if (selectedEvent.IsNull)
            return;

        _lastStepTime = Time.time;
        RuntimeManager.PlayOneShotAttached(selectedEvent, gameObject);
    }
}
