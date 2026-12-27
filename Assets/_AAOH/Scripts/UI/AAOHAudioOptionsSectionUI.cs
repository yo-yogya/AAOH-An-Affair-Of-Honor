using AAOH.Data;
using AAOH.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Reusable Sound Settings section embedded inside Settings/Options modals
    /// (Setup Arena & Match Settings, Battle Settings) syncing live via AAOHPlayerPreferences.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHAudioOptionsSectionUI : MonoBehaviour
    {
        [Header("Audio Channel Controls")]
        [SerializeField] private Slider musicSlider = null;
        [SerializeField] private TMP_Text musicValueText = null;
        [SerializeField] private Button musicMuteButton = null;
        [SerializeField] private TMP_Text musicMuteButtonText = null;

        [SerializeField] private Slider sfxSlider = null;
        [SerializeField] private TMP_Text sfxValueText = null;
        [SerializeField] private Button sfxMuteButton = null;
        [SerializeField] private TMP_Text sfxMuteButtonText = null;

        [SerializeField] private Slider ambientSlider = null;
        [SerializeField] private TMP_Text ambientValueText = null;
        [SerializeField] private Button ambientMuteButton = null;
        [SerializeField] private TMP_Text ambientMuteButtonText = null;

        [SerializeField] private Button resetAudioButton = null;

        private bool _updatingUi;
        private bool _bound;
        private float _lastPreviewSfxTime = -10f;

        private void OnEnable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged += RefreshFromPreferences;
            BindControls();
            RefreshFromPreferences();
        }

        private void OnDisable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged -= RefreshFromPreferences;
            UnbindControls();
        }

        private void BindControls()
        {
            if (_bound)
            {
                return;
            }
            _bound = true;

            if (musicSlider != null) musicSlider.onValueChanged.AddListener(HandleMusicSliderChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(HandleSfxSliderChanged);
            if (ambientSlider != null) ambientSlider.onValueChanged.AddListener(HandleAmbientSliderChanged);
            if (musicMuteButton != null) musicMuteButton.onClick.AddListener(ToggleMusicMute);
            if (sfxMuteButton != null) sfxMuteButton.onClick.AddListener(ToggleSfxMute);
            if (ambientMuteButton != null) ambientMuteButton.onClick.AddListener(ToggleAmbientMute);
            if (resetAudioButton != null) resetAudioButton.onClick.AddListener(HandleResetAudioClicked);
        }

        private void UnbindControls()
        {
            if (!_bound)
            {
                return;
            }
            _bound = false;

            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(HandleMusicSliderChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(HandleSfxSliderChanged);
            if (ambientSlider != null) ambientSlider.onValueChanged.RemoveListener(HandleAmbientSliderChanged);
            if (musicMuteButton != null) musicMuteButton.onClick.RemoveListener(ToggleMusicMute);
            if (sfxMuteButton != null) sfxMuteButton.onClick.RemoveListener(ToggleSfxMute);
            if (ambientMuteButton != null) ambientMuteButton.onClick.RemoveListener(ToggleAmbientMute);
            if (resetAudioButton != null) resetAudioButton.onClick.RemoveListener(HandleResetAudioClicked);
        }

        private void HandleMusicSliderChanged(float value)
        {
            if (_updatingUi) return;
            AAOHPlayerPreferences.MusicVolume = value;
        }

        private void HandleSfxSliderChanged(float value)
        {
            if (_updatingUi) return;
            AAOHPlayerPreferences.SfxVolume = value;
            if (Time.unscaledTime - _lastPreviewSfxTime > 0.18f)
            {
                _lastPreviewSfxTime = Time.unscaledTime;
                AAOHMenuSfxController sfx = FindAnyObjectByType<AAOHMenuSfxController>(FindObjectsInactive.Include);
                if (sfx != null)
                {
                    sfx.Play(MenuSfxKind.Select);
                }
            }
        }

        private void HandleAmbientSliderChanged(float value)
        {
            if (_updatingUi) return;
            AAOHPlayerPreferences.AmbientVolume = value;
        }

        private static void ToggleMusicMute() => AAOHPlayerPreferences.MusicMuted = !AAOHPlayerPreferences.MusicMuted;
        private static void ToggleSfxMute() => AAOHPlayerPreferences.SfxMuted = !AAOHPlayerPreferences.SfxMuted;
        private static void ToggleAmbientMute() => AAOHPlayerPreferences.AmbientMuted = !AAOHPlayerPreferences.AmbientMuted;

        private static void HandleResetAudioClicked()
        {
            AAOHPlayerPreferences.MusicVolume = 1.0f;
            AAOHPlayerPreferences.SfxVolume = 1.0f;
            AAOHPlayerPreferences.AmbientVolume = 1.0f;
            AAOHPlayerPreferences.MusicMuted = false;
            AAOHPlayerPreferences.SfxMuted = false;
            AAOHPlayerPreferences.AmbientMuted = false;
        }

        public void RefreshFromPreferences()
        {
            _updatingUi = true;
            try
            {
                ApplyChannelRow(musicSlider, musicValueText, musicMuteButton, musicMuteButtonText,
                    AAOHPlayerPreferences.MusicVolume, AAOHPlayerPreferences.MusicMuted);
                ApplyChannelRow(sfxSlider, sfxValueText, sfxMuteButton, sfxMuteButtonText,
                    AAOHPlayerPreferences.SfxVolume, AAOHPlayerPreferences.SfxMuted);
                ApplyChannelRow(ambientSlider, ambientValueText, ambientMuteButton, ambientMuteButtonText,
                    AAOHPlayerPreferences.AmbientVolume, AAOHPlayerPreferences.AmbientMuted);
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private static void ApplyChannelRow(
            Slider slider,
            TMP_Text valueText,
            Button muteButton,
            TMP_Text muteText,
            float volume,
            bool muted)
        {
            if (slider != null)
            {
                slider.SetValueWithoutNotify(volume);
            }

            if (valueText != null)
            {
                valueText.text = muted ? "MUTED" : $"{Mathf.RoundToInt(volume * 100f)}%";
            }

            if (muteText != null)
            {
                muteText.text = muted ? "MUTED" : "MUTE";
                muteText.color = muted ? new Color(1.0f, 0.72f, 0.72f, 1f) : new Color(0.95f, 0.85f, 0.62f, 1f);
            }

            if (muteButton != null && muteButton.targetGraphic is Image bg)
            {
                bg.color = muted
                    ? new Color(0.75f, 0.30f, 0.30f, 1f)
                    : Color.white;
            }
        }
    }
}
