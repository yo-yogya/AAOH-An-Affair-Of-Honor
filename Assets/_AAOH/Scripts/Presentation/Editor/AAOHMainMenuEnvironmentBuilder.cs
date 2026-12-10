using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds the full 3D retro-fantasy Celestial Orrery Portal Courtyard prefab
    /// (Assets/_AAOH/Prefabs/MainMenu/Prefab_MainMenu_Courtyard.prefab) inspired by AAOH's
    /// grand dusk portal archway aesthetic, zero-collider mobile 60 FPS safe.
    /// </summary>
    public static class AAOHMainMenuEnvironmentBuilder
    {
        public const string MainMenuRoot = "Assets/_AAOH/Prefabs/MainMenu";
        public const string MeshesFolder = MainMenuRoot + "/Meshes";
        public const string MaterialsFolder = MainMenuRoot + "/Materials";
        public const string PrefabPath = MainMenuRoot + "/Prefab_MainMenu_Courtyard.prefab";

        [MenuItem("AAOH/UI/Build Main Menu 3D Environment Prefab", priority = 31)]
        public static GameObject EnsureMainMenuEnvironmentPrefab()
        {
            EnsureFolders();
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim = AAOHRoyalArenaEffectsFactory.EnsureSharedMaterials();

            // Custom menu materials harmonized with AAOH's twilight bronze-gold-verdigris palette
            Material verdigrisIron = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_VerdigrisBronze.mat", trim.StoneGrainTex, null,
                new Color(0.20f, 0.38f, 0.34f, 1f), new Color(0.05f, 0.14f, 0.12f, 1f), 0.18f,
                0.14f, 0.66f, 0.65f, new Color(0.55f, 0.90f, 0.80f, 1f), 0.30f);

            Material limestonePlaza = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CourtyardStone.mat", trim.StoneGrainTex, null,
                new Color(0.32f, 0.30f, 0.34f, 1f), new Color(0.07f, 0.06f, 0.08f, 1f), 0.08f,
                0.18f, 0.54f, 0.25f, new Color(0.95f, 0.72f, 0.50f, 1f), 0.22f);

            Material plazaGoldFloor = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial(
                "CELESTIAL_COURT",
                new Color(0.98f, 0.78f, 0.42f, 1f),
                emitStrength: 0.55f,
                smoothness: 0.70f,
                detailStrength: 0.14f,
                rimColor: new Color(1.0f, 0.85f, 0.52f, 1f),
                shockColor: new Color(0.45f, 0.88f, 0.92f, 1f),
                shockSpeed: 0.18f,
                shockStrength: 0.40f);

            Material waterPoolMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_ReflectingPool",
                new Color(0.14f, 0.24f, 0.36f, 0.78f),
                new Color(0.84f, 0.56f, 0.42f, 0.42f),
                patternMode: 2,
                scrollA: new Vector2(0.03f, 0.05f),
                scrollB: new Vector2(-0.02f, 0.04f),
                waveAmp: 0.008f,
                waveFreq: 1.6f,
                waveSpeed: 0.65f,
                additive: false,
                pinTopEdge: 0f,
                edgeFade: 0.55f,
                alphaGain: 0.72f,
                noiseScale: 4.5f);

            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial(
                "MAIN_MENU_DUSK",
                zenith: new Color(0.11f, 0.13f, 0.28f, 1f),
                mid: new Color(0.36f, 0.25f, 0.42f, 1f),
                horizon: new Color(0.86f, 0.52f, 0.38f, 1f),
                horizonGlow: new Color(1.0f, 0.76f, 0.44f, 1f),
                horizonGlowStrength: 0.92f,
                cloudTint: new Color(0.94f, 0.66f, 0.56f, 1f),
                cloudStrength: 0.58f,
                cloudSpeed: 0.016f,
                starStrength: 0.45f,
                auroraStrength: 0.18f,
                auroraColor: new Color(0.45f, 0.84f, 0.88f, 1f),
                celestialSize: 0.11f,
                celestialColor: new Color(1.0f, 0.84f, 0.54f, 1f),
                celestialDir: new Vector3(-0.18f, 0.28f, 0.94f));

            Material cypressMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CypressFoliage.mat", trim.StoneGrainTex, null,
                new Color(0.11f, 0.26f, 0.18f, 1f), new Color(0.04f, 0.12f, 0.08f, 1f), 0.10f,
                0.24f, 0.22f, 0.10f, new Color(0.95f, 0.72f, 0.44f, 1f), 0.28f);

            Material duskSilhouetteMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_DistantCitadel.mat", null, null,
                new Color(0.42f, 0.32f, 0.44f, 1f), new Color(0.32f, 0.22f, 0.28f, 1f), 0.35f,
                0f, 0.25f, 0.12f, new Color(1.0f, 0.74f, 0.50f, 1f), 0.42f);

            Material lanternGlow = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_LanternAmber", new Color(1.0f, 0.82f, 0.42f, 1f), new Color(1.0f, 0.72f, 0.24f, 1f), 2.5f, 1.8f, 0.8f);
            Material orbSunMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_SolarCore", new Color(1.0f, 0.88f, 0.44f, 1f), new Color(1.0f, 0.72f, 0.22f, 1f), 2.8f, 1.3f, 0.9f);
            Material orbAquaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbAqua", new Color(0.28f, 0.76f, 1.0f, 1f), new Color(0.18f, 0.68f, 1.0f, 1f), 2.2f, 1.5f, 0.8f);
            Material orbMagmaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbMagma", new Color(1.0f, 0.34f, 0.14f, 1f), new Color(1.0f, 0.28f, 0.10f, 1f), 2.3f, 1.9f, 0.8f);
            Material orbPlasmaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbPlasma", new Color(0.68f, 0.42f, 1.0f, 1f), new Color(0.55f, 0.36f, 1.0f, 1f), 2.3f, 2.2f, 0.8f);
            Material orbGambitMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbGambit", new Color(0.88f, 0.30f, 0.66f, 1f), new Color(0.84f, 0.22f, 0.56f, 1f), 2.1f, 1.7f, 0.8f);

            Material starTrackMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_CelestialTrack",
                new Color(0.95f, 0.82f, 0.52f, 0.78f),
                new Color(0.45f, 0.88f, 1.0f, 0.72f),
                patternMode: 0,
                scrollA: new Vector2(0.16f, 0f),
                scrollB: new Vector2(-0.10f, 0f),
                waveAmp: 0f,
                waveFreq: 1f,
                waveSpeed: 0.4f,
                additive: true,
                edgeFade: 0.45f,
                alphaGain: 0.95f,
                noiseScale: 5f);

            // Procedural low-poly meshes (zero Colliders, crisp silhouette)
            Mesh skyMesh = SaveMesh("Mesh_MenuSkyDome.asset", BuildSphereMesh(24, 14, invertWinding: true));
            Mesh unitBox = SaveMesh("Mesh_MenuBox.asset", BuildUnitBoxMesh());
            Mesh cylMesh = SaveMesh("Mesh_MenuCylinder.asset", BuildCylinderMesh(12));
            Mesh discMesh = SaveMesh("Mesh_MenuDisc.asset", BuildDiscMesh(36));
            Mesh ringMesh = SaveMesh("Mesh_MenuRing.asset", BuildTorusRingMesh(40, 12, 1.0f, 0.032f));
            Mesh thinTrackMesh = SaveMesh("Mesh_MenuTrackRing.asset", BuildTorusRingMesh(48, 8, 1.0f, 0.016f));
            Mesh archStoneMesh = SaveMesh("Mesh_MenuArchStone.asset", BuildArchMesh(26, 1.65f, 2.18f, 0.58f));
            Mesh archGoldMesh = SaveMesh("Mesh_MenuArchGold.asset", BuildArchMesh(26, 1.58f, 1.70f, 0.66f));
            Mesh archVerdigrisMesh = SaveMesh("Mesh_MenuArchVerdigris.asset", BuildArchMesh(26, 1.48f, 1.60f, 0.60f));
            Mesh cypressMesh = SaveMesh("Mesh_MenuCypress.asset", BuildCypressSpireMesh());
            Mesh orbMesh = SaveMesh("Mesh_MenuOrb.asset", BuildSphereMesh(14, 10, invertWinding: false));

            var root = new GameObject("Prefab_MainMenu_Courtyard");
            var spinList = new List<ArenaLivingMotion.SpinElement>(12);
            var bobList = new List<ArenaLivingMotion.BobElement>(12);
            var lightList = new List<ArenaLivingMotion.PulseLightElement>(8);
            var orbitList = new List<ArenaLivingMotion.OrbitElement>(12);
            var scaleList = new List<ArenaLivingMotion.PulseScaleElement>(8);

            // 0. Twilight Dusk SkyDome
            GameObject skyGo = SpawnPart("DuskSkyDome", root.transform, skyMesh, skyMat,
                Vector3.zero, Quaternion.identity, new Vector3(44f, 44f, 44f));
            _ = skyGo;

            // 1. Ceremonial Stone Courtyard & Celestial Mosaic Medallion (extended deep terrace so horizon never gaps behind fences)
            SpawnPart("CourtyardBaseDeck", root.transform, unitBox, limestonePlaza,
                new Vector3(0f, -0.22f, 2.2f), Quaternion.identity, new Vector3(32f, 0.44f, 22f));
            SpawnPart("CourtyardOuterApron", root.transform, unitBox, duskSilhouetteMat,
                new Vector3(0f, -0.35f, 8.0f), Quaternion.identity, new Vector3(44f, 0.30f, 16f));

            // Glowing ceremonial arcane floor disc at z = -0.85
            SpawnPart("PlazaCeremonialMedallion", root.transform, discMesh, plazaGoldFloor,
                new Vector3(0f, 0.008f, -0.85f), Quaternion.identity, new Vector3(5.8f, 1f, 5.8f));
            SpawnPart("PlazaInnerBronzeRing", root.transform, ringMesh, trim.Gold,
                new Vector3(0f, 0.016f, -0.85f), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.90f, 2.90f, 1.4f));
            SpawnPart("PlazaMidBronzeRing", root.transform, ringMesh, trim.Gold,
                new Vector3(0f, 0.014f, -0.85f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.55f, 1.55f, 1.1f));

            // 2. Reflecting Water Basins (Left & Right) + Carved Stone Curbs
            BuildReflectingPool(root.transform, -5.6f, unitBox, trim.IvoryMarble, waterPoolMat);
            BuildReflectingPool(root.transform, 5.6f, unitBox, trim.IvoryMarble, waterPoolMat);

            // 3. Central Portal Archway + Steps + Cypress Spires + Winged AAOH Emblem Crest (z = 4.4)
            float archZ = 4.4f;
            SpawnPart("PortalThresholdStep", root.transform, unitBox, trim.IvoryMarble,
                new Vector3(0f, 0.06f, archZ), Quaternion.identity, new Vector3(5.6f, 0.12f, 1.4f));

            // Flanking masonry piers
            BuildArchPier(root.transform, -2.02f, archZ, unitBox, trim.IvoryMarble, trim.Gold, verdigrisIron);
            BuildArchPier(root.transform, 2.02f, archZ, unitBox, trim.IvoryMarble, trim.Gold, verdigrisIron);

            // Concentric sculpted arches springing from y = 1.95m
            SpawnPart("PortalMainArchStone", root.transform, archStoneMesh, trim.IvoryMarble,
                new Vector3(0f, 1.95f, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchGold", root.transform, archGoldMesh, trim.Gold,
                new Vector3(0f, 1.95f, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchVerdigris", root.transform, archVerdigrisMesh, verdigrisIron,
                new Vector3(0f, 1.95f, archZ), Quaternion.identity, Vector3.one);

            // Decorative AAOH Heraldic Winged Crest & Sculpted 3D "A A O H" Monogram above Keystone (y = 4.28m)
            BuildAaohHeraldicCrest(root.transform, new Vector3(0f, 4.28f, archZ - 0.34f), unitBox, cylMesh, ringMesh,
                trim.Obsidian, trim.Gold, verdigrisIron, lanternGlow, lightList);

            // Symmetrical Sculpted Cypress Trees & Urns flanking the Portal
            BuildCypressAndUrn(root.transform, new Vector3(-2.65f, 0f, archZ - 0.55f), 1.0f, cypressMesh, cylMesh, trim.IvoryMarble, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(2.65f, 0f, archZ - 0.55f), 1.0f, cypressMesh, cylMesh, trim.IvoryMarble, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(-7.6f, 0f, 1.4f), 0.92f, cypressMesh, cylMesh, trim.IvoryMarble, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(7.6f, 0f, 1.4f), 0.92f, cypressMesh, cylMesh, trim.IvoryMarble, cypressMat);

            // 4. Curved Wrought-Iron & Gold Filigree Colonnade Wings + Lantern Pillars
            BuildColonnadeWing(root.transform, -1f, archZ, unitBox, cylMesh, ringMesh, archVerdigrisMesh, orbMesh,
                trim.IvoryMarble, verdigrisIron, trim.Gold, lanternGlow, lightList, scaleList);
            BuildColonnadeWing(root.transform, 1f, archZ, unitBox, cylMesh, ringMesh, archVerdigrisMesh, orbMesh,
                trim.IvoryMarble, verdigrisIron, trim.Gold, lanternGlow, lightList, scaleList);

            // Foreground Stone Lantern Pillars flanking the courtyard entrance
            BuildLanternPillar(root.transform, new Vector3(-4.0f, 0f, 0.25f), 1.0f, unitBox, cylMesh, orbMesh,
                trim.IvoryMarble, trim.Gold, verdigrisIron, lanternGlow, lightList, scaleList);
            BuildLanternPillar(root.transform, new Vector3(4.0f, 0f, 0.25f), 1.0f, unitBox, cylMesh, orbMesh,
                trim.IvoryMarble, trim.Gold, verdigrisIron, lanternGlow, lightList, scaleList);

            // 5. Towering Celestial Orrery / Astrolabe Spire (z = 5.15m, reaching y = 8.95m)
            BuildOrreryTower(root.transform, new Vector3(0f, 0f, 5.15f), unitBox, cylMesh, ringMesh, thinTrackMesh, orbMesh,
                verdigrisIron, trim.Gold, trim.Obsidian, starTrackMat, orbSunMat, orbAquaMat, orbMagmaMat, orbPlasmaMat, orbGambitMat,
                spinList, bobList, orbitList, lightList);

            // 6. Distant Citadel Vista visible through the open portal arch (z = 11..16m)
            BuildDistantCitadelVista(root.transform, unitBox, cylMesh, archStoneMesh, thinTrackMesh,
                duskSilhouetteMat, starTrackMat, spinList);

            // 7. Ambient Living Dusk Motes & Orrery Stardust
            BuildCourtyardParticleSystem("MainMenu_GoldenMotes", root.transform,
                new Vector3(0f, 1.4f, 0.8f), new Vector3(9.5f, 3.2f, 7.5f),
                trim.ParticleAddMat, new Color(1.0f, 0.84f, 0.44f, 0.85f), rate: 16f, sizeMin: 0.04f, sizeMax: 0.09f, upSpeed: 0.22f);

            BuildCourtyardParticleSystem("MainMenu_AstrolabeStardust", root.transform,
                new Vector3(0f, 6.8f, 5.15f), new Vector3(3.6f, 2.2f, 2.2f),
                trim.ParticleShardMat, new Color(0.55f, 0.90f, 1.0f, 0.90f), rate: 14f, sizeMin: 0.05f, sizeMax: 0.11f, upSpeed: 0.06f);

            // Attach ArenaLivingMotion to drive spinners, orbiting orbs, lantern shimmer cleanly
            var livingMotion = root.AddComponent<ArenaLivingMotion>();
            var so = new SerializedObject(livingMotion);
            WriteMotionArrays(so, spinList, bobList, lightList, orbitList, scaleList);
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureNoCollidersAndNoShadowCast(root);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AAOH MainMenu] Built 3D Main Menu Celestial Orrery Courtyard prefab at '{PrefabPath}'.");
            return saved;
        }

        private static void BuildReflectingPool(Transform parent, float centerX, Mesh boxMesh, Material curbMat, Material waterMat)
        {
            var pool = new GameObject(centerX < 0 ? "ReflectingPool_Left" : "ReflectingPool_Right").transform;
            pool.SetParent(parent, false);
            pool.localPosition = new Vector3(centerX, 0f, 0.6f);

            SpawnPart("WaterSurface", pool, boxMesh, waterMat, new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(3.1f, 0.02f, 6.4f));
            SpawnPart("CurbInner", pool, boxMesh, curbMat, new Vector3(centerX < 0 ? 1.62f : -1.62f, 0.07f, 0f), Quaternion.identity, new Vector3(0.22f, 0.14f, 6.8f));
            SpawnPart("CurbOuter", pool, boxMesh, curbMat, new Vector3(centerX < 0 ? -1.62f : 1.62f, 0.07f, 0f), Quaternion.identity, new Vector3(0.22f, 0.14f, 6.8f));
            SpawnPart("CurbFront", pool, boxMesh, curbMat, new Vector3(0f, 0.07f, -3.30f), Quaternion.identity, new Vector3(3.46f, 0.14f, 0.22f));
            SpawnPart("CurbBack", pool, boxMesh, curbMat, new Vector3(0f, 0.07f, 3.30f), Quaternion.identity, new Vector3(3.46f, 0.14f, 0.22f));
        }

        private static void BuildArchPier(Transform parent, float x, float z, Mesh boxMesh, Material stoneMat, Material goldMat, Material ironMat)
        {
            var pier = new GameObject(x < 0 ? "PortalPier_Left" : "PortalPier_Right").transform;
            pier.SetParent(parent, false);
            pier.localPosition = new Vector3(x, 0f, z);

            SpawnPart("PierBase", pier, boxMesh, stoneMat, new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(0.76f, 0.44f, 0.86f));
            SpawnPart("PierShaft", pier, boxMesh, stoneMat, new Vector3(0f, 1.18f, 0f), Quaternion.identity, new Vector3(0.60f, 1.56f, 0.72f));
            SpawnPart("PierInlay", pier, boxMesh, ironMat, new Vector3(0f, 1.18f, -0.37f), Quaternion.identity, new Vector3(0.32f, 1.24f, 0.05f));
            SpawnPart("PierCapital", pier, boxMesh, goldMat, new Vector3(0f, 2.02f, 0f), Quaternion.identity, new Vector3(0.74f, 0.18f, 0.84f));
        }

        private static void BuildAaohHeraldicCrest(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh ringMesh,
            Material obsidianMat, Material goldMat, Material verdigrisMat, Material glowMat,
            List<ArenaLivingMotion.PulseLightElement> lightList)
        {
            var crest = new GameObject("AAOH_HeraldicCrest").transform;
            crest.SetParent(parent, false);
            crest.localPosition = pos;

            // Backing gilded oval plaque + wings
            SpawnPart("CrestPlaque", crest, cylMesh, obsidianMat, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(1.68f, 0.06f, 0.74f));
            SpawnPart("CrestRim", crest, ringMesh, goldMat, new Vector3(0f, 0f, -0.04f), Quaternion.identity, new Vector3(0.86f, 0.40f, 1.1f));

            // Left & right heraldic stylized wings
            for (int side = -1; side <= 1; side += 2)
            {
                for (int w = 0; w < 3; w++)
                {
                    float wy = 0.08f - w * 0.11f;
                    float wx = side * (0.98f + w * 0.10f);
                    float wLen = 0.44f - w * 0.08f;
                    float rotZ = side * (16f - w * 8f);
                    SpawnPart($"WingFeather_{side}_{w}", crest, boxMesh, goldMat,
                        new Vector3(wx, wy, 0.02f), Quaternion.Euler(0f, 0f, rotZ), new Vector3(wLen, 0.065f, 0.05f));
                }
            }

            // Sculpted 3D Golden Block Letters "A A O H" sitting crisp and readable in front of obsidian backing
            float lz = -0.075f;
            Material letterMat = glowMat; // Warm glowing metallic gold
            BuildLetterA(crest, new Vector3(-0.54f, 0f, lz), boxMesh, letterMat);
            BuildLetterA(crest, new Vector3(-0.18f, 0f, lz), boxMesh, letterMat);
            BuildLetterO(crest, new Vector3(0.18f, 0f, lz), boxMesh, letterMat);
            BuildLetterH(crest, new Vector3(0.54f, 0f, lz), boxMesh, letterMat);

            // Warm crest halo point light
            AddPulseLight(crest, new Vector3(0f, 0.12f, -0.6f), new Color(1.0f, 0.80f, 0.42f, 1f), 2.1f, 0.45f, 0.8f, 4.5f, lightList);
        }

        private static void BuildLetterA(Transform parent, Vector3 center, Mesh boxMesh, Material mat)
        {
            var g = new GameObject("Letter_A").transform; g.SetParent(parent, false); g.localPosition = center;
            SpawnPart("L", g, boxMesh, mat, new Vector3(-0.065f, 0f, 0f), Quaternion.Euler(0f, 0f, -13f), new Vector3(0.055f, 0.34f, 0.05f));
            SpawnPart("R", g, boxMesh, mat, new Vector3(0.065f, 0f, 0f), Quaternion.Euler(0f, 0f, 13f), new Vector3(0.055f, 0.34f, 0.05f));
            SpawnPart("Mid", g, boxMesh, mat, new Vector3(0f, -0.03f, 0f), Quaternion.identity, new Vector3(0.14f, 0.05f, 0.05f));
            SpawnPart("Cap", g, boxMesh, mat, new Vector3(0f, 0.145f, 0f), Quaternion.identity, new Vector3(0.075f, 0.05f, 0.05f));
        }

        private static void BuildLetterO(Transform parent, Vector3 center, Mesh boxMesh, Material mat)
        {
            var g = new GameObject("Letter_O").transform; g.SetParent(parent, false); g.localPosition = center;
            SpawnPart("L", g, boxMesh, mat, new Vector3(-0.08f, 0f, 0f), Quaternion.identity, new Vector3(0.055f, 0.32f, 0.05f));
            SpawnPart("R", g, boxMesh, mat, new Vector3(0.08f, 0f, 0f), Quaternion.identity, new Vector3(0.055f, 0.32f, 0.05f));
            SpawnPart("T", g, boxMesh, mat, new Vector3(0f, 0.135f, 0f), Quaternion.identity, new Vector3(0.21f, 0.055f, 0.05f));
            SpawnPart("B", g, boxMesh, mat, new Vector3(0f, -0.135f, 0f), Quaternion.identity, new Vector3(0.21f, 0.055f, 0.05f));
        }

        private static void BuildLetterH(Transform parent, Vector3 center, Mesh boxMesh, Material mat)
        {
            var g = new GameObject("Letter_H").transform; g.SetParent(parent, false); g.localPosition = center;
            SpawnPart("L", g, boxMesh, mat, new Vector3(-0.08f, 0f, 0f), Quaternion.identity, new Vector3(0.055f, 0.33f, 0.05f));
            SpawnPart("R", g, boxMesh, mat, new Vector3(0.08f, 0f, 0f), Quaternion.identity, new Vector3(0.055f, 0.33f, 0.05f));
            SpawnPart("Mid", g, boxMesh, mat, new Vector3(0f, 0.01f, 0f), Quaternion.identity, new Vector3(0.18f, 0.055f, 0.05f));
        }

        private static void BuildCypressAndUrn(
            Transform parent, Vector3 pos, float scale, Mesh cypressMesh, Mesh cylMesh, Material stoneMat, Material cypressMat)
        {
            var tree = new GameObject("CourtyardCypress").transform;
            tree.SetParent(parent, false);
            tree.localPosition = pos;
            tree.localScale = Vector3.one * scale;

            SpawnPart("UrnPedestal", tree, cylMesh, stoneMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.62f, 0.48f, 0.62f));
            SpawnPart("UrnBowl", tree, cylMesh, stoneMat, new Vector3(0f, 0.56f, 0f), Quaternion.identity, new Vector3(0.76f, 0.22f, 0.76f));
            SpawnPart("FoliageSpire", tree, cypressMesh, cypressMat, new Vector3(0f, 0.65f, 0f), Quaternion.identity, Vector3.one);
        }

        private static void BuildColonnadeWing(
            Transform parent, float sideSign, float baseZ,
            Mesh boxMesh, Mesh cylMesh, Mesh ringMesh, Mesh archMesh, Mesh orbMesh,
            Material stoneMat, Material ironMat, Material goldMat, Material glowMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var wing = new GameObject(sideSign < 0 ? "ColonnadeWing_Left" : "ColonnadeWing_Right").transform;
            wing.SetParent(parent, false);

            // 4 graceful arched filigree bays curving toward the foreground edges (echoing the reference iron colonnade)
            Vector3[] postPositions = new[]
            {
                new Vector3(sideSign * 2.35f, 0f, baseZ),
                new Vector3(sideSign * 4.35f, 0f, baseZ - 0.15f),
                new Vector3(sideSign * 6.35f, 0f, baseZ - 0.55f),
                new Vector3(sideSign * 8.15f, 0f, baseZ - 1.55f),
                new Vector3(sideSign * 9.35f, 0f, baseZ - 3.30f),
            };

            for (int b = 0; b < postPositions.Length - 1; b++)
            {
                Vector3 a = postPositions[b];
                Vector3 c = postPositions[b + 1];
                Vector3 mid = (a + c) * 0.5f;
                Vector3 dir = c - a;
                float span = dir.magnitude;
                Quaternion rot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir.normalized), Vector3.up);

                var bay = new GameObject($"FiligreeBay_{b}").transform;
                bay.SetParent(wing, false);
                bay.localPosition = mid;
                bay.localRotation = rot;

                // Low stone plinth wall + top cornice rail
                SpawnPart("LowWall", bay, boxMesh, stoneMat, new Vector3(0f, 0.18f, 0f), Quaternion.identity, new Vector3(span, 0.36f, 0.24f));
                SpawnPart("TopRail", bay, boxMesh, ironMat, new Vector3(0f, 2.55f, 0f), Quaternion.identity, new Vector3(span, 0.08f, 0.12f));
                SpawnPart("MidRail", bay, boxMesh, goldMat, new Vector3(0f, 1.50f, 0f), Quaternion.identity, new Vector3(span, 0.05f, 0.08f));

                // Vertical wrought-iron spears
                for (int p = -2; p <= 2; p++)
                {
                    float px = (p / 2.5f) * (span * 0.45f);
                    SpawnPart($"Bar_{p}", bay, boxMesh, ironMat, new Vector3(px, 1.42f, 0f), Quaternion.identity, new Vector3(0.045f, 2.25f, 0.045f));
                }

                // Centered Gothic arch & golden solar rosette inside each bay
                SpawnPart("BayArch", bay, archMesh, ironMat, new Vector3(0f, 1.52f, 0f), Quaternion.identity, new Vector3(span * 0.28f, 0.52f, 0.15f));
                SpawnPart("BayRosette", bay, ringMesh, goldMat, new Vector3(0f, 1.88f, 0f), Quaternion.identity, new Vector3(0.32f, 0.32f, 0.6f));
            }

            // Corner & intermediate crowned stone lantern columns
            int[] lanternPosts = { 1, 3, 4 };
            foreach (int idx in lanternPosts)
            {
                bool tall = idx == 4;
                BuildLanternPillar(wing, postPositions[idx], tall ? 1.24f : 1.0f, boxMesh, cylMesh, orbMesh,
                    stoneMat, goldMat, ironMat, glowMat, lightList, scaleList);
            }
        }

        private static void BuildLanternPillar(
            Transform parent, Vector3 pos, float heightScale, Mesh boxMesh, Mesh cylMesh, Mesh orbMesh,
            Material stoneMat, Material goldMat, Material ironMat, Material glowMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var p = new GameObject("CourtyardLanternPillar").transform;
            p.SetParent(parent, false);
            p.localPosition = pos;
            p.localScale = new Vector3(1f, heightScale, 1f);

            SpawnPart("Pedestal", p, boxMesh, stoneMat, new Vector3(0f, 1.40f, 0f), Quaternion.identity, new Vector3(0.48f, 2.80f, 0.48f));
            SpawnPart("TrimCap", p, boxMesh, goldMat, new Vector3(0f, 2.84f, 0f), Quaternion.identity, new Vector3(0.58f, 0.12f, 0.58f));
            SpawnPart("LanternNeck", p, cylMesh, ironMat, new Vector3(0f, 3.04f, 0f), Quaternion.identity, new Vector3(0.22f, 0.24f, 0.22f));
            GameObject orb = SpawnPart("LanternOrb", p, orbMesh, glowMat, new Vector3(0f, 3.24f, 0f), Quaternion.identity, new Vector3(0.24f, 0.28f, 0.24f));
            SpawnPart("LanternCrown", p, cylMesh, goldMat, new Vector3(0f, 3.44f, 0f), Quaternion.identity, new Vector3(0.30f, 0.14f, 0.30f));

            scaleList.Add(new ArenaLivingMotion.PulseScaleElement
            {
                target = orb.transform,
                baseScale = orb.transform.localScale,
                pulseAxisGain = new Vector3(0.06f, 0.10f, 0.06f),
                frequencyHz = 1.8f,
                phaseOffset = pos.x * 0.7f + pos.z * 0.3f
            });

            if (Mathf.Abs(pos.x) < 5.0f)
            {
                AddPulseLight(p, new Vector3(0f, 3.25f, 0f), new Color(1.0f, 0.72f, 0.30f, 1f), 1.85f, 0.38f, 1.4f, 6.2f, lightList);
            }
        }

        private static void BuildOrreryTower(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh ringMesh, Mesh thinTrackMesh, Mesh orbMesh,
            Material verdigrisMat, Material goldMat, Material obsidianMat, Material trackMat,
            Material sunMat, Material aquaMat, Material magmaMat, Material plasmaMat, Material gambitMat,
            List<ArenaLivingMotion.SpinElement> spinList,
            List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseLightElement> lightList)
        {
            var tower = new GameObject("CelestialOrreryTower").transform;
            tower.SetParent(parent, false);
            tower.localPosition = pos;

            // Twin vertical lattice pylons framing the central astrolabe shaft (x = ±1.12m, y = 2.6..8.2m)
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * 1.12f;
                SpawnPart($"PylonPier_{side}", tower, boxMesh, verdigrisMat,
                    new Vector3(px, 5.45f, 0f), Quaternion.identity, new Vector3(0.28f, 6.30f, 0.32f));
                SpawnPart($"PylonGoldTrim_{side}", tower, boxMesh, goldMat,
                    new Vector3(px, 5.45f, -0.17f), Quaternion.identity, new Vector3(0.11f, 6.10f, 0.04f));
                SpawnPart($"PylonFinial_{side}", tower, cylMesh, goldMat,
                    new Vector3(px, 8.80f, 0f), Quaternion.identity, new Vector3(0.22f, 0.44f, 0.22f));
            }

            // Crosshead crown bridge & spire pinnacle
            SpawnPart("TowerLowerBridge", tower, boxMesh, goldMat, new Vector3(0f, 5.05f, 0f), Quaternion.identity, new Vector3(2.45f, 0.18f, 0.36f));
            SpawnPart("TowerCrownBeam", tower, boxMesh, verdigrisMat, new Vector3(0f, 8.48f, 0f), Quaternion.identity, new Vector3(2.68f, 0.28f, 0.42f));
            SpawnPart("TowerCrownGoldRail", tower, boxMesh, goldMat, new Vector3(0f, 8.66f, -0.05f), Quaternion.identity, new Vector3(2.80f, 0.10f, 0.36f));
            SpawnPart("TowerApexOrb", tower, orbMesh, goldMat, new Vector3(0f, 8.95f, 0f), Quaternion.identity, new Vector3(0.28f, 0.28f, 0.28f));

            // Vertical Elemental Conduit Spine + 3 Aligned Gems inside lower tower window (y = 3.5 .. 4.75m)
            SpawnPart("LowerConduitRod", tower, cylMesh, goldMat, new Vector3(0f, 4.15f, 0f), Quaternion.identity, new Vector3(0.06f, 1.55f, 0.06f));
            GameObject gem1 = SpawnPart("ConduitOrb_Magma", tower, orbMesh, magmaMat, new Vector3(0f, 4.55f, 0f), Quaternion.identity, Vector3.one * 0.24f);
            GameObject gem2 = SpawnPart("ConduitOrb_Aqua", tower, orbMesh, aquaMat, new Vector3(0f, 4.10f, 0f), Quaternion.identity, Vector3.one * 0.22f);
            GameObject gem3 = SpawnPart("ConduitOrb_Plasma", tower, orbMesh, plasmaMat, new Vector3(0f, 3.65f, 0f), Quaternion.identity, Vector3.one * 0.20f);
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem1.transform, baseLocalPosition = gem1.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 0f, spinYDegreesPerSecond = 35f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem2.transform, baseLocalPosition = gem2.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 1.6f, spinYDegreesPerSecond = -40f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem3.transform, baseLocalPosition = gem3.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 3.2f, spinYDegreesPerSecond = 45f });

            // UPPER CELESTIAL ARMILLARY ASTROLABE (center at y = 6.78m)
            var astrolabeCenter = new Vector3(0f, 6.78f, 0f);
            var astrolabe = new GameObject("CelestialAstrolabe").transform;
            astrolabe.SetParent(tower, false);
            astrolabe.localPosition = astrolabeCenter;

            // Radiant Golden Solar Core
            GameObject solarCore = SpawnPart("SolarCoreOrb", astrolabe, orbMesh, sunMat, Vector3.zero, Quaternion.identity, Vector3.one * 0.68f);
            spinList.Add(new ArenaLivingMotion.SpinElement { target = solarCore.transform, localAxis = Vector3.up, degreesPerSecond = 18f });

            // Counter-rotating Gimbal Rings
            GameObject ringOuter = SpawnPart("AstrolabeRing_Outer", astrolabe, ringMesh, goldMat, Vector3.zero, Quaternion.Euler(22f, 0f, 12f), new Vector3(1.16f, 1.16f, 1.16f));
            GameObject ringMid = SpawnPart("AstrolabeRing_Mid", astrolabe, ringMesh, verdigrisMat, Vector3.zero, Quaternion.Euler(-38f, 25f, -18f), new Vector3(0.92f, 0.92f, 0.92f));
            GameObject ringInner = SpawnPart("AstrolabeRing_Inner", astrolabe, ringMesh, goldMat, Vector3.zero, Quaternion.Euler(52f, -30f, 24f), new Vector3(0.66f, 0.66f, 0.66f));

            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringOuter.transform, localAxis = new Vector3(0.2f, 1f, 0.1f), degreesPerSecond = 14f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringMid.transform, localAxis = new Vector3(-0.35f, 0.8f, 0.45f), degreesPerSecond = -20f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringInner.transform, localAxis = new Vector3(0.55f, -0.7f, 0.35f), degreesPerSecond = 26f });

            // Wide Inclined Luminous Celestial Halo Tracks + 5 Orbiting Elemental Guild Spheres
            GameObject track1 = SpawnPart("CelestialTrack_Major", astrolabe, thinTrackMesh, trackMat, Vector3.zero, Quaternion.Euler(68f, 0f, -16f), new Vector3(2.35f, 2.35f, 1.0f));
            GameObject track2 = SpawnPart("CelestialTrack_Minor", astrolabe, thinTrackMesh, trackMat, Vector3.zero, Quaternion.Euler(-66f, 0f, 18f), new Vector3(1.92f, 1.92f, 1.0f));
            spinList.Add(new ArenaLivingMotion.SpinElement { target = track1.transform, localAxis = Vector3.forward, degreesPerSecond = 8f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = track2.transform, localAxis = Vector3.forward, degreesPerSecond = -10f });

            // Orbiting spheres (children of tower using astrolabeCenter so ArenaLivingMotion moves them smoothly along ellipses!)
            (string Name, Material Mat, float Radius, float DegPerSec, float InitAngle, float TiltX, float TiltZ, float Size)[] orbs =
            {
                ("OrbitOrb_Aqua", aquaMat, 2.35f, 16f, 18f, 22f, -16f, 0.24f),
                ("OrbitOrb_Magma", magmaMat, 2.35f, 16f, 198f, 22f, -16f, 0.26f),
                ("OrbitOrb_Plasma", plasmaMat, 1.92f, -21f, 85f, -24f, 18f, 0.22f),
                ("OrbitOrb_Holy", sunMat, 1.92f, -21f, 265f, -24f, 18f, 0.22f),
                ("OrbitOrb_Gambit", gambitMat, 1.42f, 25f, 130f, 12f, 10f, 0.18f),
            };

            foreach (var o in orbs)
            {
                GameObject orb = SpawnPart(o.Name, tower, orbMesh, o.Mat, astrolabeCenter + new Vector3(o.Radius, 0f, 0f), Quaternion.identity, Vector3.one * o.Size);
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = orb.transform,
                    orbitCenter = astrolabeCenter,
                    radiusMeters = o.Radius,
                    heightAmplitude = 0.08f,
                    degreesPerSecond = o.DegPerSec,
                    bobFrequencyHz = 0.7f,
                    initialAngleDeg = o.InitAngle,
                    tiltXDeg = o.TiltX,
                    tiltZDeg = o.TiltZ,
                    selfSpinDegPerSec = 32f
                });
            }

            AddPulseLight(astrolabe, new Vector3(0f, 0f, -0.8f), new Color(1.0f, 0.78f, 0.36f, 1f), 2.4f, 0.35f, 0.9f, 9.0f, lightList);
        }

        private static void BuildDistantCitadelVista(
            Transform parent, Mesh boxMesh, Mesh cylMesh, Mesh archMesh, Mesh thinTrackMesh,
            Material silhouetteMat, Material trackMat, List<ArenaLivingMotion.SpinElement> spinList)
        {
            var vista = new GameObject("DistantCitadelVista").transform;
            vista.SetParent(parent, false);
            vista.localPosition = new Vector3(0f, 0f, 12.5f);

            // Distant horizon citadel spires visible through the open center of the portal archway
            SpawnPart("CitadelBridgeDeck", vista, boxMesh, silhouetteMat, new Vector3(0f, 0.25f, 0f), Quaternion.identity, new Vector3(14.0f, 0.55f, 2.4f));
            SpawnPart("CitadelMainSpire", vista, cylMesh, silhouetteMat, new Vector3(0.42f, 1.55f, 1.2f), Quaternion.identity, new Vector3(0.44f, 2.60f, 0.44f));
            SpawnPart("CitadelLeftSpire", vista, cylMesh, silhouetteMat, new Vector3(-0.68f, 1.22f, 0.8f), Quaternion.identity, new Vector3(0.32f, 1.95f, 0.32f));
            SpawnPart("CitadelRightTower", vista, boxMesh, silhouetteMat, new Vector3(1.10f, 1.05f, 0.4f), Quaternion.identity, new Vector3(0.52f, 1.75f, 0.52f));
            SpawnPart("CitadelPortalArch", vista, archMesh, silhouetteMat, new Vector3(-0.18f, 0.48f, -0.4f), Quaternion.identity, new Vector3(0.48f, 0.48f, 0.48f));

            GameObject distantHalo = SpawnPart("CitadelAstralHalo", vista, thinTrackMesh, trackMat,
                new Vector3(0f, 1.62f, 0.3f), Quaternion.Euler(55f, 12f, 24f), new Vector3(0.95f, 0.95f, 1.0f));
            spinList.Add(new ArenaLivingMotion.SpinElement { target = distantHalo.transform, localAxis = new Vector3(0.3f, 1f, 0.2f), degreesPerSecond = 12f });
        }

        private static GameObject SpawnPart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static void AddPulseLight(
            Transform parent, Vector3 localPos, Color color, float baseIntensity, float pulseAmp, float freqHz, float range,
            List<ArenaLivingMotion.PulseLightElement> list)
        {
            var go = new GameObject("CourtyardGlowLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = baseIntensity;
            l.range = range;
            l.shadows = LightShadows.None;
            list.Add(new ArenaLivingMotion.PulseLightElement
            {
                target = l,
                baseIntensity = baseIntensity,
                pulseAmplitude = pulseAmp,
                frequencyHz = freqHz,
                phaseOffset = localPos.x * 0.5f + localPos.y * 0.3f
            });
        }

        private static void BuildCourtyardParticleSystem(
            string name, Transform parent, Vector3 localPos, Vector3 boxSize, Material mat,
            Color tint, float rate, float sizeMin, float sizeMax, float upSpeed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(upSpeed * 0.5f, upSpeed * 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = tint;
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxSize;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void EnsureNoCollidersAndNoShadowCast(GameObject root)
        {
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) UnityEngine.Object.DestroyImmediate(cols[i]);
            }

            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null)
                {
                    rends[i].shadowCastingMode = ShadowCastingMode.Off;
                    rends[i].receiveShadows = false;
                }
            }
        }

        private static void WriteMotionArrays(
            SerializedObject so,
            List<ArenaLivingMotion.SpinElement> spinList,
            List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            SerializedProperty sp = so.FindProperty("spinners");
            sp.arraySize = spinList.Count;
            for (int i = 0; i < spinList.Count; i++)
            {
                var e = sp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("target").objectReferenceValue = spinList[i].target;
                e.FindPropertyRelative("localAxis").vector3Value = spinList[i].localAxis;
                e.FindPropertyRelative("degreesPerSecond").floatValue = spinList[i].degreesPerSecond;
            }

            SerializedProperty bp = so.FindProperty("bobbers");
            bp.arraySize = bobList.Count;
            for (int i = 0; i < bobList.Count; i++)
            {
                var e = bp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("target").objectReferenceValue = bobList[i].target;
                e.FindPropertyRelative("baseLocalPosition").vector3Value = bobList[i].baseLocalPosition;
                e.FindPropertyRelative("amplitudeMeters").floatValue = bobList[i].amplitudeMeters;
                e.FindPropertyRelative("frequencyHz").floatValue = bobList[i].frequencyHz;
                e.FindPropertyRelative("phaseOffset").floatValue = bobList[i].phaseOffset;
                e.FindPropertyRelative("spinYDegreesPerSecond").floatValue = bobList[i].spinYDegreesPerSecond;
            }

            SerializedProperty lp = so.FindProperty("pulseLights");
            lp.arraySize = lightList.Count;
            for (int i = 0; i < lightList.Count; i++)
            {
                var e = lp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("target").objectReferenceValue = lightList[i].target;
                e.FindPropertyRelative("baseIntensity").floatValue = lightList[i].baseIntensity;
                e.FindPropertyRelative("pulseAmplitude").floatValue = lightList[i].pulseAmplitude;
                e.FindPropertyRelative("frequencyHz").floatValue = lightList[i].frequencyHz;
                e.FindPropertyRelative("phaseOffset").floatValue = lightList[i].phaseOffset;
            }

            SerializedProperty op = so.FindProperty("orbiters");
            op.arraySize = orbitList.Count;
            for (int i = 0; i < orbitList.Count; i++)
            {
                var e = op.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("target").objectReferenceValue = orbitList[i].target;
                e.FindPropertyRelative("orbitCenter").vector3Value = orbitList[i].orbitCenter;
                e.FindPropertyRelative("radiusMeters").floatValue = orbitList[i].radiusMeters;
                e.FindPropertyRelative("heightAmplitude").floatValue = orbitList[i].heightAmplitude;
                e.FindPropertyRelative("degreesPerSecond").floatValue = orbitList[i].degreesPerSecond;
                e.FindPropertyRelative("bobFrequencyHz").floatValue = orbitList[i].bobFrequencyHz;
                e.FindPropertyRelative("initialAngleDeg").floatValue = orbitList[i].initialAngleDeg;
                e.FindPropertyRelative("tiltXDeg").floatValue = orbitList[i].tiltXDeg;
                e.FindPropertyRelative("tiltZDeg").floatValue = orbitList[i].tiltZDeg;
                e.FindPropertyRelative("selfSpinDegPerSec").floatValue = orbitList[i].selfSpinDegPerSec;
            }

            SerializedProperty scp = so.FindProperty("scalePulsers");
            scp.arraySize = scaleList.Count;
            for (int i = 0; i < scaleList.Count; i++)
            {
                var e = scp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("target").objectReferenceValue = scaleList[i].target;
                e.FindPropertyRelative("baseScale").vector3Value = scaleList[i].baseScale;
                e.FindPropertyRelative("pulseAxisGain").vector3Value = scaleList[i].pulseAxisGain;
                e.FindPropertyRelative("frequencyHz").floatValue = scaleList[i].frequencyHz;
                e.FindPropertyRelative("phaseOffset").floatValue = scaleList[i].phaseOffset;
            }
        }

        private static Mesh SaveMesh(string assetName, Mesh mesh)
        {
            string path = $"{MeshesFolder}/{assetName}";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetUVs(0, mesh.uv);
                existing.SetTriangles(mesh.triangles, 0);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh BuildUnitBoxMesh()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh src = go.GetComponent<MeshFilter>().sharedMesh;
            Mesh clone = UnityEngine.Object.Instantiate(src);
            UnityEngine.Object.DestroyImmediate(go);
            clone.name = "MenuBox";
            return clone;
        }

        private static Mesh BuildCylinderMesh(int sides)
        {
            var m = new Mesh { name = "MenuCylinder" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * 0.5f;
                float z = Mathf.Sin(a) * 0.5f;
                verts.Add(new Vector3(x, -0.5f, z));
                verts.Add(new Vector3(x, 0.5f, z));
                uvs.Add(new Vector2(i / (float)sides, 0f));
                uvs.Add(new Vector2(i / (float)sides, 1f));
            }
            for (int i = 0; i < sides; i++)
            {
                int i0 = i * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
                tris.Add(i2); tris.Add(i1); tris.Add(i3);
            }
            int topC = verts.Count; verts.Add(new Vector3(0f, 0.5f, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
            int botC = verts.Count; verts.Add(new Vector3(0f, -0.5f, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                int t0 = verts.Count; verts.Add(new Vector3(Mathf.Cos(a0)*0.5f, 0.5f, Mathf.Sin(a0)*0.5f)); uvs.Add(Vector2.zero);
                int t1 = verts.Count; verts.Add(new Vector3(Mathf.Cos(a1)*0.5f, 0.5f, Mathf.Sin(a1)*0.5f)); uvs.Add(Vector2.zero);
                tris.Add(topC); tris.Add(t1); tris.Add(t0);
                int b0 = verts.Count; verts.Add(new Vector3(Mathf.Cos(a0)*0.5f, -0.5f, Mathf.Sin(a0)*0.5f)); uvs.Add(Vector2.zero);
                int b1 = verts.Count; verts.Add(new Vector3(Mathf.Cos(a1)*0.5f, -0.5f, Mathf.Sin(a1)*0.5f)); uvs.Add(Vector2.zero);
                tris.Add(botC); tris.Add(b0); tris.Add(b1);
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildDiscMesh(int segs)
        {
            var m = new Mesh { name = "MenuDisc" };
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts.Add(new Vector3(c * 0.5f, 0f, s * 0.5f));
                uvs.Add(new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f));
            }
            for (int i = 1; i <= segs; i++)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSphereMesh(int lon, int lat, bool invertWinding)
        {
            var m = new Mesh { name = invertWinding ? "MenuSkyDome" : "MenuSphere" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * 0.5f, Mathf.Cos(phi) * 0.5f, Mathf.Sin(phi) * Mathf.Sin(theta) * 0.5f));
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }
            int stride = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int i0 = y * stride + x, i1 = i0 + 1, i2 = i0 + stride, i3 = i2 + 1;
                    if (invertWinding)
                    {
                        tris.Add(i0); tris.Add(i1); tris.Add(i2);
                        tris.Add(i2); tris.Add(i1); tris.Add(i3);
                    }
                    else
                    {
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        tris.Add(i2); tris.Add(i3); tris.Add(i1);
                    }
                }
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildTorusRingMesh(int ringSegs, int tubeSegs, float majorR, float tubeR)
        {
            var m = new Mesh { name = "MenuRing" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= ringSegs; i++)
            {
                float u = i / (float)ringSegs;
                float a = u * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(a) * majorR, Mathf.Sin(a) * majorR, 0f);
                Vector3 rad = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= tubeSegs; j++)
                {
                    float v = j / (float)tubeSegs;
                    float b = v * Mathf.PI * 2f;
                    verts.Add(center + (rad * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * tubeR);
                    uvs.Add(new Vector2(u * 4f, v));
                }
            }
            int stride = tubeSegs + 1;
            for (int i = 0; i < ringSegs; i++)
            {
                for (int j = 0; j < tubeSegs; j++)
                {
                    int i0 = i * stride + j, i1 = i0 + 1, i2 = i0 + stride, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildArchMesh(int segs, float innerR, float outerR, float depth)
        {
            var m = new Mesh { name = "MenuArch" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hz = depth * 0.5f;

            void AddStrip(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
            {
                int k = verts.Count;
                verts.Add(a0); verts.Add(a1); verts.Add(b0); verts.Add(b1);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f));
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
                tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
            }

            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs;
                float t1 = (i + 1) / (float)segs;
                float th0 = t0 * Mathf.PI;
                float th1 = t1 * Mathf.PI;

                Vector3 iF0 = new Vector3(-Mathf.Cos(th0) * innerR, Mathf.Sin(th0) * innerR, -hz);
                Vector3 iF1 = new Vector3(-Mathf.Cos(th1) * innerR, Mathf.Sin(th1) * innerR, -hz);
                Vector3 oF0 = new Vector3(-Mathf.Cos(th0) * outerR, Mathf.Sin(th0) * outerR, -hz);
                Vector3 oF1 = new Vector3(-Mathf.Cos(th1) * outerR, Mathf.Sin(th1) * outerR, -hz);

                Vector3 iB0 = new Vector3(iF0.x, iF0.y, hz);
                Vector3 iB1 = new Vector3(iF1.x, iF1.y, hz);
                Vector3 oB0 = new Vector3(oF0.x, oF0.y, hz);
                Vector3 oB1 = new Vector3(oF1.x, oF1.y, hz);

                AddStrip(iF0, iF1, oF0, oF1); // front
                AddStrip(oB0, oB1, iB0, iB1); // back
                AddStrip(oF0, oF1, oB0, oB1); // outer extrados
                AddStrip(iB0, iB1, iF0, iF1); // inner intrados
            }

            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCypressSpireMesh()
        {
            var m = new Mesh { name = "MenuCypressSpire" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int sides = 8;
            (float y, float r)[] profile =
            {
                (0.00f, 0.16f), (0.35f, 0.36f), (0.95f, 0.32f), (1.55f, 0.24f), (2.15f, 0.15f), (2.68f, 0.04f)
            };

            for (int ring = 0; ring < profile.Length; ring++)
            {
                float y = profile[ring].y;
                float r = profile[ring].r;
                for (int s = 0; s <= sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2(s / (float)sides, ring / (float)(profile.Length - 1)));
                }
            }

            int stride = sides + 1;
            for (int ring = 0; ring < profile.Length - 1; ring++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int i0 = ring * stride + s, i1 = i0 + 1, i2 = i0 + stride, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_AAOH")) AssetDatabase.CreateFolder("Assets", "_AAOH");
            if (!AssetDatabase.IsValidFolder("Assets/_AAOH/Prefabs")) AssetDatabase.CreateFolder("Assets/_AAOH", "Prefabs");
            if (!AssetDatabase.IsValidFolder(MainMenuRoot)) AssetDatabase.CreateFolder("Assets/_AAOH/Prefabs", "MainMenu");
            if (!AssetDatabase.IsValidFolder(MeshesFolder)) AssetDatabase.CreateFolder(MainMenuRoot, "Meshes");
            if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder(MainMenuRoot, "Materials");
        }
    }
}
