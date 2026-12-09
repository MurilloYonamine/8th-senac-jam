/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Anima textos ambientais sem alterar materiais compartilhados.
 */
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace SenacJam.UI.EnvironmentalText
{
    public sealed class EnvironmentalTextAnimator : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float duration = 0.9f;
        [SerializeField, Min(0f)] private float verticalOffset = 0.08f;

        private TMP_Text[] _texts;
        private Transform _line;
        private Vector3[] _shownPositions;
        private Vector3 _lineScale;
        private Sequence _transition;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            Cache();
            HideImmediate();
        }

        private void OnDestroy()
        {
            _transition?.Kill();
        }

        public void Show()
        {
            Cache();
            _transition?.Kill();
            gameObject.SetActive(true);
            IsVisible = true;

            for (int i = 0; i < _texts.Length; i++)
            {
                TMP_Text text = _texts[i];
                if (text == null) continue;
                text.alpha = 0f;
                text.transform.localPosition = _shownPositions[i] + Vector3.down * verticalOffset;
            }

            if (_line != null)
            {
                _line.localScale = new Vector3(0f, _lineScale.y, _lineScale.z);
            }

            _transition = DOTween.Sequence().SetUpdate(true);
            if (_texts.Length > 0 && _texts[0] != null)
                _transition.Insert(0f, _texts[0].DOFade(1f, duration * 0.45f));
            if (_line != null)
                _transition.Insert(duration * 0.15f,
                    _line.DOScaleX(_lineScale.x, duration * 0.4f).SetEase(Ease.OutCubic));
            if (_texts.Length > 1 && _texts[1] != null)
                _transition.Insert(duration * 0.3f,
                    _texts[1].DOFade(1f, duration * 0.6f));

            for (int i = 0; i < _texts.Length; i++)
            {
                if (_texts[i] != null)
                    _transition.Join(_texts[i].transform.DOLocalMove(
                        _shownPositions[i], duration).SetEase(Ease.OutCubic));
            }
        }

        public void Hide(bool deactivate = false)
        {
            Cache();
            _transition?.Kill();
            IsVisible = false;
            Sequence sequence = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < _texts.Length; i++)
                if (_texts[i] != null)
                    sequence.Join(_texts[i].DOFade(0f, duration * 0.45f));
            if (_line != null)
                sequence.Join(_line.DOScaleX(0f, duration * 0.35f));
            sequence.OnComplete(() =>
            {
                if (deactivate)
                    gameObject.SetActive(false);
            });
            _transition = sequence;
        }

        public void SetPaused(bool paused)
        {
            if (_transition == null) return;
            if (paused) _transition.Pause();
            else _transition.Play();
        }

        public void HideImmediate()
        {
            Cache();
            _transition?.Kill();
            IsVisible = false;
            for (int i = 0; i < _texts.Length; i++)
                if (_texts[i] != null)
                {
                    _texts[i].alpha = 0f;
                    _texts[i].transform.localPosition = _shownPositions[i];
                }
            if (_line != null)
                _line.localScale = new Vector3(0f, _lineScale.y, _lineScale.z);
        }

        private void Cache()
        {
            if (_texts != null) return;
            _texts = GetComponentsInChildren<TMP_Text>(true);
            _shownPositions = new Vector3[_texts.Length];
            for (int i = 0; i < _texts.Length; i++)
                if (_texts[i] != null)
                    _shownPositions[i] = _texts[i].transform.localPosition;
            Transform line = transform.Find("DecorativeLine");
            _line = line != null ? line : transform.Find("Line");
            _lineScale = _line != null ? _line.localScale : Vector3.one;
        }
    }
}
