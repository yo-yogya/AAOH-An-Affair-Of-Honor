using System;
using System.Collections.Generic;
using AAOH.Data;

namespace AAOH.Core
{
    public enum CombatLogEventKind
    {
        None = 0,
        MoveUsed = 1,
        BluffBecameMove = 2,
        Miss = 3,
        NoEffect = 4,
        MoveFailed = 5,
        TargetDamaged = 6,
        CriticalHit = 7,
        Effectiveness = 8,
        ShieldAbsorbedAll = 9,
        ShieldGranted = 10,
        ThornsDamage = 11,
        SelfRecoilDamage = 12,
        HealApplied = 13,
        StatusInflicted = 14,
        StatusAlreadyActive = 15,
        StatusTickDamage = 16,
        StatusTickHeal = 17,
        StatusTickFumble = 18,
        StatusCured = 19,
        StatusDispelled = 20,
        StatusExpired = 21,
        StatChanged = 22,
        ActionPrevented = 23,
        TerrainHeal = 24,
        TerrainHazard = 25,
        EnergyGained = 26,
        BluffBackfire = 27,
        Faint = 28
    }

    public struct ActiveStatusBadgeSnapshot
    {
        public StatusEffectSO Definition;
        public int Stacks;
        public int RemainingTurns;
        public float RemainingSeconds;

        public ActiveStatusBadgeSnapshot(ActiveStatusInstance instance)
        {
            Definition = instance != null ? instance.Definition : null;
            Stacks = instance != null ? instance.Stacks : 0;
            RemainingTurns = instance != null ? instance.RemainingTurns : 0;
            RemainingSeconds = instance != null ? instance.RemainingSeconds : 0f;
        }
    }

    public sealed class CombatLogEntry
    {
        public CombatLogEventKind Kind;
        public CombatantId ActorId;
        public string ActorDisplayName;
        public CombatantId TargetId;
        public string TargetDisplayName;
        public SpellSO RequestedSpell;
        public SpellSO ResolvedSpell;
        public StatusEffectSO StatusEffect;
        public string StatName;
        public int StatStageDelta;
        public bool StatAtCap;
        public int Amount;
        public float TypeEffectiveness = 1f;
        public string TerrainName;

        public bool HasHpChange;
        public CombatantId HpTargetId;
        public int HpBefore;
        public int HpAfter;
        public int HpMax;
        public int ShieldAfter;
        public int ShieldMax;

        public bool WaitForInput;
        public CombatantId? SyncBadgesForSide;
        public ActiveStatusBadgeSnapshot[] StatusSnapshotAfter;
    }

    public sealed class TurnActionPresentationBatch
    {
        public CombatantId ActorId;
        public string ActorDisplayName;
        public CombatantId TargetId;
        public string TargetDisplayName;
        public SpellSO RequestedSpell;
        public SpellSO ResolvedSpell;
        public bool DidMiss;
        public bool DodgedByBluff;
        public bool IsDamagingHit;
        public HitFxDispatchInfo HitFxInfo;
        public bool HasHitFxInfo;
        public int TargetHpBefore;
        public int TargetHpAfter;
        public int TargetMaxHp;
        public readonly List<CombatLogEntry> Entries = new List<CombatLogEntry>(16);
        public BattleEndedEvent? EndEvent;

        public bool HasFaint => EndEvent.HasValue;
    }

    public sealed class TurnPhaseTransitionBatch
    {
        public readonly List<CombatLogEntry> Entries = new List<CombatLogEntry>(16);
        public bool HasNextTurnEvent;
        public TurnChangedEvent NextTurnEvent;
        public BattleEndedEvent? EndEvent;
        public bool NextIsPlayerTurn => HasNextTurnEvent && NextTurnEvent.ActiveCombatant == CombatantId.Player;
        public bool HasPresentableEntries => Entries.Count > 0 || EndEvent.HasValue;
    }
}
