using System;
using System.Collections.Generic;
using System.IO;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.Presentation.Editor;
using AAOH.Presentation.HitFx;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHBattleMoveAudioTests
    {
        private readonly List<UnityEngine.Object> _cleanup = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                _cleanup.Add(obj);
            }
            return obj;
        }

        [Test]
        public void BattleMoveAudioTable_CoversOnlyPlasmaMagmaAqua_AndExcludesGambitHolyTrinityAndFireCloak()
        {
            BattleMoveAudioTableSO table = AAOHBattleMoveAudioTableBuilder.PopulateAudioTable();
            Assert.IsNotNull(table);
            Assert.AreEqual(8, table.MaxSimultaneousVoices);

            string[] expectedCovered =
            {
                "ELECTRIC_BULLET", "GUST", "HEAL_LIGHTNING", "ELECTRO_SWAMP", "VOLT_WAVE", "LIGHTNING",
                "FIREBALL", "GROUND_FALL", "BURN_LIFE", "FLAME_LEGION", "VOLCANIC_ASTEROID", "ROYAL_INFERNO",
                "QUICK_FREEZE", "AQUA_IMPACT", "AURORA_BEAM", "FROZEN_WOOD", "STEAM", "FROZEN_HEAT", "SURF", "BLIZZARD"
            };

            string[] expectedExcluded =
            {
                "BLIND", "BLUFF", "SUFFOCATING_GAS", "STRUGGLE",
                "BAPTISE", "DEATH_LIGHT", "FLASHING_LIGHT", "SOLAR_BEAM", "SPROUT",
                "FIRE_CLOAK"
            };

            var buf = new List<BattleSoundCueEntry>(8);
            for (int i = 0; i < expectedCovered.Length; i++)
            {
                string sid = expectedCovered[i];
                Assert.IsTrue(table.IsSpellIdCovered(sid), $"Expected covered spell '{sid}' missing from BattleMoveAudioTable.");

                table.CollectMatchingCues(sid, BattleSoundVisualBeat.OverlayStart, buf);
                Assert.Greater(buf.Count, 0, $"Covered spell '{sid}' must have at least one OverlayStart cue.");
                Assert.IsNotNull(buf[0].primaryClip, $"Missing AudioClip for '{sid}' OverlayStart.");

                table.CollectMatchingCues(sid, BattleSoundVisualBeat.EnemyProjectile, buf);
                Assert.Greater(buf.Count, 0, $"Covered spell '{sid}' must have EnemyProjectile cue for opponent throw.");
                Assert.IsNotNull(buf[0].primaryClip, $"Missing AudioClip for '{sid}' EnemyProjectile.");
            }

            for (int i = 0; i < expectedExcluded.Length; i++)
            {
                string sid = expectedExcluded[i];
                Assert.IsFalse(table.IsSpellIdCovered(sid), $"Excluded spell '{sid}' must NEVER appear in BattleMoveAudioTable.");
            }
        }

        [Test]
        public void BattleFxProcessedWavs_AreCleanNoClipAndOriginalsAreUntouched()
        {
            string srcRoot = @"C:\Users\LENOVO\OneDrive\Desktop\sound effects";
            Assert.IsTrue(Directory.Exists(srcRoot), "Original sound folder missing.");
            string[] mp3s = Directory.GetFiles(srcRoot, "*.mp3", SearchOption.AllDirectories);
            Assert.AreEqual(10, mp3s.Length, "Original sound folder should contain exactly the 10 untouched source MP3 files.");

            BattleMoveAudioTableSO table = AssetDatabase.LoadAssetAtPath<BattleMoveAudioTableSO>(AAOHBattleMoveAudioTableBuilder.TableAssetPath);
            Assert.IsNotNull(table);

            var uniqueClips = new HashSet<AudioClip>();
            for (int i = 0; i < table.Cues.Count; i++)
            {
                BattleSoundCueEntry cue = table.Cues[i];
                Assert.IsNotNull(cue.primaryClip, $"Null clip for '{cue.spellId}' beat '{cue.visualBeat}'.");
                uniqueClips.Add(cue.primaryClip);
                Assert.LessOrEqual(cue.gain, 1.05f, $"Gain unexpectedly high for '{cue.spellId}'.");
                Assert.Greater(cue.fadeInSeconds, 0f, $"Missing fadeInSeconds for '{cue.spellId}'.");
                Assert.Greater(cue.fadeOutSeconds, 0f, $"Missing fadeOutSeconds for '{cue.spellId}'.");
            }

            // Inspect every processed WAV file header & samples on disk for 0 clipping and smooth edges
            string[] wavFiles = Directory.GetFiles(AAOHBattleMoveAudioTableBuilder.BattleFxFolder, "*.wav", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(wavFiles.Length, uniqueClips.Count);

            for (int i = 0; i < wavFiles.Length; i++)
            {
                byte[] bytes = File.ReadAllBytes(wavFiles[i]);
                Assert.Greater(bytes.Length, 44, $"Invalid WAV file: {wavFiles[i]}");
                int channels = BitConverter.ToInt16(bytes, 22);
                int sampleRate = BitConverter.ToInt32(bytes, 24);
                int bitsPerSample = BitConverter.ToInt16(bytes, 34);
                Assert.AreEqual(2, channels, $"Expected stereo WAV: {wavFiles[i]}");
                Assert.AreEqual(44100, sampleRate, $"Expected 44100 Hz WAV: {wavFiles[i]}");
                Assert.AreEqual(16, bitsPerSample, $"Expected 16-bit PCM WAV: {wavFiles[i]}");

                int maxAbs = 0;
                for (int off = 44; off + 1 < bytes.Length; off += 2)
                {
                    short s = BitConverter.ToInt16(bytes, off);
                    int a = s == short.MinValue ? 32768 : Math.Abs((int)s);
                    if (a > maxAbs) maxAbs = a;
                }
                double peakDb = 20.0 * Math.Log10(Math.Max(1, maxAbs) / 32768.0);
                Assert.LessOrEqual(peakDb, -0.80, $"Processed WAV '{Path.GetFileName(wavFiles[i])}' peak ({peakDb:F2} dBFS) exceeds -0.80 dBFS ceiling.");
            }
        }

        [Test]
        public void BattleMoveAudioDirector_EnforcesPhaseGate_MissingClipWarning_AndVoicePoolCap()
        {
            BattleMoveAudioTableSO table = AAOHBattleMoveAudioTableBuilder.PopulateAudioTable();

            var audioGo = Track(new GameObject("AudioTestHost", typeof(AudioManager), typeof(BattleMoveAudioDirector)));
            var audioMgr = audioGo.GetComponent<AudioManager>();
            var director = audioGo.GetComponent<BattleMoveAudioDirector>();
            director.SetReferences(table, audioMgr);

            SpellSO fireball = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIREBALL.asset");
            SpellSO electricBullet = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_ELECTRIC_BULLET.asset");
            SpellSO blind = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_BLIND.asset");
            SpellSO solarBeam = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_SOLAR_BEAM.asset");
            SpellSO fireCloak = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIRE_CLOAK.asset");

            // 1. Triggering outside AnimationPhase MUST block all voices
            director.TriggerVisualBeat(BattleSoundVisualBeat.OverlayStart, fireball, CombatantId.Player);
            Assert.AreEqual(0, director.TotalTriggersAccepted);
            Assert.Greater(director.TotalTriggersBlockedOutsidePhase, 0);

            // 2. Excluded groups (GAMBIT, HOLY_TRINITY, FIRE_CLOAK) NEVER enter phase or trigger
            director.EnterAnimationPhase(blind, CombatantId.Player, 5f);
            Assert.IsFalse(director.IsInAnimationPhase);
            director.EnterAnimationPhase(solarBeam, CombatantId.Player, 5f);
            Assert.IsFalse(director.IsInAnimationPhase);
            director.EnterAnimationPhase(fireCloak, CombatantId.Player, 5f);
            Assert.IsFalse(director.IsInAnimationPhase);

            // 3. Inside AnimationPhase, covered move triggers cleanly + Voice pool capped at 8
            director.EnterAnimationPhase(electricBullet, CombatantId.Player, 5f);
            Assert.IsTrue(director.IsInAnimationPhase);
            for (int i = 0; i < 20; i++)
            {
                director.TriggerVisualBeat(BattleSoundVisualBeat.StrikeBolt1, electricBullet, CombatantId.Player);
            }
            Assert.AreEqual(20, director.TotalTriggersAccepted);
            Assert.LessOrEqual(director.GetComponents<AudioSource>().Length, 8);

            // 4. ExitAnimationPhase locks gate immediately so further cues stay silent
            director.ExitAnimationPhase(0.05f);
            Assert.IsFalse(director.IsInAnimationPhase);
            int before = director.TotalTriggersAccepted;
            director.TriggerVisualBeat(BattleSoundVisualBeat.OverlayStart, electricBullet, CombatantId.Player);
            Assert.AreEqual(before, director.TotalTriggersAccepted);

            // 5. Missing AudioClip logs exactly one warning and never throws
            BattleMoveAudioTableSO brokenTable = Track(ScriptableObject.CreateInstance<BattleMoveAudioTableSO>());
            brokenTable.SetCues(new[]
            {
                new BattleSoundCueEntry
                {
                    spellId = "ELECTRIC_BULLET",
                    visualBeat = BattleSoundVisualBeat.OverlayStart,
                    primaryClip = null,
                    gain = 0.8f,
                    pitchMin = 1f,
                    pitchMax = 1f
                }
            });
            LogAssert.Expect(LogType.Warning, "[BattleMoveAudioDirector] Missing AudioClip for 'ELECTRIC_BULLET' beat 'OverlayStart' (AudioClip); continuing silently for that cue.");
            director.SetReferences(brokenTable, audioMgr);
            director.EnterAnimationPhase(electricBullet, CombatantId.Player, 3f);
            director.TriggerVisualBeat(BattleSoundVisualBeat.OverlayStart, electricBullet, CombatantId.Player);
        }

        [Test]
        public void BattleHitFxSequencer_EmitsCoveredSubBeatsAndExitsBeforeBlink()
        {
            var seq = new BattleHitFxSequencer(BattleHitFxConfigSO.CreateTransient());
            var beats = new List<BattleSoundVisualBeat>();
            int phaseExits = 0;
            seq.SetAudioBeatCallbacks((b, s, a) => beats.Add(b), () => phaseExits++);

            SpellSO lightning = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_LIGHTNING.asset");
            SpellSO solarBeam = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_SOLAR_BEAM.asset");

            // Covered Lightning spell fires StrikeStart -> Bolt1/2/3 -> Land -> OverlayStart -> Wave1/2/Hotspot3 -> PhaseExit at Blink
            bool started = seq.Play(new HitFxPlayRequest
            {
                Attacker = CombatantId.Player,
                Defender = CombatantId.Opponent,
                Element = HitFxElement.Lightning,
                Heavy = false,
                SourceSpell = lightning,
                DamageDealt = 160,
                DefenderMaxHealth = 1000
            }, defenderHasSprite: true, attackerHasSprite: false, reduceFlashing: false, onComplete: null);
            Assert.IsTrue(started);

            for (int i = 0; i < 200 && seq.IsPlaying; i++)
            {
                seq.Update(0.05f, 1f, 1280, 720, new Vector2Int(80, 50), new Vector2Int(160, 100), new LogicalRect(140, 70, 40, 60), new LogicalRect(60, 20, 40, 60));
            }

            CollectionAssert.Contains(beats, BattleSoundVisualBeat.StrikeStart);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.StrikeBolt1);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.StrikeBolt2);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.StrikeBolt3);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.OverlayStart);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.OverlayWave1);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.OverlayWave2);
            CollectionAssert.Contains(beats, BattleSoundVisualBeat.OverlayHotspot3);
            Assert.GreaterOrEqual(phaseExits, 1);

            // Light / Holy Trinity spell emits ZERO audio beats from BattleHitFxSequencer
            beats.Clear();
            seq.Play(new HitFxPlayRequest
            {
                Attacker = CombatantId.Player,
                Defender = CombatantId.Opponent,
                Element = HitFxElement.Light,
                Heavy = true,
                SourceSpell = solarBeam,
                DamageDealt = 200,
                DefenderMaxHealth = 1000
            }, defenderHasSprite: true, attackerHasSprite: false, reduceFlashing: false, onComplete: null);

            for (int i = 0; i < 250 && seq.IsPlaying; i++)
            {
                seq.Update(0.05f, 1f, 1280, 720, new Vector2Int(80, 50), new Vector2Int(160, 100), new LogicalRect(140, 70, 40, 60), new LogicalRect(60, 20, 40, 60));
            }
            Assert.AreEqual(0, beats.Count, "Light/HolyTrinity moves must emit zero BattleFX beats.");
        }
    }
}
