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
        private AudioClip _flick, _cut, _seal, _radiance, _rupture;
        private readonly List<BattleSoundCueEntry> _contactCues = new List<BattleSoundCueEntry>(4);
        private float _duckUntil;
        private float _lastContact = -1f;
        private float _lastAccent = -1f;
        private AudioClip _lastBody;
        private float _bedGain = 1f;
        private bool _isSfxMuted;
        private bool _isAmbientMuted;
        private bool _subscribedPrefs;

        public int PooledSourceCount => _sfxSources.Count;
        public bool IsBound => _combatManager != null;
        public bool IsSfxMuted => _isSfxMuted || AAOHPlayerPreferences.SfxMuted;
        public float SfxVolume => sfxVolume * AAOHPlayerPreferences.SfxVolume;
        public float EffectiveMusicVolume => AAOHPlayerPreferences.MusicMuted ? 0f : musicVolume * AAOHPlayerPreferences.MusicVolume;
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
                _flick = Resources.Load<AudioClip>("AAOH/Audio/CardFlick");
                _cut = Resources.Load<AudioClip>("AAOH/Audio/Cut");
                _seal = Resources.Load<AudioClip>("AAOH/Audio/Seal");
                _radiance = Resources.Load<AudioClip>("AAOH/Audio/Radiance");
                _rupture = Resources.Load<AudioClip>("AAOH/Audio/Rupture");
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
            if (IsSfxMuted) StopEffects();
        }

        private void Update()
        {
            float target = Time.unscaledTime < _duckUntil ? .64f : 1f;
            if (_bedGain == target) return;
            _bedGain = Mathf.MoveTowards(_bedGain, target, Time.unscaledDeltaTime * (target < 1 ? 9 : 1.1f));
            ApplyChannelVolumes();
        }

        private void ApplyChannelVolumes()
        {
            if (_ambientSource != null)
            {
                _ambientSource.volume = EffectiveAmbientVolume * _bedGain;
            }

            if (_musicSource != null)
            {
                _musicSource.volume = EffectiveMusicVolume * _bedGain;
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

        public void StopEffects()
        {
            foreach (var voice in _sfxSources)
                if (voice != null) voice.Stop();
            _duckUntil = 0f;
            _lastContact = _lastAccent = -1f;
            _lastBody = null;
        }

        public void PlayCast(SpellSO spell, bool miss)
        {
            if (spell == null) return;
            if (miss) PlayOneShot(defaultMissSfx, .42f);
            else if (spell.GuildAffinity == GuildType.Gambit)
                PlayOneShot(_flick, .62f, spell.SpellId == "SUFFOCATING_GAS" ? .81f : 1);
            else if (spell.GuildAffinity == GuildType.HolyTrinity)
                PlayOneShot(_seal, .54f, spell.SpellId == "DEATH_LIGHT" ? .76f : 1);
            else PlayOneShot(spell.CastSfx != null ? spell.CastSfx : defaultCastSfx, .46f);
        }

        // Reuse the authored contact transient, without the original multi-second
        // animation's loop beds. One-shots can decay across simultaneous real-time casts.
        public void PlayContact(SpellSO spell, BattleMoveAudioTableSO table, bool blocked, HitFx.HitResponse response)
        {
            if (spell == null || IsSfxMuted) return;
            _duckUntil = Time.unscaledTime + (response.Heavy ? .38f : .18f);
            if (blocked)
            {
                PlayOneShot(_seal, .52f, .83f);
                return;
            }
            AudioClip body = null;
            if (table != null)
            {
                table.CollectMatchingCues(spell.SpellId, BattleSoundVisualBeat.OverlayStart, _contactCues);
                foreach (var cue in _contactCues)
                    if (!cue.isLoop && cue.primaryClip != null) { body = cue.primaryClip; break; }
            }
            float pitch = response.Heavy ? .95f : 1;
            if (spell.GuildAffinity == GuildType.Gambit)
            {
                body = _cut;
                pitch = spell.SpellId == "STRUGGLE" ? .76f : spell.SpellId == "BLIND" ? 1.14f : .89f;
            }
            else if (spell.GuildAffinity == GuildType.HolyTrinity)
            {
                body = _radiance;
                pitch = spell.SpellId == "DEATH_LIGHT" ? .72f : spell.SpellId == "FLASHING_LIGHT" ? 1.15f : .94f;
            }
            if (body == null) body = spell.ImpactSfx != null ? spell.ImpactSfx : standardImpactSfx;
            // Don't stack identical transients in the same audio buffer.
            float spacing = Time.unscaledTime - _lastContact;
            if (body == _lastBody && spacing < .045f) return;
            float headroom = Mathf.Lerp(.52f, 1, spacing / .25f);
            _lastBody = body;
            _lastContact = Time.unscaledTime;
            PlayOneShot(body, headroom * Mathf.Min(.72f, .34f+.23f*response.Strength), pitch);
            if (response.Heavy) PlayOneShot(_rupture, .32f*headroom, .91f);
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
                _ambientSource.volume = EffectiveAmbientVolume * _bedGain;
                return;
            }

            _ambientSource.clip = ambientClip;
            _ambientSource.volume = EffectiveAmbientVolume * _bedGain;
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
            if (muted) StopEffects();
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
            _ambientSource.volume = EffectiveAmbientVolume * _bedGain;
            _ambientSource.outputAudioMixerGroup = ambientMixerGroup;

            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
                _musicSource.spatialBlend = 0f;
            }
            _musicSource.volume = EffectiveMusicVolume * _bedGain;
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
            recycled.Stop();
            return recycled;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            AAOHMainMenuMusicPlayer.StopForBattleStart();
            SetTerrainAmbience(evt.Terrain != null ? evt.Terrain.AmbientLoopSfx : null);

            if (_musicSource != null && combatMusicClip != null && !_musicSource.isPlaying)
            {
                _musicSource.clip = combatMusicClip;
                _musicSource.volume = EffectiveMusicVolume * _bedGain;
                _musicSource.Play();
            }

            PlayOneShot(battleStartClip, .62f);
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

        private bool LogOwnsAccents => ShouldSuppressLegacySpellSfx != null &&
            _combatManager?.PacingMode == CombatPacingMode.TurnBased;

        public void PlayAccent(bool heal)
        {
            if (Time.unscaledTime - _lastAccent < .11f) return;
            _lastAccent = Time.unscaledTime;
            if (heal) PlayOneShot(_seal != null ? _seal : defaultHealSfx, .37f, 1.07f);
            else PlayOneShot(defaultStatusSfx, .28f);
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (!LogOwnsAccents && evt.HealAmount > 0) PlayAccent(true);
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            if (!LogOwnsAccents) PlayAccent(false);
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
                PlayOneShot(tickClip, 0.37f, 1.04f);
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
                PlayOneShot(clearClip, 0.4f, 1.12f);
            }
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            AudioClip endClip = evt.Outcome == BattleOutcome.PlayerVictory ? victorySfx : defeatSfx;
            PlayOneShot(endClip, .68f, 1.0f);
        }
    }
}
