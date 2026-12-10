using DG.Tweening;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.ServiceLocator;
using UnityEngine;

namespace SenacJam.Gameplay.Robots
{
    /// <summary>Silently blanks robot lights in standby and fades them on wake-up.</summary>
    public sealed class RobotStandbyVisual : MonoBehaviour
    {
        [SerializeField] private Renderer[] eyeRenderers;
        [SerializeField] private Light[] eyeLights;
        [SerializeField, Min(0.05f)] private float wakeDuration = 0.8f;

        private MaterialPropertyBlock _properties;
        private readonly System.Collections.Generic.List<Color> _emissionColors =
            new System.Collections.Generic.List<Color>();
        private float[] _lightIntensities = System.Array.Empty<float>();
        private IEventBus _eventBus;
        private Tween _wakeTween;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            if (eyeRenderers == null) eyeRenderers = System.Array.Empty<Renderer>();
            _emissionColors.Clear();
            foreach (Renderer renderer in eyeRenderers)
            {
                Material material = renderer != null ? renderer.sharedMaterial : null;
                _emissionColors.Add(material != null && material.HasProperty("_EmissionColor")
                    ? material.GetColor("_EmissionColor") : Color.black);
            }
            _lightIntensities = new float[eyeLights != null ? eyeLights.Length : 0];
            for (int i = 0; i < _lightIntensities.Length; i++)
                _lightIntensities[i] = eyeLights[i] != null ? eyeLights[i].intensity : 0f;
        }

        private void OnEnable()
        {
            if (ServiceLocator.TryGet(out _eventBus))
                _eventBus.Subscribe<GameStateChangedEvent>(OnStateChanged);
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out IGameStateService state))
                ApplyState(state.CurrentState, false);
        }

        private void OnDisable()
        {
            if (_eventBus != null)
                _eventBus.Unsubscribe<GameStateChangedEvent>(OnStateChanged);
            _eventBus = null;
            _wakeTween?.Kill();
        }

        private void OnStateChanged(GameStateChangedEvent changed)
        {
            ApplyState(changed.NewState, changed.NewState == GameState.WakingUp);
        }

        private void ApplyState(GameState state, bool animateWake)
        {
            if (state == GameState.Loading || state == GameState.Standby)
            {
                _wakeTween?.Kill();
                SetVisual(0f);
                return;
            }

            if (state == GameState.WakingUp && animateWake)
            {
                SetVisual(0f);
                float value = 0f;
                _wakeTween?.Kill();
                _wakeTween = DOTween.To(() => value, current =>
                {
                    value = current;
                    SetVisual(value);
                }, 1f, wakeDuration).SetEase(Ease.OutCubic).SetUpdate(true);
                return;
            }

            if (state == GameState.Playing || state == GameState.Paused)
            {
                SetVisual(1f);
                return;
            }
        }

        private void SetVisual(float intensity)
        {
            intensity = Mathf.Clamp01(intensity);
            for (int i = 0; i < eyeRenderers.Length; i++)
            {
                Renderer renderer = eyeRenderers[i];
                if (renderer == null || renderer.sharedMaterial == null ||
                    !renderer.sharedMaterial.HasProperty("_EmissionColor"))
                    continue;
                _properties.Clear();
                _properties.SetColor("_EmissionColor", _emissionColors[i] * intensity);
                renderer.SetPropertyBlock(_properties);
            }
            for (int i = 0; i < _lightIntensities.Length; i++)
                if (eyeLights[i] != null)
                    eyeLights[i].intensity = _lightIntensities[i] * intensity;
        }
    }
}
