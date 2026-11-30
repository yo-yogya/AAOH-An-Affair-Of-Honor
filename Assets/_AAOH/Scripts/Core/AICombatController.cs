using System;
using System.Collections.Generic;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Pure C# tactical AI decision maker that scores legal spells according to
    /// the combatant's CombatPathSO (Aggressive, Balanced, Defensive), Guild passives, and Terrain.
    /// </summary>
    public sealed class AICombatController
    {
        private readonly List<SpellSO> _legalSpellsBuffer = new List<SpellSO>(12);
        private readonly IRandomProvider _random;

        public AICombatController(IRandomProvider random = null)
        {
            _random = random ?? new SystemRandomProvider();
        }

        /// <summary>
        /// Selects the highest-scoring legal spell for the given combatant in the current battle state.
        /// </summary>
        public SpellSO SelectBestSpell(BattleState state, CombatantId actorId)
        {
            if (state == null || !state.IsMatchActive)
            {
                return null;
            }

            CombatantState actor = state.GetCombatant(actorId);
            CombatantState target = state.GetOpponent(actorId);

            actor.PopulateLegalSpells(_legalSpellsBuffer, state.PacingMode);
            if (_legalSpellsBuffer.Count == 0)
            {
                return null;
            }

            if (_legalSpellsBuffer.Count == 1)
            {
                return _legalSpellsBuffer[0];
            }

            SpellSO bestSpell = _legalSpellsBuffer[0];
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < _legalSpellsBuffer.Count; i++)
            {
                SpellSO candidate = _legalSpellsBuffer[i];
                float score = ScoreSpell(state, actor, target, candidate);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSpell = candidate;
                }
            }

            return bestSpell;
        }

        private float ScoreSpell(BattleState state, CombatantState actor, CombatantState target, SpellSO spell)
        {
            CombatPathSO path = actor.CombatPath;
            CombatConfigSO config = state.Config;
            TerrainSO terrain = state.ActiveTerrain;
            StatusModifierSnapshot actorMods = actor.ComputeStatusModifiers();
            StatusModifierSnapshot targetMods = target.ComputeStatusModifiers();

            float score = 0f;

            // 1. Expected damage under Master Spec ATK/DEF/Guild/Terrain formula
            float expectedDamage = 0f;
            if (spell.BaseDamage > 0)
            {
                float atkFactor = actor.GetEffectiveAttackPower() / 100f;
                float defFactor = 100f / (100f + target.GetEffectiveDefense(terrain, spell));
                float guildBonus = actor.Guild.HasSpellAffinity(spell)
                    ? (actor.Guild.AffinityDamageBonus > 0f ? actor.Guild.AffinityDamageBonus : config.GuildMatchDamageMultiplier - 1f)
                    : 0f;
                float guildMult = 1f + guildBonus;
                float terrainMult = terrain != null ? terrain.GetGuildDamageMultiplier(actor.Guild.GuildType) : 1f;

                float condMult = targetMods.IncomingHitBreakMultiplier;
                if (spell.HasElement(CombatElement.Electric) && targetMods.ElectricDamageTakenMultiplier > 1f)
                {
                    condMult *= targetMods.ElectricDamageTakenMultiplier;
                }
                if (spell.LowHpTargetThreshold > 0f && ((float)target.CurrentHealth / Math.Max(1, target.MaxHealth)) < spell.LowHpTargetThreshold)
                {
                    condMult *= (1f + spell.LowHpBonusDamageRatio);
                }
                if (spell.BlindedTargetBonusDamageRatio > 0f && target.GetActiveStatus("BLIND") != null)
                {
                    condMult *= (1f + spell.BlindedTargetBonusDamageRatio);
                }

                expectedDamage = spell.BaseDamage * atkFactor * defFactor * guildMult * terrainMult * condMult;
            }
            else if (spell.TriggersRandomBluffPool)
            {
                expectedDamage = 110f * config.BluffDamageScale;
            }

            score += expectedDamage * path.AiDamageWeight;

            // Lethal finisher bonus (accounting for active shield)
            int effectiveTargetHp = target.CurrentHealth + target.CurrentShield;
            if (expectedDamage >= effectiveTargetHp && target.CurrentHealth > 0)
            {
                score += 450f;
            }

            // 2. Healing & Shield value
            float missingHpRatio = 1f - ((float)actor.CurrentHealth / Math.Max(1, actor.MaxHealth));
            float healMult = Math.Max(0.1f, Math.Max(path.HealingAndShieldMultiplier, path.HealingMultiplier)) *
                             (1f + actor.Guild.HealingPotencyBonus) *
                             (terrain != null ? terrain.HealingEffectivenessMultiplier : 1f) *
                             actorMods.HealingReceivedMultiplier;

            float expectedHeal = spell.BaseHeal * healMult;
            if (actor.Guild.HealMaxHpRatioOnAffinityCast > 0f && actor.Guild.HasSpellAffinity(spell))
            {
                expectedHeal += actor.MaxHealth * actor.Guild.HealMaxHpRatioOnAffinityCast * actorMods.HealingReceivedMultiplier;
            }
            expectedHeal += expectedDamage * spell.LifestealRatio * healMult;

            if (expectedHeal > 0f)
            {
                float urgency = 0.30f + missingHpRatio * 2.2f;
                if (missingHpRatio < 0.08f && expectedDamage <= 0f)
                {
                    urgency = 0.05f;
                }
                score += expectedHeal * urgency * path.AiDefenseAndHealWeight;
            }

            int shieldVal = Math.Max(spell.BaseShield, spell.AppliedStatusEffect != null ? spell.AppliedStatusEffect.ShieldAmount : 0);
            if (shieldVal > 0 && actor.CurrentShield <= 0)
            {
                score += shieldVal * path.HealingAndShieldMultiplier * 0.85f * path.AiDefenseAndHealWeight;
            }

            // 3. Status effects, cleanse, strip, DEF mods
            score += EvaluateStatusCandidate(actor, target, spell.AppliedStatusEffect, spell.StatusTarget, spell.StatusApplyChance, spell) * path.AiStatusAndControlWeight;
            score += EvaluateStatusCandidate(actor, target, spell.SecondaryStatusEffect, spell.SecondaryStatusTarget, spell.SecondaryStatusApplyChance, spell) * path.AiStatusAndControlWeight;

            if (spell.CleansesBurnOnCaster && actor.GetActiveStatus("BURN") != null)
            {
                score += 65f * path.AiDefenseAndHealWeight;
            }

            if (spell.CleanseSelfDebuffCount > 0)
            {
                int debuffs = CountDebuffs(actor);
                score += Math.Min(debuffs, spell.CleanseSelfDebuffCount) * 45f * path.AiDefenseAndHealWeight;
            }

            if (spell.StripEnemyBuffCount > 0 && CountBuffs(target) > 0)
            {
                score += 70f * path.AiStatusAndControlWeight;
            }

            if (spell.CasterDefenseBuffRatio > 0f)
            {
                score += 40f * path.AiDefenseAndHealWeight;
            }

            if (spell.TargetDefenseDebuffRatio > 0f)
            {
                score += 45f * path.AiStatusAndControlWeight;
            }

            if (spell.TriggersMoveSkip || spell.TriggersForceFallback)
            {
                score += 65f * path.AiStatusAndControlWeight;
            }

            // 4. Self-damage caution (avoid suicide unless lethal)
            if (spell.SelfDamage > 0)
            {
                if (actor.CurrentHealth <= spell.SelfDamage)
                {
                    score -= 500f;
                }
                else
                {
                    score -= spell.SelfDamage * 0.45f * path.AiDefenseAndHealWeight;
                }
            }

            // 5. Energy reserve conservation using effective cost (respects Gambit -5 EN perk)
            int effectiveCost = actor.GetEffectiveEnergyCost(spell);
            int remainingEnergyAfter = actor.CurrentEnergy - effectiveCost;
            if (remainingEnergyAfter < path.AiPreferredEnergyReserve && expectedDamage < effectiveTargetHp)
            {
                float deficit = path.AiPreferredEnergyReserve - remainingEnergyAfter;
                score -= deficit * 1.4f;
            }

            // Small variance so AI matches stay varied
            score += _random.NextFloat01() * 6f;
            return score;
        }

        private static float EvaluateStatusCandidate(
            CombatantState actor,
            CombatantState target,
            StatusEffectSO status,
            StatusTargetType targetType,
            float applyChance,
            SpellSO spell)
        {
            if (status == null || applyChance <= 0f)
            {
                return 0f;
            }

            CombatantState recipient = targetType == StatusTargetType.Self ? actor : target;

            if (status.InstantCleanseDebuffCount > 0)
            {
                return Math.Min(CountDebuffs(recipient), status.InstantCleanseDebuffCount) * 45f;
            }

            bool alreadyActive = recipient.GetActiveStatus(status.StatusId) != null;
            float baseValue = alreadyActive ? 14f : 58f;

            if (status.PreventsAction) baseValue += 40f;
            if (status.DodgesNextAttack) baseValue = alreadyActive ? 5f : 72f;
            if (status.StackRule == StatusStackRule.StackIntensity && alreadyActive) baseValue = 45f;
            if (spell.SpeedPriorityBonus > 0) baseValue += 15f;

            return baseValue * Math.Min(1f, applyChance);
        }

        private static int CountDebuffs(CombatantState combatant)
        {
            int count = 0;
            for (int i = 0; i < combatant.ActiveStatuses.Count; i++)
            {
                if (!combatant.ActiveStatuses[i].IsExpired && combatant.ActiveStatuses[i].Definition.IsDebuff)
                {
                    count++;
                }
            }
            return count;
        }

        private static int CountBuffs(CombatantState combatant)
        {
            int count = 0;
            for (int i = 0; i < combatant.ActiveStatuses.Count; i++)
            {
                if (!combatant.ActiveStatuses[i].IsExpired && !combatant.ActiveStatuses[i].Definition.IsDebuff)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
