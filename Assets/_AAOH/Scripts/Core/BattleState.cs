using System;
using System.Collections.Generic;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Immutable match configuration passed to CombatManager.StartMatch.
    /// References Phase 1 ScriptableObjects read-only without mutating them.
    /// </summary>
    public sealed class MatchSetup
    {
        public CombatConfigSO CombatConfig { get; }
        public TerrainSO Terrain { get; }
        public SpellDatabaseSO SpellDatabase { get; }

        public GuildSO PlayerGuild { get; }
        public CombatPathSO PlayerPath { get; }
        public string PlayerName { get; }
        public IReadOnlyList<SpellSO> PlayerLoadout { get; }

        public GuildSO OpponentGuild { get; }
        public CombatPathSO OpponentPath { get; }
        public string OpponentName { get; }
        public IReadOnlyList<SpellSO> OpponentLoadout { get; }

        public CombatantId? StartingCombatant { get; }
        public int? RandomSeed { get; }
        public IRandomProvider CustomRandom { get; }
        public CombatPacingMode PacingMode { get; }

        public MatchSetup(
            CombatConfigSO combatConfig,
            TerrainSO terrain,
            SpellDatabaseSO spellDatabase,
            GuildSO playerGuild,
            CombatPathSO playerPath,
            GuildSO opponentGuild,
            CombatPathSO opponentPath,
            string playerName = null,
            string opponentName = null,
            IReadOnlyList<SpellSO> playerLoadout = null,
            IReadOnlyList<SpellSO> opponentLoadout = null,
            CombatantId? startingCombatant = null,
            int? randomSeed = null,
            IRandomProvider customRandom = null,
            CombatPacingMode pacingMode = CombatPacingMode.TurnBased)
        {
            CombatConfig = combatConfig ?? throw new ArgumentNullException(nameof(combatConfig));
            Terrain = terrain;
            SpellDatabase = spellDatabase;

            PlayerGuild = playerGuild ?? throw new ArgumentNullException(nameof(playerGuild));
            PlayerPath = playerPath ?? throw new ArgumentNullException(nameof(playerPath));
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? $"Player ({playerGuild.GuildName})" : playerName;
            PlayerLoadout = playerLoadout;

            OpponentGuild = opponentGuild ?? throw new ArgumentNullException(nameof(opponentGuild));
            OpponentPath = opponentPath ?? throw new ArgumentNullException(nameof(opponentPath));
            OpponentName = string.IsNullOrWhiteSpace(opponentName) ? $"Opponent ({opponentGuild.GuildName})" : opponentName;
            OpponentLoadout = opponentLoadout;

            StartingCombatant = startingCombatant;
            RandomSeed = randomSeed;
            CustomRandom = customRandom;
            PacingMode = pacingMode;
        }
    }

    /// <summary>
    /// Result returned by CombatManager.TryExecuteAction summarizing turn resolution.
    /// </summary>
    public readonly struct TurnActionResult
    {
        public readonly bool Accepted;
        public readonly string FailureReason;
        public readonly SpellSO RequestedSpell;
        public readonly SpellSO ResolvedSpell;
        public readonly bool DidMiss;
        public readonly bool WasCritical;
        public readonly bool WasBluffTriggered;
        public readonly int DamageDealt;
        public readonly int HealApplied;
        public readonly int SelfDamageDealt;
        public readonly StatusEffectSO AppliedStatus;
        public readonly BattleOutcome OutcomeAfterAction;
        public readonly int ShieldAbsorbed;

        public TurnActionResult(
            bool accepted,
            string failureReason,
            SpellSO requestedSpell,
            SpellSO resolvedSpell,
            bool didMiss,
            bool wasCritical,
            bool wasBluffTriggered,
            int damageDealt,
            int healApplied,
            int selfDamageDealt,
            StatusEffectSO appliedStatus,
            BattleOutcome outcomeAfterAction,
            int shieldAbsorbed = 0)
        {
            Accepted = accepted;
            FailureReason = failureReason ?? string.Empty;
            RequestedSpell = requestedSpell;
            ResolvedSpell = resolvedSpell;
            DidMiss = didMiss;
            WasCritical = wasCritical;
            WasBluffTriggered = wasBluffTriggered;
            DamageDealt = damageDealt;
            HealApplied = healApplied;
            SelfDamageDealt = selfDamageDealt;
            AppliedStatus = appliedStatus;
            OutcomeAfterAction = outcomeAfterAction;
            ShieldAbsorbed = shieldAbsorbed;
        }

        public static TurnActionResult Rejected(string reason, BattleOutcome currentOutcome)
        {
            return new TurnActionResult(
                false, reason, null, null, false, false, false, 0, 0, 0, null, currentOutcome);
        }
    }

    /// <summary>
    /// Pure C# container holding all mutable runtime state for an active or completed match.
    /// </summary>
    public sealed class BattleState
    {
        public CombatConfigSO Config { get; }
        public TerrainSO ActiveTerrain { get; }
        public SpellDatabaseSO SpellDatabase { get; }

        public CombatantState Player { get; }
        public CombatantState Opponent { get; }

        public CombatantId FirstCombatant { get; }
        public CombatantId ActiveCombatantId { get; internal set; }
        public int RoundNumber { get; internal set; }
        public int TurnNumber { get; internal set; }
        public float RemainingTurnSeconds { get; internal set; }
        public CombatPacingMode PacingMode { get; internal set; }
        public float RealTimeElapsedSeconds { get; internal set; }
        public BattleOutcome Outcome { get; internal set; }

        public bool IsMatchActive => Outcome == BattleOutcome.InProgress;

        public BattleState(MatchSetup setup, CombatantId firstCombatant)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));

            Config = setup.CombatConfig;
            ActiveTerrain = setup.Terrain;
            SpellDatabase = setup.SpellDatabase;
            PacingMode = setup.PacingMode;
            RealTimeElapsedSeconds = 0f;

            Player = new CombatantState(
                CombatantId.Player,
                setup.PlayerName,
                setup.CombatConfig,
                setup.PlayerGuild,
                setup.PlayerPath,
                setup.PlayerLoadout);

            Opponent = new CombatantState(
                CombatantId.Opponent,
                setup.OpponentName,
                setup.CombatConfig,
                setup.OpponentGuild,
                setup.OpponentPath,
                setup.OpponentLoadout);

            FirstCombatant = firstCombatant;
            ActiveCombatantId = firstCombatant;
            RoundNumber = 1;
            TurnNumber = 1;
            RemainingTurnSeconds = setup.CombatConfig.TurnDurationSeconds;
            Outcome = BattleOutcome.InProgress;
        }

        public CombatantState GetCombatant(CombatantId id)
        {
            return id == CombatantId.Player ? Player : Opponent;
        }

        public CombatantState GetOpponent(CombatantId id)
        {
            return id == CombatantId.Player ? Opponent : Player;
        }

        public CombatantState GetActiveCombatant()
        {
            return GetCombatant(ActiveCombatantId);
        }
    }
}
