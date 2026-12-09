/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Apresenta o estado Standby e libera a sessão após novo input.
 */
using System.Collections;
using DG.Tweening;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SenacJam.UI.Standby
{
    public sealed class StandbyController : MonoBehaviour, IStandbyController
    {
        [SerializeField, Min(0.1f)] private float wakeDuration = 0.9f;
        [SerializeField] private string prompt = "APERTE QUALQUER BOTÃO";
        [SerializeField] private CanvasGroup standbyCanvasGroup;
        [SerializeField] private TMP_Text promptLabel;

        private IGameStateService _gameState;
        private bool _waitingForRelease;
        private bool _waking;
        private Sequence _pulse;

        public void Begin()
        {
            _gameState = ServiceLocator.Get<IGameStateService>();
            if (standbyCanvasGroup == null)
            {
                Debug.LogError("[Standby] CanvasGroup não configurado na cena.");
                return;
            }
            if (promptLabel != null)
                promptLabel.text = prompt;
            _waking = false;
            _waitingForRelease = HasAnyButtonHeld();
            _gameState.RequestStateChange(GameState.Standby);
            Time.timeScale = 0f;
            standbyCanvasGroup.alpha = 1f;
            _pulse?.Kill();
            _pulse = DOTween.Sequence()
                .Append(standbyCanvasGroup.DOFade(0.35f, 1.4f))
                .Append(standbyCanvasGroup.DOFade(1f, 1.4f))
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void Update()
        {
            if (_gameState == null || _gameState.CurrentState != GameState.Standby ||
                _waking || _waitingForRelease)
            {
                if (_waitingForRelease && !HasAnyButtonHeld())
                    _waitingForRelease = false;
                return;
            }

            if (HasAnyButtonPressed())
                StartCoroutine(Wake());
        }

        private IEnumerator Wake()
        {
            _waking = true;
            _pulse?.Kill();
            standbyCanvasGroup.DOFade(0f, 0.2f).SetUpdate(true);
            // TODO PEDRO: Coloca o audio aqui — despertar robótico após o standby.
            _gameState.RequestStateChange(GameState.WakingUp);
            yield return new WaitForSecondsRealtime(wakeDuration);
            standbyCanvasGroup.alpha = 0f;
            while (HasAnyButtonHeld())
                yield return null;
            Time.timeScale = 1f;
            _gameState.RequestStateChange(GameState.Playing);
            _waking = false;
        }

        private static bool HasAnyButtonPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                return true;
            if (Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame ||
                 Mouse.current.rightButton.wasPressedThisFrame ||
                 Mouse.current.middleButton.wasPressedThisFrame))
                return true;
            if (Gamepad.current != null)
            {
                foreach (InputControl control in Gamepad.current.allControls)
                    if (control is ButtonControl button && button.wasPressedThisFrame)
                        return true;
            }
            return false;
        }

        private static bool HasAnyButtonHeld()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed)
                return true;
            if (Mouse.current != null &&
                (Mouse.current.leftButton.isPressed ||
                 Mouse.current.rightButton.isPressed ||
                 Mouse.current.middleButton.isPressed))
                return true;
            if (Gamepad.current != null)
                foreach (InputControl control in Gamepad.current.allControls)
                    if (control is ButtonControl button && button.isPressed)
                        return true;
            return false;
        }

        private void OnDestroy()
        {
            _pulse?.Kill();
        }
    }
}
