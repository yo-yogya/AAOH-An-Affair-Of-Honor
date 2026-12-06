using System.Collections.Generic;
using System.Reflection;
using AAOH.AR;
using AAOH.AR.Editor;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using NUnit.Framework;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase4ARTests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _cleanup.Count; i++)
            {
                if (_cleanup[i] != null)
                {
                    Object.DestroyImmediate(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            _cleanup.Add(obj);
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        [Test]
        public void ArenaModeController_ResolveRules_SelectsTabletopInEditorOrUnsupportedDevice()
        {
            Assert.AreEqual(
                ArenaPlayMode.NonARTabletop,
                ArenaModeController.ResolveEffectiveMode(
                    ArenaPlayMode.Auto, isEditor: true, forceNonArInEditor: true,
                    fallbackWhenUnsupported: true, sessionState: ARSessionState.Ready));

            Assert.AreEqual(
                ArenaPlayMode.NonARTabletop,
                ArenaModeController.ResolveEffectiveMode(
                    ArenaPlayMode.Auto, isEditor: false, forceNonArInEditor: true,
                    fallbackWhenUnsupported: true, sessionState: ARSessionState.Unsupported));

            Assert.AreEqual(
                ArenaPlayMode.ARFoundation,
                ArenaModeController.ResolveEffectiveMode(
                    ArenaPlayMode.Auto, isEditor: false, forceNonArInEditor: true,
                    fallbackWhenUnsupported: true, sessionState: ARSessionState.SessionTracking));
        }

        [Test]
        public void ArenaGestureEvaluator_ComputesPinchScaleAndTwistRotationWithClamping()
        {
            // Fingers separate 2x and rotate 90 deg CCW
            bool valid = ArenaGestureEvaluator.EvaluateTwoFingerGesture(
                new Vector2(0f, 0f), new Vector2(-100f, 0f),
                new Vector2(100f, 0f), new Vector2(100f, 200f),
                out float scaleFactor,
                out float deltaYaw);

            Assert.IsTrue(valid);
            Assert.Greater(scaleFactor, 2.0f);
            Assert.That(deltaYaw, Is.EqualTo(45f).Within(0.1f));

            var go = Track(new GameObject("ArenaScaleTest"));
            float clamped = ArenaGestureEvaluator.ApplyClampedUniformScale(go.transform, 10f, 0.35f, 2.5f);
            Assert.AreEqual(2.5f, clamped, 0.001f);
            Assert.AreEqual(2.5f, go.transform.localScale.x, 0.001f);
        }

        [Test]
        public void ARArenaManager_PlacesLocksUnlocksAndResetsCleanly()
        {
            var arenaRoot = Track(new GameObject("ArenaRoot")).transform;
            var mgrGo = Track(new GameObject("ARArenaManager", typeof(ARArenaManager)));
            var mgr = mgrGo.GetComponent<ARArenaManager>();
            SetPrivateField(mgr, "arenaRoot", arenaRoot);

            bool lastLocked = false;
            int placedCount = 0;
            mgr.OnArenaLockChanged += l => lastLocked = l;
            mgr.OnArenaPlaced += _ => placedCount++;

            mgr.SetActivePlayMode(ArenaPlayMode.NonARTabletop);
            mgr.PlaceArenaAtPose(new Pose(new Vector3(0f, 0f, 2.5f), Quaternion.identity));

            Assert.AreEqual(1, placedCount);
            Assert.AreEqual(ArenaPlacementState.PlacedAdjustable, mgr.PlacementState);
            Assert.IsTrue(mgr.IsArenaPlaced);
            Assert.IsFalse(mgr.IsArenaLocked);

            mgr.LockArena();
            Assert.AreEqual(ArenaPlacementState.Locked, mgr.PlacementState);
            Assert.IsTrue(mgr.IsArenaLocked);
            Assert.IsTrue(lastLocked);

            mgr.UnlockArena();
            Assert.AreEqual(ArenaPlacementState.PlacedAdjustable, mgr.PlacementState);
            Assert.IsFalse(lastLocked);

            mgr.ResetPlacement();
            Assert.AreEqual(ArenaPlacementState.PlacedAdjustable, mgr.PlacementState);
        }

        [Test]
        public void ArenaVisualController_SpawnsTerrainAndPlaysVfxOnCombatEvents()
        {
            var root = Track(new GameObject("ArenaVisual", typeof(ArenaVisualController)));
            var mount = Track(new GameObject("Mount")).transform;
            var pAnchor = Track(new GameObject("PlayerAnchor")).transform;
            var oAnchor = Track(new GameObject("OpponentAnchor")).transform;
            mount.SetParent(root.transform, false);
            pAnchor.SetParent(root.transform, false);
            oAnchor.SetParent(root.transform, false);
            pAnchor.localPosition = new Vector3(0f, 0f, -1.2f);
            oAnchor.localPosition = new Vector3(0f, 0f, 1.2f);

            var terrainPrefab = Track(new GameObject("MockTerrainMesh"));
            terrainPrefab.SetActive(false);

            var vfxPrefab = Track(new GameObject("MockSpellVfx"));
            vfxPrefab.SetActive(false);

            var visual = root.GetComponent<ArenaVisualController>();
            SetPrivateField(visual, "terrainMountPoint", mount);
            SetPrivateField(visual, "playerAnchor", pAnchor);
            SetPrivateField(visual, "opponentAnchor", oAnchor);
            SetPrivateField(visual, "defaultFallbackProjectilePrefab", vfxPrefab);

            CombatConfigSO config = Track(CombatConfigSO.CreateTransient());
            SpellSO fireball = Track(SpellSO.CreateTransient(
                "FIREBALL", "Fireball", GuildType.Magma, CombatElement.Fire, 12, 0, 60));
            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Magma, CombatElement.Null, 0, 0, 40, isFallbackSpell: true));
            GuildSO magma = Track(GuildSO.CreateTransient(
                "MAGMA", GuildType.Magma, "Magma", "Molten", Color.red,
                new[] { CombatElement.Fire }, 0.25f, startingSpells: new[] { fireball }, fallbackSpell: struggle));
            CombatPathSO aggressive = Track(CombatPathSO.CreateTransient(
                "AGGRESSIVE", CombatPathType.Aggressive, "Aggressive", Color.red, arenaAnchorDepthOffset: 0.35f));

            TerrainSO terrain = Track(TerrainSO.CreateTransient(
                "VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins", CombatElement.Fire));
            SetPrivateField(terrain, "arenaVisualPrefab", terrainPrefab);

            var manager = new CombatManager();
            visual.BindCombatManager(manager);

            manager.StartMatch(new MatchSetup(
                config, terrain, null, magma, aggressive, magma, aggressive,
                startingCombatant: CombatantId.Player));

            Assert.AreEqual(terrain, visual.CurrentTerrain);
            Assert.AreEqual(1, mount.childCount, "Terrain visual prefab should spawn under mount.");
            Assert.That(pAnchor.localPosition.z, Is.EqualTo(-0.85f).Within(0.01f));
            Assert.That(oAnchor.localPosition.z, Is.EqualTo(0.85f).Within(0.01f));

            manager.TryExecuteAction(CombatantId.Player, fireball);
            // Fallback VFX projectile instance should be instantiated under visual root
            Assert.Greater(root.transform.childCount, 3);
        }

        [Test]
        public void ArenaModeController_TogglesArRigComponents_BetweenTabletopAndArMode()
        {
            var sessionGo = Track(new GameObject("ARSessionTest", typeof(ARSession)));
            var rigGo = Track(new GameObject("XROriginTest", typeof(ARPlaneManager), typeof(ARRaycastManager)));
            var camGo = Track(new GameObject("CamTest", typeof(Camera), typeof(ARCameraManager), typeof(ARCameraBackground)));
            var arenaRoot = Track(new GameObject("ArenaRootTest")).transform;
            var modeGo = Track(new GameObject("ModeCtrlTest", typeof(ArenaModeController), typeof(ARArenaManager)));

            var modeCtrl = modeGo.GetComponent<ArenaModeController>();
            var arenaMgr = modeGo.GetComponent<ARArenaManager>();
            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);

            SetPrivateField(modeCtrl, "arSession", sessionGo.GetComponent<ARSession>());
            SetPrivateField(modeCtrl, "arCamera", camGo.GetComponent<Camera>());
            SetPrivateField(modeCtrl, "arPlaneManager", rigGo.GetComponent<ARPlaneManager>());
            SetPrivateField(modeCtrl, "arRaycastManager", rigGo.GetComponent<ARRaycastManager>());
            SetPrivateField(modeCtrl, "arCameraManager", camGo.GetComponent<ARCameraManager>());
            SetPrivateField(modeCtrl, "arCameraBackground", camGo.GetComponent<ARCameraBackground>());
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);

            modeCtrl.SetRequestedMode(ArenaPlayMode.NonARTabletop);
            Assert.AreEqual(ArenaPlayMode.NonARTabletop, modeCtrl.ActiveMode);
            Assert.IsFalse(sessionGo.GetComponent<ARSession>().enabled);
            Assert.IsFalse(camGo.GetComponent<ARCameraBackground>().enabled);
            Assert.IsTrue(arenaMgr.IsArenaPlaced);

            modeCtrl.SetRequestedMode(ArenaPlayMode.ARFoundation);
            Assert.AreEqual(ArenaPlayMode.ARFoundation, modeCtrl.ActiveMode);
            Assert.IsTrue(sessionGo.GetComponent<ARSession>().enabled);
            Assert.IsTrue(camGo.GetComponent<ARCameraBackground>().enabled);
            Assert.IsTrue(rigGo.GetComponent<ARPlaneManager>().enabled);
        }

        [Test]
        public void ArenaModeController_DefaultsToNormalMode_AndPlacesOpponentAcrossLaneFromCamera()
        {
            Assert.AreEqual(
                ArenaPlayMode.NonARTabletop,
                ArenaModeController.ResolveEffectiveMode(
                    ArenaPlayMode.NonARTabletop,
                    isEditor: false,
                    forceNonArInEditor: false,
                    fallbackWhenUnsupported: true,
                    sessionState: ARSessionState.SessionTracking),
                "Default NonARTabletop mode must launch without camera even on AR-capable devices.");

            var camGo = Track(new GameObject("FramingCam", typeof(Camera)));
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 1.85f, -3.50f), Quaternion.Euler(14f, 0f, 0f));

            var arenaRoot = Track(new GameObject("FramingArenaRoot")).transform;
            var playerAnchor = Track(new GameObject("PlayerAnchor")).transform;
            playerAnchor.SetParent(arenaRoot, false);
            playerAnchor.localPosition = new Vector3(0f, 0.10f, -1.25f);

            var opponentAnchor = Track(new GameObject("OpponentAnchor")).transform;
            opponentAnchor.SetParent(arenaRoot, false);
            opponentAnchor.localPosition = new Vector3(0f, 0.05f, 1.65f);

            var modeGo = Track(new GameObject("DefaultModeCtrl", typeof(ArenaModeController), typeof(ARArenaManager)));
            var modeCtrl = modeGo.GetComponent<ArenaModeController>();
            var arenaMgr = modeGo.GetComponent<ARArenaManager>();
            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);
            SetPrivateField(arenaMgr, "activeCamera", camGo.GetComponent<Camera>());
            SetPrivateField(modeCtrl, "arCamera", camGo.GetComponent<Camera>());
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);

            Assert.AreEqual(ArenaPlayMode.NonARTabletop, modeCtrl.EvaluateEffectiveMode());
            modeCtrl.SetRequestedMode(ArenaPlayMode.NonARTabletop);

            float playerDist = Vector3.Distance(camGo.transform.position, playerAnchor.position);
            float opponentDist = Vector3.Distance(camGo.transform.position, opponentAnchor.position);
            Vector2 camXZ = new Vector2(camGo.transform.position.x, camGo.transform.position.z);
            Vector2 playerXZ = new Vector2(playerAnchor.position.x, playerAnchor.position.z);
            Assert.LessOrEqual(Vector2.Distance(camXZ, playerXZ), 0.25f,
                $"Normal mode POV must stand directly inside PlayerAnchor ({playerXZ}), cam was at {camXZ}.");
            Assert.Greater(opponentDist, playerDist + 1.5f,
                $"OpponentAnchor ({opponentDist:F2}m) must sit across the arena beyond PlayerAnchor ({playerDist:F2}m).");
        }

        [Test]
        public void ArenaModeController_SwitchingToArCamera_ImmediatelyPlacesWizardVisibleInFrontOfCamera()
        {
            var camGo = Track(new GameObject("ArSpawnCam", typeof(Camera), typeof(ARCameraManager), typeof(ARCameraBackground)));
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 0f), Quaternion.identity);

            var sessionGo = Track(new GameObject("ArSpawnSession", typeof(ARSession)));
            var arenaRoot = Track(new GameObject("ArSpawnRoot")).transform;
            var pAnchor = Track(new GameObject("PlayerAnchor")).transform;
            var oAnchor = Track(new GameObject("OpponentAnchor")).transform;
            var pRune = Track(new GameObject("PlayerArcaneRune")).transform;
            var oRune = Track(new GameObject("OpponentArcaneRune")).transform;
            var terrainMount = Track(new GameObject("TerrainMount")).transform;
            var floorCube = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));

            pAnchor.SetParent(arenaRoot, false);
            oAnchor.SetParent(arenaRoot, false);
            terrainMount.SetParent(arenaRoot, false);
            floorCube.transform.SetParent(arenaRoot, false);
            pRune.SetParent(pAnchor, false);
            oRune.SetParent(oAnchor, false);

            pAnchor.localPosition = new Vector3(0f, 0.10f, -1.25f);
            oAnchor.localPosition = new Vector3(0f, 0.05f, 1.65f);

            var rigGo = Track(new GameObject("ArSpawnRig", typeof(ARArenaManager), typeof(ArenaModeController), typeof(ArenaVisualController)));
            var arenaMgr = rigGo.GetComponent<ARArenaManager>();
            var modeCtrl = rigGo.GetComponent<ArenaModeController>();
            var visualCtrl = rigGo.GetComponent<ArenaVisualController>();

            SetPrivateField(arenaMgr, "arenaRoot", arenaRoot);
            SetPrivateField(arenaMgr, "playerAnchor", pAnchor);
            SetPrivateField(arenaMgr, "opponentAnchor", oAnchor);
            SetPrivateField(arenaMgr, "activeCamera", cam);

            SetPrivateField(visualCtrl, "terrainMountPoint", terrainMount);
            SetPrivateField(visualCtrl, "playerAnchor", pAnchor);
            SetPrivateField(visualCtrl, "opponentAnchor", oAnchor);
            SetPrivateField(visualCtrl, "fallbackSurfaceRenderer", floorCube.GetComponent<Renderer>());

            SetPrivateField(modeCtrl, "arSession", sessionGo.GetComponent<ARSession>());
            SetPrivateField(modeCtrl, "arCamera", cam);
            SetPrivateField(modeCtrl, "arCameraManager", camGo.GetComponent<ARCameraManager>());
            SetPrivateField(modeCtrl, "arCameraBackground", camGo.GetComponent<ARCameraBackground>());
            SetPrivateField(modeCtrl, "arenaManager", arenaMgr);
            SetPrivateField(modeCtrl, "arenaVisualController", visualCtrl);
            SetPrivateField(modeCtrl, "arenaRoot", arenaRoot);
            SetPrivateField(modeCtrl, "fallbackToTabletopWhenUnsupported", false);

            modeCtrl.SetRequestedMode(ArenaPlayMode.NonARTabletop);
            Assert.IsFalse(visualCtrl.IsArPassthroughStage);
            Assert.IsTrue(floorCube.GetComponent<Renderer>().enabled);

            modeCtrl.SetRequestedMode(ArenaPlayMode.ARFoundation);
            Assert.AreEqual(ArenaPlayMode.ARFoundation, modeCtrl.ActiveMode);
            Assert.IsTrue(arenaRoot.gameObject.activeSelf, "Full 3D arena must stay visible immediately in AR Mode.");
            Assert.IsTrue(arenaMgr.IsArenaPlaced, "Arena and Wizard must be placed immediately in real 3D space without waiting for floor tap.");
            Assert.IsTrue(visualCtrl.IsArPassthroughStage);
            Assert.IsTrue(floorCube.GetComponent<Renderer>().enabled, "Fallback arena platform must remain visible in AR Mode when no terrain prefab is mounted.");
            Assert.IsTrue(terrainMount.gameObject.activeSelf, "Terrain mount must stay active so the full 3D arena model renders in AR.");
            Assert.IsTrue(pRune.gameObject.activeSelf, "Player-side arena rune must stay visible in AR.");
            Assert.IsTrue(oRune.gameObject.activeSelf, "Ground ring under opponent must stay visible in AR.");

            Vector2 camXZ = new Vector2(cam.transform.position.x, cam.transform.position.z);
            Vector2 playerXZ = new Vector2(pAnchor.position.x, pAnchor.position.z);
            Assert.LessOrEqual(Vector2.Distance(camXZ, playerXZ), 0.25f,
                $"AR PlayerAnchor ({playerXZ}) must align under player camera POV ({camXZ}).");

            float dotToOpponent = Vector3.Dot(cam.transform.forward, (oAnchor.position - cam.transform.position).normalized);
            Assert.Greater(dotToOpponent, 0.8f, "OpponentAnchor must stand directly across the arena in front of the player's AR camera.");
            Assert.Greater(Vector3.Distance(cam.transform.position, oAnchor.position), 2.0f, "Wizard must stand across the dueling lane (~2.4m), not overlapping camera.");

            // Turning camera 180 degrees away and starting battle should bring the Wizard cleanly back into view while keeping POV at PlayerAnchor.
            camGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            modeCtrl.EnsureOpponentInCameraViewIfOffscreen();
            float dotAfterRecenter = Vector3.Dot(cam.transform.forward, (oAnchor.position - cam.transform.position).normalized);
            Assert.Greater(dotAfterRecenter, 0.8f, "Offscreen AR opponent must recenter across the arena in front of camera on battle start.");
        }

        [Test]
        public void AAOHXRAndURPConfigurator_ConfiguresUrpArBackgroundAndSimulationLoader()
        {
            AAOHXRAndURPConfigurator.ConfigureAllArAndUrpSettings();

            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Assert.IsNotNull(pipeline, "URP Pipeline must be active in GraphicsSettings.");
            Assert.IsTrue(pipeline.useSRPBatcher, "SRP Batcher must be enabled for 60 FPS mobile batching.");

            var rendererData = pipeline.rendererDataList[0] as UniversalRendererData;
            Assert.IsNotNull(rendererData);
            bool hasArBg = false;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is ARBackgroundRendererFeature)
                {
                    hasArBg = true;
                    break;
                }
            }
            Assert.IsTrue(hasArBg, "ARBackgroundRendererFeature must be present on URP Renderer for AR Camera / XR Simulation.");

            UnityEditor.EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            Assert.IsNotNull(perTarget, "XRGeneralSettingsPerBuildTarget must be registered in EditorBuildSettings.");

            XRGeneralSettings standalone = perTarget.SettingsForBuildTarget(UnityEditor.BuildTargetGroup.Standalone);
            Assert.IsNotNull(standalone?.Manager);
            Assert.Greater(standalone.Manager.activeLoaders.Count, 0, "Standalone XR Simulation loader must be enabled.");
        }

        [Test]
        public void ARPersonTrackingController_TogglesLiveTrackingAndFallsBackToStandIn()
        {
            var camGo = Track(new GameObject("TrackingCam", typeof(Camera)));
            var cam = camGo.GetComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 1.4f, -2.5f);
            camGo.transform.LookAt(Vector3.zero);

            var sessionGo = Track(new GameObject("TrackARSession", typeof(ARSession)));
            var modeCtrl = Track(new GameObject("TrackModeCtrl")).AddComponent<ArenaModeController>();
            SetPrivateField(modeCtrl, "arSession", sessionGo.GetComponent<ARSession>());
            SetPrivateField(modeCtrl, "arCamera", cam);
            SetPrivateField(modeCtrl, "forceNonArInEditor", false);
            SetPrivateField(modeCtrl, "fallbackToTabletopWhenUnsupported", false);
            modeCtrl.SetRequestedMode(ArenaPlayMode.ARFoundation);

            var targetGo = Track(new GameObject("TrackOpponentRoot"));
            var standIn = targetGo.AddComponent<SpriteOpponentStandInSource>();
            var bridge = targetGo.AddComponent<RealTimePersonDetectionBridge>();
            bridge.enabled = false;
            var hitbox = targetGo.AddComponent<OpponentHitbox>();
            SetPrivateField(hitbox, "trackingSource", standIn);
            SetPrivateField(hitbox, "temporarySpriteSource", standIn);
            var controller = targetGo.AddComponent<ARPersonTrackingController>();
            controller.BindDependencies(hitbox, standIn, bridge, modeCtrl, cam);

            Assert.IsFalse(controller.IsLiveTrackingEnabled);
            Assert.IsFalse(controller.IsUsingLiveDetector);
            Assert.AreSame(standIn, hitbox.ActiveTrackingSource);

            // Verify raw detection tensor decoding helper before pushing live frame.
            float[] boxes =
            {
                0.2f, 0.2f, 0.1f, 0.2f, 0.30f,
                0.5f, 0.5f, 0.24f, 0.50f, 0.91f
            };
            Assert.IsTrue(ARPersonTrackingController.TrySelectBestDetectionBox(
                boxes, attributesPerBox: 5, boxCount: 2, transposed: false, centerFormat: true, minConfidence: 0.45f,
                out Rect bestRect, out float bestConf));
            Assert.That(bestConf, Is.EqualTo(0.91f).Within(0.001f));
            Assert.That(bestRect.center.x, Is.EqualTo(0.5f).Within(0.01f));

            // Enabling live tracking + pushing valid detection swaps hitbox cleanly to RealTimePersonDetectionBridge.
            controller.SetLiveTrackingEnabled(true);
            controller.PushExternalViewportDetection(bestRect, bestConf, 2.0f);
            Assert.IsTrue(controller.IsLiveTrackingEnabled);
            Assert.IsTrue(bridge.CurrentFrame.IsTracked);
            Assert.IsTrue(controller.IsUsingLiveDetector);
            Assert.AreSame(bridge, hitbox.ActiveTrackingSource);

            // Disabling live tracking restores deterministic SpriteOpponentStandInSource immediately.
            controller.SetLiveTrackingEnabled(false);
            Assert.IsFalse(controller.IsUsingLiveDetector);
            Assert.AreSame(standIn, hitbox.ActiveTrackingSource);

            // Even if live tracking is enabled, NonARTabletop mode enforces Sprite Stand-In fallback.
            controller.SetLiveTrackingEnabled(true);
            modeCtrl.SetRequestedMode(ArenaPlayMode.NonARTabletop);
            Assert.IsFalse(controller.IsUsingLiveDetector);
            Assert.AreSame(standIn, hitbox.ActiveTrackingSource);
        }
    }
}
