/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Controla mapas e entradas do jogador local.
 */
using System;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Pause;
using UnityEngine;
using UnityEngine.InputSystem;
using GameStateEnum = SenacJam.Core.Services.GameState.GameState;

namespace SenacJam.Core.Services.Input
{
    public sealed class InputService : IInputService, IDisposable
    {
        private readonly InputSystem_Actions _actions;
        private readonly IGameStateService _gameStateService;
        private readonly IPauseService _pauseService;
        private readonly IEventBus _eventBus;
        private readonly InputActionReference _navigate;
        private readonly InputActionReference _submit;
        private readonly InputActionReference _cancel;
        private readonly InputActionReference _point;
        private readonly InputActionReference _click;
        private readonly InputActionReference _scrollWheel;
        private Vector2 _movement;
        private Vector2 _look;
        private bool _disposed;

        public Vector2 Movement => _movement;
        public Vector2 Look => _look;
        public bool IsGameplayEnabled => _actions.Gameplay.Get().enabled;
        public bool IsUiEnabled => _actions.UI.Get().enabled;
        public bool IsGlobalEnabled => _actions.Global.Get().enabled;

        public InputActionReference Navigate => _navigate;
        public InputActionReference Submit => _submit;
        public InputActionReference Cancel => _cancel;
        public InputActionReference Point => _point;
        public InputActionReference Click => _click;
        public InputActionReference ScrollWheel => _scrollWheel;

        public event Action JumpPressed;
        public event Action InteractPressed;
        public event Action AttackPressed;

        public InputService(IGameStateService gameStateService, IPauseService pauseService, IEventBus eventBus)
        {
            _gameStateService = gameStateService ?? throw new ArgumentNullException(nameof(gameStateService));
            _pauseService = pauseService ?? throw new ArgumentNullException(nameof(pauseService));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));

            _actions = new InputSystem_Actions();
            _navigate = InputActionReference.Create(_actions.UI.Navigate);
            _submit = InputActionReference.Create(_actions.UI.Submit);
            _cancel = InputActionReference.Create(_actions.UI.Cancel);
            _point = InputActionReference.Create(_actions.UI.Point);
            _click = InputActionReference.Create(_actions.UI.Click);
            _scrollWheel = InputActionReference.Create(_actions.UI.ScrollWheel);

            _actions.Gameplay.Move.performed += OnMovementChanged;
            _actions.Gameplay.Move.canceled += OnMovementChanged;
            _actions.Gameplay.Look.performed += OnLookChanged;
            _actions.Gameplay.Look.canceled += OnLookChanged;
            _actions.Gameplay.Jump.performed += OnJump;
            _actions.Gameplay.Interact.performed += OnInteract;
            _actions.Gameplay.Attack.performed += OnAttack;
            _actions.Global.Pause.performed += OnPause;
            _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            ApplyContext(_gameStateService.CurrentState);
        }

        public void Dispose()
        {
            if (_disposed) return;

            _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            _actions.Gameplay.Move.performed -= OnMovementChanged;
            _actions.Gameplay.Move.canceled -= OnMovementChanged;
            _actions.Gameplay.Look.performed -= OnLookChanged;
            _actions.Gameplay.Look.canceled -= OnLookChanged;
            _actions.Gameplay.Jump.performed -= OnJump;
            _actions.Gameplay.Interact.performed -= OnInteract;
            _actions.Gameplay.Attack.performed -= OnAttack;
            _actions.Global.Pause.performed -= OnPause;
            _actions.Disable();

            DestroyReference(_navigate);
            DestroyReference(_submit);
            DestroyReference(_cancel);
            DestroyReference(_point);
            DestroyReference(_click);
            DestroyReference(_scrollWheel);

            if (Application.isPlaying)
            {
                _actions.Dispose();
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(_actions.asset);
            }

            JumpPressed = null;
            InteractPressed = null;
            AttackPressed = null;
            _movement = Vector2.zero;
            _look = Vector2.zero;
            _disposed = true;
        }

        private void OnMovementChanged(InputAction.CallbackContext context)
        {
            _movement = context.canceled ? Vector2.zero : context.ReadValue<Vector2>();
        }

        private void OnLookChanged(InputAction.CallbackContext context)
        {
            _look = context.canceled ? Vector2.zero : context.ReadValue<Vector2>();
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            JumpPressed?.Invoke();
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            InteractPressed?.Invoke();
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            _pauseService.TogglePause();
        }

        private void OnGameStateChanged(GameStateChangedEvent stateChange)
        {
            ApplyContext(stateChange.NewState);
        }

        private void ApplyContext(GameStateEnum state)
        {
            _actions.Gameplay.Disable();
            _actions.UI.Disable();
            _actions.Global.Disable();

            switch (state)
            {
                case GameStateEnum.Playing:
                    _actions.Gameplay.Enable();
                    _actions.Global.Enable();
                    break;
                case GameStateEnum.Paused:
                    _actions.UI.Enable();
                    _actions.Global.Enable();
                    _movement = Vector2.zero;
                    _look = Vector2.zero;
                    break;
                case GameStateEnum.GameOver:
                    _actions.UI.Enable();
                    _movement = Vector2.zero;
                    _look = Vector2.zero;
                    break;
                case GameStateEnum.None:
                case GameStateEnum.Loading:
                    _movement = Vector2.zero;
                    _look = Vector2.zero;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown game state.");
            }
        }

        private static void DestroyReference(InputActionReference reference)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(reference);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(reference);
            }
        }
    }
}
