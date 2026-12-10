using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace AAOH.Presentation
{
    /// <summary>
    /// Pooled event-driven audio controller subscribed to Phase 2 CombatManager events.
    /// Avoids PlayClipAtPoint allocations by reusing pre-warmed AudioSource components.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        [Header("Mixer Routing (Optional)")]
        [SerializeField] private AudioMixerGroup sfxMixerGroup = null;
        [SerializeField] private AudioMixerGroup ambientMixerGroup = null;
        [SerializeField] private AudioMixerGroup musicMixerGroup = null;

        [Header("Pool & Channels")]
        [Min(2)] [SerializeField] private int sfxPoolSize = 8;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.35f;

        [Header("Fallback Combat Clips")]
        [SerializeField] private AudioClip combatMusicClip = null;
        [SerializeField] private AudioClip battleStartClip = null;
        [SerializeField] private AudioClip defaultCastSfx = null;
        [SerializeField] private AudioClip defaultMissSfx = null;
        [SerializeField] private AudioClip standardImpactSfx = null;
        [SerializeField] private AudioClip criticalImpactSfx = null;
        [SerializeField] private AudioClip shieldBlockSfx = null;
        [SerializeField] private AudioClip defaultHealSfx = null;
        [SerializeField] private AudioClip defaultStatusSfx = null;
        [SerializeField] private AudioClip statusTickSfx = null;
        [SerializeField] private AudioClip statusClearSfx = null;
        [SerializeField] private AudioClip victorySfx = null;
        [SerializeField] private AudioClip defeatSfx = null;

        private readonly List<AudioSource> _sfxSources = new List<AudioSource>(8);
        private AudioSource _ambientSource;
        private AudioSource _musicSource;
        private CombatManager _combatManager;
        private int _nextPoolIndex;
        private bool _isSfxMuted;
        private bool _isAmbientMuted;
        private bool _subscribedPrefs;

        public int PooledSourceCount => _sfxSources.Count;
        public bool IsBound => _combatManager != null;
        public bool IsSfxMuted => _isSfxMuted || AAOHPlayerPreferences.SfxMuted;
        public float SfxVolume => sfxVolume * AAOHPlayerPreferences.SfxVolume;
        public float EffectiveMusicVolume => (_isAmbientMuted || AAOHPlayerPreferences.MusicMuted) ? 0f : musicVolume * AAOHPlayerPreferences.MusicVolume;
        public float EffectiveAmbientVolume => (_isAmbientMuted || AAOHPlayerPreferences.AmbientMuted) ? 0f : ambientVolume * AAOHPlayerPreferences.AmbientVolume;
        public System.Func<SpellSO, bool> ShouldSuppressLegacySpellSfx { get; set; }
        public bool SuppressNonMoveSfxForCoveredTurn { get; set; }
        public AudioMixerGroup SfxMixerGroup => sfxMixerGroup;
        public AudioMixerGroup AmbientMixerGroup => ambientMixerGroup;
        public AudioMixerGroup MusicMixerGroup => musicMixerGroup;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (!_subscribedPrefs)
            {
                AAOHPlayerPreferences.OnPreferencesChanged += HandlePreferencesChanged;
                _subscribedPrefs = true;
            }
            EnsureAudioChannels();
        }

        private void OnDestroy()
        {
            if (_subscribedPrefs)
            {
                AAOHPlayerPreferences.OnPreferencesChanged -= HandlePreferencesChanged;
                _subscribedPrefs = false;
            }
            UnbindCombatManager();
        }

        private void HandlePreferencesChanged()
        {
            ApplyChannelVolumes();
        }

        private void ApplyChannelVolumes()
        {
            if (_ambientSource != null)
            {
                _ambientSource.volume = EffectiveAmbientVolume;
            }

            if (_musicSource != null)
            {
                _musicSource.volume = EffectiveMusicVolume;
            }
        }

        public void BindCombatManager(CombatManager combatManager)
        {
            UnbindCombatManager();
            EnsureAudioChannels();

            _combatManager = combatManager;
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted += HandleBattleStarted;
            _combatManager.OnSpellCast += HandleSpellCast;
            _combatManager.OnDamageDealt += HandleDamageDealt;
            _combatManager.OnHealApplied += HandleHealApplied;
            _combatManager.OnStatusApplied += HandleStatusApplied;
            _combatManager.OnStatusTicked += HandleStatusTicked;
            _combatManager.OnStatusExpired += HandleStatusExpired;
            _combatManager.OnBattleEnded += HandleBattleEnded;
        }

        public void UnbindCombatManager()
        {
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted -= HandleBattleStarted;
            _combatManager.OnSpellCast -= HandleSpellCast;
            _combatManager.OnDamageDealt -= HandleDamageDealt;
            _combatManager.OnHealApplied -= HandleHealApplied;
            _combatManager.OnStatusApplied -= HandleStatusApplied;
            _combatManager.OnStatusTicked -= HandleStatusTicked;
            _combatManager.OnStatusExpired -= HandleStatusExpired;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
            _combatManager = null;
        }

        public void PlayOneShot(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null || IsSfxMuted)
            {
                return;
            }

            EnsureAudioChannels();
            AudioSource source = AcquireSfxSource();
            if (source == null)
            {
                return;
            }

            source.pitch = Mathf.Clamp(pitch, 0.5f, 1.5f);
            source.volume = SfxVolume * Mathf.Clamp01(volumeScale);
            source.PlayOneShot(clip);
        }

        public void SetTerrainAmbience(AudioClip ambientClip)
        {
            EnsureAudioChannels();
            if (_ambientSource == null)
            {
                return;
            }

            if (ambientClip == null)
            {
                _ambientSource.Stop();
                _ambientSource.clip = null;
                return;
            }

            if (_ambientSource.clip == ambientClip && _ambientSource.isPlaying)
            {
                _ambientSource.volume = EffectiveAmbientVolume;
                return;
            }

            _ambientSource.clip = ambientClip;
            _ambientSource.volume = EffectiveAmbientVolume;
            _ambientSource.Play();
        }

        public void StopCombatAudioForMenu()
        {
            if (_musicSource != null && _musicSource.isPlaying)
            {
                _musicSource.Stop();
            }
            if (_ambientSource != null && _ambientSource.isPlaying)
            {
                _ambientSource.Stop();
            }
            AAOHMainMenuMusicPlayer.ResumeIfStopped();
        }

        public void SetSfxMuted(bool muted)
        {
            _isSfxMuted = muted;
        }

        public void SetAmbientMuted(bool muted)
        {
            _isAmbientMuted = muted;
            ApplyChannelVolumes();
        }

        private void EnsureAudioChannels()
        {
            if (_sfxSources.Count < sfxPoolSize)
            {
                for (int i = _sfxSources.Count; i < sfxPoolSize; i++)
                {
                    var source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.loop = false;
                    source.spatialBlend = 0f;
                    source.outputAudioMixerGroup = sfxMixerGroup;
                    _sfxSources.Add(source);
                }
            }

            for (int i = 0; i < _sfxSources.Count; i++)
            {
                if (_sfxSources[i] != null && _sfxSources[i].outputAudioMixerGroup != sfxMixerGroup)
                {
                    _sfxSources[i].outputAudioMixerGroup = sfxMixerGroup;
                }
            }

            if (_ambientSource == null)
            {
                _ambientSource = gameObject.AddComponent<AudioSource>();
                _ambientSource.playOnAwake = false;
                _ambientSource.loop = true;
                _ambientSource.spatialBlend = 0f;
            }
            _ambientSource.volume = EffectiveAmbientVolume;
            _ambientSource.outputAudioMixerGroup = ambientMixerGroup;

            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
                _musicSource.spatialBlend = 0f;
            }
            _musicSource.volume = EffectiveMusicVolume;
            _musicSource.outputAudioMixerGroup = musicMixerGroup;
        }

        private AudioSource AcquireSfxSource()
        {
            for (int i = 0; i < _sfxSources.Count; i++)
            {
                int idx = (_nextPoolIndex + i) % _sfxSources.Count;
                if (!_sfxSources[idx].isPlaying)
                {
                    _nextPoolIndex = (idx + 1) % _sfxSources.Count;
                    return _sfxSources[idx];
                }
            }

            AudioSource recycled = _sfxSources[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _sfxSources.Count;
            return recycled;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            AAOHMainMenuMusicPlayer.StopForBattleStart();
            SetTerrainAmbience(evt.Terrain != null ? evt.Terrain.AmbientLoopSfx : null);

            if (_musicSource != null && combatMusicClip != null && !_musicSource.isPlaying)
            {
                _musicSource.clip = combatMusicClip;
                _musicSource.volume = EffectiveMusicVolume;
                _musicSource.Play();
            }

            PlayOneShot(battleStartClip);
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            if (ShouldSuppressLegacySpellSfx != null && ShouldSuppressLegacySpellSfx(evt.ResolvedSpell))
            {
                return;
            }

            if (evt.DidMiss)
            {
                PlayOneShot(defaultMissSfx, 0.9f, 1.0f);
                return;
            }

            AudioClip clip = (evt.ResolvedSpell != null && evt.ResolvedSpell.CastSfx != null)
                ? evt.ResolvedSpell.CastSfx
                : defaultCastSfx;
            float pitch = 0.96f + ((evt.RoundNumber % 5) * 0.02f);
            PlayOneShot(clip, 1.0f, pitch);
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            if (SuppressNonMoveSfxForCoveredTurn ||
                (ShouldSuppressLegacySpellSfx != null && ShouldSuppressLegacySpellSfx(evt.SourceSpell)))
            {
                return;
            }

            if (evt.DamageAmount <= 0)
            {
                if (evt.ShieldAbsorbed > 0)
                {
                    AudioClip shieldOnlyClip = shieldBlockSfx != null ? shieldBlockSfx : standardImpactSfx;
                    PlayOneShot(shieldOnlyClip, 0.85f, 0.95f);
                }
                return;
            }

            if (evt.ShieldAbsorbed > 0 && shieldBlockSfx != null)
            {
                PlayOneShot(shieldBlockSfx, 0.7f, 0.98f);
            }

            AudioClip clip = (evt.SourceSpell != null && evt.SourceSpell.ImpactSfx != null)
                ? evt.SourceSpell.ImpactSfx
                : (evt.IsCritical && criticalImpactSfx != null ? criticalImpactSfx : standardImpactSfx);

            PlayOneShot(clip, evt.IsCritical ? 1.0f : 0.85f, evt.IsCritical ? 1.06f : 1.0f);
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (SuppressNonMoveSfxForCoveredTurn)
            {
                return;
            }

            if (evt.HealAmount > 0)
            {
                PlayOneShot(defaultHealSfx, 0.85f, 1.0f);
            }
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            if (SuppressNonMoveSfxForCoveredTurn)
            {
                return;
            }

            PlayOneShot(defaultStatusSfx, 0.8f, 1.0f);
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            if (SuppressNonMoveSfxForCoveredTurn)
            {
                return;
            }

            if (evt.DamageDealt > 0 || evt.HealAmount > 0)
            {
                AudioClip tickClip = statusTickSfx != null ? statusTickSfx : defaultStatusSfx;
                PlayOneShot(tickClip, 0.7f, 1.04f);
            }
        }

        private void HandleStatusExpired(StatusExpiredEvent evt)
        {
            if (SuppressNonMoveSfxForCoveredTurn)
            {
                return;
            }

            if (evt.Reason == StatusRemovalReason.Cleansed ||
                evt.Reason == StatusRemovalReason.Dispelled ||
                evt.Reason == StatusRemovalReason.TriggeredClear)
            {
                AudioClip clearClip = statusClearSfx != null ? statusClearSfx : defaultStatusSfx;
                PlayOneShot(clearClip, 0.65f, 1.12f);
            }
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            AudioClip endClip = evt.Outcome == BattleOutcome.PlayerVictory ? victorySfx : defeatSfx;
            PlayOneShot(endClip, 1.0f, 1.0f);
        }
    }
}
