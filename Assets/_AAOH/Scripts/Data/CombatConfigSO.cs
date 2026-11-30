using System;
using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable configuration asset defining Master Spec Base Duelist Stats,
    /// Core Combat Formula multipliers, Energy/Real-Time tick cadence, and Elemental Matchups.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatConfig", menuName = "AAOH/Data/Combat Config", order = 0)]
    public sealed class CombatConfigSO : ScriptableObject
    {
        [Header("Base Duelist Stats")]
        [Min(1)] [SerializeField] private int baseMaxHealth = 1000;
        [Min(1)] [SerializeField] private int startingHealth = 1000;
        [Min(1)] [SerializeField] private int baseMaxEnergy = 100;
        [Min(0)] [SerializeField] private int startingEnergy = 100;
        [Min(0)] [SerializeField] private int energyRegenPerTurn = 25;
        [Min(0f)] [SerializeField] private float realTimeEnergyRegenPerSecond = 12f;
        [Min(1)] [SerializeField] private int baseAttackPower = 100;
        [Min(0)] [SerializeField] private int baseDefense = 50;
        [Min(1)] [SerializeField] private int baseSpeed = 100;
        [Range(0f, 1f)] [SerializeField] private float baseCritChance = 0.10f;
        [Min(1f)] [SerializeField] private float critDamageMultiplier = 1.50f;
        [Range(0f, 1f)] [SerializeField] private float baseAccuracy = 1.00f;

        [Header("Core Combat Formula Multipliers")]
        [Min(1f)] [SerializeField] private float guildMatchDamageMultiplier = 1.15f;
        [Min(1f)] [SerializeField] private float terrainBoostedDamageMultiplier = 1.20f;
        [Min(0.1f)] [SerializeField] private float terrainWeakenedDamageMultiplier = 0.85f;
        [Min(0.1f)] [SerializeField] private float statusTickIntervalSeconds = 1.5f;

        [Header("Turn & Round Timers")]
        [Min(1f)] [SerializeField] private float turnDurationSeconds = 20f;
        [Min(0f)] [SerializeField] private float roundTransitionDelaySeconds = 0.75f;
        [Min(0.1f)] [SerializeField] private float aiThinkDelaySeconds = 0.85f;
        [Min(1)] [SerializeField] private int maxRoundsPerMatch = 30;

        [Header("Accuracy Bounds & Legacy Formula Coefficients")]
        [Range(0f, 1f)] [SerializeField] private float baseMissChance = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float maxMissChance = 0.75f;
        [Min(0f)] [SerializeField] private float maxOffensiveBonusCap = 0.50f;
        [Min(0f)] [SerializeField] private float superEffectiveMultiplier = 1.25f;
        [Min(0f)] [SerializeField] private float neutralMultiplier = 1.00f;
        [Min(0f)] [SerializeField] private float resistedMultiplier = 0.80f;
        [SerializeField] private List<ElementMatchupEntry> elementalMatchups = new List<ElementMatchupEntry>();

        [Header("Special Mechanics (Bluff / Struggle)")]
        [Range(0f, 2f)] [SerializeField] private float bluffDamageScale = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float bluffBackfireChance = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float bluffBackfireSelfDamageRatio = 0.0f;

        // Master Spec Base Duelist Stats
        public int BaseMaxHealth => baseMaxHealth;
        public int StartingHealth => startingHealth;
        public int BaseMaxEnergy => baseMaxEnergy;
        public int StartingEnergy => startingEnergy;
        public int EnergyRegenPerTurn => energyRegenPerTurn;
        public float RealTimeEnergyRegenPerSecond => realTimeEnergyRegenPerSecond;
        public int BaseAttackPower => baseAttackPower;
        public int BaseDefense => baseDefense;
        public int BaseSpeed => baseSpeed;
        public float BaseCritChance => baseCritChance;
        public float CritDamageMultiplier => critDamageMultiplier;
        public float BaseAccuracy => baseAccuracy;

        // Core Formula Multipliers
        public float GuildMatchDamageMultiplier => guildMatchDamageMultiplier;
        public float TerrainBoostedDamageMultiplier => terrainBoostedDamageMultiplier;
        public float TerrainWeakenedDamageMultiplier => terrainWeakenedDamageMultiplier;
        public float StatusTickIntervalSeconds => statusTickIntervalSeconds;

        // Turn / Match Cadence
        public float TurnDurationSeconds => turnDurationSeconds;
        public float RoundTransitionDelaySeconds => roundTransitionDelaySeconds;
        public float AiThinkDelaySeconds => aiThinkDelaySeconds;
        public int MaxRoundsPerMatch => maxRoundsPerMatch;

        public float BaseMissChance => baseMissChance;
        public float MaxMissChance => maxMissChance;
        public float MaxOffensiveBonusCap => maxOffensiveBonusCap;
        public float SuperEffectiveMultiplier => superEffectiveMultiplier;
        public float NeutralMultiplier => neutralMultiplier;
        public float ResistedMultiplier => resistedMultiplier;
        public IReadOnlyList<ElementMatchupEntry> ElementalMatchups => elementalMatchups;

        public float BluffDamageScale => bluffDamageScale;
        public float BluffBackfireChance => bluffBackfireChance;
        public float BluffBackfireSelfDamageRatio => bluffBackfireSelfDamageRatio;

        /// <summary>
        /// Normalizes element aliases (Ground -> Earth, Lightning -> Electric).
        /// </summary>
        public static CombatElement NormalizeElement(CombatElement element)
        {
            switch (element)
            {
                case CombatElement.Ground:
                    return CombatElement.Earth;
                case CombatElement.Lightning:
                    return CombatElement.Electric;
                default:
                    return element;
            }
        }

        public float GetElementMultiplier(CombatElement attacker, CombatElement defender)
        {
            CombatElement normA = NormalizeElement(attacker);
            CombatElement normD = NormalizeElement(defender);

            if (elementalMatchups != null)
            {
                for (int i = 0; i < elementalMatchups.Count; i++)
                {
                    ElementMatchupEntry entry = elementalMatchups[i];
                    if ((entry.attackingElement == attacker || NormalizeElement(entry.attackingElement) == normA) &&
                        (entry.defendingElement == defender || NormalizeElement(entry.defendingElement) == normD))
                    {
                        return entry.multiplier;
                    }
                }
            }

            return neutralMultiplier;
        }

        public float GetSpellTypeMultiplier(SpellSO spell, CombatElement defenderElement)
        {
            if (spell == null)
            {
                return neutralMultiplier;
            }

            float primary = GetElementMultiplier(spell.PrimaryElement, defenderElement);
            if (!spell.HasSecondaryElement)
            {
                return primary;
            }

            float secondary = GetElementMultiplier(spell.SecondaryElement, defenderElement);
            return (primary + secondary) * 0.5f;
        }

        public static List<ElementMatchupEntry> CreateDefaultElementalMatchups(
            float superEffective = 1.25f,
            float resisted = 0.80f)
        {
            return new List<ElementMatchupEntry>
            {
                new ElementMatchupEntry(CombatElement.Fire, CombatElement.Grass, superEffective),
                new ElementMatchupEntry(CombatElement.Fire, CombatElement.Ice, superEffective),
                new ElementMatchupEntry(CombatElement.Fire, CombatElement.Fire, resisted),
                new ElementMatchupEntry(CombatElement.Fire, CombatElement.Water, resisted),

                new ElementMatchupEntry(CombatElement.Water, CombatElement.Fire, superEffective),
                new ElementMatchupEntry(CombatElement.Water, CombatElement.Earth, superEffective),
                new ElementMatchupEntry(CombatElement.Water, CombatElement.Water, resisted),
                new ElementMatchupEntry(CombatElement.Water, CombatElement.Grass, resisted),

                new ElementMatchupEntry(CombatElement.Wind, CombatElement.Grass, superEffective),
                new ElementMatchupEntry(CombatElement.Wind, CombatElement.Electric, resisted),

                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Grass, superEffective),
                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Wind, superEffective),
                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Earth, superEffective),
                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Fire, resisted),
                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Water, resisted),
                new ElementMatchupEntry(CombatElement.Ice, CombatElement.Ice, resisted),

                new ElementMatchupEntry(CombatElement.Electric, CombatElement.Water, superEffective),
                new ElementMatchupEntry(CombatElement.Electric, CombatElement.Wind, superEffective),
                new ElementMatchupEntry(CombatElement.Electric, CombatElement.Electric, resisted),
                new ElementMatchupEntry(CombatElement.Electric, CombatElement.Grass, resisted),

                new ElementMatchupEntry(CombatElement.Earth, CombatElement.Fire, superEffective),
                new ElementMatchupEntry(CombatElement.Earth, CombatElement.Electric, superEffective),
                new ElementMatchupEntry(CombatElement.Earth, CombatElement.Grass, resisted),

                new ElementMatchupEntry(CombatElement.Grass, CombatElement.Water, superEffective),
                new ElementMatchupEntry(CombatElement.Grass, CombatElement.Earth, superEffective),
                new ElementMatchupEntry(CombatElement.Grass, CombatElement.Fire, resisted),
                new ElementMatchupEntry(CombatElement.Grass, CombatElement.Grass, resisted),

                new ElementMatchupEntry(CombatElement.Light, CombatElement.Dark, superEffective),
                new ElementMatchupEntry(CombatElement.Light, CombatElement.Light, resisted),
                new ElementMatchupEntry(CombatElement.Dark, CombatElement.Light, superEffective),
                new ElementMatchupEntry(CombatElement.Dark, CombatElement.Dark, resisted)
            };
        }

        public static CombatConfigSO CreateTransient(
            int baseMaxHealth = 1000,
            int startingHealth = 1000,
            int baseMaxEnergy = 100,
            int startingEnergy = 100,
            int energyRegenPerTurn = 25,
            float turnDurationSeconds = 20f,
            float roundTransitionDelaySeconds = 0.75f,
            float aiThinkDelaySeconds = 0.85f,
            int maxRoundsPerMatch = 30,
            List<ElementMatchupEntry> matchups = null,
            int baseAttackPower = 100,
            int baseDefense = 50,
            int baseSpeed = 100,
            float baseCritChance = 0.10f,
            float critDamageMultiplier = 1.50f,
            float baseAccuracy = 1.00f)
        {
            var instance = CreateInstance<CombatConfigSO>();
            instance.baseMaxHealth = Mathf.Max(1, baseMaxHealth);
            instance.startingHealth = Mathf.Clamp(startingHealth, 1, instance.baseMaxHealth);
            instance.baseMaxEnergy = Mathf.Max(1, baseMaxEnergy);
            instance.startingEnergy = Mathf.Clamp(startingEnergy, 0, instance.baseMaxEnergy);
            instance.energyRegenPerTurn = Mathf.Max(0, energyRegenPerTurn);
            instance.baseAttackPower = Mathf.Max(1, baseAttackPower);
            instance.baseDefense = Mathf.Max(0, baseDefense);
            instance.baseSpeed = Mathf.Max(1, baseSpeed);
            instance.baseCritChance = Mathf.Clamp01(baseCritChance);
            instance.critDamageMultiplier = Mathf.Max(1f, critDamageMultiplier);
            instance.baseAccuracy = Mathf.Clamp01(baseAccuracy);
            instance.turnDurationSeconds = Mathf.Max(1f, turnDurationSeconds);
            instance.roundTransitionDelaySeconds = Mathf.Max(0f, roundTransitionDelaySeconds);
            instance.aiThinkDelaySeconds = Mathf.Max(0.1f, aiThinkDelaySeconds);
            instance.maxRoundsPerMatch = Mathf.Max(1, maxRoundsPerMatch);
            instance.elementalMatchups = matchups ?? CreateDefaultElementalMatchups();
            return instance;
        }
    }
}
