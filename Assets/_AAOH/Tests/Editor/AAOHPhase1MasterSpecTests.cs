using AAOH.Data;
using AAOH.Data.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase1MasterSpecTests
    {
        [Test]
        public void Phase1MasterPopulator_PopulatesExactStatsPathsGuildsStatusesSpellsTerrainsAndArt()
        {
            AAOHPhase1MasterPopulator.PopulateAllMasterData();
            Assert.IsTrue(AAOHPhase1MasterPopulator.ValidatePhase1Assets());

            // 1. Base Duelist Stats & Multipliers
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            Assert.IsNotNull(config);
            Assert.AreEqual(1000, config.BaseMaxHealth);
            Assert.AreEqual(100, config.BaseMaxEnergy);
            Assert.AreEqual(25, config.EnergyRegenPerTurn);
            Assert.AreEqual(12f, config.RealTimeEnergyRegenPerSecond, 0.001f);
            Assert.AreEqual(100, config.BaseAttackPower);
            Assert.AreEqual(50, config.BaseDefense);
            Assert.AreEqual(100, config.BaseSpeed);
            Assert.AreEqual(0.10f, config.BaseCritChance, 0.001f);
            Assert.AreEqual(1.50f, config.CritDamageMultiplier, 0.001f);
            Assert.AreEqual(1.00f, config.BaseAccuracy, 0.001f);
            Assert.AreEqual(1.15f, config.GuildMatchDamageMultiplier, 0.001f);
            Assert.AreEqual(1.20f, config.TerrainBoostedDamageMultiplier, 0.001f);
            Assert.AreEqual(0.85f, config.TerrainWeakenedDamageMultiplier, 0.001f);
            Assert.AreEqual(1.5f, config.StatusTickIntervalSeconds, 0.001f);

            // 2. 3 Combat Paths
            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");
            Assert.AreEqual(3, pathConfig.Paths.Count);
            CombatPathSO agg = pathConfig.GetPath(CombatPathType.Aggressive);
            Assert.AreEqual(0.20f, agg.AttackPowerPercentModifier, 0.001f);
            Assert.AreEqual(0.10f, agg.CritChanceBonus, 0.001f);
            Assert.AreEqual(-0.15f, agg.DefensePercentModifier, 0.001f);
            Assert.AreEqual(-0.10f, agg.MaxHealthPercentModifier, 0.001f);

            CombatPathSO bal = pathConfig.GetPath(CombatPathType.Balanced);
            Assert.AreEqual(0.05f, bal.MaxHealthPercentModifier, 0.001f);
            Assert.AreEqual(5, bal.EnergyRegenModifier);

            CombatPathSO def = pathConfig.GetPath(CombatPathType.Defensive);
            Assert.AreEqual(0.25f, def.DefensePercentModifier, 0.001f);
            Assert.AreEqual(1.15f, def.HealingAndShieldMultiplier, 0.001f);

            // 3. 10 Status Effects & bound placeholder icons
            string[] statusIds = { "BURN", "FREEZE", "CHILL", "SHOCK", "BLIND", "SUFFOCATE", "ROOT", "FIRE_CLOAK", "BLUFF", "PURIFY" };
            foreach (string id in statusIds)
            {
                var s = AssetDatabase.LoadAssetAtPath<StatusEffectSO>($"Assets/_AAOH/DataAssets/StatusEffects/Status_{id}.asset");
                Assert.IsNotNull(s, $"Missing StatusEffect '{id}'");
                Assert.IsNotNull(s.Icon, $"Missing Icon on StatusEffect '{id}'");
            }

            var burn = AssetDatabase.LoadAssetAtPath<StatusEffectSO>("Assets/_AAOH/DataAssets/StatusEffects/Status_BURN.asset");
            Assert.AreEqual(35, burn.DamagePerTick);
            Assert.AreEqual(3, burn.MaxStacks);
            Assert.AreEqual(0.80f, burn.HealingReceivedMultiplier, 0.001f);

            // 4. 30 Spells & SpellDatabase
            var db = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            Assert.AreEqual(30, db.Spells.Count);
            foreach (SpellSO spell in db.Spells)
            {
                Assert.IsNotNull(spell.Icon, $"Missing placeholder/user icon on spell '{spell.SpellId}'");
            }

            Assert.IsTrue(db.TryGetSpell("FIREBALL", out SpellSO fireball));
            Assert.AreEqual(25, fireball.EnergyCost);
            Assert.AreEqual(1, fireball.CooldownTurns);
            Assert.AreEqual(125, fireball.BaseDamage);
            Assert.AreEqual(0.40f, fireball.StatusApplyChance, 0.001f);

            Assert.IsTrue(db.TryGetSpell("BAPTISE", out SpellSO baptise));
            Assert.AreEqual(GuildType.HolyTrinity, baptise.GuildAffinity);
            Assert.AreEqual(30, baptise.EnergyCost);
            Assert.AreEqual(3, baptise.CooldownTurns);
            Assert.AreEqual(160, baptise.BaseHeal);

            Assert.IsTrue(db.TryGetSpell("VOLCANIC_ASTEROID", out SpellSO asteroid));
            Assert.AreEqual(50, asteroid.EnergyCost);
            Assert.AreEqual(4, asteroid.CooldownTurns);
            Assert.AreEqual(220, asteroid.BaseDamage);

            // 5. 5 Guilds & 10 Terrains with Art intake folders + bound placeholders
            Assert.IsTrue(AssetDatabase.IsValidFolder(AAOHArtAutoBinder.GuildsArtFolder));
            Assert.IsTrue(AssetDatabase.IsValidFolder(AAOHArtAutoBinder.TerrainsArtFolder));
            Assert.IsTrue(AssetDatabase.IsValidFolder(AAOHArtAutoBinder.SpellsArtFolder));
            Assert.IsTrue(AssetDatabase.IsValidFolder(AAOHArtAutoBinder.StatusArtFolder));

            var aqua = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset");
            Assert.IsNotNull(aqua.Icon);
            Assert.AreEqual(0.03f, aqua.HealMaxHpRatioOnAffinityCast, 0.001f);

            var volcanic = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            Assert.IsNotNull(volcanic.Thumbnail);
            Assert.IsNotNull(volcanic.GroundMaterial);
            Assert.AreEqual(15, volcanic.BurnExtraTickDamage);
            Assert.AreEqual(1.20f, volcanic.GetGuildDamageMultiplier(GuildType.Magma), 0.001f);
            Assert.AreEqual(0.85f, volcanic.GetGuildDamageMultiplier(GuildType.Aqua), 0.001f);
        }
    }
}
