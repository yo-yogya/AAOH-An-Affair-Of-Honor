using System;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Thin scene coordinator bridging Pre-Battle Setup UI, Battle HUD, Audio/VFX Presentation,
    /// and Phase 2's CombatManager. Supports both Turn-Based and optional Real-Time pacing modes.
    /// </summary>
    public sealed class BattleSessionController : MonoBehaviour
    {
        [Header("UI Wiring")]
        [SerializeField] private PreBattleSetupUI setupUI = null;
        [SerializeField] private BattleHUDController battleHud = null;

        [Header("Optional Audio & VFX Presentation")]
        [SerializeField] private AudioManager audioManager = null;
        [SerializeField] private VFXPoolManager vfxPoolManager = null;
        [SerializeField] private BattleHitFxCoordinator hitFxCoordinator = null;

        [Header("AI Settings")]
        [Min(0.1f)] [SerializeField] private float defaultAiThinkDelay = 0.85f;
        [SerializeField] private bool startInSetupScreen = true;

        private readonly CombatManager _combatManager = new CombatManager();
        private AICombatController _opponentAi;
        private MatchSetup _lastMatchSetup;
        private float _aiThinkTimer;
        private bool _waitingForAiMove;

        public CombatManager CombatManager => _combatManager;
        public bool IsHitFxPlaying => hitFxCoordinator != null && hitFxCoordinator.IsPlaying;

        private void Awake()
        {
            if (hitFxCoordinator == null)
            {
                TryGetComponent(out hitFxCoordinator);
            }

            if (battleHud != null)
            {
                battleHud.BindCombatManager(_combatManager, SubmitPlayerSpellCast, RestartLastMatch, ReturnToSetup);
            }

            if (audioManager != null)
            {
                audioManager.BindCombatManager(_combatManager);
            }

            if (vfxPoolManager != null)
            {
                vfxPoolManager.BindCombatManager(_combatManager);
            }

            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.BindCombatManager(_combatManager, this);
            }

            if (setupUI != null)
            {
                setupUI.OnMatchSetupConfirmed += StartMatchFromSetup;
            }
        }

        private void Start()
        {
            if (startInSetupScreen)
            {
                ShowSetupScreen();
            }
        }

        private void OnDestroy()
        {
            if (setupUI != null)
            {
                setupUI.OnMatchSetupConfirmed -= StartMatchFromSetup;
            }

            hitFxCoordinator?.AbortAndCleanup();
            hitFxCoordinator?.UnbindCombatManager();
            audioManager?.UnbindCombatManager();
            vfxPoolManager?.UnbindCombatManager();
            _combatManager.OnTurnChanged -= HandleTurnChanged;
            _combatManager.OnPacingModeChanged -= HandlePacingModeChanged;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
        }

        private void Update()
        {
            if (!_combatManager.IsMatchActive)
            {
                return;
            }

            if (IsHitFxPlaying)
            {
                return;
            }

            _combatManager.Tick(Time.deltaTime);
            if (!_combatManager.IsMatchActive)
            {
                return;
            }

            if (_combatManager.PacingMode == CombatPacingMode.RealTime)
            {
                UpdateRealTimeAi();
                return;
            }

            if (!_waitingForAiMove)
            {
                return;
            }

            _aiThinkTimer -= Time.deltaTime;
            if (_aiThinkTimer <= 0f)
            {
                _waitingForAiMove = false;
                ExecuteOpponentAiTurn();
            }
        }

        public void ShowSetupScreen()
        {
            hitFxCoordinator?.AbortAndCleanup();
            _waitingForAiMove = false;
            if (setupUI != null)
            {
                setupUI.Show();
            }

            if (battleHud != null)
            {
                battleHud.SetHudVisible(false);
            }
        }

        public void StartMatchFromSetup(MatchSetup setup)
        {
            if (setup == null)
            {
                return;
            }

            hitFxCoordinator?.AbortAndCleanup();
            _lastMatchSetup = setup;
            _opponentAi = new AICombatController(
                setup.RandomSeed.HasValue ? new SystemRandomProvider(setup.RandomSeed.Value + 97) : new SystemRandomProvider());

            _combatManager.OnTurnChanged -= HandleTurnChanged;
            _combatManager.OnTurnChanged += HandleTurnChanged;
            _combatManager.OnPacingModeChanged -= HandlePacingModeChanged;
            _combatManager.OnPacingModeChanged += HandlePacingModeChanged;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
            _combatManager.OnBattleEnded += HandleBattleEnded;

            if (setupUI != null)
            {
                setupUI.Hide();
            }

            if (battleHud != null)
            {
                battleHud.SetHudVisible(true);
            }

            _waitingForAiMove = false;
            _aiThinkTimer = GetAiThinkDelay();
            _combatManager.StartMatch(setup);
        }

        public bool SubmitPlayerSpellCast(SpellSO spell)
        {
            if (!_combatManager.IsMatchActive || spell == null || IsHitFxPlaying)
            {
                return false;
            }

            TurnActionResult result = _combatManager.TryExecuteAction(CombatantId.Player, spell);
            return result.Accepted;
        }

        public void RestartLastMatch()
        {
            if (_lastMatchSetup != null)
            {
                StartMatchFromSetup(_lastMatchSetup);
            }
            else
            {
                ShowSetupScreen();
            }
        }

        public void ReturnToSetup()
        {
            ShowSetupScreen();
        }

        private void HandleTurnChanged(TurnChangedEvent evt)
        {
            if (_combatManager.PacingMode == CombatPacingMode.TurnBased &&
                evt.ActiveCombatant == CombatantId.Opponent &&
                _combatManager.IsMatchActive)
            {
                _waitingForAiMove = true;
                _aiThinkTimer = GetAiThinkDelay();
            }
            else
            {
                _waitingForAiMove = false;
            }
        }

        private void HandlePacingModeChanged(PacingModeChangedEvent evt)
        {
            if (evt.PacingMode == CombatPacingMode.RealTime)
            {
                _waitingForAiMove = false;
                _aiThinkTimer = 0.25f;
            }
            else if (_combatManager.IsMatchActive &&
                     _combatManager.State != null &&
                     _combatManager.State.ActiveCombatantId == CombatantId.Opponent)
            {
                _waitingForAiMove = true;
                _aiThinkTimer = GetAiThinkDelay();
            }
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            _waitingForAiMove = false;
        }

        private void UpdateRealTimeAi()
        {
            if (_opponentAi == null || _combatManager.State == null)
            {
                return;
            }

            _aiThinkTimer -= Time.deltaTime;
            if (_aiThinkTimer > 0f)
            {
                return;
            }

            if (!_combatManager.State.Opponent.IsReadyForRealTimeAction)
            {
                return;
            }

            SpellSO chosenSpell = _opponentAi.SelectBestSpell(_combatManager.State, CombatantId.Opponent);
            if (chosenSpell != null)
            {
                _combatManager.TryExecuteAction(CombatantId.Opponent, chosenSpell);
                _aiThinkTimer = GetAiThinkDelay();
            }
        }

        private void ExecuteOpponentAiTurn()
        {
            if (!_combatManager.IsMatchActive ||
                _combatManager.State.ActiveCombatantId != CombatantId.Opponent ||
                _opponentAi == null)
            {
                return;
            }

            SpellSO chosenSpell = _opponentAi.SelectBestSpell(_combatManager.State, CombatantId.Opponent);
            if (chosenSpell != null)
            {
                _combatManager.TryExecuteAction(CombatantId.Opponent, chosenSpell);
            }
        }

        private float GetAiThinkDelay()
        {
            return _combatManager.State != null && _combatManager.State.Config != null
                ? Mathf.Max(0.15f, _combatManager.State.Config.AiThinkDelaySeconds)
                : defaultAiThinkDelay;
        }
    }
}
