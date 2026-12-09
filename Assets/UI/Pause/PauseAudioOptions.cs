/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Controla e persiste os volumes da tela de opções.
 */
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace SenacJam.UI.Pause
{
    public sealed class PauseAudioOptions : MonoBehaviour
    {
        private const string Prefix = "SenacJam.Audio.";
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private string masterParameter = "MasterVolume";
        [SerializeField] private string musicParameter = "MusicVolume";
        [SerializeField] private string sfxParameter = "SfxVolume";
        [SerializeField] private string environmentParameter = "EnvironmentVolume";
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
            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(Prefix + channel, 1f));
            string key = channel;
            slider.onValueChanged.AddListener(value => SetVolume(key, value));
            SetVolume(channel, slider.value);
        }

        private void SetVolume(string channel, float value)
        {
            PlayerPrefs.SetFloat(Prefix + channel, value);
            PlayerPrefs.Save();
            if (channel == "MASTER") AudioListener.volume = value;
            string parameter = GetParameter(channel);
            if (mixer != null && !string.IsNullOrEmpty(parameter))
                mixer.SetFloat(parameter, LinearToDecibels(value));
        }

        private string GetParameter(string channel)
        {
            if (channel == "MASTER") return masterParameter;
            if (channel == "MUSIC") return musicParameter;
            if (channel == "SFX") return sfxParameter;
            return environmentParameter;
        }

        private static float LinearToDecibels(float value)
        {
            return value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
        }
    }
}
