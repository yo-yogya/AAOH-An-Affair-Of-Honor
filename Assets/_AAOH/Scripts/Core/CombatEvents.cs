using System;
using AAOH.Data;

namespace AAOH.Core
{
    public enum CombatantId
    {
        Player = 0,
        Opponent = 1
    }

    public enum BattleOutcome
    {
        InProgress = 0,
        PlayerVictory = 1,
        OpponentVictory = 2,
        Draw = 3
    }

    public enum CombatPacingMode
    {
        TurnBased = 0,
        RealTime = 1
    }

    public enum StatusRemovalReason
    {
        Expired = 0,
        TriggeredClear = 1,
        MatchEnded = 2,
        Cleansed = 3,
        Dispelled = 4
    }

    public readonly struct BattleStartedEvent
    {
        public readonly TerrainSO Terrain;
        public readonly GuildSO PlayerGuild;
        public readonly CombatPathSO PlayerPath;
        public readonly int PlayerMaxHealth;
        public readonly int PlayerMaxEnergy;
        public readonly GuildSO OpponentGuild;
        public readonly CombatPathSO OpponentPath;
        public readonly int OpponentMaxHealth;
        public readonly int OpponentMaxEnergy;
        public readonly CombatPacingMode PacingMode;

        public BattleStartedEvent(
            TerrainSO terrain,
            GuildSO playerGuild,
            CombatPathSO playerPath,
            int playerMaxHealth,
            int playerMaxEnergy,
            GuildSO opponentGuild,
            CombatPathSO opponentPath,
            int opponentMaxHealth,
            int opponentMaxEnergy,
            CombatPacingMode pacingMode = CombatPacingMode.TurnBased)
        {
            Terrain = terrain;
            PlayerGuild = playerGuild;
            PlayerPath = playerPath;
            PlayerMaxHealth = playerMaxHealth;
            PlayerMaxEnergy = playerMaxEnergy;
            OpponentGuild = opponentGuild;
            OpponentPath = opponentPath;
            OpponentMaxHealth = opponentMaxHealth;
            OpponentMaxEnergy = opponentMaxEnergy;
            PacingMode = pacingMode;
        }
    }

    public readonly struct TurnChangedEvent
    {
        public readonly int RoundNumber;
        public readonly int TurnNumber;
        public readonly CombatantId ActiveCombatant;
        public readonly CombatantId WaitingCombatant;
        public readonly float TurnDurationSeconds;
        public readonly int ActiveEnergy;
        public readonly int ActiveMaxEnergy;

        public TurnChangedEvent(
            int roundNumber,
            int turnNumber,
            CombatantId activeCombatant,
            CombatantId waitingCombatant,
            float turnDurationSeconds,
            int activeEnergy,
            int activeMaxEnergy)
        {
            RoundNumber = roundNumber;
            TurnNumber = turnNumber;
            ActiveCombatant = activeCombatant;
            WaitingCombatant = waitingCombatant;
            TurnDurationSeconds = turnDurationSeconds;
            ActiveEnergy = activeEnergy;
            ActiveMaxEnergy = activeMaxEnergy;
        }
    }

    public readonly struct SpellCastEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Caster;
        public readonly CombatantId Target;
        public readonly SpellSO RequestedSpell;
        public readonly SpellSO ResolvedSpell;
        public readonly int EnergySpent;
        public readonly bool DidMiss;
        public readonly bool WasBluffTriggered;
        public readonly bool WasCritical;

