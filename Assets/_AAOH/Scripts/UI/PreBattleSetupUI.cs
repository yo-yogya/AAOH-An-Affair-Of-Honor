using System;
using System.Collections.Generic;
using System.Text;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Mobile Pre-Battle Setup screen for selecting Player/Opponent Guild, Combat Path,
    /// Arena Terrain, Combat Pacing Mode (Turn-Based / Real-Time), and previewing the Spell Loadout.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreBattleSetupUI : MonoBehaviour
    {
        [Header("Phase 1 Data Assets")]
        [SerializeField] private CombatConfigSO combatConfig = null;
        [SerializeField] private SpellDatabaseSO spellDatabase = null;
        [SerializeField] private CombatPathConfigSO pathConfig = null;
        [SerializeField] private List<GuildSO> guilds = new List<GuildSO>();
        [SerializeField] private List<TerrainSO> terrains = new List<TerrainSO>();

        [Header("Player Guild Picker")]
        [SerializeField] private Button previousGuildButton = null;
        [SerializeField] private Button nextGuildButton = null;
        [SerializeField] private Image guildIconImage = null;
        [SerializeField] private Image guildAccentImage = null;
        [SerializeField] private TMP_Text guildNameText = null;
        [SerializeField] private TMP_Text guildTraitText = null;

        [Header("Combat Path Selector (Aggressive / Balanced / Defensive)")]
        [SerializeField] private Button aggressivePathButton = null;
        [SerializeField] private Button balancedPathButton = null;
        [SerializeField] private Button defensivePathButton = null;
        [SerializeField] private TMP_Text pathDescriptionText = null;

        [Header("Terrain Selector")]
        [SerializeField] private Button previousTerrainButton = null;
        [SerializeField] private Button nextTerrainButton = null;
        [SerializeField] private Image terrainThumbnailImage = null;
        [SerializeField] private TMP_Text terrainNameText = null;
        [SerializeField] private TMP_Text terrainModifiersText = null;

        [Header("Opponent, Pacing Mode & Loadout Preview")]
        [SerializeField] private Button cycleOpponentButton = null;
        [SerializeField] private TMP_Text opponentSummaryText = null;
        [SerializeField] private Button pacingModeButton = null;
        [SerializeField] private TMP_Text pacingModeText = null;
        [SerializeField] private SpellBarController loadoutPreviewBar = null;
        [SerializeField] private Button startBattleButton = null;

        [Header("Transition Fade")]
        [SerializeField] private CanvasGroup canvasGroup = null;
        [Min(0f)] [SerializeField] private float fadeDurationSeconds = CanvasGroupFader.DefaultFadeDurationSeconds;

        private readonly List<SpellSO> _previewLoadoutBuffer = new List<SpellSO>(12);
        private readonly StringBuilder _terrainSb = new StringBuilder(128);
        private CanvasGroupFader _fader;
        private int _playerGuildIndex;
        private int _opponentGuildIndex = 1;
        private int _terrainIndex;
        private CombatPathType _selectedPlayerPath = CombatPathType.Balanced;
        private CombatPathType _selectedOpponentPath = CombatPathType.Balanced;
        private CombatPacingMode _selectedPacingMode = CombatPacingMode.TurnBased;
        private bool _hasInitializedPlayerBuild;
        private bool _hasInitializedDefaultTerrain;

        public CombatPacingMode SelectedPacingMode => _selectedPacingMode;
        public IReadOnlyList<GuildSO> Guilds => guilds;
        public IReadOnlyList<TerrainSO> Terrains => terrains;
        public CombatPathSO GetPath(CombatPathType type) => ResolvePath(type);
        public event Action<MatchSetup> OnMatchSetupConfirmed;
        public event Action OnSetupSelectionChanged;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }

            WireButton(previousGuildButton, () => CycleGuild(-1));
            WireButton(nextGuildButton, () => CycleGuild(1));
            WireButton(aggressivePathButton, () => SelectPath(CombatPathType.Aggressive));
            WireButton(balancedPathButton, () => SelectPath(CombatPathType.Balanced));
            WireButton(defensivePathButton, () => SelectPath(CombatPathType.Defensive));
            WireButton(previousTerrainButton, () => CycleTerrain(-1));
            WireButton(nextTerrainButton, () => CycleTerrain(1));
            WireButton(cycleOpponentButton, CycleOpponentGuild);
            WireButton(pacingModeButton, TogglePacingMode);
            WireButton(startBattleButton, ConfirmAndStartBattle);
            ApplyInitialDefaultsIfReady();
        }

        private void OnEnable()
        {
            ApplyInitialDefaultsIfReady();
            ClampIndices();
            RefreshAllDisplays();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            _fader.BeginFadeIn(gameObject, canvasGroup, fadeDurationSeconds, blocksRaycasts: true, interactable: true);
        }

        private void Update()
        {
            _fader.Tick(gameObject, canvasGroup, Time.unscaledDeltaTime);
        }

        public void Show()
        {
            ApplyInitialDefaultsIfReady();
            ClampIndices();
            RefreshAllDisplays();
            _fader.BeginFadeIn(gameObject, canvasGroup, fadeDurationSeconds, blocksRaycasts: true, interactable: true);
        }

        public void Hide()
        {
            _fader.HideImmediate(gameObject, canvasGroup);
        }

        public void HideAnimated()
        {
            _fader.BeginFadeOut(gameObject, canvasGroup, fadeDurationSeconds);
        }

        public void StepTransition(float deltaTime)
        {
            _fader.Tick(gameObject, canvasGroup, deltaTime);
        }

        private void OnDestroy()
        {
            UnwireAllButtons();
        }

        public void CycleGuild(int delta)
        {
            if (guilds == null || guilds.Count == 0) return;
            _hasInitializedPlayerBuild = true;
            _playerGuildIndex = WrapIndex(_playerGuildIndex + delta, guilds.Count);
            RefreshAllDisplays();
        }

        public void SelectPath(CombatPathType pathType)
        {
            _hasInitializedPlayerBuild = true;
            _selectedPlayerPath = pathType;
            RefreshPathDisplay();
            RefreshLoadoutPreview();
        }

        public TerrainSO PreviewTerrain(int delta) =>
            terrains == null || terrains.Count == 0 ? null : terrains[WrapIndex(_terrainIndex + delta, terrains.Count)];

        public void CycleTerrain(int delta)
        {
            if (terrains == null || terrains.Count == 0) return;
            _hasInitializedDefaultTerrain = true;
            _terrainIndex = WrapIndex(_terrainIndex + delta, terrains.Count);
            RefreshTerrainDisplay();
            OnSetupSelectionChanged?.Invoke();
        }

        public void ApplySavedCharacterBuild()
        {
            if (guilds != null && guilds.Count > 0)
            {
                string preferredGuildId = AAOHPlayerPreferences.GetSelectedGuildId();
                int foundGuild = FindGuildIndexById(guilds, preferredGuildId);
                if (foundGuild >= 0)
                {
                    _playerGuildIndex = foundGuild;
                }
                _hasInitializedPlayerBuild = true;
            }

            _selectedPlayerPath = AAOHPlayerPreferences.GetSelectedPath();
            ClampIndices();
            RefreshAllDisplays();
        }

        private void ApplyInitialDefaultsIfReady()
        {
            if (!_hasInitializedPlayerBuild && guilds != null && guilds.Count > 0)
            {
                ApplySavedCharacterBuild();
            }

            if (!_hasInitializedDefaultTerrain && terrains != null && terrains.Count > 0)
            {
                int foundTerrain = FindTerrainIndexById(terrains, AAOHPlayerPreferences.DefaultTerrainId);
                _terrainIndex = foundTerrain >= 0 ? foundTerrain : 0;
                _hasInitializedDefaultTerrain = true;
            }
        }

        private static int FindGuildIndexById(List<GuildSO> list, string guildId)
        {
            if (list == null || string.IsNullOrWhiteSpace(guildId))
            {
                return -1;
            }

            for (int i = 0; i < list.Count; i++)
            {
                GuildSO g = list[i];
                if (g != null && string.Equals(g.GuildId, guildId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static int FindTerrainIndexById(List<TerrainSO> list, string terrainId)
        {
            if (list == null || string.IsNullOrWhiteSpace(terrainId))
            {
                return -1;
            }

            for (int i = 0; i < list.Count; i++)
            {
                TerrainSO t = list[i];
                if (t != null && string.Equals(t.TerrainId, terrainId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        public void CycleOpponentGuild() => StepOpponent(1, true);

        public void StepOpponent(int delta, bool rotatePath = false)
        {
            if (guilds == null || guilds.Count == 0) return;
            _opponentGuildIndex = WrapIndex(_opponentGuildIndex + delta, guilds.Count);
            if (rotatePath) _selectedOpponentPath = (CombatPathType)(((int)_selectedOpponentPath + 1) % 3);
            RefreshOpponentDisplay();
            RefreshTerrainDisplay();
            OnSetupSelectionChanged?.Invoke();
        }

        public void TogglePacingMode()
        {
            _selectedPacingMode = _selectedPacingMode == CombatPacingMode.TurnBased
                ? CombatPacingMode.RealTime
                : CombatPacingMode.TurnBased;
            RefreshPacingModeDisplay();
        }

        public void SetPacingMode(CombatPacingMode mode)
        {
            _selectedPacingMode = mode;
            RefreshPacingModeDisplay();
        }

        public MatchSetup BuildMatchSetup()
        {
            ClampIndices();

            GuildSO pGuild = GetAt(guilds, _playerGuildIndex);
            GuildSO oGuild = GetAt(guilds, _opponentGuildIndex) ?? pGuild;
            TerrainSO activeTerrain = GetAt(terrains, _terrainIndex);
            CombatPathSO pPath = ResolvePath(_selectedPlayerPath);
            CombatPathSO oPath = ResolvePath(_selectedOpponentPath);

            if (combatConfig == null || pGuild == null || pPath == null || oGuild == null || oPath == null)
            {
                Debug.LogError("[AAOH SetupUI] Cannot start battle: assign CombatConfig, CombatPathConfig, and at least one GuildSO.");
                return null;
            }

            return new MatchSetup(
                combatConfig,
                activeTerrain,
                spellDatabase,
                pGuild,
                pPath,
                oGuild,
                oPath,
                startingCombatant: CombatantId.Player,
                pacingMode: _selectedPacingMode);
        }

        public void ConfirmAndStartBattle()
        {
            MatchSetup setup = BuildMatchSetup();
            if (setup != null)
            {
                OnMatchSetupConfirmed?.Invoke(setup);
            }
        }

        private void RefreshAllDisplays()
        {
            RefreshGuildDisplay();
            RefreshPathDisplay();
            RefreshTerrainDisplay();
            RefreshOpponentDisplay();
            RefreshPacingModeDisplay();
            RefreshLoadoutPreview();
            OnSetupSelectionChanged?.Invoke();
        }

        private void RefreshGuildDisplay()
        {
            GuildSO guild = GetAt(guilds, _playerGuildIndex);
            if (guild == null) return;

            if (guildNameText != null)
            {
                guildNameText.text = guild.GuildName;
            }

            if (guildTraitText != null)
            {
                guildTraitText.text = $"{guild.PassiveTraitName}: {guild.PassiveTraitDescription}";
            }

            if (guildAccentImage != null)
            {
                guildAccentImage.color = guild.ThemeColor;
            }

            if (guildIconImage != null)
            {
                guildIconImage.sprite = guild.Icon;
                guildIconImage.preserveAspect = true;
                guildIconImage.color = guild.Icon != null ? Color.white : guild.ThemeColor;
                guildIconImage.enabled = guild.Icon != null;
            }
        }

        private void RefreshPathDisplay()
        {
            CombatPathSO path = ResolvePath(_selectedPlayerPath);
            if (path != null && pathDescriptionText != null)
            {
                pathDescriptionText.text = $"{path.DisplayName}: {path.Description}";
            }

            UpdatePathButtonHighlight(aggressivePathButton, _selectedPlayerPath == CombatPathType.Aggressive);
            UpdatePathButtonHighlight(balancedPathButton, _selectedPlayerPath == CombatPathType.Balanced);
            UpdatePathButtonHighlight(defensivePathButton, _selectedPlayerPath == CombatPathType.Defensive);
        }

        public static int EvaluateGuildTerrainSynergyPercent(GuildSO guild, TerrainSO terrain)
        {
            if (guild == null || terrain == null) return 0;
            if (terrain.IsGuildBoosted(guild.GuildType))
            {
                return Mathf.RoundToInt((terrain.BoostedGuildDamageMultiplier - 1f) * 100f);
            }
            if (terrain.IsGuildWeakened(guild.GuildType))
            {
                return Mathf.RoundToInt((terrain.WeakenedGuildDamageMultiplier - 1f) * 100f);
            }
            return 0;
        }

        public static string FormatSynergyRichBadge(GuildSO guild, TerrainSO terrain, string ownerPrefix = null)
        {
            int pct = EvaluateGuildTerrainSynergyPercent(guild, terrain);
            string label = string.IsNullOrEmpty(ownerPrefix) ? string.Empty : ownerPrefix + " ";
            if (pct > 0)
            {
                return $"<color=#3EEB8A><b>{label}BOOSTED +{pct}%</b></color>";
            }
            if (pct < 0)
            {
                return $"<color=#FF6259><b>{label}WEAKENED {pct}%</b></color>";
            }
            return $"<color=#C8D4E6>{label}NEUTRAL</color>";
        }

        private void RefreshTerrainDisplay()
        {
            TerrainSO t = GetAt(terrains, _terrainIndex);
            if (t == null)
            {
                if (terrainNameText != null) terrainNameText.text = "Neutral Arena";
                if (terrainModifiersText != null) terrainModifiersText.text = "No elemental terrain modifiers.";
                if (terrainThumbnailImage != null) terrainThumbnailImage.enabled = false;
                return;
            }

            if (terrainNameText != null)
            {
                terrainNameText.text = t.DisplayName;
            }

            if (terrainModifiersText != null)
            {
                GuildSO pGuild = GetAt(guilds, _playerGuildIndex);
                GuildSO oGuild = GetAt(guilds, _opponentGuildIndex) ?? pGuild;

                _terrainSb.Clear();
                _terrainSb.Append(FormatSynergyRichBadge(pGuild, t, "YOU"))
                          .Append(" | ")
                          .Append(FormatSynergyRichBadge(oGuild, t, "FOE"))
                          .Append('\n');

                if (t.BoostedGuilds != null && t.BoostedGuilds.Count > 0)
                {
                    _terrainSb.Append("+20%: ");
                    for (int i = 0; i < t.BoostedGuilds.Count; i++)
                    {
                        if (i > 0) _terrainSb.Append(", ");
                        _terrainSb.Append(t.BoostedGuilds[i]);
                    }
                }
                else
                {
                    _terrainSb.Append("Neutral Guilds");
                }

                if (t.WeakenedGuilds != null && t.WeakenedGuilds.Count > 0)
                {
                    _terrainSb.Append(" | -15%: ");
                    for (int i = 0; i < t.WeakenedGuilds.Count; i++)
                    {
                        if (i > 0) _terrainSb.Append(", ");
                        _terrainSb.Append(t.WeakenedGuilds[i]);
                    }
                }

                if (!string.IsNullOrWhiteSpace(t.Description))
                {
                    _terrainSb.Append(" • ").Append(t.Description);
                }

                terrainModifiersText.text = _terrainSb.ToString();
            }

            if (terrainThumbnailImage != null)
            {
                terrainThumbnailImage.enabled = true;
                terrainThumbnailImage.sprite = t.Thumbnail;
                terrainThumbnailImage.preserveAspect = true;
                terrainThumbnailImage.color = t.Thumbnail != null ? Color.white : t.AmbientColor;
            }
        }

        private void RefreshOpponentDisplay()
        {
            GuildSO oGuild = GetAt(guilds, _opponentGuildIndex) ?? GetAt(guilds, _playerGuildIndex);
            CombatPathSO oPath = ResolvePath(_selectedOpponentPath);

            if (opponentSummaryText != null && oGuild != null)
            {
                string pathLabel = oPath != null ? oPath.DisplayName : _selectedOpponentPath.ToString();
                opponentSummaryText.text = $"Opponent: {oGuild.GuildName} ({pathLabel})";
            }

            if (Application.isPlaying && oGuild != null && gameObject.activeInHierarchy)
            {
                GuildColorThemes.SetCurrentOpponentGuild(oGuild);
            }
        }

        private void RefreshPacingModeDisplay()
        {
            if (pacingModeText != null)
            {
                pacingModeText.text = _selectedPacingMode == CombatPacingMode.RealTime
                    ? "Mode: Real-Time (+12 EN/s)"
                    : "Mode: Turn-Based (+25 EN/t)";
            }

            if (pacingModeButton != null && pacingModeButton.targetGraphic is Image img)
            {
                img.color = _selectedPacingMode == CombatPacingMode.RealTime
                    ? new Color(1.0f, 0.86f, 0.62f, 1f)
                    : Color.white;
            }
        }

        private void RefreshLoadoutPreview()
        {
            if (loadoutPreviewBar == null)
            {
                return;
            }

            GuildSO guild = GetAt(guilds, _playerGuildIndex);
            _previewLoadoutBuffer.Clear();
            if (guild != null)
            {
                for (int i = 0; i < guild.StartingSpells.Count; i++)
                {
                    if (guild.StartingSpells[i] != null)
                    {
                        _previewLoadoutBuffer.Add(guild.StartingSpells[i]);
                    }
                }

                if (guild.FallbackSpell != null && !_previewLoadoutBuffer.Contains(guild.FallbackSpell))
                {
                    _previewLoadoutBuffer.Add(guild.FallbackSpell);
                }
            }

            loadoutPreviewBar.Initialize(_previewLoadoutBuffer, null);
            for (int i = 0; i < loadoutPreviewBar.Slots.Count; i++)
            {
                SpellButtonUI slot = loadoutPreviewBar.Slots[i];
                SpellSO spell = slot.BoundSpell;
                if (spell != null)
                {
                    int effCost = ComputePreviewEnergyCost(guild, spell);
                    int effCd = ComputePreviewCooldown(guild, spell);
                    slot.RefreshState(
                        canCast: true,
                        remainingCooldownTurns: 0,
                        remainingCooldownSeconds: 0f,
                        effectiveEnergyCost: effCost,
                        effectiveMaxCooldownTurns: effCd,
                        effectiveMaxCooldownSeconds: effCd * 1.5f,
                        currentActorEnergy: int.MaxValue,
                        pacingMode: _selectedPacingMode);
                }
            }
        }

        private static int ComputePreviewEnergyCost(GuildSO guild, SpellSO spell)
        {
            int cost = Math.Max(0, spell.EnergyCost);
            if (guild != null && cost > 0 && guild.UtilityEnergyCostReduction > 0 && spell.IsUtilityOrDebuffForCostPerk)
            {
                cost = Math.Max(0, cost - guild.UtilityEnergyCostReduction);
            }
            return cost;
        }

        private static int ComputePreviewCooldown(GuildSO guild, SpellSO spell)
        {
            int cd = Math.Max(0, spell.CooldownTurns);
            if (guild != null && cd > 0 && guild.ElectricCooldownReduction > 0 && spell.HasElement(CombatElement.Electric))
            {
                cd = Math.Max(1, cd - guild.ElectricCooldownReduction);
            }
            return cd;
        }

        private CombatPathSO ResolvePath(CombatPathType type)
        {
            return pathConfig != null ? pathConfig.GetPath(type) : null;
        }

        private void ClampIndices()
        {
            if (guilds != null && guilds.Count > 0)
            {
                _playerGuildIndex = WrapIndex(_playerGuildIndex, guilds.Count);
                _opponentGuildIndex = WrapIndex(_opponentGuildIndex, guilds.Count);
            }

            if (terrains != null && terrains.Count > 0)
            {
                _terrainIndex = WrapIndex(_terrainIndex, terrains.Count);
            }
        }

        private static void UpdatePathButtonHighlight(Button button, bool selected)
        {
            if (button == null) return;
            var img = button.targetGraphic as Image;
            if (img != null)
            {
                img.color = selected
                    ? new Color(1.0f, 0.94f, 0.72f, 1f)
                    : new Color(0.56f, 0.61f, 0.70f, 0.96f);
            }
        }

        private static int WrapIndex(int index, int count)
        {
            if (count <= 0) return 0;
            int r = index % count;
            return r < 0 ? r + count : r;
        }

        private static T GetAt<T>(List<T> list, int index) where T : class
        {
            if (list == null || index < 0 || index >= list.Count) return null;
            return list[index];
        }

        private static void WireButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private void UnwireAllButtons()
        {
            previousGuildButton?.onClick.RemoveAllListeners();
            nextGuildButton?.onClick.RemoveAllListeners();
            aggressivePathButton?.onClick.RemoveAllListeners();
            balancedPathButton?.onClick.RemoveAllListeners();
            defensivePathButton?.onClick.RemoveAllListeners();
            previousTerrainButton?.onClick.RemoveAllListeners();
            nextTerrainButton?.onClick.RemoveAllListeners();
            cycleOpponentButton?.onClick.RemoveAllListeners();
            pacingModeButton?.onClick.RemoveAllListeners();
            startBattleButton?.onClick.RemoveAllListeners();
        }
    }
}
