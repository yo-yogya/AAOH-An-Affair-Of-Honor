using System.Collections;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AAOH.Tests.PlayMode
{
    public sealed class AAOHBattleMoveAudioPlayModeTests
    {
        private bool _loadedScene;
        private CombatConfigSO _combatCfg;
        private SpellDatabaseSO _spellDb;
        private GuildSO _plasma;
        private GuildSO _magma;
        private GuildSO _aqua;
        private GuildSO _gambit;
        private CombatPathSO _balanced;
        private TerrainSO _nexus;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/_AAOH/Scenes/AAOH_Battle.unity", LoadSceneMode.Single);
            if (op == null)
            {
                Assert.Fail("Failed loading AAOH_Battle.unity for PlayMode audio verification.");
            }
            while (!op.isDone)
            {
                yield return null;
            }
            _loadedScene = true;

            _combatCfg = LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            _spellDb = LoadAsset<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            _plasma = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Plasma.asset");
            _magma = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
            _aqua = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset");
            _gambit = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Gambit.asset");
            _balanced = LoadAsset<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Balanced.asset");
            _nexus = LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_NullNexus.asset");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
            Assert.IsTrue(_loadedScene);
        }

        private MatchSetup MakeSetup(
            GuildSO pGuild,
            GuildSO oGuild,
            CombatantId? starter = CombatantId.Player,
            CombatPacingMode pacing = CombatPacingMode.TurnBased,
            int seed = 42)
        {
            return new MatchSetup(
                _combatCfg,
                _nexus,
                _spellDb,
                pGuild,
                _balanced,
                oGuild,
                _balanced,
                startingCombatant: starter,
                randomSeed: seed,
                pacingMode: pacing);
        }

        [UnityTest]
        public IEnumerator RealTimeHeavyHit_InvertsAtContactAndLeavesSimulationRunning()
        {
            var session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            var fx = Object.FindAnyObjectByType<BattleHitFxCoordinator>(FindObjectsInactive.Include);
            var arena = Object.FindAnyObjectByType<AAOH.AR.ArenaVisualController>(FindObjectsInactive.Include);
            var standIn = Object.FindAnyObjectByType<AAOH.AR.Targeting.SpriteOpponentStandInSource>(FindObjectsInactive.Include);
            var originalMode = fx.ConfiguredReduceFlashingMode;
            try
            {
                fx.SetReduceFlashingMode(ReduceFlashingMode.Off);
                session.StartMatchFromSetup(MakeSetup(_magma, _plasma, CombatantId.Player, CombatPacingMode.RealTime, 314));
                yield return null;
                var royal = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_ROYAL_INFERNO.asset");
                int contacts = 0;
                arena.OnDamageArrived += damage =>
                {
                    if (damage.SourceSpell == royal && damage.Defender == CombatantId.Opponent) contacts++;
                };
                Assert.IsTrue(session.SubmitPlayerSpellCast(royal));
                Assert.Zero(contacts);
                Assert.IsFalse(fx.IsPlaying);
                var mpb = new MaterialPropertyBlock();
                bool sawNegative = false;
                float contactAt = -1;
                float deadline = Time.realtimeSinceStartup + 5;
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    if (contacts == 0) continue;
                    float clock = session.CombatManager.State.RealTimeElapsedSeconds;
                    if (contactAt < 0) contactAt = clock;
                    standIn.SpriteRenderer.GetPropertyBlock(mpb);
                    sawNegative |= mpb.GetFloat("_GlitchNegative") > .5f;
                    if (!fx.IsPlaying) break;
                }
                Assert.AreEqual(1, contacts);
                Assert.IsTrue(sawNegative, "The live defender material should invert at contact.");
                Assert.IsFalse(fx.IsPlaying);
                Assert.Zero(mpb.GetFloat("_GlitchNegative"));
                Assert.Greater(session.CombatManager.State.RealTimeElapsedSeconds - contactAt, .45f,
                    "Real-time reactions must never pause combat.");
            }
            finally { fx.SetReduceFlashingMode(originalMode); }
        }

        [UnityTest]
        public IEnumerator CoveredMoves_PlayOnlyInsideAnimationPhase_SilenceExcludedMoves_AndCleanlyHandleAbortsAndMute()
        {
            BattleSessionController session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            BattleTurnSequenceDirector director = Object.FindAnyObjectByType<BattleTurnSequenceDirector>(FindObjectsInactive.Include);
            BattleMoveAudioDirector moveAudio = Object.FindAnyObjectByType<BattleMoveAudioDirector>(FindObjectsInactive.Include);
            AudioManager audioMgr = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);

            Assert.IsNotNull(session);
            Assert.IsNotNull(director);
            Assert.IsNotNull(moveAudio);
            Assert.IsNotNull(audioMgr);
            Assert.IsNotNull(moveAudio.AudioTable);

            // 1. Setup Menu must remain completely outside Animation Phase (0 triggers)
            yield return null;
            Assert.IsFalse(moveAudio.IsInAnimationPhase);
            Assert.AreEqual(0, moveAudio.TotalTriggersAccepted);
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount);

            // 2. Covered Plasma move in Turn-Based: silence during text box -> audio strictly inside Strike/Overlay -> clean cleanup
            session.StartMatchFromSetup(MakeSetup(_plasma, _magma, CombatantId.Player, CombatPacingMode.TurnBased, 42));
            yield return null;
            Assert.AreEqual(0, moveAudio.TotalTriggersAccepted, "Battle start UI transition must not play BattleFX audio.");

            SpellSO lightning = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_LIGHTNING.asset");
            Assert.IsTrue(session.SubmitPlayerSpellCast(lightning));

            // During "PLASMA used LIGHTNING!" typewriter text box (before HitFX Strike starts), ZERO BattleFX triggers allowed
            yield return null;
            yield return null;
            Assert.IsFalse(moveAudio.IsInAnimationPhase, "Text typing box must NOT enter Animation Phase.");
            Assert.AreEqual(0, moveAudio.TotalTriggersAccepted, "Zero BattleFX sound during 'used' text narration.");

            float deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline && !moveAudio.IsInAnimationPhase)
            {
                yield return null;
            }
            Assert.IsTrue(moveAudio.IsInAnimationPhase, "Covered Lightning move should enter Animation Phase when Strike starts.");
            Assert.Greater(moveAudio.TotalTriggersAccepted, 0, "StrikeStart cue should trigger immediately at Animation Phase start.");
            Assert.AreEqual("LIGHTNING", moveAudio.LastPlayedSpellId);

            // Mute toggle mid-animation immediately cuts active voices cleanly
            audioMgr.SetSfxMuted(true);
            yield return null;
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount, "Mute toggle must silence active BattleFX voices immediately.");
            audioMgr.SetSfxMuted(false);

            // Abort mid-animation (skip / failsafe) guarantees clean exit & zero lingering voices after short fade
            director.AbortAndCleanup(snapToLiveState: true);
            yield return null;
            Assert.IsFalse(moveAudio.IsInAnimationPhase, "Aborting mid-animation must immediately exit Animation Phase.");
            yield return new WaitForSecondsRealtime(0.10f);
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount, "No voices may linger after abort fade.");

            // 3. Excluded GAMBIT move NEVER triggers BattleMoveAudioDirector
            session.StartMatchFromSetup(MakeSetup(_gambit, _magma, CombatantId.Player, CombatPacingMode.TurnBased, 99));
            yield return null;

            int acceptedBeforeGambit = moveAudio.TotalTriggersAccepted;
            SpellSO blind = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_BLIND.asset");
            Assert.IsTrue(session.SubmitPlayerSpellCast(blind));
            deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline && director.IsSequencePlaying)
            {
                Assert.IsFalse(moveAudio.IsInAnimationPhase, "Excluded Gambit move must NEVER enter BattleMoveAudioDirector animation phase.");
                yield return null;
            }
            Assert.AreEqual(acceptedBeforeGambit, moveAudio.TotalTriggersAccepted, "Excluded Gambit move must emit 0 BattleMoveAudioDirector triggers.");

            // 4. Leaving scene to setup mid-animation during Aqua SURF cleans up everything
            session.StartMatchFromSetup(MakeSetup(_aqua, _plasma, CombatantId.Player, CombatPacingMode.TurnBased, 77));
            yield return null;

            SpellSO surf = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_SURF.asset");
            Assert.IsTrue(session.SubmitPlayerSpellCast(surf));
            deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline && !moveAudio.IsInAnimationPhase)
            {
                yield return null;
            }
            Assert.IsTrue(moveAudio.IsInAnimationPhase);

            session.ShowSetupScreen();
            yield return null;
            Assert.IsFalse(moveAudio.IsInAnimationPhase, "Leaving battle to setup mid-animation must immediately exit animation audio.");
            yield return new WaitForSecondsRealtime(0.10f);
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount, "No voices may linger after setup exit fade.");
            Assert.IsTrue(hud == null || !hud.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator OpponentProjectile_KnockoutExit_AndRealTimeRapidSpam_RespectPhaseGateAndVoiceCap()
        {
            BattleSessionController session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            BattleTurnSequenceDirector director = Object.FindAnyObjectByType<BattleTurnSequenceDirector>(FindObjectsInactive.Include);
            BattleMoveAudioDirector moveAudio = Object.FindAnyObjectByType<BattleMoveAudioDirector>(FindObjectsInactive.Include);
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);

            // 1. Rapid repeated Real-Time casts of ELECTRIC_BULLET cap voices at <= 8 and cut on setup exit
            session.StartMatchFromSetup(MakeSetup(_plasma, _magma, CombatantId.Player, CombatPacingMode.RealTime, 314));
            yield return null;

            SpellSO bullet = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_ELECTRIC_BULLET.asset");
            int triggersBefore = moveAudio.TotalTriggersAccepted;
            for (int i = 0; i < 6; i++)
            {
                session.CombatManager.TryExecuteAction(CombatantId.Player, bullet);
                yield return null;
            }
            Assert.Greater(moveAudio.TotalTriggersAccepted, triggersBefore, "Real-time covered spell should trigger projectile audio.");
            Assert.LessOrEqual(moveAudio.ActivePlayingVoiceCount, 8, "Voice pool must stay capped at <= 8 during rapid repeated casts.");

            session.ShowSetupScreen();
            yield return null;
            Assert.IsFalse(moveAudio.IsInAnimationPhase);
            yield return new WaitForSecondsRealtime(0.10f);
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount);

            // 2. Opponent Turn in Turn-Based: plays EnemyProjectile cue strictly during projectile flight and exits BEFORE HP drain / end
            session.StartMatchFromSetup(MakeSetup(_magma, _plasma, CombatantId.Opponent, CombatPacingMode.TurnBased, 271));
            yield return null;

            SpellSO oppBolt = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_VOLT_WAVE.asset");
            session.CombatManager.TryExecuteAction(CombatantId.Opponent, oppBolt);

            bool sawEnemyProjectileBeat = false;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && director.IsSequencePlaying)
            {
                if (moveAudio.IsInAnimationPhase && moveAudio.LastTriggeredBeat == BattleSoundVisualBeat.EnemyProjectile)
                {
                    sawEnemyProjectileBeat = true;
                }
                yield return null;
            }

            Assert.IsTrue(sawEnemyProjectileBeat, "Opponent covered attack should play EnemyProjectile cue during projectile flight.");
            Assert.IsFalse(moveAudio.IsInAnimationPhase, "Animation phase must exit cleanly after opponent throw.");
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount, "No lingering voice may persist after turn completes.");

            // 3. Knockout during covered Turn-Based attack exits Animation Phase before faint confirmation & result modal
            session.StartMatchFromSetup(MakeSetup(_magma, _aqua, CombatantId.Player, CombatPacingMode.TurnBased, 512));
            yield return null;
            session.CombatManager.State.Opponent.ApplyDamage(session.CombatManager.State.Opponent.CurrentHealth - 10, true, out _);

            SpellSO fireball = LoadAsset<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIREBALL.asset");
            Assert.IsTrue(session.SubmitPlayerSpellCast(fireball));

            bool enteredFx = false;
            deadline = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < deadline && director.IsSequencePlaying)
            {
                if (moveAudio.IsInAnimationPhase)
                {
                    enteredFx = true;
                }
                if (hud.BattleLogPanel != null && hud.BattleLogPanel.IsWaitingForInput)
                {
                    Assert.IsFalse(moveAudio.IsInAnimationPhase, "Animation audio phase MUST exit cleanly before faint confirm prompt.");
                    Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount, "No lingering audio allowed on faint confirm prompt.");
                    hud.BattleLogPanel.HandleConfirmOrTap();
                }
                yield return null;
            }

            Assert.IsTrue(enteredFx);
            Assert.IsFalse(moveAudio.IsInAnimationPhase);
            Assert.AreEqual(0, moveAudio.ActivePlayingVoiceCount);
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Asset missing at '{path}'.");
            return asset;
#else
            return null;
#endif
        }
    }
}
