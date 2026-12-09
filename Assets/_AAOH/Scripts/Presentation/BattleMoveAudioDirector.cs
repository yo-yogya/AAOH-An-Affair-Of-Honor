using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace AAOH.Presentation
{
    /// <summary>
    /// Phase-gated battle audio director for Plasma, Magma, and Aqua moves.
    /// Guarantees voices only play between EnterAnimationPhase and ExitAnimationPhase,
    /// tracks every loop/one-shot inside an 8-voice pool, enforces fade-outs before HP drain
    /// or early exits, and keeps excluded guilds 100% untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleMoveAudioDirector : MonoBehaviour
    {
        private sealed class ActiveVoice
        {
            public AudioSource Source;
            public bool IsLoop;
            public BattleSoundStopRule StopRule;
            public float TargetVolume;
            public float FadeInDuration;
            public float FadeOutDuration;
            public float Elapsed;
            public float MaxLifetime;
            public bool FadingOut;
            public float FadeOutStartVolume;
            public float FadeOutElapsed;
            public float FadeOutTotal;
            public float StartOrder;
            public string OwnerSpellId;
        }

        private sealed class PendingLayer
        {
            public AudioClip Clip;
            public BattleSoundCueEntry Entry;
            public CombatantId Attacker;
            public float DelayRemaining;
            public string OwnerSpellId;
        }

        [Header("Configuration & Audio Routing")]
        [SerializeField] private BattleMoveAudioTableSO audioTable = null;
        [SerializeField] private AudioManager audioManager = null;
        [Range(4, 8)] [SerializeField] private int fallbackMaxVoices = 8;

        private readonly List<ActiveVoice> _voices = new List<ActiveVoice>(8);
        private readonly List<PendingLayer> _pendingLayers = new List<PendingLayer>(8);
        private readonly List<BattleSoundCueEntry> _cueBuffer = new List<BattleSoundCueEntry>(8);
        private readonly HashSet<string> _warnedMissingClips = new HashSet<string>(StringComparer.Ordinal);
        private readonly System.Random _rng = new System.Random(1337);

        private bool _inAnimationPhase;
        private string _activeSpellId = string.Empty;
        private float _animationBudgetRemaining;
        private float _playCounter;
        private bool _pausedByTimeScale;

        public bool IsInAnimationPhase => _inAnimationPhase;
        public BattleMoveAudioTableSO AudioTable => audioTable;
        public int TotalTriggersAccepted { get; private set; }
        public int TotalTriggersBlockedOutsidePhase { get; private set; }
        public string LastPlayedSpellId { get; private set; } = string.Empty;
        public BattleSoundVisualBeat? LastTriggeredBeat { get; private set; }

        public int ActivePlayingVoiceCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _voices.Count; i++)
                {
                    if (_voices[i].Source != null && _voices[i].Source.isPlaying)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private void Awake()
        {
            EnsurePool();
            PreloadAllClips();
        }

        private void OnDisable()
        {
            AbortAllImmediate();
        }

        private void OnDestroy()
        {
            AbortAllImmediate();
        }

        public void SetReferences(BattleMoveAudioTableSO table, AudioManager mgr)
        {
            if (table != null)
            {
                audioTable = table;
            }
            if (mgr != null)
            {
                audioManager = mgr;
            }
            EnsurePool();
            PreloadAllClips();
        }

        public bool IsSpellCovered(SpellSO spell)
        {
            return audioTable != null && audioTable.IsSpellCovered(spell);
        }

        public void PreloadAllClips()
        {
            if (audioTable == null || audioTable.Cues == null)
            {
                return;
            }

            IReadOnlyList<BattleSoundCueEntry> cues = audioTable.Cues;
            for (int i = 0; i < cues.Count; i++)
            {
                PreloadSingleClip(cues[i].primaryClip, cues[i].spellId, cues[i].visualBeat);
                if (cues[i].layerClip != null)
                {
                    PreloadSingleClip(cues[i].layerClip, cues[i].spellId, cues[i].visualBeat);
                }
            }
        }

        public void EnterAnimationPhase(SpellSO spell, CombatantId attacker, float maxBudgetSeconds = 10f)
        {
            if (!IsSpellCovered(spell))
            {
                ExitAnimationPhase(0.05f);
                return;
            }

            ExitAnimationPhase(0.05f);
            _inAnimationPhase = true;
            _activeSpellId = spell.SpellId;
            _animationBudgetRemaining = Mathf.Max(0.20f, maxBudgetSeconds);
        }

        public void ExitAnimationPhase(float fadeOutSeconds = 0.08f)
        {
            _inAnimationPhase = false;
            _activeSpellId = string.Empty;
            _animationBudgetRemaining = 0f;
            _pendingLayers.Clear();

            float fade = Mathf.Max(0.01f, fadeOutSeconds);
            for (int i = 0; i < _voices.Count; i++)
            {
                ActiveVoice v = _voices[i];
                if (v.Source != null && v.Source.isPlaying)
                {
                    BeginVoiceFadeOut(v, fade);
                }
            }
        }

        public void AbortAllImmediate()
        {
            _inAnimationPhase = false;
            _activeSpellId = string.Empty;
            _animationBudgetRemaining = 0f;
            _pendingLayers.Clear();
            _pausedByTimeScale = false;

            for (int i = 0; i < _voices.Count; i++)
            {
                ActiveVoice v = _voices[i];
                if (v.Source != null)
                {
                    v.Source.Stop();
                    v.Source.clip = null;
                    v.Source.loop = false;
                    v.Source.volume = 0f;
                }
                v.FadingOut = false;
                v.IsLoop = false;
            }
        }

        public void TriggerVisualBeat(BattleSoundVisualBeat beat, SpellSO spell, CombatantId attacker)
        {
            if (!_inAnimationPhase || spell == null || audioTable == null)
            {
                TotalTriggersBlockedOutsidePhase++;
                return;
            }

            if (!string.Equals(_activeSpellId, spell.SpellId, StringComparison.OrdinalIgnoreCase))
            {
                TotalTriggersBlockedOutsidePhase++;
                return;
            }

            if (!audioTable.IsSpellIdCovered(spell.SpellId))
            {
                return;
            }

            // Stop active voices marked with beat-triggered termination rules
            if (beat == BattleSoundVisualBeat.OverlayStart)
            {
                FadeVoicesWithStopRule(BattleSoundStopRule.OnOverlayStart, 0.08f);
            }
            else if (beat == BattleSoundVisualBeat.OverlayWave2)
            {
                FadeVoicesWithStopRule(BattleSoundStopRule.OnOverlayWave2, 0.14f);
            }

            if (IsMuted() || Time.timeScale <= 0.001f)
            {
                return;
            }

            audioTable.CollectMatchingCues(spell.SpellId, beat, _cueBuffer);
            for (int i = 0; i < _cueBuffer.Count; i++)
            {
                BattleSoundCueEntry entry = _cueBuffer[i];
                if (entry.primaryClip != null)
                {
                    StartVoice(entry.primaryClip, entry, attacker, 1f);
                }
                else
                {
                    LogMissingClipOnce(entry.spellId, entry.visualBeat, "primaryClip");
                }

                if (entry.layerClip != null)
                {
                    float layerScale = entry.layerGainScale > 0f ? entry.layerGainScale : 1f;
                    if (entry.layerDelaySeconds <= 0.005f)
                    {
                        StartVoice(entry.layerClip, entry, attacker, layerScale);
                    }
                    else
                    {
                        _pendingLayers.Add(new PendingLayer
                        {
                            Clip = entry.layerClip,
                            Entry = entry,
                            Attacker = attacker,
                            DelayRemaining = entry.layerDelaySeconds,
                            OwnerSpellId = spell.SpellId
                        });
                    }
                }
            }
        }

        private void Update()
        {
            if (IsMuted())
            {
                AbortAllImmediate();
                return;
            }

            float ts = Time.timeScale;
            if (ts <= 0.001f)
            {
                if (!_pausedByTimeScale)
                {
                    _pausedByTimeScale = true;
                    for (int i = 0; i < _voices.Count; i++)
                    {
                        if (_voices[i].Source != null && _voices[i].Source.isPlaying)
                        {
                            _voices[i].Source.Pause();
                        }
                    }
                }
                return;
            }

            if (_pausedByTimeScale)
            {
                _pausedByTimeScale = false;
                for (int i = 0; i < _voices.Count; i++)
                {
                    if (_voices[i].Source != null)
                    {
                        _voices[i].Source.UnPause();
                    }
                }
            }

            float unscaledDt = Mathf.Min(Mathf.Max(0f, Time.unscaledDeltaTime), 0.05f);
            float dt = unscaledDt * ts;

            if (_inAnimationPhase)
            {
                _animationBudgetRemaining -= dt;
                if (_animationBudgetRemaining <= 0f)
                {
                    ExitAnimationPhase(0.08f);
                }
            }

            // Dispatch delayed layer clips only while still inside the active animation phase
            for (int i = _pendingLayers.Count - 1; i >= 0; i--)
            {
                PendingLayer pl = _pendingLayers[i];
                if (!_inAnimationPhase || !string.Equals(_activeSpellId, pl.OwnerSpellId, StringComparison.OrdinalIgnoreCase))
                {
                    _pendingLayers.RemoveAt(i);
                    continue;
                }

                pl.DelayRemaining -= dt;
                if (pl.DelayRemaining <= 0f)
                {
                    _pendingLayers.RemoveAt(i);
                    float scale = pl.Entry.layerGainScale > 0f ? pl.Entry.layerGainScale : 1f;
                    StartVoice(pl.Clip, pl.Entry, pl.Attacker, scale);
                }
            }

            // Envelope & lifecycle updates per voice (smooth fade-in, max duration cutoff, fade-out)
            float pitchTimeScale = Mathf.Clamp(ts, 0.5f, 3f);
            for (int i = 0; i < _voices.Count; i++)
            {
                ActiveVoice v = _voices[i];
                if (v.Source == null || !v.Source.isPlaying)
                {
                    continue;
                }

                v.Elapsed += dt;

                if (v.FadingOut)
                {
                    v.FadeOutElapsed += unscaledDt;
                    float frac = Mathf.Clamp01(v.FadeOutElapsed / Mathf.Max(0.005f, v.FadeOutTotal));
                    v.Source.volume = Mathf.Lerp(v.FadeOutStartVolume, 0f, frac);
                    if (frac >= 1f)
                    {
                        v.Source.Stop();
                        v.Source.clip = null;
                        v.Source.loop = false;
                        v.FadingOut = false;
                        v.IsLoop = false;
                    }
                    continue;
                }

                if (v.MaxLifetime > 0f && v.Elapsed >= v.MaxLifetime)
                {
                    BeginVoiceFadeOut(v, Mathf.Max(0.03f, v.FadeOutDuration));
                    continue;
                }

                if (!v.IsLoop && v.Source.clip != null)
                {
                    float clipRemaining = (v.Source.clip.length / Mathf.Max(0.1f, Mathf.Abs(v.Source.pitch))) - v.Elapsed;
                    if (v.FadeOutDuration > 0.01f && clipRemaining <= v.FadeOutDuration)
                    {
                        BeginVoiceFadeOut(v, Mathf.Max(0.02f, clipRemaining));
                        continue;
                    }
                }

                if (v.FadeInDuration > 0.005f && v.Elapsed < v.FadeInDuration)
                {
                    float inFrac = Mathf.Clamp01(v.Elapsed / v.FadeInDuration);
                    v.Source.volume = v.TargetVolume * inFrac;
                }
                else
                {
                    v.Source.volume = v.TargetVolume;
                }
            }
        }

        private void StartVoice(AudioClip clip, in BattleSoundCueEntry entry, CombatantId attacker, float extraGainScale)
        {
            if (clip == null)
            {
                return;
            }

            EnsurePool();
            ActiveVoice voice = AcquireVoice();
            if (voice == null || voice.Source == null)
            {
                return;
            }

            AudioMixerGroup mixerGroup = audioManager != null ? audioManager.SfxMixerGroup : null;
            float baseMaster = audioTable != null ? audioTable.MasterGain : 0.92f;
            float sfxScalar = audioManager != null ? audioManager.SfxVolume : 0.85f;
            float targetVol = Mathf.Clamp01(entry.gain * extraGainScale * baseMaster * sfxScalar);

            float pMin = Mathf.Min(entry.pitchMin > 0f ? entry.pitchMin : 1f, entry.pitchMax > 0f ? entry.pitchMax : 1f);
            float pMax = Mathf.Max(entry.pitchMin > 0f ? entry.pitchMin : 1f, entry.pitchMax > 0f ? entry.pitchMax : 1f);
            float basePitch = pMin + ((float)_rng.NextDouble() * (pMax - pMin));
            float pitch = Mathf.Clamp(basePitch * Mathf.Clamp(Time.timeScale, 0.5f, 3f), 0.45f, 2.0f);

            float pan = entry.stereoPan;
            if (attacker == CombatantId.Opponent)
            {
                pan = -pan * 0.5f;
            }

            voice.IsLoop = entry.isLoop;
            voice.StopRule = entry.stopRule;
            voice.TargetVolume = targetVol;
            voice.FadeInDuration = Mathf.Max(0f, entry.fadeInSeconds);
            voice.FadeOutDuration = Mathf.Max(0.02f, entry.fadeOutSeconds);
            voice.Elapsed = 0f;
            voice.MaxLifetime = entry.maxDurationSeconds > 0f ? entry.maxDurationSeconds : (entry.isLoop ? Mathf.Max(1f, _animationBudgetRemaining - 0.1f) : 0f);
            voice.FadingOut = false;
            voice.FadeOutElapsed = 0f;
            voice.StartOrder = ++_playCounter;
            voice.OwnerSpellId = entry.spellId;

            AudioSource src = voice.Source;
            src.Stop();
            src.outputAudioMixerGroup = mixerGroup;
            src.clip = clip;
            src.loop = entry.isLoop;
            src.pitch = pitch;
            src.panStereo = Mathf.Clamp(pan, -0.6f, 0.6f);
            src.volume = voice.FadeInDuration > 0.005f ? 0f : targetVol;
            src.Play();
            TotalTriggersAccepted++;
            LastPlayedSpellId = entry.spellId;
            LastTriggeredBeat = entry.visualBeat;
        }

        private void FadeVoicesWithStopRule(BattleSoundStopRule rule, float fadeSeconds)
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                ActiveVoice v = _voices[i];
                if (v.Source != null && v.Source.isPlaying && v.StopRule == rule)
                {
                    BeginVoiceFadeOut(v, fadeSeconds);
                }
            }
        }

        private static void BeginVoiceFadeOut(ActiveVoice v, float fadeSeconds)
        {
            if (v.FadingOut)
            {
                v.FadeOutTotal = Mathf.Min(v.FadeOutTotal, Mathf.Max(0.01f, fadeSeconds));
                return;
            }

            v.FadingOut = true;
            v.FadeOutStartVolume = v.Source != null ? v.Source.volume : 0f;
            v.FadeOutElapsed = 0f;
            v.FadeOutTotal = Mathf.Max(0.01f, fadeSeconds);
        }

        private void EnsurePool()
        {
            int cap = audioTable != null ? audioTable.MaxSimultaneousVoices : fallbackMaxVoices;
            cap = Mathf.Clamp(cap, 4, 8);

            while (_voices.Count < cap)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.priority = 96;
                src.outputAudioMixerGroup = audioManager != null ? audioManager.SfxMixerGroup : null;
                _voices.Add(new ActiveVoice { Source = src });
            }
        }

        private ActiveVoice AcquireVoice()
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Source != null && !_voices[i].Source.isPlaying)
                {
                    return _voices[i];
                }
            }

            // Drop the oldest non-loop voice first, otherwise oldest voice overall (never stack infinitely)
            ActiveVoice oldestOneShot = null;
            ActiveVoice oldestAny = null;
            for (int i = 0; i < _voices.Count; i++)
            {
                ActiveVoice v = _voices[i];
                if (oldestAny == null || v.StartOrder < oldestAny.StartOrder)
                {
                    oldestAny = v;
                }
                if (!v.IsLoop && (oldestOneShot == null || v.StartOrder < oldestOneShot.StartOrder))
                {
                    oldestOneShot = v;
                }
            }

            return oldestOneShot ?? oldestAny;
        }

        private void PreloadSingleClip(AudioClip clip, string spellId, BattleSoundVisualBeat beat)
        {
            if (clip == null)
            {
                LogMissingClipOnce(spellId, beat, "AudioClip");
                return;
            }

            if (clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }
        }

        private void LogMissingClipOnce(string spellId, BattleSoundVisualBeat beat, string slotName)
        {
            string key = $"{spellId}:{beat}:{slotName}";
            if (_warnedMissingClips.Add(key))
            {
                Debug.LogWarning($"[BattleMoveAudioDirector] Missing AudioClip for '{spellId}' beat '{beat}' ({slotName}); continuing silently for that cue.");
            }
        }

        private bool IsMuted()
        {
            return audioManager != null && audioManager.IsSfxMuted;
        }
    }
}
