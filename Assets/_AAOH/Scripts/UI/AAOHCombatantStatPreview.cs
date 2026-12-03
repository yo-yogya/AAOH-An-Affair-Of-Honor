using System;
using AAOH.Data;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Read-only UI preview snapshot mirroring Master Specification CombatantState stat initialization
    /// without mutating ScriptableObjects or duplicating damage calculation rules.
    /// </summary>
    public readonly struct CombatantPreviewStats
    {
        public readonly int MaxHealth;
        public readonly int MaxEnergy;
        public readonly int AttackPower;
        public readonly int Defense;
        public readonly int Speed;
        public readonly int CritChancePercent;
        public readonly int EnergyRegenPerTurn;

        public CombatantPreviewStats(
            int maxHealth,
            int maxEnergy,
            int attackPower,
            int defense,
            int speed,
            int critChancePercent,
            int energyRegenPerTurn)
        {
            MaxHealth = maxHealth;
            MaxEnergy = maxEnergy;
            AttackPower = attackPower;
            Defense = defense;
            Speed = speed;
            CritChancePercent = critChancePercent;
            EnergyRegenPerTurn = energyRegenPerTurn;
        }
    }

    public static class AAOHCombatantStatPreview
    {
        public static CombatantPreviewStats Compute(
            CombatConfigSO config,
            GuildSO guild,
            CombatPathSO path,
            TerrainSO terrain)
        {
            if (config == null || guild == null || path == null)
            {
                return default;
            }

            int rawMaxHp = Math.Abs(path.MaxHealthPercentModifier) > 0.0001f
                ? (int)Math.Round(config.BaseMaxHealth * (1f + path.MaxHealthPercentModifier), MidpointRounding.AwayFromZero)
                : config.BaseMaxHealth + path.MaxHealthModifier;
            int maxHp = Math.Max(1, rawMaxHp);

            int maxEn = Math.Max(1, config.BaseMaxEnergy + path.MaxEnergyModifier);
            int regen = Math.Max(0, config.EnergyRegenPerTurn + path.EnergyRegenModifier +
                (terrain != null ? terrain.EndOfTurnEnergyRegenBonus : 0));

            int atk = Math.Max(1, Mathf.RoundToInt(config.BaseAttackPower * (1f + path.AttackPowerPercentModifier)));
            float terrainDefMult = terrain != null ? terrain.GlobalDefenseMultiplier : 1f;
            int def = Math.Max(0, Mathf.RoundToInt(config.BaseDefense * (1f + path.DefensePercentModifier) * terrainDefMult));

            float terrainSpdMult = terrain != null ? terrain.GlobalSpeedMultiplier : 1f;
            int spd = Math.Max(1, Mathf.RoundToInt(config.BaseSpeed * (1f + guild.SpeedPercentBonus) * terrainSpdMult));

            float terrainCrit = terrain != null ? terrain.GlobalCritChanceBonus : 0f;
            float crit = Mathf.Clamp01(config.BaseCritChance + path.CritChanceBonus + guild.CriticalChanceBonus + terrainCrit);

            return new CombatantPreviewStats(
                maxHp,
                maxEn,
                atk,
                def,
                spd,
                Mathf.RoundToInt(crit * 100f),
                regen);
        }

        public static Color GetElementColor(CombatElement element)
        {
            switch (CombatConfigSO.NormalizeElement(element))
            {
                case CombatElement.Fire:
                case CombatElement.Earth:
                    return new Color(0.95f, 0.42f, 0.16f, 1f);
                case CombatElement.Water:
                case CombatElement.Ice:
                    return new Color(0.22f, 0.72f, 0.98f, 1f);
                case CombatElement.Electric:
                case CombatElement.Wind:
                    return new Color(0.62f, 0.46f, 0.98f, 1f);
                case CombatElement.Light:
                    return new Color(0.96f, 0.84f, 0.34f, 1f);
                case CombatElement.Dark:
                    return new Color(0.68f, 0.32f, 0.78f, 1f);
                default:
                    return new Color(0.64f, 0.74f, 0.84f, 1f);
            }
        }

        public static string GetElementShortCode(CombatElement element)
        {
            switch (CombatConfigSO.NormalizeElement(element))
            {
                case CombatElement.Fire: return "FIR";
                case CombatElement.Earth: return "ERT";
                case CombatElement.Water: return "WTR";
                case CombatElement.Ice: return "ICE";
                case CombatElement.Electric: return "ELC";
                case CombatElement.Wind: return "WND";
                case CombatElement.Light: return "LGT";
                case CombatElement.Dark: return "DRK";
                default: return "ALL";
            }
        }
    }
}
