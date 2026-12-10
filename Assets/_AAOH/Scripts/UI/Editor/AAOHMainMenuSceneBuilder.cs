using System;
using System.Collections.Generic;
using AAOH.AR.Editor;
using AAOH.Core;
using AAOH.Data;
using AAOH.Data.Editor;
using AAOH.Presentation;
using AAOH.Presentation.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AAOH.UI.Editor
{
    /// <summary>
    /// Builds Assets/_AAOH/Scenes/AAOH_MainMenu.unity featuring the full 3D Celestial Orrery Courtyard,
    /// legendary hero music track, and responsive 4-button RPG Main Menu (Singleplayer, Multiplayer,
    /// Character Build, Options), registering AAOH_MainMenu as the startup scene [0] ahead of AAOH_Battle [1].
    /// </summary>
    public static class AAOHMainMenuSceneBuilder
    {
        public const string ScenePath = "Assets/_AAOH/Scenes/AAOH_MainMenu.unity";
        private const string BattleScenePath = AAOHBattleSceneBuilder.ScenePath;
        private const string SpellSlotPrefabPath = "Assets/_AAOH/Prefabs/UI/SpellButton_Slot.prefab";
        private const string RectSpritePath = "Assets/_AAOH/UI/Sprites/UI_Rect.png";

        private static readonly Color GoldTextColor = AAOHFantasyUILayoutBuilder.GoldTextColor;
        private static readonly Color MutedSlateColor = AAOHFantasyUILayoutBuilder.MutedSlateTextColor;

        [MenuItem("AAOH/UI/Build Main Menu Scene", priority = 29)]
        public static void BuildMainMenuScene()
        {
            AAOHMainMenuEnvironmentBuilder.EnsureMainMenuEnvironmentPrefab();
            AAOHUISpriteAtlasConfigurator.ConfigureAndPackUIAtlas();

            AAOHCanonicalRosterImporter.ValidateFullCanonicalRoster();
            AAOHXRAndURPConfigurator.ConfigureAllArAndUrpSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load project ScriptableObjects, Sprites, AudioClips, and Prefabs AFTER NewScene
            // so Single-scene unload cleanup cannot discard unreferenced loaded assets!
            GameObject courtyardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AAOHMainMenuEnvironmentBuilder.PrefabPath);
            AAOHFantasyArChromeBuilder.ChromeSprites chrome = AAOHFantasyArChromeBuilder.EnsureAllChromeAssets();
            TMP_FontAsset font = ResolveDefaultTmpFont();
            Sprite rectSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RectSpritePath);
            SpellButtonUI spellSlotPrefab = LoadPrefabComponent<SpellButtonUI>(SpellSlotPrefabPath);

            AAOHAudioAssetBuilder.AudioAssetSet audioAssets = AAOHAudioAssetBuilder.EnsureAllAudioAssets();
            AudioClip menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/Music/BGM_MainMenuTheme.wav");
            AudioClip menuAmbient = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/Ambience/AMB_HolyNature.wav");
            AudioClip confirmSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuConfirm.wav");
            AudioClip selectSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuSelect.wav");

            CombatConfigSO combatConfig = LoadSingleAsset<CombatConfigSO>("t:CombatConfigSO");
            SpellDatabaseSO spellDb = LoadSingleAsset<SpellDatabaseSO>("t:SpellDatabaseSO");
            CombatPathConfigSO pathConfig = LoadSingleAsset<CombatPathConfigSO>("t:CombatPathConfigSO");
            List<GuildSO> guilds = LoadSortedAssets<GuildSO>("t:GuildSO", g => g.GuildId);

            // 1. Camera & Twilight Dusk Lighting
            var camGo = new GameObject("Main Camera",
                typeof(Camera),
                typeof(AudioListener),
                typeof(UniversalAdditionalCameraData));
            camGo.tag = "MainCamera";
            var mainCam = camGo.GetComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.11f, 0.12f, 0.22f, 1f);
            mainCam.fieldOfView = 54f;
            mainCam.nearClipPlane = 0.05f;
            mainCam.farClipPlane = 70f;
            Vector3 camPos = new Vector3(0f, 1.65f, -6.80f);
            Vector3 camEuler = new Vector3(-8.5f, 0f, 0f);
            camGo.transform.SetPositionAndRotation(camPos, Quaternion.Euler(camEuler));

            var urpCam = camGo.GetComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.antialiasing = AntialiasingMode.None;

            var dirLightGo = new GameObject("DuskSunLight", typeof(Light));
            Light dirLight = dirLightGo.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.24f;
            dirLight.color = new Color(1.0f, 0.86f, 0.72f, 1f);
            dirLight.shadows = LightShadows.None;
            dirLightGo.transform.rotation = Quaternion.Euler(26f, 152f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.45f, 0.68f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.46f, 0.42f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.24f, 1f);

            // 2. Full 3D Celestial Orrery Portal Courtyard
            if (courtyardPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(courtyardPrefab);
            }

            // 3. Input EventSystem
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            var inputMod = esGo.AddComponent<InputSystemUIInputModule>();
            inputMod.AssignDefaultActions();

            // 4. Main Menu Coordinator + Mobile Perf
            var sysGo = new GameObject("AAOH_MainMenuSystem",
                typeof(MobilePerformanceConfig),
                typeof(AAOHMainMenuController));
            var menuCtrl = sysGo.GetComponent<AAOHMainMenuController>();

            // 5. Screen-Space Overlay Responsive Fantasy Canvas
            var canvasGo = new GameObject("AAOH_MainMenuCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MobileCanvasScalerAdapter));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter), typeof(AAOHMainMenuResponsiveLayout));
            var safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            StretchFull(safeRt);
            var responsive = safeGo.GetComponent<AAOHMainMenuResponsiveLayout>();

            // A. TOP BAR: Left Current Build Badge Pill & Right Game Title Tag
            Button topBuildPillBtn = BuildSlicedButton("MainMenuBuildPillBtn", safeRt, chrome.TopBadgeBacking, new Color(0.10f, 0.15f, 0.22f, 0.94f));
            var tbpRt = topBuildPillBtn.GetComponent<RectTransform>();
            tbpRt.anchorMin = new Vector2(0f, 1f);
            tbpRt.anchorMax = new Vector2(0f, 1f);
            tbpRt.pivot = new Vector2(0f, 1f);
            tbpRt.anchoredPosition = new Vector2(24f, -18f);
            tbpRt.sizeDelta = new Vector2(460f, 74f);
            var tbpHlg = topBuildPillBtn.gameObject.AddComponent<HorizontalLayoutGroup>();
            tbpHlg.padding = new RectOffset(14, 18, 10, 10);
            tbpHlg.spacing = 12f;
            tbpHlg.childAlignment = TextAnchor.MiddleLeft;
            tbpHlg.childControlWidth = false;
            tbpHlg.childControlHeight = false;

            var crestRingGo = CreateUiChild("TopGuildIconFrame", tbpRt, typeof(UnityEngine.UI.Image));
            crestRingGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
            var crImg = crestRingGo.GetComponent<UnityEngine.UI.Image>();
            crImg.sprite = chrome.EmblemRing;
            crImg.type = UnityEngine.UI.Image.Type.Simple;
            crImg.preserveAspect = true;
            crImg.raycastTarget = false;

            var crestIconGo = CreateUiChild("Icon", crestRingGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
            StretchFull(crestIconGo.GetComponent<RectTransform>(), 7f);
            var homeBuildGuildIcon = crestIconGo.GetComponent<UnityEngine.UI.Image>();
            homeBuildGuildIcon.preserveAspect = true;
            homeBuildGuildIcon.raycastTarget = false;

            TMP_Text homeBuildSummaryTxt = CreateTmpLabel("BuildSummaryText", tbpRt, font, "DEFAULT BUILD  •  Aqua (Balanced)", 18f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, raycast: false);
            homeBuildSummaryTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 365f;
            homeBuildSummaryTxt.GetComponent<LayoutElement>().preferredHeight = 46f;
            homeBuildSummaryTxt.enableAutoSizing = true;
            homeBuildSummaryTxt.fontSizeMin = 12f;
            homeBuildSummaryTxt.fontSizeMax = 18f;

            // Top-Right Title Banner Pill
            var titlePillGo = CreateUiChild("MainMenuTitlePill", safeRt, typeof(UnityEngine.UI.Image), typeof(VerticalLayoutGroup));
            var tpRt = titlePillGo.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(1f, 1f);
            tpRt.anchorMax = new Vector2(1f, 1f);
            tpRt.pivot = new Vector2(1f, 1f);
            tpRt.anchoredPosition = new Vector2(-24f, -18f);
            tpRt.sizeDelta = new Vector2(360f, 74f);
            var tpImg = titlePillGo.GetComponent<UnityEngine.UI.Image>();
            tpImg.sprite = chrome.HexStatusBanner;
            tpImg.type = UnityEngine.UI.Image.Type.Sliced;
            tpImg.color = new Color(0.10f, 0.14f, 0.22f, 0.94f);
            tpImg.raycastTarget = false;
            var tpVlg = titlePillGo.GetComponent<VerticalLayoutGroup>();
            tpVlg.padding = new RectOffset(20, 20, 10, 10);
            tpVlg.spacing = 2f;
            tpVlg.childAlignment = TextAnchor.MiddleCenter;
            tpVlg.childControlWidth = true;
            tpVlg.childControlHeight = false;

            TMP_Text titleMain = CreateTmpLabel("TitleLine", tpRt, font, "AN AFFAIR OF HONOR", 20f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, raycast: false);
            titleMain.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            TMP_Text titleSub = CreateTmpLabel("SubtitleLine", tpRt, font, "AR & TABLETOP ELEMENTAL DUELING", 12f, FontStyles.Bold, MutedSlateColor, TextAlignmentOptions.Center, raycast: false);
            titleSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            // B. BOTTOM CEREMONIAL 4-OPTION MENU DOCK
            var dockGo = CreateUiChild("HomeButtonDock", safeRt, typeof(UnityEngine.UI.Image), typeof(GridLayoutGroup));
            var dockRt = dockGo.GetComponent<RectTransform>();
            dockRt.anchorMin = new Vector2(0.5f, 0f);
            dockRt.anchorMax = new Vector2(0.5f, 0f);
            dockRt.pivot = new Vector2(0.5f, 0f);
            dockRt.anchoredPosition = new Vector2(0f, 20f);
            dockRt.sizeDelta = new Vector2(1140f, 120f);
            var dockImg = dockGo.GetComponent<UnityEngine.UI.Image>();
            dockImg.sprite = chrome.ObsidianPanelFrame;
            dockImg.type = UnityEngine.UI.Image.Type.Sliced;
            dockImg.color = new Color(1f, 1f, 1f, 0.94f);
            dockImg.raycastTarget = true;

            var dockGrid = dockGo.GetComponent<GridLayoutGroup>();
            dockGrid.padding = new RectOffset(18, 18, 15, 15);
            dockGrid.spacing = new Vector2(14f, 14f);
            dockGrid.cellSize = new Vector2(264f, 90f);
            dockGrid.childAlignment = TextAnchor.MiddleCenter;
            dockGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            dockGrid.constraintCount = 4;

            UnityEngine.UI.Button singleBtn = BuildHomeMenuButton("BtnSingleplayer", dockRt, chrome.BtnEmeraldRunic, Color.white, font, "SINGLEPLAYER", "VS CPU DUEL", null, out _);
            UnityEngine.UI.Button multiBtn = BuildHomeMenuButton("BtnMultiplayer", dockRt, chrome.BtnOrangeChamfer, Color.white, font, "MULTIPLAYER", "ONLINE / LAN ROOM", null, out _);
            UnityEngine.UI.Button buildBtn = BuildHomeMenuButton("BtnCharacterBuild", dockRt, chrome.SpellCardFrame, Color.white, font, "CHARACTER BUILD", "Aqua • Balanced", chrome.OrbIcon, out TMP_Text dockBuildSubTxt);
            UnityEngine.UI.Button optionsBtn = BuildHomeMenuButton("BtnOptions", dockRt, chrome.SpellCardFrame, Color.white, font, "OPTIONS", "AUDIO & VISUALS", chrome.GearIcon, out _);

            // C. CHARACTER BUILD MODAL
            BuildCharacterBuildModal(
                safeRt, rectSprite, chrome, font, spellSlotPrefab, guilds,
                out GameObject buildModalRoot,
                out RectTransform buildModalRt,
                out RectTransform wizardPreviewColumnRt,
                out UnityEngine.UI.Button buildBackdropBtn,
                out UnityEngine.UI.Button closeBuildBtn,
                out UnityEngine.UI.Button prevGuildBtn,
                out UnityEngine.UI.Button nextGuildBtn,
                out UnityEngine.UI.Button[] quickGuildBtns,
                out UnityEngine.UI.Image wizardPreviewImg,
                out UnityEngine.UI.Image buildCrestImg,
                out UnityEngine.UI.Image buildAccentImg,
                out TMP_Text buildGuildNameTxt,
                out TMP_Text buildGuildTraitTxt,
                out UnityEngine.UI.Button aggrPathBtn,
                out UnityEngine.UI.Button balPathBtn,
                out UnityEngine.UI.Button defPathBtn,
                out TMP_Text buildPathDescTxt,
                out TMP_Text buildStatsSummaryTxt,
                out SpellBarController buildSpellBar,
                out UnityEngine.UI.Button saveBuildBtn,
                out UnityEngine.UI.Button resetBuildBtn);

            // D. OPTIONS MODAL
            BuildOptionsModal(
                safeRt, rectSprite, chrome, font,
                out GameObject optModalRoot,
                out RectTransform optModalRt,
                out UnityEngine.UI.Button optBackdropBtn,
                out UnityEngine.UI.Button closeOptBtn,
                out UnityEngine.UI.Slider musicSlider,
                out TMP_Text musicValTxt,
                out UnityEngine.UI.Button musicMuteBtn,
                out TMP_Text musicMuteTxt,
                out UnityEngine.UI.Slider sfxSlider,
                out TMP_Text sfxValTxt,
                out UnityEngine.UI.Button sfxMuteBtn,
                out TMP_Text sfxMuteTxt,
                out UnityEngine.UI.Slider ambSlider,
                out TMP_Text ambValTxt,
                out UnityEngine.UI.Button ambMuteBtn,
                out TMP_Text ambMuteTxt,
                out UnityEngine.UI.Button reduceFlashBtn,
                out TMP_Text reduceFlashTxt,
                out UnityEngine.UI.Button resetOptBtn,
                out UnityEngine.UI.Button doneOptBtn);

            // Wire Responsive Layout
            var rlSo = new SerializedObject(responsive);
            rlSo.FindProperty("safeAreaRect").objectReferenceValue = safeRt;
            rlSo.FindProperty("homeDockRect").objectReferenceValue = dockRt;
            rlSo.FindProperty("homeButtonGrid").objectReferenceValue = dockGrid;
            rlSo.FindProperty("characterBuildModalRect").objectReferenceValue = buildModalRt;
            rlSo.FindProperty("optionsModalRect").objectReferenceValue = optModalRt;
            rlSo.FindProperty("wizardPreviewPanelRect").objectReferenceValue = wizardPreviewColumnRt;
            rlSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire Main Menu Controller
            var mcSo = new SerializedObject(menuCtrl);
            mcSo.FindProperty("combatConfig").objectReferenceValue = combatConfig;
            mcSo.FindProperty("spellDatabase").objectReferenceValue = spellDb;
            mcSo.FindProperty("pathConfig").objectReferenceValue = pathConfig;
            SerializedProperty guildsProp = mcSo.FindProperty("guilds");
            guildsProp.arraySize = guilds.Count;
            for (int i = 0; i < guilds.Count; i++) guildsProp.GetArrayElementAtIndex(i).objectReferenceValue = guilds[i];

            mcSo.FindProperty("menuCamera").objectReferenceValue = mainCam;
            mcSo.FindProperty("baseCameraPosition").vector3Value = camPos;
            mcSo.FindProperty("baseCameraEuler").vector3Value = camEuler;

            mcSo.FindProperty("musicMixerGroup").objectReferenceValue = audioAssets.MusicGroup;
            mcSo.FindProperty("ambientMixerGroup").objectReferenceValue = audioAssets.AmbientGroup;
            mcSo.FindProperty("sfxMixerGroup").objectReferenceValue = audioAssets.SfxGroup;
            mcSo.FindProperty("mainMenuMusicClip").objectReferenceValue = menuMusic != null ? menuMusic : audioAssets.BattleMusicClip;
            mcSo.FindProperty("courtyardAmbientClip").objectReferenceValue = menuAmbient;
            mcSo.FindProperty("confirmSfxClip").objectReferenceValue = confirmSfx != null ? confirmSfx : audioAssets.BattleStartClip;
            mcSo.FindProperty("selectSfxClip").objectReferenceValue = selectSfx != null ? selectSfx : audioAssets.DefaultCastSfx;

            mcSo.FindProperty("singleplayerButton").objectReferenceValue = singleBtn;
            mcSo.FindProperty("multiplayerButton").objectReferenceValue = multiBtn;
            mcSo.FindProperty("characterBuildButton").objectReferenceValue = buildBtn;
            mcSo.FindProperty("optionsButton").objectReferenceValue = optionsBtn;
            mcSo.FindProperty("topBuildPillButton").objectReferenceValue = topBuildPillBtn;
            mcSo.FindProperty("homeBuildGuildIcon").objectReferenceValue = homeBuildGuildIcon;
            mcSo.FindProperty("homeBuildSummaryText").objectReferenceValue = homeBuildSummaryTxt;
            mcSo.FindProperty("dockBuildSubtitleText").objectReferenceValue = dockBuildSubTxt;

            mcSo.FindProperty("characterBuildModalRoot").objectReferenceValue = buildModalRoot;
            mcSo.FindProperty("buildBackdropButton").objectReferenceValue = buildBackdropBtn;
            mcSo.FindProperty("closeBuildButton").objectReferenceValue = closeBuildBtn;
            mcSo.FindProperty("prevGuildButton").objectReferenceValue = prevGuildBtn;
            mcSo.FindProperty("nextGuildButton").objectReferenceValue = nextGuildBtn;
            SerializedProperty qbProp = mcSo.FindProperty("guildQuickButtons");
            qbProp.arraySize = quickGuildBtns.Length;
            for (int i = 0; i < quickGuildBtns.Length; i++) qbProp.GetArrayElementAtIndex(i).objectReferenceValue = quickGuildBtns[i];
            mcSo.FindProperty("buildWizardPreviewImage").objectReferenceValue = wizardPreviewImg;
            mcSo.FindProperty("buildGuildCrestImage").objectReferenceValue = buildCrestImg;
            mcSo.FindProperty("buildAccentBarImage").objectReferenceValue = buildAccentImg;
            mcSo.FindProperty("buildGuildNameText").objectReferenceValue = buildGuildNameTxt;
            mcSo.FindProperty("buildGuildTraitText").objectReferenceValue = buildGuildTraitTxt;
            mcSo.FindProperty("aggressivePathButton").objectReferenceValue = aggrPathBtn;
            mcSo.FindProperty("balancedPathButton").objectReferenceValue = balPathBtn;
            mcSo.FindProperty("defensivePathButton").objectReferenceValue = defPathBtn;
            mcSo.FindProperty("buildPathDescriptionText").objectReferenceValue = buildPathDescTxt;
            mcSo.FindProperty("buildStatsSummaryText").objectReferenceValue = buildStatsSummaryTxt;
            mcSo.FindProperty("buildSpellPreviewBar").objectReferenceValue = buildSpellBar;
            mcSo.FindProperty("saveBuildButton").objectReferenceValue = saveBuildBtn;
            mcSo.FindProperty("resetBuildButton").objectReferenceValue = resetBuildBtn;

            mcSo.FindProperty("optionsModalRoot").objectReferenceValue = optModalRoot;
            mcSo.FindProperty("optionsBackdropButton").objectReferenceValue = optBackdropBtn;
            mcSo.FindProperty("closeOptionsButton").objectReferenceValue = closeOptBtn;
            mcSo.FindProperty("optionsDoneButton").objectReferenceValue = doneOptBtn;
            mcSo.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            mcSo.FindProperty("musicVolumeValueText").objectReferenceValue = musicValTxt;
            mcSo.FindProperty("musicMuteButton").objectReferenceValue = musicMuteBtn;
            mcSo.FindProperty("musicMuteButtonText").objectReferenceValue = musicMuteTxt;
            mcSo.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            mcSo.FindProperty("sfxVolumeValueText").objectReferenceValue = sfxValTxt;
            mcSo.FindProperty("sfxMuteButton").objectReferenceValue = sfxMuteBtn;
            mcSo.FindProperty("sfxMuteButtonText").objectReferenceValue = sfxMuteTxt;
            mcSo.FindProperty("ambientVolumeSlider").objectReferenceValue = ambSlider;
            mcSo.FindProperty("ambientVolumeValueText").objectReferenceValue = ambValTxt;
            mcSo.FindProperty("ambientMuteButton").objectReferenceValue = ambMuteBtn;
            mcSo.FindProperty("ambientMuteButtonText").objectReferenceValue = ambMuteTxt;
            mcSo.FindProperty("reduceFlashingButton").objectReferenceValue = reduceFlashBtn;
            mcSo.FindProperty("reduceFlashingValueText").objectReferenceValue = reduceFlashTxt;
            mcSo.FindProperty("resetOptionsButton").objectReferenceValue = resetOptBtn;
            mcSo.ApplyModifiedPropertiesWithoutUndo();

            buildModalRoot.SetActive(false);
            optModalRoot.SetActive(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterMenuAndBattleBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AAOH MainMenu] Built ready-to-play 3D Main Menu scene at '{ScenePath}' (BuildSettings [0]=AAOH_MainMenu, [1]=AAOH_Battle).");
        }

        private static void BuildCharacterBuildModal(
            RectTransform safeRt,
            Sprite rectSprite,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            List<GuildSO> guilds,
            out GameObject rootGo,
            out RectTransform modalRt,
            out RectTransform previewColRt,
            out UnityEngine.UI.Button backdropBtn,
            out UnityEngine.UI.Button closeBtn,
            out UnityEngine.UI.Button prevGuildBtn,
            out UnityEngine.UI.Button nextGuildBtn,
            out UnityEngine.UI.Button[] quickGuildBtns,
            out UnityEngine.UI.Image wizardPreviewImg,
            out UnityEngine.UI.Image buildCrestImg,
            out UnityEngine.UI.Image buildAccentImg,
            out TMP_Text guildNameTxt,
            out TMP_Text guildTraitTxt,
            out UnityEngine.UI.Button aggrBtn,
            out UnityEngine.UI.Button balBtn,
            out UnityEngine.UI.Button defBtn,
            out TMP_Text pathDescTxt,
            out TMP_Text statsSummaryTxt,
            out SpellBarController buildSpellBar,
            out UnityEngine.UI.Button saveBtn,
            out UnityEngine.UI.Button resetBtn)
        {
            rootGo = CreateUiChild("CharacterBuildModalBackdrop", safeRt, typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            StretchFull(rootGo.GetComponent<RectTransform>());
            var dimImg = rootGo.GetComponent<UnityEngine.UI.Image>();
            dimImg.sprite = rectSprite;
            dimImg.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);
            backdropBtn = rootGo.GetComponent<UnityEngine.UI.Button>();
            backdropBtn.transition = Selectable.Transition.None;

            var cardGo = CreateUiChild("CharacterBuildModal", rootGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
            modalRt = cardGo.GetComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            modalRt.sizeDelta = new Vector2(1180f, 680f);
            var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
            cardImg.sprite = chrome.ObsidianPanelFrame;
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;

            var medGo = CreateUiChild("BuildModalStarCrest", modalRt, typeof(UnityEngine.UI.Image));
            var medRt = medGo.GetComponent<RectTransform>();
            medRt.anchorMin = new Vector2(0.5f, 1f);
            medRt.anchorMax = new Vector2(0.5f, 1f);
            medRt.pivot = new Vector2(0.5f, 0.5f);
            medRt.anchoredPosition = new Vector2(0f, -2f);
            medRt.sizeDelta = new Vector2(46f, 46f);
            var medImg = medGo.GetComponent<UnityEngine.UI.Image>();
            medImg.sprite = chrome.StarCrestMedallion;
            medImg.preserveAspect = true;
            medImg.raycastTarget = false;

            // Header
            var hdrGo = CreateUiChild("BuildModalHeader", modalRt);
            var hdrRt = hdrGo.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.offsetMin = new Vector2(24f, -66f);
            hdrRt.offsetMax = new Vector2(-24f, -14f);

            TMP_Text titleTxt = CreateTmpLabel("Title", hdrRt, font, "CHARACTER BUILD", 24f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            StretchFull(titleTxt.rectTransform);
            closeBtn = BuildDiamondIconButton("CloseBuildButton", hdrRt, chrome.DiamondButtonFrame, font, "X", MutedSlateColor, 44f);
            var cbRt = closeBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(1f, 0.5f); cbRt.anchorMax = new Vector2(1f, 0.5f); cbRt.pivot = new Vector2(1f, 0.5f);

            // Body Split: Left Wizard Preview + Right Controls
            var bodyGo = CreateUiChild("BuildModalBody", modalRt, typeof(HorizontalLayoutGroup));
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(24f, 88f);
            bodyRt.offsetMax = new Vector2(-24f, -72f);
            var bodyHlg = bodyGo.GetComponent<HorizontalLayoutGroup>();
            bodyHlg.spacing = 18f;
            bodyHlg.childControlWidth = true;
            bodyHlg.childControlHeight = true;
            bodyHlg.childForceExpandWidth = false;

            // Left: Live Wizard Preview Panel
            var leftGo = CreateUiChild("WizardPreviewColumn", bodyRt, typeof(UnityEngine.UI.Image), typeof(VerticalLayoutGroup));
            previewColRt = leftGo.GetComponent<RectTransform>();
            var leftLe = leftGo.AddComponent<LayoutElement>();
            leftLe.minWidth = 280f;
            leftLe.preferredWidth = 300f;
            leftLe.flexibleWidth = 0f;
            var leftImg = leftGo.GetComponent<UnityEngine.UI.Image>();
            leftImg.sprite = chrome.DetailCardFrame;
            leftImg.type = UnityEngine.UI.Image.Type.Sliced;
            var leftVlg = leftGo.GetComponent<VerticalLayoutGroup>();
            leftVlg.padding = new RectOffset(14, 14, 14, 14);
            leftVlg.spacing = 8f;
            leftVlg.childAlignment = TextAnchor.UpperCenter;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandHeight = false;

            var accentGo = CreateUiChild("GuildAccentBar", previewColRt, typeof(UnityEngine.UI.Image));
            var accentLe = accentGo.AddComponent<LayoutElement>();
            accentLe.preferredHeight = 6f;
            accentLe.minHeight = 6f;
            accentLe.flexibleHeight = 0f;
            buildAccentImg = accentGo.GetComponent<UnityEngine.UI.Image>();
            buildAccentImg.sprite = rectSprite;
            buildAccentImg.raycastTarget = false;

            var wizHolderGo = CreateUiChild("WizardImageFrame", previewColRt, typeof(UnityEngine.UI.Image));
            var wizHolderLe = wizHolderGo.AddComponent<LayoutElement>();
            wizHolderLe.flexibleHeight = 1f;
            wizHolderLe.preferredHeight = 290f;
            var wizHolderImg = wizHolderGo.GetComponent<UnityEngine.UI.Image>();
            wizHolderImg.sprite = rectSprite;
            wizHolderImg.color = new Color(0.05f, 0.08f, 0.13f, 0.72f);
            wizHolderImg.raycastTarget = false;

            var wizSpriteGo = CreateUiChild("WizardSprite", wizHolderGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
            StretchFull(wizSpriteGo.GetComponent<RectTransform>(), 8f);
            wizardPreviewImg = wizSpriteGo.GetComponent<UnityEngine.UI.Image>();
            wizardPreviewImg.preserveAspect = true;
            wizardPreviewImg.raycastTarget = false;

            // Crest + Name Row
            var crestNameGo = CreateUiChild("GuildIdentityRow", previewColRt, typeof(HorizontalLayoutGroup));
            var crestNameLe = crestNameGo.AddComponent<LayoutElement>();
            crestNameLe.preferredHeight = 52f;
            crestNameLe.minHeight = 52f;
            crestNameLe.flexibleHeight = 0f;
            var cnHlg = crestNameGo.GetComponent<HorizontalLayoutGroup>();
            cnHlg.spacing = 10f;
            cnHlg.childAlignment = TextAnchor.MiddleCenter;
            cnHlg.childControlWidth = true;
            cnHlg.childControlHeight = false;
            cnHlg.childForceExpandWidth = false;

            var bcGo = CreateUiChild("CrestIcon", crestNameGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
            bcGo.GetComponent<RectTransform>().sizeDelta = new Vector2(46f, 46f);
            var bcLe = bcGo.AddComponent<LayoutElement>();
            bcLe.minWidth = 46f;
            bcLe.preferredWidth = 46f;
            bcLe.minHeight = 46f;
            bcLe.preferredHeight = 46f;
            bcLe.flexibleWidth = 0f;
            buildCrestImg = bcGo.GetComponent<UnityEngine.UI.Image>();
            buildCrestImg.preserveAspect = true;
            buildCrestImg.raycastTarget = false;

            guildNameTxt = CreateTmpLabel("GuildNameText", crestNameGo.GetComponent<RectTransform>(), font, "Aqua", 22f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            guildNameTxt.rectTransform.sizeDelta = new Vector2(195f, 40f);
            guildNameTxt.enableAutoSizing = true;
            guildNameTxt.fontSizeMin = 15f;
            guildNameTxt.fontSizeMax = 22f;
            var gnLe = guildNameTxt.gameObject.AddComponent<LayoutElement>();
            gnLe.minWidth = 140f;
            gnLe.preferredWidth = 195f;
            gnLe.preferredHeight = 40f;

            guildTraitTxt = CreateTmpLabel("GuildTraitText", previewColRt, font, "Trait", 14f, FontStyles.Normal, MutedSlateColor, TextAlignmentOptions.Center, false);
            var gtLe = guildTraitTxt.gameObject.AddComponent<LayoutElement>();
            gtLe.preferredHeight = 58f;
            gtLe.flexibleHeight = 0f;
            guildTraitTxt.enableAutoSizing = true;
            guildTraitTxt.fontSizeMin = 11f;
            guildTraitTxt.fontSizeMax = 14f;

            // Right: Configuration Column
            var rightGo = CreateUiChild("BuildControlsColumn", bodyRt, typeof(VerticalLayoutGroup));
            var rightRt = rightGo.GetComponent<RectTransform>();
            var rightLe = rightGo.AddComponent<LayoutElement>();
            rightLe.minWidth = 420f;
            rightLe.preferredWidth = 580f;
            rightLe.flexibleWidth = 1f;
            var rightVlg = rightGo.GetComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 8f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = false;

            // 1. Guild Selector Pills Row
            TMP_Text gLbl = CreateTmpLabel("GuildHeader", rightRt, font, "SELECT GUILD", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            gLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var guildRowGo = CreateUiChild("GuildPickRow", rightRt, typeof(HorizontalLayoutGroup));
            guildRowGo.AddComponent<LayoutElement>().preferredHeight = 68f;
            var grHlg = guildRowGo.GetComponent<HorizontalLayoutGroup>();
            grHlg.spacing = 8f;
            grHlg.childAlignment = TextAnchor.MiddleCenter;
            grHlg.childControlWidth = true;
            grHlg.childControlHeight = true;
            grHlg.childForceExpandWidth = false;

            prevGuildBtn = BuildDiamondIconButton("PrevGuildBtn", guildRowGo.GetComponent<RectTransform>(), chrome.DiamondButtonFrame, font, "<", GoldTextColor, 48f);
            prevGuildBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 48f;

            int guildCount = Mathf.Max(5, guilds.Count);
            quickGuildBtns = new UnityEngine.UI.Button[guildCount];
            for (int i = 0; i < guildCount; i++)
            {
                string gName = i < guilds.Count && guilds[i] != null ? guilds[i].GuildName : $"Guild {i + 1}";
                Sprite gIcon = i < guilds.Count && guilds[i] != null ? guilds[i].Icon : null;
                UnityEngine.UI.Button qb = BuildSlicedButton($"GuildPill_{i}", guildRowGo.GetComponent<RectTransform>(), chrome.SpellCardFrame, new Color(0.11f, 0.16f, 0.24f, 0.92f));
                qb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var qVlg = qb.gameObject.AddComponent<VerticalLayoutGroup>();
                qVlg.padding = new RectOffset(4, 4, 4, 4);
                qVlg.spacing = 2f;
                qVlg.childAlignment = TextAnchor.MiddleCenter;
                qVlg.childControlWidth = true;
                qVlg.childControlHeight = true;
                qVlg.childForceExpandHeight = false;

                var qIconGo = CreateUiChild("Icon", qb.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
                qIconGo.AddComponent<LayoutElement>().preferredHeight = 34f;
                var qIconImg = qIconGo.GetComponent<UnityEngine.UI.Image>();
                qIconImg.sprite = gIcon;
                qIconImg.preserveAspect = true;
                qIconImg.raycastTarget = false;

                TMP_Text qTxt = CreateTmpLabel("Name", qb.GetComponent<RectTransform>(), font, gName, 12f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
                qTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
                qTxt.enableAutoSizing = true; qTxt.fontSizeMin = 9f; qTxt.fontSizeMax = 12f;

                quickGuildBtns[i] = qb;
            }

            nextGuildBtn = BuildDiamondIconButton("NextGuildBtn", guildRowGo.GetComponent<RectTransform>(), chrome.DiamondButtonFrame, font, ">", GoldTextColor, 48f);
            nextGuildBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 48f;

            // 2. Combat Path Selector Row
            TMP_Text pLbl = CreateTmpLabel("PathHeader", rightRt, font, "SELECT COMBAT PATH", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            pLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var pathRowGo = CreateUiChild("PathPickRow", rightRt, typeof(HorizontalLayoutGroup));
            pathRowGo.AddComponent<LayoutElement>().preferredHeight = 52f;
            var prHlg = pathRowGo.GetComponent<HorizontalLayoutGroup>();
            prHlg.spacing = 10f;
            prHlg.childControlWidth = true;
            prHlg.childControlHeight = true;
            prHlg.childForceExpandWidth = true;

            aggrBtn = BuildFlatButton("PathAggressiveBtn", pathRowGo.GetComponent<RectTransform>(), chrome.TopBadgeBacking, font, "Aggressive", 17f);
            balBtn = BuildFlatButton("PathBalancedBtn", pathRowGo.GetComponent<RectTransform>(), chrome.TopBadgeBacking, font, "Balanced", 17f);
            defBtn = BuildFlatButton("PathDefensiveBtn", pathRowGo.GetComponent<RectTransform>(), chrome.TopBadgeBacking, font, "Defensive", 17f);

            pathDescTxt = CreateTmpLabel("PathDescText", rightRt, font, "Balanced modifiers", 14f, FontStyles.Normal, MutedSlateColor, TextAlignmentOptions.Left, false);
            pathDescTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var statsBgGo = CreateUiChild("BuildStatsBox", rightRt, typeof(UnityEngine.UI.Image));
            statsBgGo.AddComponent<LayoutElement>().preferredHeight = 40f;
            var sbImg = statsBgGo.GetComponent<UnityEngine.UI.Image>();
            sbImg.sprite = chrome.TopBadgeBacking;
            sbImg.type = UnityEngine.UI.Image.Type.Sliced;
            sbImg.color = new Color(0.08f, 0.13f, 0.20f, 0.90f);
            sbImg.raycastTarget = false;
            statsSummaryTxt = CreateTmpLabel("StatsSummaryText", statsBgGo.GetComponent<RectTransform>(), font, "HP 1050 • ATK 105 • DEF 52 • SPD 100 • CRIT 10% • EN +30/t", 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            StretchFull(statsSummaryTxt.rectTransform, 6f);
            statsSummaryTxt.enableAutoSizing = true; statsSummaryTxt.fontSizeMin = 11f; statsSummaryTxt.fontSizeMax = 15f;

            // 3. Spell Kit Horizontal Preview Bar
            TMP_Text sLbl = CreateTmpLabel("SpellKitHeader", rightRt, font, "GUILD SPELL KIT", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            sLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var kitDockGo = CreateUiChild("BuildSpellKitDock", rightRt, typeof(UnityEngine.UI.Image), typeof(SpellBarController));
            var kitDockLe = kitDockGo.AddComponent<LayoutElement>();
            kitDockLe.preferredHeight = 152f;
            kitDockLe.flexibleHeight = 1f;
            var kdImg = kitDockGo.GetComponent<UnityEngine.UI.Image>();
            kdImg.sprite = chrome.ObsidianPanelFrame;
            kdImg.type = UnityEngine.UI.Image.Type.Sliced;
            kdImg.color = new Color(1f, 1f, 1f, 0.85f);
            buildSpellBar = kitDockGo.GetComponent<SpellBarController>();

            var scrollGo = CreateUiChild("SpellScroll", kitDockGo.GetComponent<RectTransform>(), typeof(ScrollRect), typeof(RectMask2D));
            StretchFull(scrollGo.GetComponent<RectTransform>(), 10f);
            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.horizontal = true; sr.vertical = false; sr.scrollSensitivity = 36f;

            var contentGo = CreateUiChild("Content", scrollGo.GetComponent<RectTransform>(), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0f); contentRt.anchorMax = new Vector2(0f, 1f); contentRt.pivot = new Vector2(0f, 0.5f);
            var chlg = contentGo.GetComponent<HorizontalLayoutGroup>();
            chlg.spacing = 10f; chlg.padding = new RectOffset(6, 6, 4, 4);
            chlg.childAlignment = TextAnchor.MiddleLeft;
            chlg.childControlWidth = false; chlg.childControlHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = contentRt;

            var barSo = new SerializedObject(buildSpellBar);
            barSo.FindProperty("buttonContainer").objectReferenceValue = contentRt;
            barSo.FindProperty("spellButtonPrefab").objectReferenceValue = spellSlotPrefab;
            barSo.FindProperty("prewarmCount").intValue = 9;
            barSo.FindProperty("scrollRect").objectReferenceValue = sr;
            barSo.FindProperty("spellsPerPage").intValue = 12;
            barSo.ApplyModifiedPropertiesWithoutUndo();

            // Footer Row
            var footerGo = CreateUiChild("BuildModalFooter", modalRt, typeof(HorizontalLayoutGroup));
            var ftRt = footerGo.GetComponent<RectTransform>();
            ftRt.anchorMin = new Vector2(0f, 0f); ftRt.anchorMax = new Vector2(1f, 0f); ftRt.pivot = new Vector2(0.5f, 0f);
            ftRt.offsetMin = new Vector2(24f, 16f); ftRt.offsetMax = new Vector2(-24f, 78f);
            var ftHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            ftHlg.spacing = 14f;
            ftHlg.childControlWidth = true; ftHlg.childControlHeight = true; ftHlg.childForceExpandWidth = false;

            resetBtn = BuildFlatButton("ResetBuildDefaultBtn", ftRt, chrome.TopBadgeBacking, font, "RESET DEFAULT (AQUA • BALANCED)", 15f);
            resetBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.72f;

            saveBtn = BuildHomeMenuButton("SaveBuildApplyBtn", ftRt, chrome.BtnEmeraldRunic, Color.white, font, "SAVE & APPLY BUILD", null, null, out _);
            saveBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private static void BuildOptionsModal(
            RectTransform safeRt,
            Sprite rectSprite,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            out GameObject rootGo,
            out RectTransform modalRt,
            out UnityEngine.UI.Button backdropBtn,
            out UnityEngine.UI.Button closeBtn,
            out UnityEngine.UI.Slider musicSlider,
            out TMP_Text musicValTxt,
            out UnityEngine.UI.Button musicMuteBtn,
            out TMP_Text musicMuteTxt,
            out UnityEngine.UI.Slider sfxSlider,
            out TMP_Text sfxValTxt,
            out UnityEngine.UI.Button sfxMuteBtn,
            out TMP_Text sfxMuteTxt,
            out UnityEngine.UI.Slider ambSlider,
            out TMP_Text ambValTxt,
            out UnityEngine.UI.Button ambMuteBtn,
            out TMP_Text ambMuteTxt,
            out UnityEngine.UI.Button reduceFlashBtn,
            out TMP_Text reduceFlashTxt,
            out UnityEngine.UI.Button resetBtn,
            out UnityEngine.UI.Button doneBtn)
        {
            rootGo = CreateUiChild("OptionsModalBackdrop", safeRt, typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            StretchFull(rootGo.GetComponent<RectTransform>());
            var dimImg = rootGo.GetComponent<UnityEngine.UI.Image>();
            dimImg.sprite = rectSprite;
            dimImg.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);
            backdropBtn = rootGo.GetComponent<UnityEngine.UI.Button>();
            backdropBtn.transition = Selectable.Transition.None;

            var cardGo = CreateUiChild("OptionsModal", rootGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
            modalRt = cardGo.GetComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            modalRt.sizeDelta = new Vector2(820f, 560f);
            var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
            cardImg.sprite = chrome.ObsidianPanelFrame;
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;

            var medGo = CreateUiChild("OptionsStarCrest", modalRt, typeof(UnityEngine.UI.Image));
            var medRt = medGo.GetComponent<RectTransform>();
            medRt.anchorMin = new Vector2(0.5f, 1f); medRt.anchorMax = new Vector2(0.5f, 1f); medRt.pivot = new Vector2(0.5f, 0.5f);
            medRt.anchoredPosition = new Vector2(0f, -2f); medRt.sizeDelta = new Vector2(46f, 46f);
            var medImg = medGo.GetComponent<UnityEngine.UI.Image>();
            medImg.sprite = chrome.StarCrestMedallion; medImg.preserveAspect = true; medImg.raycastTarget = false;

            var hdrGo = CreateUiChild("OptionsHeader", modalRt);
            var hdrRt = hdrGo.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f); hdrRt.anchorMax = new Vector2(1f, 1f); hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.offsetMin = new Vector2(28f, -66f); hdrRt.offsetMax = new Vector2(-28f, -14f);

            TMP_Text titleTxt = CreateTmpLabel("Title", hdrRt, font, "OPTIONS & AUDIO", 24f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            StretchFull(titleTxt.rectTransform);
            closeBtn = BuildDiamondIconButton("CloseOptionsButton", hdrRt, chrome.DiamondButtonFrame, font, "X", MutedSlateColor, 44f);
            var cbRt = closeBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(1f, 0.5f); cbRt.anchorMax = new Vector2(1f, 0.5f); cbRt.pivot = new Vector2(1f, 0.5f);

            var bodyGo = CreateUiChild("OptionsBody", modalRt, typeof(VerticalLayoutGroup));
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero; bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(28f, 92f); bodyRt.offsetMax = new Vector2(-28f, -76f);
            var vlg = bodyGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            BuildAudioSliderRow("MusicVolumeRow", bodyRt, chrome, font, "Music Volume", new Color(0.28f, 0.84f, 0.62f, 1f),
                out musicSlider, out musicValTxt, out musicMuteBtn, out musicMuteTxt);
            BuildAudioSliderRow("SfxVolumeRow", bodyRt, chrome, font, "UI & SFX Volume", new Color(0.22f, 0.78f, 1.0f, 1f),
                out sfxSlider, out sfxValTxt, out sfxMuteBtn, out sfxMuteTxt);
            BuildAudioSliderRow("AmbientVolumeRow", bodyRt, chrome, font, "Ambience Volume", new Color(0.96f, 0.72f, 0.28f, 1f),
                out ambSlider, out ambValTxt, out ambMuteBtn, out ambMuteTxt);

            reduceFlashBtn = BuildFlatButton("ReduceFlashingBtn", bodyRt, chrome.TopBadgeBacking, font, "Reduce Flashing: Auto", 17f);
            reduceFlashBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
            reduceFlashTxt = reduceFlashBtn.GetComponentInChildren<TMP_Text>();

            var footerGo = CreateUiChild("OptionsFooter", modalRt, typeof(HorizontalLayoutGroup));
            var ftRt = footerGo.GetComponent<RectTransform>();
            ftRt.anchorMin = new Vector2(0f, 0f); ftRt.anchorMax = new Vector2(1f, 0f); ftRt.pivot = new Vector2(0.5f, 0f);
            ftRt.offsetMin = new Vector2(28f, 18f); ftRt.offsetMax = new Vector2(-28f, 80f);
            var ftHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            ftHlg.spacing = 14f;
            ftHlg.childControlWidth = true; ftHlg.childControlHeight = true; ftHlg.childForceExpandWidth = false;

            resetBtn = BuildFlatButton("ResetAudioDefaultsBtn", ftRt, chrome.TopBadgeBacking, font, "RESET DEFAULTS", 16f);
            resetBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.65f;

            doneBtn = BuildHomeMenuButton("OptionsDoneBtn", ftRt, chrome.BtnEmeraldRunic, Color.white, font, "DONE", null, null, out _);
            doneBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private static void BuildAudioSliderRow(
            string name, Transform parent, AAOHFantasyArChromeBuilder.ChromeSprites chrome, TMP_FontAsset font,
            string label, Color fillColor,
            out UnityEngine.UI.Slider slider, out TMP_Text valTxt, out UnityEngine.UI.Button muteBtn, out TMP_Text muteTxt)
        {
            var rowGo = CreateUiChild(name, parent, typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup));
            rowGo.AddComponent<LayoutElement>().preferredHeight = 68f;
            var rowImg = rowGo.GetComponent<UnityEngine.UI.Image>();
            rowImg.sprite = chrome.TopBadgeBacking;
            rowImg.type = UnityEngine.UI.Image.Type.Sliced;
            rowImg.color = new Color(0.08f, 0.12f, 0.18f, 0.90f);
            rowImg.raycastTarget = false;

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 14, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            TMP_Text lbl = CreateTmpLabel("Label", rowGo.transform, font, label, 18f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            lbl.gameObject.AddComponent<LayoutElement>().preferredWidth = 175f;

            // Slider
            var sliderGo = CreateUiChild("Slider", rowGo.transform, typeof(UnityEngine.UI.Slider));
            sliderGo.AddComponent<LayoutElement>().flexibleWidth = 1f;
            slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;

            var trackGo = CreateUiChild("Background", sliderGo.transform, typeof(UnityEngine.UI.Image));
            var trRt = trackGo.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 0.25f); trRt.anchorMax = new Vector2(1f, 0.75f);
            trRt.offsetMin = Vector2.zero; trRt.offsetMax = Vector2.zero;
            var trImg = trackGo.GetComponent<UnityEngine.UI.Image>();
            trImg.sprite = chrome.BarTrack; trImg.type = UnityEngine.UI.Image.Type.Sliced; trImg.color = Color.white;

            var fillAreaGo = CreateUiChild("FillArea", sliderGo.transform);
            var faRt = fillAreaGo.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.28f); faRt.anchorMax = new Vector2(1f, 0.72f);
            faRt.offsetMin = new Vector2(6f, 0f); faRt.offsetMax = new Vector2(-6f, 0f);

            var fillGo = CreateUiChild("Fill", fillAreaGo.transform, typeof(UnityEngine.UI.Image));
            StretchFull(fillGo.GetComponent<RectTransform>());
            var fImg = fillGo.GetComponent<UnityEngine.UI.Image>();
            fImg.sprite = chrome.BarFill; fImg.type = UnityEngine.UI.Image.Type.Sliced; fImg.color = fillColor;
            slider.fillRect = fillGo.GetComponent<RectTransform>();

            var handleAreaGo = CreateUiChild("HandleArea", sliderGo.transform);
            StretchFull(handleAreaGo.GetComponent<RectTransform>(), 8f);
            var handleGo = CreateUiChild("Handle", handleAreaGo.transform, typeof(UnityEngine.UI.Image));
            var hRt = handleGo.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(28f, 34f);
            var hImg = handleGo.GetComponent<UnityEngine.UI.Image>();
            hImg.sprite = chrome.DiamondButtonFrame; hImg.type = UnityEngine.UI.Image.Type.Simple; hImg.preserveAspect = true;
            slider.targetGraphic = hImg;
            slider.handleRect = hRt;

            valTxt = CreateTmpLabel("PercentText", rowGo.transform, font, "100%", 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Right, false);
            valTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 68f;

            muteBtn = BuildFlatButton("MuteBtn", rowGo.transform, chrome.DiamondButtonFrame, font, "MUTE", 13f);
            muteBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 88f;
            muteTxt = muteBtn.GetComponentInChildren<TMP_Text>();
        }

        private static UnityEngine.UI.Button BuildHomeMenuButton(
            string name, Transform parent, Sprite sprite, Color bgColor, TMP_FontAsset font,
            string title, string subtitle, Sprite iconSprite, out TMP_Text subtitleTxt)
        {
            UnityEngine.UI.Button btn = BuildSlicedButton(name, parent, sprite, bgColor);
            var vlg = btn.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            if (iconSprite != null)
            {
                var rowGo = CreateUiChild("TitleRow", btn.GetComponent<RectTransform>(), typeof(HorizontalLayoutGroup));
                rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 30f);
                var rowLe = rowGo.AddComponent<LayoutElement>();
                rowLe.preferredHeight = 30f;
                rowLe.minHeight = 30f;
                rowLe.flexibleHeight = 0f;
                var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;

                var icGo = CreateUiChild("Icon", rowGo.GetComponent<RectTransform>(), typeof(UnityEngine.UI.Image));
                icGo.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
                var icImg = icGo.GetComponent<UnityEngine.UI.Image>();
                icImg.sprite = iconSprite; icImg.preserveAspect = true; icImg.raycastTarget = false;

                TMP_Text t = CreateTmpLabel("Label", rowGo.GetComponent<RectTransform>(), font, title, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
                var tRt = t.rectTransform;
                tRt.sizeDelta = new Vector2(188f, 28f);
                var labelLe = t.gameObject.AddComponent<LayoutElement>();
                labelLe.preferredWidth = 188f;
                labelLe.preferredHeight = 28f;
                t.enableAutoSizing = true; t.fontSizeMin = 12f; t.fontSizeMax = 18f;
            }
            else
            {
                TMP_Text t = CreateTmpLabel("Label", btn.GetComponent<RectTransform>(), font, title, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
                var tLe = t.gameObject.AddComponent<LayoutElement>();
                tLe.preferredHeight = 30f;
                tLe.minHeight = 30f;
                t.enableAutoSizing = true; t.fontSizeMin = 13f; t.fontSizeMax = 20f;
            }

            subtitleTxt = null;
            if (!string.IsNullOrEmpty(subtitle))
            {
                subtitleTxt = CreateTmpLabel("Subtitle", btn.GetComponent<RectTransform>(), font, subtitle, 12f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
                var sLe = subtitleTxt.gameObject.AddComponent<LayoutElement>();
                sLe.preferredHeight = 18f;
                sLe.minHeight = 18f;
                subtitleTxt.enableAutoSizing = true; subtitleTxt.fontSizeMin = 10f; subtitleTxt.fontSizeMax = 12f;
            }
            return btn;
        }

        private static UnityEngine.UI.Button BuildSlicedButton(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = CreateUiChild(name, parent, typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            return btn;
        }

        private static UnityEngine.UI.Button BuildFlatButton(string name, Transform parent, Sprite sprite, TMP_FontAsset font, string label, float fontSize)
        {
            UnityEngine.UI.Button btn = BuildSlicedButton(name, parent, sprite, new Color(0.14f, 0.19f, 0.27f, 0.94f));
            TMP_Text txt = CreateTmpLabel("Label", btn.GetComponent<RectTransform>(), font, label, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            StretchFull(txt.rectTransform, 6f);
            txt.enableAutoSizing = true; txt.fontSizeMin = 11f; txt.fontSizeMax = fontSize;
            return btn;
        }

        private static UnityEngine.UI.Button BuildDiamondIconButton(string name, Transform parent, Sprite sprite, TMP_FontAsset font, string label, Color txtColor, float size)
        {
            var go = CreateUiChild(name, parent, typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            TMP_Text t = CreateTmpLabel("Label", rt, font, label, 20f, FontStyles.Bold, txtColor, TextAlignmentOptions.Center, false);
            StretchFull(t.rectTransform);
            return btn;
        }

        private static GameObject CreateUiChild(string name, Transform parent, params Type[] extraComponents)
        {
            var comps = new List<Type>(1 + extraComponents.Length) { typeof(RectTransform) };
            comps.AddRange(extraComponents);
            var go = new GameObject(name, comps.ToArray());
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTmpLabel(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align, bool raycast)
        {
            var go = CreateUiChild(name, parent, typeof(TextMeshProUGUI));
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = raycast;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        private static void StretchFull(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static void RegisterMenuAndBattleBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BattleScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(BattleScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static TMP_FontAsset ResolveDefaultTmpFont()
        {
            if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            for (int i = 0; i < guids.Length; i++)
            {
                TMP_FontAsset f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (f != null) return f;
            }
            return null;
        }

        private static T LoadSingleAsset<T>(string filter) where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/_AAOH" });
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) return asset;
            }
            return null;
        }

        private static List<T> LoadSortedAssets<T>(string filter, Func<T, string> keySelector) where T : UnityEngine.Object
        {
            var list = new List<T>();
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/_AAOH" });
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) list.Add(asset);
            }
            list.Sort((a, b) => string.CompareOrdinal(keySelector(a), keySelector(b)));
            return list;
        }

        private static T LoadPrefabComponent<T>(string assetPath) where T : Component
        {
            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            return pf != null ? pf.GetComponent<T>() : null;
        }
    }
}
