using System;
using System.Collections.Generic;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Pure C# combat engine coordinating turn-based & optional real-time combat loops,
    /// energy/cooldown tracking, damage/heal/shield/status resolution, terrain passives, and win/loss conditions.
    /// Zero dependency on MonoBehaviour, UnityEngine.UI, or ARFoundation.
    /// </summary>
    public sealed class CombatManager
    {
        private readonly List<SpellSO> _bluffPoolBuffer = new List<SpellSO>(32);
        private readonly List<SpellSO> _legalSpellBuffer = new List<SpellSO>(8);
        private readonly List<ActiveStatusInstance> _debuffScratch = new List<ActiveStatusInstance>(8);

        private float _realTimeRoundTimer;

        public CombatEventBus Events { get; } = new CombatEventBus();
        public BattleState State { get; private set; }
        public IRandomProvider Random { get; private set; }

        /// <summary>
        /// Single presentation continuation hook (§11.2): invoked only on Turn-Based damaging hits
        /// after vitals settle. Return true if the FX sequencer took ownership of invoking continueTurn.
        /// </summary>
        public Func<HitFxDispatchInfo, Action, bool> OnHitFxPending { get; set; }

        public bool IsMatchActive => State != null && State.IsMatchActive;
        public CombatPacingMode PacingMode => State != null ? State.PacingMode : CombatPacingMode.TurnBased;

        // Direct event pass-throughs for convenient subscriber wiring.
        public event Action<BattleStartedEvent> OnBattleStarted
        {
            add => Events.OnBattleStarted += value;
            remove => Events.OnBattleStarted -= value;
        }

        public event Action<TurnChangedEvent> OnTurnChanged
        {
            add => Events.OnTurnChanged += value;
            remove => Events.OnTurnChanged -= value;
        }

        public event Action<SpellCastEvent> OnSpellCast
        {
            add => Events.OnSpellCast += value;
            remove => Events.OnSpellCast -= value;
        }

        public event Action<DamageDealtEvent> OnDamageDealt
        {
            add => Events.OnDamageDealt += value;
            remove => Events.OnDamageDealt -= value;
        }

        public event Action<HealAppliedEvent> OnHealApplied
        {
            add => Events.OnHealApplied += value;
            remove => Events.OnHealApplied -= value;
        }

        public event Action<StatusAppliedEvent> OnStatusApplied
        {
            add => Events.OnStatusApplied += value;
            remove => Events.OnStatusApplied -= value;
        }

        public event Action<StatusTickedEvent> OnStatusTicked
        {
            add => Events.OnStatusTicked += value;
            remove => Events.OnStatusTicked -= value;
        }

        public event Action<StatusExpiredEvent> OnStatusExpired
        {
            add => Events.OnStatusExpired += value;
            remove => Events.OnStatusExpired -= value;
        }

        public event Action<ActionSkippedEvent> OnActionSkipped
        {
            add => Events.OnActionSkipped += value;
            remove => Events.OnActionSkipped -= value;
        }

        public event Action<VitalsChangedEvent> OnVitalsChanged
        {
            add => Events.OnVitalsChanged += value;
            remove => Events.OnVitalsChanged -= value;
        }

        public event Action<BattleEndedEvent> OnBattleEnded
        {
            add => Events.OnBattleEnded += value;
            remove => Events.OnBattleEnded -= value;
        }

        public event Action<PacingModeChangedEvent> OnPacingModeChanged
        {
            add => Events.OnPacingModeChanged += value;
            remove => Events.OnPacingModeChanged -= value;
        }

        /// <summary>
        /// Initializes a fresh match from Phase 1 ScriptableObject definitions.
        /// </summary>
        public BattleState StartMatch(MatchSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));

            Random = setup.CustomRandom ?? new SystemRandomProvider(setup.RandomSeed);
            _realTimeRoundTimer = 0f;

            // Initialize provisional state first so speed-based initiative sees Guild + Terrain SPD bonuses.
            var provisional = new BattleState(setup, CombatantId.Player);
            CombatantId first;
            if (setup.StartingCombatant.HasValue)
            {
                first = setup.StartingCombatant.Value;
            }
            else
            {
                float playerSpd = provisional.Player.GetEffectiveSpeed(setup.Terrain);
                float opponentSpd = provisional.Opponent.GetEffectiveSpeed(setup.Terrain);
                if (Math.Abs(playerSpd - opponentSpd) > 0.01f)
                {
                    first = playerSpd > opponentSpd ? CombatantId.Player : CombatantId.Opponent;
                }
                else
                {
                    first = Random.NextInt(0, 2) == 0 ? CombatantId.Player : CombatantId.Opponent;
                }
            }

            State = new BattleState(setup, first);

            Events.PublishBattleStarted(new BattleStartedEvent(
                State.ActiveTerrain,
                State.Player.Guild,
                State.Player.CombatPath,
                State.Player.MaxHealth,
                State.Player.MaxEnergy,
                State.Opponent.Guild,
                State.Opponent.CombatPath,
                State.Opponent.MaxHealth,
                State.Opponent.MaxEnergy,
                State.PacingMode));

            PublishVitals(State.Player);
            PublishVitals(State.Opponent);

            CombatantState firstActor = State.GetActiveCombatant();
            Events.PublishTurnChanged(new TurnChangedEvent(
                State.RoundNumber,
                State.TurnNumber,
                State.ActiveCombatantId,
                GetOtherId(State.ActiveCombatantId),
                State.RemainingTurnSeconds,
                firstActor.CurrentEnergy,
                firstActor.MaxEnergy));

            return State;
        }

        /// <summary>
        /// Toggles between Turn-Based (default) and Real-Time (+12 EN/sec, 1.5s status ticks) modes mid-match.
        /// </summary>
        public void SetPacingMode(CombatPacingMode newMode)
        {
            if (!IsMatchActive || State.PacingMode == newMode)
            {
                return;
            }

            State.PacingMode = newMode;
            float secondsPerTurn = Math.Max(0.5f, State.Config.StatusTickIntervalSeconds);
            State.Player.SyncCooldownsOnModeChange(newMode, secondsPerTurn);
            State.Opponent.SyncCooldownsOnModeChange(newMode, secondsPerTurn);
            _realTimeRoundTimer = 0f;

            if (newMode == CombatPacingMode.TurnBased)
            {
                State.RemainingTurnSeconds = State.Config.TurnDurationSeconds;
                CombatantState active = State.GetActiveCombatant();
                Events.PublishTurnChanged(new TurnChangedEvent(
                    State.RoundNumber,
                    State.TurnNumber,
                    active.Id,
                    GetOtherId(active.Id),
                    State.RemainingTurnSeconds,
                    active.CurrentEnergy,
                    active.MaxEnergy));
            }

            Events.PublishPacingModeChanged(new PacingModeChangedEvent(newMode));
        }

        /// <summary>
        /// Advances turn timer (TurnBased) or continuous EN regen, cooldowns, and 1.5s status ticks (RealTime).
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!IsMatchActive || deltaTime <= 0f)
            {
                return;
            }

            if (State.PacingMode == CombatPacingMode.RealTime)
            {
                TickRealTime(deltaTime);
                return;
            }

            State.RemainingTurnSeconds -= deltaTime;
            if (State.RemainingTurnSeconds <= 0f)
            {
                ForceTimeoutAction();
            }
        }

        /// <summary>
        /// Populates caller-provided list with all currently legal spells for a combatant (zero allocation).
        /// </summary>
        public void GetLegalSpells(CombatantId combatantId, List<SpellSO> resultsBuffer)
        {
            if (resultsBuffer == null)
            {
                return;
            }

            resultsBuffer.Clear();
            if (!IsMatchActive)
            {
                return;
            }

            State.GetCombatant(combatantId).PopulateLegalSpells(resultsBuffer, State.PacingMode);
        }

        /// <summary>
        /// Executes a combatant's spell action and advances the combat loop.
        /// </summary>
        public TurnActionResult TryExecuteAction(CombatantId actorId, SpellSO requestedSpell)
        {
            return TryExecuteAction(actorId, requestedSpell, out _);
        }

        public TurnActionResult TryExecuteAction(CombatantId actorId, SpellSO requestedSpell, out TurnActionResult result)
        {
            if (!IsMatchActive)
            {
                result = TurnActionResult.Rejected("No active battle in progress.", State != null ? State.Outcome : BattleOutcome.InProgress);
                return result;
            }

            if (State.PacingMode == CombatPacingMode.TurnBased && actorId != State.ActiveCombatantId)
            {
                result = TurnActionResult.Rejected($"It is currently {State.ActiveCombatantId}'s turn.", State.Outcome);
                return result;
            }

            CombatantState actor = State.GetCombatant(actorId);
            CombatantState target = State.GetOpponent(actorId);

            if (!actor.CanCastSpell(requestedSpell, State.PacingMode, out string reason))
            {
                result = TurnActionResult.Rejected(reason, State.Outcome);
                return result;
            }

            int energyCost = actor.GetEffectiveEnergyCost(requestedSpell);
            actor.TrySpendEnergy(energyCost);

            if (State.PacingMode == CombatPacingMode.TurnBased)
            {
                // Tick prior cooldowns BEFORE putting this spell on cooldown so CooldownTurns = N
                // strictly skips N future turns for this actor.
                actor.TickCooldowns();
                actor.TickTemporaryModifiers();
                actor.PutSpellOnCooldown(requestedSpell);
            }
            else
            {
                actor.PutSpellOnRealTimeCooldown(requestedSpell, Math.Max(0.5f, State.Config.StatusTickIntervalSeconds));
                actor.SetRealTimeGlobalCooldown(1.0f, State.ActiveTerrain);
            }

            if (actor.PendingForceFallback)
            {
                actor.ConsumeForceFallback();
            }

            bool wasBluffTriggered = false;
            SpellSO resolvedSpell = requestedSpell;
            if (requestedSpell.TriggersRandomBluffPool)
            {
                wasBluffTriggered = true;
                resolvedSpell = PickRandomBluffSpell(actor) ?? requestedSpell;
            }

            DamageCalculationOutput calc = DamageCalculator.ResolveSpell(
                State.Config,
                State.ActiveTerrain,
                actor,
                target,
                resolvedSpell,
                wasBluffTriggered,
                Random);

            Events.PublishSpellCast(new SpellCastEvent(
                State.RoundNumber,
                actor.Id,
                target.Id,
                requestedSpell,
                resolvedSpell,
                energyCost,
                calc.DidMiss,
                wasBluffTriggered,
                calc.IsCritical));

            int damageDealt = 0;
            int shieldAbsorbed = 0;
            int healApplied = 0;
            int selfDamageDealt = 0;
            StatusEffectSO appliedStatus = null;

            if (calc.DodgedByBluff)
            {
                ConsumeBluffDodge(target);
            }
            else if (!calc.DidMiss)
            {
                StatusModifierSnapshot targetModsBeforeHit = target.ComputeStatusModifiers();

                // 1. Direct spell damage (absorbed by Fire Cloak shield before HP)
                if (calc.FinalDamage > 0)
                {
                    damageDealt = target.ApplyDamage(calc.FinalDamage, bypassShield: false, out shieldAbsorbed);
                    Events.PublishDamageDealt(new DamageDealtEvent(
                        State.RoundNumber,
                        actor.Id,
                        target.Id,
                        resolvedSpell,
                        damageDealt,
                        calc.IsCritical,
                        calc.TypeEffectiveness,
                        target.CurrentHealth,
                        target.MaxHealth,
                        isSelfDamage: false,
                        shieldAbsorbed: shieldAbsorbed));

                    if ((damageDealt > 0 || shieldAbsorbed > 0) && target.IsAlive)
                    {
                        RemoveFreezeOrHitBreakStatuses(target);
                    }

                    // Fire Cloak reactive Burn thorns when attacker hits defender
                    if (targetModsBeforeHit.ReactiveThornsDamage > 0 && target.IsAlive && actor.IsAlive)
                    {
                        int thornsDmg = actor.ApplyDamage(targetModsBeforeHit.ReactiveThornsDamage, bypassShield: false, out int actorShieldAbsorbed);
                        if (thornsDmg > 0 || actorShieldAbsorbed > 0)
                        {
                            Events.PublishDamageDealt(new DamageDealtEvent(
                                State.RoundNumber,
                                target.Id,
                                actor.Id,
                                sourceSpell: null,
                                damageAmount: thornsDmg,
                                isCritical: false,
                                typeEffectiveness: 1f,
                                defenderHealthAfter: actor.CurrentHealth,
                                defenderMaxHealth: actor.MaxHealth,
                                isSelfDamage: false,
                                shieldAbsorbed: actorShieldAbsorbed));
                        }
                    }
                }

                // 2. Direct heal + Lifesteal + Aqua Water/Ice cast heal (+3% Max HP)
                int totalRawHeal = calc.TotalHeal;
                if (actor.IsAlive && actor.Guild.HealMaxHpRatioOnAffinityCast > 0f && actor.Guild.HasSpellAffinity(resolvedSpell))
                {
                    StatusModifierSnapshot actorMods = actor.ComputeStatusModifiers();
                    float aquaHeal = actor.MaxHealth * actor.Guild.HealMaxHpRatioOnAffinityCast * Math.Max(0f, actorMods.HealingReceivedMultiplier);
                    totalRawHeal += Math.Max(1, (int)Math.Round(aquaHeal, MidpointRounding.AwayFromZero));
                }

                if (totalRawHeal > 0 && actor.IsAlive)
                {
                    healApplied = actor.ApplyHeal(totalRawHeal);
                    if (healApplied > 0)
                    {
                        Events.PublishHealApplied(new HealAppliedEvent(
                            State.RoundNumber,
                            actor.Id,
                            resolvedSpell,
                            healApplied,
                            actor.CurrentHealth,
                            actor.MaxHealth));
                    }
                }

                // 3. Self-damage cost/recoil (Burn Life 80 HP, Struggle 20 HP) bypasses shield
                if (calc.SelfDamage > 0 && actor.IsAlive)
                {
                    selfDamageDealt = actor.ApplyDamage(calc.SelfDamage, bypassShield: true, out _);
                    if (selfDamageDealt > 0)
                    {
                        Events.PublishDamageDealt(new DamageDealtEvent(
                            State.RoundNumber,
                            actor.Id,
                            actor.Id,
                            resolvedSpell,
                            selfDamageDealt,
                            isCritical: false,
                            typeEffectiveness: 1f,
                            defenderHealthAfter: actor.CurrentHealth,
                            defenderMaxHealth: actor.MaxHealth,
                            isSelfDamage: true));
                    }
                }

                // 4. Special cleanses, strips, shields, and temporary DEF buffs
                if (actor.IsAlive)
                {
                    if (resolvedSpell.CleansesBurnOnCaster)
                    {
                        CleanseSpecificStatus(actor, "BURN", StatusRemovalReason.Cleansed);
                    }

                    if (resolvedSpell.CleanseSelfDebuffCount > 0)
                    {
                        CleanseDebuffs(actor, resolvedSpell.CleanseSelfDebuffCount, StatusRemovalReason.Cleansed);
                    }

                    if (resolvedSpell.CasterDefenseBuffRatio > 0f && resolvedSpell.CasterDefenseBuffTurns > 0)
                    {
                        actor.AddOrRefreshTemporaryDefenseModifier(
                            resolvedSpell.SpellId + "_DEF_BUFF",
                            resolvedSpell.CasterDefenseBuffRatio,
                            resolvedSpell.CasterDefenseBuffTurns);
                    }
                }

                if (target.IsAlive)
                {
                    if (resolvedSpell.StripEnemyBuffCount > 0)
                    {
                        StripBuffs(target, resolvedSpell.StripEnemyBuffCount);
                    }

                    if (resolvedSpell.TargetDefenseDebuffRatio > 0f && resolvedSpell.TargetDefenseDebuffTurns > 0)
                    {
                        target.AddOrRefreshTemporaryDefenseModifier(
                            resolvedSpell.SpellId + "_DEF_DEBUFF",
                            -resolvedSpell.TargetDefenseDebuffRatio,
                            resolvedSpell.TargetDefenseDebuffTurns);
                    }

                    if (resolvedSpell.TriggersMoveSkip)
                    {
                        target.TryApplyControlMoveSkip();
                    }

                    if (resolvedSpell.TriggersForceFallback)
                    {
                        target.TryApplyForceFallback();
                    }
                }

                // 5. Grant direct spell shield if spell specifies one (only if status doesn't also grant the same shield)
                if (resolvedSpell.BaseShield > 0 &&
                    (resolvedSpell.AppliedStatusEffect == null || resolvedSpell.AppliedStatusEffect.ShieldAmount <= 0))
                {
                    CombatantState shieldTarget = resolvedSpell.StatusTarget == StatusTargetType.Opponent ? target : actor;
                    shieldTarget.GrantShield(resolvedSpell.BaseShield);
                }

                // 6. Primary & Secondary Status Effect applications
                StatusEffectSO s1 = TryApplySpellStatus(
                    actor, target,
                    resolvedSpell.AppliedStatusEffect,
                    resolvedSpell.StatusTarget,
                    resolvedSpell.StatusApplyChance,
                    resolvedSpell.StatusStacksToApply,
                    resolvedSpell);
                if (s1 != null) appliedStatus = s1;

                StatusEffectSO s2 = TryApplySpellStatus(
                    actor, target,
                    resolvedSpell.SecondaryStatusEffect,
                    resolvedSpell.SecondaryStatusTarget,
                    resolvedSpell.SecondaryStatusApplyChance,
                    resolvedSpell.SecondaryStatusStacksToApply,
                    resolvedSpell);
                if (appliedStatus == null && s2 != null) appliedStatus = s2;
            }

            // Clear OnActionTaken statuses on the caster
            if (actor.IsAlive)
            {
                RemoveTriggeredStatuses(actor, StatusRemovalCondition.OnActionTaken);
                actor.IncrementTurnsTaken();

                if (State.PacingMode == CombatPacingMode.RealTime &&
                    actor.Guild.CleanseDebuffIntervalTurns > 0 &&
                    actor.TurnsTakenCount % actor.Guild.CleanseDebuffIntervalTurns == 0)
                {
                    CleanseRandomDebuff(actor, StatusRemovalReason.Cleansed);
                }
            }

            PublishVitals(actor);
            PublishVitals(target);

            bool isDamagingHit = !calc.DidMiss && !calc.DodgedByBluff && damageDealt > 0;
            bool deferredByHitFx = false;
            if (isDamagingHit && State.PacingMode == CombatPacingMode.TurnBased && OnHitFxPending != null)
            {
                try
                {
                    var fxInfo = new HitFxDispatchInfo(
                        actor.Id, target.Id, resolvedSpell, damageDealt, shieldAbsorbed, target.MaxHealth, calc.IsCritical);
                    deferredByHitFx = OnHitFxPending(fxInfo, () => CompletePostSpellAction(actor));
                }
                catch
                {
                    deferredByHitFx = false;
                }
            }

            if (!deferredByHitFx)
            {
                CompletePostSpellAction(actor);
            }

            result = new TurnActionResult(
                accepted: true,
                failureReason: string.Empty,
                requestedSpell: requestedSpell,
                resolvedSpell: resolvedSpell,
                didMiss: calc.DidMiss,
                wasCritical: calc.IsCritical,
                wasBluffTriggered: wasBluffTriggered,
                damageDealt: damageDealt,
                healApplied: healApplied,
                selfDamageDealt: selfDamageDealt,
                appliedStatus: appliedStatus,
                outcomeAfterAction: State.Outcome,
                shieldAbsorbed: shieldAbsorbed);

            return result;
        }

        private void CompletePostSpellAction(CombatantState actor)
        {
            if (!IsMatchActive || actor == null)
            {
                return;
            }

            if (!CheckAndHandleMatchEnd("Combatant defeated by spell action."))
            {
                if (State.PacingMode == CombatPacingMode.TurnBased)
                {
                    CompleteActorTurnAndAdvance(actor);
                }
                else
                {
                    State.TurnNumber++;
                }
            }
        }

        private void TickRealTime(float deltaTime)
        {
            const float maxStep = 0.1f;
            float remaining = deltaTime;
            float tickInterval = Math.Max(0.5f, State.Config.StatusTickIntervalSeconds);
            float roundInterval = tickInterval * 2f;

            while (remaining > 0.0001f && IsMatchActive)
            {
                float step = remaining > maxStep ? maxStep : remaining;
                remaining -= step;
                State.RealTimeElapsedSeconds += step;

                // Continuous energy regen (+12 EN/sec base + Balanced & Null Nexus scaling)
                TickRealTimeEnergy(State.Player, step);
                TickRealTimeEnergy(State.Opponent, step);

                // Spell & Global Cooldowns
                State.Player.TickRealTimeCooldowns(step);
                State.Opponent.TickRealTimeCooldowns(step);
                State.Player.TickTemporaryModifiersRealTime(step);
                State.Opponent.TickTemporaryModifiersRealTime(step);

                // 1.5s status ticks
                ProcessRealTimeStatuses(State.Player, step);
                ProcessRealTimeStatuses(State.Opponent, step);

                if (CheckAndHandleMatchEnd("Combatant defeated by status effect."))
                {
                    break;
                }

                // Periodic round trigger (Verdant Wilds heal, Holy Trinity interval cleanse)
                _realTimeRoundTimer += step;
                if (_realTimeRoundTimer >= roundInterval)
                {
                    _realTimeRoundTimer -= roundInterval;
                    ProcessRoundBoundaryEffects();
                    if (CheckAndHandleMatchEnd("Combatant defeated by terrain hazard."))
                    {
                        break;
                    }
                }
            }
        }

        private void TickRealTimeEnergy(CombatantState combatant, float stepSeconds)
        {
            if (!combatant.IsAlive) return;

            int terrainBonus = State.ActiveTerrain != null ? State.ActiveTerrain.EndOfTurnEnergyRegenBonus : 0;
            float turnBaseline = Math.Max(1, State.Config.EnergyRegenPerTurn);
            float rateScale = Math.Max(0f, (combatant.EnergyRegenPerTurn + terrainBonus) / turnBaseline);
            float gain = State.Config.RealTimeEnergyRegenPerSecond * rateScale * stepSeconds;

            if (combatant.AddRealTimeEnergyFraction(gain))
            {
                PublishVitals(combatant);
            }
        }

        private void ProcessRealTimeStatuses(CombatantState target, float stepSeconds)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                StatusEffectSO def = inst.Definition;

                int ticks = inst.AdvanceRealTime(stepSeconds);
                if (ticks > 0 && target.IsAlive)
                {
                    for (int t = 0; t < ticks && target.IsAlive; t++)
                    {
                        ExecuteStatusTickEffects(target, inst, Math.Max(0, inst.RemainingTurns));
                    }
                    PublishVitals(target);
                }

                if (inst.IsExpired)
                {
                    target.RemoveStatusAt(i);
                    PublishVitals(target);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        StatusRemovalReason.Expired));
                }
            }
        }

        private StatusEffectSO TryApplySpellStatus(
            CombatantState actor,
            CombatantState target,
            StatusEffectSO statusSo,
            StatusTargetType targetType,
            float baseChance,
            int stacksToApply,
            SpellSO resolvedSpell)
        {
            if (statusSo == null || baseChance <= 0f)
            {
                return null;
            }

            CombatantState recipient = targetType == StatusTargetType.Self ? actor : target;
            if (!recipient.IsAlive)
            {
                return null;
            }

            // Flooded Temple: Electric spells gain +10% Shock chance
            float effectiveChance = baseChance;
            if (State.ActiveTerrain != null &&
                State.ActiveTerrain.ElectricShockBonusChance > 0f &&
                resolvedSpell.HasElement(CombatElement.Electric) &&
                string.Equals(statusSo.StatusId, "SHOCK", StringComparison.OrdinalIgnoreCase))
            {
                effectiveChance = Math.Min(1f, effectiveChance + State.ActiveTerrain.ElectricShockBonusChance);
            }

            if (Random.NextFloat01() > effectiveChance)
            {
                return null;
            }

            // Instant Purify status cleanses debuffs immediately without staying active
            if (statusSo.TickTiming == StatusTickTiming.Instant ||
                statusSo.RemovalCondition == StatusRemovalCondition.ImmediateAfterResolve)
            {
                if (statusSo.InstantCleanseDebuffCount > 0)
                {
                    CleanseDebuffs(recipient, statusSo.InstantCleanseDebuffCount, StatusRemovalReason.Cleansed);
                }
                Events.PublishStatusApplied(new StatusAppliedEvent(
                    State.RoundNumber,
                    recipient.Id,
                    actor.Id,
                    statusSo,
                    stacks: 1,
                    remainingTurns: 0,
                    wasRefreshed: false));
                return statusSo;
            }

            int durationOverride = ComputeEffectiveStatusDuration(statusSo);
            ActiveStatusInstance inst = recipient.ApplyOrRefreshStatus(
                statusSo,
                actor.Id,
                durationOverride,
                Math.Max(1, stacksToApply),
                out bool wasRefreshed,
                out bool didChange);

            if (statusSo.ShieldAmount > 0)
            {
                recipient.GrantShield(statusSo.ShieldAmount);
            }

            if (inst != null && (didChange || statusSo.ShieldAmount > 0))
            {
                Events.PublishStatusApplied(new StatusAppliedEvent(
                    State.RoundNumber,
                    recipient.Id,
                    actor.Id,
                    statusSo,
                    inst.Stacks,
                    inst.RemainingTurns,
                    wasRefreshed));
                return statusSo;
            }

            return null;
        }

        private int ComputeEffectiveStatusDuration(StatusEffectSO statusSo)
        {
            int duration = Math.Max(1, statusSo.BaseDurationTurns);
            TerrainSO terrain = State.ActiveTerrain;
            if (terrain == null)
            {
                return duration;
            }

            if (string.Equals(statusSo.StatusId, "CHILL", StringComparison.OrdinalIgnoreCase))
            {
                duration += terrain.ChillAndFreezeExtraDurationTurns;
            }
            else if (string.Equals(statusSo.StatusId, "FREEZE", StringComparison.OrdinalIgnoreCase))
            {
                int boosted = duration + terrain.ChillAndFreezeExtraDurationTurns;
                int cap = Math.Max(1, terrain.MaxFreezeDurationTurns);
                duration = Math.Min(cap, boosted);
            }
            else if (string.Equals(statusSo.StatusId, "BLIND", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(statusSo.StatusId, "SUFFOCATE", StringComparison.OrdinalIgnoreCase))
            {
                duration += terrain.BlindAndSuffocateExtraDurationTurns;
            }

            return duration;
        }

        private void ConsumeBluffDodge(CombatantState defender)
        {
            int energyGain = 0;
            for (int i = defender.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = defender.ActiveStatuses[i];
                if (inst.Definition.DodgesNextAttack)
                {
                    energyGain += inst.Definition.EnergyGainOnDodge;
                    StatusEffectSO def = inst.Definition;
                    defender.RemoveStatusAt(i);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        defender.Id,
                        def,
                        StatusRemovalReason.TriggeredClear));
                }
            }

            if (energyGain > 0)
            {
                defender.AdjustEnergy(energyGain);
            }
        }

        private void CompleteActorTurnAndAdvance(CombatantState finishedActor)
        {
            // End-of-turn status ticks & duration decay on the actor who just acted (excluding PreventsAction which decays after skip)
            ProcessStatusPhase(finishedActor, StatusTickTiming.OnTurnEnd, decayUntimedEffects: true, decayFreezeStatuses: false);

            // Holy Trinity passive: cleanses 1 random remaining debuff every 3 turns taken (after naturally expiring ones finish)
            if (finishedActor.IsAlive &&
                finishedActor.Guild.CleanseDebuffIntervalTurns > 0 &&
                finishedActor.TurnsTakenCount % finishedActor.Guild.CleanseDebuffIntervalTurns == 0)
            {
                CleanseRandomDebuff(finishedActor, StatusRemovalReason.Cleansed);
            }

            PublishVitals(finishedActor);

            if (CheckAndHandleMatchEnd("Combatant defeated by end-of-turn effect."))
            {
                return;
            }

            int terrainEnergyBonus = State.ActiveTerrain != null ? State.ActiveTerrain.EndOfTurnEnergyRegenBonus : 0;
            int totalRegen = Math.Max(0, finishedActor.EnergyRegenPerTurn + terrainEnergyBonus);
            if (totalRegen > 0)
            {
                finishedActor.AdjustEnergy(totalRegen);
                PublishVitals(finishedActor);
            }

            AdvanceToNextTurn(consecutiveSkipCount: 0);
        }

        private void AdvanceToNextTurn(int consecutiveSkipCount)
        {
            CombatantId nextId = GetOtherId(State.ActiveCombatantId);
            bool startingNewRound = nextId == State.FirstCombatant;

            if (startingNewRound)
            {
                ProcessRoundBoundaryEffects();
                if (!IsMatchActive)
                {
                    return;
                }
            }

            State.TurnNumber++;
            State.ActiveCombatantId = nextId;
            State.RemainingTurnSeconds = State.Config.TurnDurationSeconds;

            CombatantState nextActor = State.GetCombatant(nextId);

            Events.PublishTurnChanged(new TurnChangedEvent(
                State.RoundNumber,
                State.TurnNumber,
                nextId,
                GetOtherId(nextId),
                State.RemainingTurnSeconds,
                nextActor.CurrentEnergy,
                nextActor.MaxEnergy));

            // Turn-start status ticks (Burn, Suffocate, Shock fumble). Leave Freeze intact until skip resolves!
            ProcessStatusPhase(nextActor, StatusTickTiming.OnTurnStart, decayUntimedEffects: false, decayFreezeStatuses: false);
            PublishVitals(nextActor);

            if (CheckAndHandleMatchEnd("Combatant defeated by turn-start status effect."))
            {
                return;
            }

            StatusModifierSnapshot mods = nextActor.ComputeStatusModifiers();
            bool skipByMove = nextActor.PendingMoveSkip;
            bool skipByStatus = mods.PreventsAction;

            if (skipByMove || skipByStatus)
            {
                if (skipByMove)
                {
                    nextActor.ConsumeMoveSkip();
                }

                nextActor.TickControlImmunity();

                string skipReason = skipByMove ? "Staggered (Move Skipped)" : "Frozen (Action Skipped)";
                Events.PublishActionSkipped(new ActionSkippedEvent(State.RoundNumber, nextId, skipReason));

                // Now decrement/expire Freeze after it prevented this turn's action
                if (skipByStatus)
                {
                    DecrementPreventActionStatuses(nextActor);
                }

                if (consecutiveSkipCount < 2)
                {
                    nextActor.TickCooldowns();
                    nextActor.TickTemporaryModifiers();
                    ProcessStatusPhase(nextActor, StatusTickTiming.OnTurnEnd, decayUntimedEffects: true, decayFreezeStatuses: false);

                    int regen = Math.Max(0, nextActor.EnergyRegenPerTurn + (State.ActiveTerrain != null ? State.ActiveTerrain.EndOfTurnEnergyRegenBonus : 0));
                    if (regen > 0)
                    {
                        nextActor.AdjustEnergy(regen);
                    }
                    PublishVitals(nextActor);

                    if (!CheckAndHandleMatchEnd("Combatant defeated during skipped turn."))
                    {
                        AdvanceToNextTurn(consecutiveSkipCount + 1);
                    }
                }
            }
            else
            {
                nextActor.TickControlImmunity();
            }
        }

        private void ProcessRoundBoundaryEffects()
        {
            if (State.ActiveTerrain != null)
            {
                if (State.ActiveTerrain.EndOfTurnDamageAll > 0)
                {
                    ApplyEnvironmentalRoundHazard(State.ActiveTerrain.EndOfTurnDamageAll);
                    if (CheckAndHandleMatchEnd("Combatant defeated by terrain hazard."))
                    {
                        return;
                    }
                }

                if (State.ActiveTerrain.EndOfTurnHealAll > 0)
                {
                    ApplyEnvironmentalRoundHeal(State.ActiveTerrain.EndOfTurnHealAll);
                }
            }

            State.RoundNumber++;
            if (State.PacingMode == CombatPacingMode.TurnBased && State.RoundNumber > State.Config.MaxRoundsPerMatch)
            {
                ResolveMaxRoundTiebreaker();
            }
        }

        private void ForceTimeoutAction()
        {
            if (!IsMatchActive)
            {
                return;
            }

            CombatantState active = State.GetActiveCombatant();
            _legalSpellBuffer.Clear();
            active.PopulateLegalSpells(_legalSpellBuffer, State.PacingMode);

            SpellSO chosen = active.FallbackSpell;
            if ((chosen == null || !active.CanCastSpell(chosen, State.PacingMode, out _)) && _legalSpellBuffer.Count > 0)
            {
                chosen = _legalSpellBuffer[0];
            }

            if (chosen != null && active.CanCastSpell(chosen, State.PacingMode, out _))
            {
                TryExecuteAction(active.Id, chosen, out _);
            }
            else
            {
                Events.PublishActionSkipped(new ActionSkippedEvent(State.RoundNumber, active.Id, "Turn timer expired"));
                CompleteActorTurnAndAdvance(active);
            }
        }

        private void ProcessStatusPhase(
            CombatantState target,
            StatusTickTiming timing,
            bool decayUntimedEffects,
            bool decayFreezeStatuses)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                StatusEffectSO def = inst.Definition;

                if (def.PreventsAction && !decayFreezeStatuses)
                {
                    continue;
                }

                bool shouldTick = def.TickTiming == timing;
                bool shouldDecay = shouldTick || (decayUntimedEffects && def.TickTiming == StatusTickTiming.None);

                if (shouldTick && target.IsAlive)
                {
                    int remainingPreview = shouldDecay && (def.RemovalCondition == StatusRemovalCondition.DurationExpiry || def.BreaksOnIncomingHit)
                        ? Math.Max(0, inst.RemainingTurns - 1)
                        : inst.RemainingTurns;
                    ExecuteStatusTickEffects(target, inst, remainingPreview);
                }

                if (shouldDecay && (def.RemovalCondition == StatusRemovalCondition.DurationExpiry || def.BreaksOnIncomingHit))
                {
                    inst.DecrementTurn();
                    if (inst.IsExpired)
                    {
                        target.RemoveStatusAt(i);
                        Events.PublishStatusExpired(new StatusExpiredEvent(
                            State.RoundNumber,
                            target.Id,
                            def,
                            StatusRemovalReason.Expired));
                    }
                }
            }
        }

        private void ExecuteStatusTickEffects(CombatantState target, ActiveStatusInstance inst, int remainingTurnsAfter)
        {
            StatusEffectSO def = inst.Definition;
            int dmg = 0;

            if (def.DamagePerTick > 0)
            {
                float rawDmg = def.DamagePerTick * inst.Stacks;

                if (string.Equals(def.StatusId, "BURN", StringComparison.OrdinalIgnoreCase))
                {
                    CombatantState source = State.GetCombatant(inst.SourceCombatant);
                    if (source != null && source.Guild.BurnTickDamageBonus > 0f)
                    {
                        rawDmg *= (1f + source.Guild.BurnTickDamageBonus);
                    }

                    if (State.ActiveTerrain != null && State.ActiveTerrain.BurnExtraTickDamage > 0)
                    {
                        rawDmg += State.ActiveTerrain.BurnExtraTickDamage;
                    }
                }

                int rounded = Math.Max(1, (int)Math.Round(rawDmg, MidpointRounding.AwayFromZero));
                dmg = target.ApplyDamage(rounded, bypassShield: false, out int shieldAbsorbed);

                if (dmg > 0 || shieldAbsorbed > 0)
                {
                    Events.PublishDamageDealt(new DamageDealtEvent(
                        State.RoundNumber,
                        inst.SourceCombatant,
                        target.Id,
                        sourceSpell: null,
                        damageAmount: dmg,
                        isCritical: false,
                        typeEffectiveness: 1f,
                        defenderHealthAfter: target.CurrentHealth,
                        defenderMaxHealth: target.MaxHealth,
                        isSelfDamage: false,
                        shieldAbsorbed: shieldAbsorbed));
                }
            }

            int heal = 0;
            if (def.HealPerTick > 0 && target.IsAlive)
            {
                heal = target.ApplyHeal(def.HealPerTick * inst.Stacks);
                if (heal > 0)
                {
                    Events.PublishHealApplied(new HealAppliedEvent(
                        State.RoundNumber,
                        target.Id,
                        sourceSpell: null,
                        healAmount: heal,
                        healthAfter: target.CurrentHealth,
                        maxHealth: target.MaxHealth));
                }
            }

            int energyDelta = 0;
            if (def.EnergyDeltaPerTick != 0)
            {
                energyDelta += target.AdjustEnergy(def.EnergyDeltaPerTick * inst.Stacks);
            }

            // Shock 20% chance to fumble (-10 EN)
            if (def.FumbleChance > 0f && def.FumbleEnergyLoss > 0 && Random.NextFloat01() < def.FumbleChance)
            {
                energyDelta += target.AdjustEnergy(-def.FumbleEnergyLoss);
            }

            Events.PublishStatusTicked(new StatusTickedEvent(
                State.RoundNumber,
                target.Id,
                def,
                dmg,
                heal,
                energyDelta,
                remainingTurnsAfter));
        }

        private void DecrementPreventActionStatuses(CombatantState target)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (!inst.Definition.PreventsAction)
                {
                    continue;
                }

                inst.DecrementTurn();
                if (inst.IsExpired)
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        StatusRemovalReason.Expired));
                }
            }
        }

        private void RemoveFreezeOrHitBreakStatuses(CombatantState target)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (inst.Definition.BreaksOnIncomingHit ||
                    (inst.Definition.RemovalCondition == StatusRemovalCondition.OnTakeDamage && !inst.Definition.DodgesNextAttack))
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        StatusRemovalReason.TriggeredClear));
                }
            }
        }

        private void RemoveTriggeredStatuses(CombatantState target, StatusRemovalCondition condition)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (inst.Definition.RemovalCondition == condition)
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        StatusRemovalReason.TriggeredClear));
                }
            }
        }

        private void CleanseSpecificStatus(CombatantState target, string statusId, StatusRemovalReason reason)
        {
            for (int i = target.ActiveStatuses.Count - 1; i >= 0; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (string.Equals(inst.Definition.StatusId, statusId, StringComparison.OrdinalIgnoreCase))
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        reason));
                }
            }
        }

        private void CleanseDebuffs(CombatantState target, int maxCount, StatusRemovalReason reason)
        {
            int removed = 0;
            for (int i = target.ActiveStatuses.Count - 1; i >= 0 && removed < maxCount; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (inst.Definition.IsDebuff)
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    removed++;
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        reason));
                }
            }

            if (removed < maxCount)
            {
                target.CleanseTemporaryDebuffs(maxCount - removed);
            }
        }

        private void CleanseRandomDebuff(CombatantState target, StatusRemovalReason reason)
        {
            _debuffScratch.Clear();
            for (int i = 0; i < target.ActiveStatuses.Count; i++)
            {
                if (target.ActiveStatuses[i].Definition.IsDebuff)
                {
                    _debuffScratch.Add(target.ActiveStatuses[i]);
                }
            }

            if (_debuffScratch.Count == 0)
            {
                target.CleanseTemporaryDebuffs(1);
                return;
            }

            ActiveStatusInstance picked = _debuffScratch[Random.NextInt(0, _debuffScratch.Count)];
            int idx = -1;
            for (int i = 0; i < target.ActiveStatuses.Count; i++)
            {
                if (ReferenceEquals(target.ActiveStatuses[i], picked))
                {
                    idx = i;
                    break;
                }
            }

            if (idx >= 0)
            {
                target.RemoveStatusAt(idx);
                Events.PublishStatusExpired(new StatusExpiredEvent(
                    State.RoundNumber,
                    target.Id,
                    picked.Definition,
                    reason));
            }
        }

        private void StripBuffs(CombatantState target, int maxCount)
        {
            int stripped = 0;
            for (int i = target.ActiveStatuses.Count - 1; i >= 0 && stripped < maxCount; i--)
            {
                ActiveStatusInstance inst = target.ActiveStatuses[i];
                if (!inst.Definition.IsDebuff)
                {
                    StatusEffectSO def = inst.Definition;
                    target.RemoveStatusAt(i);
                    stripped++;
                    Events.PublishStatusExpired(new StatusExpiredEvent(
                        State.RoundNumber,
                        target.Id,
                        def,
                        StatusRemovalReason.Dispelled));
                }
            }

            if (stripped < maxCount)
            {
                target.StripTemporaryBuffs(maxCount - stripped);
            }
        }

        private void ApplyEnvironmentalRoundHazard(int damageAmount)
        {
            ApplySingleHazardDamage(State.Player, damageAmount);
            ApplySingleHazardDamage(State.Opponent, damageAmount);
        }

        private void ApplySingleHazardDamage(CombatantState target, int damageAmount)
        {
            if (!target.IsAlive || damageAmount <= 0)
            {
                return;
            }

            int dealt = target.ApplyDamage(damageAmount, bypassShield: false, out int shieldAbsorbed);
            if (dealt > 0 || shieldAbsorbed > 0)
            {
                Events.PublishDamageDealt(new DamageDealtEvent(
                    State.RoundNumber,
                    target.Id,
                    target.Id,
                    sourceSpell: null,
                    damageAmount: dealt,
                    isCritical: false,
                    typeEffectiveness: 1f,
                    defenderHealthAfter: target.CurrentHealth,
                    defenderMaxHealth: target.MaxHealth,
                    isSelfDamage: false,
                    shieldAbsorbed: shieldAbsorbed));
                PublishVitals(target);
            }
        }

        private void ApplyEnvironmentalRoundHeal(int healAmount)
        {
            ApplySingleRoundHeal(State.Player, healAmount);
            ApplySingleRoundHeal(State.Opponent, healAmount);
        }

        private void ApplySingleRoundHeal(CombatantState target, int rawHeal)
        {
            if (!target.IsAlive || rawHeal <= 0)
            {
                return;
            }

            StatusModifierSnapshot mods = target.ComputeStatusModifiers();
            int adjusted = (int)Math.Round(rawHeal * Math.Max(0f, mods.HealingReceivedMultiplier), MidpointRounding.AwayFromZero);
            if (adjusted <= 0)
            {
                return;
            }

            int healed = target.ApplyHeal(adjusted);
            if (healed > 0)
            {
                Events.PublishHealApplied(new HealAppliedEvent(
                    State.RoundNumber,
                    target.Id,
                    sourceSpell: null,
                    healAmount: healed,
                    healthAfter: target.CurrentHealth,
                    maxHealth: target.MaxHealth));
                PublishVitals(target);
            }
        }

        private SpellSO PickRandomBluffSpell(CombatantState actor)
        {
            _bluffPoolBuffer.Clear();

            if (State.SpellDatabase != null)
            {
                IReadOnlyList<SpellSO> all = State.SpellDatabase.Spells;
                for (int i = 0; i < all.Count; i++)
                {
                    SpellSO s = all[i];
                    if (s != null && s.IsBluffEligible && !s.IsFallbackSpell && !s.TriggersRandomBluffPool)
                    {
                        _bluffPoolBuffer.Add(s);
                    }
                }
            }

            if (_bluffPoolBuffer.Count == 0)
            {
                for (int i = 0; i < actor.Loadout.Count; i++)
                {
                    SpellSO s = actor.Loadout[i];
                    if (s != null && s.IsBluffEligible && !s.IsFallbackSpell && !s.TriggersRandomBluffPool)
                    {
                        _bluffPoolBuffer.Add(s);
                    }
                }
            }

            if (_bluffPoolBuffer.Count == 0)
            {
                return null;
            }

            return _bluffPoolBuffer[Random.NextInt(0, _bluffPoolBuffer.Count)];
        }

        private bool CheckAndHandleMatchEnd(string reason)
        {
            if (!State.IsMatchActive)
            {
                return true;
            }

            bool playerDead = !State.Player.IsAlive;
            bool opponentDead = !State.Opponent.IsAlive;

            if (!playerDead && !opponentDead)
            {
                return false;
            }

            BattleOutcome outcome;
            CombatantId? winner;

            if (playerDead && opponentDead)
            {
                outcome = BattleOutcome.Draw;
                winner = null;
            }
            else if (opponentDead)
            {
                outcome = BattleOutcome.PlayerVictory;
                winner = CombatantId.Player;
            }
            else
            {
                outcome = BattleOutcome.OpponentVictory;
                winner = CombatantId.Opponent;
            }

            EndMatch(outcome, winner, reason);
            return true;
        }

        private void ResolveMaxRoundTiebreaker()
        {
            int pHp = State.Player.CurrentHealth;
            int oHp = State.Opponent.CurrentHealth;

            BattleOutcome outcome;
            CombatantId? winner;

            if (pHp > oHp)
            {
                outcome = BattleOutcome.PlayerVictory;
                winner = CombatantId.Player;
            }
            else if (oHp > pHp)
            {
                outcome = BattleOutcome.OpponentVictory;
                winner = CombatantId.Opponent;
            }
            else
            {
                outcome = BattleOutcome.Draw;
                winner = null;
            }

            EndMatch(outcome, winner, $"Max round limit ({State.Config.MaxRoundsPerMatch}) reached.");
        }

        private void EndMatch(BattleOutcome outcome, CombatantId? winner, string reason)
        {
            State.Outcome = outcome;
            Events.PublishBattleEnded(new BattleEndedEvent(
                outcome,
                winner,
                State.RoundNumber,
                State.TurnNumber,
                reason,
                State.Player.CurrentHealth,
                State.Opponent.CurrentHealth));
        }

        private void PublishVitals(CombatantState combatant)
        {
            Events.PublishVitalsChanged(new VitalsChangedEvent(
                combatant.Id,
                combatant.CurrentHealth,
                combatant.MaxHealth,
                combatant.CurrentEnergy,
                combatant.MaxEnergy,
                combatant.CurrentShield,
                combatant.MaxShield));
        }

        private static CombatantId GetOtherId(CombatantId id)
        {
            return id == CombatantId.Player ? CombatantId.Opponent : CombatantId.Player;
        }
    }
}
