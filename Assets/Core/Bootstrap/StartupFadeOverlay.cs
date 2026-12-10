/*
 * Autor: Murillo Gomes Yonamine
 * Descrição: Mantém a tela preta durante o carregamento inicial e revela a cena ao concluir.
 */
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace SenacJam.Core.Bootstrap
{
    public sealed class StartupFadeOverlay : MonoBehaviour
    {
        public static StartupFadeOverlay Instance { get; private set; }

        [SerializeField, Min(0f)] private float fadeDuration = 6f;

        private CanvasGroup _canvasGroup;
        private Image _image;
        private Tween _fade;
        private bool _fadeStarted;

        public static StartupFadeOverlay Create()
        {
            if (Instance != null)
                return Instance;

            GameObject root = new GameObject(nameof(StartupFadeOverlay));
            StartupFadeOverlay overlay = root.AddComponent<StartupFadeOverlay>();
            overlay.Build();
            DontDestroyOnLoad(root);
            return overlay;
        }

        public void FadeOut()
        {
            if (_fadeStarted)
                return;

            Build();
            _fadeStarted = true;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = false;
            _fade = _canvasGroup.DOFade(0f, fadeDuration)
                .SetUpdate(true)
                .SetEase(Ease.InOutSine)
                .OnComplete(() =>
                {
                    _canvasGroup.blocksRaycasts = false;
                    _image.raycastTarget = false;
                    Destroy(gameObject);
                });
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            _fade?.Kill();
            if (Instance == this)
                Instance = null;
        }

        private void Build()
        {
            if (_canvasGroup != null)
                return;

            Canvas canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;

            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            _canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 1f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = true;

            _image = gameObject.GetComponent<Image>();
            if (_image == null)
                _image = gameObject.AddComponent<Image>();
            _image.color = Color.black;
            _image.raycastTarget = true;

            RectTransform rect = transform as RectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
