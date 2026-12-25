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
        [SerializeField] private BattleTurnSequenceDirector turnSequenceDirector = null;
        [SerializeField] private PlayerImpactFeedbackUI playerImpactFeedback = null;

        [Header("AI Settings")]
        [Min(0.1f)] [SerializeField] private float defaultAiThinkDelay = 0.85f;
        [SerializeField] private bool startInSetupScreen = true;

        private readonly CombatManager _combatManager = new CombatManager();
        private AICombatController _opponentAi;
        private MatchSetup _lastMatchSetup;
        private float _aiThinkTimer;
        private bool _waitingForAiMove;
        private bool _haltedAfterOnlineMatch;

        public CombatManager CombatManager => _combatManager;
        public IMatchAuthority MatchAuthority { get; set; }
        private bool BlocksCommands => IsTurnSequencePlaying ||
            (_combatManager.PacingMode == CombatPacingMode.TurnBased && IsHitFxPlaying);
        public bool IsHitFxPlaying => hitFxCoordinator != null && hitFxCoordinator.IsPlaying;
        public bool IsTurnSequencePlaying => turnSequenceDirector != null && turnSequenceDirector.IsSequencePlaying;

        private void Awake()
        {
            if (hitFxCoordinator == null)
            {
                TryGetComponent(out hitFxCoordinator);
            }

            if (turnSequenceDirector == null)
            {
                TryGetComponent(out turnSequenceDirector);
            }

            if (playerImpactFeedback == null)
            {
                TryGetComponent(out playerImpactFeedback);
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

            if (turnSequenceDirector != null)
            {
                turnSequenceDirector.BindCombatManager(_combatManager);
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

            if (turnSequenceDirector != null) turnSequenceDirector.UnbindCombatManager();
            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.AbortAndCleanup();
                hitFxCoordinator.UnbindCombatManager();
            }
            if (playerImpactFeedback != null)
            {
                playerImpactFeedback.ClearImmediate();
            }
            if (audioManager != null) audioManager.UnbindCombatManager();
            if (vfxPoolManager != null) vfxPoolManager.UnbindCombatManager();
            _combatManager.OnTurnChanged -= HandleTurnChanged;
            _combatManager.OnPacingModeChanged -= HandlePacingModeChanged;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
        }

        private void Update()
        {
            if (!_combatManager.IsMatchActive || _haltedAfterOnlineMatch || MatchAuthority != null)
            {
                return;
            }

            if (BlocksCommands)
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
            if (turnSequenceDirector != null)
            {
                turnSequenceDirector.AbortAndCleanup(snapToLiveState: false, invokePendingContinuation: false);
            }
            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.AbortAndCleanup();
            }
            if (playerImpactFeedback != null)
            {
                playerImpactFeedback.ClearImmediate();
            }
            _waitingForAiMove = false;
            if (audioManager != null)
            {
                audioManager.StopCombatAudioForMenu();
            }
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

            if (turnSequenceDirector != null)
            {
                turnSequenceDirector.AbortAndCleanup(snapToLiveState: false, invokePendingContinuation: false);
            }
            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.AbortAndCleanup();
            }
            if (playerImpactFeedback != null)
            {
                playerImpactFeedback.ClearImmediate();
            }
            _haltedAfterOnlineMatch = false;
            _lastMatchSetup = setup;
            _opponentAi = MatchAuthority != null
                ? null
                : new AICombatController(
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
            if (!_combatManager.IsMatchActive ||
                spell == null ||
                BlocksCommands ||
                (battleHud != null && battleHud.IsPostExitInputGuardActive))
            {
                return false;
            }

            if (MatchAuthority != null)
            {
                return MatchAuthority.SubmitLocalCast(spell);
            }

            return ApplyOrderedCast(CombatantId.Player, spell);
        }

        public bool ApplyOrderedCast(CombatantId actor, SpellSO spell)
        {
            if (!_combatManager.IsMatchActive || spell == null)
            {
                return false;
            }

            if (actor == CombatantId.Player &&
                turnSequenceDirector != null &&
                _combatManager.PacingMode == CombatPacingMode.TurnBased &&
                _combatManager.State != null &&
                _combatManager.State.ActiveCombatantId == CombatantId.Player &&
                _combatManager.State.Player.CanCastSpell(spell, _combatManager.PacingMode, out _))
            {
                turnSequenceDirector.NotifyPlayerActionSubmitted();
            }

            TurnActionResult result = _combatManager.TryExecuteAction(actor, spell);
            return result.Accepted;
        }

        public void EndOnlineMatch()
        {
            MatchAuthority = null;
            _haltedAfterOnlineMatch = true;
            if (battleHud != null)
            {
                battleHud.PacingToggleLocked = false;
            }
            ShowSetupScreen();
        }

        public void RestartLastMatch()
        {
            if (MatchAuthority != null)
            {
                MatchAuthority.RequestRematch();
                return;
            }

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
            if (MatchAuthority != null)
            {
                MatchAuthority.LeaveMatch();
                return;
            }

            ShowSetupScreen();
        }

        public void ReturnToMainMenu(string mainMenuSceneName = "AAOH_MainMenu")
        {
            if (MatchAuthority != null)
            {
                MatchAuthority.LeaveMatch();
                MatchAuthority = null;
            }

            if (turnSequenceDirector != null)
            {
                turnSequenceDirector.AbortAndCleanup(snapToLiveState: false, invokePendingContinuation: false);
            }
            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.AbortAndCleanup();
            }
            if (playerImpactFeedback != null)
            {
                playerImpactFeedback.ClearImmediate();
            }
            _waitingForAiMove = false;
            AAOHSceneLaunchArgs.IsSingleplayerSession = false;
            AAOHSceneLaunchArgs.OpenMultiplayerLobbyOnBattleLoad = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void HandleTurnChanged(TurnChangedEvent evt)
        {
            if (MatchAuthority != null)
            {
                _waitingForAiMove = false;
                return;
            }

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
            if (MatchAuthority != null)
            {
                _waitingForAiMove = false;
                return;
            }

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
            if (turnSequenceDirector != null && _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased)
            {
                return 0.05f;
            }

            return _combatManager.State != null && _combatManager.State.Config != null
                ? Mathf.Max(0.15f, _combatManager.State.Config.AiThinkDelaySeconds)
                : defaultAiThinkDelay;
        }
    }
}
