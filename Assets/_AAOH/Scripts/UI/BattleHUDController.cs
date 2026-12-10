using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Event-driven Mobile Battle HUD strictly bound to Phase 2 CombatManager events.
    /// Contains zero combat math; reflects authoritative BattleState snapshots on events and real-time ticks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleHUDController : MonoBehaviour
    {
        [Header("Player Top Bar")]
        [SerializeField] private TMP_Text playerHeaderText = null;
        [SerializeField] private Slider playerHealthBar = null;
        [SerializeField] private TMP_Text playerHealthText = null;
        [SerializeField] private TMP_Text playerShieldText = null;
        [SerializeField] private Slider playerEnergyBar = null;
        [SerializeField] private TMP_Text playerEnergyText = null;
        [SerializeField] private StatusBadgeBarUI playerStatusBar = null;

        [Header("Opponent Top Bar")]
        [SerializeField] private TMP_Text opponentHeaderText = null;
        [SerializeField] private Slider opponentHealthBar = null;
        [SerializeField] private TMP_Text opponentHealthText = null;
        [SerializeField] private TMP_Text opponentShieldText = null;
        [SerializeField] private Slider opponentEnergyBar = null;
        [SerializeField] private TMP_Text opponentEnergyText = null;
        [SerializeField] private StatusBadgeBarUI opponentStatusBar = null;

        [Header("Center / Terrain, Turn & Pacing Banner")]
        [SerializeField] private TMP_Text turnBannerText = null;
        [SerializeField] private TMP_Text turnTimerText = null;
        [SerializeField] private Image turnTimerFillImage = null;
        [SerializeField] private Image terrainBadgeColor = null;
        [SerializeField] private TMP_Text terrainLabelText = null;
        [SerializeField] private Button pacingToggleButton = null;
        [SerializeField] private TMP_Text pacingToggleText = null;

        [Header("Bottom Thumb-Zone & Popups")]
        [SerializeField] private SpellBarController spellBar = null;
        [SerializeField] private BattleLogPanelUI battleLogPanel = null;
        [SerializeField] private BattleLogConfigSO battleLogConfig = null;
        [SerializeField] private SmoothHpBar playerSmoothHpBar = null;
        [SerializeField] private SmoothHpBar opponentSmoothHpBar = null;
        [SerializeField] private FloatingCombatTextPool floatingTextPool = null;
        [SerializeField] private BattleResultModalUI resultModal = null;
        [SerializeField] private PlayerImpactFeedbackUI playerImpactFeedback = null;

        [Header("Popup Colors")]
        [SerializeField] private Color damagePopupColor = new Color(1f, 0.36f, 0.28f, 1f);
        [SerializeField] private Color critPopupColor = new Color(1f, 0.82f, 0.22f, 1f);
        [SerializeField] private Color shieldPopupColor = new Color(1f, 0.62f, 0.20f, 1f);
        [SerializeField] private Color healPopupColor = new Color(0.28f, 0.92f, 0.48f, 1f);
        [SerializeField] private Color missPopupColor = new Color(0.75f, 0.78f, 0.84f, 1f);
        [SerializeField] private Color statusPopupColor = new Color(0.45f, 0.85f, 1f, 1f);

        private CombatManager _combatManager;
        private Func<SpellSO, bool> _castDispatcher;
        private int _lastDisplayedTimerSecond = -1;
        private int _lastDisplayedRound = -1;
        private CombatPacingMode _lastPacingMode = (CombatPacingMode)(-1);
        private float _activeTurnTotalDuration = 20f;
        private float _realTimeUiSyncTimer;
        private bool _externalInputLocked;
        private bool _turnSequenceLocked;
        private float _postExitInputGuardUntil;

        public bool DeferHpDisplayToDirector { get; set; }
        public bool DeferFloatingPopupsToDirector { get; set; }
        public bool DeferStatusBadgeRefreshToDirector { get; set; }
        public bool DeferResultModalToDirector { get; set; }
        public bool PacingToggleLocked
        {
            get => _pacingToggleLocked;
            set
            {
                _pacingToggleLocked = value;
                if (pacingToggleButton != null)
                {
                    pacingToggleButton.interactable = !value;
                }
            }
        }
        private bool _pacingToggleLocked;

        private bool ShouldDeferFloatingPopups()
        {
            return DeferFloatingPopupsToDirector &&
                   _combatManager != null &&
                   _combatManager.PacingMode == CombatPacingMode.TurnBased;
        }
        public bool IsPostExitInputGuardActive
        {
            get
            {
                if (Time.unscaledTime >= _postExitInputGuardUntil)
                {
                    return false;
                }

                // Only swallow lingering physical pointer release overlap; never block fresh programmatic or completed taps.
                return UnityEngine.InputSystem.Pointer.current != null &&
                       UnityEngine.InputSystem.Pointer.current.press.isPressed;
            }
        }
        public BattleLogPanelUI BattleLogPanel => battleLogPanel;
        public SmoothHpBar PlayerSmoothHpBar => playerSmoothHpBar;
        public SmoothHpBar OpponentSmoothHpBar => opponentSmoothHpBar;

        private void Awake()
        {
            if (pacingToggleButton != null)
            {
                pacingToggleButton.onClick.AddListener(TogglePacingMode);
            }
        }

        private void Update()
        {
            if (_combatManager == null || !_combatManager.IsMatchActive || _combatManager.State == null)
            {
                return;
            }

            if (_combatManager.PacingMode == CombatPacingMode.RealTime)
            {
                int roundNumber = _combatManager.State.RoundNumber;
                if (roundNumber != _lastDisplayedRound || _lastPacingMode != CombatPacingMode.RealTime)
                {
                    _lastDisplayedRound = roundNumber;
                    _lastPacingMode = CombatPacingMode.RealTime;

                    if (turnBannerText != null)
                    {
                        turnBannerText.SetText("R{0} • REAL-TIME", roundNumber);
                    }

                    if (turnTimerFillImage != null)
                    {
                        turnTimerFillImage.fillAmount = 1f;
                    }
                }

                float elapsed = Mathf.Max(0f, _combatManager.State.RealTimeElapsedSeconds);
                int wholeElapsed = Mathf.FloorToInt(elapsed);
                if (wholeElapsed != _lastDisplayedTimerSecond)
                {
                    _lastDisplayedTimerSecond = wholeElapsed;
                    if (turnTimerText != null)
                    {
                        turnTimerText.SetText("{0}s", wholeElapsed);
                    }
                }

                _realTimeUiSyncTimer += Time.unscaledDeltaTime;
                if (_realTimeUiSyncTimer >= 0.1f)
                {
                    _realTimeUiSyncTimer = 0f;
                    RefreshSpellBar();
                    RefreshStatusBar(CombatantId.Player);
                    RefreshStatusBar(CombatantId.Opponent);
                }
                return;
            }

            _lastPacingMode = CombatPacingMode.TurnBased;
            float remaining = Mathf.Max(0f, _combatManager.State.RemainingTurnSeconds);
            if (turnTimerFillImage != null && _activeTurnTotalDuration > 0.01f)
            {
                turnTimerFillImage.fillAmount = Mathf.Clamp01(remaining / _activeTurnTotalDuration);
            }

            int wholeSeconds = Mathf.CeilToInt(remaining);
            if (wholeSeconds != _lastDisplayedTimerSecond)
            {
                _lastDisplayedTimerSecond = wholeSeconds;
                if (turnTimerText != null)
                {
                    turnTimerText.SetText("{0}s", wholeSeconds);
                }
            }
        }

        private void OnDestroy()
        {
            if (pacingToggleButton != null)
            {
                pacingToggleButton.onClick.RemoveListener(TogglePacingMode);
            }

            UnbindCombatManager();
        }

        public void SetHudVisible(bool visible)
        {
            if (!visible)
            {
                _externalInputLocked = false;
                _turnSequenceLocked = false;
                _postExitInputGuardUntil = 0f;
                if (battleLogPanel != null)
                {
                    battleLogPanel.ExitLogModeImmediate();
                }
                if (resultModal != null)
                {
                    resultModal.Hide();
                }
            }

            gameObject.SetActive(visible);
        }

        public void SetExternalInputLock(bool locked)
        {
            if (_externalInputLocked == locked)
            {
                return;
            }

            _externalInputLocked = locked;
            RefreshSpellBar();
        }

        public void SetTurnSequenceLock(bool locked)
        {
            if (_turnSequenceLocked == locked)
            {
                return;
            }

            _turnSequenceLocked = locked;
            if (!locked)
            {
                float guardSec = battleLogConfig != null ? battleLogConfig.PostExitInputGuardSeconds : 0.08f;
                _postExitInputGuardUntil = Time.unscaledTime + guardSec;
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }

            RefreshSpellBar();
        }

        public void SetCommandOrLogMode(bool logMode)
        {
            if (logMode)
            {
                if (spellBar != null)
                {
                    spellBar.SetPanelActiveAndInteractable(false);
                }
                if (battleLogPanel != null)
                {
                    battleLogPanel.EnterLogMode();
                }
            }
            else
            {
                if (battleLogPanel != null)
                {
                    battleLogPanel.ExitLogModeImmediate();
                }
                if (spellBar != null)
                {
                    spellBar.SetPanelActiveAndInteractable(true);
                }
                RefreshSpellBar();
            }
        }

        public bool AnimateHpTo(CombatantId combatant, int targetHp, int maxHp, Action onComplete = null)
        {
            SmoothHpBar bar = combatant == CombatantId.Player ? playerSmoothHpBar : opponentSmoothHpBar;
            if (bar != null)
            {
                return bar.AnimateTo(targetHp, maxHp, onComplete);
            }

            Slider slider = combatant == CombatantId.Player ? playerHealthBar : opponentHealthBar;
            TMP_Text txt = combatant == CombatantId.Player ? playerHealthText : opponentHealthText;
            if (slider != null)
            {
                slider.maxValue = Mathf.Max(1, maxHp);
                slider.value = targetHp;
            }
            if (txt != null)
            {
                txt.SetText("{0}/{1}", (float)targetHp, (float)maxHp);
            }
            onComplete?.Invoke();
            return false;
        }

        public void SnapHpAndVitalsToState(BattleState state)
        {
            if (state == null)
            {
                return;
            }

            SnapSingleCombatant(
                state.Player, playerSmoothHpBar, playerHealthBar, playerHealthText, playerShieldText, playerEnergyBar, playerEnergyText, playerStatusBar);
            SnapSingleCombatant(
                state.Opponent, opponentSmoothHpBar, opponentHealthBar, opponentHealthText, opponentShieldText, opponentEnergyBar, opponentEnergyText, opponentStatusBar);
        }

        public void ApplyStatusBadgeSnapshot(CombatantId combatant, ActiveStatusBadgeSnapshot[] snapshot)
        {
            StatusBadgeBarUI bar = combatant == CombatantId.Player ? playerStatusBar : opponentStatusBar;
            if (bar == null)
            {
                return;
            }

            if (snapshot == null)
            {
                RefreshStatusBar(combatant);
                return;
            }

            var temp = new List<ActiveStatusInstance>(snapshot.Length);
            for (int i = 0; i < snapshot.Length; i++)
            {
                ActiveStatusBadgeSnapshot s = snapshot[i];
                if (s.Definition == null || s.RemainingTurns <= 0)
                {
                    continue;
                }

                var inst = new ActiveStatusInstance(s.Definition, combatant, s.RemainingTurns, s.Stacks, s.Definition.RealTimeTickIntervalSeconds);
                temp.Add(inst);
            }
            bar.Refresh(temp);
        }

        public void ShowDeferredBattleResult(in BattleEndedEvent evt)
        {
            RefreshSpellBar();
            if (resultModal != null)
            {
                resultModal.Show(evt);
            }
        }

        public void SpawnDamagePopupImmediate(CombatantId target, int damageAmount, int shieldAbsorbed, bool isCritical)
        {
            if (shieldAbsorbed > 0 && damageAmount <= 0)
            {
                SpawnPopup(target, $"-{shieldAbsorbed} SHIELD", shieldPopupColor, 1.0f);
                return;
            }

            if (damageAmount <= 0)
            {
                return;
            }

            string shieldSuffix = shieldAbsorbed > 0 ? $" (-{shieldAbsorbed} SHD)" : string.Empty;
            string text = isCritical
                ? $"-{damageAmount} CRIT!{shieldSuffix}"
                : $"-{damageAmount}{shieldSuffix}";
            Color col = isCritical ? critPopupColor : damagePopupColor;
            float scale = isCritical ? 1.25f : 1.0f;
            SpawnPopup(target, text, col, scale);
        }

        public void SpawnHealPopupImmediate(CombatantId target, int healAmount)
        {
            if (healAmount > 0)
            {
                SpawnPopup(target, $"+{healAmount}", healPopupColor, 1.05f);
            }
        }

        public void SpawnStatusPopupImmediate(CombatantId target, StatusEffectSO statusEffect)
        {
            if (statusEffect != null)
            {
                SpawnPopup(target, $"+{statusEffect.DisplayName}", statusPopupColor, 0.95f);
            }
        }

        public void SpawnNotePopupImmediate(CombatantId target, string text, bool isStatusAccent = false)
        {
            Color col = isStatusAccent ? statusPopupColor : missPopupColor;
            SpawnPopup(target, text, col, isStatusAccent ? 1.05f : 1.0f);
        }

        public void TogglePacingMode()
        {
            if (PacingToggleLocked || _combatManager == null || !_combatManager.IsMatchActive)
            {
                return;
            }

            CombatPacingMode next = _combatManager.PacingMode == CombatPacingMode.TurnBased
                ? CombatPacingMode.RealTime
                : CombatPacingMode.TurnBased;
            _combatManager.SetPacingMode(next);
        }

        public void BindCombatManager(
            CombatManager combatManager,
            Func<SpellSO, bool> castDispatcher,
            Action onRematchRequested = null,
            Action onSetupRequested = null)
        {
            UnbindCombatManager();

            _combatManager = combatManager;
            _castDispatcher = castDispatcher;

            if (resultModal != null)
            {
                resultModal.BindCallbacks(onRematchRequested, onSetupRequested);
            }

            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted += HandleBattleStarted;
            _combatManager.OnTurnChanged += HandleTurnChanged;
            _combatManager.OnVitalsChanged += HandleVitalsChanged;
            _combatManager.OnSpellCast += HandleSpellCast;
            _combatManager.OnDamageDealt += HandleDamageDealt;
            _combatManager.OnHealApplied += HandleHealApplied;
            _combatManager.OnStatusApplied += HandleStatusApplied;
            _combatManager.OnStatusTicked += HandleStatusTicked;
            _combatManager.OnStatusExpired += HandleStatusExpired;
            _combatManager.OnActionSkipped += HandleActionSkipped;
            _combatManager.OnBattleEnded += HandleBattleEnded;
            _combatManager.OnPacingModeChanged += HandlePacingModeChanged;
        }

        public void UnbindCombatManager()
        {
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted -= HandleBattleStarted;
            _combatManager.OnTurnChanged -= HandleTurnChanged;
            _combatManager.OnVitalsChanged -= HandleVitalsChanged;
            _combatManager.OnSpellCast -= HandleSpellCast;
            _combatManager.OnDamageDealt -= HandleDamageDealt;
            _combatManager.OnHealApplied -= HandleHealApplied;
            _combatManager.OnStatusApplied -= HandleStatusApplied;
            _combatManager.OnStatusTicked -= HandleStatusTicked;
            _combatManager.OnStatusExpired -= HandleStatusExpired;
            _combatManager.OnActionSkipped -= HandleActionSkipped;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
            _combatManager.OnPacingModeChanged -= HandlePacingModeChanged;
            _combatManager = null;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            _lastDisplayedTimerSecond = -1;
            _lastDisplayedRound = -1;
            _lastPacingMode = (CombatPacingMode)(-1);
            _realTimeUiSyncTimer = 0f;
            if (resultModal != null) resultModal.Hide();
            if (floatingTextPool != null) floatingTextPool.ReturnAll();
            if (playerStatusBar != null) playerStatusBar.Clear();
            if (opponentStatusBar != null) opponentStatusBar.Clear();

            if (playerHeaderText != null)
            {
                playerHeaderText.text = $"{evt.PlayerGuild.GuildName} • {evt.PlayerPath.DisplayName}";
            }

            if (opponentHeaderText != null)
            {
                opponentHeaderText.text = $"{evt.OpponentGuild.GuildName} • {evt.OpponentPath.DisplayName}";
            }

            if (terrainLabelText != null)
            {
                terrainLabelText.text = evt.Terrain != null
                    ? evt.Terrain.DisplayName
                    : "Neutral Arena";
            }

            if (terrainBadgeColor != null)
            {
                terrainBadgeColor.color = evt.Terrain != null ? evt.Terrain.AmbientColor : Color.gray;
            }

            RefreshPacingToggleVisual(evt.PacingMode);

            if (playerSmoothHpBar != null)
            {
                playerSmoothHpBar.InitializeImmediate(evt.PlayerMaxHealth, evt.PlayerMaxHealth, battleLogConfig);
            }
            if (opponentSmoothHpBar != null)
            {
                opponentSmoothHpBar.InitializeImmediate(evt.OpponentMaxHealth, evt.OpponentMaxHealth, battleLogConfig);
            }

            SetTurnSequenceLock(false);
            SetCommandOrLogMode(logMode: false);

            if (spellBar != null && _combatManager?.State != null)
            {
                spellBar.Initialize(_combatManager.State.Player.Loadout, _castDispatcher);
                RefreshSpellBar();
            }
        }

        private void HandleTurnChanged(TurnChangedEvent evt)
        {
            _activeTurnTotalDuration = Mathf.Max(1f, evt.TurnDurationSeconds);
            _lastDisplayedTimerSecond = Mathf.CeilToInt(evt.TurnDurationSeconds);
            CombatPacingMode mode = _combatManager != null ? _combatManager.PacingMode : CombatPacingMode.TurnBased;
            _lastDisplayedRound = evt.RoundNumber;
            _lastPacingMode = mode;

            if (turnBannerText != null)
            {
                string actorLabel = mode == CombatPacingMode.RealTime
                    ? "REAL-TIME"
                    : (evt.ActiveCombatant == CombatantId.Player ? "YOUR TURN" : "OPPONENT TURN");
                turnBannerText.text = $"R{evt.RoundNumber} • {actorLabel}";
            }

            if (turnTimerText != null)
            {
                turnTimerText.SetText("{0}s", _lastDisplayedTimerSecond);
            }

            RefreshSpellBar();
        }

        private void HandlePacingModeChanged(PacingModeChangedEvent evt)
        {
            _lastDisplayedTimerSecond = -1;
            _lastPacingMode = evt.PacingMode;
            RefreshPacingToggleVisual(evt.PacingMode);
            if (_combatManager?.State != null)
            {
                _lastDisplayedRound = _combatManager.State.RoundNumber;
                if (turnBannerText != null)
                {
                    string label = evt.PacingMode == CombatPacingMode.RealTime
                        ? "REAL-TIME"
                        : (_combatManager.State.ActiveCombatantId == CombatantId.Player ? "YOUR TURN" : "OPPONENT TURN");
                    turnBannerText.text = $"R{_combatManager.State.RoundNumber} • {label}";
                }
            }

            if (evt.PacingMode == CombatPacingMode.RealTime && turnTimerFillImage != null)
            {
                turnTimerFillImage.fillAmount = 1f;
            }
            RefreshSpellBar();
        }

        private void HandleVitalsChanged(VitalsChangedEvent evt)
        {
            bool isTurnBased = _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased;
            bool gateHp = DeferHpDisplayToDirector && isTurnBased;

            if (evt.Combatant == CombatantId.Player)
            {
                UpdateVitalsWidgets(
                    gateHp ? null : (playerSmoothHpBar != null ? null : playerHealthBar),
                    gateHp ? null : (playerSmoothHpBar != null ? null : playerHealthText),
                    playerShieldText,
                    evt.Health, evt.MaxHealth, evt.Shield,
                    playerEnergyBar, playerEnergyText, evt.Energy, evt.MaxEnergy);

                if (!gateHp && playerSmoothHpBar != null)
                {
                    playerSmoothHpBar.AnimateTo(evt.Health, evt.MaxHealth);
                }

                RefreshSpellBar();
            }
            else
            {
                UpdateVitalsWidgets(
                    gateHp ? null : (opponentSmoothHpBar != null ? null : opponentHealthBar),
                    gateHp ? null : (opponentSmoothHpBar != null ? null : opponentHealthText),
                    opponentShieldText,
                    evt.Health, evt.MaxHealth, evt.Shield,
                    opponentEnergyBar, opponentEnergyText, evt.Energy, evt.MaxEnergy);

                if (!gateHp && opponentSmoothHpBar != null)
                {
                    opponentSmoothHpBar.AnimateTo(evt.Health, evt.MaxHealth);
                }
            }
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            if (!ShouldDeferFloatingPopups())
            {
                if (evt.DidMiss)
                {
                    SpawnPopup(evt.Target, "MISS!", missPopupColor, 1.0f);
                }
                else if (evt.WasBluffTriggered && evt.ResolvedSpell != null)
                {
                    SpawnPopup(evt.Caster, $"BLUFF: {evt.ResolvedSpell.DisplayName}", statusPopupColor, 1.05f);
                }
            }

            RefreshSpellBar();
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            if (ShouldDeferFloatingPopups())
            {
                return;
            }

            SpawnDamagePopupImmediate(evt.Defender, evt.DamageAmount, evt.ShieldAbsorbed, evt.IsCritical);

            if (evt.Defender == CombatantId.Player &&
                !evt.IsSelfDamage &&
                (evt.DamageAmount > 0 || evt.ShieldAbsorbed > 0))
            {
                PlayerImpactFeedbackUI impactUi = ResolvePlayerImpactFeedback();
                if (impactUi != null)
                {
                    impactUi.PlayPlayerImpact(evt.SourceSpell, evt.DamageAmount, evt.ShieldAbsorbed, evt.IsCritical);
                }
            }
        }

        private PlayerImpactFeedbackUI ResolvePlayerImpactFeedback()
        {
            if (playerImpactFeedback == null)
            {
                playerImpactFeedback = FindAnyObjectByType<PlayerImpactFeedbackUI>();
            }
            return playerImpactFeedback;
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (ShouldDeferFloatingPopups())
            {
                return;
            }

            SpawnHealPopupImmediate(evt.Target, evt.HealAmount);
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            if (!ShouldDeferFloatingPopups())
            {
                SpawnStatusPopupImmediate(evt.Target, evt.StatusEffect);
            }
            bool gateBadges = DeferStatusBadgeRefreshToDirector && _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased;
            if (!gateBadges)
            {
                RefreshStatusBar(evt.Target);
            }
            RefreshSpellBar();
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            bool gateBadges = DeferStatusBadgeRefreshToDirector && _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased;
            if (!gateBadges)
            {
                RefreshStatusBar(evt.Target);
            }
        }

        private void HandleStatusExpired(StatusExpiredEvent evt)
        {
            bool gateBadges = DeferStatusBadgeRefreshToDirector && _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased;
            if (!gateBadges)
            {
                RefreshStatusBar(evt.Target);
            }
            RefreshSpellBar();
        }

        private void HandleActionSkipped(ActionSkippedEvent evt)
        {
            if (!ShouldDeferFloatingPopups())
            {
                SpawnPopup(evt.Combatant, "SKIPPED!", missPopupColor, 1.1f);
            }
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            RefreshSpellBar();
            if (DeferResultModalToDirector && _combatManager != null && _combatManager.PacingMode == CombatPacingMode.TurnBased)
            {
                return;
            }

            if (resultModal != null)
            {
                resultModal.Show(evt);
            }
        }

        private void RefreshSpellBar()
        {
            if (spellBar == null || _combatManager?.State == null)
            {
                return;
            }

            CombatPacingMode mode = _combatManager.PacingMode;
            bool isPlayerTurn = _combatManager.IsMatchActive &&
                                !_externalInputLocked &&
                                !_turnSequenceLocked &&
                                (mode == CombatPacingMode.RealTime || _combatManager.State.ActiveCombatantId == CombatantId.Player);
            float secPerTurn = _combatManager.State.Config != null ? _combatManager.State.Config.StatusTickIntervalSeconds : 1.5f;
            spellBar.RefreshFromCombatant(_combatManager.State.Player, isPlayerTurn, mode, secPerTurn);
        }

        private static void SnapSingleCombatant(
            CombatantState c,
            SmoothHpBar smoothHp,
            Slider hpBar,
            TMP_Text hpText,
            TMP_Text shieldText,
            Slider enBar,
            TMP_Text enText,
            StatusBadgeBarUI statusBar)
        {
            if (c == null) return;
            if (smoothHp != null)
            {
                smoothHp.InitializeImmediate(c.CurrentHealth, c.MaxHealth);
                UpdateVitalsWidgets(null, null, shieldText, c.CurrentHealth, c.MaxHealth, c.CurrentShield, enBar, enText, c.CurrentEnergy, c.MaxEnergy);
            }
            else
            {
                UpdateVitalsWidgets(hpBar, hpText, shieldText, c.CurrentHealth, c.MaxHealth, c.CurrentShield, enBar, enText, c.CurrentEnergy, c.MaxEnergy);
            }
            if (statusBar != null)
            {
                statusBar.Refresh(c.ActiveStatuses);
            }
        }

        private void RefreshStatusBar(CombatantId combatant)
        {
            if (_combatManager?.State == null)
            {
                return;
            }

            CombatantState state = _combatManager.State.GetCombatant(combatant);
            StatusBadgeBarUI bar = combatant == CombatantId.Player ? playerStatusBar : opponentStatusBar;
            if (bar != null)
            {
                bar.Refresh(state.ActiveStatuses);
            }
        }

        private void RefreshPacingToggleVisual(CombatPacingMode mode)
        {
            if (pacingToggleText != null)
            {
                pacingToggleText.text = mode == CombatPacingMode.RealTime ? "RT" : "TB";
            }

            if (pacingToggleButton != null && pacingToggleButton.targetGraphic is Image img)
            {
                img.color = mode == CombatPacingMode.RealTime
                    ? new Color(0.76f, 0.44f, 0.14f, 1f)
                    : new Color(0.18f, 0.34f, 0.50f, 1f);
            }
        }

        private void SpawnPopup(CombatantId target, string text, Color color, float scale)
        {
            if (floatingTextPool == null)
            {
                return;
            }

            if (target == CombatantId.Player)
            {
                floatingTextPool.SpawnForPlayer(text, color, scale);
            }
            else
            {
                floatingTextPool.SpawnForOpponent(text, color, scale);
            }
        }

        private static void UpdateVitalsWidgets(
            Slider hpBar, TMP_Text hpText, TMP_Text shieldText, int hp, int maxHp, int shield,
            Slider enBar, TMP_Text enText, int energy, int maxEnergy)
        {
            if (hpBar != null)
            {
                hpBar.maxValue = Mathf.Max(1, maxHp);
                hpBar.value = hp;
            }

            if (hpText != null)
            {
                hpText.SetText("{0}/{1}", (float)hp, (float)maxHp);
            }

            if (shieldText != null)
            {
                bool hasShield = shield > 0;
                if (shieldText.gameObject.activeSelf != hasShield)
                {
                    shieldText.gameObject.SetActive(hasShield);
                }

                if (hasShield)
                {
                    shieldText.SetText("SHD {0}", shield);
                }
            }

            if (enBar != null)
            {
                enBar.maxValue = Mathf.Max(1, maxEnergy);
                enBar.value = energy;
            }

            if (enText != null)
            {
                enText.SetText("{0}/{1}", (float)energy, (float)maxEnergy);
            }
        }
    }
}
