using System;
using System.Collections.Generic;
using System.Text;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Controller for AAOH_MainMenu.unity:
    /// - Drives the 4 core actions (Singleplayer vs CPU, Multiplayer Online/LAN, Character Build, Options)
    /// - Persists Character Build (Guild + Combat Path; Aqua + Balanced default) via AAOHPlayerPreferences
    /// - Persists & live-applies Music, SFX/UI, Ambience volumes and Reduce Flashing via AAOHPlayerPreferences
    /// - Plays legendary Main Menu theme + courtyard ambiance + chime UI SFX routed through AAOH_AudioMixer
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHMainMenuController : MonoBehaviour
    {
        public const string BattleSceneName = "AAOH_Battle";

        [Header("Phase 1 Data Assets")]
        [SerializeField] private CombatConfigSO combatConfig = null;
        [SerializeField] private SpellDatabaseSO spellDatabase = null;
        [SerializeField] private CombatPathConfigSO pathConfig = null;
        [SerializeField] private List<GuildSO> guilds = new List<GuildSO>();

        [Header("Scene & Ambient Motion")]
        [SerializeField] private Camera menuCamera = null;
        [SerializeField] private SpriteRenderer heroWizardRenderer = null;
        [SerializeField] private AAOHMainMenuHeroVfx heroVfxRig = null;
        [SerializeField] private Light heroAccentLight = null;
        [SerializeField] private Vector3 baseCameraPosition = new Vector3(0f, 1.65f, -6.80f);
        [SerializeField] private Vector3 baseCameraEuler = new Vector3(-8.5f, 0f, 0f);
        [SerializeField] private float cameraDriftAmplitudeX = 0.14f;
        [SerializeField] private float cameraDriftAmplitudeY = 0.05f;
        [SerializeField] private float cameraDriftSpeed = 0.38f;

        [Header("Audio Sources & Clips")]
        [SerializeField] private AudioMixerGroup musicMixerGroup = null;
        [SerializeField] private AudioMixerGroup ambientMixerGroup = null;
        [SerializeField] private AudioMixerGroup sfxMixerGroup = null;
        [SerializeField] private AudioClip mainMenuMusicClip = null;
        [SerializeField] private AudioClip courtyardAmbientClip = null;
        [SerializeField] private AudioClip confirmSfxClip = null;
        [SerializeField] private AudioClip selectSfxClip = null;
        [Range(0f, 1f)] [SerializeField] private float baseMusicVolume = 0.56f;
        [Range(0f, 1f)] [SerializeField] private float baseAmbientVolume = 0.16f;
        [Range(0f, 1f)] [SerializeField] private float baseSfxVolume = 0.85f;

        [Header("Home Dock & Top Build Pill")]
        [SerializeField] private UnityEngine.UI.Button singleplayerButton = null;
        [SerializeField] private UnityEngine.UI.Button multiplayerButton = null;
        [SerializeField] private UnityEngine.UI.Button characterBuildButton = null;
        [SerializeField] private UnityEngine.UI.Button optionsButton = null;
        [SerializeField] private UnityEngine.UI.Button topBuildPillButton = null;
        [SerializeField] private UnityEngine.UI.Image homeBuildGuildIcon = null;
        [SerializeField] private UnityEngine.UI.Image dockBuildGuildIcon = null;
        [SerializeField] private TMP_Text homeBuildSummaryText = null;
        [SerializeField] private TMP_Text dockBuildSubtitleText = null;

        [Header("Character Build Modal")]
        [SerializeField] private GameObject characterBuildModalRoot = null;
        [SerializeField] private UnityEngine.UI.Button buildBackdropButton = null;
        [SerializeField] private UnityEngine.UI.Button closeBuildButton = null;
        [SerializeField] private UnityEngine.UI.Button prevGuildButton = null;
        [SerializeField] private UnityEngine.UI.Button nextGuildButton = null;
        [SerializeField] private UnityEngine.UI.Button[] guildQuickButtons = Array.Empty<UnityEngine.UI.Button>();
        [SerializeField] private UnityEngine.UI.Image buildWizardPreviewImage = null;
        [SerializeField] private UnityEngine.UI.Image buildGuildCrestImage = null;
        [SerializeField] private UnityEngine.UI.Image buildAccentBarImage = null;
        [SerializeField] private TMP_Text buildGuildNameText = null;
        [SerializeField] private TMP_Text buildGuildTraitText = null;
        [SerializeField] private UnityEngine.UI.Button aggressivePathButton = null;
        [SerializeField] private UnityEngine.UI.Button balancedPathButton = null;
        [SerializeField] private UnityEngine.UI.Button defensivePathButton = null;
        [SerializeField] private TMP_Text buildPathDescriptionText = null;
        [SerializeField] private TMP_Text buildStatsSummaryText = null;
        [SerializeField] private SpellBarController buildSpellPreviewBar = null;
        [SerializeField] private UnityEngine.UI.Button saveBuildButton = null;
        [SerializeField] private UnityEngine.UI.Button resetBuildButton = null;

        [Header("Options Modal")]
        [SerializeField] private GameObject optionsModalRoot = null;
        [SerializeField] private UnityEngine.UI.Button optionsBackdropButton = null;
        [SerializeField] private UnityEngine.UI.Button closeOptionsButton = null;
        [SerializeField] private UnityEngine.UI.Button optionsDoneButton = null;
        [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider = null;
        [SerializeField] private TMP_Text musicVolumeValueText = null;
        [SerializeField] private UnityEngine.UI.Button musicMuteButton = null;
        [SerializeField] private TMP_Text musicMuteButtonText = null;
        [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider = null;
        [SerializeField] private TMP_Text sfxVolumeValueText = null;
        [SerializeField] private UnityEngine.UI.Button sfxMuteButton = null;
        [SerializeField] private TMP_Text sfxMuteButtonText = null;
        [SerializeField] private UnityEngine.UI.Slider ambientVolumeSlider = null;
        [SerializeField] private TMP_Text ambientVolumeValueText = null;
        [SerializeField] private UnityEngine.UI.Button ambientMuteButton = null;
        [SerializeField] private TMP_Text ambientMuteButtonText = null;
        [SerializeField] private UnityEngine.UI.Button reduceFlashingButton = null;
        [SerializeField] private TMP_Text reduceFlashingValueText = null;
        [SerializeField] private UnityEngine.UI.Button resetOptionsButton = null;

        private const string HeroWizard3DRootName = "HeroWizard3DRoot";
        private readonly List<SpellSO> _buildSpellBuffer = new List<SpellSO>(12);
        private readonly StringBuilder _sb = new StringBuilder(128);
        private readonly Dictionary<GuildType, Sprite> _wizardSprites = new Dictionary<GuildType, Sprite>(8);
        private readonly Dictionary<string, GameObject> _instantiatedHero3DWizards =
            new Dictionary<string, GameObject>(5, StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, GameObject> CachedHeroWizard3DPrefabs =
            new Dictionary<string, GameObject>(5, StringComparer.OrdinalIgnoreCase);
        private Transform _heroWizard3DRoot;

        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AAOHMenuSfxController _menuSfx;
        private int _editingGuildIndex;
        private CombatPathType _editingPath = CombatPathType.Balanced;
        private bool _updatingOptionsUi;
        private float _lastPreviewSfxTime = -10f;
        private bool _isTransitioningScene;

        public AudioSource MusicSource => AAOHMainMenuMusicPlayer.Instance != null
            ? AAOHMainMenuMusicPlayer.Instance.MusicSource
            : _musicSource;
        public AudioSource AmbientSource => _ambientSource;
        public AudioSource SfxSource => _sfxSource;
        public bool IsCharacterBuildOpen => characterBuildModalRoot != null && characterBuildModalRoot.activeSelf;
        public bool IsOptionsOpen => optionsModalRoot != null && optionsModalRoot.activeSelf;
        public int EditingGuildIndex => _editingGuildIndex;
        public CombatPathType EditingPath => _editingPath;

        private void Awake()
        {
            _menuSfx = GetComponent<AAOHMenuSfxController>();
            EnsureAudioChannels();
            LoadDraftBuildFromPreferences();
            BindListeners();
            SetCharacterBuildOpen(false, playSound: false);
            SetOptionsOpen(false, playSound: false);
        }

        private void Start()
        {
            if (_menuSfx == null) _menuSfx = GetComponent<AAOHMenuSfxController>();
            _menuSfx?.BindAllActiveAndInactiveCanvasButtons();
            StartMenuAudio();
            RefreshHomeBuildBadge();
            RefreshCharacterBuildView();
            RefreshOptionsView();
        }

        private void OnEnable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged += HandlePreferencesChanged;
            RefreshHomeBuildBadge();
            RefreshOptionsView();
        }

        private void OnDisable()
        {
            AAOHPlayerPreferences.OnPreferencesChanged -= HandlePreferencesChanged;
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void Update()
        {
            if (menuCamera != null && Application.isPlaying)
            {
                float t = Time.time * cameraDriftSpeed;
                float dx = Mathf.Sin(t) * cameraDriftAmplitudeX;
                float dy = Mathf.Sin(t * 0.72f + 0.8f) * cameraDriftAmplitudeY;
                menuCamera.transform.localPosition = baseCameraPosition + new Vector3(dx, dy, 0f);
                menuCamera.transform.localRotation = Quaternion.Euler(
                    baseCameraEuler.x + Mathf.Sin(t * 0.55f) * 0.45f,
                    baseCameraEuler.y - dx * 2.4f,
                    baseCameraEuler.z);
            }
        }

        public void OpenSingleplayer()
        {
            if (_isTransitioningScene) return;
            _isTransitioningScene = true;
            AAOHSceneLaunchArgs.IsSingleplayerSession = true;
            AAOHSceneLaunchArgs.OpenMultiplayerLobbyOnBattleLoad = false;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
        }

        public void OpenMultiplayer()
        {
            if (_isTransitioningScene) return;
            _isTransitioningScene = true;
            AAOHSceneLaunchArgs.IsSingleplayerSession = false;
            AAOHSceneLaunchArgs.OpenMultiplayerLobbyOnBattleLoad = true;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
        }

        public void SetCharacterBuildOpen(bool open, bool playSound = true)
        {
            if (open)
            {
                if (optionsModalRoot != null) optionsModalRoot.SetActive(false);
                LoadDraftBuildFromPreferences();
                RefreshCharacterBuildView();
            }
            else
            {
                RefreshHeroStandIn(FindGuildById(AAOHPlayerPreferences.GetSelectedGuildId()));
            }

            if (characterBuildModalRoot != null)
            {
                characterBuildModalRoot.SetActive(open);
            }
        }

        public void SetOptionsOpen(bool open, bool playSound = true)
        {
            if (open)
            {
                if (characterBuildModalRoot != null) characterBuildModalRoot.SetActive(false);
                RefreshOptionsView();
            }

            if (optionsModalRoot != null)
            {
                optionsModalRoot.SetActive(open);
            }
        }

        public void CycleBuildGuild(int delta)
        {
            if (guilds == null || guilds.Count == 0) return;
            int count = guilds.Count;
            _editingGuildIndex = ((_editingGuildIndex + delta) % count + count) % count;
            RefreshCharacterBuildView();
        }

        public void SelectBuildGuildIndex(int index)
        {
            if (guilds == null || guilds.Count == 0) return;
            _editingGuildIndex = Mathf.Clamp(index, 0, guilds.Count - 1);
            RefreshCharacterBuildView();
        }

        public void SelectBuildPath(CombatPathType path)
        {
            _editingPath = path;
            RefreshCharacterBuildView();
        }

        public void SaveAndApplyCharacterBuild()
        {
            GuildSO g = GetSelectedDraftGuild();
            string guildId = g != null && !string.IsNullOrWhiteSpace(g.GuildId)
                ? g.GuildId
                : AAOHPlayerPreferences.DefaultGuildId;
            AAOHPlayerPreferences.SetCharacterBuild(guildId, _editingPath);
            RefreshHomeBuildBadge();
            SetCharacterBuildOpen(false, playSound: false);
        }

        public void ResetCharacterBuildToDefault()
        {
            AAOHPlayerPreferences.ResetCharacterBuild();
            LoadDraftBuildFromPreferences();
            RefreshCharacterBuildView();
            RefreshHomeBuildBadge();
        }

        public void RefreshHomeBuildBadge()
        {
            string guildId = AAOHPlayerPreferences.GetSelectedGuildId();
            CombatPathType pathType = AAOHPlayerPreferences.GetSelectedPath();
            GuildSO g = FindGuildById(guildId) ?? (guilds != null && guilds.Count > 0 ? guilds[0] : null);
            CombatPathSO p = pathConfig != null ? pathConfig.GetPath(pathType) : null;

            string gName = g != null ? g.GuildName : "Aqua";
            string pName = p != null ? p.DisplayName : pathType.ToString();
            bool isCustom = AAOHPlayerPreferences.HasCustomCharacterBuild;

            if (homeBuildGuildIcon != null)
            {
                homeBuildGuildIcon.sprite = g != null ? g.Icon : null;
                homeBuildGuildIcon.enabled = homeBuildGuildIcon.sprite != null;
            }

            if (dockBuildGuildIcon != null && g != null && g.Icon != null)
            {
                dockBuildGuildIcon.sprite = g.Icon;
                dockBuildGuildIcon.enabled = true;
            }

            RefreshHeroStandIn(g);

            if (homeBuildSummaryText != null)
            {
                homeBuildSummaryText.text = isCustom
                    ? $"YOUR BUILD  •  {gName} ({pName})"
                    : $"DEFAULT BUILD  •  {gName} ({pName})";
            }

            if (dockBuildSubtitleText != null)
            {
                dockBuildSubtitleText.text = $"{gName} • {pName}";
            }
        }

        private void LoadDraftBuildFromPreferences()
        {
            string savedGuildId = AAOHPlayerPreferences.GetSelectedGuildId();
            _editingGuildIndex = 0;
            if (guilds != null && guilds.Count > 0)
            {
                for (int i = 0; i < guilds.Count; i++)
                {
                    if (guilds[i] != null && string.Equals(guilds[i].GuildId, savedGuildId, StringComparison.OrdinalIgnoreCase))
                    {
                        _editingGuildIndex = i;
                        break;
                    }
                }
            }

            _editingPath = AAOHPlayerPreferences.GetSelectedPath();
        }

        private void RefreshCharacterBuildView()
        {
            GuildSO g = GetSelectedDraftGuild();
            CombatPathSO p = pathConfig != null ? pathConfig.GetPath(_editingPath) : null;

            if (g != null)
            {
                if (buildGuildCrestImage != null)
                {
                    buildGuildCrestImage.sprite = g.Icon;
                    buildGuildCrestImage.enabled = g.Icon != null;
                }

                if (buildAccentBarImage != null)
                {
                    buildAccentBarImage.color = g.ThemeColor;
                }

                if (buildGuildNameText != null)
                {
                    buildGuildNameText.text = g.GuildName;
                }

                if (buildGuildTraitText != null)
                {
                    buildGuildTraitText.text = $"{g.PassiveTraitName}: {g.PassiveTraitDescription}";
                }

                if (buildWizardPreviewImage != null)
                {
                    Sprite wiz = ResolveWizardSprite(g.GuildType);
                    buildWizardPreviewImage.sprite = wiz;
                    buildWizardPreviewImage.enabled = wiz != null;
                }

                RefreshHeroStandIn(g);

                if (buildSpellPreviewBar != null)
                {
                    _buildSpellBuffer.Clear();
                    if (g.StartingSpells != null)
                    {
                        for (int i = 0; i < g.StartingSpells.Count; i++)
                        {
                            if (g.StartingSpells[i] != null && !_buildSpellBuffer.Contains(g.StartingSpells[i]))
                            {
                                _buildSpellBuffer.Add(g.StartingSpells[i]);
                            }
                        }
                    }
                    if (g.FallbackSpell != null && !_buildSpellBuffer.Contains(g.FallbackSpell))
                    {
                        _buildSpellBuffer.Add(g.FallbackSpell);
                    }

                    buildSpellPreviewBar.Initialize(_buildSpellBuffer, null);
                    IReadOnlyList<SpellButtonUI> slots = buildSpellPreviewBar.Slots;
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i] != null && slots[i].gameObject.activeSelf && slots[i].BoundSpell != null)
                        {
                            slots[i].RefreshState(true, 0, int.MaxValue);
                        }
                    }
                }
            }

            if (guildQuickButtons != null)
            {
                for (int i = 0; i < guildQuickButtons.Length; i++)
                {
                    UnityEngine.UI.Button qb = guildQuickButtons[i];
                    if (qb == null) continue;
                    bool sel = i == _editingGuildIndex;
                    if (qb.targetGraphic is UnityEngine.UI.Image img)
                    {
                        img.color = sel
                            ? new Color(1.0f, 0.94f, 0.70f, 1f)
                            : new Color(0.56f, 0.61f, 0.70f, 0.96f);
                    }
                    if (guilds != null && i < guilds.Count && guilds[i] != null)
                    {
                        Transform iconTr = qb.transform.Find("Icon");
                        if (iconTr != null && iconTr.TryGetComponent(out UnityEngine.UI.Image iconImg))
                        {
                            iconImg.sprite = guilds[i].Icon;
                            iconImg.enabled = guilds[i].Icon != null;
                        }
                    }
                }
            }

            UpdatePathPill(aggressivePathButton, _editingPath == CombatPathType.Aggressive);
            UpdatePathPill(balancedPathButton, _editingPath == CombatPathType.Balanced);
            UpdatePathPill(defensivePathButton, _editingPath == CombatPathType.Defensive);

            if (buildPathDescriptionText != null)
            {
                buildPathDescriptionText.text = p != null ? p.Description : _editingPath.ToString();
            }

            if (buildStatsSummaryText != null)
            {
                int baseHp = combatConfig != null ? combatConfig.BaseMaxHealth : 1000;
                int baseAtk = combatConfig != null ? combatConfig.BaseAttackPower : 100;
                int baseDef = combatConfig != null ? combatConfig.BaseDefense : 50;
                int baseSpd = combatConfig != null ? combatConfig.BaseSpeed : 100;
                int baseRegen = combatConfig != null ? combatConfig.EnergyRegenPerTurn : 25;
                float baseCrit = combatConfig != null ? combatConfig.BaseCritChance : 0.10f;

                int hp = p != null ? Mathf.Max(1, Mathf.RoundToInt(baseHp * (1f + p.MaxHealthPercentModifier)) + p.MaxHealthModifier) : baseHp;
                int atk = p != null ? Mathf.Max(1, Mathf.RoundToInt(baseAtk * (1f + p.AttackPowerPercentModifier))) : baseAtk;
                int def = p != null ? Mathf.Max(0, Mathf.RoundToInt(baseDef * (1f + p.DefensePercentModifier))) : baseDef;
                int spd = baseSpd + (g != null ? Mathf.RoundToInt(baseSpd * g.SpeedPercentBonus) : 0);
                int regen = baseRegen + (p != null ? p.EnergyRegenModifier : 0);
                float crit = baseCrit + (p != null ? p.CritChanceBonus : 0f) + (g != null ? g.CriticalChanceBonus : 0f);

                _sb.Clear();
                _sb.Append("HP ").Append(hp)
                   .Append("  •  ATK ").Append(atk)
                   .Append("  •  DEF ").Append(def)
                   .Append("  •  SPD ").Append(spd)
                   .Append("  •  CRIT ").Append(Mathf.RoundToInt(crit * 100f)).Append('%')
                   .Append("  •  EN +").Append(regen).Append("/t");
                buildStatsSummaryText.text = _sb.ToString();
            }
        }

        private void RefreshOptionsView()
        {
            _updatingOptionsUi = true;
            try
            {
                float mv = AAOHPlayerPreferences.MusicVolume;
                float sv = AAOHPlayerPreferences.SfxVolume;
                float av = AAOHPlayerPreferences.AmbientVolume;
                bool mm = AAOHPlayerPreferences.MusicMuted;
                bool sm = AAOHPlayerPreferences.SfxMuted;
                bool am = AAOHPlayerPreferences.AmbientMuted;

                if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(mv);
                if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(sv);
                if (ambientVolumeSlider != null) ambientVolumeSlider.SetValueWithoutNotify(av);

                if (musicVolumeValueText != null) musicVolumeValueText.text = mm ? "MUTED" : $"{Mathf.RoundToInt(mv * 100f)}%";
                if (sfxVolumeValueText != null) sfxVolumeValueText.text = sm ? "MUTED" : $"{Mathf.RoundToInt(sv * 100f)}%";
                if (ambientVolumeValueText != null) ambientVolumeValueText.text = am ? "MUTED" : $"{Mathf.RoundToInt(av * 100f)}%";

                if (musicMuteButtonText != null) musicMuteButtonText.text = mm ? "MUTED" : "MUTE";
                if (sfxMuteButtonText != null) sfxMuteButtonText.text = sm ? "MUTED" : "MUTE";
                if (ambientMuteButtonText != null) ambientMuteButtonText.text = am ? "MUTED" : "MUTE";

                UpdateMuteButtonVisual(musicMuteButton, mm);
                UpdateMuteButtonVisual(sfxMuteButton, sm);
                UpdateMuteButtonVisual(ambientMuteButton, am);

                if (reduceFlashingValueText != null)
                {
                    ReduceFlashingMode mode = (ReduceFlashingMode)Mathf.Clamp(AAOHPlayerPreferences.ReduceFlashingModeInt, 0, 2);
                    reduceFlashingValueText.text = $"REDUCE FLASHING: {mode.ToString().ToUpperInvariant()}";
                }
            }
            finally
            {
                _updatingOptionsUi = false;
            }
        }

        private void HandlePreferencesChanged()
        {
            ApplyAudioVolumesLive();
            RefreshOptionsView();
            RefreshHomeBuildBadge();
        }

        private void EnsureAudioChannels()
        {
            if (_ambientSource == null)
            {
                _ambientSource = gameObject.AddComponent<AudioSource>();
                _ambientSource.playOnAwake = false;
                _ambientSource.loop = true;
                _ambientSource.spatialBlend = 0f;
            }
            _ambientSource.outputAudioMixerGroup = ambientMixerGroup;

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
                _sfxSource.spatialBlend = 0f;
            }
            _sfxSource.outputAudioMixerGroup = sfxMixerGroup;

            ApplyAudioVolumesLive();
        }

        private void StartMenuAudio()
        {
            EnsureAudioChannels();
            ApplyAudioVolumesLive();

            if (Application.isPlaying && mainMenuMusicClip != null)
            {
                AAOHMainMenuMusicPlayer.EnsurePlaying(mainMenuMusicClip, musicMixerGroup, baseMusicVolume);
            }

            if (_ambientSource != null && courtyardAmbientClip != null && !_ambientSource.isPlaying)
            {
                _ambientSource.clip = courtyardAmbientClip;
                _ambientSource.Play();
            }
        }

        private void ApplyAudioVolumesLive()
        {
            float targetMusicVol = AAOHPlayerPreferences.MusicMuted
                ? 0f
                : baseMusicVolume * AAOHPlayerPreferences.MusicVolume;

            if (_musicSource != null)
            {
                _musicSource.volume = targetMusicVol;
            }
            if (AAOHMainMenuMusicPlayer.Instance != null && AAOHMainMenuMusicPlayer.Instance.MusicSource != null)
            {
                AAOHMainMenuMusicPlayer.Instance.MusicSource.volume = targetMusicVol;
            }

            if (_ambientSource != null)
            {
                _ambientSource.volume = AAOHPlayerPreferences.AmbientMuted
                    ? 0f
                    : baseAmbientVolume * AAOHPlayerPreferences.AmbientVolume;
            }

            if (_sfxSource != null)
            {
                _sfxSource.volume = AAOHPlayerPreferences.SfxMuted
                    ? 0f
                    : baseSfxVolume * AAOHPlayerPreferences.SfxVolume;
            }
        }

        public void PlayConfirmSfx()
        {
            if (_menuSfx != null) { _menuSfx.Play(MenuSfxKind.Confirm); return; }
            PlayUiClip(confirmSfxClip, 1.0f);
        }

        public void PlaySelectSfx()
        {
            if (_menuSfx != null) { _menuSfx.Play(MenuSfxKind.Select); return; }
            PlayUiClip(selectSfxClip, 0.85f);
        }

        private void RefreshHeroStandIn(GuildSO g)
        {
            if (g == null) return;
            if (heroWizardRenderer != null)
            {
                Sprite wiz = ResolveWizardSprite(g.GuildType);
                if (wiz != null)
                {
                    heroWizardRenderer.sprite = wiz;
                }

                EnsureHero3DWizardVisual(g.GuildType);
            }
            if (heroVfxRig != null)
            {
                heroVfxRig.ApplyGuildVfx(g.GuildType);
            }
            if (heroAccentLight != null)
            {
                heroAccentLight.color = Color.Lerp(g.ThemeColor, new Color(1f, 0.88f, 0.68f, 1f), 0.35f);
            }
        }

        private void EnsureHero3DWizardVisual(GuildType type)
        {
            if (heroWizardRenderer == null) return;

            if (_heroWizard3DRoot == null)
            {
                Transform existing = heroWizardRenderer.transform.Find(HeroWizard3DRootName);
                if (existing == null)
                {
                    var rootGo = new GameObject(HeroWizard3DRootName);
                    existing = rootGo.transform;
                    existing.SetParent(heroWizardRenderer.transform, false);
                }

                _heroWizard3DRoot = existing;
            }

            _heroWizard3DRoot.localPosition = Vector3.zero;
            _heroWizard3DRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _heroWizard3DRoot.localScale = Vector3.one;

            string slug = GetGuildWizardSlug(type);
            GameObject prefab = ResolveHeroWizard3DPrefab(slug);
            if (prefab == null)
            {
                _heroWizard3DRoot.gameObject.SetActive(false);
                heroWizardRenderer.forceRenderingOff = false;
                return;
            }

            string targetName = $"Wizard_{slug}";
            if (!_instantiatedHero3DWizards.TryGetValue(slug, out GameObject instance) || instance == null)
            {
                Transform existingChild = _heroWizard3DRoot.Find(targetName);
                if (existingChild != null)
                {
                    instance = existingChild.gameObject;
                }
                else
                {
                    instance = Instantiate(prefab, _heroWizard3DRoot, false);
                    instance.name = targetName;
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                    instance.transform.localScale = Vector3.one;
                }

                _instantiatedHero3DWizards[slug] = instance;
            }

            _heroWizard3DRoot.gameObject.SetActive(true);
            for (int i = 0; i < _heroWizard3DRoot.childCount; i++)
            {
                Transform child = _heroWizard3DRoot.GetChild(i);
                bool active = child.gameObject == instance;
                if (child.gameObject.activeSelf != active)
                {
                    child.gameObject.SetActive(active);
                }
            }

            heroWizardRenderer.forceRenderingOff = true;
        }

        private static GameObject ResolveHeroWizard3DPrefab(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return null;
            if (CachedHeroWizard3DPrefabs.TryGetValue(slug, out GameObject cached) && cached != null)
            {
                return cached;
            }

            GameObject loaded = Resources.Load<GameObject>($"AAOH/Wizards3D/Wizard_{slug}");
            if (loaded != null)
            {
                CachedHeroWizard3DPrefabs[slug] = loaded;
            }

            return loaded;
        }

        private static string GetGuildWizardSlug(GuildType type)
        {
            switch (type)
            {
                case GuildType.Aqua: return "AQUA";
                case GuildType.Gambit: return "GAMBIT";
                case GuildType.HolyTrinity: return "HOLY_TRINITY";
                case GuildType.Magma: return "MAGMA";
                case GuildType.Plasma: return "PLASMA";
                default: return "AQUA";
            }
        }

        private static void UpdateMuteButtonVisual(UnityEngine.UI.Button btn, bool isMuted)
        {
            if (btn == null) return;
            if (btn.targetGraphic is UnityEngine.UI.Image img)
            {
                img.color = isMuted
                    ? new Color(0.56f, 0.20f, 0.20f, 1f)
                    : new Color(0.95f, 0.95f, 0.95f, 1f);
            }
        }

        private void PlayUiClip(AudioClip clip, float scale)
        {
            if (clip == null || AAOHPlayerPreferences.SfxMuted || _sfxSource == null)
            {
                return;
            }

            float vol = baseSfxVolume * AAOHPlayerPreferences.SfxVolume * scale;
            if (vol <= 0.001f)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, vol);
        }

        private GuildSO GetSelectedDraftGuild()
        {
            if (guilds == null || guilds.Count == 0) return null;
            return guilds[Mathf.Clamp(_editingGuildIndex, 0, guilds.Count - 1)];
        }

        private GuildSO FindGuildById(string guildId)
        {
            if (guilds == null || string.IsNullOrWhiteSpace(guildId)) return null;
            for (int i = 0; i < guilds.Count; i++)
            {
                if (guilds[i] != null && string.Equals(guilds[i].GuildId, guildId, StringComparison.OrdinalIgnoreCase))
                {
                    return guilds[i];
                }
            }
            return null;
        }

        private Sprite ResolveWizardSprite(GuildType type)
        {
            if (_wizardSprites.TryGetValue(type, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string slug = GetGuildWizardSlug(type);
            Sprite loaded = Resources.Load<Sprite>($"AAOH/Wizards/Wizard_{slug}");
            if (loaded != null)
            {
                _wizardSprites[type] = loaded;
            }
            return loaded;
        }

        private static void UpdatePathPill(UnityEngine.UI.Button btn, bool selected)
        {
            if (btn == null) return;
            if (btn.targetGraphic is UnityEngine.UI.Image img)
            {
                img.color = selected
                    ? new Color(1.0f, 0.94f, 0.70f, 1f)
                    : new Color(0.56f, 0.61f, 0.70f, 0.96f);
            }
        }

        private void BindListeners()
        {
            if (singleplayerButton != null) singleplayerButton.onClick.AddListener(OpenSingleplayer);
            if (multiplayerButton != null) multiplayerButton.onClick.AddListener(OpenMultiplayer);
            if (characterBuildButton != null) characterBuildButton.onClick.AddListener(() => SetCharacterBuildOpen(true));
            if (optionsButton != null) optionsButton.onClick.AddListener(() => SetOptionsOpen(true));
            if (topBuildPillButton != null) topBuildPillButton.onClick.AddListener(() => SetCharacterBuildOpen(true));

            if (buildBackdropButton != null) buildBackdropButton.onClick.AddListener(() => SetCharacterBuildOpen(false));
            if (closeBuildButton != null) closeBuildButton.onClick.AddListener(() => SetCharacterBuildOpen(false));
            if (prevGuildButton != null) prevGuildButton.onClick.AddListener(() => CycleBuildGuild(-1));
            if (nextGuildButton != null) nextGuildButton.onClick.AddListener(() => CycleBuildGuild(1));
            if (aggressivePathButton != null) aggressivePathButton.onClick.AddListener(() => SelectBuildPath(CombatPathType.Aggressive));
            if (balancedPathButton != null) balancedPathButton.onClick.AddListener(() => SelectBuildPath(CombatPathType.Balanced));
            if (defensivePathButton != null) defensivePathButton.onClick.AddListener(() => SelectBuildPath(CombatPathType.Defensive));
            if (saveBuildButton != null) saveBuildButton.onClick.AddListener(SaveAndApplyCharacterBuild);
            if (resetBuildButton != null) resetBuildButton.onClick.AddListener(ResetCharacterBuildToDefault);

            if (guildQuickButtons != null)
            {
                for (int i = 0; i < guildQuickButtons.Length; i++)
                {
                    if (guildQuickButtons[i] != null)
                    {
                        int capturedIndex = i;
                        guildQuickButtons[i].onClick.AddListener(() => SelectBuildGuildIndex(capturedIndex));
                    }
                }
            }

            if (optionsBackdropButton != null) optionsBackdropButton.onClick.AddListener(() => SetOptionsOpen(false));
            if (closeOptionsButton != null) closeOptionsButton.onClick.AddListener(() => SetOptionsOpen(false));
            if (optionsDoneButton != null) optionsDoneButton.onClick.AddListener(() => SetOptionsOpen(false));

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (_updatingOptionsUi) return;
                    AAOHPlayerPreferences.MusicVolume = v;
                });
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (_updatingOptionsUi) return;
                    AAOHPlayerPreferences.SfxVolume = v;
                    if (Time.unscaledTime - _lastPreviewSfxTime > 0.18f)
                    {
                        _lastPreviewSfxTime = Time.unscaledTime;
                        PlaySelectSfx();
                    }
                });
            }
            if (ambientVolumeSlider != null)
            {
                ambientVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (_updatingOptionsUi) return;
                    AAOHPlayerPreferences.AmbientVolume = v;
                });
            }

            if (musicMuteButton != null) musicMuteButton.onClick.AddListener(() => { AAOHPlayerPreferences.MusicMuted = !AAOHPlayerPreferences.MusicMuted; });
            if (sfxMuteButton != null) sfxMuteButton.onClick.AddListener(() => { AAOHPlayerPreferences.SfxMuted = !AAOHPlayerPreferences.SfxMuted; });
            if (ambientMuteButton != null) ambientMuteButton.onClick.AddListener(() => { AAOHPlayerPreferences.AmbientMuted = !AAOHPlayerPreferences.AmbientMuted; });
            if (reduceFlashingButton != null)
            {
                reduceFlashingButton.onClick.AddListener(() =>
                {
                    int next = (AAOHPlayerPreferences.ReduceFlashingModeInt + 1) % 3;
                    AAOHPlayerPreferences.ReduceFlashingModeInt = next;
                });
            }
            if (resetOptionsButton != null)
            {
                resetOptionsButton.onClick.AddListener(AAOHPlayerPreferences.ResetAudioDefaults);
            }
        }

        private void UnbindListeners()
        {
            singleplayerButton?.onClick.RemoveAllListeners();
            multiplayerButton?.onClick.RemoveAllListeners();
            characterBuildButton?.onClick.RemoveAllListeners();
            optionsButton?.onClick.RemoveAllListeners();
            topBuildPillButton?.onClick.RemoveAllListeners();
            buildBackdropButton?.onClick.RemoveAllListeners();
            closeBuildButton?.onClick.RemoveAllListeners();
            prevGuildButton?.onClick.RemoveAllListeners();
            nextGuildButton?.onClick.RemoveAllListeners();
            aggressivePathButton?.onClick.RemoveAllListeners();
            balancedPathButton?.onClick.RemoveAllListeners();
            defensivePathButton?.onClick.RemoveAllListeners();
            saveBuildButton?.onClick.RemoveAllListeners();
            resetBuildButton?.onClick.RemoveAllListeners();
            if (guildQuickButtons != null)
            {
                for (int i = 0; i < guildQuickButtons.Length; i++)
                {
                    guildQuickButtons[i]?.onClick.RemoveAllListeners();
                }
            }
            optionsBackdropButton?.onClick.RemoveAllListeners();
            closeOptionsButton?.onClick.RemoveAllListeners();
            optionsDoneButton?.onClick.RemoveAllListeners();
            musicVolumeSlider?.onValueChanged.RemoveAllListeners();
            sfxVolumeSlider?.onValueChanged.RemoveAllListeners();
            ambientVolumeSlider?.onValueChanged.RemoveAllListeners();
            musicMuteButton?.onClick.RemoveAllListeners();
            sfxMuteButton?.onClick.RemoveAllListeners();
            ambientMuteButton?.onClick.RemoveAllListeners();
            reduceFlashingButton?.onClick.RemoveAllListeners();
            resetOptionsButton?.onClick.RemoveAllListeners();
        }
    }
}
