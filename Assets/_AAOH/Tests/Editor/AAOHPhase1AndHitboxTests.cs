using System.Collections.Generic;
using AAOH.AR.Editor;
using AAOH.AR.Targeting;
using AAOH.Data;
using AAOH.Data.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase1AndHitboxTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        [Test]
        public void StarterAssetGenerator_GeneratesAndValidatesAllAssets()
        {
            try
            {
                AAOHStarterAssetGenerator.GenerateStarterDataAssets();

                var combatConfig = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
                var spellDb = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
                var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");
                var magma = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset");
                var gambit = AssetDatabase.LoadAssetAtPath<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Gambit.asset");
                var volcanic = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");

                Assert.IsNotNull(combatConfig, "CombatConfig.asset should exist.");
                Assert.IsNotNull(spellDb, "SpellDatabase.asset should exist.");
                Assert.IsNotNull(pathConfig, "CombatPathConfig.asset should exist.");
                Assert.IsNotNull(magma, "Guild_Magma.asset should exist.");
                Assert.IsNotNull(gambit, "Guild_Gambit.asset should exist.");
                Assert.IsNotNull(volcanic, "Terrain_VolcanicRuins.asset should exist.");

                Assert.AreEqual(12, spellDb.Spells.Count, "Starter database should contain 12 spells.");
                Assert.AreEqual(3, pathConfig.Paths.Count, "CombatPathConfig should contain 3 paths.");
                Assert.IsTrue(spellDb.TryGetSpell("FIREBALL", out SpellSO fireball));
                Assert.IsTrue(spellDb.TryGetSpell("ELECTRO_SWAMP", out SpellSO electroSwamp));
                Assert.IsNotNull(fireball.AppliedStatusEffect);
                Assert.IsNotNull(electroSwamp.AppliedStatusEffect);

                // Verify dual-type effectiveness averaging: (Water->Fire 1.25 + Ground->Fire 1.25)/2 = 1.25
                // and Water->Grass (0.80) + Dark->Grass (1.00) = 0.90
                float electroVsGrass = combatConfig.GetSpellTypeMultiplier(electroSwamp, CombatElement.Grass);
                Assert.That(electroVsGrass, Is.EqualTo(0.90f).Within(0.001f));

                // Verify Guild & Terrain queries
                Assert.IsTrue(magma.HasSpellAffinity(fireball));
                Assert.IsTrue(gambit.UsesBluffFallback);
                Assert.AreEqual(1.15f, volcanic.GetGuildDamageMultiplier(GuildType.Magma), 0.001f);
                Assert.AreEqual(0.85f, volcanic.GetGuildDamageMultiplier(GuildType.Aqua), 0.001f);

                AAOHStarterAssetGenerator.ValidateStarterDataAssets();
            }
            finally
            {
                // Keep the 30-spell Canonical Roster active on disk after running starter asset validation
                AAOHCanonicalRosterImporter.ImportCanonicalRosterAssets();
            }
        }

        [Test]
        public void WizardSprite_ImportsWithBottomCenterPivotAndHumanHeight()
        {
            Sprite wizard = TempOpponentSpritePostprocessor.EnsureWizardSpriteImported();
            Assert.IsNotNull(wizard, "TempOpponentWizard.png should import as a Sprite.");
            Assert.AreEqual(FilterMode.Point, wizard.texture.filterMode);
            Assert.That(wizard.bounds.size.y, Is.EqualTo(1.75f).Within(0.02f));
            Assert.That(wizard.bounds.min.y, Is.EqualTo(0f).Within(0.02f));
        }

        [Test]
        public void OpponentHitboxCreator_SpawnsStandInAndSavesPrefab()
        {
            OpponentHitboxCreator.CreateOpponentHitboxInScene();
            GameObject spawned = Selection.activeGameObject;
            Assert.IsNotNull(spawned);
            Assert.AreEqual("OpponentHitbox_StandIn", spawned.name);
            _createdObjects.Add(spawned);

            var spriteSource = spawned.GetComponent<SpriteOpponentStandInSource>();
            var realTimeBridge = spawned.GetComponent<RealTimePersonDetectionBridge>();
            var hitbox = spawned.GetComponent<OpponentHitbox>();
            var box = spawned.GetComponent<BoxCollider>();

            Assert.IsNotNull(spriteSource);
            Assert.IsNotNull(realTimeBridge);
            Assert.IsNotNull(hitbox);
            Assert.IsNotNull(box);

            Assert.IsFalse(realTimeBridge.enabled, "RealTime bridge should start disabled while sprite stand-in is active.");
            Assert.IsTrue(spriteSource.enabled);
            Assert.IsNotNull(spriteSource.SpriteRenderer);
            Assert.IsTrue(spriteSource.SpriteRenderer.enabled);
            Assert.IsNotNull(spriteSource.SpriteRenderer.sprite);
            Assert.AreEqual("TempOpponentWizard", spriteSource.SpriteRenderer.sprite.name);
            Assert.IsTrue(hitbox.IsTargetable);

            // Verify collider bounds closely wrap the 1.75m Magma stand-in sprite (702x870 -> ~1.47m x 1.79m)
            Assert.That(box.size.y, Is.InRange(1.75f, 1.85f));
            Assert.That(box.size.x, Is.InRange(1.10f, 1.55f));
            Assert.That(box.center.y, Is.EqualTo(0.875f).Within(0.05f));

            OpponentHitboxCreator.SaveOpponentHitboxPrefab();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_AAOH/Prefabs/OpponentHitbox_StandIn.prefab");
            Assert.IsNotNull(prefab, "OpponentHitbox_StandIn.prefab should be created under Assets/_AAOH/Prefabs/.");
        }

        [Test]
        public void OpponentHitbox_RaycastZonesContainmentAndRealTimeSwapWork()
        {
            OpponentHitboxCreator.CreateOpponentHitboxInScene();
            GameObject targetGo = Selection.activeGameObject;
            Assert.IsNotNull(targetGo);
            Assert.AreEqual("OpponentHitbox_StandIn", targetGo.name);
            _createdObjects.Add(targetGo);

            targetGo.transform.position = new Vector3(0f, 0f, 3f);

            var camGo = new GameObject("TestARCamera");
            _createdObjects.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.pixelRect = new Rect(0f, 0f, 1080f, 1920f);
            cam.fieldOfView = 60f;
            camGo.transform.position = new Vector3(0f, 0.9f, 0f);
            camGo.transform.LookAt(new Vector3(0f, 0.9f, 3f));

            var hitbox = targetGo.GetComponent<OpponentHitbox>();
            var spriteSource = targetGo.GetComponent<SpriteOpponentStandInSource>();
            var realTimeBridge = targetGo.GetComponent<RealTimePersonDetectionBridge>();

            Physics.SyncTransforms();

            // Center of screen hits the torso of the wizard at (0, 0.9, 3)
            Vector3 torsoScreenPoint = cam.WorldToScreenPoint(new Vector3(0f, 0.9f, 3f));
            bool hitCenter = hitbox.TryScreenRaycast(torsoScreenPoint, cam, 10f, out OpponentHitReport torsoReport);
            Assert.IsTrue(hitCenter, "Screen raycast at wizard torso should hit OpponentHitbox.");
            Assert.AreEqual(OpponentHitZone.Torso, torsoReport.HitZone);

            // Head raycast hits Head zone
            Vector3 headScreenPoint = cam.WorldToScreenPoint(new Vector3(0f, 1.62f, 3f));
            bool hitHead = hitbox.TryScreenRaycast(headScreenPoint, cam, 10f, out OpponentHitReport headReport);
            Assert.IsTrue(hitHead, "Screen raycast at wizard hat/head should hit OpponentHitbox.");
            Assert.AreEqual(OpponentHitZone.Head, headReport.HitZone);

            // Lower body hit zone check
            Assert.AreEqual(OpponentHitZone.LowerBody, hitbox.EvaluateHitZone(new Vector3(0f, 0.25f, 3f)));

            // Off-target screen point misses
            Vector3 missScreenPoint = cam.WorldToScreenPoint(new Vector3(2.5f, 0.9f, 3f));
            bool hitMiss = hitbox.TryScreenRaycast(missScreenPoint, cam, 10f, out _);
            Assert.IsFalse(hitMiss, "Raycast well outside wizard width should miss.");

            // World point containment & screen rect projection
            Assert.IsTrue(hitbox.ContainsWorldPoint(new Vector3(0f, 0.9f, 3f)));
            Assert.IsFalse(hitbox.ContainsWorldPoint(new Vector3(2f, 0.9f, 3f)));
            Assert.IsTrue(hitbox.TryGetScreenRect(cam, out Rect screenRect));
            Assert.Greater(screenRect.width, 50f);
            Assert.Greater(screenRect.height, 100f);

            // Swap to RealTimePersonDetectionBridge
            int hitCount = 0;
            hitbox.OnHitDetected += (_, __) => hitCount++;

            hitbox.SetTrackingSource(realTimeBridge);
            Assert.IsFalse(spriteSource.SpriteRenderer.enabled, "Temporary sprite must auto-hide when RealTimePersonDetectionBridge is active.");
            Assert.IsFalse(hitbox.IsTargetable, "Real-time detector without samples yet should not be targetable.");

            realTimeBridge.PushWorldPersonDetection(
                new Vector3(0.5f, 0f, 4f),
                new Vector3(0.80f, 1.90f, 0.50f),
                0.92f);

            Assert.IsTrue(hitbox.IsTargetable);
            Assert.That(hitbox.HitboxCollider.size.y, Is.EqualTo(1.90f).Within(0.01f));
            Assert.That(hitbox.HitboxCollider.size.x, Is.EqualTo(0.80f).Within(0.01f));

            OpponentHitReport notifyReport = hitbox.NotifyHit(new Vector3(0f, 1.70f, 3f), Vector3.back);
            Assert.AreEqual(1, hitCount);
            Assert.AreEqual("REALTIME_PERSON_DETECTOR", notifyReport.SourceTag);
        }

        [Test]
        public void AllFiveGuildWizards_ImportAtHumanScale_AndSwitchOnGuildTheme()
        {
            var expected = new (GuildType guild, string spriteName)[]
            {
                (GuildType.Aqua, "Wizard_AQUA"),
                (GuildType.Magma, "Wizard_MAGMA"),
                (GuildType.Plasma, "Wizard_PLASMA"),
                (GuildType.HolyTrinity, "Wizard_HOLY_TRINITY"),
                (GuildType.Gambit, "Wizard_GAMBIT"),
            };

            var host = new GameObject(
                "TestFiveGuildWizards_StandIn",
                typeof(SpriteOpponentStandInSource),
                typeof(BoxCollider),
                typeof(OpponentHitbox));
            _createdObjects.Add(host);

            var spriteSource = host.GetComponent<SpriteOpponentStandInSource>();
            Assert.IsNotNull(spriteSource);
            spriteSource.ClearGuildTheme();
            spriteSource.EnsureSpriteVisual();
            Assert.AreEqual("TempOpponentWizard", spriteSource.SpriteRenderer.sprite.name);

            foreach (var entry in expected)
            {
                spriteSource.ApplyGuildTheme(entry.guild);
                Sprite s = spriteSource.SpriteRenderer.sprite;
                Assert.IsNotNull(s, $"Expected wizard sprite for {entry.guild}.");
                Assert.AreEqual(entry.spriteName, s.name);
                Assert.AreEqual(FilterMode.Point, s.texture.filterMode);
                Assert.That(s.bounds.size.y, Is.EqualTo(1.75f).Within(0.02f));
                Assert.That(s.bounds.min.y, Is.EqualTo(0f).Within(0.02f));
            }

            spriteSource.ClearGuildTheme();
            Assert.AreEqual("TempOpponentWizard", spriteSource.SpriteRenderer.sprite.name);
        }
    }
}
