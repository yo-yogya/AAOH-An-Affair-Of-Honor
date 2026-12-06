using System;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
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
        [SerializeField] private FloatingCombatTextPool floatingTextPool = null;
        [SerializeField] private BattleResultModalUI resultModal = null;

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
                resultModal?.Hide();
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

        public void TogglePacingMode()
        {
            if (_combatManager == null || !_combatManager.IsMatchActive)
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
            resultModal?.Hide();
            floatingTextPool?.ReturnAll();
            playerStatusBar?.Clear();
            opponentStatusBar?.Clear();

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
            if (evt.Combatant == CombatantId.Player)
            {
                UpdateVitalsWidgets(
                    playerHealthBar, playerHealthText, playerShieldText, evt.Health, evt.MaxHealth, evt.Shield,
                    playerEnergyBar, playerEnergyText, evt.Energy, evt.MaxEnergy);
                RefreshSpellBar();
            }
            else
            {
                UpdateVitalsWidgets(
                    opponentHealthBar, opponentHealthText, opponentShieldText, evt.Health, evt.MaxHealth, evt.Shield,
                    opponentEnergyBar, opponentEnergyText, evt.Energy, evt.MaxEnergy);
            }
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            if (evt.DidMiss)
            {
                SpawnPopup(evt.Target, "MISS!", missPopupColor, 1.0f);
            }
            else if (evt.WasBluffTriggered && evt.ResolvedSpell != null)
            {
                SpawnPopup(evt.Caster, $"BLUFF: {evt.ResolvedSpell.DisplayName}", statusPopupColor, 1.05f);
            }

            RefreshSpellBar();
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            if (evt.ShieldAbsorbed > 0 && evt.DamageAmount <= 0)
            {
                SpawnPopup(evt.Defender, $"-{evt.ShieldAbsorbed} SHIELD", shieldPopupColor, 1.0f);
                return;
            }

            if (evt.DamageAmount <= 0)
            {
                return;
            }

            string shieldSuffix = evt.ShieldAbsorbed > 0 ? $" (-{evt.ShieldAbsorbed} SHD)" : string.Empty;
            string text = evt.IsCritical
                ? $"-{evt.DamageAmount} CRIT!{shieldSuffix}"
                : $"-{evt.DamageAmount}{shieldSuffix}";
            Color col = evt.IsCritical ? critPopupColor : damagePopupColor;
            float scale = evt.IsCritical ? 1.25f : 1.0f;
            SpawnPopup(evt.Defender, text, col, scale);
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (evt.HealAmount > 0)
            {
                SpawnPopup(evt.Target, $"+{evt.HealAmount}", healPopupColor, 1.05f);
            }
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            SpawnPopup(evt.Target, $"+{evt.StatusEffect.DisplayName}", statusPopupColor, 0.95f);
            RefreshStatusBar(evt.Target);
            RefreshSpellBar();
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            RefreshStatusBar(evt.Target);
        }

        private void HandleStatusExpired(StatusExpiredEvent evt)
        {
            RefreshStatusBar(evt.Target);
            RefreshSpellBar();
        }

        private void HandleActionSkipped(ActionSkippedEvent evt)
        {
            SpawnPopup(evt.Combatant, "SKIPPED!", missPopupColor, 1.1f);
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            RefreshSpellBar();
            resultModal?.Show(evt);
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
                                (mode == CombatPacingMode.RealTime || _combatManager.State.ActiveCombatantId == CombatantId.Player);
            float secPerTurn = _combatManager.State.Config != null ? _combatManager.State.Config.StatusTickIntervalSeconds : 1.5f;
            spellBar.RefreshFromCombatant(_combatManager.State.Player, isPlayerTurn, mode, secPerTurn);
        }

        private void RefreshStatusBar(CombatantId combatant)
        {
            if (_combatManager?.State == null)
            {
                return;
            }

            CombatantState state = _combatManager.State.GetCombatant(combatant);
            StatusBadgeBarUI bar = combatant == CombatantId.Player ? playerStatusBar : opponentStatusBar;
            bar?.Refresh(state.ActiveStatuses);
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
