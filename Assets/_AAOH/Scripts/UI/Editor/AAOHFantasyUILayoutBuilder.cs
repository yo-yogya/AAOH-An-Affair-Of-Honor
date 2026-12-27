using System;
using System.Collections.Generic;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Data;
using AAOH.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI.Editor
{
    /// <summary>
    /// Modular UI builder constructing AAOH's responsive bronze-obsidian AR fantasy RPG interface:
    /// - Aspect-adaptive Guild Showcase (Icon + Name always legible) & clear Battle Navigation
    /// - Large Centered Settings / Pause Modals covering the middle of the screen cleanly
    /// - Horizontally scrollable Bottom Spell Docks & non-clipping Selected Spell Detail Card
    /// - World-projected AAOHFloatingUnitPlate overhead bars & Arcane Floor Runes
    /// Preserves all sub-Canvas boundaries and EditMode/PlayMode test contracts.
    /// </summary>
    public static class AAOHFantasyUILayoutBuilder
    {
        public static readonly Color GoldTextColor = new Color(0.95f, 0.84f, 0.56f, 1f);
        public static readonly Color MutedSlateTextColor = new Color(0.72f, 0.79f, 0.88f, 1f);
        public static readonly Color HpBarEmeraldColor = new Color(0.11f, 0.66f, 0.34f, 1f);
        public static readonly Color EnBarCyanColor = new Color(0.10f, 0.56f, 0.86f, 1f);
        public static readonly Color BannerEmeraldTextColor = new Color(0.16f, 0.96f, 0.65f, 1f);
        public static readonly Color TimerGoldColor = new Color(0.96f, 0.78f, 0.28f, 1f);

        public struct BuiltSceneUiContext
        {
            public PreBattleSetupUI SetupUi;
            public BattleHUDController BattleHud;
            public BattleLogPanelUI BattleLogPanel;
            public BattleLogConfigSO BattleLogConfig;
            public ArenaHudBridge ArenaHudBridge;
            public AAOHSetupFantasyBridge SetupFantasyBridge;
            public AAOHBattleHudFantasyBridge BattleFantasyBridge;
        }

        public static BuiltSceneUiContext BuildFromActiveScene(
            RectTransform safeRt,
            Sprite fallbackWhiteSprite,
            Sprite circleSprite,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            StatusBadgeItemUI badgePrefab,
            FloatingCombatTextItem floatingTextPrefab,
            ref ArenaHudBridge hudBridge)
        {
            AAOHFantasyArChromeBuilder.ChromeSprites chrome = AAOHFantasyArChromeBuilder.EnsureAllChromeAssets();

            SpellButtonUI refreshedSlot = CreateOrUpdateFantasySpellSlotPrefab(
                "Assets/_AAOH/Prefabs/UI/SpellButton_Slot.prefab", chrome, circleSprite, font);
            StatusBadgeItemUI refreshedBadge = CreateOrUpdateFantasyStatusBadgePrefab(
                "Assets/_AAOH/Prefabs/UI/StatusBadge_Item.prefab", chrome, font);

            SpellButtonUI effectiveSlot = refreshedSlot != null ? refreshedSlot : spellSlotPrefab;
            StatusBadgeItemUI effectiveBadge = refreshedBadge != null ? refreshedBadge : badgePrefab;

            var sessionCtrl = UnityEngine.Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            var arenaMgr = UnityEngine.Object.FindAnyObjectByType<ARArenaManager>(FindObjectsInactive.Include);
            var arenaModeCtrl = UnityEngine.Object.FindAnyObjectByType<ArenaModeController>(FindObjectsInactive.Include);
            var arenaVisuals = UnityEngine.Object.FindAnyObjectByType<ArenaVisualController>(FindObjectsInactive.Include);
            var vfxPoolMgr = UnityEngine.Object.FindAnyObjectByType<VFXPoolManager>(FindObjectsInactive.Include);
            var audioMgr = UnityEngine.Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            var personTrackingCtrl = UnityEngine.Object.FindAnyObjectByType<ARPersonTrackingController>(FindObjectsInactive.Include);

            if (arenaVisuals != null)
            {
                AddOrRefreshArcaneFloorRunes(arenaVisuals.PlayerAnchor, arenaVisuals.OpponentAnchor, chrome.ArcaneRuneMaterial);
            }

            Camera mainCam = Camera.main;
            if (mainCam != null && (mainCam.clearFlags == CameraClearFlags.Skybox || mainCam.clearFlags == CameraClearFlags.SolidColor))
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.05f, 0.08f, 0.13f, 1f);
            }

            CombatConfigSO combatConfig = LoadSingleAsset<CombatConfigSO>("t:CombatConfigSO");
            SpellDatabaseSO spellDatabase = LoadSingleAsset<SpellDatabaseSO>("t:SpellDatabaseSO");
            CombatPathConfigSO pathConfig = LoadSingleAsset<CombatPathConfigSO>("t:CombatPathConfigSO");
            BattleLogConfigSO battleLogConfig = EnsureOrLoadBattleLogConfig();
            List<GuildSO> guilds = LoadSortedAssets<GuildSO>("t:GuildSO", g => g.GuildId);
            List<TerrainSO> terrains = LoadSortedAssets<TerrainSO>("t:TerrainSO", t => t.TerrainId);

            ArenaHudBridge priorBridge = hudBridge;
            BuiltSceneUiContext built = BuildCompleteFantasyUiHierarchy(
                safeRt,
                chrome,
                fallbackWhiteSprite,
                font,
                effectiveSlot,
                effectiveBadge,
                floatingTextPrefab,
                combatConfig,
                spellDatabase,
                pathConfig,
                battleLogConfig,
                guilds,
                terrains,
                sessionCtrl,
                arenaMgr,
                arenaModeCtrl,
                arenaVisuals,
                vfxPoolMgr,
                audioMgr,
                personTrackingCtrl);

            if (priorBridge != null && priorBridge.gameObject != built.ArenaHudBridge.gameObject)
            {
                UnityEngine.Object.DestroyImmediate(priorBridge);
            }

            hudBridge = built.ArenaHudBridge;
            return built;
        }

        private static T LoadSingleAsset<T>(string filter) where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/_AAOH" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                {
                    return asset;
                }
            }
            return null;
        }

        private static List<T> LoadSortedAssets<T>(string filter, Func<T, string> keySelector) where T : UnityEngine.Object
        {
            var result = new List<T>();
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/_AAOH" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                {
                    result.Add(asset);
                }
            }

            result.Sort((a, b) => string.CompareOrdinal(keySelector(a), keySelector(b)));
            return result;
        }

        public static void AddOrRefreshArcaneFloorRunes(
            Transform playerAnchor,
            Transform opponentAnchor,
            Material runeMaterial)
        {
            if (runeMaterial == null)
            {
                return;
            }

            CreateOrUpdateAnchorRune(playerAnchor, "PlayerArcaneRune", 1.30f, new Color(0.36f, 0.68f, 0.92f, 0.58f), runeMaterial);
            CreateOrUpdateAnchorRune(opponentAnchor, "OpponentArcaneRune", 1.25f, new Color(0.92f, 0.56f, 0.26f, 0.66f), runeMaterial);
        }

        private static void CreateOrUpdateAnchorRune(
            Transform anchor,
            string childName,
            float diameterMeters,
            Color tint,
            Material mat)
        {
            if (anchor == null)
            {
                return;
            }

            Transform existing = anchor.Find(childName);
            GameObject runeGo = existing != null
                ? existing.gameObject
                : GameObject.CreatePrimitive(PrimitiveType.Quad);

            runeGo.name = childName;
            runeGo.transform.SetParent(anchor, false);
            runeGo.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            runeGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            runeGo.transform.localScale = new Vector3(diameterMeters, diameterMeters, 1f);

            if (runeGo.TryGetComponent(out Collider col))
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            if (runeGo.TryGetComponent(out Renderer renderer))
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var mpb = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", tint);
                mpb.SetColor("_Color", tint);
                renderer.SetPropertyBlock(mpb);
            }
        }

        public static SpellButtonUI CreateOrUpdateFantasySpellSlotPrefab(
            string prefabPath,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            Sprite radialMaskSprite,
            TMP_FontAsset font)
        {
            var root = new GameObject(
                "SpellButton_Slot",
                typeof(RectTransform),
                typeof(LayoutElement),
                typeof(CanvasGroup),
                typeof(Image),
                typeof(SpellButtonUI));

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(136f, 168f);

            var le = root.GetComponent<LayoutElement>();
            le.minWidth = 136f;
            le.minHeight = 168f;
            le.preferredWidth = 136f;
            le.preferredHeight = 168f;

            var bg = root.GetComponent<Image>();
            bg.sprite = chrome.SpellCardFrame;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var cardBorderGo = CreateUiChild("CardElementBorder", rt, typeof(Image));
            StretchFull(cardBorderGo, 0f);
            var cardBorderImg = cardBorderGo.GetComponent<Image>();
            cardBorderImg.sprite = chrome.SpellCardBorder != null ? chrome.SpellCardBorder : chrome.SpellCardFrame;
            cardBorderImg.type = Image.Type.Sliced;
            cardBorderImg.color = Color.cyan;
            cardBorderImg.raycastTarget = false;

            var selectedGo = CreateUiChild("SelectedHighlight", rt, typeof(Image));
            StretchFull(selectedGo, 0f);
            var selectedImg = selectedGo.GetComponent<Image>();
            selectedImg.sprite = chrome.SpellCardSelectedFrame;
            selectedImg.type = Image.Type.Sliced;
            selectedImg.color = Color.white;
            selectedImg.raycastTarget = false;
            selectedImg.enabled = false;

            var accentGo = CreateUiChild("ElementAccentBar", rt, typeof(Image));
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0.06f, 1f);
            accentRt.anchorMax = new Vector2(0.94f, 1f);
            accentRt.pivot = new Vector2(0.5f, 1f);
            accentRt.anchoredPosition = new Vector2(0f, -5f);
            accentRt.sizeDelta = new Vector2(0f, 5f);
            var accentImg = accentGo.GetComponent<Image>();
            accentImg.color = Color.cyan;
            accentImg.raycastTarget = false;

            var iconGo = CreateUiChild("SpellIcon", rt, typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -13f);
            iconRt.sizeDelta = new Vector2(102f, 94f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var dotGo = CreateUiChild("ReadyIndicator", rt, typeof(Image));
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 1f);
            dotRt.anchorMax = new Vector2(0f, 1f);
            dotRt.pivot = new Vector2(0f, 1f);
            dotRt.anchoredPosition = new Vector2(7f, -9f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            var dotImg = dotGo.GetComponent<Image>();
            dotImg.sprite = chrome.ReadyDotIcon;
            dotImg.raycastTarget = false;
            dotImg.enabled = false;

            var clockGo = CreateUiChild("CooldownClockBadge", rt, typeof(Image));
            var clockRt = clockGo.GetComponent<RectTransform>();
            clockRt.anchorMin = new Vector2(1f, 1f);
            clockRt.anchorMax = new Vector2(1f, 1f);
            clockRt.pivot = new Vector2(1f, 1f);
            clockRt.anchoredPosition = new Vector2(-6f, -8f);
            clockRt.sizeDelta = new Vector2(18f, 18f);
            var clockImg = clockGo.GetComponent<Image>();
            clockImg.sprite = chrome.CooldownClockIcon != null ? chrome.CooldownClockIcon : chrome.HourglassIcon;
            clockImg.preserveAspect = true;
            clockImg.raycastTarget = false;
            clockImg.enabled = false;

            TMP_Text nameTxt = CreateLabel(
                "SpellNameText", rt, font, "Fireball", 16f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center, raycast: false);
            var nameRt = nameTxt.rectTransform;
            nameRt.anchorMin = new Vector2(0.06f, 0f);
            nameRt.anchorMax = new Vector2(0.94f, 0f);
            nameRt.pivot = new Vector2(0.5f, 0f);
            nameRt.anchoredPosition = new Vector2(0f, 26f);
            nameRt.sizeDelta = new Vector2(0f, 26f);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 11f;
            nameTxt.fontSizeMax = 16f;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;

            TMP_Text costTxt = CreateLabel(
                "EnergyCostText", rt, font, "25 EN", 14f, FontStyles.Bold,
                EnBarCyanColor, TextAlignmentOptions.Center, raycast: false);
            var costRt = costTxt.rectTransform;
            costRt.anchorMin = new Vector2(0.06f, 0f);
            costRt.anchorMax = new Vector2(0.94f, 0f);
            costRt.pivot = new Vector2(0.5f, 0f);
            costRt.anchoredPosition = new Vector2(0f, 6f);
            costRt.sizeDelta = new Vector2(0f, 20f);
            costTxt.enableAutoSizing = true;
            costTxt.fontSizeMin = 10f;
            costTxt.fontSizeMax = 14f;

            var radialGo = CreateUiChild("RadialCooldownOverlay", rt, typeof(Image));
            StretchFull(radialGo, 6f);
            var radialImg = radialGo.GetComponent<Image>();
            radialImg.sprite = radialMaskSprite;
            radialImg.color = new Color(0.03f, 0.05f, 0.09f, 0.78f);
            radialImg.type = Image.Type.Filled;
            radialImg.fillMethod = Image.FillMethod.Radial360;
            radialImg.fillOrigin = (int)Image.Origin360.Top;
            radialImg.fillClockwise = false;
            radialImg.fillAmount = 0f;
            radialImg.enabled = false;
            radialImg.raycastTarget = false;

            TMP_Text cdTxt = CreateLabel(
                "CooldownCounterText", rt, font, string.Empty, 40f, FontStyles.Bold,
                GoldTextColor, TextAlignmentOptions.Center, raycast: false);
            StretchFull(cdTxt.gameObject, 0f);
            cdTxt.enabled = false;

            TMP_Text stateBadge = CreateLabel(
                "StateBadgeText", rt, font, string.Empty, 13f, FontStyles.Bold,
                new Color(1f, 0.78f, 0.28f, 1f), TextAlignmentOptions.TopRight, raycast: false);
            var sbRt = stateBadge.rectTransform;
            sbRt.anchorMin = new Vector2(0.10f, 0.70f);
            sbRt.anchorMax = new Vector2(0.92f, 0.92f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            stateBadge.enabled = false;

            var slot = root.GetComponent<SpellButtonUI>();
            var so = new SerializedObject(slot);
            so.FindProperty("backgroundImage").objectReferenceValue = bg;
            so.FindProperty("cardBorderImage").objectReferenceValue = cardBorderImg;
            so.FindProperty("accentBarImage").objectReferenceValue = accentImg;
            so.FindProperty("spellIconImage").objectReferenceValue = iconImg;
            so.FindProperty("radialCooldownOverlay").objectReferenceValue = radialImg;
            so.FindProperty("buttonCanvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            so.FindProperty("spellNameText").objectReferenceValue = nameTxt;
            so.FindProperty("energyCostText").objectReferenceValue = costTxt;
            so.FindProperty("cooldownCounterText").objectReferenceValue = cdTxt;
            so.FindProperty("stateBadgeText").objectReferenceValue = stateBadge;
            so.FindProperty("readyIndicatorImage").objectReferenceValue = dotImg;
            so.FindProperty("cooldownClockBadgeImage").objectReferenceValue = clockImg;
            so.FindProperty("selectedHighlightImage").objectReferenceValue = selectedImg;
            so.FindProperty("targetWidthPx").floatValue = 136f;
            so.FindProperty("targetHeightPx").floatValue = 168f;
            so.FindProperty("affordableColor").colorValue = Color.white;
            so.FindProperty("unavailableColor").colorValue = new Color(0.55f, 0.58f, 0.64f, 0.90f);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<SpellButtonUI>(prefabPath);
        }

        public static StatusBadgeItemUI CreateOrUpdateFantasyStatusBadgePrefab(
            string prefabPath,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font)
        {
            var root = new GameObject(
                "StatusBadge_Item",
                typeof(RectTransform),
                typeof(LayoutElement),
                typeof(Image),
                typeof(StatusBadgeItemUI));

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(148f, 38f);
            var le = root.GetComponent<LayoutElement>();
            le.minWidth = 128f;
            le.minHeight = 38f;
            le.preferredHeight = 38f;

            var bg = root.GetComponent<Image>();
            bg.sprite = chrome.TopBadgeBacking;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.86f, 0.86f, 0.92f, 0.92f);
            bg.raycastTarget = false;

            var iconGo = CreateUiChild("StatusIcon", rt, typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(6f, 0f);
            iconRt.sizeDelta = new Vector2(26f, 26f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text labelTxt = CreateLabel(
                "LabelText", rt, font, "Burn x2", 14f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Left, raycast: false);
            var labelRt = labelTxt.rectTransform;
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0.72f, 1f);
            labelRt.offsetMin = new Vector2(36f, 2f);
            labelRt.offsetMax = new Vector2(-2f, -2f);
            labelTxt.enableAutoSizing = true;
            labelTxt.fontSizeMin = 10f;
            labelTxt.fontSizeMax = 14f;

            TMP_Text durTxt = CreateLabel(
                "DurationText", rt, font, "3t", 14f, FontStyles.Bold,
                GoldTextColor, TextAlignmentOptions.Right, raycast: false);
            var durRt = durTxt.rectTransform;
            durRt.anchorMin = new Vector2(0.72f, 0f);
            durRt.anchorMax = new Vector2(1f, 1f);
            durRt.offsetMin = new Vector2(0f, 2f);
            durRt.offsetMax = new Vector2(-8f, -2f);

            var badge = root.GetComponent<StatusBadgeItemUI>();
            var so = new SerializedObject(badge);
            so.FindProperty("backgroundImage").objectReferenceValue = bg;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("labelText").objectReferenceValue = labelTxt;
            so.FindProperty("durationText").objectReferenceValue = durTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<StatusBadgeItemUI>(prefabPath);
        }

        public static BuiltSceneUiContext BuildCompleteFantasyUiHierarchy(
            RectTransform safeRt,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            Sprite fallbackWhiteSprite,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            StatusBadgeItemUI badgePrefab,
            FloatingCombatTextItem floatingTextPrefab,
            CombatConfigSO combatConfig,
            SpellDatabaseSO spellDatabase,
            CombatPathConfigSO pathConfig,
            BattleLogConfigSO battleLogConfig,
            List<GuildSO> guilds,
            List<TerrainSO> terrains,
            BattleSessionController sessionCtrl,
            ARArenaManager arenaMgr,
            ArenaModeController arenaModeCtrl,
            ArenaVisualController arenaVisuals,
            VFXPoolManager vfxPoolMgr,
            AudioManager audioMgr,
            ARPersonTrackingController personTrackingCtrl)
        {
            BuiltSceneUiContext ctx = default;

            var responsiveLayout = safeRt.gameObject.AddComponent<AAOHFantasyResponsiveLayout>();

            // 1. StaticModalCanvas (Top-most interactive modal & setup overlay canvas, order = 25)
            RectTransform staticModalRt = CreatePanelRect("StaticModalCanvas", safeRt);
            AttachSubCanvas(staticModalRt.gameObject, interactive: true, overrideSorting: true, sortingOrder: 25);

            // Direct child PreBattleSetupPanel (preserves test lookup cleanly)
            PreBattleSetupUI setupUi = BuildFantasyPreBattleSetupPanel(
                staticModalRt, chrome, font, spellSlotPrefab,
                combatConfig, spellDatabase, pathConfig, guilds, terrains,
                out AAOHSetupFantasyBridge setupFantasyBridge,
                out RectTransform setupTopBarRt,
                out RectTransform setupSettingsModalRt,
                out RectTransform quickNavBarRt,
                out RectTransform setupDockRt,
                out RectTransform setupDetailCardRt,
                out HorizontalLayoutGroup previewTrackLayout,
                out Button setupCompassBtn);

            // Direct child BattleResultModal (preserves test lookup cleanly)
            BattleResultModalUI modalUi = BuildFantasyBattleResultModal(staticModalRt, chrome, font);

            // Hold-to-inspect Elevated Spell Tooltip Card during active battle
            SpellTooltipPanel tooltipPanel = BuildFantasySpellTooltipCard(
                staticModalRt, chrome, font, out RectTransform tooltipCardRt);

            // 2. BattleHUDPanel container (houses the 4 battle sub-canvases toggled cleanly by BattleHUDController)
            RectTransform hudPanelRt = CreatePanelRect("BattleHUDPanel", safeRt);
            var battleHud = hudPanelRt.gameObject.AddComponent<BattleHUDController>();

            // 2a. StaticHudBackgroundCanvas (NON-interactive subtle ambient lip)
            RectTransform staticHudBgRt = CreatePanelRect("StaticHudBackgroundCanvas", hudPanelRt);
            AttachSubCanvas(staticHudBgRt.gameObject, interactive: false, overrideSorting: true, sortingOrder: 10);
            BuildStaticHudDecor(staticHudBgRt);

            // 2b. DynamicVitalsCanvas (Interactive vitals, floating plates, top bar, centered Battle Settings Modal)
            RectTransform dynamicVitalsRt = CreatePanelRect("DynamicVitalsCanvas", hudPanelRt);
            AttachSubCanvas(dynamicVitalsRt.gameObject, interactive: true, overrideSorting: true, sortingOrder: 15);

            BuildBattleDynamicHud(
                dynamicVitalsRt,
                chrome,
                font,
                badgePrefab,
                out RectTransform battleTopStripRt,
                out Image battlePlayerEmblemImg,
                out TMP_Text pHeader,
                out Slider pHpSlider,
                out TMP_Text pHpTxt,
                out TMP_Text pShdTxt,
                out Slider pEnSlider,
                out TMP_Text pEnTxt,
                out StatusBadgeBarUI pStatusBar,
                out TMP_Text oHeader,
                out Slider oHpSlider,
                out TMP_Text oHpTxt,
                out TMP_Text oShdTxt,
                out Slider oEnSlider,
                out TMP_Text oEnTxt,
                out StatusBadgeBarUI oStatusBar,
                out TMP_Text turnBannerTxt,
                out TMP_Text turnTimerTxt,
                out Image turnTimerFillImg,
                out Image terrainBadgeImg,
                out TMP_Text terrainLabelTxt,
                out Button pacingToggleBtn,
                out TMP_Text pacingToggleTxt,
                out AAOHFloatingUnitPlate playerPlate,
                out AAOHFloatingUnitPlate opponentPlate,
                out Button battleCompassBtn,
                out Button battleGearBtn,
                out Button battleTopLeaveBtn,
                out GameObject battleBackdropDimmer,
                out Button battleBackdropCloseBtn,
                out GameObject battleSettingsModal,
                out RectTransform battleSettingsModalRt,
                out Button closeBattleModalBtn,
                out TMP_Text battleModalHeaderTxt,
                out TMP_Text battleModalBodyTxt,
                out Image modalPlayerIcon,
                out TMP_Text modalPlayerDetails,
                out Image modalOppIcon,
                out TMP_Text modalOppDetails,
                out Image modalTerrainImg,
                out TMP_Text modalTerrainDetails,
                out Button resumeBattleBtn,
                out Button pauseBtn,
                out TMP_Text pauseBtnTxt,
                out Button openArFromSettingsBtn,
                out Button reduceFlashingBtn,
                out TMP_Text reduceFlashingBtnTxt,
                out Button textSpeedBtn,
                out TMP_Text textSpeedBtnTxt,
                out Button rematchQuickBtn,
                out Button leaveBattleBtn,
                out GameObject leaveConfirmGroup,
                out RectTransform leaveConfirmModalRt,
                out Button closeLeaveConfirmBtn,
                out Button confirmLeaveBtn,
                out Button cancelLeaveBtn);

            SmoothHpBar playerSmoothHp = AttachSmoothHpBar(pHpSlider, pHpTxt, battleLogConfig, displayNumbers: true);
            SmoothHpBar opponentSmoothHp = AttachSmoothHpBar(oHpSlider, oHpTxt, battleLogConfig, displayNumbers: true);
            AttachSmoothHpBarToFloatingPlate(opponentPlate, battleLogConfig);

            // 2c. BottomMoveListPanel (Interactive Horizontal ScrollRect Spell Dock, sortingOrder = 20)
            SpellBarController spellBar = BuildHorizontalSpellDock(
                hudPanelRt,
                "BottomMoveListPanel",
                chrome,
                font,
                spellSlotPrefab,
                interactiveCanvas: true,
                overrideSorting: true,
                sortingOrder: 20,
                out RectTransform bottomDockRt,
                out HorizontalLayoutGroup battleTrackLayout);

            // 2c-alt. BottomBattleLogPanel (Exact same bottom dock screen region, swaps with BottomMoveListPanel in Log mode)
            BattleLogPanelUI battleLogPanel = BuildBottomBattleLogPanel(
                hudPanelRt,
                chrome,
                font,
                battleLogConfig,
                sortingOrder: 20,
                out RectTransform bottomLogRt);

            // 2d. FloatingCombatTextLayer (NON-interactive pooled popups canvas, sortingOrder = 22)
            RectTransform fctRt = CreatePanelRect("FloatingCombatTextLayer", hudPanelRt);
            AttachSubCanvas(fctRt.gameObject, interactive: false, overrideSorting: true, sortingOrder: 22);
            var fctPool = BuildFloatingTextPool(fctRt, floatingTextPrefab);

            // 3. Shared AR Placement & Tracking Popover Strip (on StaticModalCanvas so works in BOTH Setup & Battle)
            ArenaHudBridge arenaHudBridge = BuildSharedArPopoverControls(
                staticModalRt,
                chrome,
                font,
                arenaMgr,
                arenaModeCtrl,
                arenaVisuals,
                vfxPoolMgr,
                personTrackingCtrl,
                sessionCtrl,
                out GameObject arPopoverRoot);

            // 4. Wire BattleHUDController SerializedFields
            var hudSo = new SerializedObject(battleHud);
            hudSo.FindProperty("playerHeaderText").objectReferenceValue = pHeader;
            hudSo.FindProperty("playerHealthBar").objectReferenceValue = pHpSlider;
            hudSo.FindProperty("playerHealthText").objectReferenceValue = pHpTxt;
            hudSo.FindProperty("playerShieldText").objectReferenceValue = pShdTxt;
            hudSo.FindProperty("playerEnergyBar").objectReferenceValue = pEnSlider;
            hudSo.FindProperty("playerEnergyText").objectReferenceValue = pEnTxt;
            hudSo.FindProperty("playerStatusBar").objectReferenceValue = pStatusBar;
            hudSo.FindProperty("opponentHeaderText").objectReferenceValue = oHeader;
            hudSo.FindProperty("opponentHealthBar").objectReferenceValue = oHpSlider;
            hudSo.FindProperty("opponentHealthText").objectReferenceValue = oHpTxt;
            hudSo.FindProperty("opponentShieldText").objectReferenceValue = oShdTxt;
            hudSo.FindProperty("opponentEnergyBar").objectReferenceValue = oEnSlider;
            hudSo.FindProperty("opponentEnergyText").objectReferenceValue = oEnTxt;
            hudSo.FindProperty("opponentStatusBar").objectReferenceValue = oStatusBar;
            hudSo.FindProperty("turnBannerText").objectReferenceValue = turnBannerTxt;
            hudSo.FindProperty("turnTimerText").objectReferenceValue = turnTimerTxt;
            hudSo.FindProperty("turnTimerFillImage").objectReferenceValue = turnTimerFillImg;
            hudSo.FindProperty("terrainBadgeColor").objectReferenceValue = terrainBadgeImg;
            hudSo.FindProperty("terrainLabelText").objectReferenceValue = terrainLabelTxt;
            hudSo.FindProperty("pacingToggleButton").objectReferenceValue = pacingToggleBtn;
            hudSo.FindProperty("pacingToggleText").objectReferenceValue = pacingToggleTxt;
            hudSo.FindProperty("spellBar").objectReferenceValue = spellBar;
            hudSo.FindProperty("battleLogPanel").objectReferenceValue = battleLogPanel;
            hudSo.FindProperty("battleLogConfig").objectReferenceValue = battleLogConfig;
            hudSo.FindProperty("playerSmoothHpBar").objectReferenceValue = playerSmoothHp;
            hudSo.FindProperty("opponentSmoothHpBar").objectReferenceValue = opponentSmoothHp;
            hudSo.FindProperty("floatingTextPool").objectReferenceValue = fctPool;
            hudSo.FindProperty("resultModal").objectReferenceValue = modalUi;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var barTooltipSo = new SerializedObject(spellBar);
            barTooltipSo.FindProperty("tooltipPanel").objectReferenceValue = tooltipPanel;
            barTooltipSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. Wire AAOHBattleHudFantasyBridge on BattleHUDPanel
            var battleBridge = hudPanelRt.gameObject.AddComponent<AAOHBattleHudFantasyBridge>();
            var bbSo = new SerializedObject(battleBridge);
            bbSo.FindProperty("battleSession").objectReferenceValue = sessionCtrl;
            bbSo.FindProperty("setupFantasyBridge").objectReferenceValue = setupFantasyBridge;
            bbSo.FindProperty("battleLogPanel").objectReferenceValue = battleLogPanel;
            bbSo.FindProperty("arenaVisuals").objectReferenceValue = arenaVisuals;
            bbSo.FindProperty("arenaModeController").objectReferenceValue = arenaModeCtrl;
            bbSo.FindProperty("arenaManager").objectReferenceValue = arenaMgr;
            bbSo.FindProperty("playerGuildEmblemImage").objectReferenceValue = battlePlayerEmblemImg;
            bbSo.FindProperty("playerFloatingPlate").objectReferenceValue = playerPlate;
            bbSo.FindProperty("opponentFloatingPlate").objectReferenceValue = opponentPlate;
            bbSo.FindProperty("arPopoverButton").objectReferenceValue = battleCompassBtn;
            bbSo.FindProperty("arPopoverRoot").objectReferenceValue = arPopoverRoot;
            bbSo.FindProperty("battleInspectorButton").objectReferenceValue = battleGearBtn;
            bbSo.FindProperty("battleModalBackdropDimmer").objectReferenceValue = battleBackdropDimmer;
            bbSo.FindProperty("battleInspectorDrawer").objectReferenceValue = battleSettingsModal;
            bbSo.FindProperty("closeBattleInspectorButton").objectReferenceValue = closeBattleModalBtn;
            bbSo.FindProperty("backdropCloseButton").objectReferenceValue = battleBackdropCloseBtn;
            bbSo.FindProperty("battleInspectorHeaderText").objectReferenceValue = battleModalHeaderTxt;
            bbSo.FindProperty("battleInspectorBodyText").objectReferenceValue = battleModalBodyTxt;
            bbSo.FindProperty("modalPlayerGuildIcon").objectReferenceValue = modalPlayerIcon;
            bbSo.FindProperty("modalPlayerDetailsText").objectReferenceValue = modalPlayerDetails;
            bbSo.FindProperty("modalOpponentGuildIcon").objectReferenceValue = modalOppIcon;
            bbSo.FindProperty("modalOpponentDetailsText").objectReferenceValue = modalOppDetails;
            bbSo.FindProperty("modalTerrainBannerImage").objectReferenceValue = modalTerrainImg;
            bbSo.FindProperty("modalTerrainDetailsText").objectReferenceValue = modalTerrainDetails;
            bbSo.FindProperty("topLeaveQuickButton").objectReferenceValue = battleTopLeaveBtn;
            bbSo.FindProperty("resumeBattleButton").objectReferenceValue = resumeBattleBtn;
            bbSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            bbSo.FindProperty("pauseButtonText").objectReferenceValue = pauseBtnTxt;
            bbSo.FindProperty("openArControlsButton").objectReferenceValue = openArFromSettingsBtn;
            bbSo.FindProperty("reduceFlashingButton").objectReferenceValue = reduceFlashingBtn;
            bbSo.FindProperty("reduceFlashingButtonText").objectReferenceValue = reduceFlashingBtnTxt;
            bbSo.FindProperty("textSpeedButton").objectReferenceValue = textSpeedBtn;
            bbSo.FindProperty("textSpeedButtonText").objectReferenceValue = textSpeedBtnTxt;
            bbSo.FindProperty("rematchQuickButton").objectReferenceValue = rematchQuickBtn;
            bbSo.FindProperty("leaveBattleButton").objectReferenceValue = leaveBattleBtn;
            bbSo.FindProperty("leaveConfirmGroup").objectReferenceValue = leaveConfirmGroup;
            bbSo.FindProperty("confirmLeaveButton").objectReferenceValue = confirmLeaveBtn;
            bbSo.FindProperty("cancelLeaveButton").objectReferenceValue = cancelLeaveBtn;
            bbSo.FindProperty("closeLeaveConfirmButton").objectReferenceValue = closeLeaveConfirmBtn;
            bbSo.ApplyModifiedPropertiesWithoutUndo();

            var sfbLinkSo = new SerializedObject(setupFantasyBridge);
            sfbLinkSo.FindProperty("battleHudBridge").objectReferenceValue = battleBridge;
            sfbLinkSo.ApplyModifiedPropertiesWithoutUndo();

            if (setupCompassBtn != null && arPopoverRoot != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(
                    setupCompassBtn.onClick,
                    battleBridge.ToggleArPopover);
            }

            // 6. Wire AAOHFantasyResponsiveLayout cleanly
            var rlSo = new SerializedObject(responsiveLayout);
            rlSo.FindProperty("rootRect").objectReferenceValue = safeRt;
            rlSo.FindProperty("topHudStrip").objectReferenceValue = battleTopStripRt;
            rlSo.FindProperty("setupTopBarRect").objectReferenceValue = setupTopBarRt;
            rlSo.FindProperty("setupSettingsModalRect").objectReferenceValue = setupSettingsModalRt;
            rlSo.FindProperty("battleSettingsModalRect").objectReferenceValue = battleSettingsModalRt;
            rlSo.FindProperty("leaveConfirmModalRect").objectReferenceValue = leaveConfirmModalRt;
            rlSo.FindProperty("quickSetupNavBarRect").objectReferenceValue = quickNavBarRt;
            rlSo.FindProperty("setupSpellDockRect").objectReferenceValue = setupDockRt;
            rlSo.FindProperty("bottomSpellDockRect").objectReferenceValue = bottomDockRt;
            rlSo.FindProperty("bottomBattleLogRect").objectReferenceValue = bottomLogRt;
            rlSo.FindProperty("setupDetailCardRect").objectReferenceValue = setupDetailCardRt;
            rlSo.FindProperty("tooltipDetailCardRect").objectReferenceValue = tooltipCardRt;
            rlSo.FindProperty("spellTrackLayout").objectReferenceValue = battleTrackLayout;
            rlSo.FindProperty("previewTrackLayout").objectReferenceValue = previewTrackLayout;
            rlSo.ApplyModifiedPropertiesWithoutUndo();

            hudPanelRt.gameObject.SetActive(false);

            ctx.SetupUi = setupUi;
            ctx.BattleHud = battleHud;
            ctx.BattleLogPanel = battleLogPanel;
            ctx.BattleLogConfig = battleLogConfig;
            ctx.ArenaHudBridge = arenaHudBridge;
            ctx.SetupFantasyBridge = setupFantasyBridge;
            ctx.BattleFantasyBridge = battleBridge;
            return ctx;
        }

        private static PreBattleSetupUI BuildFantasyPreBattleSetupPanel(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            CombatConfigSO combatConfig,
            SpellDatabaseSO spellDatabase,
            CombatPathConfigSO pathConfig,
            List<GuildSO> guilds,
            List<TerrainSO> terrains,
            out AAOHSetupFantasyBridge setupFantasyBridge,
            out RectTransform setupTopBarRt,
            out RectTransform setupSettingsModalRt,
            out RectTransform quickNavBarRt,
            out RectTransform setupDockRt,
            out RectTransform centerCardRt,
            out HorizontalLayoutGroup previewTrackLayout,
            out Button setupCompassBtn)
        {
            RectTransform setupRt = CreatePanelRect("PreBattleSetupPanel", parent);
            var canvasGroup = setupRt.gameObject.AddComponent<CanvasGroup>();
            var setupUi = setupRt.gameObject.AddComponent<PreBattleSetupUI>();
            setupFantasyBridge = setupRt.gameObject.AddComponent<AAOHSetupFantasyBridge>();

            // A. TOP BAR
            var topBarGo = CreateUiChild("SetupTopBar", setupRt);
            setupTopBarRt = topBarGo.GetComponent<RectTransform>();
            setupTopBarRt.anchorMin = new Vector2(0f, 1f);
            setupTopBarRt.anchorMax = new Vector2(1f, 1f);
            setupTopBarRt.pivot = new Vector2(0.5f, 1f);
            setupTopBarRt.anchoredPosition = Vector2.zero;
            setupTopBarRt.sizeDelta = new Vector2(0f, 118f);

            BuildTopLeftPlayerBadge(
                setupTopBarRt, "SetupTopLeftBadge", chrome, font,
                out Image topPlayerIcon,
                out TMP_Text topPlayerName,
                out Image topHpFill,
                out TMP_Text topHpTxt,
                out Image topEnFill,
                out TMP_Text topEnTxt);

            TMP_Text topStatusTxt = BuildTopCenterHexBanner(setupTopBarRt, "SetupStatusHexBanner", chrome, font, "AR DUEL READY");

            BuildTopRightMedallionButtons(
                setupTopBarRt, "SetupTopRightButtons", chrome, font,
                includeQuickLeaveButton: false,
                out setupCompassBtn,
                out Button setupGearBtn,
                out _);

            // B. COMPACT SELECTED SPELL DETAIL CARD (Clean height, optional dismiss, sits ABOVE Quick Nav Bar!)
            var centerCardGo = CreateUiChild("SetupSelectedSpellCard", setupRt, typeof(Image));
            centerCardRt = centerCardGo.GetComponent<RectTransform>();
            centerCardRt.anchorMin = new Vector2(0.5f, 0f);
            centerCardRt.anchorMax = new Vector2(0.5f, 0f);
            centerCardRt.pivot = new Vector2(0.5f, 0f);
            centerCardRt.anchoredPosition = new Vector2(0f, 326f);
            centerCardRt.sizeDelta = new Vector2(440f, 316f);
            var centerBg = centerCardGo.GetComponent<Image>();
            centerBg.sprite = chrome.DetailCardFrame;
            centerBg.type = Image.Type.Sliced;
            centerBg.color = Color.white;
            centerBg.raycastTarget = true;

            Button dismissSpellCardBtn = BuildSmallChromeButton(
                "DismissSpellCardButton", centerCardRt, chrome.DiamondButtonFrame, font, "X", MutedSlateTextColor, 34f, 34f);
            var dscRt = dismissSpellCardBtn.GetComponent<RectTransform>();
            dscRt.anchorMin = new Vector2(1f, 1f);
            dscRt.anchorMax = new Vector2(1f, 1f);
            dscRt.pivot = new Vector2(1f, 1f);
            dscRt.anchoredPosition = new Vector2(-10f, -10f);

            var iconHolderGo = CreateUiChild("CenterSpellIconFrame", centerCardRt, typeof(Image));
            var iconHolderRt = iconHolderGo.GetComponent<RectTransform>();
            iconHolderRt.anchorMin = new Vector2(0.5f, 1f);
            iconHolderRt.anchorMax = new Vector2(0.5f, 1f);
            iconHolderRt.pivot = new Vector2(0.5f, 0.5f);
            iconHolderRt.anchoredPosition = new Vector2(0f, -4f);
            iconHolderRt.sizeDelta = new Vector2(88f, 88f);
            var holderBg = iconHolderGo.GetComponent<Image>();
            holderBg.sprite = chrome.SpellCardFrame;
            holderBg.type = Image.Type.Sliced;
            holderBg.raycastTarget = false;

            var centerAccentGo = CreateUiChild("CenterSpellAccentBar", iconHolderRt, typeof(Image));
            var cAccRt = centerAccentGo.GetComponent<RectTransform>();
            cAccRt.anchorMin = new Vector2(0.08f, 1f);
            cAccRt.anchorMax = new Vector2(0.92f, 1f);
            cAccRt.pivot = new Vector2(0.5f, 1f);
            cAccRt.anchoredPosition = new Vector2(0f, -5f);
            cAccRt.sizeDelta = new Vector2(0f, 5f);
            var centerSpellAccentBar = centerAccentGo.GetComponent<Image>();
            centerSpellAccentBar.raycastTarget = false;

            var centerIconGo = CreateUiChild("CenterSpellIcon", iconHolderRt, typeof(Image));
            StretchFull(centerIconGo, 9f);
            var centerSpellIcon = centerIconGo.GetComponent<Image>();
            centerSpellIcon.preserveAspect = true;
            centerSpellIcon.raycastTarget = false;

            var detailBodyGo = CreateUiChild("DetailCardBody", centerCardRt, typeof(VerticalLayoutGroup));
            var detailBodyRt = detailBodyGo.GetComponent<RectTransform>();
            detailBodyRt.anchorMin = Vector2.zero;
            detailBodyRt.anchorMax = Vector2.one;
            detailBodyRt.offsetMin = new Vector2(24f, 16f);
            detailBodyRt.offsetMax = new Vector2(-24f, -52f);
            var detailVlg = detailBodyGo.GetComponent<VerticalLayoutGroup>();
            detailVlg.spacing = 6f;
            detailVlg.childControlWidth = true;
            detailVlg.childControlHeight = true;
            detailVlg.childForceExpandHeight = false;

            TMP_Text centerSpellName = CreateLabel("CenterSpellName", detailBodyRt, font, "ELECTRIC BULLET", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            centerSpellName.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            centerSpellName.enableAutoSizing = true;
            centerSpellName.fontSizeMin = 14f;
            centerSpellName.fontSizeMax = 22f;

            TMP_Text centerSpellDesc = CreateLabel("CenterSpellDescription", detailBodyRt, font, "0 CD poke; +10% Crit Chance.", 15f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            centerSpellDesc.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            centerSpellDesc.enableAutoSizing = true;
            centerSpellDesc.fontSizeMin = 12f;
            centerSpellDesc.fontSizeMax = 15f;

            BuildIconStatRow("CenterCostRow", detailBodyRt, chrome.OrbIcon, font, "Cost: 15 EN", out TMP_Text centerCostTxt);
            BuildIconStatRow("CenterCooldownRow", detailBodyRt, chrome.HourglassIcon, font, "Cooldown: None", out TMP_Text centerCdTxt);
            TMP_Text centerPowerTxt = CreateLabel("CenterPowerText", detailBodyRt, font, "Power: 85 DMG", 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            centerPowerTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            TMP_Text battleBeginCaption = CreateLabel("VsOpponentCaption", detailBodyRt, font, "VS AQUA", 13f, FontStyles.Bold, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            battleBeginCaption.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
            centerCardGo.SetActive(false);

            // C. ALWAYS-VISIBLE QUICK GUILD SHOWCASE + START BATTLE / SETTINGS BAR (Any Aspect!)
            BuildQuickSetupNavigationBar(
                setupRt, chrome, font,
                out quickNavBarRt,
                out Image quickGuildIconImg,
                out TMP_Text quickGuildNameTxt,
                out TMP_Text quickGuildTraitTxt,
                out Image quickGuildUnderlineImg,
                out Button quickPrevGuildBtn,
                out Button quickNextGuildBtn,
                out Button quickOpenSettingsBtn,
                out Button quickStartBattleBtn);

            // D. BOTTOM HORIZONTALLY SCROLLABLE PREVIEW SPELL DOCK
            SpellBarController previewSpellBar = BuildHorizontalSpellDock(
                setupRt,
                "SetupSpellPreviewDock",
                chrome,
                font,
                spellSlotPrefab,
                interactiveCanvas: false,
                overrideSorting: false,
                sortingOrder: 0,
                out setupDockRt,
                out previewTrackLayout);

            // E. LARGE CENTERED SETTINGS & MATCH CONFIGURATION MODAL (Opened via Settings Button!)
            var dimmerGo = CreateUiChild("SetupModalBackdrop", setupRt, typeof(Image), typeof(Button));
            StretchFull(dimmerGo, 0f);
            var dimmerImg = dimmerGo.GetComponent<Image>();
            dimmerImg.color = new Color(0.02f, 0.04f, 0.07f, 0.64f);
            dimmerImg.raycastTarget = true;
            var backdropCloseBtn = dimmerGo.GetComponent<Button>();
            backdropCloseBtn.transition = Selectable.Transition.None;

            var modalGo = CreateUiChild("SetupSettingsModal", setupRt, typeof(Image));
            setupSettingsModalRt = modalGo.GetComponent<RectTransform>();
            setupSettingsModalRt.anchorMin = new Vector2(0.5f, 0.5f);
            setupSettingsModalRt.anchorMax = new Vector2(0.5f, 0.5f);
            setupSettingsModalRt.pivot = new Vector2(0.5f, 0.5f);
            setupSettingsModalRt.anchoredPosition = new Vector2(0f, 0f);
            setupSettingsModalRt.sizeDelta = new Vector2(1280f, 740f);
            var modalBg = modalGo.GetComponent<Image>();
            modalBg.sprite = chrome.ObsidianPanelFrame;
            modalBg.type = Image.Type.Sliced;
            modalBg.raycastTarget = true;

            var crestGo = CreateUiChild("ModalStarCrest", setupSettingsModalRt, typeof(Image));
            var crestRt = crestGo.GetComponent<RectTransform>();
            crestRt.anchorMin = new Vector2(0.5f, 1f);
            crestRt.anchorMax = new Vector2(0.5f, 1f);
            crestRt.pivot = new Vector2(0.5f, 0.5f);
            crestRt.anchoredPosition = new Vector2(0f, -2f);
            crestRt.sizeDelta = new Vector2(104f, 66f);
            var crestImg = crestGo.GetComponent<Image>();
            crestImg.sprite = chrome.StarCrestMedallion;
            crestImg.raycastTarget = false;

            // Modal Header Strip + Thin Gold Hairline Rule
            var modalHeaderGo = CreateUiChild("ModalHeader", setupSettingsModalRt);
            var mhRt = modalHeaderGo.GetComponent<RectTransform>();
            mhRt.anchorMin = new Vector2(0f, 1f);
            mhRt.anchorMax = new Vector2(1f, 1f);
            mhRt.pivot = new Vector2(0.5f, 1f);
            mhRt.offsetMin = new Vector2(28f, -72f);
            mhRt.offsetMax = new Vector2(-28f, -14f);

            var mhIconGo = CreateUiChild("ModalHeaderIcon", mhRt, typeof(Image));
            var mhiRt = mhIconGo.GetComponent<RectTransform>();
            mhiRt.anchorMin = new Vector2(0f, 0.5f);
            mhiRt.anchorMax = new Vector2(0f, 0.5f);
            mhiRt.pivot = new Vector2(0f, 0.5f);
            mhiRt.sizeDelta = new Vector2(28f, 28f);
            mhiRt.anchoredPosition = Vector2.zero;
            var mhiImg = mhIconGo.GetComponent<Image>();
            mhiImg.sprite = chrome.CompassIcon;
            mhiImg.preserveAspect = true;
            mhiImg.raycastTarget = false;

            TMP_Text modalTitleTxt = CreateLabel("ModalTitle", mhRt, font, "ARENA & MATCH SETTINGS", 25f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var mtRt = modalTitleTxt.rectTransform;
            mtRt.anchorMin = new Vector2(0f, 0f);
            mtRt.anchorMax = new Vector2(0.84f, 1f);
            mtRt.offsetMin = new Vector2(38f, 0f);
            mtRt.offsetMax = Vector2.zero;
            modalTitleTxt.enableAutoSizing = true;
            modalTitleTxt.fontSizeMin = 17f;
            modalTitleTxt.fontSizeMax = 26f;

            Button closeInspectorBtn = BuildSmallChromeButton("CloseSettingsButton", mhRt, chrome.DiamondButtonFrame, font, "X", MutedSlateTextColor, 48f, 48f);
            var clRt = closeInspectorBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(1f, 0.5f);
            clRt.anchorMax = new Vector2(1f, 0.5f);
            clRt.pivot = new Vector2(1f, 0.5f);
            clRt.anchoredPosition = Vector2.zero;

            var ruleGo = CreateUiChild("ModalHeaderGoldRule", setupSettingsModalRt, typeof(Image));
            var ruleRt = ruleGo.GetComponent<RectTransform>();
            ruleRt.anchorMin = new Vector2(0f, 1f);
            ruleRt.anchorMax = new Vector2(1f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 1f);
            ruleRt.offsetMin = new Vector2(28f, -76f);
            ruleRt.offsetMax = new Vector2(-28f, -74f);
            var ruleImg = ruleGo.GetComponent<Image>();
            ruleImg.color = new Color(0.84f, 0.68f, 0.34f, 0.45f);
            ruleImg.raycastTarget = false;

            // Vertical ScrollRect Body with RectMask2D + Visible Gold Scrollbar (zero overlap, buttery scroll)
            var scrollGo = CreateUiChild("ModalScrollBody", setupSettingsModalRt, typeof(ScrollRect));
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(24f, 96f);
            scrollRt.offsetMax = new Vector2(-24f, -82f);

            var vpGo = CreateUiChild("Viewport", scrollRt, typeof(Image), typeof(RectMask2D));
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = new Vector2(-18f, 0f);
            var vpImg = vpGo.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.004f);
            vpImg.raycastTarget = true;
            vpGo.GetComponent<RectMask2D>().padding = new Vector4(0f, 2f, 0f, 2f);

            var sbGo = CreateUiChild("ModalScrollbar", scrollRt, typeof(Image), typeof(Scrollbar));
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-12f, 4f);
            sbRt.offsetMax = new Vector2(-2f, -4f);
            var sbTrackImg = sbGo.GetComponent<Image>();
            sbTrackImg.sprite = chrome.BarTrack;
            sbTrackImg.type = Image.Type.Sliced;
            sbTrackImg.color = new Color(0.28f, 0.32f, 0.40f, 0.65f);

            var sbSlideGo = CreateUiChild("SlidingArea", sbRt);
            StretchFull(sbSlideGo, 1f);
            var sbHandleGo = CreateUiChild("Handle", sbSlideGo.transform, typeof(Image));
            StretchFull(sbHandleGo, 0f);
            var sbHandleImg = sbHandleGo.GetComponent<Image>();
            sbHandleImg.sprite = chrome.BarFill;
            sbHandleImg.type = Image.Type.Sliced;
            sbHandleImg.color = new Color(0.86f, 0.70f, 0.34f, 0.92f);

            var modalScrollbar = sbGo.GetComponent<Scrollbar>();
            modalScrollbar.direction = Scrollbar.Direction.BottomToTop;
            modalScrollbar.targetGraphic = sbHandleImg;
            modalScrollbar.handleRect = sbHandleGo.GetComponent<RectTransform>();

            var bodyContentGo = CreateUiChild("Content", vpGo.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var bcRt = bodyContentGo.GetComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0f, 1f);
            bcRt.anchorMax = new Vector2(1f, 1f);
            bcRt.pivot = new Vector2(0.5f, 1f);
            bcRt.anchoredPosition = Vector2.zero;
            bcRt.sizeDelta = new Vector2(0f, 700f);

            var bodyVlg = bodyContentGo.GetComponent<VerticalLayoutGroup>();
            bodyVlg.padding = new RectOffset(4, 8, 4, 12);
            bodyVlg.spacing = 12f;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = true;
            bodyVlg.childForceExpandWidth = true;
            bodyVlg.childForceExpandHeight = false;

            var bcFitter = bodyContentGo.GetComponent<ContentSizeFitter>();
            bcFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            bcFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var modalScroll = scrollGo.GetComponent<ScrollRect>();
            modalScroll.horizontal = false;
            modalScroll.vertical = true;
            modalScroll.movementType = ScrollRect.MovementType.Elastic;
            modalScroll.elasticity = 0.08f;
            modalScroll.inertia = true;
            modalScroll.decelerationRate = 0.135f;
            modalScroll.scrollSensitivity = 48f;
            modalScroll.viewport = vpRt;
            modalScroll.content = bcRt;
            modalScroll.verticalScrollbar = modalScrollbar;
            modalScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // --- Modal Section 1: GUILD SELECTION SHOWCASE CARD ---
            var guildCardGo = CreateUiChild("GuildSelectionCard", bcRt, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            guildCardGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var guildCardImg = guildCardGo.GetComponent<Image>();
            guildCardImg.sprite = chrome.BtnRoyalSlate;
            guildCardImg.type = Image.Type.Sliced;
            guildCardImg.color = Color.white;
            guildCardImg.raycastTarget = false;
            var gcHlg = guildCardGo.GetComponent<HorizontalLayoutGroup>();
            gcHlg.padding = new RectOffset(14, 14, 14, 14);
            gcHlg.spacing = 14f;
            gcHlg.childAlignment = TextAnchor.MiddleCenter;
            gcHlg.childControlWidth = true;
            gcHlg.childControlHeight = true;
            gcHlg.childForceExpandWidth = false;
            gcHlg.childForceExpandHeight = false;

            Button prevGuildBtn = BuildFixedChromeButton("PrevGuildButton", guildCardGo.transform, chrome.DiamondButtonFrame, font, "<", GoldTextColor, 56f, 60f);

            BuildFixedSquareEmblemSlot("ModalGuildEmblemBox", guildCardGo.transform, chrome, 102f, out Image guildIconImg, out Image guildAccentImg);

            var guildInfoCol = CreateUiChild("GuildDetailsColumn", guildCardGo.transform, typeof(VerticalLayoutGroup));
            var giLe = guildInfoCol.AddComponent<LayoutElement>();
            giLe.minWidth = 220f;
            giLe.flexibleWidth = 1f;
            var giVlg = guildInfoCol.GetComponent<VerticalLayoutGroup>();
            giVlg.spacing = 6f;
            giVlg.childControlWidth = true;
            giVlg.childControlHeight = true;
            giVlg.childForceExpandHeight = false;

            var guildHeaderStrip = CreateUiChild("GuildTitleRow", guildInfoCol.transform, typeof(HorizontalLayoutGroup));
            var ghsLe = guildHeaderStrip.AddComponent<LayoutElement>();
            ghsLe.minHeight = 36f;
            ghsLe.preferredHeight = 36f;
            var ghsHlg = guildHeaderStrip.GetComponent<HorizontalLayoutGroup>();
            ghsHlg.spacing = 10f;
            ghsHlg.childAlignment = TextAnchor.MiddleLeft;
            ghsHlg.childControlWidth = true;
            ghsHlg.childControlHeight = true;
            ghsHlg.childForceExpandWidth = false;

            TMP_Text guildNameTxt = CreateLabel("GuildNameText", guildHeaderStrip.transform, font, "Magma", 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left, false);
            var gnLe = guildNameTxt.gameObject.AddComponent<LayoutElement>();
            gnLe.minWidth = 120f;
            gnLe.flexibleWidth = 1f;
            guildNameTxt.enableAutoSizing = true;
            guildNameTxt.fontSizeMin = 17f;
            guildNameTxt.fontSizeMax = 26f;
            guildNameTxt.textWrappingMode = TextWrappingModes.NoWrap;

            TMP_Text inspHeaderTxt = CreateLabel("InspectorHeaderText", guildHeaderStrip.transform, font, "MAGMA • BALANCED", 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Right, false);
            var ihLe = inspHeaderTxt.gameObject.AddComponent<LayoutElement>();
            ihLe.minWidth = 140f;
            ihLe.preferredWidth = 240f;
            inspHeaderTxt.enableAutoSizing = true;
            inspHeaderTxt.fontSizeMin = 11f;
            inspHeaderTxt.fontSizeMax = 16f;

            TMP_Text guildTraitTxt = CreateLabel("GuildTraitText", guildInfoCol.transform, font, "Molten Core: +15% Fire/Earth DMG", 14f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Left, false);
            var gtLe = guildTraitTxt.gameObject.AddComponent<LayoutElement>();
            gtLe.minHeight = 44f;
            gtLe.preferredHeight = 48f;
            guildTraitTxt.enableAutoSizing = true;
            guildTraitTxt.fontSizeMin = 10.5f;
            guildTraitTxt.fontSizeMax = 14.5f;

            var affRowGo = CreateUiChild("AffinityRow", guildInfoCol.transform, typeof(HorizontalLayoutGroup));
            var affLe = affRowGo.AddComponent<LayoutElement>();
            affLe.minHeight = 38f;
            affLe.preferredHeight = 38f;
            var affHlg = affRowGo.GetComponent<HorizontalLayoutGroup>();
            affHlg.spacing = 10f;
            affHlg.childAlignment = TextAnchor.MiddleLeft;
            affHlg.childControlWidth = true;
            affHlg.childControlHeight = true;
            affHlg.childForceExpandWidth = false;
            affHlg.childForceExpandHeight = false;

            TMP_Text affLbl = CreateLabel("AffinitiesLbl", affRowGo.transform, font, "AFFINITIES:", 13.5f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var affLblLe = affLbl.gameObject.AddComponent<LayoutElement>();
            affLblLe.minWidth = 96f;
            affLblLe.preferredWidth = 96f;
            affLblLe.preferredHeight = 34f;
            affLbl.textWrappingMode = TextWrappingModes.NoWrap;

            var affRings = new Image[3];
            var affCodes = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var badgeGo = CreateUiChild($"AffinityMedallion_{i}", affRowGo.transform, typeof(Image));
                badgeGo.GetComponent<RectTransform>().sizeDelta = new Vector2(84f, 34f);
                var bLe = badgeGo.AddComponent<LayoutElement>();
                bLe.minWidth = 74f;
                bLe.preferredWidth = 84f;
                bLe.preferredHeight = 34f;
                var darkFill = badgeGo.GetComponent<Image>();
                darkFill.sprite = chrome.TopBadgeBacking;
                darkFill.type = Image.Type.Sliced;
                darkFill.color = new Color(0.08f, 0.11f, 0.16f, 0.96f);
                darkFill.raycastTarget = false;

                var borderGo = CreateUiChild("ElementRim", badgeGo.transform, typeof(Image));
                StretchFull(borderGo, 0f);
                var rimImg = borderGo.GetComponent<Image>();
                rimImg.sprite = chrome.SpellCardBorder;
                rimImg.type = Image.Type.Sliced;
                rimImg.color = new Color(0.22f, 0.72f, 0.98f, 1f);
                rimImg.raycastTarget = false;

                TMP_Text codeTxt = CreateLabel("Code", badgeGo.transform, font, "WTR", 14f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
                StretchFull(codeTxt.gameObject, 4f);
                codeTxt.enableAutoSizing = true;
                codeTxt.fontSizeMin = 11f;
                codeTxt.fontSizeMax = 14f;
                codeTxt.textWrappingMode = TextWrappingModes.NoWrap;
                affRings[i] = rimImg;
                affCodes[i] = codeTxt;
            }

            Button nextGuildBtn = BuildFixedChromeButton("NextGuildButton", guildCardGo.transform, chrome.DiamondButtonFrame, font, ">", GoldTextColor, 56f, 60f);

            // --- Modal Section 2: COMBAT PATH & REAL COMPUTED STATS ---
            var statsCardGo = CreateUiChild("PathAndStatsCard", bcRt, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            statsCardGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var statsCardBg = statsCardGo.GetComponent<Image>();
            statsCardBg.sprite = chrome.BtnRoyalSlate;
            statsCardBg.type = Image.Type.Sliced;
            statsCardBg.color = Color.white;
            statsCardBg.raycastTarget = false;
            var scVlg = statsCardGo.GetComponent<VerticalLayoutGroup>();
            scVlg.padding = new RectOffset(16, 16, 12, 14);
            scVlg.spacing = 10f;
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandHeight = false;

            TMP_Text pathSectionLbl = CreateLabel("PathSectionHeader", statsCardGo.transform, font, "COMBAT PATH & DUELIST VITALS", 12.5f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            pathSectionLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            var pathRowGo = CreateUiChild("PathSelectorRow", statsCardGo.transform, typeof(HorizontalLayoutGroup));
            var prLe = pathRowGo.AddComponent<LayoutElement>();
            prLe.minHeight = 50f;
            prLe.preferredHeight = 50f;
            var pathHlg = pathRowGo.GetComponent<HorizontalLayoutGroup>();
            pathHlg.spacing = 10f;
            pathHlg.childControlWidth = true;
            pathHlg.childControlHeight = true;
            pathHlg.childForceExpandWidth = true;

            Button aggrPathBtn = BuildFlatChromePill("AggressivePathButton", pathRowGo.transform, chrome.BtnRoyalSlate, font, "AGGRESSIVE", 15f, 50f);
            Button balPathBtn = BuildFlatChromePill("BalancedPathButton", pathRowGo.transform, chrome.BtnRoyalSlate, font, "BALANCED", 15f, 50f);
            Button defPathBtn = BuildFlatChromePill("DefensivePathButton", pathRowGo.transform, chrome.BtnRoyalSlate, font, "DEFENSIVE", 15f, 50f);

            TMP_Text pathDescTxt = CreateLabel("PathDescriptionText", statsCardGo.transform, font, "+5% Max HP, +5% ATK, +5% DEF, +5 EN/turn", 13.5f, FontStyles.Italic, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            var pdLe = pathDescTxt.gameObject.AddComponent<LayoutElement>();
            pdLe.minHeight = 22f;
            pdLe.preferredHeight = 24f;
            pathDescTxt.enableAutoSizing = true;
            pathDescTxt.fontSizeMin = 10.5f;
            pathDescTxt.fontSizeMax = 14f;

            // Fixed-prefix + Flexible-track resource bars (NEVER squash or overlap!)
            var barsRowGo = CreateUiChild("ResourceBarsRow", statsCardGo.transform, typeof(HorizontalLayoutGroup));
            var brLe = barsRowGo.AddComponent<LayoutElement>();
            brLe.minHeight = 28f;
            brLe.preferredHeight = 28f;
            var brHlg = barsRowGo.GetComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 16f;
            brHlg.childControlWidth = true;
            brHlg.childControlHeight = true;
            brHlg.childForceExpandWidth = true;

            BuildInspectorResourceBar("InspectorHpBar", barsRowGo.transform, chrome, font, "HP:", HpBarEmeraldColor, out Image inspHpFill, out TMP_Text inspHpTxt);
            BuildInspectorResourceBar("InspectorEnBar", barsRowGo.transform, chrome, font, "EN:", EnBarCyanColor, out Image inspEnFill, out TMP_Text inspEnTxt);

            var statsNumsRow = CreateUiChild("StatsNumbersRow", statsCardGo.transform, typeof(HorizontalLayoutGroup));
            var snLe = statsNumsRow.AddComponent<LayoutElement>();
            snLe.minHeight = 42f;
            snLe.preferredHeight = 44f;
            var snHlg = statsNumsRow.GetComponent<HorizontalLayoutGroup>();
            snHlg.spacing = 16f;
            snHlg.childControlWidth = true;
            snHlg.childControlHeight = true;
            snHlg.childForceExpandWidth = true;

            TMP_Text statsLeftTxt = CreateLabel("StatsLeftText", statsNumsRow.transform, font, "ATK: 105   •   SPD: 100", 15f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            TMP_Text statsRightTxt = CreateLabel("StatsRightText", statsNumsRow.transform, font, "DEF: 52   •   CRIT: 10%", 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);

            // --- Modal Section 3: ARENA TERRAIN ---
            var arenaCardGo = CreateUiChild("ArenaTerrainCard", bcRt, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            arenaCardGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var arenaCardBg = arenaCardGo.GetComponent<Image>();
            arenaCardBg.sprite = chrome.BtnRoyalSlate;
            arenaCardBg.type = Image.Type.Sliced;
            arenaCardBg.color = Color.white;
            arenaCardBg.raycastTarget = false;
            var acHlg = arenaCardGo.GetComponent<HorizontalLayoutGroup>();
            acHlg.padding = new RectOffset(14, 14, 14, 14);
            acHlg.spacing = 14f;
            acHlg.childAlignment = TextAnchor.MiddleCenter;
            acHlg.childControlWidth = true;
            acHlg.childControlHeight = true;
            acHlg.childForceExpandWidth = false;
            acHlg.childForceExpandHeight = false;

            Button prevTerrBtn = BuildFixedChromeButton("PrevTerrainButton", arenaCardGo.transform, chrome.DiamondButtonFrame, font, "<", GoldTextColor, 54f, 60f);

            var terrFrameGo = CreateUiChild("TerrainBannerFrame", arenaCardGo.transform, typeof(Image));
            var tfLe = terrFrameGo.AddComponent<LayoutElement>();
            tfLe.minWidth = 180f;
            tfLe.preferredWidth = 216f;
            tfLe.minHeight = 108f;
            tfLe.preferredHeight = 112f;
            var tfImg = terrFrameGo.GetComponent<Image>();
            tfImg.sprite = chrome.DetailCardFrame;
            tfImg.type = Image.Type.Sliced;
            tfImg.raycastTarget = false;

            var terrThumbGo = CreateUiChild("TerrainBanner", terrFrameGo.transform, typeof(Image));
            StretchFull(terrThumbGo, 5f);
            var terrainThumbImg = terrThumbGo.GetComponent<Image>();
            terrainThumbImg.preserveAspect = true;
            terrainThumbImg.raycastTarget = false;

            var terrTextCol = CreateUiChild("TerrainTextCol", arenaCardGo.transform, typeof(VerticalLayoutGroup));
            var ttcLe = terrTextCol.AddComponent<LayoutElement>();
            ttcLe.minWidth = 180f;
            ttcLe.flexibleWidth = 1f;
            var ttVlg = terrTextCol.GetComponent<VerticalLayoutGroup>();
            ttVlg.spacing = 6f;
            ttVlg.childControlWidth = true;
            ttVlg.childControlHeight = true;
            ttVlg.childForceExpandHeight = false;

            TMP_Text terrNameTxt = CreateLabel("TerrainNameText", terrTextCol.transform, font, "Volcanic Ruins", 21f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            terrNameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            TMP_Text terrModTxt = CreateLabel("TerrainModifiersText", terrTextCol.transform, font, "+20% Magma | -15% Aqua", 14f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Left, false);
            var tmLe = terrModTxt.gameObject.AddComponent<LayoutElement>();
            tmLe.minHeight = 64f;
            tmLe.preferredHeight = 74f;
            terrModTxt.enableAutoSizing = true;
            terrModTxt.fontSizeMin = 11f;
            terrModTxt.fontSizeMax = 14.5f;

            Button nextTerrBtn = BuildFixedChromeButton("NextTerrainButton", arenaCardGo.transform, chrome.DiamondButtonFrame, font, ">", GoldTextColor, 54f, 60f);

            // --- Modal Section 4: OPPONENT & MATCH FORMAT ---
            var enemyModeGo = CreateUiChild("OpponentAndModeCard", bcRt, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            enemyModeGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var emCardBg = enemyModeGo.GetComponent<Image>();
            emCardBg.sprite = chrome.BtnRoyalSlate;
            emCardBg.type = Image.Type.Sliced;
            emCardBg.color = Color.white;
            emCardBg.raycastTarget = false;
            var emHlg = enemyModeGo.GetComponent<HorizontalLayoutGroup>();
            emHlg.padding = new RectOffset(14, 14, 12, 12);
            emHlg.spacing = 12f;
            emHlg.childAlignment = TextAnchor.MiddleLeft;
            emHlg.childControlWidth = true;
            emHlg.childControlHeight = true;
            emHlg.childForceExpandWidth = false;
            emHlg.childForceExpandHeight = false;

            BuildFixedSquareEmblemSlot("ModalOpponentEmblemBox", enemyModeGo.transform, chrome, 74f, out Image modalOppIcon, out _);

            var oppTextCol = CreateUiChild("OpponentTextCol", enemyModeGo.transform, typeof(VerticalLayoutGroup));
            var otcLe = oppTextCol.AddComponent<LayoutElement>();
            otcLe.minWidth = 160f;
            otcLe.flexibleWidth = 1f;
            var otVlg = oppTextCol.GetComponent<VerticalLayoutGroup>();
            otVlg.spacing = 4f;
            otVlg.childControlWidth = true;
            otVlg.childControlHeight = true;
            otVlg.childForceExpandHeight = false;

            TMP_Text oppSummaryTxt = CreateLabel("OpponentSummaryText", oppTextCol.transform, font, "VS: Magma (Aggressive)", 18f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            oppSummaryTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            oppSummaryTxt.enableAutoSizing = true;
            oppSummaryTxt.fontSizeMin = 13f;
            oppSummaryTxt.fontSizeMax = 19f;

            TMP_Text modalOppNameTxt = CreateLabel("ModalOpponentDetail", oppTextCol.transform, font, "Magma (Aggressive)", 14f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Left, false);
            modalOppNameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            Button swapEnemyBtn = BuildFixedChromePill("SwapEnemyButton", enemyModeGo.transform, chrome.BtnRoyalSecondary, font, "SWAP ENEMY", 15f, 178f, 54f);
            Button pacingBtn = BuildFixedChromePill("SetupPacingButton", enemyModeGo.transform, chrome.BtnRoyalSlate, font, "Mode: Turn-Based", 13.5f, 226f, 54f);
            TMP_Text pacingTxt = pacingBtn.GetComponentInChildren<TMP_Text>();

            // --- Modal Section 5: SOUND SETTINGS (Audio Channels & Mutes inside Settings Modal only) ---
            BuildInlineSoundSettingsSection("SetupAudioSettings", bcRt, modalGo, chrome, font);

            // Sticky Modal Footer Row ("MAIN MENU" + "VIEW ARENA" + "START BATTLE")
            var modalFooterGo = CreateUiChild("ModalFooterRow", setupSettingsModalRt, typeof(HorizontalLayoutGroup));
            var mfRt = modalFooterGo.GetComponent<RectTransform>();
            mfRt.anchorMin = new Vector2(0f, 0f);
            mfRt.anchorMax = new Vector2(1f, 0f);
            mfRt.pivot = new Vector2(0.5f, 0f);
            mfRt.offsetMin = new Vector2(24f, 16f);
            mfRt.offsetMax = new Vector2(-24f, 84f);
            var mfHlg = modalFooterGo.GetComponent<HorizontalLayoutGroup>();
            mfHlg.spacing = 14f;
            mfHlg.childControlWidth = true;
            mfHlg.childControlHeight = true;
            mfHlg.childForceExpandWidth = false;

            Button returnMenuFooterBtn = BuildFlatChromePill("SetupMainMenuButton", modalFooterGo.transform, chrome.BtnRoyalSlate, font, "MAIN MENU", 15f, 62f);
            returnMenuFooterBtn.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0.42f;

            Button viewArenaFooterBtn = BuildFlatChromePill("ViewArenaButton", modalFooterGo.transform, chrome.BtnRoyalSlate, font, "VIEW ARENA", 15f, 62f);
            viewArenaFooterBtn.gameObject.GetComponent<LayoutElement>().flexibleWidth = 0.45f;

            Button startBattleBtn = BuildSlicedButton("StartBattleButton", modalFooterGo.transform, chrome.BtnRoyalPrimary, font, "START BATTLE", 21f, Color.white, 66f);
            startBattleBtn.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Wire PreBattleSetupUI SerializedFields
            var setupSo = new SerializedObject(setupUi);
            setupSo.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
            setupSo.FindProperty("combatConfig").objectReferenceValue = combatConfig;
            setupSo.FindProperty("spellDatabase").objectReferenceValue = spellDatabase;
            setupSo.FindProperty("pathConfig").objectReferenceValue = pathConfig;
            SerializedProperty guildsProp = setupSo.FindProperty("guilds");
            guildsProp.arraySize = guilds.Count;
            for (int i = 0; i < guilds.Count; i++)
            {
                guildsProp.GetArrayElementAtIndex(i).objectReferenceValue = guilds[i];
            }
            SerializedProperty terrainsProp = setupSo.FindProperty("terrains");
            terrainsProp.arraySize = terrains.Count;
            for (int i = 0; i < terrains.Count; i++)
            {
                terrainsProp.GetArrayElementAtIndex(i).objectReferenceValue = terrains[i];
            }
            setupSo.FindProperty("previousGuildButton").objectReferenceValue = prevGuildBtn;
            setupSo.FindProperty("nextGuildButton").objectReferenceValue = nextGuildBtn;
            setupSo.FindProperty("guildIconImage").objectReferenceValue = guildIconImg;
            setupSo.FindProperty("guildAccentImage").objectReferenceValue = guildAccentImg;
            setupSo.FindProperty("guildNameText").objectReferenceValue = guildNameTxt;
            setupSo.FindProperty("guildTraitText").objectReferenceValue = guildTraitTxt;
            setupSo.FindProperty("aggressivePathButton").objectReferenceValue = aggrPathBtn;
            setupSo.FindProperty("balancedPathButton").objectReferenceValue = balPathBtn;
            setupSo.FindProperty("defensivePathButton").objectReferenceValue = defPathBtn;
            setupSo.FindProperty("pathDescriptionText").objectReferenceValue = pathDescTxt;
            setupSo.FindProperty("previousTerrainButton").objectReferenceValue = prevTerrBtn;
            setupSo.FindProperty("nextTerrainButton").objectReferenceValue = nextTerrBtn;
            setupSo.FindProperty("terrainThumbnailImage").objectReferenceValue = terrainThumbImg;
            setupSo.FindProperty("terrainNameText").objectReferenceValue = terrNameTxt;
            setupSo.FindProperty("terrainModifiersText").objectReferenceValue = terrModTxt;
            setupSo.FindProperty("cycleOpponentButton").objectReferenceValue = swapEnemyBtn;
            setupSo.FindProperty("opponentSummaryText").objectReferenceValue = oppSummaryTxt;
            setupSo.FindProperty("pacingModeButton").objectReferenceValue = pacingBtn;
            setupSo.FindProperty("pacingModeText").objectReferenceValue = pacingTxt;
            setupSo.FindProperty("loadoutPreviewBar").objectReferenceValue = previewSpellBar;
            setupSo.FindProperty("startBattleButton").objectReferenceValue = startBattleBtn;
            setupSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire AAOHSetupFantasyBridge SerializedFields
            var sfbSo = new SerializedObject(setupFantasyBridge);
            sfbSo.FindProperty("setupUI").objectReferenceValue = setupUi;
            sfbSo.FindProperty("previewSpellBar").objectReferenceValue = previewSpellBar;
            sfbSo.FindProperty("modalBackdropDimmer").objectReferenceValue = dimmerGo;
            sfbSo.FindProperty("inspectorCardRoot").objectReferenceValue = modalGo;
            sfbSo.FindProperty("toggleInspectorButton").objectReferenceValue = setupGearBtn;
            sfbSo.FindProperty("closeInspectorButton").objectReferenceValue = closeInspectorBtn;
            sfbSo.FindProperty("modalStartBattleButton").objectReferenceValue = viewArenaFooterBtn != null ? null : startBattleBtn; // startBattleBtn already calls PreBattleSetupUI; viewArena closes modal cleanly
            sfbSo.FindProperty("modalMainMenuButton").objectReferenceValue = returnMenuFooterBtn;
            sfbSo.FindProperty("backdropCloseButton").objectReferenceValue = backdropCloseBtn;
            sfbSo.FindProperty("startInspectorExpanded").boolValue = false;
            sfbSo.FindProperty("quickGuildIconImage").objectReferenceValue = quickGuildIconImg;
            sfbSo.FindProperty("quickGuildNameText").objectReferenceValue = quickGuildNameTxt;
            sfbSo.FindProperty("quickGuildTraitText").objectReferenceValue = quickGuildTraitTxt;
            sfbSo.FindProperty("quickGuildUnderlineImage").objectReferenceValue = quickGuildUnderlineImg;
            sfbSo.FindProperty("quickPrevGuildButton").objectReferenceValue = quickPrevGuildBtn;
            sfbSo.FindProperty("quickNextGuildButton").objectReferenceValue = quickNextGuildBtn;
            sfbSo.FindProperty("quickOpenSettingsButton").objectReferenceValue = quickOpenSettingsBtn;
            sfbSo.FindProperty("quickStartBattleButton").objectReferenceValue = quickStartBattleBtn;
            sfbSo.FindProperty("topPlayerEmblemImage").objectReferenceValue = topPlayerIcon;
            sfbSo.FindProperty("topPlayerNameText").objectReferenceValue = topPlayerName;
            sfbSo.FindProperty("topPlayerHpFill").objectReferenceValue = topHpFill;
            sfbSo.FindProperty("topPlayerHpText").objectReferenceValue = topHpTxt;
            sfbSo.FindProperty("topPlayerEnFill").objectReferenceValue = topEnFill;
            sfbSo.FindProperty("topPlayerEnText").objectReferenceValue = topEnTxt;
            sfbSo.FindProperty("topStatusBannerText").objectReferenceValue = topStatusTxt;
            sfbSo.FindProperty("inspectorHeaderText").objectReferenceValue = inspHeaderTxt;
            sfbSo.FindProperty("inspectorSubheaderText").objectReferenceValue = guildTraitTxt;
            sfbSo.FindProperty("inspectorHpFill").objectReferenceValue = inspHpFill;
            sfbSo.FindProperty("inspectorHpText").objectReferenceValue = inspHpTxt;
            sfbSo.FindProperty("inspectorEnFill").objectReferenceValue = inspEnFill;
            sfbSo.FindProperty("inspectorEnText").objectReferenceValue = inspEnTxt;
            SerializedProperty affRingProp = sfbSo.FindProperty("affinityRingImages");
            affRingProp.arraySize = affRings.Length;
            SerializedProperty affCodeProp = sfbSo.FindProperty("affinityCodeTexts");
            affCodeProp.arraySize = affCodes.Length;
            for (int i = 0; i < affRings.Length; i++)
            {
                affRingProp.GetArrayElementAtIndex(i).objectReferenceValue = affRings[i];
                affCodeProp.GetArrayElementAtIndex(i).objectReferenceValue = affCodes[i];
            }
            sfbSo.FindProperty("inspectorStatsLeftText").objectReferenceValue = statsLeftTxt;
            sfbSo.FindProperty("inspectorStatsRightText").objectReferenceValue = statsRightTxt;
            sfbSo.FindProperty("modalOpponentIconImage").objectReferenceValue = modalOppIcon;
            sfbSo.FindProperty("modalOpponentNameText").objectReferenceValue = modalOppNameTxt;
            sfbSo.FindProperty("centerSpellCardRoot").objectReferenceValue = centerCardGo;
            sfbSo.FindProperty("dismissSpellCardButton").objectReferenceValue = dismissSpellCardBtn;
            sfbSo.FindProperty("centerSpellIconImage").objectReferenceValue = centerSpellIcon;
            sfbSo.FindProperty("centerSpellAccentBar").objectReferenceValue = centerSpellAccentBar;
            sfbSo.FindProperty("centerSpellNameText").objectReferenceValue = centerSpellName;
            sfbSo.FindProperty("centerSpellDescText").objectReferenceValue = centerSpellDesc;
            sfbSo.FindProperty("centerSpellCostText").objectReferenceValue = centerCostTxt;
            sfbSo.FindProperty("centerSpellCooldownText").objectReferenceValue = centerCdTxt;
            sfbSo.FindProperty("centerSpellPowerText").objectReferenceValue = centerPowerTxt;
            sfbSo.FindProperty("startBannerCaptionText").objectReferenceValue = battleBeginCaption;

            Button[] triggerButtons =
            {
                prevGuildBtn, nextGuildBtn, aggrPathBtn, balPathBtn, defPathBtn,
                prevTerrBtn, nextTerrBtn, swapEnemyBtn, pacingBtn
            };
            SerializedProperty trigProp = sfbSo.FindProperty("selectorTriggerButtons");
            trigProp.arraySize = triggerButtons.Length;
            for (int i = 0; i < triggerButtons.Length; i++)
            {
                trigProp.GetArrayElementAtIndex(i).objectReferenceValue = triggerButtons[i];
            }
            sfbSo.ApplyModifiedPropertiesWithoutUndo();

            // View Arena button inside modal cleanly closes modal
            UnityEditor.Events.UnityEventTools.AddPersistentListener(
                viewArenaFooterBtn.onClick,
                setupFantasyBridge.ToggleInspectorExpanded);

            modalGo.SetActive(false);
            dimmerGo.SetActive(false);
            return setupUi;
        }

        private static void BuildQuickSetupNavigationBar(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            out RectTransform barRt,
            out Image guildIconImg,
            out TMP_Text guildNameTxt,
            out TMP_Text guildTraitTxt,
            out Image guildUnderlineImg,
            out Button prevGuildBtn,
            out Button nextGuildBtn,
            out Button settingsBtn,
            out Button startBtn)
        {
            var barGo = CreateUiChild("SetupQuickNavBar", parent, typeof(Image), typeof(HorizontalLayoutGroup));
            barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.offsetMin = new Vector2(24f, 224f);
            barRt.offsetMax = new Vector2(-24f, 308f);

            var bg = barGo.GetComponent<Image>();
            bg.sprite = chrome.TopBadgeBacking;
            bg.type = Image.Type.Sliced;

            var hlg = barGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 8, 8);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            prevGuildBtn = BuildFixedChromeButton("QuickPrevGuildBtn", barRt, chrome.DiamondButtonFrame, font, "<", GoldTextColor, 54f, 58f);

            BuildFixedSquareEmblemSlot("QuickGuildEmblemSlot", barRt, chrome, 64f, out guildIconImg, out _);

            var textCol = CreateUiChild("QuickGuildTextCol", barRt, typeof(VerticalLayoutGroup));
            var tcLe = textCol.AddComponent<LayoutElement>();
            tcLe.minWidth = 120f;
            tcLe.flexibleWidth = 1f;
            var tcVlg = textCol.GetComponent<VerticalLayoutGroup>();
            tcVlg.spacing = 3f;
            tcVlg.childControlWidth = true;
            tcVlg.childControlHeight = true;
            tcVlg.childForceExpandHeight = false;

            guildNameTxt = CreateLabel("QuickGuildName", textCol.transform, font, "AQUA", 22f, FontStyles.Bold, new Color(56f / 255f, 189f / 255f, 248f / 255f, 1f), TextAlignmentOptions.Left, false);
            guildNameTxt.characterSpacing = 1.8f;
            guildNameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            guildNameTxt.enableAutoSizing = true;
            guildNameTxt.fontSizeMin = 15f;
            guildNameTxt.fontSizeMax = 24f;
            guildNameTxt.textWrappingMode = TextWrappingModes.NoWrap;

            guildTraitTxt = CreateLabel("QuickGuildTrait", textCol.transform, font, "Balanced • Tidal Resilience", 13f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Left, false);
            guildTraitTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 19f;
            guildTraitTxt.enableAutoSizing = true;
            guildTraitTxt.fontSizeMin = 10f;
            guildTraitTxt.fontSizeMax = 14f;
            guildTraitTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var lineGo = CreateUiChild("QuickGuildUnderline", textCol.transform, typeof(Image));
            lineGo.AddComponent<LayoutElement>().preferredHeight = 3f;
            guildUnderlineImg = lineGo.GetComponent<Image>();
            guildUnderlineImg.color = new Color(56f / 255f, 189f / 255f, 248f / 255f, 0.9f);
            guildUnderlineImg.raycastTarget = false;

            nextGuildBtn = BuildFixedChromeButton("QuickNextGuildBtn", barRt, chrome.DiamondButtonFrame, font, ">", GoldTextColor, 54f, 58f);

            settingsBtn = BuildFixedChromePill("QuickSettingsBtn", barRt, chrome.BtnRoyalSlate, font, "SETTINGS", 16f, 160f, 60f);
            startBtn = BuildFixedChromePill("QuickStartBattleBtn", barRt, chrome.BtnOrangeChamfer, font, "< START BATTLE >", 18f, 238f, 64f);
        }

        private static void BuildStaticHudDecor(RectTransform staticHudBgRt)
        {
            var topGlow = CreateUiChild("TopEdgeAmbientVignette", staticHudBgRt, typeof(Image));
            var rt = topGlow.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 112f);
            var img = topGlow.GetComponent<Image>();
            img.color = new Color(0.02f, 0.04f, 0.07f, 0.25f);
            img.raycastTarget = false;
        }

        private static void BuildBattleDynamicHud(
            RectTransform dynamicVitalsRt,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            StatusBadgeItemUI badgePrefab,
            out RectTransform battleTopStripRt,
            out Image battlePlayerEmblemImg,
            out TMP_Text pHeader,
            out Slider pHpSlider,
            out TMP_Text pHpTxt,
            out TMP_Text pShdTxt,
            out Slider pEnSlider,
            out TMP_Text pEnTxt,
            out StatusBadgeBarUI pStatusBar,
            out TMP_Text oHeader,
            out Slider oHpSlider,
            out TMP_Text oHpTxt,
            out TMP_Text oShdTxt,
            out Slider oEnSlider,
            out TMP_Text oEnTxt,
            out StatusBadgeBarUI oStatusBar,
            out TMP_Text turnBannerTxt,
            out TMP_Text turnTimerTxt,
            out Image turnTimerFillImg,
            out Image terrainBadgeImg,
            out TMP_Text terrainLabelTxt,
            out Button pacingToggleBtn,
            out TMP_Text pacingToggleTxt,
            out AAOHFloatingUnitPlate playerPlate,
            out AAOHFloatingUnitPlate opponentPlate,
            out Button battleCompassBtn,
            out Button battleGearBtn,
            out Button battleTopLeaveBtn,
            out GameObject battleBackdropDimmer,
            out Button battleBackdropCloseBtn,
            out GameObject battleSettingsModal,
            out RectTransform battleSettingsModalRt,
            out Button closeBattleModalBtn,
            out TMP_Text battleModalHeaderTxt,
            out TMP_Text battleModalBodyTxt,
            out Image modalPlayerIcon,
            out TMP_Text modalPlayerDetails,
            out Image modalOppIcon,
            out TMP_Text modalOppDetails,
            out Image modalTerrainImg,
            out TMP_Text modalTerrainDetails,
            out Button resumeBattleBtn,
            out Button pauseBtn,
            out TMP_Text pauseBtnTxt,
            out Button openArFromSettingsBtn,
            out Button reduceFlashingBtn,
            out TMP_Text reduceFlashingBtnTxt,
            out Button textSpeedBtn,
            out TMP_Text textSpeedBtnTxt,
            out Button rematchQuickBtn,
            out Button leaveBattleBtn,
            out GameObject leaveConfirmGroup,
            out RectTransform leaveConfirmModalRt,
            out Button closeLeaveConfirmBtn,
            out Button confirmLeaveBtn,
            out Button cancelLeaveBtn)
        {
            var platesLayer = CreateUiChild("FloatingUnitPlatesLayer", dynamicVitalsRt);
            StretchFull(platesLayer, 0f);
            playerPlate = BuildFloatingUnitPlate(
                "PlayerFloatingPlate", platesLayer.GetComponent<RectTransform>(), chrome, font,
                "Player", new Vector2(-210f, 90f), HpBarEmeraldColor);
            opponentPlate = BuildFloatingUnitPlate(
                "OpponentFloatingPlate", platesLayer.GetComponent<RectTransform>(), chrome, font,
                "Opponent", new Vector2(180f, 210f), HpBarEmeraldColor);

            var topStripGo = CreateUiChild("TopHudStrip", dynamicVitalsRt);
            battleTopStripRt = topStripGo.GetComponent<RectTransform>();
            battleTopStripRt.anchorMin = new Vector2(0f, 1f);
            battleTopStripRt.anchorMax = new Vector2(1f, 1f);
            battleTopStripRt.pivot = new Vector2(0.5f, 1f);
            battleTopStripRt.anchoredPosition = Vector2.zero;
            battleTopStripRt.sizeDelta = new Vector2(0f, 114f);

            BuildTopLeftBattlePlayerVitalsCard(
                dynamicVitalsRt,
                chrome,
                font,
                badgePrefab,
                out battlePlayerEmblemImg,
                out pHeader,
                out pHpSlider,
                out pHpTxt,
                out pShdTxt,
                out pEnSlider,
                out pEnTxt,
                out pStatusBar);

            turnBannerTxt = BuildTopCenterHexBanner(dynamicVitalsRt, "TurnHeaderBanner", chrome, font, "AR BATTLE ACTIVE");

            var timerTrackGo = CreateUiChild("TurnTimerTrack", dynamicVitalsRt, typeof(Image));
            var timerTrackRt = timerTrackGo.GetComponent<RectTransform>();
            timerTrackRt.anchorMin = new Vector2(0.5f, 1f);
            timerTrackRt.anchorMax = new Vector2(0.5f, 1f);
            timerTrackRt.pivot = new Vector2(0.5f, 1f);
            timerTrackRt.anchoredPosition = new Vector2(0f, -54f);
            timerTrackRt.sizeDelta = new Vector2(248f, 9f);
            var tTrackImg = timerTrackGo.GetComponent<Image>();
            tTrackImg.sprite = chrome.BarTrack;
            tTrackImg.type = Image.Type.Sliced;
            tTrackImg.raycastTarget = false;

            var timerFillGo = CreateUiChild("TurnTimerFill", timerTrackRt, typeof(Image));
            StretchFull(timerFillGo, 1f);
            turnTimerFillImg = timerFillGo.GetComponent<Image>();
            turnTimerFillImg.sprite = chrome.BarFill;
            turnTimerFillImg.type = Image.Type.Filled;
            turnTimerFillImg.fillMethod = Image.FillMethod.Horizontal;
            turnTimerFillImg.color = TimerGoldColor;
            turnTimerFillImg.raycastTarget = false;

            turnTimerTxt = CreateLabel("TurnTimerText", dynamicVitalsRt, font, "20s", 13f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            var tTxtRt = turnTimerTxt.rectTransform;
            tTxtRt.anchorMin = new Vector2(0.5f, 1f);
            tTxtRt.anchorMax = new Vector2(0.5f, 1f);
            tTxtRt.pivot = new Vector2(0.5f, 1f);
            tTxtRt.anchoredPosition = new Vector2(0f, -65f);
            tTxtRt.sizeDelta = new Vector2(180f, 18f);

            var terrPillGo = CreateUiChild("TerrainMiniPill", dynamicVitalsRt, typeof(Image));
            var terrPillRt = terrPillGo.GetComponent<RectTransform>();
            terrPillRt.anchorMin = new Vector2(0.5f, 1f);
            terrPillRt.anchorMax = new Vector2(0.5f, 1f);
            terrPillRt.pivot = new Vector2(0.5f, 1f);
            terrPillRt.anchoredPosition = new Vector2(0f, -85f);
            terrPillRt.sizeDelta = new Vector2(220f, 24f);
            terrainBadgeImg = terrPillGo.GetComponent<Image>();
            terrainBadgeImg.sprite = chrome.TopBadgeBacking;
            terrainBadgeImg.type = Image.Type.Sliced;
            terrainBadgeImg.color = new Color(0.18f, 0.25f, 0.34f, 0.90f);
            terrainBadgeImg.raycastTarget = false;

            terrainLabelTxt = CreateLabel("TerrainLabel", terrPillRt, font, "Volcanic Ruins", 12f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            StretchFull(terrainLabelTxt.gameObject, 2f);

            BuildTopRightMedallionButtons(
                dynamicVitalsRt, "BattleTopRightButtons", chrome, font,
                includeQuickLeaveButton: true,
                out battleCompassBtn,
                out battleGearBtn,
                out battleTopLeaveBtn);

            BuildCompactOpponentVitalsCard(
                dynamicVitalsRt,
                chrome,
                font,
                badgePrefab,
                out oHeader,
                out oHpSlider,
                out oHpTxt,
                out oShdTxt,
                out oEnSlider,
                out oEnTxt,
                out oStatusBar);

            // Large Centered Battle Settings & Leave Navigation Modal
            BuildCenteredBattleSettingsModal(
                dynamicVitalsRt,
                chrome,
                font,
                out battleBackdropDimmer,
                out battleBackdropCloseBtn,
                out battleSettingsModal,
                out battleSettingsModalRt,
                out closeBattleModalBtn,
                out battleModalHeaderTxt,
                out battleModalBodyTxt,
                out modalPlayerIcon,
                out modalPlayerDetails,
                out modalOppIcon,
                out modalOppDetails,
                out modalTerrainImg,
                out modalTerrainDetails,
                out pacingToggleBtn,
                out pacingToggleTxt,
                out resumeBattleBtn,
                out pauseBtn,
                out pauseBtnTxt,
                out openArFromSettingsBtn,
                out reduceFlashingBtn,
                out reduceFlashingBtnTxt,
                out textSpeedBtn,
                out textSpeedBtnTxt,
                out rematchQuickBtn,
                out leaveBattleBtn,
                out leaveConfirmGroup,
                out leaveConfirmModalRt,
                out closeLeaveConfirmBtn,
                out confirmLeaveBtn,
                out cancelLeaveBtn);
        }

        private static void BuildTopLeftPlayerBadge(
            RectTransform parent,
            string name,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            out Image emblemImg,
            out TMP_Text nameText,
            out Image hpFill,
            out TMP_Text hpText,
            out Image enFill,
            out TMP_Text enText)
        {
            var container = CreateUiChild(name, parent);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -10f);
            rt.sizeDelta = new Vector2(360f, 94f);

            var backingGo = CreateUiChild("BadgePlaque", rt, typeof(Image));
            var bRt = backingGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(46f, 6f);
            bRt.offsetMax = new Vector2(0f, -6f);
            var bImg = backingGo.GetComponent<Image>();
            bImg.sprite = chrome.BtnRoyalSlate;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;

            nameText = CreateLabel("HeaderText", bRt, font, "Magma", 17f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var nRt = nameText.rectTransform;
            nRt.anchorMin = new Vector2(0f, 1f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.pivot = new Vector2(0.5f, 1f);
            nRt.offsetMin = new Vector2(52f, -30f);
            nRt.offsetMax = new Vector2(-12f, -4f);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 13f;
            nameText.fontSizeMax = 18f;

            BuildSlimFilledBar("HpBar", bRt, chrome, font, new Vector2(52f, -34f), 248f, 17f, "HP", HpBarEmeraldColor, out hpFill, out hpText);
            BuildSlimFilledBar("EnBar", bRt, chrome, font, new Vector2(52f, -56f), 248f, 17f, "EN", EnBarCyanColor, out enFill, out enText);

            BuildEmblemPortrait("PlayerEmblemCircle", rt, chrome, 92f, out emblemImg);
        }

        private static void BuildTopLeftBattlePlayerVitalsCard(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            StatusBadgeItemUI badgePrefab,
            out Image emblemImg,
            out TMP_Text headerTxt,
            out Slider hpSlider,
            out TMP_Text hpTxt,
            out TMP_Text shdTxt,
            out Slider enSlider,
            out TMP_Text enTxt,
            out StatusBadgeBarUI statusBar)
        {
            var cardGo = CreateUiChild("PlayerVitalsCard", parent);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0f, 1f);
            cardRt.anchorMax = new Vector2(0f, 1f);
            cardRt.pivot = new Vector2(0f, 1f);
            cardRt.anchoredPosition = new Vector2(14f, -10f);
            cardRt.sizeDelta = new Vector2(364f, 134f);

            var backingGo = CreateUiChild("BadgePlaque", cardRt, typeof(Image));
            var bRt = backingGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(23f, -4f);
            bRt.sizeDelta = new Vector2(-46f, 88f);
            var bImg = backingGo.GetComponent<Image>();
            bImg.sprite = chrome.BtnRoyalSlate;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;

            headerTxt = CreateLabel("HeaderText", cardRt, font, "Player", 16f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var hRt = headerTxt.rectTransform;
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(48f, -12f);
            hRt.sizeDelta = new Vector2(-112f, 22f);
            headerTxt.enableAutoSizing = true;
            headerTxt.fontSizeMin = 12f;
            headerTxt.fontSizeMax = 16f;
            headerTxt.textWrappingMode = TextWrappingModes.NoWrap;

            hpSlider = BuildNamedResourceSlider(
                "HealthSlider", cardRt, chrome, font,
                new Vector2(98f, -38f), new Vector2(250f, 21f), HpBarEmeraldColor, out hpTxt);

            enSlider = BuildNamedResourceSlider(
                "EnergySlider", cardRt, chrome, font,
                new Vector2(98f, -63f), new Vector2(250f, 19f), EnBarCyanColor, out enTxt);

            shdTxt = CreateLabel("ShieldText", cardRt, font, string.Empty, 12f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var sRt = shdTxt.rectTransform;
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(0f, 1f);
            sRt.pivot = new Vector2(0f, 1f);
            sRt.anchoredPosition = new Vector2(98f, -83f);
            sRt.sizeDelta = new Vector2(160f, 16f);

            BuildEmblemPortrait("PlayerEmblemCircle", cardRt, chrome, 90f, out emblemImg);
            statusBar = BuildStatusBadgeBar("PlayerStatusBadges", cardRt, badgePrefab, new Vector2(8f, -96f), 348f);
        }

        private static void BuildCompactOpponentVitalsCard(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            StatusBadgeItemUI badgePrefab,
            out TMP_Text headerTxt,
            out Slider hpSlider,
            out TMP_Text hpTxt,
            out TMP_Text shdTxt,
            out Slider enSlider,
            out TMP_Text enTxt,
            out StatusBadgeBarUI statusBar)
        {
            var cardGo = CreateUiChild("OpponentVitalsCard", parent, typeof(Image));
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(1f, 1f);
            cardRt.anchorMax = new Vector2(1f, 1f);
            cardRt.pivot = new Vector2(1f, 1f);
            cardRt.anchoredPosition = new Vector2(-14f, -104f);
            cardRt.sizeDelta = new Vector2(314f, 128f);
            var cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = chrome.BtnRoyalSlate;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(1f, 0.94f, 0.92f, 0.96f);
            cardBg.raycastTarget = false;

            headerTxt = CreateLabel("HeaderText", cardRt, font, "Opponent", 15f, FontStyles.Bold, new Color(1f, 0.88f, 0.78f, 1f), TextAlignmentOptions.Right, false);
            var hRt = headerTxt.rectTransform;
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -13f);
            hRt.sizeDelta = new Vector2(-34f, 22f);
            headerTxt.enableAutoSizing = true;
            headerTxt.fontSizeMin = 11f;
            headerTxt.fontSizeMax = 15f;
            headerTxt.textWrappingMode = TextWrappingModes.NoWrap;

            hpSlider = BuildNamedResourceSlider(
                "HealthSlider", cardRt, chrome, font,
                new Vector2(16f, -38f), new Vector2(282f, 21f), HpBarEmeraldColor, out hpTxt);

            enSlider = BuildNamedResourceSlider(
                "EnergySlider", cardRt, chrome, font,
                new Vector2(16f, -63f), new Vector2(282f, 18f), EnBarCyanColor, out enTxt);

            shdTxt = CreateLabel("ShieldText", cardRt, font, string.Empty, 11f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Right, false);
            var sRt = shdTxt.rectTransform;
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -83f);
            sRt.sizeDelta = new Vector2(-32f, 16f);

            statusBar = BuildStatusBadgeBar("OpponentStatusBadges", cardRt, badgePrefab, new Vector2(14f, -99f), 286f);
        }

        private static TMP_Text BuildTopCenterHexBanner(
            RectTransform parent,
            string name,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string initialLabel)
        {
            var bannerGo = CreateUiChild(name, parent, typeof(Image));
            var rt = bannerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(316f, 50f);
            var img = bannerGo.GetComponent<Image>();
            img.sprite = chrome.HexStatusBanner;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;

            TMP_Text txt = CreateLabel("BannerText", rt, font, initialLabel, 18f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            txt.characterSpacing = 1.6f;
            StretchFull(txt.gameObject, 8f);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 18f;
            return txt;
        }

        private static void BuildTopRightMedallionButtons(
            RectTransform parent,
            string name,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            bool includeQuickLeaveButton,
            out Button compassButton,
            out Button gearButton,
            out Button leaveButton)
        {
            var rowGo = CreateUiChild(name, parent, typeof(HorizontalLayoutGroup));
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-14f, -10f);
            rt.sizeDelta = new Vector2(includeQuickLeaveButton ? 306f : 186f, 84f);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            leaveButton = includeQuickLeaveButton
                ? BuildFixedOrangeActionButton("QuickLeaveBattleBtn", rt, chrome, font, "LEAVE", 104f, 52f)
                : null;
            compassButton = BuildDiamondIconMedallion("ArCompassButton", rt, chrome.DiamondButtonFrame, chrome.CompassIcon, 82f);
            gearButton = BuildDiamondIconMedallion("InspectorGearButton", rt, chrome.DiamondButtonFrame, chrome.GearIcon, 82f);
        }

        private static Button BuildDiamondIconMedallion(
            string name,
            Transform parent,
            Sprite frameSprite,
            Sprite iconSprite,
            float sizePx)
        {
            var go = CreateUiChild(name, parent, typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(sizePx, sizePx);
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = sizePx;
            le.minHeight = sizePx;
            le.preferredWidth = sizePx;
            le.preferredHeight = sizePx;

            var bg = go.GetComponent<Image>();
            bg.sprite = frameSprite;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var iconGo = CreateUiChild("Icon", rt, typeof(Image));
            StretchFull(iconGo, sizePx * 0.23f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return go.GetComponent<Button>();
        }

        private static SpellBarController BuildHorizontalSpellDock(
            RectTransform parent,
            string objectName,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            bool interactiveCanvas,
            bool overrideSorting,
            int sortingOrder,
            out RectTransform dockRt,
            out HorizontalLayoutGroup trackHlg)
        {
            var dockGo = CreateUiChild(objectName, parent, typeof(Image), typeof(SpellBarController));
            dockRt = dockGo.GetComponent<RectTransform>();
            dockRt.anchorMin = new Vector2(0f, 0f);
            dockRt.anchorMax = new Vector2(1f, 0f);
            dockRt.pivot = new Vector2(0.5f, 0f);
            dockRt.offsetMin = new Vector2(24f, 12f);
            dockRt.offsetMax = new Vector2(-24f, 216f);

            if (overrideSorting)
            {
                dockGo.AddComponent<CanvasGroup>();
                AttachSubCanvas(dockGo, interactive: interactiveCanvas, overrideSorting: true, sortingOrder: sortingOrder);
            }

            var bg = dockGo.GetComponent<Image>();
            bg.sprite = chrome.ObsidianPanelFrame;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = interactiveCanvas;

            var headerGo = CreateUiChild("DockHeader", dockRt);
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -8f);
            headerRt.sizeDelta = new Vector2(-36f, 26f);

            Button prevBtn = BuildSmallChromeButton("PreviousPageButton", headerRt, chrome.DiamondButtonFrame, font, "<", GoldTextColor, 28f, 26f);
            var prevRt = prevBtn.GetComponent<RectTransform>();
            prevRt.anchorMin = new Vector2(0f, 0.5f);
            prevRt.anchorMax = new Vector2(0f, 0.5f);
            prevRt.pivot = new Vector2(0f, 0.5f);
            prevRt.anchoredPosition = Vector2.zero;

            TMP_Text pageTxt = CreateLabel("PageIndicatorText", headerRt, font, "1 / 1", 12f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            var pageRt = pageTxt.rectTransform;
            pageRt.anchorMin = new Vector2(0.3f, 0f);
            pageRt.anchorMax = new Vector2(0.7f, 1f);
            pageRt.offsetMin = Vector2.zero;
            pageRt.offsetMax = Vector2.zero;

            Button nextBtn = BuildSmallChromeButton("NextPageButton", headerRt, chrome.DiamondButtonFrame, font, ">", GoldTextColor, 28f, 26f);
            var nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(1f, 0.5f);
            nextRt.anchorMax = new Vector2(1f, 0.5f);
            nextRt.pivot = new Vector2(1f, 0.5f);
            nextRt.anchoredPosition = Vector2.zero;

            var scrollGo = CreateUiChild("SpellScrollView", dockRt, typeof(ScrollRect));
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(16f, 12f);
            scrollRt.offsetMax = new Vector2(-16f, -32f);

            var viewportGo = CreateUiChild("Viewport", scrollRt, typeof(Image), typeof(RectMask2D));
            StretchFull(viewportGo, 0f);
            var vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.004f);
            vpImg.raycastTarget = true;

            var contentGo = CreateUiChild("Content", viewportGo.transform, typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0f);
            contentRt.anchorMax = new Vector2(0f, 1f);
            contentRt.pivot = new Vector2(0f, 0.5f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(900f, 0f);

            trackHlg = contentGo.GetComponent<HorizontalLayoutGroup>();
            trackHlg.padding = new RectOffset(8, 8, 4, 4);
            trackHlg.spacing = 14f;
            trackHlg.childAlignment = TextAnchor.MiddleLeft;
            trackHlg.childControlWidth = false;
            trackHlg.childControlHeight = false;
            trackHlg.childForceExpandWidth = false;
            trackHlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 36f;
            scrollRect.viewport = viewportGo.GetComponent<RectTransform>();
            scrollRect.content = contentRt;

            var spellBar = dockGo.GetComponent<SpellBarController>();
            var sbSo = new SerializedObject(spellBar);
            sbSo.FindProperty("scrollRect").objectReferenceValue = scrollRect;
            sbSo.FindProperty("buttonContainer").objectReferenceValue = contentRt;
            sbSo.FindProperty("spellButtonPrefab").objectReferenceValue = spellSlotPrefab;
            sbSo.FindProperty("previousPageButton").objectReferenceValue = prevBtn;
            sbSo.FindProperty("nextPageButton").objectReferenceValue = nextBtn;
            sbSo.FindProperty("pageIndicatorText").objectReferenceValue = pageTxt;
            sbSo.FindProperty("spellsPerPage").intValue = 4;
            sbSo.FindProperty("prewarmCount").intValue = 8;
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            return spellBar;
        }

        private static SpellTooltipPanel BuildFantasySpellTooltipCard(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            out RectTransform cardRt)
        {
            var cardGo = CreateUiChild("SpellTooltipPanel", parent, typeof(Image), typeof(CanvasGroup), typeof(SpellTooltipPanel));
            cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0f);
            cardRt.anchorMax = new Vector2(0.5f, 0f);
            cardRt.pivot = new Vector2(0.5f, 0f);
            cardRt.anchoredPosition = new Vector2(0f, 232f);
            cardRt.sizeDelta = new Vector2(440f, 356f);

            var bg = cardGo.GetComponent<Image>();
            bg.sprite = chrome.DetailCardFrame;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            var accentGo = CreateUiChild("ElementAccentBar", cardRt, typeof(Image));
            var accRt = accentGo.GetComponent<RectTransform>();
            accRt.anchorMin = new Vector2(0.12f, 1f);
            accRt.anchorMax = new Vector2(0.88f, 1f);
            accRt.pivot = new Vector2(0.5f, 1f);
            accRt.anchoredPosition = new Vector2(0f, -6f);
            accRt.sizeDelta = new Vector2(0f, 5f);
            var accentImg = accentGo.GetComponent<Image>();
            accentImg.raycastTarget = false;

            var iconHolder = CreateUiChild("TooltipIconFrame", cardRt, typeof(Image));
            var holderRt = iconHolder.GetComponent<RectTransform>();
            holderRt.anchorMin = new Vector2(0.5f, 1f);
            holderRt.anchorMax = new Vector2(0.5f, 1f);
            holderRt.pivot = new Vector2(0.5f, 0.5f);
            holderRt.anchoredPosition = new Vector2(0f, -6f);
            holderRt.sizeDelta = new Vector2(92f, 92f);
            var hBg = iconHolder.GetComponent<Image>();
            hBg.sprite = chrome.SpellCardFrame;
            hBg.type = Image.Type.Sliced;
            hBg.raycastTarget = false;

            var iconGo = CreateUiChild("TooltipSpellIcon", holderRt, typeof(Image));
            StretchFull(iconGo, 10f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var bodyGo = CreateUiChild("TooltipBody", cardRt, typeof(VerticalLayoutGroup));
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(26f, 18f);
            bodyRt.offsetMax = new Vector2(-26f, -56f);
            var vlg = bodyGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            TMP_Text nameTxt = CreateLabel("SpellNameText", bodyRt, font, "ARCANE BOLT", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            nameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            TMP_Text descTxt = CreateLabel("DescriptionText", bodyRt, font, "Spell effect summary.", 15f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            descTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            descTxt.enableAutoSizing = true;
            descTxt.fontSizeMin = 12f;
            descTxt.fontSizeMax = 15f;

            BuildIconStatRow("TooltipCostRow", bodyRt, chrome.OrbIcon, font, "Cost: 30 EN", out TMP_Text costTxt);
            BuildIconStatRow("TooltipCooldownRow", bodyRt, chrome.HourglassIcon, font, "Cooldown: 2t", out TMP_Text cdTxt);
            TMP_Text powerTxt = CreateLabel("TooltipPowerText", bodyRt, font, "Power: 135 DMG", 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            powerTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            TMP_Text statusTxt = CreateLabel("StatusLineText", bodyRt, font, "Applies Chill (30%)", 13f, FontStyles.Italic, EnBarCyanColor, TextAlignmentOptions.Center, false);
            statusTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            TMP_Text statsLineTxt = CreateLabel("StatsLineText", bodyRt, font, "Cost: 30 EN | CD: 2t", 12f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            statsLineTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            var tooltip = cardGo.GetComponent<SpellTooltipPanel>();
            var ttSo = new SerializedObject(tooltip);
            ttSo.FindProperty("canvasGroup").objectReferenceValue = cardGo.GetComponent<CanvasGroup>();
            ttSo.FindProperty("elementAccentBar").objectReferenceValue = accentImg;
            ttSo.FindProperty("spellIconImage").objectReferenceValue = iconImg;
            ttSo.FindProperty("spellNameText").objectReferenceValue = nameTxt;
            ttSo.FindProperty("statsLineText").objectReferenceValue = statsLineTxt;
            ttSo.FindProperty("costStatText").objectReferenceValue = costTxt;
            ttSo.FindProperty("cooldownStatText").objectReferenceValue = cdTxt;
            ttSo.FindProperty("powerStatText").objectReferenceValue = powerTxt;
            ttSo.FindProperty("statusLineText").objectReferenceValue = statusTxt;
            ttSo.FindProperty("descriptionText").objectReferenceValue = descTxt;
            ttSo.ApplyModifiedPropertiesWithoutUndo();

            return tooltip;
        }

        private static BattleResultModalUI BuildFantasyBattleResultModal(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font)
        {
            var overlay = CreateUiChild("BattleResultModal", parent, typeof(Image), typeof(CanvasGroup), typeof(BattleResultModalUI));
            StretchFull(overlay, 0f);
            var overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.02f, 0.04f, 0.07f, 0.72f);
            overlayImg.raycastTarget = true;

            var cardGo = CreateUiChild("ModalCard", overlay.transform, typeof(Image));
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(580f, 390f);
            var cardImg = cardGo.GetComponent<Image>();
            cardImg.sprite = chrome.ObsidianPanelFrame;
            cardImg.type = Image.Type.Sliced;

            var crest = CreateUiChild("ModalStarCrest", cardRt, typeof(Image));
            var cRt = crest.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(96f, 62f);
            crest.GetComponent<Image>().sprite = chrome.StarCrestMedallion;

            var vlgGo = CreateUiChild("Body", cardRt, typeof(VerticalLayoutGroup));
            var bRt = vlgGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(32f, 28f);
            bRt.offsetMax = new Vector2(-32f, -38f);
            var vlg = vlgGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var banner = CreateUiChild("OutcomeBanner", bRt, typeof(Image));
            banner.AddComponent<LayoutElement>().preferredHeight = 56f;
            var bannerImg = banner.GetComponent<Image>();
            bannerImg.sprite = chrome.HexStatusBanner;
            bannerImg.type = Image.Type.Sliced;

            TMP_Text titleTxt = CreateLabel("TitleText", banner.transform, font, "VICTORY", 30f, FontStyles.Bold, BannerEmeraldTextColor, TextAlignmentOptions.Center, false);
            StretchFull(titleTxt.gameObject, 4f);

            TMP_Text summaryTxt = CreateLabel("SummaryText", bRt, font, "Match Summary", 18f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center, false);
            summaryTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;

            Button rematchBtn = BuildEmeraldRunicButton("RematchButton", bRt, chrome, font, "REMATCH", 64f);
            Button setupBtn = BuildOrangeActionButton("ChangeSetupButton", bRt, chrome, font, "CHANGE SETUP", 56f);

            var modal = overlay.GetComponent<BattleResultModalUI>();
            var mSo = new SerializedObject(modal);
            mSo.FindProperty("canvasGroup").objectReferenceValue = overlay.GetComponent<CanvasGroup>();
            mSo.FindProperty("titleText").objectReferenceValue = titleTxt;
            mSo.FindProperty("summaryText").objectReferenceValue = summaryTxt;
            mSo.FindProperty("headerBannerImage").objectReferenceValue = bannerImg;
            mSo.FindProperty("rematchButton").objectReferenceValue = rematchBtn;
            mSo.FindProperty("changeSetupButton").objectReferenceValue = setupBtn;
            mSo.ApplyModifiedPropertiesWithoutUndo();

            return modal;
        }

        private static void BuildCenteredBattleSettingsModal(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            out GameObject dimmerGo,
            out Button backdropCloseBtn,
            out GameObject modalGo,
            out RectTransform modalRt,
            out Button closeBtn,
            out TMP_Text headerTxt,
            out TMP_Text bodyTxt,
            out Image playerIcon,
            out TMP_Text playerDetails,
            out Image oppIcon,
            out TMP_Text oppDetails,
            out Image terrainImg,
            out TMP_Text terrainDetails,
            out Button pacingBtn,
            out TMP_Text pacingTxt,
            out Button resumeBtn,
            out Button pauseBtn,
            out TMP_Text pauseTxt,
            out Button arControlsBtn,
            out Button reduceFlashingBtn,
            out TMP_Text reduceFlashingBtnTxt,
            out Button textSpeedBtn,
            out TMP_Text textSpeedBtnTxt,
            out Button rematchBtn,
            out Button leaveBtn,
            out GameObject leaveConfirmGroup,
            out RectTransform leaveConfirmModalRt,
            out Button closeLeaveConfirmBtn,
            out Button confirmLeaveBtn,
            out Button cancelLeaveBtn)
        {
            var overlayRoot = CreateUiChild("BattleSettingsOverlayLayer", parent);
            StretchFull(overlayRoot, 0f);
            AttachSubCanvas(overlayRoot, interactive: true, overrideSorting: true, sortingOrder: 24);
            var overlayRt = overlayRoot.GetComponent<RectTransform>();

            dimmerGo = CreateUiChild("BattleModalBackdrop", overlayRt, typeof(Image), typeof(Button));
            StretchFull(dimmerGo, 0f);
            dimmerGo.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.68f);
            backdropCloseBtn = dimmerGo.GetComponent<Button>();
            backdropCloseBtn.transition = Selectable.Transition.None;

            modalGo = CreateUiChild("BattleSettingsModal", overlayRt, typeof(Image));
            modalRt = modalGo.GetComponent<RectTransform>();
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            modalRt.sizeDelta = new Vector2(1140f, 640f);
            var bg = modalGo.GetComponent<Image>();
            bg.sprite = chrome.ObsidianPanelFrame;
            bg.type = Image.Type.Sliced;

            var crest = CreateUiChild("Crest", modalRt, typeof(Image));
            var cRt = crest.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, -2f);
            cRt.sizeDelta = new Vector2(104f, 66f);
            var cImg = crest.GetComponent<Image>();
            cImg.sprite = chrome.StarCrestMedallion;
            cImg.raycastTarget = false;

            // Header + Gold Icon + Hairline Rule
            var mhGo = CreateUiChild("Header", modalRt);
            var mhRt = mhGo.GetComponent<RectTransform>();
            mhRt.anchorMin = new Vector2(0f, 1f);
            mhRt.anchorMax = new Vector2(1f, 1f);
            mhRt.pivot = new Vector2(0.5f, 1f);
            mhRt.offsetMin = new Vector2(28f, -72f);
            mhRt.offsetMax = new Vector2(-28f, -14f);

            var mhIconGo = CreateUiChild("BattleModalHeaderIcon", mhRt, typeof(Image));
            var mhiRt = mhIconGo.GetComponent<RectTransform>();
            mhiRt.anchorMin = new Vector2(0f, 0.5f);
            mhiRt.anchorMax = new Vector2(0f, 0.5f);
            mhiRt.pivot = new Vector2(0f, 0.5f);
            mhiRt.sizeDelta = new Vector2(28f, 28f);
            mhiRt.anchoredPosition = Vector2.zero;
            var mhiImg = mhIconGo.GetComponent<Image>();
            mhiImg.sprite = chrome.GearIcon;
            mhiImg.preserveAspect = true;
            mhiImg.raycastTarget = false;

            headerTxt = CreateLabel("BattleModalHeader", mhRt, font, "BATTLE SETTINGS  •  DUEL", 25f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var hRt = headerTxt.rectTransform;
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = new Vector2(0.86f, 1f);
            hRt.offsetMin = new Vector2(38f, 0f);
            hRt.offsetMax = Vector2.zero;
            headerTxt.enableAutoSizing = true;
            headerTxt.fontSizeMin = 17f;
            headerTxt.fontSizeMax = 26f;

            closeBtn = BuildSmallChromeButton("CloseBattleModalBtn", mhRt, chrome.DiamondButtonFrame, font, "X", MutedSlateTextColor, 48f, 48f);
            var clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(1f, 0.5f);
            clRt.anchorMax = new Vector2(1f, 0.5f);
            clRt.pivot = new Vector2(1f, 0.5f);
            clRt.anchoredPosition = Vector2.zero;

            var ruleGo = CreateUiChild("BattleModalHeaderGoldRule", modalRt, typeof(Image));
            var ruleRt = ruleGo.GetComponent<RectTransform>();
            ruleRt.anchorMin = new Vector2(0f, 1f);
            ruleRt.anchorMax = new Vector2(1f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 1f);
            ruleRt.offsetMin = new Vector2(28f, -76f);
            ruleRt.offsetMax = new Vector2(-28f, -74f);
            var ruleImg = ruleGo.GetComponent<Image>();
            ruleImg.color = new Color(0.84f, 0.68f, 0.34f, 0.45f);
            ruleImg.raycastTarget = false;

            // Vertical Scrollable Content Body (zero horizontal overflow!)
            var scrollGo = CreateUiChild("BattleModalScroll", modalRt, typeof(ScrollRect));
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(26f, 102f);
            sRt.offsetMax = new Vector2(-26f, -84f);

            var vpGo = CreateUiChild("Viewport", sRt, typeof(Image), typeof(RectMask2D));
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = new Vector2(-18f, 0f);
            vpGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
            vpGo.GetComponent<RectMask2D>().padding = new Vector4(0f, 2f, 0f, 2f);

            var sbGo = CreateUiChild("BattleModalScrollbar", sRt, typeof(Image), typeof(Scrollbar));
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-12f, 4f);
            sbRt.offsetMax = new Vector2(-2f, -4f);
            var sbTrackImg = sbGo.GetComponent<Image>();
            sbTrackImg.sprite = chrome.BarTrack;
            sbTrackImg.type = Image.Type.Sliced;
            sbTrackImg.color = new Color(0.28f, 0.32f, 0.40f, 0.65f);

            var sbSlideGo = CreateUiChild("SlidingArea", sbRt);
            StretchFull(sbSlideGo, 1f);
            var sbHandleGo = CreateUiChild("Handle", sbSlideGo.transform, typeof(Image));
            StretchFull(sbHandleGo, 0f);
            var sbHandleImg = sbHandleGo.GetComponent<Image>();
            sbHandleImg.sprite = chrome.BarFill;
            sbHandleImg.type = Image.Type.Sliced;
            sbHandleImg.color = new Color(0.86f, 0.70f, 0.34f, 0.92f);

            var battleScrollbar = sbGo.GetComponent<Scrollbar>();
            battleScrollbar.direction = Scrollbar.Direction.BottomToTop;
            battleScrollbar.targetGraphic = sbHandleImg;
            battleScrollbar.handleRect = sbHandleGo.GetComponent<RectTransform>();

            var contentGo = CreateUiChild("Content", vpGo.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var ctRt = contentGo.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.anchoredPosition = Vector2.zero;
            ctRt.sizeDelta = Vector2.zero;

            var ctVlg = contentGo.GetComponent<VerticalLayoutGroup>();
            ctVlg.padding = new RectOffset(6, 8, 4, 10);
            ctVlg.spacing = 12f;
            ctVlg.childControlWidth = true;
            ctVlg.childControlHeight = true;
            ctVlg.childForceExpandWidth = true;
            ctVlg.childForceExpandHeight = false;

            var ctFitter = contentGo.GetComponent<ContentSizeFitter>();
            ctFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            ctFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 48f;
            scroll.viewport = vpRt;
            scroll.content = ctRt;
            scroll.verticalScrollbar = battleScrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // Side-by-Side Duelists Row
            var matchupRow = CreateUiChild("DuelistsMatchupRow", ctRt, typeof(HorizontalLayoutGroup));
            matchupRow.AddComponent<LayoutElement>().preferredHeight = 124f;
            var mHlg = matchupRow.GetComponent<HorizontalLayoutGroup>();
            mHlg.spacing = 14f;
            mHlg.childControlWidth = true;
            mHlg.childControlHeight = true;
            mHlg.childForceExpandWidth = true;
            mHlg.childForceExpandHeight = true;

            BuildCombatantSummaryBox("PlayerModalBox", matchupRow.transform, chrome, font, "PLAYER", out playerIcon, out playerDetails);
            BuildCombatantSummaryBox("OpponentModalBox", matchupRow.transform, chrome, font, "OPPONENT", out oppIcon, out oppDetails);

            // Arena Showcase Card
            var arenaInfoBox = CreateUiChild("ModalTerrainCard", ctRt, typeof(Image), typeof(HorizontalLayoutGroup));
            arenaInfoBox.AddComponent<LayoutElement>().preferredHeight = 116f;
            var aibImg = arenaInfoBox.GetComponent<Image>();
            aibImg.sprite = chrome.BtnRoyalSlate;
            aibImg.type = Image.Type.Sliced;
            var aibHlg = arenaInfoBox.GetComponent<HorizontalLayoutGroup>();
            aibHlg.padding = new RectOffset(16, 16, 12, 12);
            aibHlg.spacing = 16f;
            aibHlg.childAlignment = TextAnchor.MiddleLeft;
            aibHlg.childControlWidth = true;
            aibHlg.childControlHeight = true;
            aibHlg.childForceExpandWidth = false;
            aibHlg.childForceExpandHeight = false;

            var terrImgGo = CreateUiChild("TerrainThumb", arenaInfoBox.transform, typeof(Image));
            var tiLe = terrImgGo.AddComponent<LayoutElement>();
            tiLe.minWidth = 176f;
            tiLe.preferredWidth = 176f;
            tiLe.preferredHeight = 88f;
            terrainImg = terrImgGo.GetComponent<Image>();
            terrainImg.preserveAspect = true;

            terrainDetails = CreateLabel("TerrainDesc", arenaInfoBox.transform, font, "Arena Overview", 15f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left, false);
            var tdLe = terrainDetails.gameObject.AddComponent<LayoutElement>();
            tdLe.minWidth = 160f;
            tdLe.flexibleWidth = 1f;
            tdLe.preferredHeight = 88f;
            terrainDetails.enableAutoSizing = true;
            terrainDetails.fontSizeMin = 12f;
            terrainDetails.fontSizeMax = 16f;

            bodyTxt = CreateLabel("BattleInspectorBody", ctRt, font, "Active Mode: Turn-Based Tactical Duel", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            bodyTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            // Toggles Row (Pacing, AR Placement, Flash FX, Text Speed, Pause state)
            var togglesRow = CreateUiChild("BattleControlsRow", ctRt, typeof(HorizontalLayoutGroup));
            togglesRow.AddComponent<LayoutElement>().preferredHeight = 58f;
            var tHlg = togglesRow.GetComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 10f;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = true;
            tHlg.childForceExpandHeight = false;

            pacingBtn = BuildFlatChromePill("BattlePacingToggleButton", togglesRow.transform, chrome.BtnRoyalSlate, font, "TB", 14f, 54f);
            pacingTxt = pacingBtn.GetComponentInChildren<TMP_Text>();
            ConfigureCompactModalPill(pacingBtn, pacingTxt);
            arControlsBtn = BuildFlatChromePill("OpenArControlsBtn", togglesRow.transform, chrome.BtnRoyalSlate, font, "AR PLACEMENT", 14f, 54f);
            ConfigureCompactModalPill(arControlsBtn, arControlsBtn.GetComponentInChildren<TMP_Text>());
            reduceFlashingBtn = BuildFlatChromePill("ReduceFlashingBtn", togglesRow.transform, chrome.BtnRoyalSlate, font, "Flash FX: Auto", 14f, 54f);
            reduceFlashingBtnTxt = reduceFlashingBtn.GetComponentInChildren<TMP_Text>();
            ConfigureCompactModalPill(reduceFlashingBtn, reduceFlashingBtnTxt);
            textSpeedBtn = BuildFlatChromePill("TextSpeedBtn", togglesRow.transform, chrome.BtnRoyalSlate, font, "Text: Med", 14f, 54f);
            textSpeedBtnTxt = textSpeedBtn.GetComponentInChildren<TMP_Text>();
            ConfigureCompactModalPill(textSpeedBtn, textSpeedBtnTxt);
            pauseBtn = BuildFlatChromePill("PauseButton", togglesRow.transform, chrome.BtnRoyalSlate, font, "Paused", 14f, 54f);
            pauseTxt = pauseBtn.GetComponentInChildren<TMP_Text>();
            ConfigureCompactModalPill(pauseBtn, pauseTxt);

            // Sound Settings Card (embedded cleanly inside Battle Settings only)
            BuildInlineSoundSettingsSection("BattleAudioSettings", ctRt, modalGo, chrome, font);

            // Sticky Footer Row: LEAVE BATTLE | RESTART DUEL | RESUME BATTLE
            var footerGo = CreateUiChild("BattleModalFooter", modalRt, typeof(HorizontalLayoutGroup));
            var fRt = footerGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.offsetMin = new Vector2(26f, 18f);
            fRt.offsetMax = new Vector2(-26f, 88f);
            var fHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            fHlg.spacing = 12f;
            fHlg.childControlWidth = true;
            fHlg.childControlHeight = true;
            fHlg.childForceExpandWidth = true;

            leaveBtn = BuildFlatChromePill("LeaveBattleButton", footerGo.transform, chrome.BtnRoyalSlate, font, "LEAVE BATTLE", 16f, 62f);
            rematchBtn = BuildOrangeActionButton("RematchQuickButton", footerGo.transform, chrome, font, "RESTART DUEL", 62f);
            resumeBtn = BuildEmeraldRunicButton("ResumeBattleButton", footerGo.transform, chrome, font, "RESUME BATTLE", 62f);

            // Separate Standalone Leave/Exit Confirmation Pop-up (same dark-fantasy theme; hides BattleSettingsModal!)
            leaveConfirmGroup = CreateUiChild("LeaveConfirmPanel", overlayRt, typeof(Image));
            leaveConfirmModalRt = leaveConfirmGroup.GetComponent<RectTransform>();
            leaveConfirmModalRt.anchorMin = new Vector2(0.5f, 0.5f);
            leaveConfirmModalRt.anchorMax = new Vector2(0.5f, 0.5f);
            leaveConfirmModalRt.pivot = new Vector2(0.5f, 0.5f);
            leaveConfirmModalRt.anchoredPosition = Vector2.zero;
            leaveConfirmModalRt.sizeDelta = new Vector2(580f, 320f);
            var lcBg = leaveConfirmGroup.GetComponent<Image>();
            lcBg.sprite = chrome.ObsidianPanelFrame;
            lcBg.type = Image.Type.Sliced;

            var lcCrest = CreateUiChild("LeaveCrest", leaveConfirmModalRt, typeof(Image));
            var lcCrestRt = lcCrest.GetComponent<RectTransform>();
            lcCrestRt.anchorMin = new Vector2(0.5f, 1f);
            lcCrestRt.anchorMax = new Vector2(0.5f, 1f);
            lcCrestRt.pivot = new Vector2(0.5f, 0.5f);
            lcCrestRt.anchoredPosition = new Vector2(0f, -2f);
            lcCrestRt.sizeDelta = new Vector2(96f, 60f);
            var lcCrestImg = lcCrest.GetComponent<Image>();
            lcCrestImg.sprite = chrome.StarCrestMedallion;
            lcCrestImg.raycastTarget = false;

            var lcHeader = CreateUiChild("LeaveHeader", leaveConfirmModalRt);
            var lcHdrRt = lcHeader.GetComponent<RectTransform>();
            lcHdrRt.anchorMin = new Vector2(0f, 1f);
            lcHdrRt.anchorMax = new Vector2(1f, 1f);
            lcHdrRt.pivot = new Vector2(0.5f, 1f);
            lcHdrRt.offsetMin = new Vector2(26f, -70f);
            lcHdrRt.offsetMax = new Vector2(-26f, -14f);

            var lcIconGo = CreateUiChild("LeaveHeaderIcon", lcHdrRt, typeof(Image));
            var lcIconRt = lcIconGo.GetComponent<RectTransform>();
            lcIconRt.anchorMin = new Vector2(0f, 0.5f);
            lcIconRt.anchorMax = new Vector2(0f, 0.5f);
            lcIconRt.pivot = new Vector2(0f, 0.5f);
            lcIconRt.sizeDelta = new Vector2(26f, 26f);
            lcIconRt.anchoredPosition = Vector2.zero;
            var lcIconImg = lcIconGo.GetComponent<Image>();
            lcIconImg.sprite = chrome.SwordsIcon;
            lcIconImg.preserveAspect = true;
            lcIconImg.raycastTarget = false;

            TMP_Text lcTitle = CreateLabel("LeaveModalHeader", lcHdrRt, font, "LEAVE BATTLE?", 24f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var lcTitleRt = lcTitle.rectTransform;
            lcTitleRt.anchorMin = Vector2.zero;
            lcTitleRt.anchorMax = new Vector2(0.84f, 1f);
            lcTitleRt.offsetMin = new Vector2(36f, 0f);
            lcTitleRt.offsetMax = Vector2.zero;

            closeLeaveConfirmBtn = BuildSmallChromeButton("CloseLeaveConfirmBtn", lcHdrRt, chrome.DiamondButtonFrame, font, "X", MutedSlateTextColor, 44f, 44f);
            var lcCloseRt = closeLeaveConfirmBtn.GetComponent<RectTransform>();
            lcCloseRt.anchorMin = new Vector2(1f, 0.5f);
            lcCloseRt.anchorMax = new Vector2(1f, 0.5f);
            lcCloseRt.pivot = new Vector2(1f, 0.5f);
            lcCloseRt.anchoredPosition = Vector2.zero;

            var lcRuleGo = CreateUiChild("LeaveHeaderGoldRule", leaveConfirmModalRt, typeof(Image));
            var lcRuleRt = lcRuleGo.GetComponent<RectTransform>();
            lcRuleRt.anchorMin = new Vector2(0f, 1f);
            lcRuleRt.anchorMax = new Vector2(1f, 1f);
            lcRuleRt.pivot = new Vector2(0.5f, 1f);
            lcRuleRt.offsetMin = new Vector2(26f, -74f);
            lcRuleRt.offsetMax = new Vector2(-26f, -72f);
            var lcRuleImg = lcRuleGo.GetComponent<Image>();
            lcRuleImg.color = new Color(0.84f, 0.68f, 0.34f, 0.45f);
            lcRuleImg.raycastTarget = false;

            var lcBodyGo = CreateUiChild("LeaveModalBody", leaveConfirmModalRt, typeof(VerticalLayoutGroup));
            var lcBodyRt = lcBodyGo.GetComponent<RectTransform>();
            lcBodyRt.anchorMin = Vector2.zero;
            lcBodyRt.anchorMax = Vector2.one;
            lcBodyRt.offsetMin = new Vector2(28f, 98f);
            lcBodyRt.offsetMax = new Vector2(-28f, -84f);
            var lcBodyVlg = lcBodyGo.GetComponent<VerticalLayoutGroup>();
            lcBodyVlg.spacing = 8f;
            lcBodyVlg.childAlignment = TextAnchor.MiddleCenter;
            lcBodyVlg.childControlWidth = true;
            lcBodyVlg.childControlHeight = true;
            lcBodyVlg.childForceExpandWidth = true;
            lcBodyVlg.childForceExpandHeight = false;

            TMP_Text confirmPrompt = CreateLabel("ConfirmLeavePrompt", lcBodyRt, font, "Leave the active duel and return to Setup?", 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            confirmPrompt.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            confirmPrompt.enableAutoSizing = true;
            confirmPrompt.fontSizeMin = 15f;
            confirmPrompt.fontSizeMax = 21f;

            TMP_Text confirmSub = CreateLabel("ConfirmLeaveSubtext", lcBodyRt, font, "Current match progress will be forfeited.", 14f, FontStyles.Normal, MutedSlateTextColor, TextAlignmentOptions.Center, false);
            confirmSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var lcFooterGo = CreateUiChild("LeaveConfirmFooter", leaveConfirmModalRt, typeof(HorizontalLayoutGroup));
            var lcFooterRt = lcFooterGo.GetComponent<RectTransform>();
            lcFooterRt.anchorMin = new Vector2(0f, 0f);
            lcFooterRt.anchorMax = new Vector2(1f, 0f);
            lcFooterRt.pivot = new Vector2(0.5f, 0f);
            lcFooterRt.offsetMin = new Vector2(28f, 22f);
            lcFooterRt.offsetMax = new Vector2(-28f, 84f);
            var lcFooterHlg = lcFooterGo.GetComponent<HorizontalLayoutGroup>();
            lcFooterHlg.spacing = 14f;
            lcFooterHlg.childControlWidth = true;
            lcFooterHlg.childControlHeight = true;
            lcFooterHlg.childForceExpandWidth = true;

            cancelLeaveBtn = BuildFlatChromePill("CancelLeaveBtn", lcFooterGo.transform, chrome.BtnRoyalSlate, font, "CANCEL", 16f, 58f);
            confirmLeaveBtn = BuildOrangeActionButton("ConfirmLeaveBtn", lcFooterGo.transform, chrome, font, "YES, LEAVE", 58f);

            leaveConfirmGroup.SetActive(false);
            modalGo.SetActive(false);
            dimmerGo.SetActive(false);
        }

        private static void BuildCombatantSummaryBox(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string fallbackLabel,
            out Image iconOut,
            out TMP_Text detailsOut)
        {
            var box = CreateUiChild(name, parent, typeof(Image), typeof(HorizontalLayoutGroup));
            var boxImg = box.GetComponent<Image>();
            boxImg.sprite = chrome.BtnRoyalSlate;
            boxImg.type = Image.Type.Sliced;
            var hlg = box.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 12, 12);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            BuildFixedSquareEmblemSlot("Emblem", box.transform, chrome, 82f, out iconOut, out _);

            detailsOut = CreateLabel("Details", box.transform, font, fallbackLabel, 15f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left, false);
            var dLe = detailsOut.gameObject.AddComponent<LayoutElement>();
            dLe.minWidth = 140f;
            dLe.flexibleWidth = 1f;
            dLe.preferredHeight = 92f;
            detailsOut.enableAutoSizing = true;
            detailsOut.fontSizeMin = 12f;
            detailsOut.fontSizeMax = 16f;
        }

        private static AAOHAudioOptionsSectionUI BuildInlineSoundSettingsSection(
            string cardName,
            Transform parent,
            GameObject hostForComponent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font)
        {
            var cardGo = CreateUiChild(cardName, parent, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            cardGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cardImg = cardGo.GetComponent<Image>();
            cardImg.sprite = chrome.BtnRoyalSlate;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = false;

            var vlg = cardGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var hdrRow = CreateUiChild("SoundSettingsHeader", cardGo.transform, typeof(HorizontalLayoutGroup));
            hdrRow.AddComponent<LayoutElement>().preferredHeight = 40f;
            var hdrHlg = hdrRow.GetComponent<HorizontalLayoutGroup>();
            hdrHlg.spacing = 10f;
            hdrHlg.childAlignment = TextAnchor.MiddleLeft;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;

            var iconGo = CreateUiChild("Icon", hdrRow.transform, typeof(Image));
            var iLe = iconGo.AddComponent<LayoutElement>();
            iLe.minWidth = 22f; iLe.preferredWidth = 22f; iLe.preferredHeight = 22f;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = chrome.OrbIcon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text titleTxt = CreateLabel("Title", hdrRow.transform, font, "SOUND SETTINGS  •  AUDIO CHANNELS", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var tLe = titleTxt.gameObject.AddComponent<LayoutElement>();
            tLe.flexibleWidth = 1f;
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 11f;
            titleTxt.fontSizeMax = 15f;

            Button resetAudioBtn = BuildFixedChromePill("ResetAudioButton", hdrRow.transform, chrome.BtnRoyalSlate, font, "RESET AUDIO", 12.5f, 144f, 40f);

            var ruleGo = CreateUiChild("GoldDivider", cardGo.transform, typeof(Image));
            ruleGo.AddComponent<LayoutElement>().preferredHeight = 2f;
            var ruleImg = ruleGo.GetComponent<Image>();
            ruleImg.color = new Color(0.84f, 0.68f, 0.34f, 0.40f);
            ruleImg.raycastTarget = false;

            BuildInlineAudioRow("MusicVolumeRow", cardGo.transform, chrome, chrome.OrbIcon, font, "Music Volume",
                new Color(0.11f, 0.68f, 0.42f, 1f), out Slider musicSlider, out TMP_Text musicValTxt, out Button musicMuteBtn, out TMP_Text musicMuteTxt);
            BuildInlineAudioRow("SfxVolumeRow", cardGo.transform, chrome, chrome.SwordsIcon, font, "UI & SFX Volume",
                new Color(0.12f, 0.56f, 0.88f, 1f), out Slider sfxSlider, out TMP_Text sfxValTxt, out Button sfxMuteBtn, out TMP_Text sfxMuteTxt);
            BuildInlineAudioRow("AmbientVolumeRow", cardGo.transform, chrome, chrome.CompassIcon, font, "Ambience Volume",
                new Color(0.84f, 0.58f, 0.16f, 1f), out Slider ambSlider, out TMP_Text ambValTxt, out Button ambMuteBtn, out TMP_Text ambMuteTxt);

            AAOHAudioOptionsSectionUI audioSection = hostForComponent.GetComponent<AAOHAudioOptionsSectionUI>();
            if (audioSection == null)
            {
                audioSection = hostForComponent.AddComponent<AAOHAudioOptionsSectionUI>();
            }

            var aoSo = new SerializedObject(audioSection);
            aoSo.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            aoSo.FindProperty("musicValueText").objectReferenceValue = musicValTxt;
            aoSo.FindProperty("musicMuteButton").objectReferenceValue = musicMuteBtn;
            aoSo.FindProperty("musicMuteButtonText").objectReferenceValue = musicMuteTxt;
            aoSo.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            aoSo.FindProperty("sfxValueText").objectReferenceValue = sfxValTxt;
            aoSo.FindProperty("sfxMuteButton").objectReferenceValue = sfxMuteBtn;
            aoSo.FindProperty("sfxMuteButtonText").objectReferenceValue = sfxMuteTxt;
            aoSo.FindProperty("ambientSlider").objectReferenceValue = ambSlider;
            aoSo.FindProperty("ambientValueText").objectReferenceValue = ambValTxt;
            aoSo.FindProperty("ambientMuteButton").objectReferenceValue = ambMuteBtn;
            aoSo.FindProperty("ambientMuteButtonText").objectReferenceValue = ambMuteTxt;
            aoSo.FindProperty("resetAudioButton").objectReferenceValue = resetAudioBtn;
            aoSo.ApplyModifiedPropertiesWithoutUndo();

            return audioSection;
        }

        private static void BuildInlineAudioRow(
            string rowName,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            Sprite iconSprite,
            TMP_FontAsset font,
            string label,
            Color fillColor,
            out Slider slider,
            out TMP_Text valueTxt,
            out Button muteBtn,
            out TMP_Text muteTxt)
        {
            var rowGo = CreateUiChild(rowName, parent, typeof(Image), typeof(HorizontalLayoutGroup));
            rowGo.AddComponent<LayoutElement>().preferredHeight = 58f;
            var rowBg = rowGo.GetComponent<Image>();
            rowBg.sprite = chrome.BtnRoyalSlate;
            rowBg.type = Image.Type.Sliced;
            rowBg.color = new Color(0.90f, 0.92f, 0.96f, 0.92f);
            rowBg.raycastTarget = false;

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 12, 8, 8);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var icGo = CreateUiChild("Icon", rowGo.transform, typeof(Image));
            var icLe = icGo.AddComponent<LayoutElement>();
            icLe.minWidth = 22f; icLe.preferredWidth = 22f; icLe.preferredHeight = 22f;
            var icImg = icGo.GetComponent<Image>();
            icImg.sprite = iconSprite;
            icImg.preserveAspect = true;
            icImg.raycastTarget = false;

            TMP_Text lblTxt = CreateLabel("Label", rowGo.transform, font, label, 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var lblLe = lblTxt.gameObject.AddComponent<LayoutElement>();
            lblLe.minWidth = 132f; lblLe.preferredWidth = 152f;
            lblTxt.enableAutoSizing = true;
            lblTxt.fontSizeMin = 12f;
            lblTxt.fontSizeMax = 15.5f;

            var sliderGo = CreateUiChild("Slider", rowGo.transform, typeof(Slider));
            var sLe = sliderGo.AddComponent<LayoutElement>();
            sLe.minWidth = 120f;
            sLe.flexibleWidth = 1f;
            slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            var bgGo = CreateUiChild("Background", sliderGo.transform, typeof(Image));
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.24f);
            bgRt.anchorMax = new Vector2(1f, 0.76f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = chrome.BarTrack;
            bgImg.type = Image.Type.Sliced;

            var faGo = CreateUiChild("FillArea", sliderGo.transform);
            var faRt = faGo.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.28f);
            faRt.anchorMax = new Vector2(1f, 0.72f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);

            var fillGo = CreateUiChild("Fill", faGo.transform, typeof(Image));
            StretchFull(fillGo, 0f);
            var fImg = fillGo.GetComponent<Image>();
            fImg.sprite = chrome.BarFill;
            fImg.type = Image.Type.Sliced;
            fImg.color = fillColor;
            slider.fillRect = fillGo.GetComponent<RectTransform>();

            var haGo = CreateUiChild("HandleArea", sliderGo.transform);
            StretchFull(haGo, 6f);
            var handleGo = CreateUiChild("Handle", haGo.transform, typeof(Image));
            var hRt = handleGo.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(36f, 24f);
            var hImg = handleGo.GetComponent<Image>();
            hImg.sprite = chrome.StarCrestMedallion;
            hImg.preserveAspect = true;
            hImg.color = Color.white;
            slider.targetGraphic = hImg;
            slider.handleRect = hRt;

            valueTxt = CreateLabel("PercentText", rowGo.transform, font, "100%", 14.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Right, false);
            var vLe = valueTxt.gameObject.AddComponent<LayoutElement>();
            vLe.minWidth = 58f; vLe.preferredWidth = 64f;

            muteBtn = BuildFixedChromePill("MuteButton", rowGo.transform, chrome.BtnRoyalSlate, font, "MUTE", 13f, 92f, 44f);
            muteTxt = muteBtn.GetComponentInChildren<TMP_Text>();
        }

        private static ArenaHudBridge BuildSharedArPopoverControls(
            RectTransform staticModalRt,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            ARArenaManager arenaMgr,
            ArenaModeController arenaModeCtrl,
            ArenaVisualController arenaVisuals,
            VFXPoolManager vfxPoolMgr,
            ARPersonTrackingController personTrackingCtrl,
            BattleSessionController sessionCtrl,
            out GameObject arPopoverRoot)
        {
            var bridgeGo = CreateUiChild("ArenaControlsStrip", staticModalRt, typeof(ArenaHudBridge));
            var stripRt = bridgeGo.GetComponent<RectTransform>();
            stripRt.anchorMin = new Vector2(1f, 1f);
            stripRt.anchorMax = new Vector2(1f, 1f);
            stripRt.pivot = new Vector2(1f, 1f);
            stripRt.anchoredPosition = new Vector2(-14f, -104f);
            stripRt.sizeDelta = new Vector2(330f, 340f);

            arPopoverRoot = CreateUiChild("ArControlsPopover", stripRt, typeof(Image), typeof(VerticalLayoutGroup));
            var popRt = arPopoverRoot.GetComponent<RectTransform>();
            popRt.anchorMin = new Vector2(1f, 1f);
            popRt.anchorMax = new Vector2(1f, 1f);
            popRt.pivot = new Vector2(1f, 1f);
            popRt.anchoredPosition = Vector2.zero;
            popRt.sizeDelta = new Vector2(328f, 308f);
            var popBg = arPopoverRoot.GetComponent<Image>();
            popBg.sprite = chrome.ObsidianPanelFrame;
            popBg.type = Image.Type.Sliced;

            var popVlg = arPopoverRoot.GetComponent<VerticalLayoutGroup>();
            popVlg.padding = new RectOffset(18, 18, 16, 16);
            popVlg.spacing = 8f;
            popVlg.childControlWidth = true;
            popVlg.childControlHeight = true;
            popVlg.childForceExpandHeight = false;

            TMP_Text hintTxt = CreateLabel("PlacementHintText", popRt, font, "Normal Mode (No Camera)", 14f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Center, false);
            hintTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            var popRule = CreateUiChild("PopoverGoldRule", popRt, typeof(Image));
            popRule.AddComponent<LayoutElement>().preferredHeight = 2f;
            var popRuleImg = popRule.GetComponent<Image>();
            popRuleImg.color = new Color(0.84f, 0.68f, 0.34f, 0.45f);
            popRuleImg.raycastTarget = false;

            Button modeBtn = BuildFlatChromePill("ToggleModeButton", popRt, chrome.BtnRoyalSlate, font, "Switch to AR Camera", 14f, 44f);

            var expandedGroup = CreateUiChild("ExpandedControlsGroup", popRt, typeof(VerticalLayoutGroup));
            expandedGroup.AddComponent<LayoutElement>().preferredHeight = 100f;
            var expVlg = expandedGroup.GetComponent<VerticalLayoutGroup>();
            expVlg.spacing = 8f;
            expVlg.childControlWidth = true;
            expVlg.childControlHeight = true;
            expVlg.childForceExpandHeight = false;

            Button resetBtn = BuildFlatChromePill("ResetArenaButton", expandedGroup.transform, chrome.BtnRoyalSlate, font, "Reset Arena", 14f, 44f);
            Button trackingBtn = BuildFlatChromePill("ToggleTrackingButton", expandedGroup.transform, chrome.BtnRoyalSlate, font, "Track: Stand-In", 14f, 44f);

            Button lockBtn = BuildOrangeActionButton("LockArenaButton", popRt, chrome, font, "Lock Arena", 48f);
            TMP_Text lockBtnTxt = lockBtn.GetComponentInChildren<TMP_Text>();

            var hudBridge = bridgeGo.GetComponent<ArenaHudBridge>();
            var abSo = new SerializedObject(hudBridge);
            abSo.FindProperty("battleSession").objectReferenceValue = sessionCtrl;
            abSo.FindProperty("arenaManager").objectReferenceValue = arenaMgr;
            abSo.FindProperty("arenaModeController").objectReferenceValue = arenaModeCtrl;
            abSo.FindProperty("arenaVisualController").objectReferenceValue = arenaVisuals;
            abSo.FindProperty("vfxPoolManager").objectReferenceValue = vfxPoolMgr;
            abSo.FindProperty("personTrackingController").objectReferenceValue = personTrackingCtrl;
            abSo.FindProperty("expandedControlsGroup").objectReferenceValue = expandedGroup;
            abSo.FindProperty("lockArenaButton").objectReferenceValue = lockBtn;
            abSo.FindProperty("lockArenaButtonText").objectReferenceValue = lockBtnTxt;
            abSo.FindProperty("resetArenaButton").objectReferenceValue = resetBtn;
            abSo.FindProperty("toggleModeButton").objectReferenceValue = modeBtn;
            abSo.FindProperty("modeIndicatorText").objectReferenceValue = modeBtn.GetComponentInChildren<TMP_Text>();
            abSo.FindProperty("togglePersonTrackingButton").objectReferenceValue = trackingBtn;
            abSo.FindProperty("togglePersonTrackingText").objectReferenceValue = trackingBtn.GetComponentInChildren<TMP_Text>();
            abSo.FindProperty("placementHintText").objectReferenceValue = hintTxt;
            abSo.ApplyModifiedPropertiesWithoutUndo();

            arPopoverRoot.SetActive(false);
            return hudBridge;
        }

        private static AAOHFloatingUnitPlate BuildFloatingUnitPlate(
            string name,
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string defaultUnitName,
            Vector2 fallbackPos,
            Color barColor)
        {
            var plateGo = CreateUiChild(name, parent, typeof(CanvasGroup), typeof(AAOHFloatingUnitPlate));
            var rt = plateGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = fallbackPos;
            rt.sizeDelta = new Vector2(196f, 46f);

            var nameTxt = CreateLabel("UnitName", rt, font, defaultUnitName, 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            var nRt = nameTxt.rectTransform;
            nRt.anchorMin = new Vector2(0f, 1f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.pivot = new Vector2(0.5f, 1f);
            nRt.anchoredPosition = Vector2.zero;
            nRt.sizeDelta = new Vector2(0f, 24f);
            nameTxt.outlineWidth = 0.25f;
            nameTxt.outlineColor = new Color32(8, 12, 18, 235);

            var trackGo = CreateUiChild("HpTrack", rt, typeof(Image));
            var tRt = trackGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0f);
            tRt.anchorMax = new Vector2(0.5f, 0f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.anchoredPosition = new Vector2(0f, 4f);
            tRt.sizeDelta = new Vector2(168f, 14f);
            var tImg = trackGo.GetComponent<Image>();
            tImg.sprite = chrome.BarTrack;
            tImg.type = Image.Type.Sliced;
            tImg.raycastTarget = false;

            var fillGo = CreateUiChild("HpFill", tRt, typeof(Image));
            StretchFull(fillGo, 1.5f);
            var fImg = fillGo.GetComponent<Image>();
            fImg.sprite = chrome.BarFill;
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.color = barColor;
            fImg.raycastTarget = false;

            var plate = plateGo.GetComponent<AAOHFloatingUnitPlate>();
            var pSo = new SerializedObject(plate);
            pSo.FindProperty("canvasGroup").objectReferenceValue = plateGo.GetComponent<CanvasGroup>();
            pSo.FindProperty("unitNameText").objectReferenceValue = nameTxt;
            pSo.FindProperty("healthFillImage").objectReferenceValue = fImg;
            pSo.FindProperty("anchoredFallbackPosition").vector2Value = fallbackPos;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            return plate;
        }

        private static FloatingCombatTextPool BuildFloatingTextPool(
            RectTransform fctRt,
            FloatingCombatTextItem itemPrefab)
        {
            var pool = fctRt.gameObject.AddComponent<FloatingCombatTextPool>();
            var pAnchor = CreateUiChild("PlayerPopupAnchor", fctRt).GetComponent<RectTransform>();
            pAnchor.anchorMin = new Vector2(0.28f, 0.56f);
            pAnchor.anchorMax = new Vector2(0.28f, 0.56f);

            var oAnchor = CreateUiChild("OpponentPopupAnchor", fctRt).GetComponent<RectTransform>();
            oAnchor.anchorMin = new Vector2(0.68f, 0.62f);
            oAnchor.anchorMax = new Vector2(0.68f, 0.62f);

            var so = new SerializedObject(pool);
            so.FindProperty("itemPrefab").objectReferenceValue = itemPrefab;
            so.FindProperty("spawnLayer").objectReferenceValue = fctRt;
            so.FindProperty("initialPoolSize").intValue = 16;
            so.FindProperty("playerPopupAnchor").objectReferenceValue = pAnchor;
            so.FindProperty("opponentPopupAnchor").objectReferenceValue = oAnchor;
            so.ApplyModifiedPropertiesWithoutUndo();

            return pool;
        }

        // --- UI Micro-Builders ---

        private static void BuildFixedSquareEmblemSlot(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            float sizePx,
            out Image iconOut,
            out Image accentOut)
        {
            var slot = CreateUiChild(name, parent, typeof(Image), typeof(Mask));
            slot.GetComponent<RectTransform>().sizeDelta = new Vector2(sizePx, sizePx);
            var le = slot.AddComponent<LayoutElement>();
            le.minWidth = sizePx;
            le.minHeight = sizePx;
            le.preferredWidth = sizePx;
            le.preferredHeight = sizePx;
            le.flexibleWidth = 0f;

            var maskBg = slot.GetComponent<Image>();
            maskBg.sprite = chrome.EmblemMask;
            maskBg.color = new Color(0.08f, 0.11f, 0.16f, 1f);
            maskBg.raycastTarget = false;
            slot.GetComponent<Mask>().showMaskGraphic = true;

            var iconGo = CreateUiChild("GuildIcon", slot.transform, typeof(Image));
            StretchFull(iconGo, 8f);
            iconOut = iconGo.GetComponent<Image>();
            iconOut.preserveAspect = true;
            iconOut.raycastTarget = false;

            var ringGo = CreateUiChild("RingOverlay", slot.transform, typeof(Image));
            StretchFull(ringGo, -1f);
            accentOut = ringGo.GetComponent<Image>();
            accentOut.sprite = chrome.EmblemRing;
            accentOut.raycastTarget = false;
        }

        private static void BuildEmblemPortrait(
            string name,
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            float sizePx,
            out Image portraitImg)
        {
            var root = CreateUiChild(name, parent, typeof(Image), typeof(Mask));
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(sizePx, sizePx);

            var maskBg = root.GetComponent<Image>();
            maskBg.sprite = chrome.EmblemMask;
            maskBg.color = new Color(0.08f, 0.11f, 0.16f, 1f);
            maskBg.raycastTarget = false;
            root.GetComponent<Mask>().showMaskGraphic = true;

            var innerIcon = CreateUiChild("GuildIcon", rt, typeof(Image));
            StretchFull(innerIcon, 8f);
            portraitImg = innerIcon.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            var ringGo = CreateUiChild("EmblemRingFrame", parent, typeof(Image));
            var rRt = ringGo.GetComponent<RectTransform>();
            rRt.anchorMin = rt.anchorMin;
            rRt.anchorMax = rt.anchorMax;
            rRt.pivot = rt.pivot;
            rRt.anchoredPosition = rt.anchoredPosition;
            rRt.sizeDelta = rt.sizeDelta;
            var rImg = ringGo.GetComponent<Image>();
            rImg.sprite = chrome.EmblemRing;
            rImg.raycastTarget = false;
        }

        private static void BuildInspectorResourceBar(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string prefix,
            Color fillColor,
            out Image fillImage,
            out TMP_Text valueText)
        {
            var rowGo = CreateUiChild(name, parent, typeof(HorizontalLayoutGroup));
            var rowLe = rowGo.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 28f;
            rowLe.flexibleWidth = 1f;
            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            TMP_Text lbl = CreateLabel("Prefix", rowGo.transform, font, prefix, 15f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.minWidth = 42f;
            lblLe.preferredWidth = 42f;
            lblLe.flexibleWidth = 0f;

            var trackGo = CreateUiChild("Track", rowGo.transform, typeof(Image));
            var trLe = trackGo.AddComponent<LayoutElement>();
            trLe.minWidth = 150f;
            trLe.preferredWidth = 280f;
            trLe.flexibleWidth = 1f;
            var trImg = trackGo.GetComponent<Image>();
            trImg.sprite = chrome.BarTrack;
            trImg.type = Image.Type.Sliced;
            trImg.raycastTarget = false;

            var fillGo = CreateUiChild("Fill", trackGo.transform, typeof(Image));
            StretchFull(fillGo, 2f);
            fillImage = fillGo.GetComponent<Image>();
            fillImage.sprite = chrome.BarFill;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            valueText = CreateLabel("ValueText", trackGo.transform, font, "1000/1000", 14f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            StretchFull(valueText.gameObject, 0f);
            ApplyHudBarTextOutline(valueText, font);
        }

        private static void BuildSlimFilledBar(
            string name,
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            Vector2 topLeftOffset,
            float width,
            float height,
            string prefix,
            Color fillColor,
            out Image fillImage,
            out TMP_Text valueText)
        {
            TMP_Text lbl = CreateLabel(name + "_Lbl", parent, font, prefix, 12f, FontStyles.Bold, GoldTextColor, TextAlignmentOptions.Left, false);
            var lRt = lbl.rectTransform;
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(0f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = topLeftOffset;
            lRt.sizeDelta = new Vector2(30f, height);

            var trackGo = CreateUiChild(name + "_Track", parent, typeof(Image));
            var tRt = trackGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(topLeftOffset.x + 30f, topLeftOffset.y);
            tRt.sizeDelta = new Vector2(width - 30f, height);
            var tImg = trackGo.GetComponent<Image>();
            tImg.sprite = chrome.BarTrack;
            tImg.type = Image.Type.Sliced;
            tImg.raycastTarget = false;

            var fillGo = CreateUiChild("Fill", tRt, typeof(Image));
            StretchFull(fillGo, 1.5f);
            fillImage = fillGo.GetComponent<Image>();
            fillImage.sprite = chrome.BarFill;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            valueText = CreateLabel("ValueText", tRt, font, "1000/1000", 12.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            StretchFull(valueText.gameObject, 0f);
            ApplyHudBarTextOutline(valueText, font);
        }

        private static Slider BuildNamedResourceSlider(
            string sliderName,
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            Vector2 anchoredPos,
            Vector2 size,
            Color fillColor,
            out TMP_Text valueText)
        {
            var go = CreateUiChild(sliderName, parent, typeof(Slider));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bgGo = CreateUiChild("Background", rt, typeof(Image));
            StretchFull(bgGo, 0f);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = chrome.BarTrack;
            bgImg.type = Image.Type.Sliced;
            bgImg.raycastTarget = false;

            var fillArea = CreateUiChild("Fill Area", rt);
            StretchFull(fillArea, 2f);

            var fillGo = CreateUiChild("Fill", fillArea.transform, typeof(Image));
            StretchFull(fillGo, 0f);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = chrome.BarFill;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            var slider = go.GetComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1000f;
            slider.value = 1000f;

            valueText = CreateLabel("ValueText", rt, font, "1000/1000", 13.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
            StretchFull(valueText.gameObject, 0f);
            ApplyHudBarTextOutline(valueText, font);

            return slider;
        }

        private static Material ResolveHudBarOutlineMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null)
            {
                return null;
            }

            const string matPath = "Assets/_AAOH/UI/AAOH_TMP_HudOutline.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != font.material.shader)
            {
                mat.shader = font.material.shader;
            }

            mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(6, 10, 16, 250));
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(0, 0, 0, 235));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyHudBarTextOutline(TMP_Text label, TMP_FontAsset font)
        {
            if (label == null)
            {
                return;
            }

            Material outlineMat = ResolveHudBarOutlineMaterial(font);
            if (outlineMat != null)
            {
                label.fontSharedMaterial = outlineMat;
            }
        }

        private static StatusBadgeBarUI BuildStatusBadgeBar(
            string name,
            RectTransform parent,
            StatusBadgeItemUI badgePrefab,
            Vector2 anchoredPos,
            float width)
        {
            var barGo = CreateUiChild(name, parent, typeof(HorizontalLayoutGroup), typeof(StatusBadgeBarUI));
            var rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(width, 38f);

            var hlg = barGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            var bar = barGo.GetComponent<StatusBadgeBarUI>();
            var so = new SerializedObject(bar);
            so.FindProperty("badgeContainer").objectReferenceValue = rt;
            so.FindProperty("badgePrefab").objectReferenceValue = badgePrefab;
            so.FindProperty("prewarmCount").intValue = 6;
            so.ApplyModifiedPropertiesWithoutUndo();

            return bar;
        }

        private static void BuildIconStatRow(
            string name,
            RectTransform parent,
            Sprite iconSprite,
            TMP_FontAsset font,
            string defaultText,
            out TMP_Text textOut)
        {
            var rowGo = CreateUiChild(name, parent, typeof(HorizontalLayoutGroup));
            rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);
            rowGo.AddComponent<LayoutElement>().preferredHeight = 28f;
            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            textOut = CreateLabel("Label", rowGo.transform, font, defaultText, 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left, false);
            var textLe = textOut.gameObject.AddComponent<LayoutElement>();
            textLe.preferredWidth = 220f;
            textLe.preferredHeight = 26f;

            var iconGo = CreateUiChild("Icon", rowGo.transform, typeof(Image));
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(24f, 24f);
            var iconLe = iconGo.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 24f;
            iconLe.preferredHeight = 24f;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        private static Button BuildOrangeActionButton(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string caption,
            float height)
        {
            return BuildSlicedButton(name, parent, chrome.BtnOrangeChamfer, font, caption, 18f, Color.white, height);
        }

        private static Button BuildFixedOrangeActionButton(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string caption,
            float width,
            float height)
        {
            Button btn = BuildSlicedButton(name, parent, chrome.BtnOrangeChamfer, font, caption, 17f, Color.white, height);
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            var le = btn.GetComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
            return btn;
        }

        private static Button BuildEmeraldRunicButton(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string caption,
            float height)
        {
            return BuildSlicedButton(name, parent, chrome.BtnEmeraldRunic, font, caption, 22f, Color.white, height);
        }

        private static Button BuildFixedEmeraldButton(
            string name,
            Transform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            string caption,
            float width,
            float height)
        {
            Button btn = BuildSlicedButton(name, parent, chrome.BtnEmeraldRunic, font, caption, 21f, Color.white, height);
            var le = btn.GetComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0.25f;
            return btn;
        }

        private static Button BuildFlatChromePill(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string caption,
            float fontSize,
            float height = 36f)
        {
            return BuildSlicedButton(name, parent, sprite, font, caption, fontSize, Color.white, height);
        }

        private static void ConfigureCompactModalPill(Button btn, TMP_Text label)
        {
            if (btn != null && btn.TryGetComponent(out LayoutElement le))
            {
                le.minWidth = 0f;
                le.preferredWidth = -1f;
                le.flexibleWidth = 1f;
            }

            if (label != null)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 10f;
                label.fontSizeMax = 14f;
                label.margin = new Vector4(8f, 4f, 8f, 4f);
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static Button BuildFixedChromePill(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string caption,
            float fontSize,
            float width,
            float height)
        {
            Button btn = BuildSlicedButton(name, parent, sprite, font, caption, fontSize, Color.white, height);
            var le = btn.GetComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
            return btn;
        }

        private static Button BuildFixedChromeButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string caption,
            Color textColor,
            float w,
            float h)
        {
            Button btn = BuildSmallChromeButton(name, parent, sprite, font, caption, textColor, w, h);
            var le = btn.GetComponent<LayoutElement>();
            le.minWidth = w;
            le.minHeight = h;
            le.flexibleWidth = 0f;
            return btn;
        }

        private static Button BuildSmallChromeButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string caption,
            Color textColor,
            float w = 40f,
            float h = 40f)
        {
            var go = CreateUiChild(name, parent, typeof(Image), typeof(Button));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border.sqrMagnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;

            TMP_Text txt = CreateLabel("Label", go.transform, font, caption, 20f, FontStyles.Bold, textColor, TextAlignmentOptions.Center, false);
            StretchFull(txt.gameObject, 2f);
            return go.GetComponent<Button>();
        }

        private static Button BuildSlicedButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string caption,
            float fontSize,
            Color textColor,
            float height)
        {
            var go = CreateUiChild(name, parent, typeof(Image), typeof(Button));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, height);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border.sqrMagnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;

            TMP_Text txt = CreateLabel("Text", go.transform, font, caption, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center, false);
            StretchFull(txt.gameObject, 6f);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = Mathf.Max(11f, fontSize - 6f);
            txt.fontSizeMax = fontSize;

            return go.GetComponent<Button>();
        }

        private static void AttachSubCanvas(GameObject go, bool interactive, bool overrideSorting, int sortingOrder)
        {
            Canvas canvas = go.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = go.AddComponent<Canvas>();
            }
            canvas.overrideSorting = overrideSorting;
            canvas.sortingOrder = sortingOrder;

            GraphicRaycaster existingRaycaster = go.GetComponent<GraphicRaycaster>();
            if (interactive && existingRaycaster == null)
            {
                go.AddComponent<GraphicRaycaster>();
            }
            else if (!interactive && existingRaycaster != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRaycaster);
            }
        }

        private static RectTransform CreatePanelRect(string name, Transform parent)
        {
            var go = CreateUiChild(name, parent);
            StretchFull(go, 0f);
            return go.GetComponent<RectTransform>();
        }

        private static GameObject CreateUiChild(string name, Transform parent, params Type[] extraComponents)
        {
            var types = new Type[extraComponents.Length + 1];
            types[0] = typeof(RectTransform);
            for (int i = 0; i < extraComponents.Length; i++)
            {
                types[i + 1] = extraComponents[i];
            }

            var go = new GameObject(name, types);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateLabel(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float size,
            FontStyles style,
            Color color,
            TextAlignmentOptions align,
            bool raycast)
        {
            var go = CreateUiChild(name, parent, typeof(TextMeshProUGUI));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = raycast;
            return tmp;
        }

        private static void StretchFull(GameObject go, float inset)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static BattleLogConfigSO EnsureOrLoadBattleLogConfig()
        {
            const string assetPath = "Assets/_AAOH/DataAssets/Config/BattleLogConfig.asset";
            BattleLogConfigSO cfg = AssetDatabase.LoadAssetAtPath<BattleLogConfigSO>(assetPath);
            if (cfg != null)
            {
                return cfg;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_AAOH/DataAssets"))
            {
                AssetDatabase.CreateFolder("Assets/_AAOH", "DataAssets");
            }
            if (!AssetDatabase.IsValidFolder("Assets/_AAOH/DataAssets/Config"))
            {
                AssetDatabase.CreateFolder("Assets/_AAOH/DataAssets", "Config");
            }

            cfg = ScriptableObject.CreateInstance<BattleLogConfigSO>();
            AssetDatabase.CreateAsset(cfg, assetPath);
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static SmoothHpBar AttachSmoothHpBar(Slider slider, TMP_Text hpText, BattleLogConfigSO cfg, bool displayNumbers)
        {
            if (slider == null)
            {
                return null;
            }

            SmoothHpBar bar = slider.gameObject.AddComponent<SmoothHpBar>();
            Image fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            var so = new SerializedObject(bar);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("targetSlider").objectReferenceValue = slider;
            so.FindProperty("fillImage").objectReferenceValue = fill;
            so.FindProperty("valueText").objectReferenceValue = hpText;
            so.FindProperty("updateColorByThreshold").boolValue = true;
            so.FindProperty("showNumericText").boolValue = displayNumbers;
            so.ApplyModifiedPropertiesWithoutUndo();
            bar.InitializeImmediate(1000, 1000, cfg);
            return bar;
        }

        private static void AttachSmoothHpBarToFloatingPlate(AAOHFloatingUnitPlate plate, BattleLogConfigSO cfg)
        {
            if (plate == null)
            {
                return;
            }

            var plateSo = new SerializedObject(plate);
            var fillProp = plateSo.FindProperty("healthFillImage");
            var fillImg = fillProp != null ? fillProp.objectReferenceValue as Image : null;
            if (fillImg == null)
            {
                return;
            }

            SmoothHpBar bar = fillImg.gameObject.AddComponent<SmoothHpBar>();
            var barSo = new SerializedObject(bar);
            barSo.FindProperty("config").objectReferenceValue = cfg;
            barSo.FindProperty("fillImage").objectReferenceValue = fillImg;
            barSo.FindProperty("fillTrackRect").objectReferenceValue = fillImg.rectTransform.parent as RectTransform;
            barSo.FindProperty("updateColorByThreshold").boolValue = true;
            barSo.FindProperty("showNumericText").boolValue = false;
            barSo.ApplyModifiedPropertiesWithoutUndo();
            bar.InitializeImmediate(1000, 1000, cfg);

            plateSo.FindProperty("smoothHpBar").objectReferenceValue = bar;
            plateSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static BattleLogPanelUI BuildBottomBattleLogPanel(
            RectTransform parent,
            AAOHFantasyArChromeBuilder.ChromeSprites chrome,
            TMP_FontAsset font,
            BattleLogConfigSO cfg,
            int sortingOrder,
            out RectTransform logRt)
        {
            var logGo = CreateUiChild("BottomBattleLogPanel", parent, typeof(Image), typeof(CanvasGroup), typeof(Button), typeof(BattleLogPanelUI));
            logRt = logGo.GetComponent<RectTransform>();
            logRt.anchorMin = new Vector2(0f, 0f);
            logRt.anchorMax = new Vector2(1f, 0f);
            logRt.pivot = new Vector2(0.5f, 0f);
            logRt.offsetMin = new Vector2(24f, 12f);
            logRt.offsetMax = new Vector2(-24f, 216f);

            AttachSubCanvas(logGo, interactive: true, overrideSorting: true, sortingOrder: sortingOrder);

            var bg = logGo.GetComponent<Image>();
            bg.sprite = chrome.ObsidianPanelFrame;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;

            var btn = logGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;

            var innerGo = CreateUiChild("InnerBacking", logRt, typeof(Image));
            var innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 16f);
            innerRt.offsetMax = new Vector2(-18f, -16f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.sprite = chrome.TopBadgeBacking;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = new Color(0.11f, 0.15f, 0.22f, 0.90f);
            innerImg.raycastTarget = false;

            TMP_Text msgTxt = CreateLabel(
                "BattleLogMessageText",
                innerRt,
                font,
                string.Empty,
                34f,
                FontStyles.Bold,
                new Color(0.95f, 0.96f, 0.98f, 1f),
                TextAlignmentOptions.TopLeft,
                raycast: false);
            var msgRt = msgTxt.rectTransform;
            msgRt.anchorMin = Vector2.zero;
            msgRt.anchorMax = Vector2.one;
            msgRt.offsetMin = new Vector2(28f, 16f);
            msgRt.offsetMax = new Vector2(-64f, -20f);
            msgTxt.textWrappingMode = TextWrappingModes.Normal;
            msgTxt.overflowMode = TextOverflowModes.Overflow;
            msgTxt.lineSpacing = 6f;

            TMP_Text cursorTxt = CreateLabel(
                "WaitCursorText",
                innerRt,
                font,
                "▼",
                30f,
                FontStyles.Bold,
                GoldTextColor,
                TextAlignmentOptions.BottomRight,
                raycast: false);
            var curRt = cursorTxt.rectTransform;
            curRt.anchorMin = new Vector2(1f, 0f);
            curRt.anchorMax = new Vector2(1f, 0f);
            curRt.pivot = new Vector2(1f, 0f);
            curRt.anchoredPosition = new Vector2(-18f, 14f);
            curRt.sizeDelta = new Vector2(36f, 36f);
            cursorTxt.enabled = false;

            var cg = logGo.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var panel = logGo.GetComponent<BattleLogPanelUI>();
            var so = new SerializedObject(panel);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("messageText").objectReferenceValue = msgTxt;
            so.FindProperty("waitCursorText").objectReferenceValue = cursorTxt;
            so.FindProperty("tapAdvanceButton").objectReferenceValue = btn;
            so.ApplyModifiedPropertiesWithoutUndo();

            logGo.SetActive(false);
            return panel;
        }
    }
}
