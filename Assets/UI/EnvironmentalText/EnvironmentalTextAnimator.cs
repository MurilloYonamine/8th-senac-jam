/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Anima textos ambientais sem alterar materiais compartilhados.
 */
using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace SenacJam.UI.EnvironmentalText
{
    public sealed class EnvironmentalTextAnimator : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float duration = 0.9f;
        [SerializeField, Min(0f)] private float verticalOffset = 0.08f;
        [SerializeField] private TMP_Text[] animatedTexts = Array.Empty<TMP_Text>();
        [SerializeField] private Transform decorativeLine;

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

        private void OnEnable()
        {
            // Garante que o texto não apareça no primeiro frame antes da
            // OpeningSequenceController ativar a apresentação.
            HideImmediate();
        }

        private void Start()
        {
            // Também cobre instâncias da cena com overrides de prefab.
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
                text.enabled = true;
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
                for (int i = 0; i < _texts.Length; i++)
                    if (_texts[i] != null)
                        _texts[i].enabled = false;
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
                    _texts[i].enabled = false;
                }
            if (_line != null)
                _line.localScale = new Vector3(0f, _lineScale.y, _lineScale.z);
        }

        private void Cache()
        {
            if (_texts != null && _texts.Length > 0) return;
            if (animatedTexts == null || animatedTexts.Length == 0)
            {
                Transform lineTransform = decorativeLine != null
                    ? decorativeLine
                    : transform.Find("DecorativeLine") ?? transform.Find("Line");
                List<TMP_Text> discovered = new List<TMP_Text>();
                TMP_Text[] children = GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < children.Length; i++)
                    if (children[i] != null &&
                        (lineTransform == null ||
                         !children[i].transform.IsChildOf(lineTransform)))
                        discovered.Add(children[i]);
                _texts = discovered.ToArray();
            }
            else
            {
                _texts = animatedTexts;
            }

            if (_texts.Length == 0)
            {
                _texts = GetComponentsInChildren<TMP_Text>(true);
            }

            _shownPositions = new Vector3[_texts.Length];
            for (int i = 0; i < _texts.Length; i++)
                if (_texts[i] != null)
                    _shownPositions[i] = _texts[i].transform.localPosition;
            Transform line = decorativeLine != null
                ? decorativeLine
                : transform.Find("DecorativeLine") ?? transform.Find("Line");
            _line = line;
            _lineScale = _line != null ? _line.localScale : Vector3.one;
        }
    }
}
