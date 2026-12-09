/*
 * Autor: Murillo Gomes Yonamine
 * Data: 08/12/2026
 * Descrição: Centraliza as animações DOTween do menu de pausa.
 */
using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenuAnimator : MonoBehaviour
    {
        [Header("Visual elements")]
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private RectTransform title;
        [SerializeField] private RectTransform titleMask;
        [SerializeField] private RectTransform[] options;
        [SerializeField] private CanvasGroup[] optionGroups;
        [SerializeField] private TMP_Text[] optionLabels;
        [SerializeField] private Button[] optionButtons;

        [Header("Timings")]
        [Min(0f)] [SerializeField] private float overlayDuration = 0.3f;
        [Min(0f)] [SerializeField] private float titleDuration = 0.25f;
        [Min(0f)] [SerializeField] private float lineDuration = 0.2f;
        [Min(0f)] [SerializeField] private float optionDuration = 0.24f;
        [Min(0f)] [SerializeField] private float optionInterval = 0.08f;
        [Min(0f)] [SerializeField] private float titleRevealOffset = 70f;
        [Min(0f)] [SerializeField] private float optionEntryOffset = 90f;
        [Range(0f, 1f)] [SerializeField] private float overlayOpacity = 0.82f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color selectedColor = new Color(1f, 0.72f, 0.2f);

        private Sequence _transition;
        private Vector2 _titleShownPosition;
        private Vector2[] _optionShownPositions = Array.Empty<Vector2>();
        private Vector3 _lineShownScale = Vector3.one;
        private Action _closeComplete;
        private bool _isOpen;
        private bool _isTransitioning;

        public bool IsAnimating => _isTransitioning;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            EnsureTitleMask();
            EnsureCanvasGroups();
            ConfigureOptionNavigation();
            CacheShownPositions();
            ResetVisualState();
        }

        private void OnDestroy()
        {
            _transition?.Kill();
        }

        public void Open()
        {
            if (_isOpen) return;

            bool resumeFromCurrentState = _isTransitioning;
            _isOpen = true;
            _closeComplete = null;
            if (!resumeFromCurrentState) ResetVisualState();

            PlayTransition(true);
        }

        public void Close(Action onComplete = null)
        {
            if (onComplete != null) _closeComplete += onComplete;
            if (!_isOpen)
            {
                if (!_isTransitioning) InvokeCloseComplete();
                return;
            }

            _isOpen = false;
            PlayTransition(false);
        }

        private void PlayTransition(bool opening)
        {
            _transition?.Kill();
            SetButtonsInteractable(false);
            if (content != null) content.interactable = false;
            SetOptionGroupsInteractable(false);

            if (overlay != null)
            {
                overlay.interactable = false;
                overlay.blocksRaycasts = true;
            }
            if (content != null) content.blocksRaycasts = true;

            if (!opening) ClearSelection();

            _isTransitioning = true;
            Sequence sequence = DOTween.Sequence().SetUpdate(true);
            _transition = sequence;

            if (opening)
            {
                if (overlay != null)
                    sequence.Insert(0f, overlay.DOFade(overlayOpacity, overlayDuration).SetEase(Ease.OutCubic));
                if (content != null)
                    sequence.Insert(0f, content.DOFade(1f, overlayDuration).SetEase(Ease.OutCubic));
            }
            else
            {
                if (overlay != null)
                    sequence.Insert(0.65f, overlay.DOFade(0f, overlayDuration).SetEase(Ease.InCubic));
                if (content != null)
                    sequence.Insert(0.65f, content.DOFade(0f, overlayDuration).SetEase(Ease.InCubic));
            }

            if (title != null)
            {
                Vector2 titleTargetPosition = opening
                    ? _titleShownPosition
                    : _titleShownPosition + Vector2.down * titleRevealOffset;
                sequence.Insert(0.4f, title.DOAnchorPos(titleTargetPosition, titleDuration)
                    .SetEase(opening ? Ease.OutCubic : Ease.InCubic));
            }

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;

                float insertTime = 0.55f + i * optionInterval;
                Vector2 hiddenPosition = _optionShownPositions[i] - Vector2.right * optionEntryOffset;
                Vector2 optionTargetPosition = opening ? _optionShownPositions[i] : hiddenPosition;
                sequence.Insert(insertTime, options[i].DOAnchorPos(optionTargetPosition, optionDuration)
                    .SetEase(opening ? Ease.OutCubic : Ease.InCubic));

                if (optionGroups[i] != null)
                {
                    sequence.Insert(insertTime, optionGroups[i].DOFade(opening ? 1f : 0f, optionDuration)
                        .SetEase(opening ? Ease.OutCubic : Ease.InCubic));
                }
            }

            sequence.OnComplete(() =>
            {
                _isTransitioning = false;
                if (opening)
                {
                    SetButtonsInteractable(true);
                    SetOptionGroupsInteractable(true);
                    if (content != null) content.interactable = true;
                    SelectFirstOption();
                }
                else
                {
                    ResetVisualState();
                    InvokeCloseComplete();
                }
            });
        }

        private void EnsureTitleMask()
        {
            if (title == null) return;
            if (titleMask != null && titleMask.GetComponent<RectMask2D>() != null) return;

            RectTransform parent = title.parent as RectTransform;
            if (parent == null) return;

            RectMask2D existingMask = parent.GetComponent<RectMask2D>();
            if (existingMask != null)
            {
                titleMask = parent;
                return;
            }

            Vector2 shownPosition = title.anchoredPosition;
            Vector2 shownSize = title.sizeDelta;
            int siblingIndex = title.GetSiblingIndex();
            GameObject maskObject = new GameObject("TitleMask", typeof(RectTransform), typeof(RectMask2D));
            titleMask = maskObject.GetComponent<RectTransform>();
            titleMask.SetParent(parent, false);
            titleMask.SetSiblingIndex(siblingIndex);
            titleMask.anchorMin = title.anchorMin;
            titleMask.anchorMax = title.anchorMax;
            titleMask.pivot = title.pivot;
            titleMask.anchoredPosition = shownPosition;
            titleMask.sizeDelta = shownSize;

            title.SetParent(titleMask, false);
            title.anchorMin = title.anchorMax = new Vector2(0.5f, 0.5f);
            title.anchoredPosition = Vector2.zero;
            title.sizeDelta = shownSize;
        }

        private void EnsureCanvasGroups()
        {
            if (content == null)
            {
                Transform contentTransform = options != null && options.Length > 0 && options[0] != null
                    ? options[0].parent
                    : titleMask != null ? titleMask.parent : null;
                if (contentTransform != null)
                {
                    content = contentTransform.GetComponent<CanvasGroup>();
                    if (content == null) content = contentTransform.gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (options == null) options = Array.Empty<RectTransform>();
            if (optionLabels == null) optionLabels = Array.Empty<TMP_Text>();
            if (optionButtons == null) optionButtons = Array.Empty<Button>();
            if (optionGroups == null || optionGroups.Length != options.Length)
                optionGroups = new CanvasGroup[options.Length];

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;

                if (optionGroups[i] == null)
                {
                    optionGroups[i] = options[i].GetComponent<CanvasGroup>();
                    if (optionGroups[i] == null)
                        optionGroups[i] = options[i].gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private void ConfigureOptionNavigation()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;

                Navigation navigation = optionButtons[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.wrapAround = false;
                navigation.selectOnUp = i > 0 ? optionButtons[i - 1] : null;
                navigation.selectOnDown = i + 1 < optionButtons.Length ? optionButtons[i + 1] : null;
                navigation.selectOnLeft = null;
                navigation.selectOnRight = null;
                optionButtons[i].navigation = navigation;

                if (optionButtons[i].targetGraphic == null && i < optionLabels.Length && optionLabels[i] != null)
                    optionButtons[i].targetGraphic = optionLabels[i];

                ColorBlock colors = optionButtons[i].colors;
                colors.normalColor = normalColor;
                colors.highlightedColor = selectedColor;
                colors.selectedColor = selectedColor;
                optionButtons[i].colors = colors;
            }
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
            if (overlay != null)
            {
                overlay.alpha = 0f;
                overlay.interactable = false;
                overlay.blocksRaycasts = false;
            }
            if (content != null)
            {
                content.alpha = 0f;
                content.interactable = false;
                content.blocksRaycasts = false;
            }
            if (title != null)
                title.anchoredPosition = _titleShownPosition + Vector2.down * titleRevealOffset;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] != null)
                    options[i].anchoredPosition = _optionShownPositions[i] - Vector2.right * optionEntryOffset;
                if (optionGroups[i] != null)
                    optionGroups[i].alpha = 0f;
            }

            SetButtonsInteractable(false);
            SetOptionGroupsInteractable(false);
        }

        private void SetButtonsInteractable(bool value)
        {
            for (int i = 0; i < optionButtons.Length; i++)
                if (optionButtons[i] != null) optionButtons[i].interactable = value;
        }

        private void SetOptionGroupsInteractable(bool value)
        {
            for (int i = 0; i < optionGroups.Length; i++)
            {
                if (optionGroups[i] == null) continue;
                optionGroups[i].interactable = value;
                optionGroups[i].blocksRaycasts = value;
            }
        }

        private void SelectFirstOption()
        {
            if (optionButtons.Length == 0 || optionButtons[0] == null) return;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(optionButtons[0].gameObject);
        }

        private void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] != null && optionButtons[i].gameObject == selected)
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                        break;
                    }
                }
            }
        }

        private void InvokeCloseComplete()
        {
            Action callback = _closeComplete;
            _closeComplete = null;
            callback?.Invoke();
        }
    }
}
