using FMODUnity;
using SenacJam.Gameplay.Robots;
using UnityEngine;

public class RobotCombinationAudio : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private RobotCombinationController combinationController;
    [SerializeField] private Transform audioTarget;

    [Header("Eventos FMOD")]
    [SerializeField] private EventReference avTransformEvent;
    [SerializeField] private EventReference avIntroBeepEvent;
    [SerializeField] private EventReference avDestransformEvent;

    [Header("Configuração")]
    [SerializeField] private bool playIntroBeepOnlyFirstTime = true;

    private bool _hasPlayedIntro;
    private bool _playedDestransformInAnimation;

    private void Awake()
    {
        if (combinationController == null)
            combinationController = FindFirstObjectByType<RobotCombinationController>();
    }

    private void OnEnable()
    {
        if (combinationController == null)
            return;

        combinationController.AnimationStateChanged += OnAnimationStateChanged;
        combinationController.Combined += OnRobotsCombined;
        combinationController.Separated += OnRobotsSeparated;
    }

    private void OnDisable()
    {
        if (combinationController == null)
            return;

        combinationController.AnimationStateChanged -= OnAnimationStateChanged;
        combinationController.Combined -= OnRobotsCombined;
        combinationController.Separated -= OnRobotsSeparated;
    }

    private void OnAnimationStateChanged(bool isAnimating)
    {
        if (!isAnimating || combinationController == null)
            return;

        if (!combinationController.IsCombined)
        {
            PlayEvent(avTransformEvent);
        }
        else
        {
            _playedDestransformInAnimation = true;
            PlayEvent(avDestransformEvent);
        }
    }

    private void OnRobotsCombined()
    {
        _playedDestransformInAnimation = false;

        if (playIntroBeepOnlyFirstTime && _hasPlayedIntro)
            return;

        _hasPlayedIntro = true;
        PlayEvent(avIntroBeepEvent);
    }

    private void OnRobotsSeparated()
    {
        if (!_playedDestransformInAnimation)
            PlayEvent(avDestransformEvent);

        _playedDestransformInAnimation = false;
    }

    private void PlayEvent(EventReference eventRef)
    {
        if (eventRef.IsNull)
            return;

        GameObject emitterObject = audioTarget != null ? audioTarget.gameObject : gameObject;
        RuntimeManager.PlayOneShotAttached(eventRef, emitterObject);
    }
}

