using System.Collections.Generic;
using System.Reflection;
using AAOH.Core;
using AAOH.Data;
using AAOH.Data.Editor;
using AAOH.Presentation;
using AAOH.Presentation.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHPhase5CanonicalAndPresentationTests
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
        public void CanonicalRosterImporter_ImportsAll5Guilds_3Paths_10Terrains_30Spells_AndValidates()
        {
            AAOHCanonicalRosterImporter.ImportCanonicalRosterAssets();
            Assert.IsTrue(AAOHCanonicalRosterImporter.ValidateFullCanonicalRoster(), "Canonical roster validation failed.");

            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            var db = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");

            Assert.IsNotNull(config);
            Assert.IsNotNull(db);
            Assert.IsNotNull(pathConfig);
            Assert.AreEqual(1000, config.BaseMaxHealth);
            Assert.AreEqual(25, config.EnergyRegenPerTurn);
            Assert.AreEqual(12f, config.RealTimeEnergyRegenPerSecond, 0.001f);
            Assert.AreEqual(100, config.BaseAttackPower);
            Assert.AreEqual(50, config.BaseDefense);
            Assert.AreEqual(100, config.BaseSpeed);
            Assert.AreEqual(30, db.Spells.Count);
            Assert.AreEqual(3, pathConfig.Paths.Count);

            string[] expectedStatusIds =
            {
                "BURN", "FREEZE", "CHILL", "SHOCK", "BLIND",
                "SUFFOCATE", "ROOT", "FIRE_CLOAK", "BLUFF", "PURIFY"
            };
            foreach (string id in expectedStatusIds)
            {
                var status = AssetDatabase.LoadAssetAtPath<StatusEffectSO>($"Assets/_AAOH/DataAssets/StatusEffects/Status_{id}.asset");
                Assert.IsNotNull(status, $"Missing canonical status effect asset '{id}'.");
                Assert.IsNotNull(status.Icon, $"Missing icon on status '{id}'.");
                string iconPath = AssetDatabase.GetAssetPath(status.Icon);
                Assert.IsFalse(iconPath.Contains("/Placeholders/"), $"Status '{id}' still uses placeholder art: {iconPath}");
            }

            string[] expectedSpellIds =
            {
                "AQUA_IMPACT", "AURORA_BEAM", "BAPTISE", "BLIND", "BLIZZARD",
                "BLUFF", "BURN_LIFE", "DEATH_LIGHT", "ELECTRIC_BULLET", "ELECTRO_SWAMP",
                "FIREBALL", "FIRE_CLOAK", "FLAME_LEGION", "FLASHING_LIGHT", "FROZEN_HEAT",
                "FROZEN_WOOD", "GROUND_FALL", "GUST", "HEAL_LIGHTNING", "LIGHTNING",
                "QUICK_FREEZE", "ROYAL_INFERNO", "SOLAR_BEAM", "SPROUT", "STEAM",
                "STRUGGLE", "SUFFOCATING_GAS", "SURF", "VOLCANIC_ASTEROID", "VOLT_WAVE"
            };

            foreach (string id in expectedSpellIds)
            {
                Assert.IsTrue(db.TryGetSpell(id, out SpellSO spell), $"Missing canonical spell '{id}'.");
                Assert.IsNotNull(spell);
                Assert.IsNotNull(spell.Icon, $"Missing icon on spell '{id}'.");
                string iconPath = AssetDatabase.GetAssetPath(spell.Icon);
                Assert.IsFalse(iconPath.Contains("/Placeholders/"), $"Spell '{id}' still uses placeholder art: {iconPath}");
            }

            string[] expectedTerrains =
            {
                "AncientBasin", "CelestialCourt", "FloodedTemple", "FrozenExpanse", "NullNexus",
                "Skyreach", "TempestSanctum", "UmbralHollow", "VerdantWilds", "VolcanicRuins"
            };
            foreach (string slug in expectedTerrains)
            {
                var terrain = AssetDatabase.LoadAssetAtPath<TerrainSO>($"Assets/_AAOH/DataAssets/Terrains/Terrain_{slug}.asset");
                Assert.IsNotNull(terrain, $"Missing canonical terrain asset '{slug}'.");
                Assert.IsNotNull(terrain.Thumbnail, $"Missing thumbnail on terrain '{slug}'.");
                string thumbPath = AssetDatabase.GetAssetPath(terrain.Thumbnail);
                Assert.IsFalse(thumbPath.Contains("/Placeholders/"), $"Terrain '{slug}' still uses placeholder thumb: {thumbPath}");
                Assert.IsNotNull(terrain.GroundMaterial, $"Missing groundMaterial on terrain '{slug}'.");
                Assert.IsNotNull(terrain.GroundMaterial.mainTexture, $"Missing ground texture on terrain '{slug}'.");
            }

            string[] expectedGuilds = { "Aqua", "Gambit", "HolyTrinity", "Magma", "Plasma" };
            var loadedGuilds = new Dictionary<string, GuildSO>();
            foreach (string slug in expectedGuilds)
            {
                var guild = AssetDatabase.LoadAssetAtPath<GuildSO>($"Assets/_AAOH/DataAssets/Guilds/Guild_{slug}.asset");
                Assert.IsNotNull(guild, $"Missing canonical guild asset '{slug}'.");
                Assert.IsNotNull(guild.Icon, $"Missing emblem on guild '{slug}'.");
                string iconPath = AssetDatabase.GetAssetPath(guild.Icon);
                Assert.IsFalse(iconPath.Contains("/Placeholders/"), $"Guild '{slug}' still uses placeholder emblem: {iconPath}");
                Assert.GreaterOrEqual(guild.StartingSpells.Count, 4);
                Assert.IsNotNull(guild.FallbackSpell);
                loadedGuilds[slug] = guild;
            }

            // Run a headless match directly using the imported canonical ScriptableObjects
            var volcanic = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            var mgr = new CombatManager();
            var ai1 = new AICombatController(new SystemRandomProvider(7));
            var ai2 = new AICombatController(new SystemRandomProvider(11));

            BattleState state = mgr.StartMatch(new MatchSetup(
                config,
                volcanic,
                db,
                loadedGuilds["Gambit"],
                pathConfig.GetPath(CombatPathType.Aggressive),
                loadedGuilds["HolyTrinity"],
                pathConfig.GetPath(CombatPathType.Defensive),
                startingCombatant: CombatantId.Player,
                randomSeed: 99));

            int guard = 150;
            while (mgr.IsMatchActive && guard-- > 0)
            {
                CombatantId active = state.ActiveCombatantId;
                SpellSO pick = (active == CombatantId.Player ? ai1 : ai2).SelectBestSpell(state, active);
                Assert.IsNotNull(pick);
                mgr.TryExecuteAction(active, pick);
            }

            Assert.AreNotEqual(BattleOutcome.InProgress, state.Outcome);
        }

        [Test]
        public void AudioManager_VFXPoolManager_AndMobilePerformanceConfig_BindAndPoolCleanly()
        {
            var audioGo = Track(new GameObject("AudioManager", typeof(AudioManager)));
            var audio = audioGo.GetComponent<AudioManager>();
            audio.Initialize();
            Assert.AreEqual(8, audio.PooledSourceCount);

            var vfxGo = Track(new GameObject("VFXPoolManager", typeof(VFXPoolManager)));
            var vfx = vfxGo.GetComponent<VFXPoolManager>();
            var dummyVfxPrefab = Track(new GameObject("DummyVfxPrefab", typeof(MeshRenderer)));
            dummyVfxPrefab.SetActive(false);

            SetPrivateField(vfx, "defaultCastVfxPrefab", dummyVfxPrefab);
            SetPrivateField(vfx, "standardImpactVfxPrefab", dummyVfxPrefab);
            SetPrivateField(vfx, "shieldBlockVfxPrefab", dummyVfxPrefab);
            SetPrivateField(vfx, "defaultStatusVfxPrefab", dummyVfxPrefab);
            SetPrivateField(vfx, "prewarmCountPerPrefab", 2);
            vfx.PrewarmDefaults();
            Assert.GreaterOrEqual(vfx.GetAvailableCount(dummyVfxPrefab), 2);

            var perfGo = Track(new GameObject("MobilePerf", typeof(MobilePerformanceConfig)));
            var perf = perfGo.GetComponent<MobilePerformanceConfig>();
            perf.ApplyRuntimeSettings();
            Assert.AreEqual(60, Application.targetFrameRate);

            CombatConfigSO config = Track(CombatConfigSO.CreateTransient());
            StatusEffectSO fireCloakStatus = Track(StatusEffectSO.CreateTransient(
                "FIRE_CLOAK", "Fire Cloak", StatusEffectCategory.Shield, false, 3));
            SetPrivateField(fireCloakStatus, "shieldAmount", 120);
            SetPrivateField(fireCloakStatus, "reactiveThornsDamage", 35);
            StatusEffectSO burnStatus = Track(StatusEffectSO.CreateTransient(
                "BURN", "Burn", StatusEffectCategory.DamageOverTime, true, 3,
                StatusTickTiming.OnTurnStart, StatusStackRule.StackIntensity, 3, damagePerTick: 35));

            SpellSO fireCloak = Track(SpellSO.CreateTransient(
                "FIRE_CLOAK", "Fire Cloak", GuildType.Magma, CombatElement.Fire, 30, 3, 0,
                category: SpellCategory.Buff, appliedStatusEffect: fireCloakStatus,
                statusTarget: StatusTargetType.Self, statusApplyChance: 1f));
            SetPrivateField(fireCloak, "baseShield", 120);
            SpellSO fireball = Track(SpellSO.CreateTransient(
                "FIREBALL", "Fireball", GuildType.Magma, CombatElement.Fire, 12, 0, 60,
                appliedStatusEffect: burnStatus, statusTarget: StatusTargetType.Opponent, statusApplyChance: 1f));
            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Magma, CombatElement.Null, 0, 0, 40, isFallbackSpell: true));
            GuildSO magma = Track(GuildSO.CreateTransient(
                "MAGMA", GuildType.Magma, "Magma", "Molten", Color.red,
                new[] { CombatElement.Fire }, 0.25f, startingSpells: new[] { fireCloak, fireball }, fallbackSpell: struggle));
            CombatPathSO balanced = Track(CombatPathSO.CreateTransient("BALANCED", CombatPathType.Balanced, "Balanced", Color.green));

            var manager = new CombatManager();
            audio.BindCombatManager(manager);
            vfx.BindCombatManager(manager);
            Assert.IsTrue(audio.IsBound);
            Assert.IsTrue(vfx.IsBound);

            manager.StartMatch(new MatchSetup(
                config, null, null, magma, balanced, magma, balanced,
                startingCombatant: CombatantId.Player, randomSeed: 123));

            manager.TryExecuteAction(CombatantId.Player, fireCloak);
            manager.TryExecuteAction(CombatantId.Opponent, fireball);
            Assert.GreaterOrEqual(vfx.ActiveVfxCount, 2);

            vfx.ReturnAllActive();
            Assert.AreEqual(0, vfx.ActiveVfxCount);
            Assert.GreaterOrEqual(vfx.GetAvailableCount(dummyVfxPrefab), 2);
        }

        [Test]
        public void MobileBuildChecklistValidator_AppliesAndVerifiesAndroidIosUrpAndXrSettings()
        {
            Assert.IsTrue(AAOHMobileBuildChecklistValidator.ApplyAndVerifyMobileBuildChecklist(),
                "MobileBuildChecklistValidator failed to apply or validate mobile build settings.");

            Assert.IsTrue(
                AAOHMobileBuildChecklistValidator.VerifyMobileBuildChecklist(out List<string> failures, out List<string> checks),
                "Mobile checklist verification failed: " + string.Join("; ", failures));

            Assert.AreEqual(0, failures.Count);
            Assert.GreaterOrEqual(checks.Count, 8);
        }

        [Test]
        public void AudioVfxAndTerrainBuilders_PopulateMixerClipsElementalPrefabsAndTerrainProps()
        {
            AAOHAudioAssetBuilder.AudioAssetSet audio = AAOHAudioAssetBuilder.EnsureAllAudioAssets();
            AAOHVfxAndTerrainBuilder.VfxAssetSet vfxSet = AAOHVfxAndTerrainBuilder.EnsureAllVfxAndTerrainPrefabs();
            AAOHArtAutoBinder.BindAllArtAssets();

            Assert.IsNotNull(audio.Mixer, "AAOH_AudioMixer.mixer should exist.");
            Assert.IsNotNull(audio.SfxGroup, "SFX AudioMixerGroup missing.");
            Assert.IsNotNull(audio.AmbientGroup, "Ambient AudioMixerGroup missing.");
            Assert.IsNotNull(audio.MusicGroup, "Music AudioMixerGroup missing.");
            Assert.IsNotNull(audio.BattleMusicClip);
            Assert.IsNotNull(audio.ShieldBlockSfx);

            GameObject[] elementalPrefabs =
            {
                vfxSet.Fire, vfxSet.WaterIce, vfxSet.ElectricWind, vfxSet.Holy, vfxSet.DarkGambit
            };
            for (int i = 0; i < elementalPrefabs.Length; i++)
            {
                GameObject prefab = elementalPrefabs[i];
                Assert.IsNotNull(prefab, $"Elemental VFX prefab #{i} is null.");
                Assert.AreEqual(0, prefab.GetComponentsInChildren<Collider>(true).Length, "VFX prefabs must have zero Colliders.");
                MeshRenderer[] mrs = prefab.GetComponentsInChildren<MeshRenderer>(true);
                for (int r = 0; r < mrs.Length; r++)
                {
                    Assert.AreEqual(ShadowCastingMode.Off, mrs[r].shadowCastingMode, "Mobile VFX renderers must not cast shadows.");
                }
            }

            var fireball = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_FIREBALL.asset");
            var blizzard = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_BLIZZARD.asset");
            var lightning = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_LIGHTNING.asset");
            var baptise = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_BAPTISE.asset");
            var bluff = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_BLUFF.asset");
            Assert.AreSame(vfxSet.Fire, fireball.VfxPrefab);
            Assert.AreSame(vfxSet.WaterIce, blizzard.VfxPrefab);
            Assert.AreSame(vfxSet.ElectricWind, lightning.VfxPrefab);
            Assert.AreSame(vfxSet.Holy, baptise.VfxPrefab);
            Assert.AreSame(vfxSet.DarkGambit, bluff.VfxPrefab);
            Assert.IsNotNull(fireball.CastSfx);
            Assert.IsNotNull(fireball.ImpactSfx);

            var terrain = AssetDatabase.LoadAssetAtPath<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset");
            Assert.IsNotNull(terrain);
            Assert.IsNotNull(terrain.ArenaVisualPrefab, "Terrain_VolcanicRuins must bind its 3D ArenaVisualPrefab.");
            Assert.AreEqual("Assets/_AAOH/Art/Terrains/Prefab_Terrain_VOLCANIC_RUINS.prefab",
                AssetDatabase.GetAssetPath(terrain.ArenaVisualPrefab),
                "Terrain_VolcanicRuins must preserve the custom Blender arena prefab across auto-bind runs.");
            Assert.IsNotNull(terrain.ArenaVisualPrefab.transform.Find("NormalModeBackdropDome"),
                "Volcanic Ruins Blender prefab must preserve NormalModeBackdropDome for AR passthrough toggling.");
            Assert.IsNotNull(terrain.ArenaVisualPrefab.GetComponent<ArenaLivingMotion>(),
                "Volcanic Ruins Blender prefab must wire ArenaLivingMotion.");
            Assert.IsNotNull(terrain.GroundMaterial, "Terrain_VolcanicRuins must bind its HD floor material.");
            Assert.Greater(terrain.GroundMaterial.GetFloat("_BumpScale"), 0.5f,
                "Terrain_VolcanicRuins floor material must have normal map bump relief enabled.");
            Assert.IsNotNull(terrain.AmbientLoopSfx, "Terrain_VolcanicRuins must bind its AmbientLoopSfx.");
            Assert.AreEqual(0, terrain.ArenaVisualPrefab.GetComponentsInChildren<Collider>(true).Length,
                "Terrain prop prefabs must stay non-colliding so AR hitbox raycasts are unobstructed.");
            foreach (Renderer r in terrain.ArenaVisualPrefab.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode,
                    $"Volcanic Ruins renderer '{r.name}' must disable shadow casting for mobile 60 FPS.");
            }

            var vfxMgr = Track(new GameObject("VfxElementPoolTest")).AddComponent<VFXPoolManager>();
            SetPrivateField(vfxMgr, "fireVfxPrefab", vfxSet.Fire);
            SetPrivateField(vfxMgr, "waterIceVfxPrefab", vfxSet.WaterIce);
            SetPrivateField(vfxMgr, "electricWindVfxPrefab", vfxSet.ElectricWind);
            SetPrivateField(vfxMgr, "holyVfxPrefab", vfxSet.Holy);
            SetPrivateField(vfxMgr, "darkGambitVfxPrefab", vfxSet.DarkGambit);
            Assert.AreSame(vfxSet.WaterIce, vfxMgr.ResolveCastVfxPrefab(blizzard, out _));
            Assert.AreSame(vfxSet.ElectricWind, vfxMgr.ResolveCastVfxPrefab(lightning, out _));
        }
    }
}
