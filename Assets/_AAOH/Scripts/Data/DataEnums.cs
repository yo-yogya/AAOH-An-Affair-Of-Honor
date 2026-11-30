using System;

namespace AAOH.Data
{
    /// <summary>
    /// The five playable guilds in An Affair of Honor.
    /// </summary>
    public enum GuildType
    {
        Aqua = 0,
        Gambit = 1,
        HolyTrinity = 2,
        Magma = 3,
        Plasma = 4
    }

    /// <summary>
    /// The three tactical Combat Paths selectable before battle.
    /// </summary>
    public enum CombatPathType
    {
        Aggressive = 0,
        Balanced = 1,
        Defensive = 2
    }

    /// <summary>
    /// Canonical elemental affinities shared across spells, guilds, and terrains.
    /// Includes both Ground/Earth and Lightning/Electric aliases cleanly.
    /// </summary>
    public enum CombatElement
    {
        Fire = 0,
        Water = 1,
        Ice = 2,
        Lightning = 3,
        Wind = 4,
        Ground = 5,
        Grass = 6,
        Light = 7,
        Dark = 8,
        Null = 9,
        Earth = 10,
        Electric = 11
    }

    /// <summary>
    /// High-level functional role of a spell for UI presentation and AI decision weights.
    /// </summary>
    public enum SpellCategory
    {
        Damage = 0,
        Drain = 1,
        Control = 2,
        Buff = 3,
        Debuff = 4,
        Fallback = 5,
        Heal = 6,
        Shield = 7,
        Utility = 8
    }

    /// <summary>
    /// Spell power classification independent of cast tier.
    /// </summary>
    public enum DamageClass
    {
        Light = 0,
        Medium = 1,
        Heavy = 2,
        SuperHeavy = 3,
        Fallback = 4,
        Utility = 5
    }

    /// <summary>
    /// Spell complexity / execution tier.
    /// </summary>
    public enum SpellTier
    {
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3
    }

    /// <summary>
    /// Target recipient of a status effect attached to a spell.
    /// </summary>
    public enum StatusTargetType
    {
        Opponent = 0,
        Self = 1
    }

    /// <summary>
    /// Functional classification of a status effect.
    /// </summary>
    public enum StatusEffectCategory
    {
        DamageOverTime = 0,
        HealOverTime = 1,
        AccuracyDebuff = 2,
        OffensiveBuff = 3,
        DefensiveBuff = 4,
        Control = 5,
        SpeedAndCooldownDebuff = 6,
        VulnerabilityDebuff = 7,
        Shield = 8,
        EvasionBuff = 9,
        Cleanse = 10
    }

    /// <summary>
    /// When periodic tick effects (damage, heal, energy) execute during a turn or real-time battle.
    /// </summary>
    public enum StatusTickTiming
    {
        None = 0,
        OnTurnStart = 1,
        OnTurnEnd = 2,
        Instant = 3
    }

    /// <summary>
    /// Behavior when an already-active status effect is reapplied.
    /// </summary>
    public enum StatusStackRule
    {
        RefreshDuration = 0,
        StackIntensity = 1,
        StackDuration = 2,
        IgnoreIfActive = 3
    }

    /// <summary>
    /// Condition under which an active status effect expires or clears early.
    /// </summary>
    public enum StatusRemovalCondition
    {
        DurationExpiry = 0,
        OnTakeDamage = 1,
        OnActionTaken = 2,
        ManualOnly = 3,
        ImmediateAfterResolve = 4
    }

    /// <summary>
    /// Canonical arena terrains available in AAOH.
    /// </summary>
    public enum TerrainType
    {
        AncientBasin = 0,
        CelestialCourt = 1,
        FloodedTemple = 2,
        FrozenExpanse = 3,
        NullNexus = 4,
        Skyreach = 5,
        TempestSanctum = 6,
        UmbralHollow = 7,
        VerdantWilds = 8,
        VolcanicRuins = 9
    }

    /// <summary>
    /// Single elemental matchup entry used by CombatConfigSO.
    /// </summary>
    [Serializable]
    public struct ElementMatchupEntry
    {
        public CombatElement attackingElement;
        public CombatElement defendingElement;
        public float multiplier;

        public ElementMatchupEntry(CombatElement attacker, CombatElement defender, float value)
        {
            attackingElement = attacker;
            defendingElement = defender;
            multiplier = value;
        }
    }
}
