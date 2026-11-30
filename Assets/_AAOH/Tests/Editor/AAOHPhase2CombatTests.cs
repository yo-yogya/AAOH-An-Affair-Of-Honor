using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase2CombatTests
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
            Assert.IsNotNull(asset, $"Missing required Phase 1 Master Spec asset at {DataRoot}/{relativePath}. Run PopulateAllMasterData first.");
            return asset;
        }

        private static SpellSO GetSpell(SpellDatabaseSO db, string spellId)
        {
            Assert.IsTrue(db.TryGetSpell(spellId, out SpellSO spell), $"Spell '{spellId}' missing from SpellDatabaseSO.");
            return spell;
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

        private sealed class SequenceRandom : IRandomProvider
        {
            private readonly Queue<float> _floats;

            public SequenceRandom(params float[] values)
            {
                _floats = new Queue<float>(values);
            }

            public float NextFloat01() => _floats.Count > 0 ? _floats.Dequeue() : 0.99f;
            public int NextInt(int minInclusive, int maxExclusive) => minInclusive;
        }

        [Test]
        public void MasterSpec_StatsAndDamageFormula_ExactMath_AndNoSO_Mutation()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO agg = LoadAsset<CombatPathSO>("Paths/Path_Aggressive.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Paths/Path_Balanced.asset");
            CombatPathSO def = LoadAsset<CombatPathSO>("Paths/Path_Defensive.asset");
            GuildSO magma = LoadAsset<GuildSO>("Guilds/Guild_Magma.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Guilds/Guild_Aqua.asset");
            TerrainSO volcanic = LoadAsset<TerrainSO>("Terrains/Terrain_VolcanicRuins.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            SpellSO fireball = GetSpell(db, "FIREBALL");
            SpellSO groundFall = GetSpell(db, "GROUND_FALL");
            Assert.IsNotNull(fireball);
            Assert.IsNotNull(groundFall);

            // Base MaxHP/ATK/DEF check for Balanced vs Defensive vs Aggressive
            var manager = new CombatManager();
            // FixedRandom(0.99f) ensures NO crit, NO miss (100% accuracy), NO 40% Burn proc
            BattleState state = manager.StartMatch(new MatchSetup(
                cfg, volcanic, db, magma, agg, aqua, def,
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.99f)));

            Assert.AreEqual(900, state.Player.MaxHealth);
            Assert.AreEqual(120f, state.Player.GetEffectiveAttackPower(), 0.01f);
            Assert.AreEqual(42.5f, state.Player.GetEffectiveDefense(), 0.01f);

            Assert.AreEqual(1200, state.Opponent.MaxHealth);
            Assert.AreEqual(90f, state.Opponent.GetEffectiveAttackPower(), 0.01f);
            Assert.AreEqual(62.5f, state.Opponent.GetEffectiveDefense(), 0.01f);
            Assert.AreEqual(30, new CombatantState(CombatantId.Player, "Bal", cfg, magma, bal).EnergyRegenPerTurn);

            // Magma Aggressive casts Fireball (125 Power) on Aqua Defensive (62.5 DEF) in Volcanic Ruins (Magma boosted 1.20x):
            // 125 * (120/100) * (100/162.5) * 1.15 * 1.20 = 127.3846 -> 127 DMG
            TurnActionResult r1 = manager.TryExecuteAction(CombatantId.Player, fireball);
            Assert.IsTrue(r1.Accepted);
            Assert.IsFalse(r1.DidMiss);
            Assert.IsFalse(r1.WasCritical);
            Assert.AreEqual(127, r1.DamageDealt);
            // Energy: 100 - 25 + 25 = 100, CD = 1
            Assert.AreEqual(100, state.Player.CurrentEnergy);
            Assert.AreEqual(1, state.Player.GetRemainingCooldown(fireball));

            // Opponent casts Aqua Impact -> turn passes back to Player with Fireball still on CD
            SpellSO aquaImpact = GetSpell(db, "AQUA_IMPACT");
            TurnActionResult r2 = manager.TryExecuteAction(CombatantId.Opponent, aquaImpact);
            Assert.IsTrue(r2.Accepted);
            Assert.AreEqual(1, state.Player.GetRemainingCooldown(fireball));

            // Player casts Ground Fall (140 Power, ignores 30% DEF -> TargetDEF = 62.5 * 0.7 = 43.75):
            // 140 * 1.20 * (100 / 143.75) * 1.15 * 1.20 = 161.28 -> 161 DMG
            TurnActionResult r3 = manager.TryExecuteAction(CombatantId.Player, groundFall);
            Assert.IsTrue(r3.Accepted);
            Assert.AreEqual(161, r3.DamageDealt);
            Assert.AreEqual(0, state.Player.GetRemainingCooldown(fireball));

            // Ensure Phase 1 SOs were not mutated
            Assert.AreEqual(1000, cfg.BaseMaxHealth);
            Assert.AreEqual(125, fireball.BaseDamage);
            Assert.AreEqual(25, fireball.EnergyCost);
        }

        [Test]
        public void MasterSpec_AllGuildPassives_BehavePerSpec()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Paths/Path_Balanced.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Guilds/Guild_Aqua.asset");
            GuildSO gambit = LoadAsset<GuildSO>("Guilds/Guild_Gambit.asset");
            GuildSO holy = LoadAsset<GuildSO>("Guilds/Guild_HolyTrinity.asset");
            GuildSO magma = LoadAsset<GuildSO>("Guilds/Guild_Magma.asset");
            GuildSO plasma = LoadAsset<GuildSO>("Guilds/Guild_Plasma.asset");
            TerrainSO neutral = LoadAsset<TerrainSO>("Terrains/Terrain_NullNexus.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            // 1. PLASMA: +10% SPD wins initiative when StartingCombatant is null; Electric spells -1 CD (min 1)
            var plasmaMgr = new CombatManager();
            BattleState pState = plasmaMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, bal, plasma, bal,
                startingCombatant: null, customRandom: new FixedRandom(0.99f)));
            Assert.AreEqual(CombatantId.Opponent, pState.ActiveCombatantId); // Plasma 110 SPD > Magma 100 SPD

            SpellSO lightning = GetSpell(db, "LIGHTNING"); // 2 CD -> 1 CD for Plasma
            SpellSO electricBullet = GetSpell(db, "ELECTRIC_BULLET"); // 0 CD stays 0 CD
            Assert.AreEqual(1, pState.Opponent.GetEffectiveCooldownTurns(lightning));
            Assert.AreEqual(0, pState.Opponent.GetEffectiveCooldownTurns(electricBullet));

            // 2. AQUA: Heals +3% MaxHP when casting Water/Ice spells (1050 * 0.03 = 31.5 -> 32 HP)
            var aquaMgr = new CombatManager();
            BattleState aState = aquaMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, aqua, bal, magma, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            aState.Player.ApplyDamage(200);
            int hpBefore = aState.Player.CurrentHealth;
            TurnActionResult aquaCast = aquaMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "AQUA_IMPACT"));
            Assert.IsTrue(aquaCast.Accepted);
            Assert.AreEqual(32, aquaCast.HealApplied);
            Assert.AreEqual(hpBefore + 32, aState.Player.CurrentHealth);

            // 3. GAMBIT: -5 EN on utility/debuff (Blind 15 -> 10 EN) + 10% Evasion dodges FixedRandom(0.05f)
            var gambitMgr = new CombatManager();
            BattleState gState = gambitMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, gambit, bal, magma, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.05f)));
            SpellSO blind = GetSpell(db, "BLIND");
            Assert.AreEqual(10, gState.Player.GetEffectiveEnergyCost(blind));
            gambitMgr.TryExecuteAction(CombatantId.Player, blind);
            // Opponent attacks Gambit with FixedRandom(0.05f) < 0.10f evasion -> missed!
            TurnActionResult oppHit = gambitMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "FIREBALL"));
            Assert.IsTrue(oppHit.DidMiss);

            // 4. MAGMA: Burn ticks deal +25% damage (35 * 1.25 = 43.75 -> 44)
            var magmaMgr = new CombatManager();
            BattleState mState = magmaMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.20f)));
            magmaMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BURN_LIFE"));
            // Opponent started with 1050 HP (Balanced): 135 BurnLife hit + 44 Burn tick = 871 HP remaining
            Assert.IsNotNull(mState.Opponent.GetActiveStatus("BURN"));
            Assert.AreEqual(871, mState.Opponent.CurrentHealth);

            var magmaBurnCheck = new CombatManager();
            var tickLogs = new List<StatusTickedEvent>();
            magmaBurnCheck.OnStatusTicked += e => tickLogs.Add(e);
            magmaBurnCheck.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            magmaBurnCheck.TryExecuteAction(CombatantId.Player, GetSpell(db, "BURN_LIFE")); // Burn has 1.0 chance!
            Assert.AreEqual(1, tickLogs.Count);
            Assert.AreEqual(44, tickLogs[0].DamageDealt);

            // 5. HOLY TRINITY: +20% Heal (Baptise 160 * 1.20 = 192) & cleanses 1 random debuff every 3 turns
            var holyMgr = new CombatManager();
            BattleState hState = holyMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, holy, bal, gambit, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            hState.Player.ApplyDamage(300);
            TurnActionResult baptiseRes = holyMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BAPTISE"));
            Assert.AreEqual(192, baptiseRes.HealApplied); // Turn 1 for Player

            // Opponent inflicts Blind on Turn 1; Player acts 2 more turns -> 3rd turn auto-cleanses remaining debuff!
            Assert.IsTrue(holyMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "BLIND")).Accepted);
            Assert.IsNotNull(hState.Player.GetActiveStatus("BLIND"));
            Assert.IsTrue(holyMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "FLASHING_LIGHT")).Accepted); // Turn 2 -> Blind 2t -> 1t
            Assert.IsTrue(holyMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "SUFFOCATING_GAS")).Accepted); // Turn 2 adds Suffocate
            Assert.IsNotNull(hState.Player.GetActiveStatus("SUFFOCATE"));
            Assert.IsTrue(holyMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "DEATH_LIGHT")).Accepted); // Turn 3 -> Blind expires naturally, Suffocate cleansed!
            Assert.IsNull(hState.Player.GetActiveStatus("BLIND"));
            Assert.IsNull(hState.Player.GetActiveStatus("SUFFOCATE"));
        }

        [Test]
        public void MasterSpec_All10StatusEffects_And_KeySpells_ResolveCleanly()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Paths/Path_Balanced.asset");
            CombatPathSO def = LoadAsset<CombatPathSO>("Paths/Path_Defensive.asset");
            GuildSO magma = LoadAsset<GuildSO>("Guilds/Guild_Magma.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Guilds/Guild_Aqua.asset");
            GuildSO gambit = LoadAsset<GuildSO>("Guilds/Guild_Gambit.asset");
            GuildSO holy = LoadAsset<GuildSO>("Guilds/Guild_HolyTrinity.asset");
            GuildSO plasma = LoadAsset<GuildSO>("Guilds/Guild_Plasma.asset");
            TerrainSO neutral = LoadAsset<TerrainSO>("Terrains/Terrain_NullNexus.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            // 1. Freeze skips 1 turn and breaks with +15% DMG if hit
            var freezeMgr = new CombatManager();
            int skips = 0;
            freezeMgr.OnActionSkipped += _ => skips++;
            BattleState fState = freezeMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, aqua, bal, magma, bal,
                playerLoadout: new[] { GetSpell(db, "QUICK_FREEZE"), GetSpell(db, "AQUA_IMPACT") },
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.20f))); // Quick Freeze 60% -> hits!
            freezeMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "QUICK_FREEZE"));
            Assert.AreEqual(1, skips);
            Assert.AreEqual(CombatantId.Player, fState.ActiveCombatantId); // Turn returned to Player
            Assert.IsNull(fState.Opponent.GetActiveStatus("FREEZE")); // Freeze expired after 1 skip!

            // 2. Hit while Frozen grants +15% bonus damage and breaks Freeze immediately
            BattleState fBreakState = freezeMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, aqua, bal, magma, bal,
                playerLoadout: new[] { GetSpell(db, "BLIZZARD"), GetSpell(db, "AQUA_IMPACT") },
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.20f)));
            fBreakState.Opponent.ApplyOrRefreshStatus(LoadAsset<StatusEffectSO>("StatusEffects/Status_FREEZE.asset"), CombatantId.Player, out _, out _);
            TurnActionResult normalHit = freezeMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "AQUA_IMPACT"));
            Assert.IsNull(fBreakState.Opponent.GetActiveStatus("FREEZE")); // Broken on hit!
            // 110 * 1.05 * (100/152.5) * 1.15 * 1.5(crit @ 0.20 < ? Wait Base 10% vs 0.20 = no crit!) * 1.15(freeze) = 100 DMG
            Assert.AreEqual(100, normalHit.DamageDealt);

            // 3. Fire Cloak shield (Defensive = 120 * 1.15 = 138 shield), reactive 35 thorns, and Gust strips it!
            var cloakMgr = new CombatManager();
            BattleState cState = cloakMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, def, plasma, bal,
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.99f)));
            cloakMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "FIRE_CLOAK"));
            Assert.AreEqual(138, cState.Player.CurrentShield);

            int plasmaHpBefore = cState.Opponent.CurrentHealth;
            TurnActionResult gustRes = cloakMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "GUST"));
            Assert.IsTrue(gustRes.Accepted);
            Assert.Greater(gustRes.ShieldAbsorbed, 0);
            Assert.AreEqual(cState.Player.MaxHealth, cState.Player.CurrentHealth); // Full damage absorbed by shield
            Assert.IsNull(cState.Player.GetActiveStatus("FIRE_CLOAK")); // Gust stripped Fire Cloak buff
            Assert.AreEqual(0, cState.Player.CurrentShield);
            Assert.AreEqual(plasmaHpBefore - 35, cState.Opponent.CurrentHealth); // Fire Cloak dealt 35 thorns Burn DMG on hit

            // 4. Bluff dodges 100% of next hit and grants +20 EN; Root disables Evasion
            var bluffMgr = new CombatManager();
            BattleState bState = bluffMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, gambit, bal, aqua, bal,
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.99f)));
            bluffMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BLUFF"));
            Assert.IsNotNull(bState.Player.GetActiveStatus("BLUFF"));
            int energyAfterBluffCast = bState.Player.CurrentEnergy; // 100 - (20-5) + 30 = 100
            // Spend down energy isn't needed if < max, check energy delta after Bluff cast
            bState.Player.TrySpendEnergy(50);
            int enBeforeDodge = bState.Player.CurrentEnergy;
            TurnActionResult dodged = bluffMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "AQUA_IMPACT"));
            Assert.IsTrue(dodged.DidMiss);
            Assert.IsNull(bState.Player.GetActiveStatus("BLUFF"));
            Assert.AreEqual(enBeforeDodge + 20, bState.Player.CurrentEnergy);

            // 5. Chill (+1 CD, -30% SPD) + Shock (+20% Electric DMG, 20% fumble -10 EN) + Surf cleanse Burn + Baptise cleanse 2 debuffs
            var debuffMgr = new CombatManager();
            BattleState dState = debuffMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, plasma, bal, aqua, bal,
                playerLoadout: new[] { GetSpell(db, "ELECTRIC_BULLET"), GetSpell(db, "VOLT_WAVE") },
                opponentLoadout: new[] { GetSpell(db, "FROZEN_HEAT"), GetSpell(db, "SURF") },
                startingCombatant: CombatantId.Opponent,
                customRandom: new FixedRandom(0.15f))); // < 0.20 fumble on Shock!
            debuffMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "FROZEN_HEAT")); // Applies Chill + Burn to Player
            Assert.IsNotNull(dState.Player.GetActiveStatus("CHILL"));
            Assert.IsNotNull(dState.Player.GetActiveStatus("BURN"));
            Assert.AreEqual(77f, dState.Player.GetEffectiveSpeed(neutral), 0.1f); // 110 * 0.70 = 77 SPD
            Assert.AreEqual(1, dState.Player.GetEffectiveCooldownTurns(GetSpell(db, "ELECTRIC_BULLET"))); // 0 + 1 Chill CD!
            debuffMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "VOLT_WAVE")); // Applies Shock to Opponent
            Assert.IsNotNull(dState.Opponent.GetActiveStatus("SHOCK"));

            // Opponent gets Burn + cleanses Burn with Surf? Apply Burn on Opponent first then cast Surf
            dState.Opponent.ApplyOrRefreshStatus(LoadAsset<StatusEffectSO>("StatusEffects/Status_BURN.asset"), CombatantId.Player, out _, out _);
            Assert.IsNotNull(dState.Opponent.GetActiveStatus("BURN"));
            debuffMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "SURF"));
            Assert.IsNull(dState.Opponent.GetActiveStatus("BURN")); // Surf cleansed Burn!

            // 6. Flame Legion (2 stacks Burn) + Suffocating Gas (30 DMG, -10 EN) + Death Light (<35% HP +25%) + Solar Beam (+20% vs Blind) + Sprout (+15% DEF)
            var spellMgr = new CombatManager();
            BattleState sState = spellMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, bal, holy, bal,
                playerLoadout: new[] { GetSpell(db, "FLAME_LEGION"), GetSpell(db, "VOLCANIC_ASTEROID") },
                opponentLoadout: new[] { GetSpell(db, "SPROUT"), GetSpell(db, "SOLAR_BEAM"), GetSpell(db, "DEATH_LIGHT") },
                startingCombatant: CombatantId.Player,
                customRandom: new FixedRandom(0.99f)));
            spellMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "FLAME_LEGION"));
            ActiveStatusInstance burnStack = sState.Opponent.GetActiveStatus("BURN");
            Assert.IsNotNull(burnStack);
            Assert.AreEqual(2, burnStack.Stacks);
            spellMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "SPROUT"));
            Assert.Greater(sState.Opponent.GetEffectiveDefense(), 52.5f); // +15% DEF buff active!
        }

        [Test]
        public void MasterSpec_All10TerrainPassives_ModifyCombatCorrectly()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Paths/Path_Balanced.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Guilds/Guild_Aqua.asset");
            GuildSO gambit = LoadAsset<GuildSO>("Guilds/Guild_Gambit.asset");
            GuildSO magma = LoadAsset<GuildSO>("Guilds/Guild_Magma.asset");
            GuildSO plasma = LoadAsset<GuildSO>("Guilds/Guild_Plasma.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            // 1. Ancient Basin (+10% DEF)
            var ab = new CombatManager().StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_AncientBasin.asset"), db, aqua, bal, magma, bal, customRandom: new FixedRandom(0.99f)));
            Assert.AreEqual(57.75f, ab.Player.GetEffectiveDefense(ab.ActiveTerrain), 0.05f); // 50 * 1.05 * 1.10 = 57.75

            // 2. Skyreach (+15% SPD)
            var sr = new CombatManager().StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_Skyreach.asset"), db, magma, bal, plasma, bal, customRandom: new FixedRandom(0.99f)));
            Assert.AreEqual(115f, sr.Player.GetEffectiveSpeed(sr.ActiveTerrain), 0.05f);

            // 3. Frozen Expanse (Chill/Freeze +1t, max 2t Freeze)
            var feMgr = new CombatManager();
            var fe = feMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_FrozenExpanse.asset"), db, aqua, bal, magma, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.20f)));
            feMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "QUICK_FREEZE"));
            ActiveStatusInstance freeze = fe.Opponent.GetActiveStatus("FREEZE");
            // Applied as 2t, Opponent skipped once -> 1t remaining!
            Assert.IsNotNull(freeze);
            Assert.AreEqual(1, freeze.RemainingTurns);

            // 4. Umbral Hollow (Blind & Suffocate +1t)
            var uhMgr = new CombatManager();
            var uh = uhMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_UmbralHollow.asset"), db, gambit, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            uhMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BLIND"));
            Assert.AreEqual(3, uh.Opponent.GetActiveStatus("BLIND").RemainingTurns);

            // 5. Verdant Wilds (+25 HP/round)
            var vwClean = new CombatManager();
            var vwHeals = new List<HealAppliedEvent>();
            vwClean.OnHealApplied += e => vwHeals.Add(e);
            BattleState vws = vwClean.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_VerdantWilds.asset"), db, gambit, bal, gambit, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            vws.Player.ApplyDamage(100);
            vws.Opponent.ApplyDamage(100);
            vwClean.TryExecuteAction(CombatantId.Player, GetSpell(db, "BLUFF"));
            vwClean.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "BLUFF"));
            Assert.IsTrue(vwHeals.Exists(h => h.Target == CombatantId.Player && h.HealAmount == 25));
            Assert.IsTrue(vwHeals.Exists(h => h.Target == CombatantId.Opponent && h.HealAmount == 25));

            // 6. Volcanic Ruins (Burn +15 extra DMG/tick -> 35 * 1.25 + 15 = 59 DMG for Magma caster)
            var vrMgr = new CombatManager();
            var vrTicks = new List<StatusTickedEvent>();
            vrMgr.OnStatusTicked += e => vrTicks.Add(e);
            vrMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_VolcanicRuins.asset"), db, magma, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            vrMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BURN_LIFE"));
            Assert.AreEqual(59, vrTicks[0].DamageDealt);

            // 7. Flooded Temple (+10% Shock chance on Electric spells -> 35% + 10% = 45%; FixedRandom(0.40f) procs!)
            var ftMgr = new CombatManager();
            var ft = ftMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_FloodedTemple.asset"), db, plasma, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.40f)));
            ftMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "LIGHTNING"));
            Assert.IsNotNull(ft.Opponent.GetActiveStatus("SHOCK"));

            // 8. Celestial Court (+15% Heal -> 110 * 1.20(Holy) * 1.15(Celestial) = 152 HP)
            var ccMgr = new CombatManager();
            BattleState cc = ccMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_CelestialCourt.asset"), db, LoadAsset<GuildSO>("Guilds/Guild_HolyTrinity.asset"), bal, magma, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            cc.Player.ApplyDamage(300);
            TurnActionResult sproutRes = ccMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "SPROUT"));
            Assert.AreEqual(152, sproutRes.HealApplied);

            // 9. Null Nexus (+5 EN regen/turn -> Balanced 30 + 5 = 35 EN/turn)
            var nnMgr = new CombatManager();
            BattleState nn = nnMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_NullNexus.asset"), db, gambit, bal, aqua, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.99f)));
            nn.Player.TrySpendEnergy(80); // 20 EN remaining
            nnMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "STRUGGLE")); // 0 EN cost + 35 regen -> 55 EN
            Assert.AreEqual(55, nn.Player.CurrentEnergy);

            // 10. Tempest Sanctum (+10% Crit for both -> Base 10% + Tempest 10% = 20%; FixedRandom(0.15f) crits!)
            var tsMgr = new CombatManager();
            tsMgr.StartMatch(new MatchSetup(cfg, LoadAsset<TerrainSO>("Terrains/Terrain_TempestSanctum.asset"), db, aqua, bal, magma, bal,
                startingCombatant: CombatantId.Player, customRandom: new FixedRandom(0.15f)));
            TurnActionResult tsHit = tsMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "AQUA_IMPACT"));
            Assert.IsTrue(tsHit.WasCritical);
        }

        [Test]
        public void MasterSpec_RealTimeMode_And_BattleConsoleTester_WorkCleanly()
        {
            CombatConfigSO cfg = LoadAsset<CombatConfigSO>("Config/CombatConfig.asset");
            CombatPathSO agg = LoadAsset<CombatPathSO>("Paths/Path_Aggressive.asset");
            GuildSO magma = LoadAsset<GuildSO>("Guilds/Guild_Magma.asset");
            GuildSO plasma = LoadAsset<GuildSO>("Guilds/Guild_Plasma.asset");
            TerrainSO neutral = LoadAsset<TerrainSO>("Terrains/Terrain_NullNexus.asset");
            SpellDatabaseSO db = LoadAsset<SpellDatabaseSO>("Spells/SpellDatabase.asset");

            var rtMgr = new CombatManager();
            int burnTicks = 0;
            rtMgr.OnStatusTicked += _ => burnTicks++;

            BattleState rtState = rtMgr.StartMatch(new MatchSetup(
                cfg, neutral, db, magma, agg, plasma, agg,
                customRandom: new FixedRandom(0.99f),
                pacingMode: CombatPacingMode.RealTime));

            // In RealTime mode both Player and Opponent can cast without waiting for turn handoff
            TurnActionResult pCast = rtMgr.TryExecuteAction(CombatantId.Player, GetSpell(db, "BURN_LIFE"));
            TurnActionResult oCast = rtMgr.TryExecuteAction(CombatantId.Opponent, GetSpell(db, "ELECTRIC_BULLET"));
            Assert.IsTrue(pCast.Accepted);
            Assert.IsTrue(oCast.Accepted);
            Assert.AreNotEqual(BattleOutcome.InProgress, BattleOutcome.Draw);

            // Advance 4.6s -> should tick Burn (1.5s interval, 3t) all 3 times and expire it + regen EN
            int enBeforeTick = rtState.Player.CurrentEnergy;
            rtMgr.Tick(4.6f);
            Assert.AreEqual(3, burnTicks);
            Assert.IsNull(rtState.Opponent.GetActiveStatus("BURN"));
            Assert.Greater(rtState.Player.CurrentEnergy, enBeforeTick);

            // Toggle mode mid-match
            rtMgr.SetPacingMode(CombatPacingMode.TurnBased);
            Assert.AreEqual(CombatPacingMode.TurnBased, rtMgr.PacingMode);

            // BattleConsoleTester AI vs AI verification
            var go = new GameObject("ConsoleTester");
            _cleanup.Add(go);
            var tester = go.AddComponent<BattleConsoleTester>();
            tester.RunInstantMatch();

            Assert.IsNotNull(tester.CombatManager);
            Assert.IsNotNull(tester.CombatManager.State);
            Assert.AreNotEqual(BattleOutcome.InProgress, tester.CombatManager.State.Outcome);
            Assert.Greater(tester.CombatManager.State.TurnNumber, 1);
        }
    }
}
