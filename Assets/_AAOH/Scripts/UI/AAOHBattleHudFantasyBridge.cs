using AAOH.AR;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Coordinates the AR-fantasy battle HUD overlays cleanly alongside BattleHUDController:
    /// - Top-Left Guild Emblem portrait inside bronze ring
    /// - World-projected AAOHFloatingUnitPlate overhead plates for Player and Opponent
    /// - Centered Battle Pause & Settings Modal covering middle of screen with Resume / Restart / 2-step Leave Battle
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHBattleHudFantasyBridge : MonoBehaviour
    {
        [Header("Scene Dependencies")]
        [SerializeField] private BattleSessionController battleSession = null;
        [SerializeField] private AAOHSetupFantasyBridge setupFantasyBridge = null;
        [SerializeField] private BattleHitFxCoordinator hitFxCoordinator = null;
        [SerializeField] private BattleLogPanelUI battleLogPanel = null;
        [SerializeField] private ArenaVisualController arenaVisuals = null;
        [SerializeField] private ArenaModeController arenaModeController = null;
        [SerializeField] private ARArenaManager arenaManager = null;

        [Header("Top-Left Badge Portrait")]
        [SerializeField] private Image playerGuildEmblemImage = null;

        [Header("Floating AR Overhead Nameplates")]
        [SerializeField] private AAOHFloatingUnitPlate playerFloatingPlate = null;
        [SerializeField] private AAOHFloatingUnitPlate opponentFloatingPlate = null;

        [Header("Top-Right Popovers & Centered Battle Settings Modal")]
        [SerializeField] private Button arPopoverButton = null;
        [SerializeField] private GameObject arPopoverRoot = null;
        [SerializeField] private Button battleInspectorButton = null;
        [SerializeField] private GameObject battleModalBackdropDimmer = null;
        [SerializeField] private GameObject battleInspectorDrawer = null;
        [SerializeField] private Button closeBattleInspectorButton = null;
        [SerializeField] private Button backdropCloseButton = null;
        [SerializeField] private TMP_Text battleInspectorHeaderText = null;
        [SerializeField] private TMP_Text battleInspectorBodyText = null;

        [Header("Live Duelist & Terrain Showcase Inside Battle Modal")]
        [SerializeField] private Image modalPlayerGuildIcon = null;
        [SerializeField] private TMP_Text modalPlayerDetailsText = null;
        [SerializeField] private Image modalOpponentGuildIcon = null;
        [SerializeField] private TMP_Text modalOpponentDetailsText = null;
        [SerializeField] private Image modalTerrainBannerImage = null;
        [SerializeField] private TMP_Text modalTerrainDetailsText = null;

        [Header("Navigation Actions & Leave Confirmation")]
        [SerializeField] private Button topLeaveQuickButton = null;
        [SerializeField] private Button resumeBattleButton = null;
        [SerializeField] private Button pauseButton = null;
        [SerializeField] private TMP_Text pauseButtonText = null;
        [SerializeField] private Button openArControlsButton = null;
        [SerializeField] private Button reduceFlashingButton = null;
        [SerializeField] private TMP_Text reduceFlashingButtonText = null;
        [SerializeField] private Button textSpeedButton = null;
        [SerializeField] private TMP_Text textSpeedButtonText = null;
        [SerializeField] private Button rematchQuickButton = null;
        [SerializeField] private Button leaveBattleButton = null;
        [SerializeField] private GameObject leaveConfirmGroup = null;
        [SerializeField] private Button confirmLeaveButton = null;
        [SerializeField] private Button cancelLeaveButton = null;
        [SerializeField] private Button closeLeaveConfirmButton = null;

        private CombatManager _boundManager;
        private bool _uiBound;
        private bool _isPaused;
        private bool _returnToSettingsOnCancel;
        private float _savedTimeScale = 1f;

        public bool DeferHpDisplayToDirector { get; set; }
        public bool IsBattleSettingsOpen =>
            (battleInspectorDrawer != null && battleInspectorDrawer.activeSelf) || IsLeaveConfirmVisible;
        public bool IsLeaveConfirmVisible => leaveConfirmGroup != null && leaveConfirmGroup.activeSelf;

        private void Awake()
        {
            SetBattleSettingsOpen(false, restoreTimeScale: false);
            if (arPopoverRoot != null)
            {
                arPopoverRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            BindUiButtons();
            TryBindCombatManager();
            RefreshFloatingTargets();
        }

        private void OnDisable()
        {
            RestoreTimeScaleIfPaused();
            UnbindUiButtons();
            UnbindCombatManager();
        }

        private void Update()
        {
            if (_boundManager == null)
            {
                TryBindCombatManager();
            }
        }

        public void CloseArPopover()
        {
            if (arPopoverRoot != null && arPopoverRoot.activeSelf)
            {
                arPopoverRoot.SetActive(false);
            }
        }

        public void ToggleArPopover()
        {
            if (arPopoverRoot == null)
            {
                return;
            }

            bool next = !arPopoverRoot.activeSelf;
            arPopoverRoot.SetActive(next);
            if (next)
            {
                SetBattleSettingsOpen(false);
                if (setupFantasyBridge == null)
                {
                    setupFantasyBridge = FindAnyObjectByType<AAOHSetupFantasyBridge>(FindObjectsInactive.Include);
                }
                if (setupFantasyBridge != null && setupFantasyBridge.IsInspectorExpanded)
                {
                    setupFantasyBridge.SetInspectorExpanded(false);
                }
            }
        }

        public void ToggleBattleInspector()
        {
            if (IsLeaveConfirmVisible)
            {
                SetBattleSettingsOpen(true);
                return;
            }

            SetBattleSettingsOpen(!IsBattleSettingsOpen);
        }

        public void SetBattleSettingsOpen(bool open, bool restoreTimeScale = true)
        {
            if (battleInspectorDrawer != null && battleInspectorDrawer.activeSelf != open)
            {
                battleInspectorDrawer.SetActive(open);
            }
            if (battleModalBackdropDimmer != null && battleModalBackdropDimmer.activeSelf != open)
            {
                battleModalBackdropDimmer.SetActive(open);
            }
            if (leaveConfirmGroup != null)
            {
                leaveConfirmGroup.SetActive(false);
            }
            _returnToSettingsOnCancel = false;

            if (open)
            {
                if (arPopoverRoot != null)
                {
                    arPopoverRoot.SetActive(false);
                }

                PauseGameIfNeeded();

                if (pauseButtonText != null)
                {
                    pauseButtonText.text = "Paused";
                }
                RefreshReduceFlashingLabel();
                RefreshTextSpeedLabel();
                RefreshBattleInspectorStats();
            }
            else if (restoreTimeScale)
            {
                RestoreTimeScaleIfPaused();
            }
        }

        public void PromptLeaveBattleFromTopBar()
        {
            OpenLeaveConfirmPopup(returnToSettingsOnCancel: false);
        }

        private void OpenLeaveConfirmPopup(bool returnToSettingsOnCancel)
        {
            _returnToSettingsOnCancel = returnToSettingsOnCancel;
            if (arPopoverRoot != null)
            {
                arPopoverRoot.SetActive(false);
            }

            PauseGameIfNeeded();

            if (battleModalBackdropDimmer != null && !battleModalBackdropDimmer.activeSelf)
            {
                battleModalBackdropDimmer.SetActive(true);
            }
            if (battleInspectorDrawer != null && battleInspectorDrawer.activeSelf)
            {
                battleInspectorDrawer.SetActive(false);
            }

            if (leaveConfirmGroup != null)
            {
                leaveConfirmGroup.SetActive(true);
            }
            else
            {
                HandleConfirmLeaveClicked();
            }
        }

        private void PauseGameIfNeeded()
        {
            if (!_isPaused)
            {
                _savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
                _isPaused = true;
                Time.timeScale = 0f;
            }
        }

        public void BindCombatManager(CombatManager manager)
        {
            if (_boundManager == manager)
            {
                return;
            }

            UnbindCombatManager();
            _boundManager = manager;
            if (_boundManager == null)
            {
                return;
            }

            _boundManager.OnBattleStarted += HandleBattleStarted;
            _boundManager.OnVitalsChanged += HandleVitalsChanged;
            _boundManager.OnDamageDealt += HandleDamageDealt;
            _boundManager.OnHealApplied += HandleHealApplied;
            _boundManager.OnTurnChanged += HandleTurnChanged;
            _boundManager.OnBattleEnded += HandleBattleEnded;

            if (_boundManager.State != null && _boundManager.IsMatchActive)
            {
                RefreshFromState(_boundManager.State);
            }
        }

        public void UnbindCombatManager()
        {
            if (_boundManager == null)
            {
                return;
            }

            _boundManager.OnBattleStarted -= HandleBattleStarted;
            _boundManager.OnVitalsChanged -= HandleVitalsChanged;
            _boundManager.OnDamageDealt -= HandleDamageDealt;
            _boundManager.OnHealApplied -= HandleHealApplied;
            _boundManager.OnTurnChanged -= HandleTurnChanged;
            _boundManager.OnBattleEnded -= HandleBattleEnded;
            _boundManager = null;
        }

        private void TryBindCombatManager()
        {
            if (battleSession == null)
            {
                return;
            }

            if (battleSession.CombatManager != null)
            {
                BindCombatManager(battleSession.CombatManager);
            }
        }

        private void RefreshFloatingTargets()
        {
            if (arenaVisuals == null)
            {
                return;
            }

            Camera cam = Camera.main;
            if (playerFloatingPlate != null)
            {
                // First-person arena framing keeps the player's own stats in the top-left HUD bar
                // so a projected floor plate never collides with the opponent plate across the lane.
                playerFloatingPlate.SetTargets(null, cam, new Vector3(0f, 1.85f, 0f));
                playerFloatingPlate.SetPlateVisible(false);
                if (playerFloatingPlate.gameObject.activeSelf)
                {
                    playerFloatingPlate.gameObject.SetActive(false);
                }
            }
            if (opponentFloatingPlate != null)
            {
                opponentFloatingPlate.SetTargets(arenaVisuals.OpponentAnchor, cam, new Vector3(0f, 1.92f, 0f));
            }
        }

        private void RefreshFromState(BattleState state)
        {
            if (state == null)
            {
                return;
            }

            RefreshFloatingTargets();

            if (playerGuildEmblemImage != null && state.Player?.Guild != null)
            {
                Sprite hudCrest = AAOHSetupFantasyBridge.ResolveHudGuildCrest(state.Player.Guild);
                playerGuildEmblemImage.sprite = hudCrest;
                playerGuildEmblemImage.preserveAspect = true;
                playerGuildEmblemImage.enabled = hudCrest != null;
            }

            if (playerFloatingPlate != null)
            {
                playerFloatingPlate.SetPlateVisible(false);
                if (playerFloatingPlate.gameObject.activeSelf)
                {
                    playerFloatingPlate.gameObject.SetActive(false);
                }
            }
            if (opponentFloatingPlate != null)
            {
                if (DeferHpDisplayToDirector && _boundManager != null && _boundManager.PacingMode == CombatPacingMode.TurnBased)
                {
                    opponentFloatingPlate.RefreshUnitMetadataOnly(state.Opponent, "Opponent");
                }
                else
                {
                    opponentFloatingPlate.RefreshUnit(state.Opponent, "Opponent");
                }
            }

            if (IsBattleSettingsOpen)
            {
                RefreshBattleInspectorStats();
            }
        }

        private void RefreshBattleInspectorStats()
        {
            if (_boundManager == null || _boundManager.State == null)
            {
                return;
            }

            BattleState state = _boundManager.State;
            CombatantState p = state.Player;
            CombatantState o = state.Opponent;
            TerrainSO terrain = state.ActiveTerrain;

            if (battleInspectorHeaderText != null && p?.Guild != null && p?.CombatPath != null)
            {
                battleInspectorHeaderText.text =
                    $"BATTLE SETTINGS  •  ROUND {Mathf.Max(1, state.RoundNumber)}";
            }

            if (p != null)
            {
                if (modalPlayerGuildIcon != null && p.Guild != null)
                {
                    modalPlayerGuildIcon.sprite = p.Guild.Icon;
                    modalPlayerGuildIcon.preserveAspect = true;
                    modalPlayerGuildIcon.enabled = p.Guild.Icon != null;
                }

                if (modalPlayerDetailsText != null)
                {
                    int pAtk = Mathf.RoundToInt(p.GetEffectiveAttackPower());
                    int pDef = Mathf.RoundToInt(p.GetEffectiveDefense(terrain));
                    int pSpd = Mathf.RoundToInt(p.GetEffectiveSpeed(terrain));
                    string gName = p.Guild != null ? p.Guild.GuildName : "Player";
                    string pathName = p.CombatPath != null ? p.CombatPath.DisplayName : "Balanced";
                    modalPlayerDetailsText.text =
                        $"{gName} ({pathName})\nHP: {p.CurrentHealth}/{p.MaxHealth}   EN: {p.CurrentEnergy}/{p.MaxEnergy}\nATK {pAtk}   DEF {pDef}   SPD {pSpd}";
                }
            }

            if (o != null)
            {
                if (modalOpponentGuildIcon != null && o.Guild != null)
                {
                    modalOpponentGuildIcon.sprite = o.Guild.Icon;
                    modalOpponentGuildIcon.preserveAspect = true;
                    modalOpponentGuildIcon.enabled = o.Guild.Icon != null;
                }

                if (modalOpponentDetailsText != null)
                {
                    int oAtk = Mathf.RoundToInt(o.GetEffectiveAttackPower());
                    int oDef = Mathf.RoundToInt(o.GetEffectiveDefense(terrain));
                    int oSpd = Mathf.RoundToInt(o.GetEffectiveSpeed(terrain));
                    string oName = o.Guild != null ? o.Guild.GuildName : "Opponent";
                    string oPath = o.CombatPath != null ? o.CombatPath.DisplayName : "Balanced";
                    modalOpponentDetailsText.text =
                        $"{oName} ({oPath})\nHP: {o.CurrentHealth}/{o.MaxHealth}   EN: {o.CurrentEnergy}/{o.MaxEnergy}\nATK {oAtk}   DEF {oDef}   SPD {oSpd}";
                }
            }

            if (terrain != null)
            {
                if (modalTerrainBannerImage != null)
                {
                    modalTerrainBannerImage.sprite = terrain.Thumbnail;
                    modalTerrainBannerImage.enabled = terrain.Thumbnail != null;
                }

                if (modalTerrainDetailsText != null)
                {
                    string arLine = arenaModeController != null && arenaModeController.ActiveMode == ArenaPlayMode.ARFoundation
                        ? "AR Tracking"
                        : "Tabletop View";
                    modalTerrainDetailsText.text = $"{terrain.DisplayName}  •  {arLine}\n{terrain.Description}";
                }
            }

            if (battleInspectorBodyText != null && p != null && o != null)
            {
                battleInspectorBodyText.text = state.PacingMode == CombatPacingMode.RealTime
                    ? "Active Mode: Real-Time Clash (Live cooldowns & auto EN regen)"
                    : "Active Mode: Turn-Based Tactical Duel";
            }
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            SetBattleSettingsOpen(false);
            if (arPopoverRoot != null)
            {
                arPopoverRoot.SetActive(false);
            }
            if (_boundManager?.State != null)
            {
                SnapFloatingPlatesToState(_boundManager.State);
            }
            RefreshFromState(_boundManager?.State);
        }

        private void HandleVitalsChanged(VitalsChangedEvent evt)
        {
            if (_boundManager?.State == null)
            {
                return;
            }

            bool gateHp = DeferHpDisplayToDirector && _boundManager.PacingMode == CombatPacingMode.TurnBased;

            if (evt.Combatant == CombatantId.Player && playerFloatingPlate != null)
            {
                playerFloatingPlate.SetPlateVisible(false);
                if (playerFloatingPlate.gameObject.activeSelf)
                {
                    playerFloatingPlate.gameObject.SetActive(false);
                }
            }
            else if (evt.Combatant == CombatantId.Opponent && opponentFloatingPlate != null)
            {
                if (gateHp)
                {
                    opponentFloatingPlate.RefreshUnitMetadataOnly(_boundManager.State.Opponent, "Opponent");
                }
                else
                {
                    opponentFloatingPlate.RefreshUnit(_boundManager.State.Opponent, "Opponent");
                }
            }

            if (IsBattleSettingsOpen)
            {
                RefreshBattleInspectorStats();
            }
        }

        public void AnimateOpponentFloatingPlateHp(int targetHp, int maxHp, System.Action onComplete = null)
        {
            if (opponentFloatingPlate != null)
            {
                opponentFloatingPlate.AnimateHpTo(targetHp, maxHp, onComplete);
            }
        }

        public void SnapFloatingPlatesToState(BattleState state)
        {
            if (state == null) return;
            if (opponentFloatingPlate != null)
            {
                opponentFloatingPlate.RefreshUnit(_boundManager?.State?.Opponent ?? state.Opponent, "Opponent", immediateHp: true);
            }
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            RefreshFromState(_boundManager?.State);
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            RefreshFromState(_boundManager?.State);
        }

        private void HandleTurnChanged(TurnChangedEvent evt)
        {
            RefreshFromState(_boundManager?.State);
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            SetBattleSettingsOpen(false);
            RefreshFromState(_boundManager?.State);
        }

        private void HandleArenaLockChanged(bool isLocked)
        {
            if (isLocked && arPopoverRoot != null)
            {
                arPopoverRoot.SetActive(false);
            }
        }

        private void BindUiButtons()
        {
            if (_uiBound)
            {
                return;
            }
            _uiBound = true;

            if (arPopoverButton != null) arPopoverButton.onClick.AddListener(ToggleArPopover);
            if (battleInspectorButton != null) battleInspectorButton.onClick.AddListener(ToggleBattleInspector);
            if (closeBattleInspectorButton != null) closeBattleInspectorButton.onClick.AddListener(HandleResumeClicked);
            if (backdropCloseButton != null) backdropCloseButton.onClick.AddListener(HandleResumeClicked);
            if (resumeBattleButton != null) resumeBattleButton.onClick.AddListener(HandleResumeClicked);
            if (topLeaveQuickButton != null) topLeaveQuickButton.onClick.AddListener(PromptLeaveBattleFromTopBar);
            if (pauseButton != null) pauseButton.onClick.AddListener(HandlePauseClicked);
            if (openArControlsButton != null) openArControlsButton.onClick.AddListener(HandleOpenArControlsFromSettings);
            if (reduceFlashingButton != null) reduceFlashingButton.onClick.AddListener(HandleReduceFlashingClicked);
            if (textSpeedButton != null) textSpeedButton.onClick.AddListener(HandleTextSpeedClicked);
            if (rematchQuickButton != null) rematchQuickButton.onClick.AddListener(HandleRematchQuickClicked);
            if (leaveBattleButton != null) leaveBattleButton.onClick.AddListener(HandleLeaveBattleRequested);
            if (confirmLeaveButton != null) confirmLeaveButton.onClick.AddListener(HandleConfirmLeaveClicked);
            if (cancelLeaveButton != null) cancelLeaveButton.onClick.AddListener(HandleCancelLeaveClicked);
            if (closeLeaveConfirmButton != null) closeLeaveConfirmButton.onClick.AddListener(HandleCancelLeaveClicked);
            if (arenaManager != null) arenaManager.OnArenaLockChanged += HandleArenaLockChanged;
        }

        private void UnbindUiButtons()
        {
            if (!_uiBound)
            {
                return;
            }
            _uiBound = false;

            if (arPopoverButton != null) arPopoverButton.onClick.RemoveListener(ToggleArPopover);
            if (battleInspectorButton != null) battleInspectorButton.onClick.RemoveListener(ToggleBattleInspector);
            if (closeBattleInspectorButton != null) closeBattleInspectorButton.onClick.RemoveListener(HandleResumeClicked);
            if (backdropCloseButton != null) backdropCloseButton.onClick.RemoveListener(HandleResumeClicked);
            if (resumeBattleButton != null) resumeBattleButton.onClick.RemoveListener(HandleResumeClicked);
            if (topLeaveQuickButton != null) topLeaveQuickButton.onClick.RemoveListener(PromptLeaveBattleFromTopBar);
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);
            if (openArControlsButton != null) openArControlsButton.onClick.RemoveListener(HandleOpenArControlsFromSettings);
            if (reduceFlashingButton != null) reduceFlashingButton.onClick.RemoveListener(HandleReduceFlashingClicked);
            if (textSpeedButton != null) textSpeedButton.onClick.RemoveListener(HandleTextSpeedClicked);
            if (rematchQuickButton != null) rematchQuickButton.onClick.RemoveListener(HandleRematchQuickClicked);
            if (leaveBattleButton != null) leaveBattleButton.onClick.RemoveListener(HandleLeaveBattleRequested);
            if (confirmLeaveButton != null) confirmLeaveButton.onClick.RemoveListener(HandleConfirmLeaveClicked);
            if (cancelLeaveButton != null) cancelLeaveButton.onClick.RemoveListener(HandleCancelLeaveClicked);
            if (closeLeaveConfirmButton != null) closeLeaveConfirmButton.onClick.RemoveListener(HandleCancelLeaveClicked);
            if (arenaManager != null) arenaManager.OnArenaLockChanged -= HandleArenaLockChanged;
        }

        private void RestoreTimeScaleIfPaused()
        {
            if (_isPaused)
            {
                _isPaused = false;
                Time.timeScale = _savedTimeScale > 0.01f ? _savedTimeScale : 1f;
                if (pauseButtonText != null)
                {
                    pauseButtonText.text = "Pause";
                }
            }
        }

        private void HandleResumeClicked()
        {
            SetBattleSettingsOpen(false);
        }

        private void HandlePauseClicked()
        {
            if (!IsBattleSettingsOpen)
            {
                SetBattleSettingsOpen(true);
            }
            else
            {
                SetBattleSettingsOpen(false);
            }
        }

        private void HandleOpenArControlsFromSettings()
        {
            SetBattleSettingsOpen(false);
            if (arPopoverRoot != null)
            {
                arPopoverRoot.SetActive(true);
            }
        }

        private void HandleReduceFlashingClicked()
        {
            if (hitFxCoordinator == null)
            {
                hitFxCoordinator = FindAnyObjectByType<BattleHitFxCoordinator>(FindObjectsInactive.Include);
            }

            if (hitFxCoordinator != null)
            {
                hitFxCoordinator.CycleReduceFlashingMode();
            }
            RefreshReduceFlashingLabel();
        }

        private void RefreshReduceFlashingLabel()
        {
            if (reduceFlashingButtonText == null)
            {
                return;
            }

            if (hitFxCoordinator == null)
            {
                hitFxCoordinator = FindAnyObjectByType<BattleHitFxCoordinator>(FindObjectsInactive.Include);
            }

            ReduceFlashingMode mode = hitFxCoordinator != null
                ? hitFxCoordinator.ConfiguredReduceFlashingMode
                : ReduceFlashingMode.Auto;
            string label = mode == ReduceFlashingMode.On
                ? "Flash FX: Safe"
                : (mode == ReduceFlashingMode.Off ? "Flash FX: Full" : "Flash FX: Auto");
            reduceFlashingButtonText.text = label;
        }

        private void HandleTextSpeedClicked()
        {
            if (battleLogPanel == null)
            {
                battleLogPanel = FindAnyObjectByType<BattleLogPanelUI>(FindObjectsInactive.Include);
            }

            if (battleLogPanel != null)
            {
                battleLogPanel.CycleTextSpeed();
            }
            RefreshTextSpeedLabel();
        }

        private void RefreshTextSpeedLabel()
        {
            if (textSpeedButtonText == null)
            {
                return;
            }

            if (battleLogPanel == null)
            {
                battleLogPanel = FindAnyObjectByType<BattleLogPanelUI>(FindObjectsInactive.Include);
            }

            textSpeedButtonText.text = battleLogPanel != null
                ? battleLogPanel.GetTextSpeedShortLabel()
                : "Text: Med";
        }

        private void HandleRematchQuickClicked()
        {
            SetBattleSettingsOpen(false);
            if (battleSession != null)
            {
                battleSession.RestartLastMatch();
            }
        }

        private void HandleLeaveBattleRequested()
        {
            OpenLeaveConfirmPopup(returnToSettingsOnCancel: true);
        }

        private void HandleCancelLeaveClicked()
        {
            if (_returnToSettingsOnCancel)
            {
                SetBattleSettingsOpen(true);
                return;
            }

            SetBattleSettingsOpen(false);
        }

        private void HandleConfirmLeaveClicked()
        {
            SetBattleSettingsOpen(false);
            if (battleSession != null)
            {
                battleSession.ReturnToSetup();
            }
        }
    }
}
