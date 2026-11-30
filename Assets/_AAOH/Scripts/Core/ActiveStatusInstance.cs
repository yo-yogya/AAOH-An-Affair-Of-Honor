using System;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Aggregated combat modifiers computed from a combatant's active status effects.
    /// </summary>
    public readonly struct StatusModifierSnapshot
    {
        public readonly float OutgoingDamageMultiplier;
        public readonly float IncomingDamageMultiplier;
        public readonly float AdditiveMissChance;
        public readonly bool PreventsAction;
        public readonly bool ForcesFallback;

        public readonly float HealingReceivedMultiplier;
        public readonly float SpeedMultiplier;
        public readonly float DefenseMultiplier;
        public readonly int CooldownDeltaTurns;
        public readonly float AccuracyDelta;
        public readonly bool DisablesEvasion;
        public readonly bool DodgesNextAttack;
        public readonly float IncomingHitBreakMultiplier;
        public readonly float ElectricDamageTakenMultiplier;
        public readonly float FumbleChance;
        public readonly int FumbleEnergyLoss;
        public readonly int ReactiveThornsDamage;

        public StatusModifierSnapshot(
            float outgoingDamageMultiplier,
            float incomingDamageMultiplier,
            float additiveMissChance,
            bool preventsAction,
            bool forcesFallback)
            : this(
                outgoingDamageMultiplier,
                incomingDamageMultiplier,
                additiveMissChance,
                preventsAction,
                forcesFallback,
                1f,
                1f,
                1f,
                0,
                0f,
                false,
                false,
                1f,
                1f,
                0f,
                0,
                0)
        {
        }

        public StatusModifierSnapshot(
            float outgoingDamageMultiplier,
            float incomingDamageMultiplier,
            float additiveMissChance,
            bool preventsAction,
            bool forcesFallback,
            float healingReceivedMultiplier,
            float speedMultiplier,
            float defenseMultiplier,
            int cooldownDeltaTurns,
            float accuracyDelta,
            bool disablesEvasion,
            bool dodgesNextAttack,
            float incomingHitBreakMultiplier,
            float electricDamageTakenMultiplier,
            float fumbleChance,
            int fumbleEnergyLoss,
            int reactiveThornsDamage)
        {
            OutgoingDamageMultiplier = outgoingDamageMultiplier;
            IncomingDamageMultiplier = incomingDamageMultiplier;
            AdditiveMissChance = additiveMissChance;
            PreventsAction = preventsAction;
            ForcesFallback = forcesFallback;
            HealingReceivedMultiplier = healingReceivedMultiplier;
            SpeedMultiplier = speedMultiplier;
            DefenseMultiplier = defenseMultiplier;
            CooldownDeltaTurns = cooldownDeltaTurns;
            AccuracyDelta = accuracyDelta;
            DisablesEvasion = disablesEvasion;
            DodgesNextAttack = dodgesNextAttack;
            IncomingHitBreakMultiplier = incomingHitBreakMultiplier;
            ElectricDamageTakenMultiplier = electricDamageTakenMultiplier;
            FumbleChance = fumbleChance;
            FumbleEnergyLoss = fumbleEnergyLoss;
            ReactiveThornsDamage = reactiveThornsDamage;
        }
    }

    /// <summary>
    /// Lightweight runtime defense buff/debuff applied directly by spells (e.g. Sprout +15% DEF, Volcanic Asteroid -15% DEF).
    /// </summary>
    public sealed class TemporaryStatModifier
    {
        public string SourceTag { get; }
        public float DefenseDeltaRatio { get; }
        public int RemainingTurns { get; private set; }
        public float RemainingSeconds { get; private set; }

        public bool IsExpired => RemainingTurns <= 0;

        public TemporaryStatModifier(string sourceTag, float defenseDeltaRatio, int durationTurns, float tickIntervalSeconds = 1.5f)
        {
            SourceTag = sourceTag ?? string.Empty;
            DefenseDeltaRatio = defenseDeltaRatio;
            RemainingTurns = Math.Max(1, durationTurns);
            float interval = tickIntervalSeconds > 0.05f ? tickIntervalSeconds : 1.5f;
            RemainingSeconds = RemainingTurns * interval;
        }

        public void DecrementTurn(float tickIntervalSeconds = 1.5f)
        {
            if (RemainingTurns > 0)
            {
                RemainingTurns--;
                float interval = tickIntervalSeconds > 0.05f ? tickIntervalSeconds : 1.5f;
                RemainingSeconds = RemainingTurns * interval;
            }
        }

        public void TickSeconds(float deltaSeconds, float tickIntervalSeconds = 1.5f)
        {
            if (deltaSeconds <= 0f || RemainingTurns <= 0) return;

            RemainingSeconds = Math.Max(0f, RemainingSeconds - deltaSeconds);
            float interval = tickIntervalSeconds > 0.05f ? tickIntervalSeconds : 1.5f;
            RemainingTurns = RemainingSeconds <= 0.0001f ? 0 : (int)Math.Ceiling(RemainingSeconds / interval);
        }
    }

    /// <summary>
    /// Mutable runtime wrapper around an immutable StatusEffectSO definition.
    /// Tracks stacks, turn duration, and real-time tick intervals without modifying ScriptableObject assets.
    /// </summary>
    public sealed class ActiveStatusInstance
    {
        public StatusEffectSO Definition { get; }
        public CombatantId SourceCombatant { get; private set; }
        public int Stacks { get; private set; }
        public int RemainingTurns { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float SecondsUntilNextTick { get; private set; }
        public float TickIntervalSeconds { get; }

        public bool IsExpired => RemainingTurns <= 0;

        public ActiveStatusInstance(StatusEffectSO definition, CombatantId sourceCombatant)
            : this(definition, sourceCombatant, 0, 1, 1.5f)
        {
        }

        public ActiveStatusInstance(
            StatusEffectSO definition,
            CombatantId sourceCombatant,
            int durationTurnsOverride,
            int initialStacks = 1,
            float tickIntervalSeconds = 1.5f)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            SourceCombatant = sourceCombatant;

            int maxStacks = Math.Max(1, definition.MaxStacks);
            Stacks = Math.Max(1, Math.Min(maxStacks, initialStacks));

            int effectiveTurns = durationTurnsOverride > 0
                ? durationTurnsOverride
                : Math.Max(1, definition.BaseDurationTurns);
            RemainingTurns = effectiveTurns;

            float defInterval = definition.RealTimeTickIntervalSeconds > 0.05f
                ? definition.RealTimeTickIntervalSeconds
                : tickIntervalSeconds;
            TickIntervalSeconds = defInterval > 0.05f ? defInterval : 1.5f;
            RemainingSeconds = RemainingTurns * TickIntervalSeconds;
            SecondsUntilNextTick = TickIntervalSeconds;
        }

        /// <summary>
        /// Applies the configured stack rule when the same status effect is re-inflicted.
        /// Returns true if duration or stack count changed.
        /// </summary>
        public bool Reapply(CombatantId sourceCombatant)
        {
            return Reapply(sourceCombatant, 0, 1);
        }

        public bool Reapply(CombatantId sourceCombatant, int durationTurnsOverride, int stacksToAdd = 1)
        {
            SourceCombatant = sourceCombatant;
            int effectiveTurns = durationTurnsOverride > 0
                ? durationTurnsOverride
                : Math.Max(1, Definition.BaseDurationTurns);

            switch (Definition.StackRule)
            {
                case StatusStackRule.RefreshDuration:
                    RemainingTurns = Math.Max(RemainingTurns, effectiveTurns);
                    RemainingSeconds = RemainingTurns * TickIntervalSeconds;
                    return true;

                case StatusStackRule.StackIntensity:
                    int maxStacks = Math.Max(1, Definition.MaxStacks);
                    int toAdd = Math.Max(1, stacksToAdd);
                    Stacks = Math.Min(maxStacks, Stacks + toAdd);
                    RemainingTurns = Math.Max(RemainingTurns, effectiveTurns);
                    RemainingSeconds = RemainingTurns * TickIntervalSeconds;
                    return true;

                case StatusStackRule.StackDuration:
                    RemainingTurns += effectiveTurns;
                    RemainingSeconds = RemainingTurns * TickIntervalSeconds;
                    return true;

                case StatusStackRule.IgnoreIfActive:
                default:
                    return false;
            }
        }

        public void DecrementTurn()
        {
            if (RemainingTurns > 0)
            {
                RemainingTurns--;
                RemainingSeconds = RemainingTurns * TickIntervalSeconds;
            }
        }

        /// <summary>
        /// Advances real-time countdown and returns the number of 1.5s status ticks triggered during deltaSeconds.
        /// </summary>
        public int AdvanceRealTime(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || RemainingTurns <= 0)
            {
                return 0;
            }

            RemainingSeconds = Math.Max(0f, RemainingSeconds - deltaSeconds);
            SecondsUntilNextTick -= deltaSeconds;

            int ticks = 0;
            while (SecondsUntilNextTick <= 0.0001f && RemainingTurns > 0)
            {
                ticks++;
                RemainingTurns--;
                SecondsUntilNextTick += TickIntervalSeconds;
            }

            if (RemainingSeconds <= 0.0001f)
            {
                RemainingSeconds = 0f;
                RemainingTurns = 0;
            }

            return ticks;
        }

        public void ForceExpire()
        {
            RemainingTurns = 0;
            RemainingSeconds = 0f;
        }
    }
}
