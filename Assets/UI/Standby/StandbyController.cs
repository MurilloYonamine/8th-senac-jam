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

namespace SenacJam.UI.Standby
{
    public sealed class StandbyController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float wakeDuration = 0.9f;
        [SerializeField] private string prompt = "APERTE QUALQUER BOTÃO";

        private IGameStateService _gameState;
        private CanvasGroup _canvasGroup;
        private bool _waitingForRelease;
        private bool _waking;
        private Sequence _pulse;

        public void Begin()
        {
            _gameState = ServiceLocator.Get<IGameStateService>();
            BuildPrompt();
            _waitingForRelease = HasAnyButtonPressed();
            _gameState.RequestStateChange(GameState.Standby);
            _canvasGroup.alpha = 1f;
            _pulse?.Kill();
            _pulse = DOTween.Sequence()
                .Append(_canvasGroup.DOFade(0.35f, 1.4f))
                .Append(_canvasGroup.DOFade(1f, 1.4f))
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void Update()
        {
            if (_gameState == null || _gameState.CurrentState != GameState.Standby ||
                _waking || _waitingForRelease)
            {
                if (_waitingForRelease && !HasAnyButtonPressed())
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
            _canvasGroup.DOFade(0f, 0.2f).SetUpdate(true);
            _gameState.RequestStateChange(GameState.WakingUp);
            yield return new WaitForSecondsRealtime(wakeDuration);
            _canvasGroup.alpha = 0f;
            _gameState.RequestStateChange(GameState.Playing);
            _waking = false;
        }

        private void BuildPrompt()
        {
            if (_canvasGroup != null) return;

            GameObject canvasObject = new GameObject("StandbyUI");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            _canvasGroup = canvasObject.AddComponent<CanvasGroup>();

            GameObject textObject = new GameObject("Prompt");
            textObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = textObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.1f, 0.04f);
            rect.anchorMax = new Vector2(0.9f, 0.16f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = prompt;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 24f;
            text.color = new Color(0.92f, 0.92f, 0.92f, 1f);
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

        private void OnDestroy()
        {
            _pulse?.Kill();
        }
    }
}
