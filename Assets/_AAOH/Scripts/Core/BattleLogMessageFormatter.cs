using System;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Pure C# FireRed-style message formatter turning recorded CombatLogEntry events
    /// into localized/editable template strings from BattleLogConfigSO.
    /// </summary>
    public static class BattleLogMessageFormatter
    {
        public static string FormatCombatantName(BattleLogConfigSO config, CombatantId id, string rawDisplayName)
        {
            BattleLogConfigSO cfg = config != null ? config : BattleLogConfigSO.CreateTransient();
            string cleaned = NormalizeCombatantBaseName(cfg, id, rawDisplayName);
            if (cfg.UppercaseNamesAndMoves)
            {
                cleaned = cleaned.ToUpperInvariant();
            }

            if (id == CombatantId.Opponent)
            {
                string prefix = cfg.FoePrefix ?? "Foe ";
                if (!string.IsNullOrEmpty(prefix) && !cleaned.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return prefix + cleaned;
                }
            }

            return cleaned;
        }

        public static string FormatMoveName(BattleLogConfigSO config, SpellSO spell)
        {
            if (spell == null)
            {
                return string.Empty;
            }

            BattleLogConfigSO cfg = config != null ? config : BattleLogConfigSO.CreateTransient();
            string move = string.IsNullOrWhiteSpace(spell.DisplayName) ? spell.SpellId : spell.DisplayName;
            return cfg.UppercaseNamesAndMoves ? move.ToUpperInvariant() : move;
        }

        public static string FormatEntry(BattleLogConfigSO config, CombatLogEntry entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            BattleLogConfigSO cfg = config != null ? config : BattleLogConfigSO.CreateTransient();
            ref readonly BattleLogMessageTable t = ref cfg.Messages;

            string actor = FormatCombatantName(cfg, entry.ActorId, entry.ActorDisplayName);
            string target = FormatCombatantName(cfg, entry.TargetId, entry.TargetDisplayName);
            string move = FormatMoveName(cfg, entry.ResolvedSpell != null ? entry.ResolvedSpell : entry.RequestedSpell);
            string effect = entry.StatusEffect != null ? entry.StatusEffect.DisplayName : "status effect";
            string stat = string.IsNullOrWhiteSpace(entry.StatName) ? "Defense" : entry.StatName;
            string terrain = string.IsNullOrWhiteSpace(entry.TerrainName) ? "Terrain" : entry.TerrainName;

            string template;
            switch (entry.Kind)
            {
                case CombatLogEventKind.MoveUsed:
                    move = FormatMoveName(cfg, entry.RequestedSpell != null ? entry.RequestedSpell : entry.ResolvedSpell);
                    template = t.moveUsedTemplate;
                    break;

                case CombatLogEventKind.BluffBecameMove:
                    move = FormatMoveName(cfg, entry.ResolvedSpell);
                    template = t.bluffBecameMoveTemplate;
                    break;

                case CombatLogEventKind.Miss:
                    template = t.missTemplate;
                    break;

                case CombatLogEventKind.NoEffect:
                    template = t.noEffectTemplate;
                    break;

                case CombatLogEventKind.MoveFailed:
                    template = t.moveFailedTemplate;
                    break;

                case CombatLogEventKind.CriticalHit:
                    template = t.criticalHitTemplate;
                    break;

                case CombatLogEventKind.Effectiveness:
                    if (entry.TypeEffectiveness >= cfg.SuperEffectiveMinMultiplier)
                    {
                        template = t.superEffectiveTemplate;
                    }
                    else if (entry.TypeEffectiveness <= cfg.NotVeryEffectiveMaxMultiplier)
                    {
                        template = t.notVeryEffectiveTemplate;
                    }
                    else
                    {
                        return string.Empty;
                    }
                    break;

                case CombatLogEventKind.ShieldAbsorbedAll:
                    template = t.shieldAbsorbedTemplate;
                    break;

                case CombatLogEventKind.ShieldGranted:
                    template = t.shieldGrantedTemplate;
                    break;

                case CombatLogEventKind.ThornsDamage:
                    template = t.thornsDamageTemplate;
                    break;

                case CombatLogEventKind.SelfRecoilDamage:
                    template = t.recoilDamageTemplate;
                    break;

                case CombatLogEventKind.HealApplied:
                case CombatLogEventKind.StatusTickHeal:
                    template = t.healTemplate;
                    break;

                case CombatLogEventKind.StatusInflicted:
                    template = ResolveStatusInflictedTemplate(t, entry.StatusEffect);
                    break;

                case CombatLogEventKind.StatusAlreadyActive:
                    template = ResolveStatusAlreadyHasTemplate(t, entry.StatusEffect);
                    break;

                case CombatLogEventKind.StatusTickDamage:
                    template = ResolveStatusTickTemplate(t, entry.StatusEffect);
                    break;

                case CombatLogEventKind.StatusTickFumble:
                    template = t.shockFumbleTemplate;
                    break;

                case CombatLogEventKind.StatusCured:
                    template = ResolveStatusCuredTemplate(t, entry.StatusEffect);
                    break;

                case CombatLogEventKind.StatusDispelled:
                    template = t.genericStatusDispelledTemplate;
                    break;

                case CombatLogEventKind.StatusExpired:
                    if (entry.StatusEffect != null &&
                        string.Equals(entry.StatusEffect.StatusId, "FREEZE", StringComparison.OrdinalIgnoreCase))
                    {
                        template = t.freezeBrokenTemplate;
                    }
                    else
                    {
                        template = t.effectExpiredTemplate;
                    }
                    break;

                case CombatLogEventKind.StatChanged:
                    if (entry.StatAtCap)
                    {
                        template = entry.StatStageDelta >= 0 ? t.statMaxedTemplate : t.statMinnedTemplate;
                    }
                    else if (entry.StatStageDelta >= 2)
                    {
                        template = t.statSharplyRoseTemplate;
                    }
                    else if (entry.StatStageDelta >= 1)
                    {
                        template = t.statRoseTemplate;
                    }
                    else if (entry.StatStageDelta <= -2)
                    {
                        template = t.statHarshlyFellTemplate;
                    }
                    else
                    {
                        template = t.statFellTemplate;
                    }
                    break;

                case CombatLogEventKind.ActionPrevented:
                    if (entry.StatusEffect != null &&
                        string.Equals(entry.StatusEffect.StatusId, "FREEZE", StringComparison.OrdinalIgnoreCase))
                    {
                        template = t.preventedMoveFrozenTemplate;
                    }
                    else
                    {
                        template = t.preventedMoveGenericTemplate;
                    }
                    break;

                case CombatLogEventKind.TerrainHeal:
                    template = t.terrainHealTemplate;
                    break;

                case CombatLogEventKind.TerrainHazard:
                    template = t.terrainHazardTemplate;
                    break;

                case CombatLogEventKind.EnergyGained:
                    template = t.energyGainedTemplate;
                    break;

                case CombatLogEventKind.BluffBackfire:
                    template = t.bluffBackfireTemplate;
                    break;

                case CombatLogEventKind.Faint:
                    template = t.faintTemplate;
                    break;

                case CombatLogEventKind.TargetDamaged:
                case CombatLogEventKind.None:
                default:
                    return string.Empty;
            }

            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            return template
                .Replace("{A}", actor)
                .Replace("{T}", target)
                .Replace("{MOVE}", move)
                .Replace("{EFFECT}", effect)
                .Replace("{STAT}", stat)
                .Replace("{TERRAIN}", terrain)
                .Replace("{AMOUNT}", entry.Amount.ToString());
        }

        private static string ResolveStatusInflictedTemplate(in BattleLogMessageTable t, StatusEffectSO status)
        {
            if (status == null) return t.genericStatusInflictedTemplate;
            switch (status.StatusId?.ToUpperInvariant())
            {
                case "BURN": return t.burnInflictedTemplate;
                case "FREEZE": return t.freezeInflictedTemplate;
                case "CHILL": return t.chillInflictedTemplate;
                case "SHOCK": return t.shockInflictedTemplate;
                case "BLIND": return t.blindInflictedTemplate;
                case "SUFFOCATE": return t.suffocateInflictedTemplate;
                case "ROOT": return t.rootInflictedTemplate;
                case "BLUFF": return t.bluffReadyTemplate;
                case "FIRE_CLOAK": return t.fireCloakTemplate;
                case "PURIFY": return t.purifyCleanseTemplate;
                default: return t.genericStatusInflictedTemplate;
            }
        }

        private static string ResolveStatusAlreadyHasTemplate(in BattleLogMessageTable t, StatusEffectSO status)
        {
            if (status == null) return t.genericStatusAlreadyHasTemplate;
            switch (status.StatusId?.ToUpperInvariant())
            {
                case "BURN": return t.burnAlreadyHasTemplate;
                case "FREEZE": return t.freezeAlreadyHasTemplate;
                case "CHILL": return t.chillAlreadyHasTemplate;
                case "SHOCK": return t.shockAlreadyHasTemplate;
                case "BLIND": return t.blindAlreadyHasTemplate;
                case "SUFFOCATE": return t.suffocateAlreadyHasTemplate;
                case "ROOT": return t.rootAlreadyHasTemplate;
                default: return t.genericStatusAlreadyHasTemplate;
            }
        }

        private static string ResolveStatusTickTemplate(in BattleLogMessageTable t, StatusEffectSO status)
        {
            if (status == null) return t.genericStatusTickTemplate;
            switch (status.StatusId?.ToUpperInvariant())
            {
                case "BURN": return t.burnTickTemplate;
                case "SUFFOCATE": return t.suffocateTickTemplate;
                default: return t.genericStatusTickTemplate;
            }
        }

        private static string ResolveStatusCuredTemplate(in BattleLogMessageTable t, StatusEffectSO status)
        {
            if (status == null) return t.genericStatusCuredTemplate;
            switch (status.StatusId?.ToUpperInvariant())
            {
                case "BURN": return t.burnCuredTemplate;
                case "FREEZE": return t.freezeBrokenTemplate;
                default: return t.genericStatusCuredTemplate;
            }
        }

        private static string NormalizeCombatantBaseName(BattleLogConfigSO cfg, CombatantId id, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return id == CombatantId.Opponent ? cfg.FallbackFoeName : "Player";
            }

            string trimmed = raw.Trim();
            if (!cfg.SimplifyDefaultCombatantLabels)
            {
                return trimmed;
            }

            if (id == CombatantId.Opponent)
            {
                // Avoid redundant "Foe OPPONENT (AQUA)" from MatchSetup's auto-label
                if (trimmed.StartsWith("Opponent (", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith(")"))
                {
                    string inner = trimmed.Substring(10, trimmed.Length - 11).Trim();
                    return string.IsNullOrEmpty(inner) ? cfg.FallbackFoeName : inner;
                }

                if (string.Equals(trimmed, "Opponent", StringComparison.OrdinalIgnoreCase))
                {
                    return cfg.FallbackFoeName;
                }
            }
            else if (id == CombatantId.Player)
            {
                if (trimmed.StartsWith("Player (", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith(")"))
                {
                    string inner = trimmed.Substring(8, trimmed.Length - 9).Trim();
                    return string.IsNullOrEmpty(inner) ? "Player" : inner;
                }
            }

            return trimmed;
        }
    }
}
