using System.Collections.Generic;
using AAOH.AR;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Synchronizes the AR-fantasy PreBattleSetup chrome:
    /// - Centered expandable Settings & Match Configuration Modal (covering middle of screen)
    /// - Always-visible aspect-adaptive Guild showcase (Icon + Name) & Match Navigation strip (Start Battle / Settings)
    /// - Top-Left Player Emblem Badge & live Stats / Affinities / Selected Spell detail card
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHSetupFantasyBridge : MonoBehaviour
    {
        [Header("Core Setup Controller")]
        [SerializeField] private PreBattleSetupUI setupUI = null;
        [SerializeField] private SpellBarController previewSpellBar = null;
        [SerializeField] private ArenaModeController arenaModeController = null;

        [Header("Centered Settings Modal & Triggers")]
        [SerializeField] private GameObject modalBackdropDimmer = null;
        [SerializeField] private GameObject inspectorCardRoot = null;
        [SerializeField] private Button toggleInspectorButton = null;
        [SerializeField] private Button closeInspectorButton = null;
        [SerializeField] private Button modalStartBattleButton = null;
        [SerializeField] private Button modalMainMenuButton = null;
        [SerializeField] private Button backdropCloseButton = null;
        [SerializeField] private bool startInspectorExpanded = false;

        [Header("Always-Visible Quick Guild & Navigation Bar")]
        [SerializeField] private Image quickGuildIconImage = null;
        [SerializeField] private TMP_Text quickGuildNameText = null;
        [SerializeField] private TMP_Text quickGuildTraitText = null;
        [SerializeField] private Image quickGuildUnderlineImage = null;
        [SerializeField] private Button quickPrevGuildButton = null;
        [SerializeField] private Button quickNextGuildButton = null;
        [SerializeField] private Button quickOpenSettingsButton = null;
        [SerializeField] private Button quickStartBattleButton = null;

        [Header("Top-Left Compact Player Badge")]
        [SerializeField] private Image topPlayerEmblemImage = null;
        [SerializeField] private TMP_Text topPlayerNameText = null;
        [SerializeField] private Image topPlayerHpFill = null;
        [SerializeField] private TMP_Text topPlayerHpText = null;
        [SerializeField] private Image topPlayerEnFill = null;
        [SerializeField] private TMP_Text topPlayerEnText = null;

        [Header("Top-Center Status Banner")]
        [SerializeField] private TMP_Text topStatusBannerText = null;

        [Header("Centered Modal Readouts (Player, Stats, Affinities, Opponent)")]
        [SerializeField] private TMP_Text inspectorHeaderText = null;
        [SerializeField] private TMP_Text inspectorSubheaderText = null;
        [SerializeField] private Image inspectorHpFill = null;
        [SerializeField] private TMP_Text inspectorHpText = null;
        [SerializeField] private Image inspectorEnFill = null;
        [SerializeField] private TMP_Text inspectorEnText = null;
        [SerializeField] private Image[] affinityRingImages = null;
        [SerializeField] private TMP_Text[] affinityCodeTexts = null;
        [SerializeField] private TMP_Text inspectorStatsLeftText = null;
        [SerializeField] private TMP_Text inspectorStatsRightText = null;
        [SerializeField] private Image modalOpponentIconImage = null;
        [SerializeField] private TMP_Text modalOpponentNameText = null;

        [Header("Selected Spell Detail Card")]
        [SerializeField] private GameObject centerSpellCardRoot = null;
        [SerializeField] private Button dismissSpellCardButton = null;
        [SerializeField] private Image centerSpellIconImage = null;
        [SerializeField] private Image centerSpellAccentBar = null;
        [SerializeField] private TMP_Text centerSpellNameText = null;
        [SerializeField] private TMP_Text centerSpellDescText = null;
        [SerializeField] private TMP_Text centerSpellCostText = null;
        [SerializeField] private TMP_Text centerSpellCooldownText = null;
        [SerializeField] private TMP_Text centerSpellPowerText = null;
        [SerializeField] private TMP_Text startBannerCaptionText = null;

        [Header("Wired Setup Selector Triggers (Read-Only Listeners)")]
        [SerializeField] private Button[] selectorTriggerButtons = null;

        private bool _isInspectorExpanded;
        private GuildSO _lastGuild;
        private SpellSO _selectedPreviewSpell;
        private bool _listenersBound;
        private readonly List<SpellButtonUI> _subscribedSlots = new List<SpellButtonUI>(12);
        private static Sprite _cachedAquaCrestSprite;
        private static bool _searchedAquaCrest;

        internal static Sprite ResolveHudGuildCrest(GuildSO guild)
        {
            if (guild == null)
            {
                return null;
            }

            if (guild.GuildType == GuildType.Aqua)
            {
                if (!_searchedAquaCrest)
                {
                    _searchedAquaCrest = true;
                    _cachedAquaCrestSprite = Resources.Load<Sprite>("AAOH/UI/aqua-crest");
                }

                if (_cachedAquaCrestSprite != null)
                {
                    return _cachedAquaCrestSprite;
                }
            }

            return guild.Icon;
        }

        public bool IsInspectorExpanded => inspectorCardRoot != null ? inspectorCardRoot.activeSelf : _isInspectorExpanded;
        public bool IsSettingsMenuOpen => IsInspectorExpanded;
        public SpellSO SelectedPreviewSpell => _selectedPreviewSpell;

        private void Awake()
        {
            SetInspectorExpanded(startInspectorExpanded);
            if (centerSpellCardRoot != null)
            {
                centerSpellCardRoot.SetActive(false);
            }
        }

        private void Start()
        {
            RefreshAllFromSetup(selectDefaultSpell: _selectedPreviewSpell == null);
        }

        private void OnEnable()
        {
            BindListeners();
            if (centerSpellCardRoot != null)
            {
                centerSpellCardRoot.SetActive(false);
            }
            RefreshAllFromSetup(selectDefaultSpell: _selectedPreviewSpell == null);
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        public void SetInspectorExpanded(bool expanded)
        {
            _isInspectorExpanded = expanded;
            if (inspectorCardRoot != null && inspectorCardRoot.activeSelf != expanded)
            {
                inspectorCardRoot.SetActive(expanded);
            }
            if (modalBackdropDimmer != null && modalBackdropDimmer.activeSelf != expanded)
            {
                modalBackdropDimmer.SetActive(expanded);
            }
        }

        public void ToggleInspectorExpanded()
        {
            SetInspectorExpanded(!IsInspectorExpanded);
        }

        public void SelectPreviewSpell(SpellSO spell)
        {
            _selectedPreviewSpell = spell;
            if (centerSpellCardRoot != null && !centerSpellCardRoot.activeSelf && spell != null)
            {
                centerSpellCardRoot.SetActive(true);
            }
            UpdateCenterSpellCard();
            UpdatePreviewSlotSelectionHighlights();
        }

        public void RefreshAllFromSetup(bool selectDefaultSpell = false)
        {
            if (setupUI == null)
            {
                return;
            }

            MatchSetup matchSetup = setupUI.BuildMatchSetup();
            if (matchSetup == null)
            {
                return;
            }

            GuildSO playerGuild = matchSetup.PlayerGuild;
            CombatPathSO playerPath = matchSetup.PlayerPath;
            GuildSO oppGuild = matchSetup.OpponentGuild;
            CombatPathSO oppPath = matchSetup.OpponentPath;
            TerrainSO terrain = matchSetup.Terrain;

            CombatantPreviewStats stats = AAOHCombatantStatPreview.Compute(
                matchSetup.CombatConfig,
                playerGuild,
                playerPath,
                terrain);

            if (topStatusBannerText != null)
            {
                bool isArCamera = IsArCameraModeActive();
                if (matchSetup.PacingMode == CombatPacingMode.RealTime)
                {
                    topStatusBannerText.text = isArCamera ? "AR REAL-TIME" : "REAL-TIME DUEL";
                }
                else
                {
                    topStatusBannerText.text = isArCamera ? "AR DUEL READY" : "DUEL READY";
                }
            }

            if (playerGuild != null)
            {
                Sprite hudCrest = ResolveHudGuildCrest(playerGuild);
                if (topPlayerEmblemImage != null)
                {
                    topPlayerEmblemImage.sprite = hudCrest;
                    topPlayerEmblemImage.preserveAspect = true;
                    topPlayerEmblemImage.enabled = hudCrest != null;
                }

                if (quickGuildIconImage != null)
                {
                    quickGuildIconImage.sprite = hudCrest;
                    quickGuildIconImage.preserveAspect = true;
                    quickGuildIconImage.enabled = hudCrest != null;
                }

                Color guildHeaderColor = playerGuild.GuildType == GuildType.Aqua
                    ? new Color(56f / 255f, 189f / 255f, 248f / 255f, 1f)
                    : Color.Lerp(playerGuild.AccentColor, Color.white, 0.35f);

                if (quickGuildNameText != null)
                {
                    quickGuildNameText.text = playerGuild.GuildName.ToUpperInvariant();
                    quickGuildNameText.color = guildHeaderColor;
                }

                if (quickGuildUnderlineImage != null)
                {
                    quickGuildUnderlineImage.color = guildHeaderColor;
                }

                if (quickGuildTraitText != null)
                {
                    string pathName = playerPath != null ? playerPath.DisplayName : "Balanced";
                    int synergyPct = PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(playerGuild, terrain);
                    string synergyTag = synergyPct > 0
                        ? $"  •  <color=#38BDF8><b>ARENA +{synergyPct}%</b></color>"
                        : synergyPct < 0
                            ? $"  •  <color=#FF6259><b>ARENA {synergyPct}%</b></color>"
                            : string.Empty;
                    quickGuildTraitText.text = $"{pathName} • {playerGuild.PassiveTraitName}{synergyTag}";
                }
            }

            string guildUpper = playerGuild != null ? playerGuild.GuildName.ToUpperInvariant() : "DUELIST";
            string pathUpper = playerPath != null ? playerPath.DisplayName.ToUpperInvariant() : "BALANCED";

            if (topPlayerNameText != null)
            {
                topPlayerNameText.text = playerGuild != null ? playerGuild.GuildName : "Player";
            }

            if (topPlayerHpFill != null) topPlayerHpFill.fillAmount = 1f;
            if (topPlayerEnFill != null) topPlayerEnFill.fillAmount = 1f;
            if (topPlayerHpText != null) topPlayerHpText.text = $"{stats.MaxHealth}/{stats.MaxHealth}";
            if (topPlayerEnText != null) topPlayerEnText.text = $"{stats.MaxEnergy}/{stats.MaxEnergy}";

            if (inspectorHeaderText != null)
            {
                inspectorHeaderText.text = $"{guildUpper} • {pathUpper}";
            }

            if (inspectorSubheaderText != null && playerPath != null)
            {
                string baseDesc = playerGuild != null
                    ? $"{playerGuild.PassiveTraitName}: {playerGuild.PassiveTraitDescription}"
                    : playerPath.Description;
                string terrainLabel = terrain != null ? terrain.DisplayName : "Neutral Arena";
                inspectorSubheaderText.text = $"{baseDesc}\n{terrainLabel}: {PreBattleSetupUI.FormatSynergyRichBadge(playerGuild, terrain, "ARENA")}";
            }

            if (inspectorHpFill != null) inspectorHpFill.fillAmount = 1f;
            if (inspectorEnFill != null) inspectorEnFill.fillAmount = 1f;
            if (inspectorHpText != null) inspectorHpText.text = $"{stats.MaxHealth}/{stats.MaxHealth}";
            if (inspectorEnText != null) inspectorEnText.text = $"{stats.MaxEnergy}/{stats.MaxEnergy}";

            if (inspectorStatsLeftText != null)
            {
                inspectorStatsLeftText.text = $"ATK:  {stats.AttackPower}\nSPD:  {stats.Speed}";
            }

            if (inspectorStatsRightText != null)
            {
                inspectorStatsRightText.text = $"DEF:  {stats.Defense}\nCRIT: {stats.CritChancePercent}%";
            }

            if (oppGuild != null)
            {
                if (modalOpponentIconImage != null)
                {
                    modalOpponentIconImage.sprite = oppGuild.Icon;
                    modalOpponentIconImage.preserveAspect = true;
                    modalOpponentIconImage.enabled = oppGuild.Icon != null;
                }

                if (modalOpponentNameText != null)
                {
                    string oppPathName = oppPath != null ? oppPath.DisplayName : "Balanced";
                    int oppSynergyPct = PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(oppGuild, terrain);
                    string oppTag = oppSynergyPct > 0
                        ? $" <color=#3EEB8A><b>[+{oppSynergyPct}%]</b></color>"
                        : oppSynergyPct < 0
                            ? $" <color=#FF6259><b>[{oppSynergyPct}%]</b></color>"
                            : string.Empty;
                    modalOpponentNameText.text = $"{oppGuild.GuildName} ({oppPathName}){oppTag}";
                }
            }

            UpdateAffinityMedallions(playerGuild, terrain);

            bool guildChanged = playerGuild != _lastGuild;
            _lastGuild = playerGuild;
            if (selectDefaultSpell || guildChanged || _selectedPreviewSpell == null)
            {
                _selectedPreviewSpell = ResolveFirstSpell(playerGuild);
            }

            UpdateCenterSpellCard();
            SyncPreviewSlotStateAndListeners();
            UpdatePreviewSlotSelectionHighlights();

            if (startBannerCaptionText != null && oppGuild != null)
            {
                startBannerCaptionText.text = $"VS {oppGuild.GuildName.ToUpperInvariant()}";
            }
        }

        private void UpdateAffinityMedallions(GuildSO guild, TerrainSO terrain)
        {
            if (affinityRingImages == null)
            {
                return;
            }

            IReadOnlyList<CombatElement> elems = guild != null ? guild.AffinityElements : null;
            int elemCount = elems != null ? elems.Count : 0;

            for (int i = 0; i < affinityRingImages.Length; i++)
            {
                Image ring = affinityRingImages[i];
                TMP_Text label = affinityCodeTexts != null && i < affinityCodeTexts.Length
                    ? affinityCodeTexts[i]
                    : null;

                if (i < elemCount)
                {
                    CombatElement el = elems[i];
                    if (ring != null)
                    {
                        ring.gameObject.SetActive(true);
                        ring.color = AAOHCombatantStatPreview.GetElementColor(el);
                    }
                    if (label != null)
                    {
                        label.text = AAOHCombatantStatPreview.GetElementShortCode(el);
                    }
                }
                else if (i == elemCount && terrain != null && guild != null && PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(guild, terrain) != 0)
                {
                    int pct = PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(guild, terrain);
                    bool boosted = pct > 0;
                    if (ring != null)
                    {
                        ring.gameObject.SetActive(true);
                        ring.color = boosted
                            ? new Color(0.22f, 0.92f, 0.56f, 1f)
                            : new Color(0.95f, 0.34f, 0.30f, 1f);
                    }
                    if (label != null)
                    {
                        label.text = boosted ? $"+{pct}" : pct.ToString();
                    }
                }
                else if (ring != null)
                {
                    ring.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateCenterSpellCard()
        {
            SpellSO spell = _selectedPreviewSpell;
            if (spell == null)
            {
                return;
            }

            if (centerSpellIconImage != null)
            {
                centerSpellIconImage.sprite = spell.Icon;
                centerSpellIconImage.preserveAspect = true;
                centerSpellIconImage.enabled = spell.Icon != null;
            }

            if (centerSpellAccentBar != null)
            {
                centerSpellAccentBar.color = spell.AccentColor;
            }

            if (centerSpellNameText != null)
            {
                centerSpellNameText.text = spell.DisplayName.ToUpperInvariant();
            }

            if (centerSpellDescText != null)
            {
                centerSpellDescText.text = spell.Description;
            }

            if (centerSpellCostText != null)
            {
                centerSpellCostText.text = $"Cost: {spell.EnergyCost} EN";
            }

            if (centerSpellCooldownText != null)
            {
                centerSpellCooldownText.text = spell.CooldownTurns > 0
                    ? $"Cooldown: {spell.CooldownTurns}t"
                    : "Cooldown: None";
            }

            if (centerSpellPowerText != null)
            {
                if (spell.BaseDamage > 0) centerSpellPowerText.text = $"Power: {spell.BaseDamage} DMG";
                else if (spell.BaseHeal > 0) centerSpellPowerText.text = $"Heal: {spell.BaseHeal} HP";
                else if (spell.BaseShield > 0) centerSpellPowerText.text = $"Shield: {spell.BaseShield} SHD";
                else centerSpellPowerText.text = $"Tier: {spell.Tier}";
            }
        }

        private void UpdatePreviewSlotSelectionHighlights()
        {
            if (previewSpellBar == null || previewSpellBar.Slots == null)
            {
                return;
            }

            IReadOnlyList<SpellButtonUI> slots = previewSpellBar.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                SpellButtonUI slot = slots[i];
                if (slot != null)
                {
                    slot.SetSelectedHighlight(slot.gameObject.activeSelf && slot.BoundSpell == _selectedPreviewSpell);
                }
            }
        }

        private static SpellSO ResolveFirstSpell(GuildSO guild)
        {
            if (guild == null || guild.StartingSpells == null)
            {
                return null;
            }

            for (int i = 0; i < guild.StartingSpells.Count; i++)
            {
                if (guild.StartingSpells[i] != null)
                {
                    return guild.StartingSpells[i];
                }
            }

            return guild.FallbackSpell;
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }
            _listenersBound = true;

            if (toggleInspectorButton != null) toggleInspectorButton.onClick.AddListener(ToggleInspectorExpanded);
            if (closeInspectorButton != null) closeInspectorButton.onClick.AddListener(HandleCloseInspectorClicked);
            if (backdropCloseButton != null) backdropCloseButton.onClick.AddListener(HandleCloseInspectorClicked);
            if (quickOpenSettingsButton != null) quickOpenSettingsButton.onClick.AddListener(ToggleInspectorExpanded);
            if (quickPrevGuildButton != null) quickPrevGuildButton.onClick.AddListener(HandleQuickPrevGuild);
            if (quickNextGuildButton != null) quickNextGuildButton.onClick.AddListener(HandleQuickNextGuild);
            if (quickStartBattleButton != null) quickStartBattleButton.onClick.AddListener(HandleStartBattleClicked);
            if (modalStartBattleButton != null) modalStartBattleButton.onClick.AddListener(HandleStartBattleClicked);
            if (modalMainMenuButton != null) modalMainMenuButton.onClick.AddListener(HandleReturnToMainMenuClicked);
            if (dismissSpellCardButton != null) dismissSpellCardButton.onClick.AddListener(HandleDismissSpellCard);

            SyncPreviewSlotStateAndListeners();

            if (selectorTriggerButtons != null)
            {
                for (int i = 0; i < selectorTriggerButtons.Length; i++)
                {
                    if (selectorTriggerButtons[i] != null)
                    {
                        selectorTriggerButtons[i].onClick.AddListener(HandleSetupSelectorChanged);
                    }
                }
            }

            ArenaModeController modeCtrl = ResolveArenaModeController();
            if (modeCtrl != null)
            {
                modeCtrl.OnActiveModeChanged += HandleArenaModeChanged;
            }
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }
            _listenersBound = false;

            if (toggleInspectorButton != null) toggleInspectorButton.onClick.RemoveListener(ToggleInspectorExpanded);
            if (closeInspectorButton != null) closeInspectorButton.onClick.RemoveListener(HandleCloseInspectorClicked);
            if (backdropCloseButton != null) backdropCloseButton.onClick.RemoveListener(HandleCloseInspectorClicked);
            if (quickOpenSettingsButton != null) quickOpenSettingsButton.onClick.RemoveListener(ToggleInspectorExpanded);
            if (quickPrevGuildButton != null) quickPrevGuildButton.onClick.RemoveListener(HandleQuickPrevGuild);
            if (quickNextGuildButton != null) quickNextGuildButton.onClick.RemoveListener(HandleQuickNextGuild);
            if (quickStartBattleButton != null) quickStartBattleButton.onClick.RemoveListener(HandleStartBattleClicked);
            if (modalStartBattleButton != null) modalStartBattleButton.onClick.RemoveListener(HandleStartBattleClicked);
            if (modalMainMenuButton != null) modalMainMenuButton.onClick.RemoveListener(HandleReturnToMainMenuClicked);
            if (dismissSpellCardButton != null) dismissSpellCardButton.onClick.RemoveListener(HandleDismissSpellCard);

            UnbindPreviewSlotListeners();

            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged -= HandleArenaModeChanged;
            }

            if (selectorTriggerButtons != null)
            {
                for (int i = 0; i < selectorTriggerButtons.Length; i++)
                {
                    if (selectorTriggerButtons[i] != null)
                    {
                        selectorTriggerButtons[i].onClick.RemoveListener(HandleSetupSelectorChanged);
                    }
                }
            }
        }

        private ArenaModeController ResolveArenaModeController()
        {
            if (arenaModeController == null)
            {
                arenaModeController = FindFirstObjectByType<ArenaModeController>(FindObjectsInactive.Include);
            }
            return arenaModeController;
        }

        private bool IsArCameraModeActive()
        {
            ArenaModeController modeCtrl = ResolveArenaModeController();
            return modeCtrl != null && !modeCtrl.IsNonARMode;
        }

        private void HandleArenaModeChanged(ArenaPlayMode _)
        {
            RefreshAllFromSetup(selectDefaultSpell: false);
        }

        private void SyncPreviewSlotStateAndListeners()
        {
            if (previewSpellBar == null || previewSpellBar.Slots == null)
            {
                return;
            }

            IReadOnlyList<SpellButtonUI> slots = previewSpellBar.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                SpellButtonUI slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                if (!_subscribedSlots.Contains(slot))
                {
                    slot.OnSpellTapped += HandlePreviewSpellTapped;
                    _subscribedSlots.Add(slot);
                }

                if (slot.gameObject.activeSelf && slot.BoundSpell != null)
                {
                    slot.RefreshState(true, 0, int.MaxValue);
                }
            }
        }

        private void UnbindPreviewSlotListeners()
        {
            for (int i = 0; i < _subscribedSlots.Count; i++)
            {
                if (_subscribedSlots[i] != null)
                {
                    _subscribedSlots[i].OnSpellTapped -= HandlePreviewSpellTapped;
                }
            }
            _subscribedSlots.Clear();
        }

        private void HandlePreviewSpellTapped(SpellSO spell)
        {
            SelectPreviewSpell(spell);
        }

        private void HandleSetupSelectorChanged()
        {
            RefreshAllFromSetup(selectDefaultSpell: false);
        }

        private void HandleQuickPrevGuild()
        {
            if (setupUI != null)
            {
                setupUI.CycleGuild(-1);
                RefreshAllFromSetup(selectDefaultSpell: false);
            }
        }

        private void HandleQuickNextGuild()
        {
            if (setupUI != null)
            {
                setupUI.CycleGuild(1);
                RefreshAllFromSetup(selectDefaultSpell: false);
            }
        }

        private void HandleStartBattleClicked()
        {
            SetInspectorExpanded(false);
            if (setupUI != null)
            {
                setupUI.ConfirmAndStartBattle();
            }
        }

        private void HandleReturnToMainMenuClicked()
        {
            SetInspectorExpanded(false);
            var session = FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            if (session != null)
            {
                session.ReturnToMainMenu();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("AAOH_MainMenu", UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
        }

        private void HandleDismissSpellCard()
        {
            if (centerSpellCardRoot != null)
            {
                centerSpellCardRoot.SetActive(false);
            }
        }

        private void HandleCloseInspectorClicked()
        {
            SetInspectorExpanded(false);
        }
    }
}
