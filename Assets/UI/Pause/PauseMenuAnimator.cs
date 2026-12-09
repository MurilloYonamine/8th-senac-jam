/*
 * Autor: Murillo Gomes Yonamine
 * Descrição: Faz somente a transição visual do menu de pausa.
 */
using System;
using DG.Tweening;
using UnityEngine;

namespace SenacJam.UI.Pause
{
    public sealed class PauseMenuAnimator : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private CanvasGroup content;
        [Min(0f)] [SerializeField] private float duration = 0.25f;
        [Range(0f, 1f)] [SerializeField] private float overlayOpacity = 0.82f;

        private Sequence _transition;
        private bool _isOpen;
        private bool _isTransitioning;
        private Action _closeComplete;

        public CanvasGroup Content => content;
        public bool IsOpen => _isOpen;
        public bool IsAnimating => _isTransitioning;

        private void Awake()
        {
            ResetVisualState();
        }

        private void OnDestroy()
        {
            _transition?.Kill();
        }

        public void Open()
        {
            if (_isOpen && !_isTransitioning) return;

            _isOpen = true;
            _closeComplete = null;
            Play(true);
        }

        public void Close(Action onComplete = null)
        {
            if (onComplete != null) _closeComplete += onComplete;
            if (!_isOpen)
            {
                InvokeCloseComplete();
                return;
            }

            _isOpen = false;
            Play(false);
        }

        private void Play(bool opening)
        {
            _transition?.Kill();
            _isTransitioning = true;

            if (overlay != null) overlay.blocksRaycasts = true;
            if (content != null) content.blocksRaycasts = true;
            if (content != null) content.interactable = opening;

            Sequence sequence = DOTween.Sequence().SetUpdate(true);
            _transition = sequence;

            if (overlay != null)
                sequence.Join(overlay.DOFade(opening ? overlayOpacity : 0f, duration));
            if (content != null)
                sequence.Join(content.DOFade(opening ? 1f : 0f, duration));

            sequence.OnComplete(() =>
            {
                _isTransitioning = false;
                if (!opening)
                {
                    if (overlay != null) overlay.blocksRaycasts = false;
                    if (content != null)
                    {
                        content.blocksRaycasts = false;
                        content.interactable = false;
                    }
                    InvokeCloseComplete();
                }
            });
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
        }

        private void InvokeCloseComplete()
        {
            Action callback = _closeComplete;
            _closeComplete = null;
            callback?.Invoke();
        }
    }
}
