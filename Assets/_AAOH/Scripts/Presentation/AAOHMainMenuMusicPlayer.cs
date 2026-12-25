using AAOH.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace AAOH.Presentation
{
    /// <summary>
    /// Keeps the Main Menu music theme playing seamlessly across AAOH_MainMenu -> Singleplayer / Multiplayer
    /// setup and lobby screens until combat actually begins (when AudioManager invokes StopForBattleStart).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHMainMenuMusicPlayer : MonoBehaviour
    {
        private static AAOHMainMenuMusicPlayer _instance;

        private AudioSource _source;
        private AudioClip _menuClip;
        private AudioMixerGroup _musicGroup;
        private float _baseVolume = 0.56f;
        private bool _stoppedForBattle;
        private float _fade;

        public static AAOHMainMenuMusicPlayer Instance => _instance;
        public AudioSource MusicSource => _source;
        public bool IsPlayingMenuMusic => _source != null && _source.isPlaying && _source.clip == _menuClip;

        public static AAOHMainMenuMusicPlayer EnsurePlaying(AudioClip clip, AudioMixerGroup musicGroup, float baseVolume)
        {
            if (clip == null) return _instance;

            if (_instance == null)
            {
                var go = new GameObject("AAOH_MenuMusicPlayer");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<AAOHMainMenuMusicPlayer>();
            }

            _instance.PlayInternal(clip, musicGroup, baseVolume);
            return _instance;
        }

        public static void StopForBattleStart()
        {
            if (_instance == null) return;
            _instance._stoppedForBattle = true;
            if (_instance._source != null && _instance._source.isPlaying)
            {
                _instance._source.Stop();
            }
        }

        public static void ResumeIfStopped()
        {
            if (_instance == null) return;
            _instance._stoppedForBattle = false;
            if (_instance._menuClip != null)
            {
                _instance.PlayInternal(_instance._menuClip, _instance._musicGroup, _instance._baseVolume);
            }
        }

        public static void ShutdownImmediate()
        {
            if (_instance != null)
            {
                if (_instance._source != null) _instance._source.Stop();
                GameObject go = _instance.gameObject;
                _instance = null;
                Destroy(go);
            }
        }

        private void OnEnable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged += SyncVolume;
        }

        private void OnDisable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged -= SyncVolume;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void PlayInternal(AudioClip clip, AudioMixerGroup musicGroup, float baseVolume)
        {
            _menuClip = clip;
            if (musicGroup != null) _musicGroup = musicGroup;
            _baseVolume = Mathf.Clamp01(baseVolume);
            _stoppedForBattle = false;

            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.loop = true;
                _source.spatialBlend = 0f;
            }

            if (_musicGroup != null)
            {
                _source.outputAudioMixerGroup = _musicGroup;
            }

            SyncVolume();

            if (!_stoppedForBattle && (_source.clip != _menuClip || !_source.isPlaying))
            {
                _fade = 0;
                SyncVolume();
                _source.clip = _menuClip;
                _source.Play();
            }
        }

        private void Update()
        {
            if (_source == null || !_source.isPlaying || _fade >= 1) return;
            _fade = Mathf.Min(1, _fade + Time.unscaledDeltaTime / .48f);
            SyncVolume();
        }

        private void SyncVolume()
        {
            if (_source == null) return;
            _source.volume = AAOHPlayerPreferences.MusicMuted
                ? 0f
                : _baseVolume * AAOHPlayerPreferences.MusicVolume * Mathf.SmoothStep(0, 1, _fade);
        }
    }
}
