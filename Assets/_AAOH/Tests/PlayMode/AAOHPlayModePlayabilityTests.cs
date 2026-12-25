using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace AAOH.Tests.PlayMode
{
    public sealed class AAOHPlayModePlayabilityTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private float _savedTimeScale = 1f;
        private string _sceneToUnloadName;

        [SetUp]
        public void SetUp()
        {
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            _sceneToUnloadName = null;
            GuildColorThemes.ClearCurrentOpponentGuild();
            AAOHPlayerPreferences.ResetAllPreferences();
            AAOHSceneLaunchArgs.IsSingleplayerSession = false;
            AAOHSceneLaunchArgs.OpenMultiplayerLobbyOnBattleLoad = false;
            AAOHMainMenuMusicPlayer.ShutdownImmediate();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _savedTimeScale;
            GuildColorThemes.ClearCurrentOpponentGuild();
            AAOHPlayerPreferences.ResetAllPreferences();
            AAOHSceneLaunchArgs.IsSingleplayerSession = false;
            AAOHSceneLaunchArgs.OpenMultiplayerLobbyOnBattleLoad = false;
            AAOHMainMenuMusicPlayer.ShutdownImmediate();
            GameObject netRoot = GameObject.Find("AAOH_NetRoot");
            if (netRoot != null)
            {
                Object.Destroy(netRoot);
            }
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                {
                    Object.Destroy(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            if (!string.IsNullOrEmpty(_sceneToUnloadName))
            {
                Scene loaded = SceneManager.GetSceneByName(_sceneToUnloadName);
                if (loaded.IsValid() && loaded.isLoaded)
                {
                    Scene fresh = SceneManager.CreateScene("AAOH_TestReset_" + System.Guid.NewGuid().ToString("N"));
                    SceneManager.SetActiveScene(fresh);
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(loaded);
                    while (unloadOp != null && !unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
                _sceneToUnloadName = null;
            }
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null)
            {
                _cleanup.Add(obj);
            }
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Expected canonical asset at '{path}'.");
            return asset;
#else
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator BattleConsoleTester_PlayMode_CompletesFullCanonicalMatchOverFrames()
        {
            var go = Track(new GameObject("BattleConsoleTester_PlayMode"));
            var tester = go.AddComponent<BattleConsoleTester>();

            CombatConfigSO config = LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            SpellDatabaseSO spellDb = LoadAsset<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            TerrainSO terrain = LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            GuildSO magma = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
            GuildSO aqua = LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset");
            CombatPathSO agg = LoadAsset<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Aggressive.asset");
            CombatPathSO bal = LoadAsset<CombatPathSO>("Assets/_AAOH/DataAssets/Paths/Path_Balanced.asset");

            SetPrivateField(tester, "combatConfig", config);
            SetPrivateField(tester, "spellDatabase", spellDb);
            SetPrivateField(tester, "terrain", terrain);
            SetPrivateField(tester, "playerGuild", magma);
            SetPrivateField(tester, "playerPath", agg);
            SetPrivateField(tester, "opponentGuild", aqua);
            SetPrivateField(tester, "opponentPath", bal);
            SetPrivateField(tester, "stepDelaySeconds", 0.005f);
            SetPrivateField(tester, "autoStartOnPlay", true);

            // Let Start() launch and Update() advance turns across PlayMode frames
            float timeout = 5f;
            float start = Time.realtimeSinceStartup;
            yield return null;

            while (tester.CombatManager != null && tester.CombatManager.IsMatchActive && Time.realtimeSinceStartup - start < timeout)
            {
                yield return null;
            }

            Assert.IsNotNull(tester.CombatManager);
            Assert.IsNotNull(tester.CombatManager.State);
            Assert.IsFalse(tester.CombatManager.IsMatchActive, "Match should reach a decisive outcome within timeout.");
            Assert.AreNotEqual(BattleOutcome.InProgress, tester.CombatManager.State.Outcome);
            Assert.Greater(tester.CombatManager.State.TurnNumber, 1);
        }

        [UnityTest]
        public IEnumerator OpponentHitboxAndArenaRig_PlayMode_StandInWizardAndTabletopWork()
        {
            var camGo = Track(new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.pixelRect = new Rect(0f, 0f, 1080f, 1920f);
            cam.fieldOfView = 60f;
            camGo.transform.position = new Vector3(0f, 1.1f, -0.5f);
            camGo.transform.LookAt(new Vector3(0f, 0.9f, 3f));

            var arenaRoot = Track(new GameObject("ArenaRoot")).transform;
            var rigGo = Track(new GameObject("ArenaRig", typeof(ARArenaManager), typeof(ArenaModeController), typeof(ArenaVisualController)));
            var arenaMgr = rigGo.GetComponent<ARArenaManager>();
            var modeCtrl = rigGo.GetComponent<ArenaModeController>();
            var visualCtrl = rigGo.GetComponent<ArenaVisualController>();

            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);
            SetPrivateField(arenaMgr, "activeCamera", cam);
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);
            SetPrivateField(modeCtrl, "arCamera", cam);
            SetPrivateField(modeCtrl, "forceNonArInEditor", true);

            GameObject hitboxPrefab = LoadAsset<GameObject>("Assets/_AAOH/Prefabs/OpponentHitbox_StandIn.prefab");
            GameObject hitboxGo = Track(Object.Instantiate(hitboxPrefab, new Vector3(0f, 0f, 3f), Quaternion.identity));
            var hitbox = hitboxGo.GetComponent<OpponentHitbox>();
            var spriteSource = hitboxGo.GetComponent<SpriteOpponentStandInSource>();
            var realTimeBridge = hitboxGo.GetComponent<RealTimePersonDetectionBridge>();

            yield return null;
            yield return null;

            // Tabletop auto-selection in Editor
            Assert.AreEqual(ArenaPlayMode.NonARTabletop, modeCtrl.ActiveMode);
            Assert.IsTrue(modeCtrl.IsNonARMode);

            // Wizard sprite stand-in visibility & spatial raycast targeting
            Assert.IsTrue(hitbox.IsTargetable);
            Assert.IsTrue(spriteSource.SpriteRenderer.enabled);
            Assert.AreEqual("TempOpponentWizard", spriteSource.SpriteRenderer.sprite.name);

            Physics.SyncTransforms();
            Vector3 centerScreen = cam.WorldToScreenPoint(hitboxGo.transform.position + Vector3.up * 0.9f);
            bool hit = hitbox.TryScreenRaycast(centerScreen, cam, 15f, out OpponentHitReport report);
            Assert.IsTrue(hit, "PlayMode camera raycast should hit OpponentHitbox_StandIn.");
            Assert.AreEqual(OpponentHitZone.Torso, report.HitZone);

            // Arena placement, scaling & locking
            arenaMgr.PlaceArenaAtPose(new Pose(new Vector3(0f, 0f, 2.5f), Quaternion.identity));
            Assert.AreEqual(ArenaPlacementState.PlacedAdjustable, arenaMgr.PlacementState);
            ArenaGestureEvaluator.ApplyClampedUniformScale(arenaRoot, 1.4f, 0.35f, 2.5f);
            Assert.That(arenaRoot.localScale.x, Is.EqualTo(1.4f).Within(0.001f));
            arenaMgr.LockArena();
            Assert.IsTrue(arenaMgr.IsArenaLocked);

            // Runtime swap from Sprite stand-in to Real-Time Person Detector
            hitbox.SetTrackingSource(realTimeBridge);
            yield return null;
            Assert.IsFalse(spriteSource.SpriteRenderer.enabled);
            realTimeBridge.PushWorldPersonDetection(new Vector3(0f, 0f, 3.2f), new Vector3(0.85f, 1.85f, 0.45f), 0.95f);
            Assert.IsTrue(hitbox.IsTargetable);
        }

        [UnityTest]
        public IEnumerator FullPlayableGameLoop_SetupBattleHudVfxAudioAndRematch_WorksEndToEnd()
        {
            // 1. Canonical Data Assets
            CombatConfigSO config = LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            SpellDatabaseSO spellDb = LoadAsset<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            CombatPathConfigSO pathConfig = LoadAsset<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");

            var guilds = new List<GuildSO>
            {
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Gambit.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_HolyTrinity.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Plasma.asset")
            };

            var terrains = new List<TerrainSO>
            {
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_AncientBasin.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_CelestialCourt.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_FloodedTemple.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_FrozenExpanse.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_NullNexus.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_Skyreach.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_TempestSanctum.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_UmbralHollow.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VerdantWilds.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset")
            };

            // 2. Scene Camera, EventSystem & Managers
            var camGo = Track(new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 1.45f, -2.6f);
            camGo.transform.LookAt(new Vector3(0f, 0.5f, 0f));

            Track(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)));
            Track(new GameObject("MobilePerf", typeof(MobilePerformanceConfig)));

            var audioGo = Track(new GameObject("AudioManager", typeof(AudioManager)));
            var audioMgr = audioGo.GetComponent<AudioManager>();

            var vfxPrefab = Track(new GameObject("VfxProjPrefab"));
            vfxPrefab.SetActive(false);

            var vfxGo = Track(new GameObject("VFXPoolManager", typeof(VFXPoolManager)));
            var vfxMgr = vfxGo.GetComponent<VFXPoolManager>();
            SetPrivateField(vfxMgr, "defaultCastVfxPrefab", vfxPrefab);
            SetPrivateField(vfxMgr, "standardImpactVfxPrefab", vfxPrefab);

            // 3. Arena & Hitbox Rig
            var arenaRoot = Track(new GameObject("ArenaRoot")).transform;
            var terrainMount = Track(new GameObject("TerrainMount")).transform;
            var pAnchor = Track(new GameObject("PlayerAnchor")).transform;
            var oAnchor = Track(new GameObject("OpponentAnchor")).transform;
            terrainMount.SetParent(arenaRoot, false);
            pAnchor.SetParent(arenaRoot, false);
            oAnchor.SetParent(arenaRoot, false);
            pAnchor.localPosition = new Vector3(0f, 0f, -1.2f);
            oAnchor.localPosition = new Vector3(0f, 0f, 1.2f);

            var fallbackFloor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            fallbackFloor.transform.SetParent(arenaRoot, false);
            fallbackFloor.transform.localScale = new Vector3(2f, 0.05f, 2f);

            GameObject hitboxPrefab = LoadAsset<GameObject>("Assets/_AAOH/Prefabs/OpponentHitbox_StandIn.prefab");
            GameObject hitboxGo = Track(Object.Instantiate(hitboxPrefab, oAnchor));
            hitboxGo.transform.localPosition = Vector3.zero;
            var opponentHitbox = hitboxGo.GetComponent<OpponentHitbox>();

            var arenaRig = Track(new GameObject("ArenaRig", typeof(ARArenaManager), typeof(ArenaModeController), typeof(ArenaVisualController)));
            var arenaMgr = arenaRig.GetComponent<ARArenaManager>();
            var modeCtrl = arenaRig.GetComponent<ArenaModeController>();
            var visualCtrl = arenaRig.GetComponent<ArenaVisualController>();
            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);
            SetPrivateField(arenaMgr, "activeCamera", cam);
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);
            SetPrivateField(modeCtrl, "arCamera", cam);
            SetPrivateField(visualCtrl, "terrainMountPoint", terrainMount);
            SetPrivateField(visualCtrl, "playerAnchor", pAnchor);
            SetPrivateField(visualCtrl, "opponentAnchor", oAnchor);
            SetPrivateField(visualCtrl, "opponentHitbox", opponentHitbox);
            SetPrivateField(visualCtrl, "fallbackSurfaceRenderer", fallbackFloor.GetComponent<Renderer>());
            SetPrivateField(visualCtrl, "defaultFallbackProjectilePrefab", vfxPrefab);

            // 4. Mobile UI Canvas Hierarchy
            var canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MobileCanvasScalerAdapter)));
            var safeGo = Track(new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter)));
            safeGo.transform.SetParent(canvasGo.transform, false);

            // PreBattleSetupUI
            var setupGo = new GameObject("PreBattleSetupPanel", typeof(RectTransform), typeof(PreBattleSetupUI));
            setupGo.transform.SetParent(safeGo.transform, false);
            var setupUi = setupGo.GetComponent<PreBattleSetupUI>();
            var setupGuildTxt = new GameObject("SetupGuildTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            setupGuildTxt.transform.SetParent(setupGo.transform, false);
            var setupTerrainTxt = new GameObject("SetupTerrainTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            setupTerrainTxt.transform.SetParent(setupGo.transform, false);
            SetPrivateField(setupUi, "combatConfig", config);
            SetPrivateField(setupUi, "spellDatabase", spellDb);
            SetPrivateField(setupUi, "pathConfig", pathConfig);
            SetPrivateField(setupUi, "guilds", guilds);
            SetPrivateField(setupUi, "terrains", terrains);
            SetPrivateField(setupUi, "guildNameText", setupGuildTxt);
            SetPrivateField(setupUi, "terrainNameText", setupTerrainTxt);

            // BattleHUDController + SpellBar + Tooltip + Popups + Modal
            var hudGo = new GameObject("BattleHUDPanel", typeof(RectTransform), typeof(BattleHUDController));
            hudGo.transform.SetParent(safeGo.transform, false);
            var hud = hudGo.GetComponent<BattleHUDController>();

            var pHpSlider = new GameObject("PHp", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var pEnSlider = new GameObject("PEn", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var oHpSlider = new GameObject("OHp", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var oEnSlider = new GameObject("OEn", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var turnTxt = new GameObject("TurnTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            pHpSlider.transform.SetParent(hudGo.transform, false);
            pEnSlider.transform.SetParent(hudGo.transform, false);
            oHpSlider.transform.SetParent(hudGo.transform, false);
            oEnSlider.transform.SetParent(hudGo.transform, false);
            turnTxt.transform.SetParent(hudGo.transform, false);

            // SpellBar + Prefab + Tooltip
            var slotPrefabGo = new GameObject("SpellSlotPrefab", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(CanvasGroup));
            slotPrefabGo.transform.SetParent(hudGo.transform, false);
            var radialOverlay = new GameObject("Radial", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            radialOverlay.transform.SetParent(slotPrefabGo.transform, false);
            var cdText = new GameObject("CdText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            cdText.transform.SetParent(slotPrefabGo.transform, false);
            var spellTitle = new GameObject("NameText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            spellTitle.transform.SetParent(slotPrefabGo.transform, false);
            var spellSlotPrefab = slotPrefabGo.AddComponent<SpellButtonUI>();
            SetPrivateField(spellSlotPrefab, "radialCooldownOverlay", radialOverlay);
            SetPrivateField(spellSlotPrefab, "cooldownCounterText", cdText);
            SetPrivateField(spellSlotPrefab, "spellNameText", spellTitle);
            SetPrivateField(spellSlotPrefab, "buttonCanvasGroup", slotPrefabGo.GetComponent<CanvasGroup>());
            slotPrefabGo.SetActive(false);

            var tooltipGo = new GameObject("TooltipPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(SpellTooltipPanel));
            tooltipGo.transform.SetParent(hudGo.transform, false);
            var tooltipName = new GameObject("TooltipName", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            tooltipName.transform.SetParent(tooltipGo.transform, false);
            var tooltipPanel = tooltipGo.GetComponent<SpellTooltipPanel>();
            SetPrivateField(tooltipPanel, "canvasGroup", tooltipGo.GetComponent<CanvasGroup>());
            SetPrivateField(tooltipPanel, "spellNameText", tooltipName);

            var spellBarGo = new GameObject("SpellBar", typeof(RectTransform), typeof(SpellBarController));
            spellBarGo.transform.SetParent(hudGo.transform, false);
            var spellBar = spellBarGo.GetComponent<SpellBarController>();
            SetPrivateField(spellBar, "buttonContainer", spellBarGo.transform);
            SetPrivateField(spellBar, "spellButtonPrefab", spellSlotPrefab);
            SetPrivateField(spellBar, "tooltipPanel", tooltipPanel);

            // Result Modal
            var modalGo = new GameObject("ResultModal", typeof(RectTransform), typeof(BattleResultModalUI));
            modalGo.transform.SetParent(hudGo.transform, false);
            var modalTitle = new GameObject("ModalTitle", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            modalTitle.transform.SetParent(modalGo.transform, false);
            var modal = modalGo.GetComponent<BattleResultModalUI>();
            SetPrivateField(modal, "titleText", modalTitle);

            SetPrivateField(hud, "playerHealthBar", pHpSlider);
            SetPrivateField(hud, "playerEnergyBar", pEnSlider);
            SetPrivateField(hud, "opponentHealthBar", oHpSlider);
            SetPrivateField(hud, "opponentEnergyBar", oEnSlider);
            SetPrivateField(hud, "turnBannerText", turnTxt);
            SetPrivateField(hud, "spellBar", spellBar);
            SetPrivateField(hud, "resultModal", modal);

            // Coordinator & Bridge
            var coordinatorGo = Track(new GameObject("BattleCoordinator"));
            coordinatorGo.SetActive(false);
            var session = coordinatorGo.AddComponent<BattleSessionController>();
            var hudBridge = coordinatorGo.AddComponent<ArenaHudBridge>();

            SetPrivateField(session, "setupUI", setupUi);
            SetPrivateField(session, "battleHud", hud);
            SetPrivateField(session, "audioManager", audioMgr);
            SetPrivateField(session, "vfxPoolManager", vfxMgr);

            SetPrivateField(hudBridge, "battleSession", session);
            SetPrivateField(hudBridge, "arenaManager", arenaMgr);
            SetPrivateField(hudBridge, "arenaModeController", modeCtrl);
            SetPrivateField(hudBridge, "arenaVisualController", visualCtrl);
            SetPrivateField(hudBridge, "vfxPoolManager", vfxMgr);

            coordinatorGo.SetActive(true);

            // Allow Awake() & Start() to execute
            yield return null;
            yield return null;

            Assert.IsTrue(setupGo.activeSelf, "PreBattleSetupUI should be active initially.");
            Assert.IsFalse(hudGo.activeSelf, "BattleHUD should remain hidden during setup.");
            Assert.IsTrue(audioMgr.IsBound);
            Assert.IsTrue(vfxMgr.IsBound);

            // Select Guild/Path/Terrain (default terrain is Volcanic Ruins = terrains[9]) & Launch Match
            setupUi.CycleGuild(3); // -> Magma
            setupUi.SelectPath(CombatPathType.Aggressive);
            Assert.AreEqual(terrains[9], setupUi.BuildMatchSetup().Terrain, "Default terrain should initialize to Volcanic Ruins.");
            setupUi.CycleTerrain(-1);
            setupUi.CycleTerrain(1);
            setupUi.ConfirmAndStartBattle();

            yield return null;

            Assert.IsFalse(setupGo.activeSelf, "Setup panel must hide once battle starts.");
            Assert.IsTrue(hudGo.activeSelf, "Battle HUD must show once battle starts.");
            Assert.GreaterOrEqual(spellBar.Slots.Count, 5, "Spell bar should instantiate canonical guild spell buttons.");
            Assert.AreEqual(terrains[9], visualCtrl.CurrentTerrain);
            Assert.AreEqual(CombatantId.Player, session.CombatManager.State.ActiveCombatantId);

            // Verify hold-to-inspect tooltip works in PlayMode
            SpellButtonUI firstSlot = spellBar.Slots[0];
            firstSlot.SimulateHoldInspect(true);
            Assert.IsTrue(tooltipGo.activeSelf, "Hold-to-inspect should display SpellTooltipPanel.");
            firstSlot.SimulateHoldInspect(false);
            Assert.IsFalse(tooltipGo.activeSelf);

            // Play turns interactively until decisive outcome
            int hitboxHits = 0;
            opponentHitbox.OnHitDetected += (_, __) => hitboxHits++;
            Time.timeScale = 10f;

            float deadline = Time.realtimeSinceStartup + 8f;
            int playerCasts = 0;
            while (session.CombatManager.IsMatchActive && Time.realtimeSinceStartup < deadline)
            {
                if (session.CombatManager.State.ActiveCombatantId == CombatantId.Player)
                {
                    bool tapped = false;
                    for (int i = 0; i < spellBar.Slots.Count; i++)
                    {
                        SpellButtonUI slot = spellBar.Slots[i];
                        if (slot.gameObject.activeSelf && slot.BoundSpell != null && slot.SimulateTap())
                        {
                            playerCasts++;
                            tapped = true;
                            break;
                        }
                    }

                    Assert.IsTrue(tapped, "At least one spell (or fallback Struggle) must always be castable on Player turn.");
                }

                yield return null;
            }

            Assert.IsFalse(session.CombatManager.IsMatchActive, "Interactive Player-vs-AI match should finish cleanly.");
            Assert.AreNotEqual(BattleOutcome.InProgress, session.CombatManager.State.Outcome);
            Assert.GreaterOrEqual(playerCasts, 1);
            Assert.IsTrue(modalGo.activeSelf, "BattleResultModalUI should open when match ends.");
            Assert.GreaterOrEqual(hitboxHits, 1, "Projectile impact VFX should notify OpponentHitbox during combat.");

            // Test Rematch & Return to Setup
            session.RestartLastMatch();
            yield return null;
            Assert.IsTrue(session.CombatManager.IsMatchActive);
            Assert.AreEqual(1, session.CombatManager.State.RoundNumber);
            Assert.IsFalse(modalGo.activeSelf);

            session.ReturnToSetup();
            yield return null;
            Assert.IsTrue(setupGo.activeSelf);
            Assert.IsFalse(hudGo.activeSelf);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator BuiltBattleScene_LoadsHealthAndMoveListUI_WithWorkingRadialCooldowns()
        {
            const string scenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
            Assert.IsTrue(System.IO.File.Exists(scenePath), $"Expected generated scene at '{scenePath}'.");

            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_Battle";
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            var setupUi = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            var battleHud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);
            var audioMgr = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            var trackingCtrl = Object.FindAnyObjectByType<ARPersonTrackingController>(FindObjectsInactive.Include);
            Assert.IsNotNull(session, "BattleSessionController missing in AAOH_Battle scene.");
            Assert.IsNotNull(setupUi, "PreBattleSetupUI missing in AAOH_Battle scene.");
            Assert.IsNotNull(battleHud, "BattleHUDController missing in AAOH_Battle scene.");
            Assert.IsNotNull(audioMgr, "AudioManager missing in AAOH_Battle scene.");
            Assert.IsNotNull(audioMgr.SfxMixerGroup, "SFX AudioMixerGroup must be wired on AudioManager.");
            Assert.IsNotNull(audioMgr.AmbientMixerGroup, "Ambient AudioMixerGroup must be wired on AudioManager.");
            Assert.IsNotNull(audioMgr.MusicMixerGroup, "Music AudioMixerGroup must be wired on AudioManager.");
            Assert.IsNotNull(trackingCtrl, "ARPersonTrackingController missing on opponent hitbox in AAOH_Battle scene.");

            // Switch to Magma (has 2-turn cooldown Volcanic Asteroid & 0-cooldown Fireball)
            // Guilds list is sorted alphabetically: Aqua(0), Gambit(1), HolyTrinity(2), Magma(3), Plasma(4)
            setupUi.CycleGuild(3);
            setupUi.ConfirmAndStartBattle();
            yield return null;

            Assert.IsTrue(battleHud.gameObject.activeSelf, "BattleHUDPanel must activate when starting battle.");
            Assert.IsTrue(session.CombatManager.IsMatchActive);

            // Inspect Health Bars & Move List in the loaded scene
            var playerHpSlider = GameObject.Find("PlayerVitalsCard/HealthSlider")?.GetComponent<Slider>();
            var opponentHpSlider = GameObject.Find("OpponentVitalsCard/HealthSlider")?.GetComponent<Slider>();
            var playerHpTxt = GameObject.Find("PlayerVitalsCard/HealthSlider/ValueText")?.GetComponent<TMP_Text>();
            var opponentHpTxt = GameObject.Find("OpponentVitalsCard/HealthSlider/ValueText")?.GetComponent<TMP_Text>();
            var moveListBar = GameObject.Find("BottomMoveListPanel")?.GetComponent<SpellBarController>();

            Assert.IsNotNull(playerHpSlider);
            Assert.IsNotNull(opponentHpSlider);
            Assert.IsNotNull(playerHpTxt);
            Assert.IsNotNull(opponentHpTxt);
            Assert.IsNotNull(moveListBar);
            Assert.GreaterOrEqual(moveListBar.Slots.Count, 5, "Move list should populate guild spells.");

            // Verify touch target >= 120px and find a damaging multi-turn cooldown move + a second legal move
            SpellButtonUI cdButton = null;
            SpellButtonUI followUpButton = null;
            for (int i = 0; i < moveListBar.Slots.Count; i++)
            {
                SpellButtonUI slot = moveListBar.Slots[i];
                if (!slot.gameObject.activeSelf || slot.BoundSpell == null) continue;

                var slotRt = slot.GetComponent<RectTransform>();
                Assert.GreaterOrEqual(slotRt.sizeDelta.x, SpellButtonUI.MinimumTouchTargetSizePx);
                Assert.GreaterOrEqual(slotRt.sizeDelta.y, SpellButtonUI.MinimumTouchTargetSizePx);

                if (cdButton == null && slot.BoundSpell.CooldownTurns >= 2 && slot.BoundSpell.BaseDamage > 0)
                {
                    cdButton = slot;
                }
                else if (followUpButton == null && !slot.BoundSpell.IsFallbackSpell && slot.BoundSpell.BaseDamage > 0 && slot.BoundSpell.EnergyCost <= 30)
                {
                    followUpButton = slot;
                }
            }

            Assert.IsNotNull(cdButton, "Expected at least one multi-turn cooldown move in Magma move list.");
            Assert.IsNotNull(followUpButton, "Expected a low-cost follow-up move to advance turns while cooldown ticks.");

            var cdOverlay = cdButton.transform.Find("RadialCooldownOverlay")?.GetComponent<Image>();
            var cdCounterTxt = cdButton.transform.Find("CooldownCounterText")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(cdOverlay);
            Assert.IsNotNull(cdOverlay.sprite, "Radial360 cooldown overlay must have a Sprite assigned so sweep renders.");
            Assert.IsNotNull(cdCounterTxt);

            float initialOppHp = opponentHpSlider.value;
            int expectedMaxCd = cdButton.BoundSpell.CooldownTurns;

            // Cast the cooldown move!
            Time.timeScale = 10f;
            int turnBeforeTap = session.CombatManager.State.TurnNumber;
            Assert.IsTrue(cdButton.SimulateTap(), "Cooldown move should be castable on Turn 1.");

            // Immediately after cast: radial sweep must be active at 100%, text = expectedMaxCd, and re-tap blocked
            Assert.IsTrue(cdOverlay.enabled);
            Assert.That(cdOverlay.fillAmount, Is.EqualTo(1f).Within(0.01f));
            Assert.IsTrue(cdCounterTxt.gameObject.activeSelf);
            Assert.AreEqual(expectedMaxCd.ToString(), cdCounterTxt.text);
            Assert.IsFalse(cdButton.SimulateTap(), "Cooldown move must reject taps while on cooldown.");

            // Wait for Player Log + HitFX + Opponent AI turn + projectile + drain -> back to Player Command turn
            float waitStart = Time.realtimeSinceStartup;
            while (session.CombatManager.IsMatchActive &&
                   (session.IsHitFxPlaying ||
                    session.IsTurnSequencePlaying ||
                    session.CombatManager.State.ActiveCombatantId != CombatantId.Player ||
                    session.CombatManager.State.TurnNumber <= turnBeforeTap) &&
                   Time.realtimeSinceStartup - waitStart < 12f)
            {
                yield return null;
            }

            if (session.CombatManager.IsMatchActive)
            {
                // Move on cooldown must still reject taps; cast follow-up move to tick cooldown N -> N-1
                Assert.IsFalse(cdButton.SimulateTap(), "Move must stay on cooldown after 1 opponent turn.");
                SpellButtonUI nextBtn = followUpButton;
                if (!session.CombatManager.State.Player.CanCastSpell(nextBtn.BoundSpell, out _))
                {
                    for (int i = 0; i < moveListBar.Slots.Count; i++)
                    {
                        SpellButtonUI cand = moveListBar.Slots[i];
                        if (cand != cdButton && cand.gameObject.activeSelf && cand.BoundSpell != null &&
                            session.CombatManager.State.Player.CanCastSpell(cand.BoundSpell, out _))
                        {
                            nextBtn = cand;
                            break;
                        }
                    }
                }

                Assert.IsTrue(nextBtn.SimulateTap(), $"Expected legal follow-up move '{nextBtn.BoundSpell.DisplayName}' to cast.");
                Assert.AreEqual((expectedMaxCd - 1).ToString(), cdCounterTxt.text);
                Assert.That(cdOverlay.fillAmount, Is.EqualTo((float)(expectedMaxCd - 1) / expectedMaxCd).Within(0.02f));
            }

            // Wait for any active turn sequence (HitFX Beat 1-3 + Smooth HP Bar drain) to complete before asserting final settled bar numbers
            float settleWaitStart = Time.realtimeSinceStartup;
            while (session.CombatManager.IsMatchActive &&
                   (session.IsHitFxPlaying || session.IsTurnSequencePlaying || battleHud.PlayerSmoothHpBar.IsAnimating || battleHud.OpponentSmoothHpBar.IsAnimating) &&
                   Time.realtimeSinceStartup - settleWaitStart < 12f)
            {
                yield return null;
            }

            // Confirm Opponent HP slider updated smoothly to exact BattleState
            CombatantState playerState = session.CombatManager.State.Player;
            CombatantState oppState = session.CombatManager.State.Opponent;
            Assert.AreEqual($"{playerState.CurrentHealth}/{playerState.MaxHealth}", playerHpTxt.text);
            Assert.AreEqual($"{oppState.CurrentHealth}/{oppState.MaxHealth}", opponentHpTxt.text);
            Assert.LessOrEqual(opponentHpSlider.value, initialOppHp);
        }

        [UnityTest]
        public IEnumerator BuiltBattleScene_HitFxPipeline_LocksInputAndRestoresDefenderVisuals()
        {
            const string scenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_Battle";
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            var setupUi = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            var hitFx = Object.FindAnyObjectByType<BattleHitFxCoordinator>(FindObjectsInactive.Include);
            var standIn = Object.FindAnyObjectByType<SpriteOpponentStandInSource>(FindObjectsInactive.Include);
            Assert.IsNotNull(session);
            Assert.IsNotNull(setupUi);
            Assert.IsNotNull(hitFx);
            Assert.IsNotNull(standIn);
            Assert.IsNotNull(standIn.SpriteRenderer);

            var battleHud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);
            var logPanel = Object.FindAnyObjectByType<BattleLogPanelUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(battleHud);
            Assert.IsNotNull(logPanel);
            logPanel.SetTextSpeed(BattleLogTextSpeed.Medium);

            Material originalSpriteMat = standIn.SpriteRenderer.sharedMaterial;

            setupUi.CycleGuild(3); // Magma
            setupUi.ConfirmAndStartBattle();
            yield return null;

            Time.timeScale = 10f;

            // Ensure Player turn is ready before tapping
            float readyWaitStart = Time.realtimeSinceStartup;
            while (session.CombatManager.IsMatchActive &&
                   (session.IsHitFxPlaying || session.IsTurnSequencePlaying || session.CombatManager.State.ActiveCombatantId != CombatantId.Player) &&
                   Time.realtimeSinceStartup - readyWaitStart < 6f)
            {
                yield return null;
            }

            var moveListBar = GameObject.Find("BottomMoveListPanel")?.GetComponent<SpellBarController>();
            Assert.IsNotNull(moveListBar);
            Assert.IsTrue(moveListBar.gameObject.activeSelf, "Command mode should show BottomMoveListPanel before attack.");
            Assert.IsFalse(logPanel.gameObject.activeSelf, "BottomBattleLogPanel must remain hidden in Command mode.");

            SpellButtonUI heavyStrike = null;
            SpellButtonUI secondMove = null;
            for (int i = 0; i < moveListBar.Slots.Count; i++)
            {
                SpellButtonUI slot = moveListBar.Slots[i];
                if (!slot.gameObject.activeSelf || slot.BoundSpell == null || slot.BoundSpell.BaseDamage <= 0) continue;
                if (heavyStrike == null && slot.BoundSpell.BaseDamage >= 200)
                {
                    heavyStrike = slot;
                }
                else if (secondMove == null && slot.BoundSpell.EnergyCost <= 30)
                {
                    secondMove = slot;
                }
            }

            Assert.IsNotNull(heavyStrike, "Expected Heavy spell (>= 200 power) in Magma move list.");
            Assert.IsNotNull(secondMove);
            var arena = Object.FindAnyObjectByType<ArenaVisualController>(FindObjectsInactive.Include);
            Assert.IsNotNull(arena);
            int outgoing = 0;
            arena.OnSpellVisualPlayed += (caster, spell, miss) =>
            {
                if (caster != CombatantId.Player) return;
                outgoing++;
                Assert.IsFalse(session.IsHitFxPlaying, "The attack must launch before HitFX starts.");
                Assert.IsTrue(arena.IsProjectileTraveling, "The battle scene must use the animated flight renderer.");
            };
            Assert.IsTrue(heavyStrike.SimulateTap());

            // Spec §4.2: Command -> Log immediately on attack choice; move list hidden & unselectable
            Assert.IsFalse(moveListBar.gameObject.activeSelf, "Command panel must hide immediately on spell confirmation.");
            Assert.IsTrue(logPanel.gameObject.activeSelf, "Battle log panel must show immediately in place of move list.");
            Assert.IsTrue(session.IsTurnSequencePlaying, "Turn sequence director must lock the turn.");
            Assert.IsFalse(secondMove.SimulateTap(), "Follow-up tap must be locked while Log/Turn sequence is active.");
            Assert.IsTrue(logPanel.CurrentFullPageText.Contains("used"), $"Expected 'used' message before HitFX, got '{logPanel.CurrentFullPageText}'.");

            // Narration, pre-cast pause and flight must all precede Beat 1.
            float strikeWaitStart = Time.realtimeSinceStartup;
            while (!session.IsHitFxPlaying && session.IsTurnSequencePlaying && Time.realtimeSinceStartup - strikeWaitStart < 4f)
            {
                yield return null;
            }

            if (session.CombatManager.State.Opponent.CurrentHealth < session.CombatManager.State.Opponent.MaxHealth)
            {
                Assert.IsTrue(session.IsHitFxPlaying, "Heavy damaging hit must enter Beat 1 HitFX after 'used' line.");
                Assert.AreEqual(1, outgoing, "One cast should launch exactly one attack.");
                Assert.IsFalse(arena.IsProjectileTraveling, "HitFX must start after arrival.");
                Assert.IsTrue(logPanel.CurrentFullPageText.Contains("used"), "Log must keep showing the 'used' line during Strike.");
                Assert.AreEqual(battleHud.OpponentSmoothHpBar.DisplayedHp, session.CombatManager.State.Opponent.MaxHealth,
                    "Opponent HP bar must wait cleanly until Beat 3 Blink before draining.");

                bool sawOverlay = false;
                bool sawBlinkAndSimultaneousDrain = false;
                float fxStart = Time.realtimeSinceStartup;
                while (session.IsHitFxPlaying && Time.realtimeSinceStartup - fxStart < 6f)
                {
                    Assert.IsTrue(logPanel.CurrentFullPageText.Contains("used"), "Log must stay on 'used' line across Beat 1/2/3.");
                    if (hitFx.ActiveStage == AAOH.Presentation.HitFx.HitFxStage.Overlay) sawOverlay = true;
                    if (hitFx.ActiveStage == AAOH.Presentation.HitFx.HitFxStage.Blink)
                    {
                        if (battleHud.OpponentSmoothHpBar.IsAnimating ||
                            battleHud.OpponentSmoothHpBar.DisplayedHp < session.CombatManager.State.Opponent.MaxHealth)
                        {
                            sawBlinkAndSimultaneousDrain = true;
                        }
                    }
                    yield return null;
                }

                Assert.IsFalse(session.IsHitFxPlaying, "HitFX sequence should complete cleanly within timeout.");
                Assert.IsTrue(sawOverlay, "HitFX should visit Stage 2 Overlay.");
                Assert.IsTrue(sawBlinkAndSimultaneousDrain, "Opponent HP bar drain must run simultaneously during Stage 3 Blink.");
            }

            Assert.AreSame(originalSpriteMat, standIn.SpriteRenderer.sharedMaterial, "Original sprite material must be restored.");
            Assert.IsTrue(standIn.SpriteRenderer.enabled, "Opponent SpriteRenderer must remain enabled after Blink cleanup.");

            // Wait through post-hit lines, Enemy projectile + drain & return to Command mode -> Wizard material must never mutate
            float returnStart = Time.realtimeSinceStartup;
            while (session.CombatManager.IsMatchActive &&
                   (session.IsTurnSequencePlaying || !moveListBar.gameObject.activeSelf) &&
                   Time.realtimeSinceStartup - returnStart < 10f)
            {
                Assert.IsFalse(moveListBar.gameObject.activeSelf, "Command list must stay hidden until entire turn narration ends.");
                Assert.AreSame(originalSpriteMat, standIn.SpriteRenderer.sharedMaterial, "Wizard material must stay untouched on Opponent turn.");
                Assert.IsTrue(standIn.SpriteRenderer.enabled);
                yield return null;
            }

            if (session.CombatManager.IsMatchActive)
            {
                Assert.IsTrue(moveListBar.gameObject.activeSelf, "Command list must return after turn narration + 200ms pause.");
                Assert.IsFalse(logPanel.gameObject.activeSelf, "Log panel must hide on return to Command mode.");
                Assert.AreEqual(session.CombatManager.State.Opponent.CurrentHealth, battleHud.OpponentSmoothHpBar.DisplayedHp);
                Assert.AreEqual(session.CombatManager.State.Player.CurrentHealth, battleHud.PlayerSmoothHpBar.DisplayedHp);
            }
        }

        [UnityTest]
        public IEnumerator BuiltBattleScene_BattleTurnSequenceDirector_FailsafeRecoversCleanly()
        {
            const string scenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_Battle";
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            var setupUi = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            var director = Object.FindAnyObjectByType<BattleTurnSequenceDirector>(FindObjectsInactive.Include);
            var battleHud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);
            var logPanel = Object.FindAnyObjectByType<BattleLogPanelUI>(FindObjectsInactive.Include);
            var impactUi = Object.FindAnyObjectByType<PlayerImpactFeedbackUI>(FindObjectsInactive.Include);
            var standIn = Object.FindAnyObjectByType<SpriteOpponentStandInSource>(FindObjectsInactive.Include);

            Assert.IsNotNull(session);
            Assert.IsNotNull(setupUi);
            Assert.IsNotNull(director);
            Assert.IsNotNull(battleHud);
            Assert.IsNotNull(logPanel);
            Assert.IsNotNull(impactUi);
            Assert.IsNotNull(standIn);

            setupUi.CycleGuild(3);
            setupUi.ConfirmAndStartBattle();
            yield return null;

            Assert.IsNotNull(standIn.SpriteRenderer);
            Assert.IsNotNull(standIn.SpriteRenderer.sprite);
            StringAssert.StartsWith("Wizard_", standIn.SpriteRenderer.sprite.name);
            Assert.AreEqual(Color.white, standIn.SpriteRenderer.color,
                "Wizard sprite must render completely untinted (Color.white) across guilds.");

            foreach (GuildType gt in (GuildType[])System.Enum.GetValues(typeof(GuildType)))
            {
                standIn.ApplyGuildTheme(gt);
                Assert.AreEqual(Color.white, standIn.SpriteRenderer.color,
                    $"Wizard sprite tint must stay Color.white for guild {gt}.");
            }

            var moveListBar = GameObject.Find("BottomMoveListPanel")?.GetComponent<SpellBarController>();
            Assert.IsNotNull(moveListBar);

            SpellButtonUI firstSlot = null;
            for (int i = 0; i < moveListBar.Slots.Count; i++)
            {
                if (moveListBar.Slots[i].gameObject.activeSelf && moveListBar.Slots[i].BoundSpell != null)
                {
                    firstSlot = moveListBar.Slots[i];
                    break;
                }
            }
            Assert.IsNotNull(firstSlot);
            Assert.IsTrue(firstSlot.SimulateTap());
            Assert.IsTrue(director.IsSequencePlaying);

            impactUi.PlayPlayerImpact(firstSlot.BoundSpell, damageAmount: 120, shieldAbsorbed: 0, isCritical: false);
            Assert.IsTrue(impactUi.IsVignetteActive);

            // Force failsafe cleanup -> must never hang or leave Command panel / vignette active
            director.AbortAndCleanup(snapToLiveState: true);
            yield return null;

            Assert.IsFalse(director.IsSequencePlaying);
            Assert.IsFalse(impactUi.IsVignetteActive);
            Assert.AreEqual(0f, impactUi.CurrentVignetteAlpha, 0.001f);
            Assert.AreEqual(session.CombatManager.State.Opponent.CurrentHealth, battleHud.OpponentSmoothHpBar.DisplayedHp);
            Assert.AreEqual(session.CombatManager.State.Player.CurrentHealth, battleHud.PlayerSmoothHpBar.DisplayedHp);
        }

        [UnityTest]
        public IEnumerator BuiltMainMenuScene_DefaultsAquaBalanced_VolcanicRuins_AndAppliesBuildAndOptions()
        {
            const string mainMenuPath = "Assets/_AAOH/Scenes/AAOH_MainMenu.unity";
            Assert.IsTrue(System.IO.File.Exists(mainMenuPath));

            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                mainMenuPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_MainMenu";
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            var menuCtrl = Object.FindAnyObjectByType<AAOHMainMenuController>(FindObjectsInactive.Include);
            var responsive = Object.FindAnyObjectByType<AAOHMainMenuResponsiveLayout>(FindObjectsInactive.Include);
            Assert.IsNotNull(menuCtrl, "AAOHMainMenuController missing in AAOH_MainMenu.");
            Assert.IsNotNull(responsive, "AAOHMainMenuResponsiveLayout missing in AAOH_MainMenu.");

            var court = Object.FindAnyObjectByType<SolsticeCourt>();
            Assert.IsNotNull(court, "The launch scene should instantiate the Blender courtyard.");
            var ring = court.transform.Find("Ecliptic");
            var previous = ring.localRotation;
            yield return null;
            yield return null;
            Assert.AreNotEqual(previous, ring.localRotation);
            var menuCamera = Camera.main;
            float feet = menuCamera.WorldToViewportPoint(GameObject.Find("MenuHeroWizard").transform.position).y;
            Assert.Greater(feet, .19f, "Preserve a gap above the command dock while the camera drifts.");
            var title = court.transform.Find("Inscription").GetComponent<Renderer>().bounds;
            Assert.Less(menuCamera.WorldToViewportPoint(title.max).y, .96f);
            Assert.IsNull(GameObject.Find("MainMenuTitlePill"), "The 3D title replaces the old label.");

            var homeBadgeTxt = GameObject.Find("BuildSummaryText")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(homeBadgeTxt);
            StringAssert.Contains("Aqua", homeBadgeTxt.text);
            StringAssert.Contains("Balanced", homeBadgeTxt.text);

            var heroSr = GameObject.Find("MenuHeroWizard")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(heroSr, "MenuHeroWizard must exist on AAOH_MainMenu.");
            Assert.AreEqual("Wizard_AQUA", heroSr.sprite != null ? heroSr.sprite.name : string.Empty);
            Assert.GreaterOrEqual(heroSr.transform.localScale.x, 1.25f, "Hero Wizard should be prominently scaled in center frame.");
            Assert.AreEqual(heroSr.transform.localScale.x, heroSr.transform.localScale.y, 0.0001f,
                "Hero Wizard sprite must not squash/wobble vertically.");
            var heroVfx = heroSr.GetComponent<AAOHMainMenuHeroVfx>();
            Assert.IsNotNull(heroVfx, "MenuHeroWizard must carry AAOHMainMenuHeroVfx.");

            // Verify menu buttons have AAOHButtonSfxHook bound across dock & modals
            var singleBtn = GameObject.Find("BtnSingleplayer")?.GetComponent<Button>();
            var optionsBtn = GameObject.Find("BtnOptions")?.GetComponent<Button>();
            Assert.IsNotNull(singleBtn);
            Assert.IsNotNull(optionsBtn);
            Assert.IsNotNull(singleBtn.GetComponent<AAOHButtonSfxHook>());
            Assert.AreEqual(MenuSfxKind.Confirm, singleBtn.GetComponent<AAOHButtonSfxHook>().Kind);
            Assert.AreEqual(MenuSfxKind.Select, optionsBtn.GetComponent<AAOHButtonSfxHook>().Kind);

            // Verify persistent menu BGM started cleanly
            Assert.IsNotNull(AAOHMainMenuMusicPlayer.Instance, "Persistent AAOHMainMenuMusicPlayer should be active.");
            Assert.IsTrue(AAOHMainMenuMusicPlayer.Instance.IsPlayingMenuMusic,
                "Main Menu theme music must be actively playing.");
            Assert.IsNotNull(menuCtrl.MusicSource?.clip);
            Assert.AreEqual("BGM_MainMenuTheme", menuCtrl.MusicSource.clip.name);
            Assert.AreEqual("AMB_CourtyardAir", menuCtrl.AmbientSource.clip.name);
            Assert.IsTrue(menuCtrl.AmbientSource.loop);
            Assert.AreNotSame(menuCtrl.MusicSource, menuCtrl.AmbientSource);
            AAOHMenuSfxController.PlayGlobal(MenuSfxKind.Select);
            Assert.IsTrue(menuCtrl.AmbientSource.loop, "UI clicks must leave the ambience looping.");

            yield return null;
            Assert.AreEqual(heroSr.transform.localScale.x, heroSr.transform.localScale.y, 0.0001f,
                "Hero Wizard localScale.y must stay locked across frames (zero vertical wobble).");

            // Test Options modal live updates AAOHPlayerPreferences
            menuCtrl.SetOptionsOpen(true, playSound: false);
            Assert.IsTrue(menuCtrl.IsOptionsOpen);
            var musicSlider = GameObject.Find("MusicVolumeRow/Slider")?.GetComponent<Slider>();
            var sfxSlider = GameObject.Find("SfxVolumeRow/Slider")?.GetComponent<Slider>();
            Assert.IsNotNull(musicSlider);
            Assert.IsNotNull(sfxSlider);
            musicSlider.value = 0.45f;
            sfxSlider.value = 0.65f;
            Assert.AreEqual(0.45f, AAOHPlayerPreferences.MusicVolume, 0.02f);
            Assert.AreEqual(0.65f, AAOHPlayerPreferences.SfxVolume, 0.02f);
            menuCtrl.SetOptionsOpen(false, playSound: false);

            // Configure Magma + Aggressive in Character Build
            menuCtrl.SetCharacterBuildOpen(true, playSound: false);
            Assert.IsTrue(menuCtrl.IsCharacterBuildOpen);
            menuCtrl.SelectBuildGuildIndex(3); // Magma
            menuCtrl.SelectBuildPath(CombatPathType.Aggressive);
            menuCtrl.SaveAndApplyCharacterBuild();
            Assert.IsFalse(menuCtrl.IsCharacterBuildOpen);
            Assert.AreEqual("MAGMA", AAOHPlayerPreferences.GetSelectedGuildId());
            Assert.AreEqual(CombatPathType.Aggressive, AAOHPlayerPreferences.GetSelectedPath());
            Assert.AreEqual("Wizard_MAGMA", heroSr.sprite != null ? heroSr.sprite.name : string.Empty,
                "3D Courtyard Hero Wizard must swap live to Wizard_MAGMA when Character Build changes.");
            ParticleSystem[] heroPs = heroSr.GetComponentsInChildren<ParticleSystem>(true);
            Assert.GreaterOrEqual(heroPs.Length, 3);
            for (int i = 0; i < heroPs.Length; i++)
            {
                Assert.IsTrue(heroPs[i].isPlaying, $"Hero elemental emitter {heroPs[i].name} should play after switching guild.");
            }

            // Enter Singleplayer -> AAOH_Battle must apply Magma + Aggressive, Volcanic Ruins,
            // hide top-right Multiplayer button, wire menu SFX, and compute non-overlapping scroll height
            _sceneToUnloadName = "AAOH_Battle";
            menuCtrl.OpenSingleplayer();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "AAOH_Battle" && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            yield return null;
            yield return null;

            Assert.AreEqual("AAOH_Battle", SceneManager.GetActiveScene().name);
            Assert.IsTrue(AAOHMainMenuMusicPlayer.Instance != null && AAOHMainMenuMusicPlayer.Instance.IsPlayingMenuMusic,
                "Main Menu song must continue playing seamlessly across Singleplayer setup until battle starts.");
            GameObject mpEntryBtn = GameObject.Find("NetMultiplayerEntryBtn");
            Assert.IsTrue(mpEntryBtn == null || !mpEntryBtn.activeInHierarchy,
                "Singleplayer flow must NOT show the top-right MULTIPLAYER button.");

            var setupUi = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            var bridge = Object.FindAnyObjectByType<AAOHSetupFantasyBridge>(FindObjectsInactive.Include);
            Assert.IsNotNull(setupUi);
            Assert.IsNotNull(bridge);
            MatchSetup matchSetup = setupUi.BuildMatchSetup();
            Assert.IsNotNull(matchSetup);
            Assert.AreEqual("MAGMA", matchSetup.PlayerGuild.GuildId);
            Assert.AreEqual(CombatPathType.Aggressive, matchSetup.PlayerPath.PathType);
            Assert.AreEqual("VOLCANIC_RUINS", matchSetup.Terrain.TerrainId);

            bridge.SetInspectorExpanded(true);
            Canvas.ForceUpdateCanvases();
            var startBattleBtn = GameObject.Find("StartBattleButton")?.GetComponent<Button>();
            var closeSettingsBtn = GameObject.Find("CloseSettingsButton")?.GetComponent<Button>();
            Assert.IsNotNull(startBattleBtn?.GetComponent<AAOHButtonSfxHook>());
            Assert.IsNotNull(closeSettingsBtn?.GetComponent<AAOHButtonSfxHook>());
            var modalScroll = GameObject.Find("ModalScrollBody")?.GetComponent<ScrollRect>();
            Assert.IsNotNull(modalScroll);
            Assert.Greater(modalScroll.content.rect.height, modalScroll.viewport.rect.height,
                "Arena & Match Settings ScrollRect content must cleanly exceed viewport height when scrollable.");

            // Starting battle must smoothly hand off audio (stop menu music as combat music begins)
            startBattleBtn.onClick.Invoke();
            yield return null;
            Assert.IsFalse(AAOHMainMenuMusicPlayer.Instance != null && AAOHMainMenuMusicPlayer.Instance.IsPlayingMenuMusic,
                "Main Menu song must stop once battle begins.");
        }

        [UnityTest]
        public IEnumerator BuiltMainMenuScene_MultiplayerOpensNetLobbyOverlay_WithSavedBuild()
        {
            AAOHPlayerPreferences.SetCharacterBuild("HOLY_TRINITY", CombatPathType.Defensive);

            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_AAOH/Scenes/AAOH_MainMenu.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_MainMenu";
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            var menuCtrl = Object.FindAnyObjectByType<AAOHMainMenuController>(FindObjectsInactive.Include);
            Assert.IsNotNull(menuCtrl);

            _sceneToUnloadName = "AAOH_Battle";
            menuCtrl.OpenMultiplayer();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "AAOH_Battle" && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            yield return null;
            yield return null;

            Assert.AreEqual("AAOH_Battle", SceneManager.GetActiveScene().name);
            Assert.IsTrue(AAOHMainMenuMusicPlayer.Instance != null && AAOHMainMenuMusicPlayer.Instance.IsPlayingMenuMusic,
                "Main Menu song must continue playing smoothly into Multiplayer lobby until battle starts.");
            GameObject lobbyBackdrop = GameObject.Find("NetLobbyModalBackdrop");
            Assert.IsNotNull(lobbyBackdrop, "NetLobbyModalBackdrop should exist and be open after clicking Multiplayer.");
            Assert.IsTrue(lobbyBackdrop.activeInHierarchy, "Multiplayer from Main Menu must open NetLobbyOverlay immediately.");

            TMP_Text[] modalTexts = lobbyBackdrop.GetComponentsInChildren<TMP_Text>(true);
            TMP_Text picksSummary = null;
            for (int i = 0; i < modalTexts.Length; i++)
            {
                if (modalTexts[i] != null && modalTexts[i].text != null && modalTexts[i].text.Contains("Your Pick:"))
                {
                    picksSummary = modalTexts[i];
                    break;
                }
            }
            Assert.IsNotNull(picksSummary, "NetLobbyOverlay picks summary TMP_Text should display 'Your Pick:'.");
            StringAssert.Contains("Holy Trinity", picksSummary.text);
            StringAssert.Contains("Defensive", picksSummary.text);
            StringAssert.Contains("Volcanic Ruins", picksSummary.text);
        }
#endif
    }
}
