/*
 * Autor: Murillo Gomes Yonamine
 * Descrição: Anima individualmente uma tela interna do menu de pausa.
 */
using System;
using DG.Tweening;
using UnityEngine;

namespace SenacJam.UI.Pause
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class PauseScreenAnimator : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [Min(0f)] [SerializeField] private float duration = 0.25f;
        [Min(0f)] [SerializeField] private float entryOffset = 60f;
        [Range(0.5f, 1f)] [SerializeField] private float entryScale = 0.96f;

        private RectTransform _rect;
        private Vector2 _shownPosition;
        private Sequence _transition;
        private bool _isInitialized;

        public bool IsAnimating => _transition != null && _transition.IsActive();

        private void Awake()
        {
            Initialize();
        }

        private void OnDestroy()
        {
            _transition?.Kill();
        }

        public void Open()
        {
            Initialize();
            _transition?.Kill();

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            _rect.anchoredPosition = _shownPosition + Vector2.right * entryOffset;
            _rect.localScale = Vector3.one * entryScale;

            _transition = DOTween.Sequence().SetUpdate(true);
            _transition.Join(canvasGroup.DOFade(1f, duration).SetEase(Ease.OutCubic));
            _transition.Join(_rect.DOAnchorPos(_shownPosition, duration).SetEase(Ease.OutCubic));
            _transition.Join(_rect.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
            _transition.OnComplete(() =>
            {
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            });
        }

        public void Close(Action onComplete = null)
        {
            Initialize();
            _transition?.Kill();

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            _transition = DOTween.Sequence().SetUpdate(true);
            _transition.Join(canvasGroup.DOFade(0f, duration).SetEase(Ease.InCubic));
            _transition.Join(_rect.DOAnchorPos(
                _shownPosition - Vector2.right * entryOffset, duration).SetEase(Ease.InCubic));
            _transition.Join(_rect.DOScale(
                Vector3.one * entryScale, duration).SetEase(Ease.InCubic));
            _transition.OnComplete(() => onComplete?.Invoke());
        }

        private void Initialize()
        {
            if (_isInitialized)
                return;

            _rect = GetComponent<RectTransform>();
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _shownPosition = _rect.anchoredPosition;
            _isInitialized = true;
        }
    }
}
