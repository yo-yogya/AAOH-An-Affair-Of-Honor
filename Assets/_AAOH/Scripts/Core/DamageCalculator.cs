using System;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Stateless result of evaluating a spell resolution against attacker, defender, terrain, and config.
    /// </summary>
    public readonly struct DamageCalculationOutput
    {
        public readonly float MissChance;
        public readonly bool DidMiss;
        public readonly bool DodgedByBluff;
        public readonly float TypeEffectiveness;
        public readonly float CappedElementalBonus;
        public readonly float TerrainGuildMultiplier;
        public readonly bool IsCritical;
        public readonly float CriticalMultiplier;
        public readonly int FinalDamage;
        public readonly int DirectHeal;
        public readonly int LifestealHeal;
        public readonly int SelfDamage;
        public readonly bool BluffBackfired;

        public int TotalHeal => DirectHeal + LifestealHeal;

        public DamageCalculationOutput(
            float missChance,
            bool didMiss,
            float typeEffectiveness,
            float cappedElementalBonus,
            float terrainGuildMultiplier,
            bool isCritical,
            float criticalMultiplier,
            int finalDamage,
            int directHeal,
            int lifestealHeal,
            int selfDamage,
            bool bluffBackfired,
            bool dodgedByBluff = false)
        {
            MissChance = missChance;
            DidMiss = didMiss;
            DodgedByBluff = dodgedByBluff;
            TypeEffectiveness = typeEffectiveness;
            CappedElementalBonus = cappedElementalBonus;
            TerrainGuildMultiplier = terrainGuildMultiplier;
            IsCritical = isCritical;
            CriticalMultiplier = criticalMultiplier;
            FinalDamage = finalDamage;
            DirectHeal = directHeal;
            LifestealHeal = lifestealHeal;
            SelfDamage = selfDamage;
            BluffBackfired = bluffBackfired;
        }
    }

    /// <summary>
    /// Pure C# combat math implementing the Master Spec formulas:
    /// Damage = BasePower * (ATK / 100) * (100 / (100 + TargetDEF)) * GuildMult * TerrainMult * CritMult * StatusMult
    /// Healing = BaseHeal * PathHealMult * GuildHealMult * TerrainHealMult * BurnHealReceivedMult
    /// </summary>
    public static class DamageCalculator
    {
        public static DamageCalculationOutput ResolveSpell(
            CombatConfigSO config,
            TerrainSO terrain,
            CombatantState attacker,
            CombatantState defender,
            SpellSO resolvedSpell,
            bool wasBluffTriggered,
            IRandomProvider random)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            if (defender == null) throw new ArgumentNullException(nameof(defender));
            if (resolvedSpell == null) throw new ArgumentNullException(nameof(resolvedSpell));
            if (random == null) throw new ArgumentNullException(nameof(random));

            StatusModifierSnapshot attackerMods = attacker.ComputeStatusModifiers();
            StatusModifierSnapshot defenderMods = defender.ComputeStatusModifiers();

            // Self-targeted utilities/heals/shields (0 base damage and not targeting opponent) do not roll hit/evasion.
            bool targetsOpponent = resolvedSpell.BaseDamage > 0 ||
                                   resolvedSpell.StripEnemyBuffCount > 0 ||
                                   resolvedSpell.TargetDefenseDebuffRatio > 0f ||
                                   (resolvedSpell.AppliedStatusEffect != null && resolvedSpell.StatusTarget == StatusTargetType.Opponent) ||
                                   (resolvedSpell.SecondaryStatusEffect != null && resolvedSpell.SecondaryStatusTarget == StatusTargetType.Opponent);

            float missChance = 0f;
            bool didMiss = false;
            bool dodgedByBluff = false;

            if (targetsOpponent)
            {
                float attackerAccuracy = attacker.GetEffectiveAccuracy();
                float defenderEvasion = defender.GetEffectiveEvasion();
                float rawMiss = config.BaseMissChance +
                                resolvedSpell.MissChanceModifier +
                                (1f - attackerAccuracy) +
                                defenderEvasion -
                                (terrain != null ? terrain.GlobalAccuracyModifier : 0f);

                missChance = Clamp(rawMiss, 0f, config.MaxMissChance);
                if (missChance > 0f && random.NextFloat01() < missChance)
                {
                    didMiss = true;
                }
                else if (defenderMods.DodgesNextAttack && resolvedSpell.BaseDamage > 0)
                {
                    didMiss = true;
                    dodgedByBluff = true;
                }
            }

            if (didMiss)
            {
                return new DamageCalculationOutput(
                    missChance,
                    didMiss: true,
                    typeEffectiveness: 1f,
                    cappedElementalBonus: 0f,
                    terrainGuildMultiplier: 1f,
                    isCritical: false,
                    criticalMultiplier: 1f,
                    finalDamage: 0,
                    directHeal: 0,
                    lifestealHeal: 0,
                    selfDamage: 0,
                    bluffBackfired: false,
                    dodgedByBluff: dodgedByBluff);
            }

            // Guild affinity bonus (Aqua +15% Water/Ice, Magma +15% Fire/Earth, Plasma +15% Electric/Wind, HolyTrinity +20% Light)
            float guildBonus = attacker.Guild.HasSpellAffinity(resolvedSpell)
                ? (attacker.Guild.AffinityDamageBonus > 0f ? attacker.Guild.AffinityDamageBonus : config.GuildMatchDamageMultiplier - 1f)
                : 0f;
            float guildMult = 1.0f + guildBonus;

            // Terrain guild multiplier (Boosted +20% = 1.20x, Weakened -15% = 0.85x, Neutral = 1.0x)
            float terrainMult = terrain != null ? terrain.GetGuildDamageMultiplier(attacker.Guild.GuildType) : 1.0f;

            // Critical hit chance: Base (10%) + Path + Guild + Spell + Terrain
            float totalCritChance = Clamp(
                config.BaseCritChance +
                attacker.CombatPath.CritChanceBonus +
                attacker.Guild.CriticalChanceBonus +
                resolvedSpell.CritChanceBonus +
                (terrain != null ? terrain.GlobalCritChanceBonus : 0f),
                0f,
                1f);

            bool isCritical = false;
            float critMultiplier = 1.0f;
            if (resolvedSpell.BaseDamage > 0 && resolvedSpell.CanCritical && totalCritChance > 0f)
            {
                if (random.NextFloat01() < totalCritChance)
                {
                    isCritical = true;
                    critMultiplier = Math.Max(config.CritDamageMultiplier, attacker.Guild.CriticalDamageMultiplier);
                }
            }

            float bluffScale = wasBluffTriggered ? config.BluffDamageScale : 1.0f;

            int finalDamage = 0;
            if (resolvedSpell.BaseDamage > 0)
            {
                float atkFactor = attacker.GetEffectiveAttackPower() / 100f;
                float effectiveTargetDef = defender.GetEffectiveDefense(terrain, resolvedSpell);
                float defFactor = 100f / (100f + effectiveTargetDef);

                float statusMult = attackerMods.OutgoingDamageMultiplier *
                                   defenderMods.IncomingDamageMultiplier *
                                   defenderMods.IncomingHitBreakMultiplier;

                if (resolvedSpell.HasElement(CombatElement.Electric) && defenderMods.ElectricDamageTakenMultiplier > 1f)
                {
                    statusMult *= defenderMods.ElectricDamageTakenMultiplier;
                }

                // Spell-specific conditional bonuses (Death Light <35% HP, Solar Beam vs Blinded target)
                float spellCondMult = 1.0f;
                if (resolvedSpell.LowHpTargetThreshold > 0f && resolvedSpell.LowHpBonusDamageRatio > 0f)
                {
                    float targetHpRatio = (float)defender.CurrentHealth / Math.Max(1, defender.MaxHealth);
                    if (targetHpRatio < resolvedSpell.LowHpTargetThreshold)
                    {
                        spellCondMult *= (1f + resolvedSpell.LowHpBonusDamageRatio);
                    }
                }

                if (resolvedSpell.BlindedTargetBonusDamageRatio > 0f && defender.GetActiveStatus("BLIND") != null)
                {
                    spellCondMult *= (1f + resolvedSpell.BlindedTargetBonusDamageRatio);
                }

                float rawDamage = resolvedSpell.BaseDamage *
                                  atkFactor *
                                  defFactor *
                                  guildMult *
                                  terrainMult *
                                  critMultiplier *
                                  statusMult *
                                  spellCondMult *
                                  bluffScale;

                finalDamage = Math.Max(1, (int)Math.Round(rawDamage, MidpointRounding.AwayFromZero));
            }

            // Healing = BaseHeal * PathHealMult * GuildHealMult * TerrainHealMult * BurnHealReceivedMult
            float pathHealMult = Math.Max(0.1f, Math.Max(attacker.CombatPath.HealingAndShieldMultiplier, attacker.CombatPath.HealingMultiplier));
            float guildHealMult = 1f + Math.Max(0f, attacker.Guild.HealingPotencyBonus);
            float terrainHealMult = terrain != null ? Math.Max(0.1f, terrain.HealingEffectivenessMultiplier) : 1f;
            float burnHealMult = Math.Max(0f, attackerMods.HealingReceivedMultiplier);

            int directHeal = resolvedSpell.BaseHeal > 0
                ? Math.Max(1, (int)Math.Round(resolvedSpell.BaseHeal * pathHealMult * guildHealMult * terrainHealMult * burnHealMult, MidpointRounding.AwayFromZero))
                : 0;

            int lifestealHeal = (finalDamage > 0 && resolvedSpell.LifestealRatio > 0f)
                ? Math.Max(1, (int)Math.Round(finalDamage * resolvedSpell.LifestealRatio * pathHealMult * guildHealMult * terrainHealMult * burnHealMult, MidpointRounding.AwayFromZero))
                : 0;

            int selfDamage = resolvedSpell.SelfDamage;
            bool bluffBackfired = false;
            if (wasBluffTriggered && config.BluffBackfireChance > 0f && random.NextFloat01() < config.BluffBackfireChance)
            {
                bluffBackfired = true;
                selfDamage += Math.Max(1, (int)Math.Round(attacker.MaxHealth * config.BluffBackfireSelfDamageRatio, MidpointRounding.AwayFromZero));
            }

            float combinedMultiplier = guildMult * terrainMult;
            return new DamageCalculationOutput(
                missChance,
                didMiss: false,
                typeEffectiveness: combinedMultiplier,
                cappedElementalBonus: guildBonus,
                terrainGuildMultiplier: terrainMult,
                isCritical,
                critMultiplier,
                finalDamage,
                directHeal,
                lifestealHeal,
                selfDamage,
                bluffBackfired,
                dodgedByBluff: false);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
