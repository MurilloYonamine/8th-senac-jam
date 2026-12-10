/*
 * Author: Murillo Gomes Yonamine
 * Date: 10/12/2026
 * Description: Controla a música do tutorial e a transição natural para a música de gameplay via FMOD.
 */
using FMOD.Studio;
using FMODUnity;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;
using SenacJam.Gameplay.Puzzles;
using UnityEngine;

public sealed class MusicController : MonoBehaviour
{
    private enum MusicState
    {
        Idle,
        Tutorial,
        WaitingForTutorialMusicEnd,
        Gameplay
    }

    [Header("Referências")]
    [SerializeField]
    private PuzzleDoor tutorialGate;
    [SerializeField]
    private EventReference tutorialMusicEvent;
    [SerializeField]
    private EventReference gameplayMusicEvent;

    [Header("Configuração")]
    [SerializeField]
    private bool playOnGameStart = true;
    [SerializeField]
    private bool repeatTutorialUntilCompleted = true;
    [SerializeField]
    private bool pauseMusicWithGame = true;

    private IEventBus _eventBus;
    private MusicState _state = MusicState.Idle;
    private EventInstance _activeInstance;
    private bool _hasActiveInstance;
    private bool _activeInstanceStarted;
    private bool _tutorialCompleted;
    private bool _gameOver;

    private void Awake()
    {
        if (tutorialGate == null)
        {
            GameObject gateObject = GameObject.Find("Portao_fim_tutorial") ??
                GameObject.Find("Portao_fim.001");
            if (gateObject != null)
                tutorialGate = gateObject.GetComponent<PuzzleDoor>();
        }

        _eventBus = ServiceLocator.TryGet(out IEventBus eventBus) ? eventBus : null;
        _eventBus?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

        if (tutorialGate != null)
            tutorialGate.OpenedWith += OnTutorialGateOpened;
    }

    private void Start()
    {
        _tutorialCompleted = tutorialGate != null && tutorialGate.IsPermanent;
        if (playOnGameStart && IsPlaying())
            BeginFromCurrentWorldState();
    }

    private void Update()
    {
        if (!_hasActiveInstance || !_activeInstanceStarted)
            return;

        PLAYBACK_STATE playbackState;
        if (_activeInstance.getPlaybackState(out playbackState) != FMOD.RESULT.OK ||
            playbackState != PLAYBACK_STATE.STOPPED)
            return;

        ReleaseActiveInstance();

        if (_state == MusicState.Tutorial)
        {
            if (_tutorialCompleted)
                StartGameplayMusic();
            else if (repeatTutorialUntilCompleted)
                StartTutorialMusic();
            else
                _state = MusicState.WaitingForTutorialMusicEnd;
        }
    }

    private void OnDestroy()
    {
        if (_eventBus != null)
            _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        if (tutorialGate != null)
            tutorialGate.OpenedWith -= OnTutorialGateOpened;
        StopAndReleaseActiveInstance();
    }

    private void OnGameStateChanged(GameStateChangedEvent change)
    {
        switch (change.NewState)
        {
            case GameState.Playing:
                if (!_gameOver && playOnGameStart)
                {
                    if (_hasActiveInstance && pauseMusicWithGame)
                        _activeInstance.setPaused(false);
                    else
                        BeginFromCurrentWorldState();
                }
                break;
            case GameState.Paused:
                if (pauseMusicWithGame && _hasActiveInstance)
                    _activeInstance.setPaused(true);
                break;
            case GameState.Loading:
            case GameState.Standby:
                StopAndReleaseActiveInstance();
                _state = MusicState.Idle;
                break;
            case GameState.GameOver:
                _gameOver = true;
                StopAndReleaseActiveInstance();
                _state = MusicState.Idle;
                break;
        }
    }

    private void OnTutorialGateOpened(PuzzleDoor door)
    {
        if (door != tutorialGate || !door.IsPermanent || _tutorialCompleted)
            return;

        _tutorialCompleted = true;
        if (!_hasActiveInstance && IsPlaying())
            StartGameplayMusic();
    }

    private void BeginFromCurrentWorldState()
    {
        if (_hasActiveInstance || !IsPlaying())
            return;

        _tutorialCompleted = tutorialGate != null && tutorialGate.IsPermanent;
        if (_tutorialCompleted)
            StartGameplayMusic();
        else
            StartTutorialMusic();
    }

    private void StartTutorialMusic()
    {
        StartMusic(tutorialMusicEvent, MusicState.Tutorial);
    }

    private void StartGameplayMusic()
    {
        StartMusic(gameplayMusicEvent, MusicState.Gameplay);
    }

    private void StartMusic(EventReference eventReference, MusicState state)
    {
        if (_hasActiveInstance || eventReference.IsNull)
        {
            if (eventReference.IsNull && state == MusicState.Gameplay)
                _state = MusicState.Gameplay;
            return;
        }

        EventInstance instance = RuntimeManager.CreateInstance(eventReference);
        if (!instance.isValid() || instance.start() != FMOD.RESULT.OK)
        {
            instance.release();
            return;
        }

        _activeInstance = instance;
        _hasActiveInstance = true;
        _activeInstanceStarted = true;
        _state = state;
    }

    private bool IsPlaying() =>
        !ServiceLocator.TryGet(out IGameStateService gameState) ||
        gameState.CurrentState == GameState.Playing;

    private void StopAndReleaseActiveInstance()
    {
        if (!_hasActiveInstance)
            return;

        _activeInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        ReleaseActiveInstance();
    }

    private void ReleaseActiveInstance()
    {
        if (!_hasActiveInstance)
            return;

        _activeInstance.release();
        _activeInstance = default;
        _hasActiveInstance = false;
        _activeInstanceStarted = false;
    }
}