        public SpellCastEvent(
            int roundNumber,
            CombatantId caster,
            CombatantId target,
            SpellSO requestedSpell,
            SpellSO resolvedSpell,
            int energySpent,
            bool didMiss,
            bool wasBluffTriggered,
            bool wasCritical)
        {
            RoundNumber = roundNumber;
            Caster = caster;
            Target = target;
            RequestedSpell = requestedSpell;
            ResolvedSpell = resolvedSpell;
            EnergySpent = energySpent;
            DidMiss = didMiss;
            WasBluffTriggered = wasBluffTriggered;
            WasCritical = wasCritical;
        }
    }

    public readonly struct DamageDealtEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Attacker;
        public readonly CombatantId Defender;
        public readonly SpellSO SourceSpell;
        public readonly int DamageAmount;
        public readonly bool IsCritical;
        public readonly float TypeEffectiveness;
        public readonly int DefenderHealthAfter;
        public readonly int DefenderMaxHealth;
        public readonly bool IsSelfDamage;
        public readonly int ShieldAbsorbed;

        public DamageDealtEvent(
            int roundNumber,
            CombatantId attacker,
            CombatantId defender,
            SpellSO sourceSpell,
            int damageAmount,
            bool isCritical,
            float typeEffectiveness,
            int defenderHealthAfter,
            int defenderMaxHealth,
            bool isSelfDamage = false,
            int shieldAbsorbed = 0)
        {
            RoundNumber = roundNumber;
            Attacker = attacker;
            Defender = defender;
            SourceSpell = sourceSpell;
            DamageAmount = damageAmount;
            IsCritical = isCritical;
            TypeEffectiveness = typeEffectiveness;
            DefenderHealthAfter = defenderHealthAfter;
            DefenderMaxHealth = defenderMaxHealth;
            IsSelfDamage = isSelfDamage;
            ShieldAbsorbed = shieldAbsorbed;
        }
    }

    public readonly struct HealAppliedEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Target;
        public readonly SpellSO SourceSpell;
        public readonly int HealAmount;
        public readonly int HealthAfter;
        public readonly int MaxHealth;

        public HealAppliedEvent(
            int roundNumber,
            CombatantId target,
            SpellSO sourceSpell,
            int healAmount,
            int healthAfter,
            int maxHealth)
        {
            RoundNumber = roundNumber;
            Target = target;
            SourceSpell = sourceSpell;
            HealAmount = healAmount;
            HealthAfter = healthAfter;
            MaxHealth = maxHealth;
        }
    }

    public readonly struct StatusAppliedEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Target;
        public readonly CombatantId SourceCombatant;
        public readonly StatusEffectSO StatusEffect;
        public readonly int Stacks;
        public readonly int RemainingTurns;
        public readonly bool WasRefreshed;

        public StatusAppliedEvent(
            int roundNumber,
            CombatantId target,
            CombatantId sourceCombatant,
            StatusEffectSO statusEffect,
            int stacks,
            int remainingTurns,
            bool wasRefreshed)
        {
            RoundNumber = roundNumber;
            Target = target;
            SourceCombatant = sourceCombatant;
            StatusEffect = statusEffect;
            Stacks = stacks;
            RemainingTurns = remainingTurns;
            WasRefreshed = wasRefreshed;
        }
    }

    public readonly struct StatusTickedEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Target;
        public readonly StatusEffectSO StatusEffect;
        public readonly int DamageDealt;
        public readonly int HealAmount;
        public readonly int EnergyDelta;
        public readonly int RemainingTurnsAfter;

        public StatusTickedEvent(
            int roundNumber,
            CombatantId target,
            StatusEffectSO statusEffect,
            int damageDealt,
            int healAmount,
            int energyDelta,
            int remainingTurnsAfter)
        {
            RoundNumber = roundNumber;
            Target = target;
            StatusEffect = statusEffect;
            DamageDealt = damageDealt;
            HealAmount = healAmount;
            EnergyDelta = energyDelta;
            RemainingTurnsAfter = remainingTurnsAfter;
        }
    }

    public readonly struct StatusExpiredEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Target;
        public readonly StatusEffectSO StatusEffect;
        public readonly StatusRemovalReason Reason;

        public StatusExpiredEvent(
            int roundNumber,
            CombatantId target,
            StatusEffectSO statusEffect,
            StatusRemovalReason reason)
        {
            RoundNumber = roundNumber;
            Target = target;
            StatusEffect = statusEffect;
            Reason = reason;
        }
    }

    public readonly struct ActionSkippedEvent
    {
        public readonly int RoundNumber;
        public readonly CombatantId Combatant;
        public readonly string Reason;

        public ActionSkippedEvent(int roundNumber, CombatantId combatant, string reason)
        {
            RoundNumber = roundNumber;
            Combatant = combatant;
            Reason = reason ?? string.Empty;
        }
    }

    public readonly struct VitalsChangedEvent
    {
        public readonly CombatantId Combatant;
        public readonly int Health;
        public readonly int MaxHealth;
        public readonly int Energy;
        public readonly int MaxEnergy;
        public readonly int Shield;
        public readonly int MaxShield;

        public VitalsChangedEvent(
            CombatantId combatant,
            int health,
            int maxHealth,
            int energy,
            int maxEnergy,
            int shield = 0,
            int maxShield = 0)
        {
            Combatant = combatant;
            Health = health;
            MaxHealth = maxHealth;
            Energy = energy;
            MaxEnergy = maxEnergy;
            Shield = shield;
            MaxShield = maxShield;
        }
    }

    public readonly struct PacingModeChangedEvent
    {
        public readonly CombatPacingMode PacingMode;

        public PacingModeChangedEvent(CombatPacingMode pacingMode)
        {
            PacingMode = pacingMode;
        }
    }

    public readonly struct BattleEndedEvent
    {
        public readonly BattleOutcome Outcome;
        public readonly CombatantId? Winner;
        public readonly int TotalRounds;
        public readonly int TotalTurns;
        public readonly string EndReason;
        public readonly int PlayerFinalHealth;
        public readonly int OpponentFinalHealth;

        public BattleEndedEvent(
            BattleOutcome outcome,
            CombatantId? winner,
            int totalRounds,
            int totalTurns,
            string endReason,
            int playerFinalHealth,
            int opponentFinalHealth)
        {
            Outcome = outcome;
            Winner = winner;
            TotalRounds = totalRounds;
            TotalTurns = totalTurns;
            EndReason = endReason ?? string.Empty;
            PlayerFinalHealth = playerFinalHealth;
            OpponentFinalHealth = opponentFinalHealth;
        }
    }

    public readonly struct HitFxDispatchInfo
    {
        public readonly CombatantId Attacker;
        public readonly CombatantId Defender;
        public readonly SpellSO ResolvedSpell;
        public readonly int DamageDealt;
        public readonly int ShieldAbsorbed;
        public readonly int DefenderMaxHealth;
        public readonly bool IsCritical;

        public HitFxDispatchInfo(
            CombatantId attacker,
            CombatantId defender,
            SpellSO resolvedSpell,
            int damageDealt,
            int shieldAbsorbed,
            int defenderMaxHealth,
            bool isCritical)
        {
            Attacker = attacker;
            Defender = defender;
            ResolvedSpell = resolvedSpell;
            DamageDealt = damageDealt;
            ShieldAbsorbed = shieldAbsorbed;
            DefenderMaxHealth = defenderMaxHealth;
            IsCritical = isCritical;
        }
    }

    /// <summary>
    /// Pure C# per-match event bus isolating combat broadcasts from UI, Audio, VFX, and AR listeners.
    /// </summary>
    public sealed class CombatEventBus
    {
        public event Action<BattleStartedEvent> OnBattleStarted;
        public event Action<TurnChangedEvent> OnTurnChanged;
        public event Action<SpellCastEvent> OnSpellCast;
        public event Action<DamageDealtEvent> OnDamageDealt;
        public event Action<HealAppliedEvent> OnHealApplied;
        public event Action<StatusAppliedEvent> OnStatusApplied;
        public event Action<StatusTickedEvent> OnStatusTicked;
        public event Action<StatusExpiredEvent> OnStatusExpired;
        public event Action<ActionSkippedEvent> OnActionSkipped;
        public event Action<VitalsChangedEvent> OnVitalsChanged;
        public event Action<BattleEndedEvent> OnBattleEnded;
        public event Action<PacingModeChangedEvent> OnPacingModeChanged;

        public void PublishBattleStarted(in BattleStartedEvent evt) => OnBattleStarted?.Invoke(evt);
        public void PublishTurnChanged(in TurnChangedEvent evt) => OnTurnChanged?.Invoke(evt);
        public void PublishSpellCast(in SpellCastEvent evt) => OnSpellCast?.Invoke(evt);
        public void PublishDamageDealt(in DamageDealtEvent evt) => OnDamageDealt?.Invoke(evt);
        public void PublishHealApplied(in HealAppliedEvent evt) => OnHealApplied?.Invoke(evt);
        public void PublishStatusApplied(in StatusAppliedEvent evt) => OnStatusApplied?.Invoke(evt);
        public void PublishStatusTicked(in StatusTickedEvent evt) => OnStatusTicked?.Invoke(evt);
        public void PublishStatusExpired(in StatusExpiredEvent evt) => OnStatusExpired?.Invoke(evt);
        public void PublishActionSkipped(in ActionSkippedEvent evt) => OnActionSkipped?.Invoke(evt);
        public void PublishVitalsChanged(in VitalsChangedEvent evt) => OnVitalsChanged?.Invoke(evt);
        public void PublishBattleEnded(in BattleEndedEvent evt) => OnBattleEnded?.Invoke(evt);
        public void PublishPacingModeChanged(in PacingModeChangedEvent evt) => OnPacingModeChanged?.Invoke(evt);
    }
}
