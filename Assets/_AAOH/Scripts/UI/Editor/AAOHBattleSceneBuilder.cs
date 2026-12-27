using System;
using System.Collections.Generic;
using System.IO;
using AAOH.AR;
using AAOH.AR.Editor;
using AAOH.AR.Targeting;
using AAOH.Data;
using AAOH.Data.Editor;
using AAOH.Presentation;
using AAOH.Presentation.Editor;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AAOH.UI.Editor
{
    /// <summary>
    /// Generates TextMeshPro resources (if missing), rounded UI sprites, reusable HUD prefabs
    /// (SpellButton_Slot with Radial360 cooldown sweep, StatusBadge_Item, FloatingCombatText_Item),
    /// and a complete ready-to-play Battle Scene (Assets/_AAOH/Scenes/AAOH_Battle.unity) wired to
    /// Health/Energy bars, Move List with Cooldowns, Setup Screen, Wizard Hitbox Stand-In, and Audio/VFX.
    /// </summary>
    public static class AAOHBattleSceneBuilder
    {
        public const string SceneFolder = "Assets/_AAOH/Scenes";
        public const string ScenePath = SceneFolder + "/AAOH_Battle.unity";
        private const string UiSpritesFolder = "Assets/_AAOH/UI/Sprites";
        private const string UiPrefabsFolder = "Assets/_AAOH/Prefabs/UI";
        private const string ArenaPrefabsFolder = "Assets/_AAOH/Prefabs";

        private const string RectSpritePath = UiSpritesFolder + "/UI_Rect.png";
        private const string CardSpritePath = UiSpritesFolder + "/UI_Card.png";
        private const string CircleSpritePath = UiSpritesFolder + "/UI_Circle.png";

        private const string SpellSlotPrefabPath = UiPrefabsFolder + "/SpellButton_Slot.prefab";
        private const string StatusBadgePrefabPath = UiPrefabsFolder + "/StatusBadge_Item.prefab";
        private const string FloatingTextPrefabPath = UiPrefabsFolder + "/FloatingCombatText_Item.prefab";
        private const string ProjectileVfxPrefabPath = ArenaPrefabsFolder + "/SpellProjectile_FallbackVFX.prefab";

        [MenuItem("AAOH/UI/Build Playable Battle UI & Scene", priority = 30)]
        public static void BuildCompletePlayableBattleScene()
        {
            EnsureFolders();
            EnsureTextMeshProResources();
            EnsureCanonicalDataAssets();
            AAOHXRAndURPConfigurator.ConfigureAllArAndUrpSettings();

            Sprite rectSprite = EnsureSolidUiSprite(RectSpritePath, 32, rounded: false, circle: false);
            Sprite cardSprite = EnsureSolidUiSprite(CardSpritePath, 64, rounded: true, circle: false);
            Sprite circleSprite = EnsureSolidUiSprite(CircleSpritePath, 128, rounded: false, circle: true);
            Sprite wizardHitboxPrefabSprite = TempOpponentSpritePostprocessor.EnsureWizardSpriteImported();
            _ = wizardHitboxPrefabSprite;

            AAOHFantasyArChromeBuilder.EnsureAllChromeAssets();
            AAOHUISpriteAtlasConfigurator.ConfigureAndPackUIAtlas();

            TMP_FontAsset font = ResolveDefaultTmpFont();

            CreateOrUpdateSpellSlotPrefab(rectSprite, cardSprite, circleSprite, font);
            CreateOrUpdateStatusBadgePrefab(cardSprite, font);
            CreateOrUpdateFloatingTextPrefab(font);
            CreateOrUpdateProjectileVfxPrefab();

            AAOHAudioAssetBuilder.AudioAssetSet audioAssets = AAOHAudioAssetBuilder.EnsureAllAudioAssets();
            AAOHVfxAndTerrainBuilder.VfxAssetSet vfxAssets = AAOHVfxAndTerrainBuilder.EnsureAllVfxAndTerrainPrefabs();
            AAOHArtAutoBinder.BindAllArtAssets();

            OpponentHitboxCreator.SaveOpponentHitboxPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SpellButtonUI spellSlotPrefab = LoadPrefabComponent<SpellButtonUI>(SpellSlotPrefabPath);
            StatusBadgeItemUI badgePrefab = LoadPrefabComponent<StatusBadgeItemUI>(StatusBadgePrefabPath);
            FloatingCombatTextItem floatingTextPrefab = LoadPrefabComponent<FloatingCombatTextItem>(FloatingTextPrefabPath);
            GameObject projectileVfxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectileVfxPrefabPath);
            var opponentHitboxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabsFolder + "/OpponentHitbox_StandIn.prefab");
            GameObject planeVisualizerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AAOHXRAndURPConfigurator.PlaneVisualizerPrefabPath);

            // 1. AR Session, XR Origin (Mobile AR + XR Simulation), Camera, Lighting & EventSystem
            var arSessionGo = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            var arSession = arSessionGo.GetComponent<ARSession>();

            var xrOriginGo = new GameObject("XR Origin (Mobile AR)",
                typeof(XROrigin),
                typeof(ARPlaneManager),
                typeof(ARRaycastManager),
                typeof(ARHumanBodyManager));
            var xrOrigin = xrOriginGo.GetComponent<XROrigin>();
            var planeManager = xrOriginGo.GetComponent<ARPlaneManager>();
            var raycastManager = xrOriginGo.GetComponent<ARRaycastManager>();
            var humanBodyManager = xrOriginGo.GetComponent<ARHumanBodyManager>();
            humanBodyManager.enabled = false;
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            if (planeVisualizerPrefab != null)
            {
                planeManager.planePrefab = planeVisualizerPrefab;
            }

            var cameraOffsetGo = new GameObject("Camera Offset");
            cameraOffsetGo.transform.SetParent(xrOriginGo.transform, false);

            var camGo = new GameObject("Main Camera",
                typeof(Camera),
                typeof(AudioListener),
                typeof(ARCameraManager),
                typeof(ARCameraBackground),
                typeof(TrackedPoseDriver),
                typeof(UniversalAdditionalCameraData));
            camGo.transform.SetParent(cameraOffsetGo.transform, false);
            camGo.tag = "MainCamera";

            Camera mainCam = camGo.GetComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);
            mainCam.fieldOfView = 60f;
            mainCam.nearClipPlane = 0.05f;
            mainCam.farClipPlane = 150f;
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 1.98f, -2.92f), Quaternion.Euler(13.2f, 0f, 0f));

            xrOrigin.CameraFloorOffsetObject = cameraOffsetGo;
            xrOrigin.Camera = mainCam;
            xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;

            var arCameraManager = camGo.GetComponent<ARCameraManager>();
            var arCameraBackground = camGo.GetComponent<ARCameraBackground>();
            var trackedPoseDriver = camGo.GetComponent<TrackedPoseDriver>();
            var posAction = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotAction = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            trackedPoseDriver.positionInput = new InputActionProperty(posAction);
            trackedPoseDriver.rotationInput = new InputActionProperty(rotAction);

            var urpCamData = camGo.GetComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = false;
            urpCamData.antialiasing = AntialiasingMode.None;

            var lightGo = new GameObject("Directional Light", typeof(Light));
            Light dirLight = lightGo.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.28f;
            dirLight.color = new Color(1f, 0.96f, 0.90f, 1f);
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -28f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.74f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.36f, 0.44f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.15f, 0.19f, 1f);

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            var inputModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();

            // 2. Arena Root, Tabletop Visuals & Opponent Hitbox Stand-In
            var arenaRoot = new GameObject("ArenaRoot").transform;
            arenaRoot.position = Vector3.zero;
            arenaRoot.rotation = Quaternion.identity;

            var terrainMount = new GameObject("TerrainMount").transform;
            terrainMount.SetParent(arenaRoot, false);
            terrainMount.localScale = new Vector3(1.85f, 1.85f, 1.85f);

            var playerAnchor = new GameObject("PlayerAnchor").transform;
            playerAnchor.SetParent(arenaRoot, false);
            playerAnchor.localPosition = new Vector3(0f, 0.005f, -2.92f);

            var opponentAnchor = new GameObject("OpponentAnchor").transform;
            opponentAnchor.SetParent(arenaRoot, false);
            opponentAnchor.localPosition = new Vector3(0f, 0.005f, 2.11f);
            opponentAnchor.localRotation = Quaternion.Euler(0f, 180f, 0f);
            opponentAnchor.localScale = new Vector3(1.38f, 1.38f, 1.38f);

            GameObject arenaPlatform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arenaPlatform.name = "ArenaTabletopPlatform";
            arenaPlatform.transform.SetParent(arenaRoot, false);
            arenaPlatform.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            arenaPlatform.transform.localScale = new Vector3(6.22f, 0.06f, 6.22f);
            Material defaultPlatformMat = GetOrCreateDefaultArenaPlatformMaterial();
            if (defaultPlatformMat != null && arenaPlatform.TryGetComponent(out Renderer platformRenderer))
            {
                platformRenderer.sharedMaterial = defaultPlatformMat;
            }

            GameObject spawnedHitbox = opponentHitboxPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(opponentHitboxPrefab, opponentAnchor)
                : new GameObject("OpponentHitbox_StandIn", typeof(OpponentHitbox));
            spawnedHitbox.transform.localPosition = Vector3.zero;
            spawnedHitbox.transform.localRotation = Quaternion.identity;
            var opponentHitbox = spawnedHitbox.GetComponent<OpponentHitbox>();

            // 3. Arena & Presentation Controllers
            var arenaRigGo = new GameObject("ArenaSystem", typeof(ARArenaManager), typeof(ArenaModeController), typeof(ArenaVisualController));
            var arenaMgr = arenaRigGo.GetComponent<ARArenaManager>();
            var modeCtrl = arenaRigGo.GetComponent<ArenaModeController>();
            var visualCtrl = arenaRigGo.GetComponent<ArenaVisualController>();

            SetPrivateField(arenaMgr, "planeManager", planeManager);
            SetPrivateField(arenaMgr, "raycastManager", raycastManager);
            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);
            SetPrivateField(arenaMgr, "playerAnchor", playerAnchor);
            SetPrivateField(arenaMgr, "opponentAnchor", opponentAnchor);
            SetPrivateField(arenaMgr, "activeCamera", mainCam);
            SetPrivateField(arenaMgr, "hideArenaUntilPlaced", false);
            SetPrivateField(arenaMgr, "keepPlaneVisualsHiddenInAr", true);

            SetPrivateField(modeCtrl, "arSession", arSession);
            SetPrivateField(modeCtrl, "xrOrigin", xrOrigin);
            SetPrivateField(modeCtrl, "arCamera", mainCam);
            SetPrivateField(modeCtrl, "arPlaneManager", planeManager);
            SetPrivateField(modeCtrl, "arRaycastManager", raycastManager);
            SetPrivateField(modeCtrl, "arCameraManager", arCameraManager);
            SetPrivateField(modeCtrl, "arCameraBackground", arCameraBackground);
            SetPrivateField(modeCtrl, "trackedPoseDriver", trackedPoseDriver);
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaVisualController", visualCtrl);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);
            SetPrivateField(modeCtrl, "requestedMode", ArenaPlayMode.NonARTabletop);
            SetPrivateField(modeCtrl, "resetPlacementWhenSwitchingToAr", false);
            SetPrivateField(modeCtrl, "autoPlaceInArCameraView", true);
            SetPrivateField(modeCtrl, "arArenaCenterDistanceMeters", 2.0f);
            SetPrivateField(modeCtrl, "arCameraHeightOffsetMeters", -1.35f);
            SetPrivateField(modeCtrl, "arArenaScale", 0.72f);
            SetPrivateField(modeCtrl, "forceNonArInEditor", true);
            SetPrivateField(modeCtrl, "autoPlaceInTabletopMode", true);
            SetPrivateField(modeCtrl, "tabletopCameraPosition", new Vector3(0f, 1.98f, -2.92f));
            SetPrivateField(modeCtrl, "tabletopCameraEuler", new Vector3(13.2f, 0f, 0f));
            SetPrivateField(modeCtrl, "tabletopDistanceMeters", 2.92f);
            SetPrivateField(modeCtrl, "tabletopHeightOffsetMeters", -1.98f);
            SetPrivateField(modeCtrl, "tabletopPortraitFov", 74f);
            SetPrivateField(modeCtrl, "tabletopLandscapeFov", 67f);

            // Default launch uses Normal (Non-AR) Mode cleanly; AR subsystems enable when the player switches to AR Camera.
            arSession.enabled = false;
            xrOrigin.enabled = false;
            planeManager.enabled = false;
            raycastManager.enabled = false;
            arCameraManager.enabled = false;
            arCameraBackground.enabled = false;
            trackedPoseDriver.enabled = false;

            SetPrivateField(visualCtrl, "terrainMountPoint", terrainMount);
            SetPrivateField(visualCtrl, "playerAnchor", playerAnchor);
            SetPrivateField(visualCtrl, "opponentAnchor", opponentAnchor);
            SetPrivateField(visualCtrl, "opponentHitbox", opponentHitbox);
            SetPrivateField(visualCtrl, "fallbackSurfaceRenderer", arenaPlatform.GetComponent<Renderer>());
            SetPrivateField(visualCtrl, "defaultFallbackProjectilePrefab", vfxAssets.Fire != null ? vfxAssets.Fire : projectileVfxPrefab);
            SetPrivateField(visualCtrl, "fireVfxPrefab", vfxAssets.Fire);
            SetPrivateField(visualCtrl, "waterIceVfxPrefab", vfxAssets.WaterIce);
            SetPrivateField(visualCtrl, "electricWindVfxPrefab", vfxAssets.ElectricWind);
            SetPrivateField(visualCtrl, "holyVfxPrefab", vfxAssets.Holy);
            SetPrivateField(visualCtrl, "darkGambitVfxPrefab", vfxAssets.DarkGambit);

            ARPersonTrackingController personTrackingCtrl = null;
            if (opponentHitbox != null)
            {
                personTrackingCtrl = opponentHitbox.GetComponent<ARPersonTrackingController>();
                if (personTrackingCtrl == null)
                {
                    personTrackingCtrl = opponentHitbox.gameObject.AddComponent<ARPersonTrackingController>();
                }

                SetPrivateField(personTrackingCtrl, "opponentHitbox", opponentHitbox);
                SetPrivateField(personTrackingCtrl, "spriteStandInSource", opponentHitbox.GetComponent<SpriteOpponentStandInSource>());
                SetPrivateField(personTrackingCtrl, "realTimeBridge", opponentHitbox.GetComponent<RealTimePersonDetectionBridge>());
                SetPrivateField(personTrackingCtrl, "arenaModeController", modeCtrl);
                SetPrivateField(personTrackingCtrl, "arCamera", mainCam);
                SetPrivateField(personTrackingCtrl, "arCameraManager", arCameraManager);
                SetPrivateField(personTrackingCtrl, "humanBodyManager", humanBodyManager);
                SetPrivateField(personTrackingCtrl, "liveTrackingEnabled", false);
            }

            var coordGo = new GameObject("BattleCoordinator",
                typeof(MobilePerformanceConfig),
                typeof(AudioManager),
                typeof(AAOHMenuSfxController),
                typeof(BattleMoveAudioDirector),
                typeof(VFXPoolManager),
                typeof(BattleSessionController),
                typeof(BattleHitFxCoordinator),
                typeof(BattleTurnSequenceDirector),
                typeof(PlayerImpactFeedbackUI),
                typeof(ArenaHudBridge));
            var audioMgr = coordGo.GetComponent<AudioManager>();
            var menuSfxCtrl = coordGo.GetComponent<AAOHMenuSfxController>();
            var moveAudioDir = coordGo.GetComponent<BattleMoveAudioDirector>();
            var vfxMgr = coordGo.GetComponent<VFXPoolManager>();
            var sessionCtrl = coordGo.GetComponent<BattleSessionController>();
            var hitFxCoord = coordGo.GetComponent<BattleHitFxCoordinator>();
            var turnDirector = coordGo.GetComponent<BattleTurnSequenceDirector>();
            var playerImpactUi = coordGo.GetComponent<PlayerImpactFeedbackUI>();
            var hudBridge = coordGo.GetComponent<ArenaHudBridge>();

            SetPrivateField(audioMgr, "sfxMixerGroup", audioAssets.SfxGroup);
            SetPrivateField(audioMgr, "ambientMixerGroup", audioAssets.AmbientGroup);
            SetPrivateField(audioMgr, "musicMixerGroup", audioAssets.MusicGroup);
            SetPrivateField(audioMgr, "musicVolume", 0.78f);
            SetPrivateField(audioMgr, "combatMusicClip", audioAssets.BattleMusicClip);
            SetPrivateField(audioMgr, "battleStartClip", audioAssets.BattleStartClip);
            SetPrivateField(audioMgr, "defaultCastSfx", audioAssets.DefaultCastSfx);
            SetPrivateField(audioMgr, "defaultMissSfx", audioAssets.DefaultMissSfx);
            SetPrivateField(audioMgr, "standardImpactSfx", audioAssets.StandardImpactSfx);
            SetPrivateField(audioMgr, "criticalImpactSfx", audioAssets.CriticalImpactSfx);
            SetPrivateField(audioMgr, "shieldBlockSfx", audioAssets.ShieldBlockSfx);
            SetPrivateField(audioMgr, "defaultHealSfx", audioAssets.DefaultHealSfx);
            SetPrivateField(audioMgr, "defaultStatusSfx", audioAssets.DefaultStatusSfx);
            SetPrivateField(audioMgr, "statusTickSfx", audioAssets.StatusTickSfx);
            SetPrivateField(audioMgr, "statusClearSfx", audioAssets.StatusClearSfx);
            SetPrivateField(audioMgr, "victorySfx", audioAssets.VictorySfx);
            SetPrivateField(audioMgr, "defeatSfx", audioAssets.DefeatSfx);

            AudioClip menuSelectClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuSelect.wav");
            AudioClip menuConfirmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuConfirm.wav");
            AudioClip menuBackClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuBack.wav");
            SetPrivateField(menuSfxCtrl, "sfxMixerGroup", audioAssets.SfxGroup);
            SetPrivateField(menuSfxCtrl, "selectClip", menuSelectClip != null ? menuSelectClip : audioAssets.DefaultCastSfx);
            SetPrivateField(menuSfxCtrl, "confirmClip", menuConfirmClip != null ? menuConfirmClip : audioAssets.BattleStartClip);
            SetPrivateField(menuSfxCtrl, "backClip", menuBackClip != null ? menuBackClip : (menuSelectClip != null ? menuSelectClip : audioAssets.DefaultCastSfx));

            var spellDb = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            SetPrivateField(vfxMgr, "playerAnchor", playerAnchor);
            SetPrivateField(vfxMgr, "opponentAnchor", opponentAnchor);
            SetPrivateField(vfxMgr, "spellDatabaseToPrewarm", spellDb);
            SetPrivateField(vfxMgr, "defaultCastVfxPrefab", vfxAssets.Fire != null ? vfxAssets.Fire : projectileVfxPrefab);
            SetPrivateField(vfxMgr, "fireVfxPrefab", vfxAssets.Fire);
            SetPrivateField(vfxMgr, "waterIceVfxPrefab", vfxAssets.WaterIce);
            SetPrivateField(vfxMgr, "electricWindVfxPrefab", vfxAssets.ElectricWind);
            SetPrivateField(vfxMgr, "holyVfxPrefab", vfxAssets.Holy);
            SetPrivateField(vfxMgr, "darkGambitVfxPrefab", vfxAssets.DarkGambit);
            SetPrivateField(vfxMgr, "standardImpactVfxPrefab", vfxAssets.StandardImpact != null ? vfxAssets.StandardImpact : projectileVfxPrefab);
            SetPrivateField(vfxMgr, "criticalImpactVfxPrefab", vfxAssets.CriticalImpact != null ? vfxAssets.CriticalImpact : projectileVfxPrefab);
            SetPrivateField(vfxMgr, "shieldBlockVfxPrefab", vfxAssets.ShieldBlock != null ? vfxAssets.ShieldBlock : projectileVfxPrefab);
            SetPrivateField(vfxMgr, "healVfxPrefab", vfxAssets.HealBurst != null ? vfxAssets.HealBurst : projectileVfxPrefab);
            SetPrivateField(vfxMgr, "defaultStatusVfxPrefab", vfxAssets.StatusPulse != null ? vfxAssets.StatusPulse : projectileVfxPrefab);

            // 4. Mobile-Responsive Canvas & Safe Area + Nested Sub-Canvases
            var canvasGo = new GameObject("AAOH_Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MobileCanvasScalerAdapter));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.sortingOrder = 10;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            RectTransform safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            StretchFull(safeRt);

            // Static/Modal Sub-Canvas, AR Fantasy Top Chrome, Collapsible Inspector, Horizontal Docks & HUD
            var fantasyUiCtx = AAOHFantasyUILayoutBuilder.BuildFromActiveScene(
                safeRt, rectSprite, circleSprite, font, spellSlotPrefab, badgePrefab, floatingTextPrefab, ref hudBridge);
            BattleHUDController battleHud = fantasyUiCtx.BattleHud;
            PreBattleSetupUI setupUi = fantasyUiCtx.SetupUi;
            AAOHUISpriteAtlasConfigurator.ConfigureAndPackUIAtlas();

            // 7. Wire Session, Hit FX Coordinator, Turn Sequence Director & Arena Bridge
            BattleHitFxConfigSO hitFxCfg = EnsureBattleHitFxConfigAsset();
            BattleLogConfigSO battleLogCfg = EnsureBattleLogConfigAsset();
            Shader spriteFxShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_AAOH/Shaders/AAOH_HitFxSprite.shader")
                ?? Shader.Find("AAOH/HitFxSprite");
            Shader backdropFxShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_AAOH/Shaders/AAOH_HitFxBackdrop.shader")
                ?? Shader.Find("AAOH/HitFxBackdrop");

            SetPrivateField(hitFxCoord, "config", hitFxCfg);
            SetPrivateField(hitFxCoord, "spriteFxShader", spriteFxShader);
            SetPrivateField(hitFxCoord, "backdropFxShader", backdropFxShader);
            SetPrivateField(hitFxCoord, "battleCamera", mainCam);
            SetPrivateField(hitFxCoord, "arenaRoot", arenaRoot);
            SetPrivateField(hitFxCoord, "playerAnchor", playerAnchor);
            SetPrivateField(hitFxCoord, "opponentAnchor", opponentAnchor);
            SetPrivateField(hitFxCoord, "opponentHitbox", opponentHitbox);
            SetPrivateField(hitFxCoord, "opponentStandIn", opponentHitbox != null ? opponentHitbox.GetComponent<SpriteOpponentStandInSource>() : null);
            SetPrivateField(hitFxCoord, "sessionController", sessionCtrl);
            SetPrivateField(hitFxCoord, "battleHud", battleHud);

            SetPrivateField(sessionCtrl, "setupUI", setupUi);
            SetPrivateField(sessionCtrl, "battleHud", battleHud);
            SetPrivateField(sessionCtrl, "audioManager", audioMgr);
            SetPrivateField(sessionCtrl, "vfxPoolManager", vfxMgr);
            SetPrivateField(sessionCtrl, "hitFxCoordinator", hitFxCoord);
            SetPrivateField(sessionCtrl, "turnSequenceDirector", turnDirector);
            SetPrivateField(sessionCtrl, "playerImpactFeedback", playerImpactUi);

            SetPrivateField(playerImpactUi, "hitFxCoordinator", hitFxCoord);
            SetPrivateField(playerImpactUi, "arenaRoot", arenaRoot);

            SetPrivateField(turnDirector, "config", battleLogCfg);
            SetPrivateField(turnDirector, "logPanel", fantasyUiCtx.BattleLogPanel);
            SetPrivateField(turnDirector, "battleHud", battleHud);
            SetPrivateField(turnDirector, "battleBridge", fantasyUiCtx.BattleFantasyBridge);
            SetPrivateField(turnDirector, "hitFxCoordinator", hitFxCoord);
            SetPrivateField(turnDirector, "arenaVisuals", visualCtrl);
            SetPrivateField(turnDirector, "vfxPoolManager", vfxMgr);
            SetPrivateField(turnDirector, "audioManager", audioMgr);
            SetPrivateField(turnDirector, "moveAudioDirector", moveAudioDir);
            SetPrivateField(turnDirector, "playerImpactFeedback", playerImpactUi);
            SetPrivateField(turnDirector, "opponentStandIn", opponentHitbox != null ? opponentHitbox.GetComponent<SpriteOpponentStandInSource>() : null);
            SetPrivateField(battleHud, "playerImpactFeedback", playerImpactUi);

            BattleMoveAudioTableSO moveAudioTable = AAOHBattleMoveAudioTableBuilder.PopulateAudioTable();
            SetPrivateField(moveAudioDir, "audioTable", moveAudioTable);
            SetPrivateField(moveAudioDir, "audioManager", audioMgr);

            var battleBridge = fantasyUiCtx.BattleHud != null
                ? fantasyUiCtx.BattleHud.GetComponent<AAOHBattleHudFantasyBridge>()
                : null;
            if (battleBridge != null)
            {
                SetPrivateField(battleBridge, "hitFxCoordinator", hitFxCoord);
            }

            SetPrivateField(hudBridge, "battleSession", sessionCtrl);
            SetPrivateField(hudBridge, "preBattleSetupUI", setupUi);
            SetPrivateField(hudBridge, "arenaManager", arenaMgr);
            SetPrivateField(hudBridge, "arenaModeController", modeCtrl);
            SetPrivateField(hudBridge, "arenaVisualController", visualCtrl);
            SetPrivateField(hudBridge, "vfxPoolManager", vfxMgr);
            SetPrivateField(hudBridge, "personTrackingController", personTrackingCtrl);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = coordGo;

            Debug.Log($"[AAOH UI Builder] Built ready-to-play Battle UI & Scene at '{ScenePath}'. Press Play to test Health, Move List, and Cooldowns.");
        }

        private static void BuildArenaControlsStrip(
            RectTransform safeRoot,
            Sprite cardSprite,
            TMP_FontAsset font,
            ArenaHudBridge hudBridge)
        {
            RectTransform strip = CreateUiPanel("ArenaControlsStrip", safeRoot, new Color(0f, 0f, 0f, 0f), null);
            strip.anchorMin = new Vector2(0.02f, 0.945f);
            strip.anchorMax = new Vector2(0.98f, 0.992f);
            strip.offsetMin = Vector2.zero;
            strip.offsetMax = Vector2.zero;

            RectTransform expandedGroup = CreateUiPanel("ExpandedPlacementControls", strip, new Color(0f, 0f, 0f, 0f), null);
            expandedGroup.anchorMin = new Vector2(0f, 0f);
            expandedGroup.anchorMax = new Vector2(0.79f, 1f);
            expandedGroup.offsetMin = Vector2.zero;
            expandedGroup.offsetMax = Vector2.zero;

            TMP_Text hintText = CreateTmpLabel("PlacementHintText", expandedGroup, "Tabletop Mode Ready", 18, font, TextAlignmentOptions.Left, new Color(0.82f, 0.88f, 0.96f, 0.95f));
            hintText.enableAutoSizing = true;
            hintText.fontSizeMin = 12;
            hintText.fontSizeMax = 18;
            RectTransform hintRt = hintText.rectTransform;
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(0.37f, 1f);
            hintRt.offsetMin = Vector2.zero;
            hintRt.offsetMax = Vector2.zero;

            Button trackBtn = CreateStyledButton("TogglePersonTrackingButton", expandedGroup, cardSprite, font, "Track: Stand-In", 16, new Color(0.18f, 0.25f, 0.34f, 0.92f), out TMP_Text trackTxt);
            RectTransform trackRt = trackBtn.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.38f, 0.05f);
            trackRt.anchorMax = new Vector2(0.59f, 0.95f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;

            Button resetBtn = CreateStyledButton("ResetArenaButton", expandedGroup, cardSprite, font, "Reset", 18, new Color(0.28f, 0.22f, 0.30f, 0.92f), out _);
            RectTransform resetRt = resetBtn.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(0.60f, 0.05f);
            resetRt.anchorMax = new Vector2(0.76f, 0.95f);
            resetRt.offsetMin = Vector2.zero;
            resetRt.offsetMax = Vector2.zero;

            Button modeBtn = CreateStyledButton("ToggleModeButton", expandedGroup, cardSprite, font, "TABLETOP", 18, new Color(0.16f, 0.24f, 0.36f, 0.92f), out TMP_Text modeTxt);
            RectTransform modeRt = modeBtn.GetComponent<RectTransform>();
            modeRt.anchorMin = new Vector2(0.77f, 0.05f);
            modeRt.anchorMax = new Vector2(0.99f, 0.95f);
            modeRt.offsetMin = Vector2.zero;
            modeRt.offsetMax = Vector2.zero;

            Button lockBtn = CreateStyledButton("LockArenaButton", strip, cardSprite, font, "Lock Arena", 18, new Color(0.20f, 0.30f, 0.24f, 0.92f), out TMP_Text lockTxt);
            RectTransform lockRt = lockBtn.GetComponent<RectTransform>();
            lockRt.anchorMin = new Vector2(0.80f, 0.05f);
            lockRt.anchorMax = new Vector2(1f, 0.95f);
            lockRt.offsetMin = Vector2.zero;
            lockRt.offsetMax = Vector2.zero;

            SetPrivateField(hudBridge, "expandedControlsGroup", expandedGroup.gameObject);
            SetPrivateField(hudBridge, "lockArenaButton", lockBtn);
            SetPrivateField(hudBridge, "lockArenaButtonText", lockTxt);
            SetPrivateField(hudBridge, "resetArenaButton", resetBtn);
            SetPrivateField(hudBridge, "toggleModeButton", modeBtn);
            SetPrivateField(hudBridge, "modeIndicatorText", modeTxt);
            SetPrivateField(hudBridge, "togglePersonTrackingButton", trackBtn);
            SetPrivateField(hudBridge, "togglePersonTrackingText", trackTxt);
            SetPrivateField(hudBridge, "placementHintText", hintText);
        }

        private static BattleHUDController BuildBattleHudPanel(
            RectTransform safeRoot,
            RectTransform staticModalRoot,
            Sprite rectSprite,
            Sprite cardSprite,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            StatusBadgeItemUI badgePrefab,
            FloatingCombatTextItem floatingTextPrefab)
        {
            RectTransform hudRt = CreateUiPanel("BattleHUDPanel", safeRoot, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(hudRt);
            var hud = hudRt.gameObject.AddComponent<BattleHUDController>();

            // 0. Static HUD Backgrounds Sub-Canvas (non-interactive backdrop cards isolated from dynamic bars & timers)
            RectTransform staticBgRt = CreateUiPanel("StaticHudBackgroundCanvas", hudRt, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(staticBgRt);
            AttachSubCanvas(staticBgRt.gameObject, interactive: false, overrideSorting: true, sortingOrder: 11);

            RectTransform topBackdropRow = CreateUiPanel("TopVitalsBackdropBar", staticBgRt, new Color(0f, 0f, 0f, 0f), null);
            topBackdropRow.anchorMin = new Vector2(0.02f, 0.74f);
            topBackdropRow.anchorMax = new Vector2(0.98f, 0.94f);
            topBackdropRow.offsetMin = Vector2.zero;
            topBackdropRow.offsetMax = Vector2.zero;

            CreateStaticCardBackdrop("PlayerVitalsBackdrop", topBackdropRow, new Vector2(0f, 0f), new Vector2(0.49f, 1f), new Color(0.09f, 0.12f, 0.18f, 0.90f), cardSprite);
            CreateStaticCardBackdrop("OpponentVitalsBackdrop", topBackdropRow, new Vector2(0.51f, 0f), new Vector2(1f, 1f), new Color(0.09f, 0.12f, 0.18f, 0.90f), cardSprite);
            CreateStaticCardBackdrop("TurnAndTerrainBackdrop", staticBgRt, new Vector2(0.04f, 0.665f), new Vector2(0.96f, 0.73f), new Color(0.08f, 0.10f, 0.16f, 0.88f), cardSprite);
            CreateStaticCardBackdrop("BottomMoveListBackdrop", staticBgRt, new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.265f), new Color(0.07f, 0.09f, 0.14f, 0.94f), cardSprite);

            // 1. Dynamic Vitals & Timer Sub-Canvas (HP/EN bars, turn timer, status badge bars, pacing toggle)
            RectTransform dynamicVitalsRt = CreateUiPanel("DynamicVitalsCanvas", hudRt, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(dynamicVitalsRt);
            AttachSubCanvas(dynamicVitalsRt.gameObject, interactive: true, overrideSorting: true, sortingOrder: 12);

            RectTransform topRow = CreateUiPanel("TopVitalsBar", dynamicVitalsRt, new Color(0f, 0f, 0f, 0f), null);
            topRow.anchorMin = new Vector2(0.02f, 0.74f);
            topRow.anchorMax = new Vector2(0.98f, 0.94f);
            topRow.offsetMin = Vector2.zero;
            topRow.offsetMax = Vector2.zero;

            CombatantCardRefs playerCard = BuildCombatantVitalsCard(
                "PlayerVitalsCard", topRow, new Vector2(0f, 0f), new Vector2(0.49f, 1f),
                rectSprite, cardSprite, font, badgePrefab,
                new Color(0.14f, 0.80f, 0.42f, 1f),
                new Color(0.20f, 0.68f, 0.98f, 1f),
                "YOU");

            CombatantCardRefs opponentCard = BuildCombatantVitalsCard(
                "OpponentVitalsCard", topRow, new Vector2(0.51f, 0f), new Vector2(1f, 1f),
                rectSprite, cardSprite, font, badgePrefab,
                new Color(0.92f, 0.28f, 0.30f, 1f),
                new Color(0.96f, 0.68f, 0.18f, 1f),
                "OPPONENT");

            // 2. Center Turn & Terrain Banner (inside DynamicVitalsCanvas)
            RectTransform banner = CreateUiPanel("TurnAndTerrainBanner", dynamicVitalsRt, new Color(0f, 0f, 0f, 0f), null);
            banner.anchorMin = new Vector2(0.04f, 0.665f);
            banner.anchorMax = new Vector2(0.96f, 0.73f);
            banner.offsetMin = Vector2.zero;
            banner.offsetMax = Vector2.zero;

            RectTransform swatchRt = CreateUiPanel("TerrainBadgeColor", banner, new Color(0.92f, 0.40f, 0.15f, 1f), cardSprite);
            swatchRt.anchorMin = new Vector2(0.015f, 0.22f);
            swatchRt.anchorMax = new Vector2(0.048f, 0.78f);
            swatchRt.offsetMin = Vector2.zero;
            swatchRt.offsetMax = Vector2.zero;

            TMP_Text terrainLabel = CreateTmpLabel("TerrainLabelText", banner, "Volcanic Ruins", 20, font, TextAlignmentOptions.Left, Color.white);
            terrainLabel.enableAutoSizing = true;
            terrainLabel.fontSizeMin = 13;
            terrainLabel.fontSizeMax = 20;
            RectTransform terrainTxtRt = terrainLabel.rectTransform;
            terrainTxtRt.anchorMin = new Vector2(0.06f, 0f);
            terrainTxtRt.anchorMax = new Vector2(0.38f, 1f);
            terrainTxtRt.offsetMin = Vector2.zero;
            terrainTxtRt.offsetMax = Vector2.zero;

            TMP_Text turnBannerText = CreateTmpLabel("TurnBannerText", banner, "R1 • YOUR TURN", 24, font, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.45f, 1f));
            turnBannerText.fontStyle = FontStyles.Bold;
            turnBannerText.enableAutoSizing = true;
            turnBannerText.fontSizeMin = 14;
            turnBannerText.fontSizeMax = 24;
            RectTransform turnTxtRt = turnBannerText.rectTransform;
            turnTxtRt.anchorMin = new Vector2(0.39f, 0.22f);
            turnTxtRt.anchorMax = new Vector2(0.75f, 0.95f);
            turnTxtRt.offsetMin = Vector2.zero;
            turnTxtRt.offsetMax = Vector2.zero;

            RectTransform timerBg = CreateUiPanel("TurnTimerBg", banner, new Color(0.18f, 0.20f, 0.28f, 1f), rectSprite);
            timerBg.anchorMin = new Vector2(0.40f, 0.08f);
            timerBg.anchorMax = new Vector2(0.74f, 0.20f);
            timerBg.offsetMin = Vector2.zero;
            timerBg.offsetMax = Vector2.zero;

            RectTransform timerFillRt = CreateUiPanel("TurnTimerFill", timerBg, new Color(0.32f, 0.84f, 0.98f, 1f), rectSprite);
            StretchFull(timerFillRt);
            Image timerFillImg = timerFillRt.GetComponent<Image>();
            timerFillImg.type = Image.Type.Filled;
            timerFillImg.fillMethod = Image.FillMethod.Horizontal;
            timerFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;

            TMP_Text turnTimerText = CreateTmpLabel("TurnTimerText", banner, "20s", 22, font, TextAlignmentOptions.Right, Color.white);
            turnTimerText.fontStyle = FontStyles.Bold;
            RectTransform timerTxtRt = turnTimerText.rectTransform;
            timerTxtRt.anchorMin = new Vector2(0.75f, 0f);
            timerTxtRt.anchorMax = new Vector2(0.855f, 1f);
            timerTxtRt.offsetMin = Vector2.zero;
            timerTxtRt.offsetMax = Vector2.zero;

            Button pacingToggleBtn = CreateStyledButton("PacingToggleBtn", banner, cardSprite, font, "TB", 18, new Color(0.18f, 0.34f, 0.50f, 1f), out TMP_Text pacingToggleTxt);
            pacingToggleTxt.fontStyle = FontStyles.Bold;
            RectTransform pacingRt = pacingToggleBtn.GetComponent<RectTransform>();
            pacingRt.anchorMin = new Vector2(0.87f, 0.14f);
            pacingRt.anchorMax = new Vector2(0.985f, 0.86f);
            pacingRt.offsetMin = Vector2.zero;
            pacingRt.offsetMax = Vector2.zero;

            // 3. Floating Combat Text Sub-Canvas (no GraphicRaycaster)
            FloatingCombatTextPool popupPool = BuildFloatingTextLayer(hudRt, floatingTextPrefab);

            // 4. Move List Sub-Canvas (BottomMoveListPanel + vertical ScrollRect) & Isolated Tooltip Sub-Canvas
            SpellTooltipPanel tooltipPanel = BuildTooltipPanel(hudRt, cardSprite, rectSprite, font);
            AttachSubCanvas(tooltipPanel.gameObject, interactive: false, overrideSorting: true, sortingOrder: 18);
            SpellBarController spellBar = BuildBottomMoveListPanel(hudRt, cardSprite, rectSprite, font, spellSlotPrefab, tooltipPanel);

            // 5. End-of-Match Modal on StaticModalCanvas
            BattleResultModalUI resultModal = BuildResultModal(staticModalRoot, cardSprite, font);

            // Wire BattleHUDController serialized references
            SetPrivateField(hud, "playerHeaderText", playerCard.HeaderText);
            SetPrivateField(hud, "playerHealthBar", playerCard.HealthBar);
            SetPrivateField(hud, "playerHealthText", playerCard.HealthText);
            SetPrivateField(hud, "playerShieldText", playerCard.ShieldText);
            SetPrivateField(hud, "playerEnergyBar", playerCard.EnergyBar);
            SetPrivateField(hud, "playerEnergyText", playerCard.EnergyText);
            SetPrivateField(hud, "playerStatusBar", playerCard.StatusBar);

            SetPrivateField(hud, "opponentHeaderText", opponentCard.HeaderText);
            SetPrivateField(hud, "opponentHealthBar", opponentCard.HealthBar);
            SetPrivateField(hud, "opponentHealthText", opponentCard.HealthText);
            SetPrivateField(hud, "opponentShieldText", opponentCard.ShieldText);
            SetPrivateField(hud, "opponentEnergyBar", opponentCard.EnergyBar);
            SetPrivateField(hud, "opponentEnergyText", opponentCard.EnergyText);
            SetPrivateField(hud, "opponentStatusBar", opponentCard.StatusBar);

            SetPrivateField(hud, "turnBannerText", turnBannerText);
            SetPrivateField(hud, "turnTimerText", turnTimerText);
            SetPrivateField(hud, "turnTimerFillImage", timerFillImg);
            SetPrivateField(hud, "terrainBadgeColor", swatchRt.GetComponent<Image>());
            SetPrivateField(hud, "terrainLabelText", terrainLabel);
            SetPrivateField(hud, "pacingToggleButton", pacingToggleBtn);
            SetPrivateField(hud, "pacingToggleText", pacingToggleTxt);

            SetPrivateField(hud, "spellBar", spellBar);
            SetPrivateField(hud, "floatingTextPool", popupPool);
            SetPrivateField(hud, "resultModal", resultModal);

            return hud;
        }

        private struct CombatantCardRefs
        {
            public TMP_Text HeaderText;
            public Slider HealthBar;
            public TMP_Text HealthText;
            public TMP_Text ShieldText;
            public Slider EnergyBar;
            public TMP_Text EnergyText;
            public StatusBadgeBarUI StatusBar;
        }

        private static CombatantCardRefs BuildCombatantVitalsCard(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite rectSprite,
            Sprite cardSprite,
            TMP_FontAsset font,
            StatusBadgeItemUI badgePrefab,
            Color hpFillColor,
            Color enFillColor,
            string fallbackTag)
        {
            RectTransform card = CreateUiPanel(name, parent, new Color(0f, 0f, 0f, 0f), null);
            card.anchorMin = anchorMin;
            card.anchorMax = anchorMax;
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            TMP_Text header = CreateTmpLabel("HeaderText", card, fallbackTag, 22, font, TextAlignmentOptions.Left, Color.white);
            header.fontStyle = FontStyles.Bold;
            header.enableAutoSizing = true;
            header.fontSizeMin = 14;
            header.fontSizeMax = 24;
            RectTransform hdrRt = header.rectTransform;
            hdrRt.anchorMin = new Vector2(0.04f, 0.72f);
            hdrRt.anchorMax = new Vector2(0.68f, 0.95f);
            hdrRt.offsetMin = Vector2.zero;
            hdrRt.offsetMax = Vector2.zero;

            TMP_Text shieldTxt = CreateTmpLabel("ShieldText", card, "SHD 0", 17, font, TextAlignmentOptions.Right, new Color(1f, 0.66f, 0.22f, 1f));
            shieldTxt.fontStyle = FontStyles.Bold;
            shieldTxt.rectTransform.anchorMin = new Vector2(0.69f, 0.72f);
            shieldTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
            shieldTxt.rectTransform.offsetMin = Vector2.zero;
            shieldTxt.rectTransform.offsetMax = Vector2.zero;
            shieldTxt.gameObject.SetActive(false);

            Slider hpSlider = CreateBarSlider(
                "HealthSlider", card, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.68f),
                rectSprite, font, hpFillColor, new Color(0.16f, 0.18f, 0.24f, 1f), "HP 1000/1000", out TMP_Text hpTxt);

            Slider enSlider = CreateBarSlider(
                "EnergySlider", card, new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.40f),
                rectSprite, font, enFillColor, new Color(0.14f, 0.17f, 0.24f, 1f), "EN 100/100", out TMP_Text enTxt);

            RectTransform statusRt = CreateUiPanel("StatusBadgeBar", card, new Color(0f, 0f, 0f, 0f), null);
            statusRt.anchorMin = new Vector2(0.04f, 0.03f);
            statusRt.anchorMax = new Vector2(0.96f, 0.20f);
            statusRt.offsetMin = Vector2.zero;
            statusRt.offsetMax = Vector2.zero;

            var layout = statusRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var statusBar = statusRt.gameObject.AddComponent<StatusBadgeBarUI>();
            SetPrivateField(statusBar, "badgeContainer", statusRt);
            SetPrivateField(statusBar, "badgePrefab", badgePrefab);
            SetPrivateField(statusBar, "prewarmCount", 6);

            return new CombatantCardRefs
            {
                HeaderText = header,
                HealthBar = hpSlider,
                HealthText = hpTxt,
                ShieldText = shieldTxt,
                EnergyBar = enSlider,
                EnergyText = enTxt,
                StatusBar = statusBar
            };
        }

        private static SpellBarController BuildBottomMoveListPanel(
            RectTransform parent,
            Sprite cardSprite,
            Sprite rectSprite,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab,
            SpellTooltipPanel tooltipPanel)
        {
            RectTransform panel = CreateUiPanel("BottomMoveListPanel", parent, new Color(0f, 0f, 0f, 0f), null);
            panel.anchorMin = new Vector2(0.02f, 0.015f);
            panel.anchorMax = new Vector2(0.98f, 0.265f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            AttachSubCanvas(panel.gameObject, interactive: true, overrideSorting: true, sortingOrder: 14);

            // Header bar with pagination
            TMP_Text headerTitle = CreateTmpLabel("MoveListHeader", panel, "MOVE LIST (Tap Cast • Hold Inspect)", 22, font, TextAlignmentOptions.Left, new Color(0.84f, 0.90f, 0.98f, 1f));
            headerTitle.fontStyle = FontStyles.Bold;
            headerTitle.enableAutoSizing = true;
            headerTitle.fontSizeMin = 14;
            headerTitle.fontSizeMax = 22;
            RectTransform hdrRt = headerTitle.rectTransform;
            hdrRt.anchorMin = new Vector2(0.02f, 0.80f);
            hdrRt.anchorMax = new Vector2(0.68f, 0.97f);
            hdrRt.offsetMin = Vector2.zero;
            hdrRt.offsetMax = Vector2.zero;

            Button prevBtn = CreateStyledButton("PrevPageBtn", panel, cardSprite, font, "^", 22, new Color(0.18f, 0.22f, 0.30f, 1f), out _);
            RectTransform prevRt = prevBtn.GetComponent<RectTransform>();
            prevRt.anchorMin = new Vector2(0.70f, 0.81f);
            prevRt.anchorMax = new Vector2(0.78f, 0.97f);
            prevRt.offsetMin = Vector2.zero;
            prevRt.offsetMax = Vector2.zero;

            TMP_Text pageTxt = CreateTmpLabel("PageIndicatorText", panel, "1/1", 20, font, TextAlignmentOptions.Center, Color.white);
            RectTransform pageRt = pageTxt.rectTransform;
            pageRt.anchorMin = new Vector2(0.79f, 0.81f);
            pageRt.anchorMax = new Vector2(0.89f, 0.97f);
            pageRt.offsetMin = Vector2.zero;
            pageRt.offsetMax = Vector2.zero;

            Button nextBtn = CreateStyledButton("NextPageBtn", panel, cardSprite, font, "v", 22, new Color(0.18f, 0.22f, 0.30f, 1f), out _);
            RectTransform nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(0.90f, 0.81f);
            nextRt.anchorMax = new Vector2(0.98f, 0.97f);
            nextRt.offsetMin = Vector2.zero;
            nextRt.offsetMax = Vector2.zero;

            // Vertical ScrollRect for Moves (thumb-friendly >= 120px cards scrolling downwards)
            RectTransform scrollRt = CreateUiPanel("MovesScrollView", panel, new Color(0.04f, 0.05f, 0.08f, 0.70f), rectSprite);
            scrollRt.anchorMin = new Vector2(0.015f, 0.04f);
            scrollRt.anchorMax = new Vector2(0.985f, 0.78f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;
            ScrollRect scrollRect = ConfigureVerticalMoveScroll(scrollRt, out RectTransform contentRt, new RectOffset(12, 12, 10, 10), 14f);

            var bar = panel.gameObject.AddComponent<SpellBarController>();
            SetPrivateField(bar, "buttonContainer", contentRt);
            SetPrivateField(bar, "spellButtonPrefab", spellSlotPrefab);
            SetPrivateField(bar, "tooltipPanel", tooltipPanel);
            SetPrivateField(bar, "scrollRect", scrollRect);
            SetPrivateField(bar, "previousPageButton", prevBtn);
            SetPrivateField(bar, "nextPageButton", nextBtn);
            SetPrivateField(bar, "pageIndicatorText", pageTxt);
            SetPrivateField(bar, "spellsPerPage", 4);

            return bar;
        }

        private static ScrollRect ConfigureVerticalMoveScroll(
            RectTransform scrollRt,
            out RectTransform contentRt,
            RectOffset padding,
            float spacing)
        {
            var scrollRect = scrollRt.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewportRt = CreateUiPanel("Viewport", scrollRt, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(viewportRt);
            viewportRt.gameObject.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportRt;

            contentRt = CreateUiPanel("Content", viewportRt, new Color(0f, 0f, 0f, 0f), null);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var grid = contentRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = padding;
            grid.cellSize = new Vector2(156f, 156f);
            grid.spacing = new Vector2(spacing, spacing);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;

            var fitter = contentRt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;
            scrollRect.verticalNormalizedPosition = 1f;
            return scrollRect;
        }

        private static SpellTooltipPanel BuildTooltipPanel(RectTransform parent, Sprite cardSprite, Sprite rectSprite, TMP_FontAsset font)
        {
            RectTransform rt = CreateUiPanel("SpellTooltipPanel", parent, new Color(0.08f, 0.11f, 0.18f, 0.96f), cardSprite);
            rt.anchorMin = new Vector2(0.08f, 0.28f);
            rt.anchorMax = new Vector2(0.92f, 0.43f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            RectTransform accent = CreateUiPanel("ElementAccentBar", rt, Color.cyan, rectSprite);
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(0.025f, 1f);
            accent.offsetMin = Vector2.zero;
            accent.offsetMax = Vector2.zero;

            TMP_Text nameTxt = CreateTmpLabel("SpellNameText", rt, "Move Name", 26, font, TextAlignmentOptions.Left, Color.white);
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.68f);
            nameTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            nameTxt.rectTransform.offsetMin = Vector2.zero;
            nameTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text statsTxt = CreateTmpLabel("StatsLineText", rt, "Cost / Cooldown / Damage", 21, font, TextAlignmentOptions.Left, new Color(0.98f, 0.85f, 0.40f, 1f));
            statsTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.44f);
            statsTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.68f);
            statsTxt.rectTransform.offsetMin = Vector2.zero;
            statsTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text statusTxt = CreateTmpLabel("StatusLineText", rt, "Status Effect", 19, font, TextAlignmentOptions.Left, new Color(0.55f, 0.88f, 1f, 1f));
            statusTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.24f);
            statusTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.44f);
            statusTxt.rectTransform.offsetMin = Vector2.zero;
            statusTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text descTxt = CreateTmpLabel("DescriptionText", rt, "Spell details", 18, font, TextAlignmentOptions.TopLeft, new Color(0.84f, 0.88f, 0.94f, 1f));
            descTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            descTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.24f);
            descTxt.rectTransform.offsetMin = Vector2.zero;
            descTxt.rectTransform.offsetMax = Vector2.zero;

            var tooltip = rt.gameObject.AddComponent<SpellTooltipPanel>();
            SetPrivateField(tooltip, "canvasGroup", cg);
            SetPrivateField(tooltip, "elementAccentBar", accent.GetComponent<Image>());
            SetPrivateField(tooltip, "spellNameText", nameTxt);
            SetPrivateField(tooltip, "statsLineText", statsTxt);
            SetPrivateField(tooltip, "statusLineText", statusTxt);
            SetPrivateField(tooltip, "descriptionText", descTxt);
            return tooltip;
        }

        private static FloatingCombatTextPool BuildFloatingTextLayer(RectTransform hudRoot, FloatingCombatTextItem prefab)
        {
            RectTransform layer = CreateUiPanel("FloatingCombatTextLayer", hudRoot, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(layer);
            AttachSubCanvas(layer.gameObject, interactive: false, overrideSorting: true, sortingOrder: 22);

            RectTransform pAnchor = CreateUiPanel("PlayerPopupAnchor", layer, new Color(0f, 0f, 0f, 0f), null);
            pAnchor.anchorMin = new Vector2(0.25f, 0.54f);
            pAnchor.anchorMax = new Vector2(0.25f, 0.54f);
            pAnchor.sizeDelta = new Vector2(10f, 10f);

            RectTransform oAnchor = CreateUiPanel("OpponentPopupAnchor", layer, new Color(0f, 0f, 0f, 0f), null);
            oAnchor.anchorMin = new Vector2(0.75f, 0.54f);
            oAnchor.anchorMax = new Vector2(0.75f, 0.54f);
            oAnchor.sizeDelta = new Vector2(10f, 10f);

            var pool = layer.gameObject.AddComponent<FloatingCombatTextPool>();
            SetPrivateField(pool, "itemPrefab", prefab);
            SetPrivateField(pool, "spawnLayer", layer);
            SetPrivateField(pool, "initialPoolSize", 16);
            SetPrivateField(pool, "playerPopupAnchor", pAnchor);
            SetPrivateField(pool, "opponentPopupAnchor", oAnchor);
            return pool;
        }

        private static BattleResultModalUI BuildResultModal(RectTransform hudRoot, Sprite cardSprite, TMP_FontAsset font)
        {
            RectTransform overlay = CreateUiPanel("BattleResultModal", hudRoot, new Color(0.03f, 0.04f, 0.08f, 0.85f), null);
            StretchFull(overlay);
            var modalCg = overlay.gameObject.AddComponent<CanvasGroup>();

            RectTransform dialog = CreateUiPanel("ResultDialog", overlay, new Color(0.11f, 0.14f, 0.21f, 0.98f), cardSprite);
            dialog.anchorMin = new Vector2(0.14f, 0.34f);
            dialog.anchorMax = new Vector2(0.86f, 0.68f);
            dialog.offsetMin = Vector2.zero;
            dialog.offsetMax = Vector2.zero;

            RectTransform banner = CreateUiPanel("HeaderBanner", dialog, new Color(0.18f, 0.78f, 0.42f, 1f), cardSprite);
            banner.anchorMin = new Vector2(0.06f, 0.74f);
            banner.anchorMax = new Vector2(0.94f, 0.92f);
            banner.offsetMin = Vector2.zero;
            banner.offsetMax = Vector2.zero;

            TMP_Text titleTxt = CreateTmpLabel("ResultTitleText", banner, "VICTORY", 40, font, TextAlignmentOptions.Center, Color.white);
            titleTxt.fontStyle = FontStyles.Bold;
            StretchFull(titleTxt.rectTransform);

            TMP_Text summaryTxt = CreateTmpLabel("SummaryText", dialog, "Match Summary", 24, font, TextAlignmentOptions.Center, new Color(0.88f, 0.92f, 0.96f, 1f));
            summaryTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.36f);
            summaryTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.70f);
            summaryTxt.rectTransform.offsetMin = Vector2.zero;
            summaryTxt.rectTransform.offsetMax = Vector2.zero;

            Button rematchBtn = CreateStyledButton("RematchButton", dialog, cardSprite, font, "REMATCH", 26, new Color(0.18f, 0.66f, 0.38f, 1f), out _);
            rematchBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.06f, 0.08f);
            rematchBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.48f, 0.28f);
            rematchBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            rematchBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            Button setupBtn = CreateStyledButton("ChangeSetupButton", dialog, cardSprite, font, "CHANGE SETUP", 24, new Color(0.24f, 0.34f, 0.50f, 1f), out _);
            setupBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.52f, 0.08f);
            setupBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.94f, 0.28f);
            setupBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            setupBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var modal = overlay.gameObject.AddComponent<BattleResultModalUI>();
            SetPrivateField(modal, "canvasGroup", modalCg);
            SetPrivateField(modal, "titleText", titleTxt);
            SetPrivateField(modal, "summaryText", summaryTxt);
            SetPrivateField(modal, "headerBannerImage", banner.GetComponent<Image>());
            SetPrivateField(modal, "rematchButton", rematchBtn);
            SetPrivateField(modal, "changeSetupButton", setupBtn);
            return modal;
        }

        private static PreBattleSetupUI BuildPreBattleSetupPanel(
            RectTransform safeRoot,
            Sprite rectSprite,
            Sprite cardSprite,
            TMP_FontAsset font,
            SpellButtonUI spellSlotPrefab)
        {
            RectTransform panel = CreateUiPanel("PreBattleSetupPanel", safeRoot, new Color(0.06f, 0.08f, 0.13f, 0.94f), cardSprite);
            panel.anchorMin = new Vector2(0.03f, 0.02f);
            panel.anchorMax = new Vector2(0.97f, 0.935f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var setupCg = panel.gameObject.AddComponent<CanvasGroup>();

            TMP_Text screenTitle = CreateTmpLabel("Title", panel, "AAOH • BATTLE SETUP", 34, font, TextAlignmentOptions.Center, Color.white);
            screenTitle.fontStyle = FontStyles.Bold;
            screenTitle.rectTransform.anchorMin = new Vector2(0.04f, 0.90f);
            screenTitle.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
            screenTitle.rectTransform.offsetMin = Vector2.zero;
            screenTitle.rectTransform.offsetMax = Vector2.zero;

            // Guild Selector
            Button prevGuildBtn = CreateStyledButton("PrevGuildButton", panel, cardSprite, font, "<", 28, new Color(0.20f, 0.26f, 0.36f, 1f), out _);
            prevGuildBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.04f, 0.77f);
            prevGuildBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.18f, 0.87f);
            prevGuildBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            prevGuildBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            RectTransform guildBox = CreateUiPanel("GuildCard", panel, new Color(0.11f, 0.15f, 0.22f, 1f), cardSprite);
            guildBox.anchorMin = new Vector2(0.20f, 0.75f);
            guildBox.anchorMax = new Vector2(0.80f, 0.88f);
            guildBox.offsetMin = Vector2.zero;
            guildBox.offsetMax = Vector2.zero;

            RectTransform guildAccent = CreateUiPanel("GuildAccent", guildBox, Color.red, cardSprite);
            guildAccent.anchorMin = new Vector2(0f, 0f);
            guildAccent.anchorMax = new Vector2(0.025f, 1f);
            guildAccent.offsetMin = Vector2.zero;
            guildAccent.offsetMax = Vector2.zero;

            RectTransform guildIconRt = CreateUiPanel("GuildIcon", guildBox, Color.white, cardSprite);
            guildIconRt.anchorMin = new Vector2(0.045f, 0.12f);
            guildIconRt.anchorMax = new Vector2(0.21f, 0.88f);
            guildIconRt.offsetMin = Vector2.zero;
            guildIconRt.offsetMax = Vector2.zero;
            Image guildIconImg = guildIconRt.GetComponent<Image>();
            guildIconImg.preserveAspect = true;
            guildIconImg.raycastTarget = false;

            TMP_Text guildNameTxt = CreateTmpLabel("GuildNameText", guildBox, "Guild", 28, font, TextAlignmentOptions.Left, Color.white);
            guildNameTxt.fontStyle = FontStyles.Bold;
            guildNameTxt.rectTransform.anchorMin = new Vector2(0.24f, 0.52f);
            guildNameTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            guildNameTxt.rectTransform.offsetMin = Vector2.zero;
            guildNameTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text guildTraitTxt = CreateTmpLabel("GuildTraitText", guildBox, "Trait", 18, font, TextAlignmentOptions.TopLeft, new Color(0.80f, 0.86f, 0.94f, 1f));
            guildTraitTxt.enableAutoSizing = true;
            guildTraitTxt.fontSizeMin = 12;
            guildTraitTxt.fontSizeMax = 18;
            guildTraitTxt.rectTransform.anchorMin = new Vector2(0.24f, 0.06f);
            guildTraitTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.52f);
            guildTraitTxt.rectTransform.offsetMin = Vector2.zero;
            guildTraitTxt.rectTransform.offsetMax = Vector2.zero;

            Button nextGuildBtn = CreateStyledButton("NextGuildButton", panel, cardSprite, font, ">", 28, new Color(0.20f, 0.26f, 0.36f, 1f), out _);
            nextGuildBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.82f, 0.77f);
            nextGuildBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.96f, 0.87f);
            nextGuildBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            nextGuildBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Path Buttons (Aggressive / Balanced / Defensive)
            Button aggBtn = CreateStyledButton("AggressivePathButton", panel, cardSprite, font, "Aggressive", 22, new Color(0.20f, 0.24f, 0.32f, 1f), out _);
            aggBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.04f, 0.65f);
            aggBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.34f, 0.72f);
            aggBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            aggBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            Button balBtn = CreateStyledButton("BalancedPathButton", panel, cardSprite, font, "Balanced", 22, new Color(0.24f, 0.62f, 0.95f, 1f), out _);
            balBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.35f, 0.65f);
            balBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.65f, 0.72f);
            balBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            balBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            Button defBtn = CreateStyledButton("DefensivePathButton", panel, cardSprite, font, "Defensive", 22, new Color(0.20f, 0.24f, 0.32f, 1f), out _);
            defBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.66f, 0.65f);
            defBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.96f, 0.72f);
            defBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            defBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            TMP_Text pathDescTxt = CreateTmpLabel("PathDescText", panel, "Path Description", 19, font, TextAlignmentOptions.Center, new Color(0.84f, 0.90f, 0.96f, 1f));
            pathDescTxt.enableAutoSizing = true;
            pathDescTxt.fontSizeMin = 12;
            pathDescTxt.fontSizeMax = 19;
            pathDescTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.59f);
            pathDescTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.645f);
            pathDescTxt.rectTransform.offsetMin = Vector2.zero;
            pathDescTxt.rectTransform.offsetMax = Vector2.zero;

            // Terrain Selector
            Button prevTerrainBtn = CreateStyledButton("PrevTerrainButton", panel, cardSprite, font, "<", 26, new Color(0.20f, 0.26f, 0.36f, 1f), out _);
            prevTerrainBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.04f, 0.48f);
            prevTerrainBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.18f, 0.56f);
            prevTerrainBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            prevTerrainBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            RectTransform terrainBox = CreateUiPanel("TerrainCard", panel, new Color(0.11f, 0.14f, 0.20f, 1f), cardSprite);
            terrainBox.anchorMin = new Vector2(0.20f, 0.46f);
            terrainBox.anchorMax = new Vector2(0.80f, 0.575f);
            terrainBox.offsetMin = Vector2.zero;
            terrainBox.offsetMax = Vector2.zero;

            RectTransform terrainThumbRt = CreateUiPanel("TerrainThumbnail", terrainBox, Color.white, rectSprite);
            terrainThumbRt.anchorMin = new Vector2(0.025f, 0.12f);
            terrainThumbRt.anchorMax = new Vector2(0.26f, 0.88f);
            terrainThumbRt.offsetMin = Vector2.zero;
            terrainThumbRt.offsetMax = Vector2.zero;
            Image terrainThumbImg = terrainThumbRt.GetComponent<Image>();
            terrainThumbImg.preserveAspect = true;
            terrainThumbImg.raycastTarget = false;

            TMP_Text terrainNameTxt = CreateTmpLabel("TerrainNameText", terrainBox, "Terrain", 24, font, TextAlignmentOptions.Left, Color.white);
            terrainNameTxt.fontStyle = FontStyles.Bold;
            terrainNameTxt.rectTransform.anchorMin = new Vector2(0.29f, 0.52f);
            terrainNameTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            terrainNameTxt.rectTransform.offsetMin = Vector2.zero;
            terrainNameTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text terrainModsTxt = CreateTmpLabel("TerrainModsText", terrainBox, "Modifiers", 17, font, TextAlignmentOptions.TopLeft, new Color(0.84f, 0.88f, 0.94f, 1f));
            terrainModsTxt.enableAutoSizing = true;
            terrainModsTxt.fontSizeMin = 11;
            terrainModsTxt.fontSizeMax = 17;
            terrainModsTxt.rectTransform.anchorMin = new Vector2(0.29f, 0.06f);
            terrainModsTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.52f);
            terrainModsTxt.rectTransform.offsetMin = Vector2.zero;
            terrainModsTxt.rectTransform.offsetMax = Vector2.zero;

            Button nextTerrainBtn = CreateStyledButton("NextTerrainButton", panel, cardSprite, font, ">", 26, new Color(0.20f, 0.26f, 0.36f, 1f), out _);
            nextTerrainBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.82f, 0.48f);
            nextTerrainBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.96f, 0.56f);
            nextTerrainBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            nextTerrainBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Opponent & Pacing Mode Row
            Button oppCycleBtn = CreateStyledButton("CycleOpponentButton", panel, cardSprite, font, "Swap Enemy", 20, new Color(0.28f, 0.19f, 0.24f, 1f), out _);
            oppCycleBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.04f, 0.37f);
            oppCycleBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.27f, 0.44f);
            oppCycleBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            oppCycleBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            TMP_Text oppSummaryTxt = CreateTmpLabel("OpponentSummaryText", panel, "Opponent: Aqua (Balanced)", 20, font, TextAlignmentOptions.Left, Color.white);
            oppSummaryTxt.enableAutoSizing = true;
            oppSummaryTxt.fontSizeMin = 12;
            oppSummaryTxt.fontSizeMax = 20;
            oppSummaryTxt.rectTransform.anchorMin = new Vector2(0.29f, 0.37f);
            oppSummaryTxt.rectTransform.anchorMax = new Vector2(0.64f, 0.44f);
            oppSummaryTxt.rectTransform.offsetMin = Vector2.zero;
            oppSummaryTxt.rectTransform.offsetMax = Vector2.zero;

            Button pacingModeBtn = CreateStyledButton("PacingModeButton", panel, cardSprite, font, "Mode: Turn-Based (+25 EN/t)", 18, new Color(0.18f, 0.34f, 0.48f, 1f), out TMP_Text pacingModeTxt);
            pacingModeTxt.enableAutoSizing = true;
            pacingModeTxt.fontSizeMin = 11;
            pacingModeTxt.fontSizeMax = 18;
            pacingModeBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.66f, 0.37f);
            pacingModeBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.96f, 0.44f);
            pacingModeBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            pacingModeBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Loadout Move List Preview + Hold-to-Inspect Tooltip
            SpellTooltipPanel setupTooltip = BuildTooltipPanel(panel, cardSprite, rectSprite, font);
            setupTooltip.GetComponent<RectTransform>().anchorMin = new Vector2(0.06f, 0.36f);
            setupTooltip.GetComponent<RectTransform>().anchorMax = new Vector2(0.94f, 0.55f);

            RectTransform previewScrollRt = CreateUiPanel("LoadoutPreviewScroll", panel, new Color(0.04f, 0.05f, 0.08f, 0.72f), cardSprite);
            previewScrollRt.anchorMin = new Vector2(0.04f, 0.14f);
            previewScrollRt.anchorMax = new Vector2(0.96f, 0.35f);
            previewScrollRt.offsetMin = Vector2.zero;
            previewScrollRt.offsetMax = Vector2.zero;
            ScrollRect previewScroll = ConfigureVerticalMoveScroll(previewScrollRt, out RectTransform content, new RectOffset(10, 10, 8, 8), 12f);

            var previewBar = previewScrollRt.gameObject.AddComponent<SpellBarController>();
            SetPrivateField(previewBar, "buttonContainer", content);
            SetPrivateField(previewBar, "spellButtonPrefab", spellSlotPrefab);
            SetPrivateField(previewBar, "tooltipPanel", setupTooltip);
            SetPrivateField(previewBar, "scrollRect", previewScroll);

            // Start Battle CTA
            Button startBtn = CreateStyledButton("StartBattleButton", panel, cardSprite, font, "START BATTLE", 30, new Color(0.16f, 0.68f, 0.40f, 1f), out TMP_Text startTxt);
            startTxt.fontStyle = FontStyles.Bold;
            startBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.12f, 0.025f);
            startBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.88f, 0.115f);
            startBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            startBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Load Phase 1 Master Spec DataAssets into PreBattleSetupUI
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            var spellDb = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");

            var guilds = LoadAllAssets<GuildSO>("Assets/_AAOH/DataAssets/Guilds");
            var terrains = LoadAllAssets<TerrainSO>("Assets/_AAOH/DataAssets/Terrains");

            var setup = panel.gameObject.AddComponent<PreBattleSetupUI>();
            SetPrivateField(setup, "canvasGroup", setupCg);
            SetPrivateField(setup, "combatConfig", config);
            SetPrivateField(setup, "spellDatabase", spellDb);
            SetPrivateField(setup, "pathConfig", pathConfig);
            SetPrivateField(setup, "guilds", guilds);
            SetPrivateField(setup, "terrains", terrains);

            SetPrivateField(setup, "previousGuildButton", prevGuildBtn);
            SetPrivateField(setup, "nextGuildButton", nextGuildBtn);
            SetPrivateField(setup, "guildIconImage", guildIconImg);
            SetPrivateField(setup, "guildAccentImage", guildAccent.GetComponent<Image>());
            SetPrivateField(setup, "guildNameText", guildNameTxt);
            SetPrivateField(setup, "guildTraitText", guildTraitTxt);

            SetPrivateField(setup, "aggressivePathButton", aggBtn);
            SetPrivateField(setup, "balancedPathButton", balBtn);
            SetPrivateField(setup, "defensivePathButton", defBtn);
            SetPrivateField(setup, "pathDescriptionText", pathDescTxt);

            SetPrivateField(setup, "previousTerrainButton", prevTerrainBtn);
            SetPrivateField(setup, "nextTerrainButton", nextTerrainBtn);
            SetPrivateField(setup, "terrainThumbnailImage", terrainThumbImg);
            SetPrivateField(setup, "terrainNameText", terrainNameTxt);
            SetPrivateField(setup, "terrainModifiersText", terrainModsTxt);

            SetPrivateField(setup, "cycleOpponentButton", oppCycleBtn);
            SetPrivateField(setup, "opponentSummaryText", oppSummaryTxt);
            SetPrivateField(setup, "pacingModeButton", pacingModeBtn);
            SetPrivateField(setup, "pacingModeText", pacingModeTxt);
            SetPrivateField(setup, "loadoutPreviewBar", previewBar);
            SetPrivateField(setup, "startBattleButton", startBtn);

            return setup;
        }

        private static SpellButtonUI CreateOrUpdateSpellSlotPrefab(Sprite rectSprite, Sprite cardSprite, Sprite circleSprite, TMP_FontAsset font)
        {
            var root = new GameObject("SpellButton_Slot",
                typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(CanvasGroup));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(156f, 156f);

            Image bg = root.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.16f, 0.20f, 0.28f, 0.95f);

            // Top Elemental/Guild Accent Bar
            RectTransform accentRt = CreateUiPanel("ElementAccentBar", rt, Color.cyan, rectSprite);
            accentRt.anchorMin = new Vector2(0.08f, 0.905f);
            accentRt.anchorMax = new Vector2(0.92f, 0.965f);
            accentRt.offsetMin = Vector2.zero;
            accentRt.offsetMax = Vector2.zero;
            Image accentImg = accentRt.GetComponent<Image>();
            accentImg.raycastTarget = false;

            // Spell Icon emblem in upper half
            RectTransform iconRt = CreateUiPanel("SpellIcon", rt, Color.white, cardSprite);
            iconRt.anchorMin = new Vector2(0.26f, 0.49f);
            iconRt.anchorMax = new Vector2(0.74f, 0.89f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            Image iconImg = iconRt.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text nameTxt = CreateTmpLabel("SpellNameText", rt, "Move Name", 20, font, TextAlignmentOptions.Center, Color.white);
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 12;
            nameTxt.fontSizeMax = 20;
            nameTxt.raycastTarget = false;
            nameTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.24f);
            nameTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.50f);
            nameTxt.rectTransform.offsetMin = Vector2.zero;
            nameTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text costTxt = CreateTmpLabel("EnergyCostText", rt, "25 EN • 1t CD", 16, font, TextAlignmentOptions.Center, new Color(0.98f, 0.86f, 0.42f, 1f));
            costTxt.enableAutoSizing = true;
            costTxt.fontSizeMin = 11;
            costTxt.fontSizeMax = 16;
            costTxt.raycastTarget = false;
            costTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.05f);
            costTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.24f);
            costTxt.rectTransform.offsetMin = Vector2.zero;
            costTxt.rectTransform.offsetMax = Vector2.zero;

            // Radial 360 Cooldown Overlay (requires a non-null Sprite!)
            RectTransform radialRt = CreateUiPanel("RadialCooldownOverlay", rt, new Color(0.03f, 0.04f, 0.07f, 0.82f), circleSprite);
            radialRt.anchorMin = new Vector2(0.08f, 0.08f);
            radialRt.anchorMax = new Vector2(0.92f, 0.92f);
            radialRt.offsetMin = Vector2.zero;
            radialRt.offsetMax = Vector2.zero;
            Image radialImg = radialRt.GetComponent<Image>();
            radialImg.type = Image.Type.Filled;
            radialImg.fillMethod = Image.FillMethod.Radial360;
            radialImg.fillOrigin = (int)Image.Origin360.Top;
            radialImg.fillClockwise = false;
            radialImg.fillAmount = 0f;
            radialImg.enabled = false;
            radialImg.raycastTarget = false;

            TMP_Text cdTxt = CreateTmpLabel("CooldownCounterText", rt, "2", 42, font, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.30f, 1f));
            cdTxt.fontStyle = FontStyles.Bold;
            cdTxt.raycastTarget = false;
            StretchFull(cdTxt.rectTransform);
            cdTxt.enabled = false;

            TMP_Text stateBadgeTxt = CreateTmpLabel("StateBadgeText", rt, "LOW EN", 14, font, TextAlignmentOptions.Center, new Color(1f, 0.44f, 0.44f, 1f));
            stateBadgeTxt.fontStyle = FontStyles.Bold;
            stateBadgeTxt.enableAutoSizing = true;
            stateBadgeTxt.fontSizeMin = 10;
            stateBadgeTxt.fontSizeMax = 15;
            stateBadgeTxt.raycastTarget = false;
            stateBadgeTxt.rectTransform.anchorMin = new Vector2(0.10f, 0.72f);
            stateBadgeTxt.rectTransform.anchorMax = new Vector2(0.90f, 0.89f);
            stateBadgeTxt.rectTransform.offsetMin = Vector2.zero;
            stateBadgeTxt.rectTransform.offsetMax = Vector2.zero;
            stateBadgeTxt.enabled = false;

            var spellBtn = root.AddComponent<SpellButtonUI>();
            SetPrivateField(spellBtn, "backgroundImage", bg);
            SetPrivateField(spellBtn, "accentBarImage", accentImg);
            SetPrivateField(spellBtn, "spellIconImage", iconImg);
            SetPrivateField(spellBtn, "radialCooldownOverlay", radialImg);
            SetPrivateField(spellBtn, "buttonCanvasGroup", root.GetComponent<CanvasGroup>());
            SetPrivateField(spellBtn, "spellNameText", nameTxt);
            SetPrivateField(spellBtn, "energyCostText", costTxt);
            SetPrivateField(spellBtn, "cooldownCounterText", cdTxt);
            SetPrivateField(spellBtn, "stateBadgeText", stateBadgeTxt);
            SetPrivateField(spellBtn, "targetWidthPx", 156f);
            SetPrivateField(spellBtn, "targetHeightPx", 156f);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, SpellSlotPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<SpellButtonUI>();
        }

        private static StatusBadgeItemUI CreateOrUpdateStatusBadgePrefab(Sprite cardSprite, TMP_FontAsset font)
        {
            var root = new GameObject("StatusBadge_Item", typeof(RectTransform), typeof(LayoutElement), typeof(Image));
            var le = root.GetComponent<LayoutElement>();
            le.minWidth = 98f;
            le.minHeight = 28f;
            le.preferredWidth = 122f;
            le.preferredHeight = 28f;

            Image bg = root.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.85f, 0.32f, 0.16f, 0.95f);
            bg.raycastTarget = false;

            RectTransform iconRt = CreateUiPanel("StatusIcon", root.GetComponent<RectTransform>(), Color.white, cardSprite);
            iconRt.anchorMin = new Vector2(0.04f, 0.14f);
            iconRt.anchorMax = new Vector2(0.22f, 0.86f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            Image iconImg = iconRt.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text labelTxt = CreateTmpLabel("Label", root.GetComponent<RectTransform>(), "Burn", 14, font, TextAlignmentOptions.Left, Color.white);
            labelTxt.fontStyle = FontStyles.Bold;
            labelTxt.raycastTarget = false;
            labelTxt.rectTransform.anchorMin = new Vector2(0.25f, 0f);
            labelTxt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            labelTxt.rectTransform.offsetMin = Vector2.zero;
            labelTxt.rectTransform.offsetMax = Vector2.zero;

            TMP_Text durTxt = CreateTmpLabel("Duration", root.GetComponent<RectTransform>(), "3t", 14, font, TextAlignmentOptions.Right, Color.white);
            durTxt.fontStyle = FontStyles.Bold;
            durTxt.raycastTarget = false;
            durTxt.rectTransform.anchorMin = new Vector2(0.75f, 0f);
            durTxt.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            durTxt.rectTransform.offsetMin = Vector2.zero;
            durTxt.rectTransform.offsetMax = Vector2.zero;

            var badge = root.AddComponent<StatusBadgeItemUI>();
            SetPrivateField(badge, "backgroundImage", bg);
            SetPrivateField(badge, "iconImage", iconImg);
            SetPrivateField(badge, "labelText", labelTxt);
            SetPrivateField(badge, "durationText", durTxt);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, StatusBadgePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<StatusBadgeItemUI>();
        }

        private static FloatingCombatTextItem CreateOrUpdateFloatingTextPrefab(TMP_FontAsset font)
        {
            var root = new GameObject("FloatingCombatText_Item", typeof(RectTransform), typeof(CanvasGroup));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 54f);

            TMP_Text txt = CreateTmpLabel("Label", rt, "-100", 34, font, TextAlignmentOptions.Center, Color.white);
            txt.fontStyle = FontStyles.Bold;
            txt.raycastTarget = false;
            StretchFull(txt.rectTransform);

            var item = root.AddComponent<FloatingCombatTextItem>();
            SetPrivateField(item, "labelText", txt);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, FloatingTextPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<FloatingCombatTextItem>();
        }

        private static GameObject CreateOrUpdateProjectileVfxPrefab()
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "SpellProjectile_FallbackVFX";
            orb.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            Collider col = orb.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(orb, ProjectileVfxPrefabPath);
            UnityEngine.Object.DestroyImmediate(orb);
            return saved;
        }

        private static Slider CreateBarSlider(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite rectSprite,
            TMP_FontAsset font,
            Color fillColor,
            Color bgColor,
            string defaultLabel,
            out TMP_Text valueText)
        {
            RectTransform root = CreateUiPanel(name, parent, new Color(0f, 0f, 0f, 0f), null);
            root.anchorMin = anchorMin;
            root.anchorMax = anchorMax;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 1000f;
            slider.value = 1000f;

            RectTransform bgRt = CreateUiPanel("Background", root, bgColor, rectSprite);
            StretchFull(bgRt);
            bgRt.GetComponent<Image>().raycastTarget = false;

            RectTransform fillArea = CreateUiPanel("Fill Area", root, new Color(0f, 0f, 0f, 0f), null);
            StretchFull(fillArea);

            RectTransform fill = CreateUiPanel("Fill", fillArea, fillColor, rectSprite);
            StretchFull(fill);
            fill.GetComponent<Image>().raycastTarget = false;
            slider.fillRect = fill;

            valueText = CreateTmpLabel("ValueText", root, defaultLabel, 18, font, TextAlignmentOptions.Center, Color.white);
            valueText.fontStyle = FontStyles.Bold;
            valueText.enableAutoSizing = true;
            valueText.fontSizeMin = 12;
            valueText.fontSizeMax = 18;
            valueText.raycastTarget = false;
            StretchFull(valueText.rectTransform);

            return slider;
        }

        private static Button CreateStyledButton(
            string name,
            RectTransform parent,
            Sprite bgSprite,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color bgColor,
            out TMP_Text labelText)
        {
            RectTransform rt = CreateUiPanel(name, parent, bgColor, bgSprite);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();

            labelText = CreateTmpLabel("Text", rt, label, fontSize, font, TextAlignmentOptions.Center, Color.white);
            labelText.fontStyle = FontStyles.Bold;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 12;
            labelText.fontSizeMax = fontSize;
            labelText.raycastTarget = false;
            StretchFull(labelText.rectTransform);

            return btn;
        }

        private static RectTransform CreateUiPanel(string name, RectTransform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            if (color.a > 0f || sprite != null)
            {
                var img = go.AddComponent<Image>();
                img.color = color;
                img.sprite = sprite;
                if (sprite != null && sprite.border != Vector4.zero)
                {
                    img.type = Image.Type.Sliced;
                }
            }

            return rt;
        }

        private static TMP_Text CreateTmpLabel(
            string name,
            RectTransform parent,
            string text,
            float fontSize,
            TMP_FontAsset font,
            TextAlignmentOptions alignment,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            return tmp;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Canvas AttachSubCanvas(GameObject go, bool interactive, bool overrideSorting = false, int sortingOrder = 10)
        {
            if (!go.TryGetComponent(out Canvas subCanvas))
            {
                subCanvas = go.AddComponent<Canvas>();
            }
            subCanvas.pixelPerfect = false;
            if (overrideSorting)
            {
                subCanvas.overrideSorting = true;
                subCanvas.sortingOrder = sortingOrder;
            }

            if (interactive && !go.TryGetComponent(out GraphicRaycaster _))
            {
                go.AddComponent<GraphicRaycaster>();
            }

            return subCanvas;
        }

        private static void CreateStaticCardBackdrop(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            Sprite cardSprite)
        {
            RectTransform rt = CreateUiPanel(name, parent, color, cardSprite);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (rt.TryGetComponent(out Image img))
            {
                img.raycastTarget = false;
            }
        }

        private static Sprite EnsureSolidUiSprite(string assetPath, int size, bool rounded, bool circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float cornerRadius = size * 0.18f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = 1f;
                    if (circle)
                    {
                        float dx = x - half;
                        float dy = y - half;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        alpha = Mathf.Clamp01((half - dist) * 1.5f);
                    }
                    else if (rounded)
                    {
                        float rx = Mathf.Max(0f, Mathf.Abs(x - half) - (half - cornerRadius));
                        float ry = Mathf.Max(0f, Mathf.Abs(y - half) - (half - cornerRadius));
                        float dist = Mathf.Sqrt(rx * rx + ry * ry);
                        alpha = Mathf.Clamp01((cornerRadius - dist) * 1.5f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                if (rounded)
                {
                    int b = Mathf.RoundToInt(size * 0.22f);
                    importer.spriteBorder = new Vector4(b, b, b, b);
                }
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureTextMeshProResources()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                return;
            }

            TMPro.TMP_PackageResourceImporter.ImportResources(importEssentials: true, importExamples: false, interactive: false);
            AssetDatabase.Refresh();
        }

        private static TMP_FontAsset ResolveDefaultTmpFont()
        {
            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (liberation != null)
            {
                return liberation;
            }

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset") && TMP_Settings.instance != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            return null;
        }

        private static void EnsureCanonicalDataAssets()
        {
            var spellDb = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            if (spellDb == null || spellDb.Spells.Count < 30 ||
                AssetDatabase.LoadAssetAtPath<StatusEffectSO>("Assets/_AAOH/DataAssets/StatusEffects/Status_FIRE_CLOAK.asset") == null)
            {
                AAOHPhase1MasterPopulator.PopulateAllMasterData();
            }
        }

        private static List<T> LoadAllAssets<T>(string folder) where T : UnityEngine.Object
        {
            var result = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            string[] paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            }
            Array.Sort(paths, StringComparer.Ordinal);
            foreach (string path in paths)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                {
                    result.Add(asset);
                }
            }
            return result;
        }

        private static T LoadPrefabComponent<T>(string prefabPath) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            T comp = go != null ? go.GetComponent<T>() : null;
            if (comp == null)
            {
                Debug.LogError($"[AAOH UI Builder] Failed to load '{typeof(T).Name}' from prefab '{prefabPath}'.");
            }
            return comp;
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            const string mainMenuScenePath = "Assets/_AAOH/Scenes/AAOH_MainMenu.unity";
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool foundMenu = false;
            bool foundTarget = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].path, mainMenuScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    list[i].enabled = true;
                    foundMenu = true;
                }
                else if (string.Equals(list[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    list[i].enabled = true;
                    foundTarget = true;
                }
            }

            if (!foundMenu && AssetDatabase.LoadAssetAtPath<SceneAsset>(mainMenuScenePath) != null)
            {
                list.Insert(0, new EditorBuildSettingsScene(mainMenuScenePath, true));
            }

            if (!foundTarget)
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var so = new SerializedObject((UnityEngine.Object)target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[AAOH UI Builder] SerializedProperty '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }

            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                prop.objectReferenceValue = value as UnityEngine.Object;
            }
            else if (prop.propertyType == SerializedPropertyType.Boolean && value is bool b)
            {
                prop.boolValue = b;
            }
            else if (prop.propertyType == SerializedPropertyType.Enum && value != null)
            {
                prop.intValue = System.Convert.ToInt32(value);
            }
            else if (prop.propertyType == SerializedPropertyType.Integer && value is int iVal)
            {
                prop.intValue = iVal;
            }
            else if (prop.propertyType == SerializedPropertyType.Float && value is float fVal)
            {
                prop.floatValue = fVal;
            }
            else if (prop.propertyType == SerializedPropertyType.Vector3 && value is Vector3 v3)
            {
                prop.vector3Value = v3;
            }
            else if (prop.isArray && value is System.Collections.IList list)
            {
                prop.ClearArray();
                for (int i = 0; i < list.Count; i++)
                {
                    prop.InsertArrayElementAtIndex(i);
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i] as UnityEngine.Object;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material GetOrCreateDefaultArenaPlatformMaterial()
        {
            const string matDir = "Assets/_AAOH/Art/Placeholders/Materials";
            const string matPath = matDir + "/Mat_ArenaPlatformDefault.mat";
            EnsureFolder("Assets/_AAOH", "Art");
            EnsureFolder("Assets/_AAOH/Art", "Placeholders");
            EnsureFolder("Assets/_AAOH/Art/Placeholders", "Materials");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (urpLit == null)
                {
                    return null;
                }
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", new Color(0.11f, 0.13f, 0.18f, 1f));
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", new Color(0.11f, 0.13f, 0.18f, 1f));
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.38f);
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", 0.15f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static BattleHitFxConfigSO EnsureBattleHitFxConfigAsset()
        {
            const string configDir = "Assets/_AAOH/DataAssets/Config";
            const string configPath = configDir + "/BattleHitFxConfig.asset";
            EnsureFolder("Assets/_AAOH", "DataAssets");
            EnsureFolder("Assets/_AAOH/DataAssets", "Config");

            BattleHitFxConfigSO existing = AssetDatabase.LoadAssetAtPath<BattleHitFxConfigSO>(configPath);
            if (existing != null)
            {
                return existing;
            }

            BattleHitFxConfigSO created = ScriptableObject.CreateInstance<BattleHitFxConfigSO>();
            AssetDatabase.CreateAsset(created, configPath);
            EditorUtility.SetDirty(created);
            return created;
        }

        private static BattleLogConfigSO EnsureBattleLogConfigAsset()
        {
            const string configDir = "Assets/_AAOH/DataAssets/Config";
            const string configPath = configDir + "/BattleLogConfig.asset";
            EnsureFolder("Assets/_AAOH", "DataAssets");
            EnsureFolder("Assets/_AAOH/DataAssets", "Config");

            BattleLogConfigSO existing = AssetDatabase.LoadAssetAtPath<BattleLogConfigSO>(configPath);
            if (existing != null)
            {
                return existing;
            }

            BattleLogConfigSO created = ScriptableObject.CreateInstance<BattleLogConfigSO>();
            AssetDatabase.CreateAsset(created, configPath);
            EditorUtility.SetDirty(created);
            return created;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "Scenes");
            EnsureFolder("Assets/_AAOH", "UI");
            EnsureFolder("Assets/_AAOH/UI", "Sprites");
            EnsureFolder("Assets/_AAOH", "Prefabs");
            EnsureFolder("Assets/_AAOH/Prefabs", "UI");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
