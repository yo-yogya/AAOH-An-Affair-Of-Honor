using System;
using System.Collections.Generic;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.Presentation.HitFx;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Sequential Turn-Based presentation director coordinating:
    /// - Command <-> Log panel swap & strict input locking
    /// - Typewriter battle narration (§4, §6, §7)
    /// - Beat 1/2/3 HitFX on Player attacks and projectile delay on Opponent attacks (§5)
    /// - Simultaneous Beat 3 flicker + pixel-stepped HP drain (§8)
    /// - Status badge reveal synced to message typing start (§7.2)
    /// - Faint animation + blinking ▼ confirm before end-of-battle modal (§7.5)
    /// - Guaranteed failsafe timeout & try/finally state cleanup (§11)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleTurnSequenceDirector : MonoBehaviour
    {
        private enum StepKind
        {
            ShowMessage = 0,
            WaitSeconds = 1,
            PlayPlayerHitFxAndDrain = 2,
            PlayEnemyProjectileAndDrain = 3,
            AnimateHpChangeOnly = 4,
            ExitLogModeAndReturnCommand = 5,
            FinalizeCallback = 6,
            PlayFlightOnly = 7
        }

        private sealed class SequenceStep
        {
            public StepKind Kind;
            public string Text;
            public bool WaitForInput;
            public float HoldSeconds = -1f;
            public HitFxDispatchInfo HitFxInfo;
            public CombatantId HpTargetSide;
            public int HpAfter;
            public int HpMax;
            public int DamageAmount;
            public int ShieldAbsorbed;
            public bool IsCritical;
            public int HealAmount;
            public StatusEffectSO StatusEffect;
            public CombatLogEventKind EventKind;
            public CombatantId ActorSide;
            public CombatantId TargetSide;
            public SpellSO ResolvedSpell;
            public bool TriggerHpDrain;
            public bool Miss;
            public CombatantId? SyncBadgesSide;
            public ActiveStatusBadgeSnapshot[] BadgeSnapshot;
            public CombatantId? TriggerFaintVisualSide;
            public Action OnFinished;
        }

        [Header("Configuration & Scene Dependencies")]
        [SerializeField] private BattleLogConfigSO config = null;
        [SerializeField] private BattleLogPanelUI logPanel = null;
        [SerializeField] private BattleHUDController battleHud = null;
        [SerializeField] private AAOHBattleHudFantasyBridge battleBridge = null;
        [SerializeField] private BattleHitFxCoordinator hitFxCoordinator = null;
        [SerializeField] private PlayerImpactFeedbackUI playerImpactFeedback = null;
        [SerializeField] private ArenaVisualController arenaVisuals = null;
        [SerializeField] private VFXPoolManager vfxPoolManager = null;
        [SerializeField] private AudioManager audioManager = null;
        [SerializeField] private BattleMoveAudioDirector moveAudioDirector = null;
        [SerializeField] private SpriteOpponentStandInSource opponentStandIn = null;

        private readonly Queue<SequenceStep> _queue = new Queue<SequenceStep>(32);
        private CombatManager _combatManager;
        private SequenceStep _activeStep;
        private Action _pendingContinuation;
        private Action _pendingFailSafeContinuation;
        private bool _isPlayingSequence;
        private bool _suppressPresentation;
        private bool _waitingStepFlagA;
        private bool _waitingStepFlagB;
        private float _stepTimerRemaining;
        private float _sequenceTotalElapsed;
        private BattleEndedEvent? _deferredEndEvent;

        public bool IsSequencePlaying => _isPlayingSequence;
        public BattleLogConfigSO Config => ResolveConfig();

        private void OnDisable()
        {
            AbortAndCleanup(snapToLiveState: true, invokePendingContinuation: false);
        }

        private void OnDestroy()
        {
            UnbindCombatManager();
        }

        private void Update()
        {
            if (!_isPlayingSequence)
            {
                return;
            }

            BattleLogConfigSO cfg = ResolveConfig();
            float dt = Mathf.Min(Mathf.Max(0f, Time.unscaledDeltaTime), cfg.MaxFrameDtSeconds) * Mathf.Max(0f, Time.timeScale);
            if (dt <= 0f)
            {
                return;
            }

            try
            {
                _sequenceTotalElapsed += dt;
                if (_sequenceTotalElapsed >= cfg.FailsafeTurnTimeoutSeconds &&
                    (_activeStep == null || _activeStep.Kind != StepKind.ShowMessage || !_activeStep.WaitForInput))
                {
                    TriggerFailsafeRecovery("Turn presentation exceeded failsafe timeout.");
                    return;
                }

                TickActiveStep(dt);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BattleTurnSequenceDirector] Exception during sequence tick: {ex}");
                TriggerFailsafeRecovery("Unhandled sequence exception.");
            }
        }

        public void BindCombatManager(CombatManager combatManager)
        {
            UnbindCombatManager();
            _combatManager = combatManager;
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnActionPresentationPending = HandleActionPresentationPending;
            _combatManager.OnPhaseTransitionPresentationPending = HandlePhaseTransitionPresentationPending;
            _combatManager.OnBattleStarted += HandleBattleStarted;
            _combatManager.OnPacingModeChanged += HandlePacingModeChanged;

            if (vfxPoolManager == null)
            {
                TryGetComponent(out vfxPoolManager);
            }

            if (audioManager == null)
            {
                TryGetComponent(out audioManager);
            }

            if (moveAudioDirector == null)
            {
                TryGetComponent(out moveAudioDirector);
            }

            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.SetAudioDirector(moveAudioDirector);
            }

            if (audioManager != null)
            {
                audioManager.ShouldSuppressLegacySpellSfx = s => arenaVisuals != null && s != null && s.BaseDamage > 0;
                audioManager.SuppressNonMoveSfxForCoveredTurn = false;
            }

            if (arenaVisuals != null)
            {
                arenaVisuals.DeferTurnBasedSpellVfxToSequencer = _combatManager.PacingMode == CombatPacingMode.TurnBased;
                arenaVisuals.OnSpellVisualPlayed -= HandleLaunch;
                arenaVisuals.OnSpellVisualPlayed += HandleLaunch;
                arenaVisuals.OnDamageArrived += HandleRealTimeContact;
                arenaVisuals.ReduceFlashing = () => hitFxCoordinator != null && hitFxCoordinator.IsEffectiveReduceFlashingActive;
                if (vfxPoolManager != null)
                    vfxPoolManager.DeferImpactToArena = arenaVisuals.DeferDamageUntilContact;
            }

            ApplyPresentationDeferralFlags(defer: _combatManager.PacingMode == CombatPacingMode.TurnBased);
        }

        public void UnbindCombatManager()
        {
            AbortAndCleanup(snapToLiveState: true);

            if (arenaVisuals != null)
            {
                arenaVisuals.DeferTurnBasedSpellVfxToSequencer = false;
                arenaVisuals.OnSpellVisualPlayed -= HandleLaunch;
                arenaVisuals.OnDamageArrived -= HandleRealTimeContact;
                arenaVisuals.ReduceFlashing = null;
                if (vfxPoolManager != null)
                    vfxPoolManager.DeferImpactToArena = null;
            }

            if (audioManager != null)
            {
                audioManager.ShouldSuppressLegacySpellSfx = null;
                audioManager.SuppressNonMoveSfxForCoveredTurn = false;
            }

            if (moveAudioDirector != null)
            {
                moveAudioDirector.AbortAllImmediate();
            }

            ApplyPresentationDeferralFlags(defer: false);

            if (_combatManager != null)
            {
                if (_combatManager.OnActionPresentationPending == (Func<TurnActionPresentationBatch, Action, bool>)HandleActionPresentationPending)
                {
                    _combatManager.OnActionPresentationPending = null;
                }
                if (_combatManager.OnPhaseTransitionPresentationPending == (Func<TurnPhaseTransitionBatch, Action, bool>)HandlePhaseTransitionPresentationPending)
                {
                    _combatManager.OnPhaseTransitionPresentationPending = null;
                }

                _combatManager.OnBattleStarted -= HandleBattleStarted;
                _combatManager.OnPacingModeChanged -= HandlePacingModeChanged;
                _combatManager = null;
            }
        }

        public void NotifyPlayerActionSubmitted()
        {
            if (_combatManager == null || _combatManager.PacingMode != CombatPacingMode.TurnBased)
            {
                return;
            }

            EnsureEnteredLogMode();
        }

        public void AbortAndCleanup(bool snapToLiveState)
        {
            AbortAndCleanup(snapToLiveState, invokePendingContinuation: true);
        }

        public void AbortAndCleanup(bool snapToLiveState, bool invokePendingContinuation)
        {
            if (arenaVisuals != null) arenaVisuals.CancelFlights();
            Action pending = invokePendingContinuation ? (_pendingFailSafeContinuation ?? _pendingContinuation) : null;
            _pendingFailSafeContinuation = null;
            _pendingContinuation = null;

            _queue.Clear();
            _activeStep = null;
            _isPlayingSequence = false;
            _sequenceTotalElapsed = 0f;
            _waitingStepFlagA = false;
            _waitingStepFlagB = false;
            _deferredEndEvent = null;

            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.AbortAndCleanup();
            }
            audioManager?.StopEffects();
            PlayerImpactFeedbackUI impactUi = ResolvePlayerImpactFeedback();
            if (impactUi != null)
            {
                impactUi.ClearImmediate();
            }
            if (moveAudioDirector != null)
            {
                moveAudioDirector.ExitAnimationPhase(0.05f);
            }
            if (audioManager != null)
            {
                audioManager.SuppressNonMoveSfxForCoveredTurn = false;
            }
            if (logPanel != null)
            {
                logPanel.ExitLogModeImmediate();
            }

            if (snapToLiveState && _combatManager?.State != null)
            {
                if (battleHud != null)
                {
                    battleHud.SnapHpAndVitalsToState(_combatManager.State);
                }
                if (battleBridge != null)
                {
                    battleBridge.SnapFloatingPlatesToState(_combatManager.State);
                }
            }

            if (pending != null)
            {
                bool prevSuppress = _suppressPresentation;
                _suppressPresentation = true;
                try
                {
                    pending.Invoke();
                }
                finally
                {
                    _suppressPresentation = prevSuppress;
                }
            }

            if (snapToLiveState && _combatManager?.State != null)
            {
                if (battleHud != null)
                {
                    battleHud.SnapHpAndVitalsToState(_combatManager.State);
                }
                if (battleBridge != null)
                {
                    battleBridge.SnapFloatingPlatesToState(_combatManager.State);
                }
            }

            if (battleHud != null)
            {
                battleHud.SetTurnSequenceLock(false);
                if (_combatManager == null ||
                    !_combatManager.IsMatchActive ||
                    _combatManager.PacingMode == CombatPacingMode.RealTime ||
                    _combatManager.State?.ActiveCombatantId == CombatantId.Player)
                {
                    battleHud.SetCommandOrLogMode(logMode: false);
                }
            }
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            _queue.Clear();
            _activeStep = null;
            _isPlayingSequence = false;
            _deferredEndEvent = null;
            _pendingContinuation = null;
            _pendingFailSafeContinuation = null;

            if (opponentStandIn != null)
            {
                opponentStandIn.ResetFaintVisual();
            }
            ApplyPresentationDeferralFlags(defer: evt.PacingMode == CombatPacingMode.TurnBased);
            if (arenaVisuals != null)
            {
                arenaVisuals.DeferTurnBasedSpellVfxToSequencer = evt.PacingMode == CombatPacingMode.TurnBased;
            }

            if (battleHud != null)
            {
                battleHud.SetTurnSequenceLock(false);
                battleHud.SetCommandOrLogMode(logMode: false);
            }
        }

        private void HandlePacingModeChanged(PacingModeChangedEvent evt)
        {
            bool isTurnBased = evt.PacingMode == CombatPacingMode.TurnBased;
            if (!isTurnBased)
            {
                AbortAndCleanup(snapToLiveState: true);
            }

            ApplyPresentationDeferralFlags(defer: isTurnBased);
            if (arenaVisuals != null)
            {
                arenaVisuals.DeferTurnBasedSpellVfxToSequencer = isTurnBased;
            }
        }

        private bool HandleActionPresentationPending(TurnActionPresentationBatch batch, Action continueTurn)
        {
            if (_suppressPresentation || batch == null || logPanel == null || battleHud == null)
            {
                return false;
            }

            try
            {
                EnsureEnteredLogMode();
                _queue.Clear();
                _activeStep = null;
                _sequenceTotalElapsed = 0f;
                _pendingContinuation = continueTurn;
                _pendingFailSafeContinuation = continueTurn;

                EnqueueActionBatchSteps(batch, continueTurn);
                BeginSequenceExecution();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BattleTurnSequenceDirector] Failed starting action sequence: {ex}");
                TriggerFailsafeRecovery("Failed starting action presentation.");
                return false;
            }
        }

        private bool HandlePhaseTransitionPresentationPending(TurnPhaseTransitionBatch batch, Action continueTransition)
        {
            if (_suppressPresentation || batch == null || logPanel == null || battleHud == null)
            {
                return false;
            }

            try
            {
                _queue.Clear();
                _activeStep = null;
                _sequenceTotalElapsed = 0f;
                _pendingContinuation = continueTransition;
                _pendingFailSafeContinuation = continueTransition;

                EnqueueTransitionBatchSteps(batch, continueTransition);
                if (_queue.Count == 0)
                {
                    _pendingContinuation = null;
                    _pendingFailSafeContinuation = null;
                    return false;
                }

                EnsureEnteredLogMode();
                BeginSequenceExecution();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BattleTurnSequenceDirector] Failed starting phase transition sequence: {ex}");
                TriggerFailsafeRecovery("Failed starting phase transition presentation.");
                return false;
            }
        }

        private void EnqueueActionBatchSteps(TurnActionPresentationBatch batch, Action continueTurn)
        {
            BattleLogConfigSO cfg = ResolveConfig();
            List<CombatLogEntry> entries = batch.Entries;
            int idx = 0;

            bool isCoveredSpell = moveAudioDirector != null && moveAudioDirector.IsSpellCovered(batch.ResolvedSpell);
            if (audioManager != null)
            {
                audioManager.SuppressNonMoveSfxForCoveredTurn = isCoveredSpell;
            }

            // 1. "<A> used <MOVE>!" stays visible through animations
            if (idx < entries.Count && entries[idx].Kind == CombatLogEventKind.MoveUsed)
            {
                string usedText = BattleLogMessageFormatter.FormatEntry(cfg, entries[idx]);
                idx++;
                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.ShowMessage,
                    Text = usedText,
                    WaitForInput = false,
                    HoldSeconds = cfg.PreAnimationPauseSeconds
                });
            }

            if (idx < entries.Count && entries[idx].Kind == CombatLogEventKind.BluffBecameMove)
            {
                CombatLogEntry bluffEntry = entries[idx];
                string bluffMoveText = BattleLogMessageFormatter.FormatEntry(cfg, bluffEntry);
                idx++;
                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.ShowMessage,
                    Text = bluffMoveText,
                    EventKind = CombatLogEventKind.BluffBecameMove,
                    ActorSide = bluffEntry.ActorId,
                    ResolvedSpell = bluffEntry.ResolvedSpell,
                    WaitForInput = false,
                    HoldSeconds = cfg.PreAnimationPauseSeconds
                });
            }

            // 2. Miss or Bluff Dodge ("doesn't affect"): no HitFX, no flicker, no HP change
            if (batch.DidMiss)
            {
                if (arenaVisuals != null && batch.ResolvedSpell != null)
                    _queue.Enqueue(new SequenceStep
                    {
                        Kind = StepKind.PlayFlightOnly, ActorSide = batch.ActorId,
                        TargetSide = batch.TargetId, ResolvedSpell = batch.ResolvedSpell, Miss = true
                    });
                EnqueueRemainingEntries(entries, idx);
                EnqueueContinuationFinalize(continueTurn);
                return;
            }

            // 3. Hit animation + Beat 3 simultaneous HP drain (Player -> Opponent) or Projectile + Player HP drain (Opponent -> Player)
            bool hasTargetDamageEntry = false;
            CombatLogEntry damageEntry = null;
            while (idx < entries.Count && entries[idx].Kind == CombatLogEventKind.TargetDamaged)
            {
                hasTargetDamageEntry = true;
                damageEntry = entries[idx];
                idx++;
            }

            if (hasTargetDamageEntry && damageEntry != null)
            {
                int shieldBlocked = 0;
                bool hasCrit = batch.HasHitFxInfo && batch.HitFxInfo.IsCritical;
                for (int lookahead = idx; lookahead < entries.Count; lookahead++)
                {
                    CombatLogEventKind k = entries[lookahead].Kind;
                    if (k == CombatLogEventKind.ShieldAbsorbedAll)
                    {
                        shieldBlocked = Math.Max(shieldBlocked, entries[lookahead].Amount);
                    }
                    else if (k == CombatLogEventKind.CriticalHit)
                    {
                        hasCrit = true;
                    }
                }

                if (batch.ActorId == CombatantId.Player &&
                    batch.TargetId == CombatantId.Opponent &&
                    batch.HasHitFxInfo &&
                    hitFxCoordinator != null)
                {
                    if (arenaVisuals != null && batch.ResolvedSpell != null)
                        _queue.Enqueue(new SequenceStep
                        {
                            Kind = StepKind.PlayFlightOnly, ActorSide = batch.ActorId,
                            TargetSide = batch.TargetId, ResolvedSpell = batch.ResolvedSpell, IsCritical = hasCrit
                        });
                    _queue.Enqueue(new SequenceStep
                    {
                        Kind = StepKind.PlayPlayerHitFxAndDrain,
                        HitFxInfo = batch.HitFxInfo,
                        ActorSide = batch.ActorId,
                        TargetSide = batch.TargetId,
                        ResolvedSpell = batch.ResolvedSpell,
                        HpTargetSide = damageEntry.HpTargetId,
                        HpAfter = damageEntry.HpAfter,
                        HpMax = damageEntry.HpMax,
                        DamageAmount = damageEntry.Amount,
                        ShieldAbsorbed = shieldBlocked,
                        IsCritical = hasCrit,
                        TriggerHpDrain = damageEntry.HasHpChange
                    });
                }
                else
                {
                    _queue.Enqueue(new SequenceStep
                    {
                        Kind = StepKind.PlayEnemyProjectileAndDrain,
                        ActorSide = batch.ActorId,
                        TargetSide = batch.TargetId,
                        ResolvedSpell = batch.ResolvedSpell,
                        HpTargetSide = damageEntry.HpTargetId,
                        HpAfter = damageEntry.HpAfter,
                        HpMax = damageEntry.HpMax,
                        DamageAmount = damageEntry.Amount,
                        ShieldAbsorbed = shieldBlocked,
                        IsCritical = hasCrit,
                        TriggerHpDrain = damageEntry.HasHpChange
                    });
                }
            }
            else
            {
                // Self-utility / heal / buff casts to opposing side launch projectile cleanly only across arena
                if (arenaVisuals != null && batch.ResolvedSpell != null && batch.ActorId != batch.TargetId)
                {
                    _queue.Enqueue(new SequenceStep
                    {
                        Kind = StepKind.PlayEnemyProjectileAndDrain,
                        ActorSide = batch.ActorId,
                        TargetSide = batch.TargetId,
                        ResolvedSpell = batch.ResolvedSpell,
                        TriggerHpDrain = false
                    });
                }
            }

            // 4. Post-hit lines: Crit -> Effectiveness -> Shield -> Thorns -> Heal -> Recoil -> Cleanses/Stats/Status -> Faint (▼)
            EnqueueRemainingEntries(entries, idx);
            EnqueueContinuationFinalize(continueTurn);
        }

        private void EnqueueTransitionBatchSteps(TurnPhaseTransitionBatch batch, Action continueTransition)
        {
            BattleLogConfigSO cfg = ResolveConfig();
            EnqueueRemainingEntries(batch.Entries, 0);

            if (batch.EndEvent.HasValue)
            {
                _deferredEndEvent = batch.EndEvent;
                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.FinalizeCallback,
                    OnFinished = () =>
                    {
                        _pendingFailSafeContinuation = null;
                        _pendingContinuation = null;
                        _isPlayingSequence = false;
                        continueTransition?.Invoke();
                        if (_deferredEndEvent.HasValue)
                        {
                            BattleEndedEvent evt = _deferredEndEvent.Value;
                            _deferredEndEvent = null;
                            if (battleHud != null)
                            {
                                battleHud.ShowDeferredBattleResult(evt);
                            }
                        }
                    }
                });
                return;
            }

            if (batch.NextIsPlayerTurn && batch.HasNextTurnEvent)
            {
                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.WaitSeconds,
                    HoldSeconds = cfg.PanelSwapPauseSeconds
                });
                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.ExitLogModeAndReturnCommand,
                    OnFinished = () =>
                    {
                        _pendingFailSafeContinuation = null;
                        _pendingContinuation = null;
                        _isPlayingSequence = false;
                        continueTransition?.Invoke();
                    }
                });
                return;
            }

            EnqueueContinuationFinalize(continueTransition);
        }

        private void EnqueueRemainingEntries(List<CombatLogEntry> entries, int startIndex)
        {
            BattleLogConfigSO cfg = ResolveConfig();
            for (int i = startIndex; i < entries.Count; i++)
            {
                CombatLogEntry entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                string text = BattleLogMessageFormatter.FormatEntry(cfg, entry);

                if (entry.HasHpChange)
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        _queue.Enqueue(new SequenceStep
                        {
                            Kind = StepKind.ShowMessage,
                            Text = text,
                            EventKind = entry.Kind,
                            ActorSide = entry.ActorId,
                            TargetSide = entry.TargetId,
                            StatusEffect = entry.StatusEffect,
                            DamageAmount = entry.Amount,
                            HealAmount = entry.Amount,
                            WaitForInput = entry.WaitForInput,
                            SyncBadgesSide = entry.SyncBadgesForSide,
                            BadgeSnapshot = entry.StatusSnapshotAfter
                        });
                    }

                    _queue.Enqueue(new SequenceStep
                    {
                        Kind = StepKind.AnimateHpChangeOnly,
                        HpTargetSide = entry.HpTargetId,
                        HpAfter = entry.HpAfter,
                        HpMax = entry.HpMax
                    });
                    continue;
                }

                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                _queue.Enqueue(new SequenceStep
                {
                    Kind = StepKind.ShowMessage,
                    Text = text,
                    EventKind = entry.Kind,
                    ActorSide = entry.ActorId,
                    TargetSide = entry.TargetId,
                    StatusEffect = entry.StatusEffect,
                    DamageAmount = entry.Amount,
                    HealAmount = entry.Amount,
                    WaitForInput = entry.WaitForInput,
                    SyncBadgesSide = entry.SyncBadgesForSide,
                    BadgeSnapshot = entry.StatusSnapshotAfter,
                    TriggerFaintVisualSide = entry.Kind == CombatLogEventKind.Faint ? entry.TargetId : (CombatantId?)null
                });
            }
        }

        private void EnqueueContinuationFinalize(Action continuation)
        {
            _queue.Enqueue(new SequenceStep
            {
                Kind = StepKind.FinalizeCallback,
                OnFinished = () =>
                {
                    if (moveAudioDirector != null && moveAudioDirector.IsInAnimationPhase)
                    {
                        moveAudioDirector.ExitAnimationPhase(0.08f);
                    }
                    if (audioManager != null)
                    {
                        audioManager.SuppressNonMoveSfxForCoveredTurn = false;
                    }
                    _pendingFailSafeContinuation = null;
                    _pendingContinuation = null;
                    _isPlayingSequence = false;
                    continuation?.Invoke();
                }
            });
        }

        private void EnsureEnteredLogMode()
        {
            if (battleHud != null)
            {
                battleHud.SetTurnSequenceLock(true);
                battleHud.SetCommandOrLogMode(logMode: true);
            }
            else if (logPanel != null)
            {
                logPanel.EnterLogMode();
            }
        }

        private void BeginSequenceExecution()
        {
            _isPlayingSequence = true;
            AdvanceToNextStep();
        }

        private void AdvanceToNextStep()
        {
            if (_queue.Count == 0)
            {
                _activeStep = null;
                _isPlayingSequence = false;
                return;
            }

            _activeStep = _queue.Dequeue();
            _waitingStepFlagA = false;
            _waitingStepFlagB = false;
            _stepTimerRemaining = 0f;

            switch (_activeStep.Kind)
            {
                case StepKind.ShowMessage:
                    if (_activeStep.SyncBadgesSide.HasValue && battleHud != null)
                    {
                        battleHud.ApplyStatusBadgeSnapshot(_activeStep.SyncBadgesSide.Value, _activeStep.BadgeSnapshot);
                    }

                    if (_activeStep.TriggerFaintVisualSide == CombatantId.Opponent && opponentStandIn != null)
                    {
                        opponentStandIn.PlayFaintVisual();
                    }

                    TriggerDeferredMessageEffects(_activeStep);

                    _waitingStepFlagA = true;
                    logPanel.ShowMessage(
                        _activeStep.Text,
                        _activeStep.WaitForInput,
                        _activeStep.HoldSeconds,
                        leaveVisibleOnComplete: true,
                        onComplete: () => _waitingStepFlagA = false);
                    break;

                case StepKind.WaitSeconds:
                    _stepTimerRemaining = Mathf.Max(0f, _activeStep.HoldSeconds);
                    if (_stepTimerRemaining <= 0.0001f)
                    {
                        AdvanceToNextStep();
                    }
                    break;

                case StepKind.PlayPlayerHitFxAndDrain:
                    if (arenaVisuals == null && moveAudioDirector != null && moveAudioDirector.IsSpellCovered(_activeStep.ResolvedSpell))
                    {
                        moveAudioDirector.EnterAnimationPhase(_activeStep.ResolvedSpell, _activeStep.ActorSide, 8.0f);
                    }

                    _waitingStepFlagA = true;
                    _waitingStepFlagB = _activeStep.TriggerHpDrain;

                    SequenceStep fxStep = _activeStep;
                    if (arenaVisuals != null)
                    {
                        moveAudioDirector?.ExitAnimationPhase(.07f);
                        PlayContactSound(fxStep.HitFxInfo);
                    }
                    bool accepted = hitFxCoordinator.PlayHitSequenceForLog(
                        fxStep.HitFxInfo,
                        onBlinkStarted: () =>
                        {
                            // Resolve damage on the final reaction beat, while the impact dissipates.
                            TriggerHitImpactEffects(fxStep);
                            if (fxStep.TriggerHpDrain)
                            {
                                StartHpAnimationForSide(fxStep.HpTargetSide, fxStep.HpAfter, fxStep.HpMax, () => _waitingStepFlagB = false);
                            }
                            else
                            {
                                _waitingStepFlagB = false;
                            }
                        },
                        onDone: () => _waitingStepFlagA = false,
                        contactDuration: arenaVisuals != null ? arenaVisuals.ContactDuration : 0);

                    if (!accepted)
                    {
                        _waitingStepFlagA = false;
                        TriggerHitImpactEffects(fxStep);
                        if (fxStep.TriggerHpDrain)
                        {
                            StartHpAnimationForSide(fxStep.HpTargetSide, fxStep.HpAfter, fxStep.HpMax, () => _waitingStepFlagB = false);
                        }
                        else
                        {
                            _waitingStepFlagB = false;
                        }
                    }
                    break;

                case StepKind.PlayFlightOnly:
                case StepKind.PlayEnemyProjectileAndDrain:
                    _waitingStepFlagA = true;
                    _waitingStepFlagB = false;

                    if (arenaVisuals != null && _activeStep.ResolvedSpell != null)
                    {
                        float projSec = Mathf.Max(0.10f, arenaVisuals.ProjectileTravelSeconds);
                        arenaVisuals.PlaySpellVisual(_activeStep.ActorSide, _activeStep.TargetSide, _activeStep.ResolvedSpell,
                            _activeStep.Miss, _activeStep.ShieldAbsorbed > 0 && _activeStep.DamageAmount == 0, _activeStep.IsCritical);
                        // Animated flights signal contact directly. Only the legacy prefab path needs a timer.
                        _stepTimerRemaining = arenaVisuals.IsProjectileTraveling ? 0f : projSec;
                    }
                    else
                    {
                        _stepTimerRemaining = 0.01f;
                    }
                    break;

                case StepKind.AnimateHpChangeOnly:
                    _waitingStepFlagA = true;
                    StartHpAnimationForSide(_activeStep.HpTargetSide, _activeStep.HpAfter, _activeStep.HpMax, () => _waitingStepFlagA = false);
                    break;

                case StepKind.ExitLogModeAndReturnCommand:
                {
                    Action cb = _activeStep.OnFinished;
                    _activeStep = null;
                    if (battleHud != null)
                    {
                        battleHud.SetTurnSequenceLock(false);
                        battleHud.SetCommandOrLogMode(logMode: false);
                    }
                    else if (logPanel != null)
                    {
                        logPanel.ExitLogModeImmediate();
                    }
                    cb?.Invoke();
                    AdvanceToNextStep();
                    break;
                }

                case StepKind.FinalizeCallback:
                {
                    Action cb = _activeStep.OnFinished;
                    _activeStep = null;
                    cb?.Invoke();
                    AdvanceToNextStep();
                    break;
                }
            }
        }

        private void TickActiveStep(float dt)
        {
            if (_activeStep == null)
            {
                return;
            }

            switch (_activeStep.Kind)
            {
                case StepKind.ShowMessage:
                case StepKind.AnimateHpChangeOnly:
                    if (!_waitingStepFlagA)
                    {
                        AdvanceToNextStep();
                    }
                    break;

                case StepKind.WaitSeconds:
                    _stepTimerRemaining -= dt;
                    if (_stepTimerRemaining <= 0f)
                    {
                        AdvanceToNextStep();
                    }
                    break;

                case StepKind.PlayPlayerHitFxAndDrain:
                    if (!_waitingStepFlagA && !_waitingStepFlagB)
                    {
                        AdvanceToNextStep();
                    }
                    break;

                case StepKind.PlayFlightOnly:
                case StepKind.PlayEnemyProjectileAndDrain:
                    if (_waitingStepFlagA)
                    {
                        _stepTimerRemaining -= dt;
                        if (_stepTimerRemaining <= 0f && (arenaVisuals == null || !arenaVisuals.IsProjectileTraveling))
                        {
                            _waitingStepFlagA = false;
                            if (_activeStep.Kind == StepKind.PlayFlightOnly)
                            {
                                AdvanceToNextStep();
                                break;
                            }
                            if (moveAudioDirector != null && moveAudioDirector.IsInAnimationPhase)
                            {
                                moveAudioDirector.ExitAnimationPhase(0.05f);
                            }
                            if (arenaVisuals != null && !_activeStep.Miss &&
                                (_activeStep.DamageAmount > 0 || _activeStep.ShieldAbsorbed > 0))
                                PlayContactSound(DescribeHit(_activeStep));
                            TriggerHitImpactEffects(_activeStep);
                            if (_activeStep.TriggerHpDrain)
                            {
                                _waitingStepFlagB = true;
                                StartHpAnimationForSide(_activeStep.HpTargetSide, _activeStep.HpAfter, _activeStep.HpMax, () => _waitingStepFlagB = false);
                            }
                            else
                            {
                                AdvanceToNextStep();
                            }
                        }
                    }
                    else if (!_waitingStepFlagB)
                    {
                        AdvanceToNextStep();
                    }
                    break;
            }
        }

        private void StartHpAnimationForSide(CombatantId side, int targetHp, int maxHp, Action onDone)
        {
            bool hudWaiting = battleHud != null && battleHud.AnimateHpTo(side, targetHp, maxHp, onDone);
            if (side == CombatantId.Opponent && battleBridge != null)
            {
                battleBridge.AnimateOpponentFloatingPlateHp(targetHp, maxHp);
            }

            if (!hudWaiting)
            {
                onDone?.Invoke();
            }
        }

        private void ApplyPresentationDeferralFlags(bool defer)
        {
            if (battleHud != null)
            {
                battleHud.DeferHpDisplayToDirector = defer;
                battleHud.DeferFloatingPopupsToDirector = defer;
                battleHud.DeferStatusBadgeRefreshToDirector = defer;
                battleHud.DeferResultModalToDirector = defer;
            }

            if (battleBridge != null)
            {
                battleBridge.DeferHpDisplayToDirector = defer;
            }

            if (vfxPoolManager != null)
            {
                vfxPoolManager.DeferTurnBasedVfxToDirector = defer;
            }
        }

        private void TriggerHitImpactEffects(SequenceStep step)
        {
            if (step == null)
            {
                return;
            }

            if (vfxPoolManager != null && (arenaVisuals == null || arenaVisuals.ContactDuration <= 0))
            {
                vfxPoolManager.PlayDeferredDamageImpact(step.TargetSide, step.ResolvedSpell, step.DamageAmount, step.ShieldAbsorbed, step.IsCritical);
            }

            if (battleHud != null)
            {
                battleHud.SpawnDamagePopupImmediate(step.TargetSide, step.DamageAmount, step.ShieldAbsorbed, step.IsCritical);
            }

            if (step.TargetSide == CombatantId.Player && (step.DamageAmount > 0 || step.ShieldAbsorbed > 0))
            {
                PlayerImpactFeedbackUI impactUi = ResolvePlayerImpactFeedback();
                if (impactUi != null)
                {
                    impactUi.PlayPlayerImpact(step.ResolvedSpell, step.DamageAmount, step.ShieldAbsorbed, step.IsCritical,
                        heavy: HitResponse.Evaluate(_combatManager.State, DescribeHit(step)).Heavy);
                }
            }
        }

        private PlayerImpactFeedbackUI ResolvePlayerImpactFeedback()
        {
            if (playerImpactFeedback == null)
            {
                TryGetComponent(out playerImpactFeedback);
            }
            return playerImpactFeedback;
        }

        private void TriggerDeferredMessageEffects(SequenceStep step)
        {
            if (step == null)
            {
                return;
            }

            switch (step.EventKind)
            {
                case CombatLogEventKind.BluffBecameMove:
                    if (battleHud != null && step.ResolvedSpell != null)
                    {
                        battleHud.SpawnNotePopupImmediate(step.ActorSide, $"BLUFF: {step.ResolvedSpell.DisplayName}", isStatusAccent: true);
                    }
                    break;

                case CombatLogEventKind.Miss:
                case CombatLogEventKind.NoEffect:
                    if (battleHud != null)
                    {
                        battleHud.SpawnNotePopupImmediate(step.TargetSide, step.EventKind == CombatLogEventKind.NoEffect ? "DODGED!" : "MISS!", isStatusAccent: false);
                    }
                    break;

                case CombatLogEventKind.ActionPrevented:
                    if (battleHud != null)
                    {
                        battleHud.SpawnNotePopupImmediate(step.ActorSide, "SKIPPED!", isStatusAccent: false);
                    }
                    break;

                case CombatLogEventKind.HealApplied:
                case CombatLogEventKind.StatusTickHeal:
                case CombatLogEventKind.TerrainHeal:
                    if (step.EventKind == CombatLogEventKind.HealApplied) audioManager?.PlayAccent(true);
                    if (vfxPoolManager != null)
                    {
                        vfxPoolManager.PlayDeferredHealVfx(step.TargetSide, step.HealAmount);
                    }
                    if (battleHud != null)
                    {
                        battleHud.SpawnHealPopupImmediate(step.TargetSide, step.HealAmount);
                    }
                    break;

                case CombatLogEventKind.StatusInflicted:
                    audioManager?.PlayAccent(false);
                    if (vfxPoolManager != null)
                    {
                        vfxPoolManager.PlayDeferredStatusVfx(step.TargetSide, step.StatusEffect, isTick: false);
                    }
                    if (battleHud != null)
                    {
                        battleHud.SpawnStatusPopupImmediate(step.TargetSide, step.StatusEffect);
                    }
                    break;

                case CombatLogEventKind.StatusTickDamage:
                    if (vfxPoolManager != null)
                    {
                        vfxPoolManager.PlayDeferredStatusVfx(step.TargetSide, step.StatusEffect, isTick: true);
                    }
                    if (battleHud != null)
                    {
                        battleHud.SpawnDamagePopupImmediate(step.TargetSide, step.DamageAmount, 0, false);
                    }
                    break;
            }
        }

        private HitFxDispatchInfo DescribeHit(SequenceStep step) => new HitFxDispatchInfo(
            step.ActorSide, step.TargetSide, step.ResolvedSpell, step.DamageAmount, step.ShieldAbsorbed,
            _combatManager.State.GetCombatant(step.TargetSide).MaxHealth, step.IsCritical);

        private void PlayContactSound(in HitFxDispatchInfo hit)
        {
            audioManager?.PlayContact(hit.ResolvedSpell, moveAudioDirector?.AudioTable,
                hit.DamageDealt <= 0 && hit.ShieldAbsorbed > 0, HitResponse.Evaluate(_combatManager.State, hit));
        }

        private void HandleRealTimeContact(DamageDealtEvent damage)
        {
            var hit = new HitFxDispatchInfo(damage.Attacker, damage.Defender, damage.SourceSpell,
                damage.DamageAmount, damage.ShieldAbsorbed, damage.DefenderMaxHealth, damage.IsCritical);
            PlayContactSound(hit);
            if (damage.Defender == CombatantId.Player)
                ResolvePlayerImpactFeedback()?.PlayPlayerImpact(damage.SourceSpell, damage.DamageAmount,
                    damage.ShieldAbsorbed, damage.IsCritical, heavy: HitResponse.Evaluate(_combatManager.State, hit).Heavy);
            else if (damage.DamageAmount > 0 && hitFxCoordinator != null && !hitFxCoordinator.IsPlaying)
                hitFxCoordinator.PlayHitSequenceForLog(hit, null, null, .96f);
        }

        private void HandleLaunch(CombatantId caster, SpellSO spell, bool didMiss)
        {
            if (_combatManager == null || spell == null || spell.BaseDamage <= 0) return;
            if (didMiss || moveAudioDirector == null || !moveAudioDirector.IsSpellCovered(spell))
            {
                audioManager?.PlayCast(spell, didMiss);
                return;
            }
            bool realTime = _combatManager.PacingMode == CombatPacingMode.RealTime;
            var beat = realTime ? BattleSoundVisualBeat.RealTimeCast : caster == CombatantId.Opponent
                ? BattleSoundVisualBeat.EnemyProjectile : BattleSoundVisualBeat.StrikeStart;
            moveAudioDirector.EnterAnimationPhase(spell, caster, arenaVisuals.ProjectileTravelSeconds + .06f);
            moveAudioDirector.TriggerVisualBeat(beat, spell, caster);
        }

        private BattleLogConfigSO ResolveConfig()
        {
            if (config == null)
            {
                config = BattleLogConfigSO.CreateTransient();
            }
            return config;
        }

        private void TriggerFailsafeRecovery(string reason)
        {
            Debug.LogWarning($"[BattleTurnSequenceDirector] Failsafe recovery triggered: {reason}");
            AbortAndCleanup(snapToLiveState: true);
        }
    }
}
