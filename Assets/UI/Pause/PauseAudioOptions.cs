/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Controla e persiste os volumes da tela de opções.
 */
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace SenacJam.UI.Pause
{
    public sealed class PauseAudioOptions : MonoBehaviour
    {
        private const string Prefix = "SenacJam.Audio.";

        [Header("Caminhos dos Buses no FMOD")]
        [SerializeField] private string masterBusPath = "bus:/";
        [SerializeField] private string musicBusPath = "bus:/Music";
        [SerializeField] private string sfxBusPath = "bus:/SFX";
        [SerializeField] private string environmentBusPath = "bus:/Environment";

        [Header("Sliders da UI")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider environmentSlider;

        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            Bind(masterSlider, "MASTER");
            Bind(musicSlider, "MUSIC");
            Bind(sfxSlider, "SFX");
            Bind(environmentSlider, "ENVIRONMENT");
        }

        private void Bind(Slider slider, string channel)
        {
            if (slider == null) return;

            slider.minValue = 0f;
            slider.maxValue = 1f;
            float defaultValue = channel == "MUSIC" || channel == "ENVIRONMENT"
                ? 0.8f
                : 1f;
            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(Prefix + channel, defaultValue));

            string key = channel;
            slider.onValueChanged.AddListener(value => SetVolume(key, value));
            SetVolume(channel, slider.value);
        }

        private void SetVolume(string channel, float value)
        {
            PlayerPrefs.SetFloat(Prefix + channel, value);
            PlayerPrefs.Save();

            string busPath = GetBusPath(channel);
            if (string.IsNullOrWhiteSpace(busPath))
                return;

            Bus bus = RuntimeManager.GetBus(busPath);
            if (bus.isValid())
                bus.setVolume(Mathf.Clamp01(value));
        }

        private string GetBusPath(string channel)
        {
            if (channel == "MASTER") return masterBusPath;
            if (channel == "MUSIC") return musicBusPath;
            if (channel == "SFX") return sfxBusPath;
            return environmentBusPath;
        }
    }
}
