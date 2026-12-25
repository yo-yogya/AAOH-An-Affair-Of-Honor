using System;
using System.Collections.Generic;
using System.Reflection;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation.HitFx;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHBattleHitFxTests
    {
        private const string DataRoot = "Assets/_AAOH/DataAssets";
        private readonly List<UnityEngine.Object> _cleanup = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _cleanup.Count; i++)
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
            _cleanup.Add(obj);
            return obj;
        }

        private static T LoadAsset<T>(string relativePath) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>($"{DataRoot}/{relativePath}");
            Assert.IsNotNull(asset, $"Missing required asset at {DataRoot}/{relativePath}");
            return asset;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private sealed class FixedRandom : IRandomProvider
        {
            private readonly float _nextFloat;
            private readonly int _nextInt;

            public FixedRandom(float nextFloat, int nextInt = 0)
            {
                _nextFloat = nextFloat;
                _nextInt = nextInt;
            }

            public float NextFloat01() => _nextFloat;
            public int NextInt(int minInclusive, int maxExclusive) => _nextInt;
        }

        [Test]
        public void BattleHitFxConfig_DefaultAssetAndValues_MatchSpec()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<BattleHitFxConfigSO>("Assets/_AAOH/DataAssets/Config/BattleHitFxConfig.asset");
            Assert.IsNotNull(cfg, "BattleHitFxConfig.asset should exist at Assets/_AAOH/DataAssets/Config/BattleHitFxConfig.asset");

            Assert.AreEqual(2000, cfg.NormalStrikeMs);
            Assert.AreEqual(2000, cfg.NormalOverlayMs);
            Assert.AreEqual(2000, cfg.LightningStrikeMs);
            Assert.AreEqual(3000, cfg.LightningOverlayMs);
            Assert.AreEqual(3000, cfg.FireStrikeMs);
            Assert.AreEqual(3000, cfg.FireOverlayMs);
            Assert.AreEqual(3000, cfg.WaterStrikeMs);
            Assert.AreEqual(3000, cfg.WaterOverlayMs);
            Assert.AreEqual(3000, cfg.LightStrikeMs);
            Assert.AreEqual(3000, cfg.LightOverlayMs);
            Assert.AreEqual(4000, cfg.HeavyOverlayMs);
            Assert.AreEqual(2000, cfg.BlinkTotalMs);

            Assert.AreEqual(15, cfg.FxTickHz);
            Assert.AreEqual(150, cfg.MaxParticles);
            Assert.AreEqual(50, cfg.MaxDtMs);
            Assert.AreEqual(160, cfg.LogicalShortAxisPx);
            Assert.AreEqual(DamageClass.SuperHeavy, cfg.HeavyDamageClassThreshold);
            Assert.AreEqual(200, cfg.HeavyPowerMin);
            Assert.AreEqual(0.30f, cfg.FallbackDamagePctOfMaxHp, 0.001f);
            Assert.IsFalse(cfg.ApplyToPlayerAsDefender, "Opponent -> Player hits should not play Wizard/HUD HitFX by default.");
        }

        [TestCase(HitFxElement.Normal, false, 2.0f, 2.0f, 2.0f)]
        [TestCase(HitFxElement.Lightning, false, 2.0f, 3.0f, 2.0f)]
        [TestCase(HitFxElement.Fire, false, 3.0f, 3.0f, 2.0f)]
        [TestCase(HitFxElement.Water, false, 3.0f, 3.0f, 2.0f)]
        [TestCase(HitFxElement.Light, false, 3.0f, 3.0f, 2.0f)]
        [TestCase(HitFxElement.Normal, true, 2.0f, 4.0f, 2.0f)]
        [TestCase(HitFxElement.Lightning, true, 2.0f, 4.0f, 2.0f)]
        [TestCase(HitFxElement.Fire, true, 3.0f, 4.0f, 2.0f)]
        [TestCase(HitFxElement.Water, true, 3.0f, 4.0f, 2.0f)]
        [TestCase(HitFxElement.Light, true, 3.0f, 4.0f, 2.0f)]
        public void Sequencer_SequentialStageDurations_MatchSpecWithinTolerance(
            HitFxElement element,
            bool heavy,
            float expectedStrikeSec,
            float expectedOverlaySec,
            float expectedBlinkSec)
        {
            BattleHitFxConfigSO cfg = Track(BattleHitFxConfigSO.CreateTransient());
            var sequencer = new BattleHitFxSequencer(cfg);
            try
            {
                var visitedStages = new List<HitFxStage>();
                var stageElapsed = new Dictionary<HitFxStage, float>
                {
                    { HitFxStage.Strike, 0f },
                    { HitFxStage.Overlay, 0f },
                    { HitFxStage.Blink, 0f }
                };

                bool completed = false;
                var req = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Player,
                    Defender = CombatantId.Opponent,
                    Element = element,
                    Heavy = heavy,
                    DamageDealt = heavy ? 320 : 120,
                    DefenderMaxHealth = 1000
                };

                bool accepted = sequencer.Play(req, defenderHasSprite: true, attackerHasSprite: false, reduceFlashing: false, () => completed = true);
                Assert.IsTrue(accepted);
                Assert.IsTrue(sequencer.IsPlaying);
                Assert.AreEqual(HitFxStage.Strike, sequencer.CurrentStage);

                const float stepDt = 0.02f;
                int maxSteps = 1000;
                int peakParticles = 0;

                for (int step = 0; step < maxSteps && !completed; step++)
                {
                    HitFxStage activeBefore = sequencer.CurrentStage;
                    if (visitedStages.Count == 0 || visitedStages[visitedStages.Count - 1] != activeBefore)
                    {
                        visitedStages.Add(activeBefore);
                    }

                    sequencer.Update(
                        stepDt,
                        1f,
                        1080,
                        1920,
                        new Vector2Int(160, 45),
                        new Vector2Int(160, 145),
                        new LogicalRect(120, 95, 80, 100),
                        new LogicalRect(80, 20, 160, 50));

                    if (stageElapsed.ContainsKey(activeBefore))
                    {
                        stageElapsed[activeBefore] += stepDt;
                    }
                    peakParticles = Mathf.Max(peakParticles, sequencer.ParticlePool.ActiveCount);
                }

                Assert.IsTrue(completed, "HitFX sequence failed to complete cleanly.");
                Assert.IsFalse(sequencer.IsPlaying);
                Assert.AreEqual(HitFxStage.None, sequencer.CurrentStage);
                Assert.LessOrEqual(peakParticles, cfg.MaxParticles, "Particle pool exceeded cap.");

                CollectionAssert.AreEqual(
                    new[] { HitFxStage.Strike, HitFxStage.Overlay, HitFxStage.Blink },
                    visitedStages,
                    "Stages must advance strictly sequentially without overlap or skipping.");

                Assert.AreEqual(expectedStrikeSec, stageElapsed[HitFxStage.Strike], 0.05f, "Strike stage duration out of +-100ms tolerance.");
                Assert.AreEqual(expectedOverlaySec, stageElapsed[HitFxStage.Overlay], 0.05f, "Overlay stage duration out of +-100ms tolerance.");
                Assert.AreEqual(expectedBlinkSec, stageElapsed[HitFxStage.Blink], 0.05f, "Blink stage duration out of +-100ms tolerance.");
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
            }
        }

        [Test]
        public void HitResponse_UsesActualHealthLossAndCappedElementBias()
        {
            Assert.IsFalse(new HitResponse(0, true, true, 1.25f, 1.2f).Heavy);
            Assert.IsFalse(new HitResponse(.05f, true, false, 1, 1).Heavy);
            Assert.IsTrue(new HitResponse(.09f, true, false, 1, 1).Heavy);
            Assert.IsTrue(new HitResponse(.13f, false, true, 1, 1).Heavy);
            Assert.IsFalse(new HitResponse(.15f, false, false, .8f, .85f).Heavy);
            Assert.IsTrue(new HitResponse(.15f, false, false, 1.25f, 1.2f).Heavy);
            Assert.IsTrue(new HitResponse(.20f, false, false, .8f, .85f).Heavy);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeavyContact_OneNegativeAndDampedShakeRespectReducedFlashing(bool quiet)
        {
            var fx = new BattleHitFxSequencer(Track(BattleHitFxConfigSO.CreateTransient()));
            try
            {
                var request = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Player, Defender = CombatantId.Opponent,
                    Element = HitFxElement.Lightning, DamageDealt = 230, DefenderMaxHealth = 1000,
                    Heavy = true, ContactDuration = 1.52f
                };
                Assert.IsTrue(fx.Play(request, true, false, quiet, null, null));
                int exposures = 0;
                bool negative = false, shook = false;
                for (int i=0; i<100; i++)
                {
                    fx.Update(1f/60, 1, 480, 800, default, default, default, default);
                    var st = fx.DefenderState;
                    if (st.GlitchNegative && !negative) exposures++;
                    negative = st.GlitchNegative;
                    shook |= st.BattlefieldShakeXPx != 0;
                    if (i > 7) Assert.IsFalse(negative);
                    if (i > 18) Assert.Zero(st.BattlefieldShakeXPx);
                }
                Assert.AreEqual(quiet ? 0 : 1, exposures);
                Assert.AreEqual(!quiet, shook);
                Assert.IsFalse(fx.IsPlaying);
                Assert.Zero(fx.DefenderState.Recoil.magnitude);
            }
            finally { fx.PixelCanvas.Destroy(); }
        }

        [TestCase(30, false)]
        [TestCase(60, true)]
        [TestCase(120, false)]
        public void ContactReaction_IsContinuousAndDrainsOnceAtTheSameTime(int fps, bool quiet)
        {
            var fx = new BattleHitFxSequencer(Track(BattleHitFxConfigSO.CreateTransient()));
            try
            {
                const float duration = 1.52f;
                var request = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Player, Defender = CombatantId.Opponent,
                    Element = HitFxElement.Fire, DamageDealt = 95, DefenderMaxHealth = 1000,
                    ContactDuration = duration
                };
                int drains = 0, completions = 0;
                float elapsed = 0, drainedAt = 0, peak = 0;
                Assert.IsTrue(fx.Play(request, true, false, quiet, () => completions++,
                    () => { drains++; drainedAt = elapsed; }));
                float dt = 1f / fps;
                fx.Update(dt, 0, 480, 800, default, default, default, default);
                Assert.Zero(fx.CurrentStageElapsedSeconds);
                while (fx.IsPlaying && elapsed < duration + .1f)
                {
                    elapsed += dt;
                    fx.Update(dt, 1, 480, 800, default, default, default, default);
                    Assert.IsTrue(fx.DefenderState.Visible);
                    Assert.IsFalse(fx.DefenderState.GlitchNegative);
                    peak = Mathf.Max(peak, fx.DefenderState.TintAlpha);
                }
                Assert.AreEqual(1, drains);
                Assert.AreEqual(1, completions);
                Assert.AreEqual(duration * .64f, drainedAt, dt + .001f);
                Assert.AreEqual(duration, elapsed, dt + .001f);
                Assert.Greater(peak, .05f);
                if (quiet) Assert.Less(peak, .15f);
                Assert.AreEqual(Vector2.zero, fx.DefenderState.Recoil);
                Assert.Zero(fx.DefenderState.TintAlpha);
            }
            finally
            {
                fx.PixelCanvas.Destroy();
            }
        }

        [Test]
        public void Sequencer_AbortMidOverlay_RestoresAllDefenderAndBackdropStates_AndInvokesCallback()
        {
            BattleHitFxConfigSO cfg = Track(BattleHitFxConfigSO.CreateTransient());
            var backdrop = new HitFxBackdropRenderer();
            var sequencer = new BattleHitFxSequencer(cfg, backdrop);
            try
            {
                bool callbackFired = false;
                var req = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Player,
                    Defender = CombatantId.Opponent,
                    Element = HitFxElement.Fire,
                    Heavy = true,
                    DamageDealt = 350,
                    DefenderMaxHealth = 1000
                };

                Assert.IsTrue(sequencer.Play(req, defenderHasSprite: true, attackerHasSprite: false, reduceFlashing: false, () => callbackFired = true));

                // Step through Stage 1 (3.0s) cleanly into Stage 2 (4.0s Heavy Blackout Overlay)
                for (int i = 0; i < 165; i++)
                {
                    sequencer.Update(
                        0.02f, 1f, 1080, 1920,
                        new Vector2Int(160, 45), new Vector2Int(160, 145),
                        new LogicalRect(120, 95, 80, 100), new LogicalRect(80, 20, 160, 50));
                }

                Assert.AreEqual(HitFxStage.Overlay, sequencer.CurrentStage);
                Assert.IsTrue(sequencer.DefenderState.Outline, "Heavy overlay should show 1px outline before abort.");
                Assert.AreEqual(HitFxBackdropMode.Blackout, backdrop.CurrentMode);

                sequencer.AbortAndCleanup();

                Assert.IsTrue(callbackFired, "AbortAndCleanup must invoke pending completion callback so combat never soft-locks.");
                Assert.IsFalse(sequencer.IsPlaying);
                Assert.AreEqual(HitFxStage.None, sequencer.CurrentStage);
                Assert.AreEqual(0, sequencer.ParticlePool.ActiveCount);
                Assert.AreEqual(HitFxBackdropMode.Normal, backdrop.CurrentMode);
                Assert.IsTrue(sequencer.DefenderState.Visible);
                Assert.AreEqual(1f, sequencer.DefenderState.FadeAlpha, 0.001f);
                Assert.AreEqual(DefenderColourMode.None, sequencer.DefenderState.ColourMode);
                Assert.IsFalse(sequencer.DefenderState.Outline);
                Assert.AreEqual(0, sequencer.DefenderState.OffsetXPx);
                Assert.AreEqual(0, sequencer.DefenderState.OffsetYPx);
                Assert.AreEqual(0, sequencer.DefenderState.BattlefieldShakeXPx);
                Assert.AreEqual(0, sequencer.DefenderState.BattlefieldShakeYPx);
                Assert.IsFalse(sequencer.DefenderState.HotspotEnabled);
                Assert.IsFalse(sequencer.DefenderState.GlitchNegative);
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
                backdrop.Dispose();
            }
        }

        [Test]
        public void MapElement_MapsAll12CombatElements_AndWarnsOnUnknown()
        {
            var expectations = new (CombatElement element, HitFxElement expected)[]
            {
                (CombatElement.Fire, HitFxElement.Fire),
                (CombatElement.Ground, HitFxElement.Fire),
                (CombatElement.Earth, HitFxElement.Fire),
                (CombatElement.Electric, HitFxElement.Lightning),
                (CombatElement.Lightning, HitFxElement.Lightning),
                (CombatElement.Wind, HitFxElement.Lightning),
                (CombatElement.Water, HitFxElement.Water),
                (CombatElement.Ice, HitFxElement.Water),
                (CombatElement.Light, HitFxElement.Light),
                (CombatElement.Grass, HitFxElement.Light),
                (CombatElement.Null, HitFxElement.Normal),
                (CombatElement.Dark, HitFxElement.Normal)
            };

            SpellSO spell = Track(ScriptableObject.CreateInstance<SpellSO>());
            for (int i = 0; i < expectations.Length; i++)
            {
                SetPrivateField(spell, "primaryElement", expectations[i].element);
                Assert.AreEqual(expectations[i].expected, BattleHitFxSequencer.MapElement(spell),
                    $"Element mapping failed for {expectations[i].element}");
            }

            SetPrivateField(spell, "primaryElement", (CombatElement)999);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Unmapped CombatElement"));
            Assert.AreEqual(HitFxElement.Normal, BattleHitFxSequencer.MapElement(spell));
        }

        [Test]
        public void ResolveIsHeavy_ObeysSuperHeavyTier_PowerMin200_And30PercentMaxHpFallback()
        {
            BattleHitFxConfigSO cfg = Track(BattleHitFxConfigSO.CreateTransient());
            var sequencer = new BattleHitFxSequencer(cfg);
            try
            {
                SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");
                Assert.IsTrue(db.TryGetSpell("ROYAL_INFERNO", out SpellSO royalInferno));
                Assert.IsTrue(db.TryGetSpell("SOLAR_BEAM", out SpellSO solarBeam));
                Assert.IsTrue(db.TryGetSpell("FIREBALL", out SpellSO fireball));
                Assert.IsTrue(db.TryGetSpell("STRUGGLE", out SpellSO struggle));
                Assert.IsTrue(db.TryGetSpell("BLIND", out SpellSO blind));

                Assert.IsTrue(sequencer.ResolveIsHeavy(royalInferno, 10, 1000), "SuperHeavy tier must trigger Heavy FX.");
                Assert.IsTrue(sequencer.ResolveIsHeavy(solarBeam, 10, 1000), "Power >= 200 (Solar Beam) must trigger Heavy FX.");
                Assert.IsFalse(sequencer.ResolveIsHeavy(fireball, 299, 1000), "29.9% max HP below Power 200 must NOT trigger Heavy.");
                Assert.IsTrue(sequencer.ResolveIsHeavy(fireball, 300, 1000), ">= 30% max HP damage must trigger Heavy fallback.");
                Assert.IsFalse(sequencer.ResolveIsHeavy(struggle, 52, 1000), "DamageClass.Fallback (4) Struggle must NOT trigger Heavy FX.");
                Assert.IsFalse(sequencer.ResolveIsHeavy(blind, 40, 1000), "DamageClass.Utility (5) Blind must NOT trigger Heavy FX.");

                SpellSO power200Light = Track(ScriptableObject.CreateInstance<SpellSO>());
                SetPrivateField(power200Light, "damageClass", DamageClass.Medium);
                SetPrivateField(power200Light, "baseDamage", 200);
                Assert.IsTrue(sequencer.ResolveIsHeavy(power200Light, 50, 1000), "Non-SuperHeavy spell with BaseDamage >= 200 must trigger Heavy.");
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
            }
        }

        [Test]
        public void ReduceFlashing_KeepsHeavyPseudocolourStatic_CapsShake_AndModulatesAlphaSmoothly()
        {
            BattleHitFxConfigSO cfg = Track(BattleHitFxConfigSO.CreateTransient());
            var sequencer = new BattleHitFxSequencer(cfg);
            try
            {
                bool completed = false;
                var req = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Player,
                    Defender = CombatantId.Opponent,
                    Element = HitFxElement.Lightning,
                    Heavy = true,
                    DamageDealt = 350,
                    DefenderMaxHealth = 1000
                };

                Assert.IsTrue(sequencer.Play(req, defenderHasSprite: true, attackerHasSprite: false, reduceFlashing: true, () => completed = true));

                bool sawOverlay = false;
                bool sawBlink = false;
                for (int i = 0; i < 600 && !completed; i++)
                {
                    sequencer.Update(
                        0.02f, 1f, 1080, 1920,
                        new Vector2Int(160, 45), new Vector2Int(160, 145),
                        new LogicalRect(120, 95, 80, 100), new LogicalRect(80, 20, 160, 50));

                    DefenderRenderState st = sequencer.DefenderState;
                    Assert.LessOrEqual(Mathf.Abs(st.OffsetXPx), cfg.ReduceFlashingMaxShakePx);
                    Assert.LessOrEqual(Mathf.Abs(st.OffsetYPx), cfg.ReduceFlashingMaxShakePx);
                    Assert.LessOrEqual(Mathf.Abs(st.BattlefieldShakeXPx), cfg.ReduceFlashingMaxShakePx);
                    Assert.LessOrEqual(Mathf.Abs(st.BattlefieldShakeYPx), cfg.ReduceFlashingMaxShakePx);

                    if (sequencer.CurrentStage == HitFxStage.Overlay && sequencer.CurrentStageElapsedSeconds < 3.4f)
                    {
                        sawOverlay = true;
                        Assert.AreEqual(DefenderColourMode.Pseudocolour, st.ColourMode, "ReduceFlashing Heavy must hold static Pseudocolour and never flash Negative.");
                    }
                    else if (sequencer.CurrentStage == HitFxStage.Blink)
                    {
                        sawBlink = true;
                        Assert.IsTrue(st.Visible, "ReduceFlashing Blink must never hard-toggle visibility.");
                        Assert.IsFalse(st.GlitchNegative, "ReduceFlashing Blink must never flash negative glitch frames.");
                        Assert.GreaterOrEqual(st.FadeAlpha, cfg.ReduceFlashingBlinkMinAlpha - 0.001f);
                    }
                }

                Assert.IsTrue(sawOverlay && sawBlink && completed);
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
            }
        }

        [Test]
        public void OpponentToPlayerHit_SkipsHitFx_ByDefault_AndLeavesWizardModelUntouched()
        {
            BattleHitFxConfigSO cfg = Track(BattleHitFxConfigSO.CreateTransient());
            var sequencer = new BattleHitFxSequencer(cfg);
            try
            {
                Assert.IsFalse(cfg.ApplyToPlayerAsDefender);

                bool completed = false;
                var req = new HitFxPlayRequest
                {
                    Attacker = CombatantId.Opponent,
                    Defender = CombatantId.Player,
                    Element = HitFxElement.Water,
                    Heavy = true,
                    DamageDealt = 350,
                    DefenderMaxHealth = 1000
                };

                bool accepted = sequencer.Play(req, defenderHasSprite: false, attackerHasSprite: true, reduceFlashing: false, () => completed = true);
                Assert.IsFalse(accepted, "Opponent -> Player attacks must not trigger HitFX when applyToPlayerAsDefender is disabled.");
                Assert.IsTrue(completed, "Completion callback must still run synchronously so combat never blocks.");
                Assert.IsFalse(sequencer.IsPlaying);
                Assert.AreEqual(HitFxStage.None, sequencer.CurrentStage);
                Assert.AreEqual(DefenderColourMode.None, sequencer.DefenderState.ColourMode);
                Assert.IsFalse(sequencer.DefenderState.Outline);
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
            }
        }

        [Test]
        public void CombatManager_SkipsHitFxOnZeroDamageAndOpponentTurn_AndGatesPlayerAttackUntilContinue()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Paths/Path_Balanced.asset");
            GuildSO holy = LoadAsset<GuildSO>("Guilds/Guild_HolyTrinity.asset");
            GuildSO gambit = LoadAsset<GuildSO>("Guilds/Guild_Gambit.asset");
            TerrainSO volcanic = LoadAsset<TerrainSO>("Terrains/Terrain_VolcanicRuins.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            Assert.IsTrue(db.TryGetSpell("BAPTISE", out SpellSO baptise));
            Assert.IsTrue(db.TryGetSpell("BLUFF", out SpellSO bluff));
            Assert.IsTrue(db.TryGetSpell("SOLAR_BEAM", out SpellSO solarBeam));

            var fxConfig = Track(BattleHitFxConfigSO.CreateTransient());
            var sequencer = new BattleHitFxSequencer(fxConfig);
            try
            {
                var manager = new CombatManager();
                int pendingAccepted = 0;
                Action deferredContinue = null;
                HitFxDispatchInfo lastDispatch = default;

                manager.OnHitFxPending = (info, continueTurn) =>
                {
                    if (info.DamageDealt <= 0 || (info.Defender != CombatantId.Opponent && !fxConfig.ApplyToPlayerAsDefender))
                    {
                        return false;
                    }

                    pendingAccepted++;
                    lastDispatch = info;
                    deferredContinue = continueTurn;
                    return true;
                };

                BattleState state = manager.StartMatch(new MatchSetup(
                    cfg, volcanic, db, holy, bal, gambit, bal,
                    startingCombatant: CombatantId.Player,
                    customRandom: new FixedRandom(0.99f)));

                // 1. Heal spell (0 damage): must NOT trigger HitFX, turn advances immediately
                TurnActionResult healRes = manager.TryExecuteAction(CombatantId.Player, baptise);
                Assert.IsTrue(healRes.Accepted);
                Assert.AreEqual(0, pendingAccepted, "Zero-damage healing spell must not trigger HitFX.");
                Assert.AreEqual(CombatantId.Opponent, state.ActiveCombatantId);

                // 2. Bluff self-buff (0 damage): must NOT trigger HitFX, turn advances immediately
                TurnActionResult bluffRes = manager.TryExecuteAction(CombatantId.Opponent, bluff);
                Assert.IsTrue(bluffRes.Accepted);
                Assert.AreEqual(0, pendingAccepted, "Non-damaging Bluff buff must not trigger HitFX.");
                Assert.AreEqual(CombatantId.Player, state.ActiveCombatantId);

                // 3. Solar Beam into active Bluff dodge: must NOT trigger HitFX, turn advances immediately
                TurnActionResult dodgedRes = manager.TryExecuteAction(CombatantId.Player, solarBeam);
                Assert.IsTrue(dodgedRes.Accepted);
                Assert.AreEqual(0, dodgedRes.DamageDealt);
                Assert.AreEqual(0, pendingAccepted, "Bluff-dodged / zero-damage attack must not trigger HitFX.");
                Assert.AreEqual(CombatantId.Opponent, state.ActiveCombatantId);

                // 4. Opponent Blind attacks Player (>0 damage): must SKIP HitFX and advance turn immediately (only projectile plays)
                Assert.IsTrue(db.TryGetSpell("BLIND", out SpellSO blind));
                TurnActionResult oppHitRes = manager.TryExecuteAction(CombatantId.Opponent, blind);
                Assert.IsTrue(oppHitRes.Accepted);
                Assert.Greater(oppHitRes.DamageDealt, 0);
                Assert.AreEqual(0, pendingAccepted, "Opponent attacks must skip HitFX and not animate on the Wizard model.");
                Assert.AreEqual(CombatantId.Player, state.ActiveCombatantId, "Opponent turn must finish synchronously without HitFX gate.");

                // 5. Player Flashing Light attacks Opponent (>0 damage): MUST gate turn until HitFX continue callback runs
                Assert.IsTrue(db.TryGetSpell("FLASHING_LIGHT", out SpellSO flashingLight));
                TurnActionResult playerHitRes = manager.TryExecuteAction(CombatantId.Player, flashingLight);
                Assert.IsTrue(playerHitRes.Accepted);
                Assert.Greater(playerHitRes.DamageDealt, 0);
                Assert.AreEqual(1, pendingAccepted, "Player damaging hit on Opponent must trigger HitFX gate once.");
                Assert.AreEqual(CombatantId.Player, lastDispatch.Attacker);
                Assert.AreEqual(CombatantId.Opponent, lastDispatch.Defender);
                Assert.AreEqual(CombatantId.Player, state.ActiveCombatantId, "Turn must remain gated while HitFX plays on Opponent.");

                deferredContinue?.Invoke();
                Assert.AreEqual(CombatantId.Opponent, state.ActiveCombatantId, "Invoking continueTurn must pass turn to Opponent.");
            }
            finally
            {
                sequencer.PixelCanvas?.Destroy();
            }
        }
    }
}
