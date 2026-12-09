using System;
using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    public enum BattleSoundVisualBeat
    {
        StrikeStart = 0,
        StrikeMid = 1,
        StrikeBolt1 = 2,
        StrikeBolt2 = 3,
        StrikeBolt3 = 4,
        StrikeLand = 5,
        OverlayStart = 6,
        OverlayWave1 = 7,
        OverlayWave2 = 8,
        OverlayHotspot3 = 9,
        EnemyProjectile = 10,
        RealTimeCast = 11
    }

    public enum BattleSoundStopRule
    {
        None = 0,
        OnOverlayStart = 1,
        OnOverlayWave2 = 2,
        OnExitAnimationPhase = 3,
        MaxDuration = 4
    }

    [Serializable]
    public struct BattleSoundCueEntry
    {
        public string spellId;
        public BattleSoundVisualBeat visualBeat;
        public AudioClip primaryClip;
        public AudioClip layerClip;
        [Min(0f)] public float layerDelaySeconds;
        [Range(0f, 1.5f)] public float layerGainScale;
        public bool isLoop;
        public BattleSoundStopRule stopRule;
        [Min(0f)] public float maxDurationSeconds;
        [Range(0f, 1.25f)] public float gain;
        [Range(0.5f, 1.5f)] public float pitchMin;
        [Range(0.5f, 1.5f)] public float pitchMax;
        [Range(0f, 0.5f)] public float fadeInSeconds;
        [Range(0f, 0.8f)] public float fadeOutSeconds;
        [Range(-0.6f, 0.6f)] public float stereoPan;
        public string notes;
    }

    /// <summary>
    /// Data-driven sound cue table for covered Plasma, Magma, and Aqua battle moves.
    /// Every other group's moves have no entries here and stay silent in this system.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleMoveAudioTable", menuName = "AAOH/Audio/Battle Move Audio Table", order = 7)]
    public sealed class BattleMoveAudioTableSO : ScriptableObject
    {
        [Header("Global Mix Controls")]
        [Range(0f, 1.2f)] [SerializeField] private float masterGain = 0.92f;
        [Range(4, 8)] [SerializeField] private int maxSimultaneousVoices = 8;

        [Header("Per-Move Visual Beat Cues (Plasma, Magma & Aqua Only)")]
        [SerializeField] private List<BattleSoundCueEntry> cues = new List<BattleSoundCueEntry>(128);

        private Dictionary<string, List<BattleSoundCueEntry>> _bySpell;

        public float MasterGain => masterGain;
        public int MaxSimultaneousVoices => Mathf.Clamp(maxSimultaneousVoices, 4, 8);
        public IReadOnlyList<BattleSoundCueEntry> Cues => cues;

        private void OnEnable()
        {
            _bySpell = null;
        }

        public void SetCues(IEnumerable<BattleSoundCueEntry> entries)
        {
            cues.Clear();
            if (entries != null)
            {
                cues.AddRange(entries);
            }
            RebuildLookup();
        }

        public bool IsSpellCovered(SpellSO spell)
        {
            return spell != null && IsSpellIdCovered(spell.SpellId);
        }

        public bool IsSpellIdCovered(string spellId)
        {
            if (string.IsNullOrEmpty(spellId))
            {
                return false;
            }

            EnsureLookup();
            return _bySpell.ContainsKey(spellId);
        }

        public void CollectMatchingCues(string spellId, BattleSoundVisualBeat beat, List<BattleSoundCueEntry> buffer)
        {
            if (buffer == null)
            {
                return;
            }

            buffer.Clear();
            if (string.IsNullOrEmpty(spellId))
            {
                return;
            }

            EnsureLookup();
            if (!_bySpell.TryGetValue(spellId, out List<BattleSoundCueEntry> list))
            {
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].visualBeat == beat)
                {
                    buffer.Add(list[i]);
                }
            }
        }

        public void RebuildLookup()
        {
            _bySpell = new Dictionary<string, List<BattleSoundCueEntry>>(StringComparer.OrdinalIgnoreCase);
            if (cues == null)
            {
                return;
            }

            for (int i = 0; i < cues.Count; i++)
            {
                BattleSoundCueEntry entry = cues[i];
                if (string.IsNullOrEmpty(entry.spellId))
                {
                    continue;
                }

                if (!_bySpell.TryGetValue(entry.spellId, out List<BattleSoundCueEntry> list))
                {
                    list = new List<BattleSoundCueEntry>(6);
                    _bySpell[entry.spellId] = list;
                }
                list.Add(entry);
            }
        }

        private void EnsureLookup()
        {
            if (_bySpell == null)
            {
                RebuildLookup();
            }
        }
    }
}
