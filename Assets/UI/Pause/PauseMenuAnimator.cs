/*
 * Autor: Murillo Gomes Yonamine
 * Data: 08/12/2026
 * Descrição: Centraliza as animações DOTween do menu de pausa.
 */
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenuAnimator : MonoBehaviour
    {
        [Header("Visual elements")]
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private RectTransform title;
        [SerializeField] private RectTransform line;
        [SerializeField] private RectTransform[] options;
        [SerializeField] private TMP_Text[] optionLabels;
        [SerializeField] private Button[] optionButtons;

        [Header("Timings")]
        [Min(0f)] [SerializeField] private float overlayDuration = 0.22f;
        [Min(0f)] [SerializeField] private float titleDuration = 0.3f;
        [Min(0f)] [SerializeField] private float lineDuration = 0.24f;
        [Min(0f)] [SerializeField] private float optionDuration = 0.2f;
        [Min(0f)] [SerializeField] private float optionInterval = 0.06f;
        [Min(0f)] [SerializeField] private float titleRevealOffset = 70f;
        [Min(0f)] [SerializeField] private float optionEntryOffset = 90f;
        [Range(0f, 1f)] [SerializeField] private float overlayOpacity = 0.82f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color selectedColor = new Color(1f, 0.72f, 0.2f);

        private Sequence _transition;
        private Vector2 _titleShownPosition;
        private Vector2[] _optionShownPositions;
        private bool _isOpen;

        public bool IsAnimating => _transition != null && _transition.IsActive();
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            CacheShownPositions();
            ResetVisualState();
        }

        private void OnDestroy()
        {
            _transition?.Kill();
        }

        public void Open()
        {
            if (_isOpen && !IsAnimating) return;
            _isOpen = true;
            PlayTransition(true);
        }

        public void Close()
        {
            if (!_isOpen && !IsAnimating) return;
            _isOpen = false;
            PlayTransition(false);
        }

        public void SetSelected(int index)
        {
            for (int i = 0; i < optionLabels.Length; i++)
            {
                Color target = i == index ? selectedColor : normalColor;
                optionLabels[i].DOColor(target, 0.12f).SetUpdate(true);
            }
        }

        private void PlayTransition(bool opening)
        {
            _transition?.Kill();
            SetButtonsInteractable(false);

            if (opening) ResetVisualState();
            else SetButtonsInteractable(false);

            _transition = DOTween.Sequence().SetUpdate(true);
            if (overlay != null)
                _transition.Join(overlay.DOFade(opening ? overlayOpacity : 0f, overlayDuration).SetEase(opening ? Ease.OutCubic : Ease.InCubic));
            if (line != null)
                _transition.Join(line.DOScaleX(opening ? 1f : 0f, lineDuration).SetEase(opening ? Ease.OutCubic : Ease.InCubic));
            if (title != null)
                _transition.Join(title.DOAnchorPosY(opening ? _titleShownPosition.y : _titleShownPosition.y - titleRevealOffset, titleDuration)
                    .SetEase(opening ? Ease.OutCubic : Ease.InCubic));

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;
                float delay = i * optionInterval;
                float targetX = opening ? _optionShownPositions[i].x : _optionShownPositions[i].x + optionEntryOffset;
                _transition.Insert(delay, options[i].DOAnchorPosX(targetX, optionDuration)
                    .SetEase(opening ? Ease.OutCubic : Ease.InCubic));
            }

            _transition.OnComplete(() =>
            {
                if (!opening) ResetVisualState();
                SetButtonsInteractable(opening);
            });
        }

        private void CacheShownPositions()
        {
            if (title != null) _titleShownPosition = title.anchoredPosition;
            _optionShownPositions = new Vector2[options.Length];
            for (int i = 0; i < options.Length; i++)
                if (options[i] != null) _optionShownPositions[i] = options[i].anchoredPosition;
        }

        private void ResetVisualState()
        {
            if (overlay != null) overlay.alpha = 0f;
            if (line != null) line.localScale = new Vector3(0f, 1f, 1f);
            if (title != null) title.anchoredPosition = _titleShownPosition + Vector2.down * titleRevealOffset;
            for (int i = 0; i < options.Length; i++)
                if (options[i] != null) options[i].anchoredPosition = _optionShownPositions[i] + Vector2.right * optionEntryOffset;
            SetButtonsInteractable(false);
        }

        private void SetButtonsInteractable(bool value)
        {
            for (int i = 0; i < optionButtons.Length; i++)
                if (optionButtons[i] != null) optionButtons[i].interactable = value;
        }
    }
}
