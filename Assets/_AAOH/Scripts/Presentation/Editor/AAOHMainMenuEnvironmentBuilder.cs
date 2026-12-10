using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds the high-definition 3D retro-fantasy Celestial Orrery Portal Courtyard prefab
    /// (Assets/_AAOH/Prefabs/MainMenu/Prefab_MainMenu_Courtyard.prefab) with 1024px PBR textures,
    /// tangent-space normal maps, carved architectural relief, and zero-collider 60 FPS mobile safety.
    /// </summary>
    public static class AAOHMainMenuEnvironmentBuilder
    {
        public const string MainMenuRoot = "Assets/_AAOH/Prefabs/MainMenu";
        public const string MeshesFolder = MainMenuRoot + "/Meshes";
        public const string MaterialsFolder = MainMenuRoot + "/Materials";
        public const string TexturesFolder = MainMenuRoot + "/Textures";
        public const string PrefabPath = MainMenuRoot + "/Prefab_MainMenu_Courtyard.prefab";

        private delegate void PixelSampler(float u, float v, out Color32 albedo, out float height, out Color32 emit);

        [MenuItem("AAOH/UI/Build Main Menu 3D Environment Prefab", priority = 31)]
        public static GameObject EnsureMainMenuEnvironmentPrefab()
        {
            EnsureFolders();
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim = AAOHRoyalArenaEffectsFactory.EnsureSharedMaterials();

            // 1. High-Definition 1024px Procedural Textures + Tangent Normal / Emission Maps
            BuildAshlarMarbleTextures(out Texture2D marbleTex, out Texture2D marbleNormal);
            BuildVerdigrisBronzeTextures(out Texture2D bronzeTex, out Texture2D bronzeNormal);
            BuildPlazaMosaicTextures(out Texture2D mosaicTex, out Texture2D mosaicNormal, out Texture2D mosaicEmit);
            BuildAaohCrestTextures(out Texture2D crestTex, out Texture2D crestNormal, out Texture2D crestEmit);
            BuildCitadelFacadeTextures(out Texture2D citadelTex, out Texture2D citadelNormal, out Texture2D citadelEmit);

            // 2. High-Definition Courtyard Materials (Normal-mapped AAOH/ArenaSurface)
            Material verdigrisIron = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_VerdigrisBronze.mat", bronzeTex, null,
                new Color(0.76f, 0.86f, 0.82f, 1f), new Color(0.05f, 0.14f, 0.12f, 1f), 0.16f,
                0.08f, 0.72f, 0.74f, new Color(0.55f, 0.90f, 0.80f, 1f), 0.34f);
            ConfigureNormalAndTiling(verdigrisIron, bronzeNormal, 1.25f, new Vector2(2.0f, 3.0f));

            Material courtyardPaving = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CourtyardStone.mat", marbleTex, null,
                new Color(0.42f, 0.40f, 0.45f, 1f), new Color(0.07f, 0.06f, 0.08f, 1f), 0.08f,
                0.08f, 0.62f, 0.34f, new Color(0.95f, 0.72f, 0.50f, 1f), 0.24f);
            ConfigureNormalAndTiling(courtyardPaving, marbleNormal, 1.35f, new Vector2(10.0f, 7.0f));

            Material archMarble = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_ArchMarble_HD.mat", marbleTex, null,
                new Color(0.86f, 0.83f, 0.79f, 1f), new Color(0.08f, 0.07f, 0.06f, 1f), 0.10f,
                0.07f, 0.64f, 0.38f, new Color(1.0f, 0.82f, 0.56f, 1f), 0.28f);
            ConfigureNormalAndTiling(archMarble, marbleNormal, 1.25f, new Vector2(2.2f, 2.6f));

            Material colonnadePlinthMarble = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_PlinthMarble_HD.mat", marbleTex, null,
                new Color(0.76f, 0.74f, 0.72f, 1f), new Color(0.07f, 0.06f, 0.06f, 1f), 0.08f,
                0.07f, 0.60f, 0.32f, new Color(1.0f, 0.80f, 0.54f, 1f), 0.24f);
            ConfigureNormalAndTiling(colonnadePlinthMarble, marbleNormal, 1.20f, new Vector2(1.4f, 1.6f));

            Material plazaMosaicFloor = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_PlazaMosaic.mat", mosaicTex, mosaicEmit,
                new Color(0.92f, 0.90f, 0.88f, 1f), new Color(1.0f, 0.84f, 0.48f, 1f), 0.42f,
                0.10f, 0.68f, 0.28f, new Color(0.92f, 0.72f, 0.44f, 1f), 0.22f,
                pulseMin: 0.78f, pulseMax: 1.12f, pulseSpeed: 1.2f);
            ConfigureNormalAndTiling(plazaMosaicFloor, mosaicNormal, 1.15f, Vector2.one);

            Material crestPlaqueMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_AAOHCrest_HD.mat", crestTex, crestEmit,
                Color.white, new Color(1.0f, 0.88f, 0.52f, 1f), 1.35f,
                0.04f, 0.78f, 0.72f, new Color(1.0f, 0.84f, 0.44f, 1f), 0.40f,
                pulseMin: 0.86f, pulseMax: 1.14f, pulseSpeed: 1.6f);
            ConfigureNormalAndTiling(crestPlaqueMat, crestNormal, 1.45f, Vector2.one);

            Material duskSilhouetteMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_DistantCitadel.mat", citadelTex, citadelEmit,
                new Color(0.58f, 0.48f, 0.62f, 1f), new Color(1.0f, 0.76f, 0.40f, 1f), 0.95f,
                0.04f, 0.34f, 0.16f, new Color(1.0f, 0.74f, 0.50f, 1f), 0.46f,
                pulseMin: 0.88f, pulseMax: 1.10f, pulseSpeed: 1.1f);
            ConfigureNormalAndTiling(duskSilhouetteMat, citadelNormal, 0.95f, new Vector2(1.5f, 1.2f));

            Material duskMountainMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_HorizonRidge.mat", marbleTex, null,
                new Color(0.28f, 0.22f, 0.36f, 1f), new Color(0.14f, 0.09f, 0.16f, 1f), 0.18f,
                0.08f, 0.22f, 0.10f, new Color(0.95f, 0.68f, 0.44f, 1f), 0.35f);
            ConfigureNormalAndTiling(duskMountainMat, marbleNormal, 0.45f, new Vector2(6f, 2f));

            Material portalVeilMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_PortalVeil",
                new Color(0.94f, 0.66f, 0.36f, 0.22f),
                new Color(0.38f, 0.78f, 0.88f, 0.24f),
                patternMode: 1,
                scrollA: new Vector2(0.02f, 0.12f),
                scrollB: new Vector2(-0.02f, 0.08f),
                waveAmp: 0.014f,
                waveFreq: 2.2f,
                waveSpeed: 0.9f,
                additive: true,
                pinTopEdge: 0f,
                edgeFade: 0.75f,
                alphaGain: 0.38f,
                noiseScale: 3.4f);

            Material waterPoolMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_ReflectingPool",
                new Color(0.14f, 0.24f, 0.36f, 0.80f),
                new Color(0.84f, 0.56f, 0.42f, 0.44f),
                patternMode: 2,
                scrollA: new Vector2(0.03f, 0.05f),
                scrollB: new Vector2(-0.02f, 0.04f),
                waveAmp: 0.008f,
                waveFreq: 1.6f,
                waveSpeed: 0.65f,
                additive: false,
                pinTopEdge: 0f,
                edgeFade: 0.55f,
                alphaGain: 0.74f,
                noiseScale: 4.5f);

            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial(
                "MAIN_MENU_DUSK",
                zenith: new Color(0.10f, 0.12f, 0.27f, 1f),
                mid: new Color(0.36f, 0.25f, 0.43f, 1f),
                horizon: new Color(0.88f, 0.53f, 0.39f, 1f),
                horizonGlow: new Color(1.0f, 0.77f, 0.45f, 1f),
                horizonGlowStrength: 0.94f,
                cloudTint: new Color(0.95f, 0.67f, 0.56f, 1f),
                cloudStrength: 0.62f,
                cloudSpeed: 0.016f,
                starStrength: 0.50f,
                auroraStrength: 0.20f,
                auroraColor: new Color(0.45f, 0.84f, 0.88f, 1f),
                celestialSize: 0.11f,
                celestialColor: new Color(1.0f, 0.84f, 0.54f, 1f),
                celestialDir: new Vector3(-0.18f, 0.28f, 0.94f));

            Material cypressMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CypressFoliage.mat", trim.StoneGrainTex, null,
                new Color(0.11f, 0.27f, 0.18f, 1f), new Color(0.04f, 0.12f, 0.08f, 1f), 0.10f,
                0.24f, 0.24f, 0.12f, new Color(0.95f, 0.72f, 0.44f, 1f), 0.30f);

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

            // 3. Smooth High-Tessellation Procedural Meshes (zero Colliders, continuous UVs)
            Mesh skyMesh = SaveMesh("Mesh_MenuSkyDome.asset", BuildSphereMesh(32, 18, invertWinding: true));
            Mesh unitBox = SaveMesh("Mesh_MenuBox.asset", BuildUnitBoxMesh());
            Mesh quadMesh = SaveMesh("Mesh_MenuOvalCrest.asset", BuildFrontDiscMesh(48));
            Mesh cylMesh = SaveMesh("Mesh_MenuCylinder.asset", BuildCylinderMesh(28));
            Mesh coneMesh = SaveMesh("Mesh_MenuCone.asset", BuildConeMesh(20));
            Mesh discMesh = SaveMesh("Mesh_MenuDisc.asset", BuildDiscMesh(64));
            Mesh ringMesh = SaveMesh("Mesh_MenuRing.asset", BuildTorusRingMesh(64, 16, 1.0f, 0.032f));
            Mesh thinTrackMesh = SaveMesh("Mesh_MenuTrackRing.asset", BuildTorusRingMesh(64, 12, 1.0f, 0.016f));
            Mesh archStoneMesh = SaveMesh("Mesh_MenuArchStone.asset", BuildArchMesh(48, 1.72f, 2.30f, 0.64f));
            Mesh archGoldMesh = SaveMesh("Mesh_MenuArchGold.asset", BuildArchMesh(48, 1.64f, 1.76f, 0.72f));
            Mesh archVerdigrisMesh = SaveMesh("Mesh_MenuArchVerdigris.asset", BuildArchMesh(48, 1.54f, 1.66f, 0.66f));
            Mesh cypressMesh = SaveMesh("Mesh_MenuCypress.asset", BuildCypressSpireMesh());
            Mesh orbMesh = SaveMesh("Mesh_MenuOrb.asset", BuildSphereMesh(24, 14, invertWinding: false));

            var root = new GameObject("Prefab_MainMenu_Courtyard");
            var spinList = new List<ArenaLivingMotion.SpinElement>(12);
            var bobList = new List<ArenaLivingMotion.BobElement>(12);
            var lightList = new List<ArenaLivingMotion.PulseLightElement>(8);
            var orbitList = new List<ArenaLivingMotion.OrbitElement>(12);
            var scaleList = new List<ArenaLivingMotion.PulseScaleElement>(8);

            // 0. Twilight Dusk SkyDome
            SpawnPart("DuskSkyDome", root.transform, skyMesh, skyMat,
                Vector3.zero, Quaternion.identity, new Vector3(46f, 46f, 46f));

            // 1. Ceremonial Ashlar Flagstone Courtyard + Forward Celestial Mosaic Plaza
            SpawnPart("CourtyardBaseDeck", root.transform, unitBox, courtyardPaving,
                new Vector3(0f, -0.22f, 2.2f), Quaternion.identity, new Vector3(34f, 0.44f, 24f));
            SpawnPart("CourtyardOuterApron", root.transform, unitBox, duskMountainMat,
                new Vector3(0f, -0.35f, 8.6f), Quaternion.identity, new Vector3(46f, 0.30f, 16f));

            const float heroDaisZ = -2.25f;
            const float mosaicZ = -1.85f;
            SpawnPart("PlazaCeremonialMedallion", root.transform, discMesh, plazaMosaicFloor,
                new Vector3(0f, 0.010f, mosaicZ), Quaternion.identity, new Vector3(7.4f, 1f, 7.4f));
            SpawnPart("PlazaOuterBronzeRing", root.transform, ringMesh, trim.Gold,
                new Vector3(0f, 0.018f, mosaicZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(3.64f, 3.64f, 0.9f));
            SpawnPart("PlazaMidVerdigrisRing", root.transform, ringMesh, verdigrisIron,
                new Vector3(0f, 0.016f, mosaicZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.42f, 2.42f, 0.9f));

            // 2-Step Elevated Foreground Hero Dais (raises enlarged Hero Wizard proudly above command dock to y = 0.40m)
            SpawnPart("HeroDaisStep1", root.transform, cylMesh, archMarble,
                new Vector3(0f, 0.10f, heroDaisZ), Quaternion.identity, new Vector3(3.40f, 0.20f, 3.40f));
            SpawnPart("HeroDaisStep1Rim", root.transform, ringMesh, verdigrisIron,
                new Vector3(0f, 0.202f, heroDaisZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.68f, 1.68f, 0.72f));

            SpawnPart("HeroDaisBase", root.transform, cylMesh, archMarble,
                new Vector3(0f, 0.30f, heroDaisZ), Quaternion.identity, new Vector3(2.68f, 0.20f, 2.68f));
            SpawnPart("HeroDaisGoldRim", root.transform, ringMesh, trim.Gold,
                new Vector3(0f, 0.402f, heroDaisZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.33f, 1.33f, 0.72f));
            SpawnPart("HeroDaisMosaicCap", root.transform, discMesh, plazaMosaicFloor,
                new Vector3(0f, 0.403f, heroDaisZ), Quaternion.identity, new Vector3(2.58f, 1f, 2.58f));

            Material runeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_AAOH/Art/VFX/Materials/Mat_ArcaneRuneCircle.mat");
            if (runeMat != null)
            {
                GameObject duelSeal = SpawnPart("HeroSealHalo", root.transform, discMesh, runeMat,
                    new Vector3(0f, 0.408f, heroDaisZ), Quaternion.identity, new Vector3(2.50f, 1f, 2.50f));
                spinList.Add(new ArenaLivingMotion.SpinElement { target = duelSeal.transform, localAxis = Vector3.up, degreesPerSecond = 11f });
            }

            // Twin Ceremonial Braziers framing the foreground Hero plaza
            BuildCourtyardBrazier(root.transform, new Vector3(-2.95f, 0f, 0.65f), unitBox, cylMesh, orbMesh,
                archMarble, verdigrisIron, trim.Gold, orbMagmaMat, trim.ParticleAddMat, lightList, scaleList);
            BuildCourtyardBrazier(root.transform, new Vector3(2.95f, 0f, 0.65f), unitBox, cylMesh, orbMesh,
                archMarble, verdigrisIron, trim.Gold, orbMagmaMat, trim.ParticleAddMat, lightList, scaleList);

            // 2. Reflecting Water Basins (Left & Right) + Carved Marble Curbs & Corner Finials
            BuildReflectingPool(root.transform, -5.85f, unitBox, cylMesh, orbMesh, colonnadePlinthMarble, trim.Gold, waterPoolMat);
            BuildReflectingPool(root.transform, 5.85f, unitBox, cylMesh, orbMesh, colonnadePlinthMarble, trim.Gold, waterPoolMat);

            // 3. Monumental Portal Archway + Fluted Piers + Voussoir Arch Stones + HD AAOH Heraldic Crest (z = 4.4)
            const float archZ = 4.4f;
            SpawnPart("PortalThresholdStep", root.transform, unitBox, colonnadePlinthMarble,
                new Vector3(0f, 0.08f, archZ), Quaternion.identity, new Vector3(6.2f, 0.16f, 1.65f));
            SpawnPart("PortalInnerThresholdStep", root.transform, unitBox, archMarble,
                new Vector3(0f, 0.19f, archZ), Quaternion.identity, new Vector3(5.2f, 0.08f, 1.25f));

            BuildArchPier(root.transform, -2.08f, archZ, unitBox, cylMesh, archMarble, trim.Gold, verdigrisIron);
            BuildArchPier(root.transform, 2.08f, archZ, unitBox, cylMesh, archMarble, trim.Gold, verdigrisIron);

            // Concentric sculpted arches springing from y = 2.15m
            const float archSpringY = 2.15f;
            SpawnPart("PortalMainArchStone", root.transform, archStoneMesh, archMarble,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchGold", root.transform, archGoldMesh, trim.Gold,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchVerdigris", root.transform, archVerdigrisMesh, verdigrisIron,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);

            // 11 Carved Raised Voussoir Moulding Stones along the Archway Intrados/Extrados
            BuildArchVoussoirs(root.transform, archSpringY, archZ, unitBox, archMarble, trim.Gold);

            SpawnPart("PortalKeystone", root.transform, unitBox, trim.Gold,
                new Vector3(0f, 4.18f, archZ - 0.14f), Quaternion.identity, new Vector3(0.54f, 0.64f, 0.50f));
            SpawnPart("PortalVeilCurtain", root.transform, discMesh, portalVeilMat,
                new Vector3(0f, 2.06f, archZ + 0.04f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(3.05f, 1f, 3.30f));

            // Flanking Royal Verdigris Banners beside the archway piers
            BuildArchBanner(root.transform, new Vector3(-2.46f, 1.82f, archZ - 0.34f), unitBox, cylMesh, verdigrisIron, trim.Gold);
            BuildArchBanner(root.transform, new Vector3(2.46f, 1.82f, archZ - 0.34f), unitBox, cylMesh, verdigrisIron, trim.Gold);

            // High-Definition Engraved AAOH Heraldic Crest Plaque + Winged Frame (y = 4.66m)
            BuildAaohHeraldicCrest(root.transform, new Vector3(0f, 4.66f, archZ - 0.38f),
                unitBox, cylMesh, quadMesh, ringMesh, trim.Obsidian, trim.Gold, crestPlaqueMat, lightList);

            // Symmetrical Sculpted Cypress Spires & Fluted Stone Urns + Courtyard Planters
            BuildCypressAndUrn(root.transform, new Vector3(-2.78f, 0f, archZ - 0.60f), 1.06f, cypressMesh, cylMesh, archMarble, verdigrisIron, trim.Gold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(2.78f, 0f, archZ - 0.60f), 1.06f, cypressMesh, cylMesh, archMarble, verdigrisIron, trim.Gold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(-7.75f, 0f, 1.45f), 0.94f, cypressMesh, cylMesh, archMarble, verdigrisIron, trim.Gold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(7.75f, 0f, 1.45f), 0.94f, cypressMesh, cylMesh, archMarble, verdigrisIron, trim.Gold, cypressMat);

            // 4. Curved Wrought-Iron & Gold Filigree Colonnade Wings + Lantern Pillars
            BuildColonnadeWing(root.transform, -1f, archZ, unitBox, cylMesh, coneMesh, ringMesh, archVerdigrisMesh, orbMesh,
                colonnadePlinthMarble, verdigrisIron, trim.Gold, lanternGlow, lightList, scaleList);
            BuildColonnadeWing(root.transform, 1f, archZ, unitBox, cylMesh, coneMesh, ringMesh, archVerdigrisMesh, orbMesh,
                colonnadePlinthMarble, verdigrisIron, trim.Gold, lanternGlow, lightList, scaleList);

            // Foreground Crowned Stone Lantern Pillars flanking the entrance
            BuildLanternPillar(root.transform, new Vector3(-4.25f, 0f, 0.15f), 1.02f, unitBox, cylMesh, coneMesh, orbMesh,
                archMarble, trim.Gold, verdigrisIron, lanternGlow, lightList, scaleList);
            BuildLanternPillar(root.transform, new Vector3(4.25f, 0f, 0.15f), 1.02f, unitBox, cylMesh, coneMesh, orbMesh,
                archMarble, trim.Gold, verdigrisIron, lanternGlow, lightList, scaleList);

            // 5. Towering Celestial Orrery / Astrolabe Spire (z = 5.20m)
            BuildOrreryTower(root.transform, new Vector3(0f, 0f, 5.20f), unitBox, cylMesh, coneMesh, ringMesh, thinTrackMesh, orbMesh,
                verdigrisIron, trim.Gold, trim.Obsidian, starTrackMat, orbSunMat, orbAquaMat, orbMagmaMat, orbPlasmaMat, orbGambitMat,
                spinList, bobList, orbitList, lightList);

            // 6. Rich Detailed Distant Citadel Sanctuary Vista visible through the open portal arch
            BuildDistantCitadelVista(root.transform, unitBox, cylMesh, coneMesh, archStoneMesh, thinTrackMesh,
                duskSilhouetteMat, duskMountainMat, trim.Gold, starTrackMat, spinList);

            // 7. Ambient Living Dusk Motes & Orrery Stardust
            BuildCourtyardParticleSystem("MainMenu_GoldenMotes", root.transform,
                new Vector3(0f, 1.7f, 0.4f), new Vector3(13.5f, 3.8f, 8.5f),
                trim.ParticleAddMat, new Color(1.0f, 0.84f, 0.46f, 0.88f), rate: 26f, sizeMin: 0.045f, sizeMax: 0.10f, upSpeed: 0.24f);

            BuildCourtyardParticleSystem("MainMenu_AstrolabeStardust", root.transform,
                new Vector3(0f, 7.05f, 5.20f), new Vector3(4.2f, 2.5f, 2.5f),
                trim.ParticleShardMat, new Color(0.55f, 0.90f, 1.0f, 0.92f), rate: 18f, sizeMin: 0.055f, sizeMax: 0.12f, upSpeed: 0.07f);

            // Attach ArenaLivingMotion
            var livingMotion = root.AddComponent<ArenaLivingMotion>();
            var so = new SerializedObject(livingMotion);
            WriteMotionArrays(so, spinList, bobList, lightList, orbitList, scaleList);
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureNoCollidersAndNoShadowCast(root);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AAOH MainMenu] Built HD 1024px 3D Main Menu Celestial Orrery Courtyard prefab at '{PrefabPath}'.");
            return saved;
        }

        private static void ConfigureNormalAndTiling(Material mat, Texture2D normalMap, float bumpScale, Vector2 tiling)
        {
            if (mat == null) return;
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
            }
            if (mat.HasProperty("_BumpScale"))
            {
                mat.SetFloat("_BumpScale", bumpScale);
            }
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTextureScale("_BaseMap", tiling);
            }
            EditorUtility.SetDirty(mat);
        }

        // -----------------------------------------------------------------------------------------
        //  COURTYARD ARCHITECTURE BUILDERS
        // -----------------------------------------------------------------------------------------

        private static void BuildReflectingPool(
            Transform parent, float centerX, Mesh boxMesh, Mesh cylMesh, Mesh orbMesh,
            Material curbMat, Material goldMat, Material waterMat)
        {
            var pool = new GameObject(centerX < 0 ? "ReflectingPool_Left" : "ReflectingPool_Right").transform;
            pool.SetParent(parent, false);
            pool.localPosition = new Vector3(centerX, 0f, 0.45f);

            SpawnPart("WaterSurface", pool, boxMesh, waterMat, new Vector3(0f, 0.024f, 0f), Quaternion.identity, new Vector3(3.1f, 0.02f, 6.4f));
            SpawnPart("CurbInner", pool, boxMesh, curbMat, new Vector3(centerX < 0 ? 1.62f : -1.62f, 0.08f, 0f), Quaternion.identity, new Vector3(0.24f, 0.16f, 6.9f));
            SpawnPart("CurbOuter", pool, boxMesh, curbMat, new Vector3(centerX < 0 ? -1.62f : 1.62f, 0.08f, 0f), Quaternion.identity, new Vector3(0.24f, 0.16f, 6.9f));
            SpawnPart("CurbFront", pool, boxMesh, curbMat, new Vector3(0f, 0.08f, -3.34f), Quaternion.identity, new Vector3(3.52f, 0.16f, 0.24f));
            SpawnPart("CurbBack", pool, boxMesh, curbMat, new Vector3(0f, 0.08f, 3.34f), Quaternion.identity, new Vector3(3.52f, 0.16f, 0.24f));

            // Brass corner bollards along pool curb
            float innerX = centerX < 0 ? 1.62f : -1.62f;
            SpawnPart("PoolPost_Front", pool, cylMesh, curbMat, new Vector3(innerX, 0.18f, -3.34f), Quaternion.identity, new Vector3(0.32f, 0.36f, 0.32f));
            SpawnPart("PoolFinial_Front", pool, orbMesh, goldMat, new Vector3(innerX, 0.40f, -3.34f), Quaternion.identity, Vector3.one * 0.18f);
            SpawnPart("PoolPost_Back", pool, cylMesh, curbMat, new Vector3(innerX, 0.18f, 3.34f), Quaternion.identity, new Vector3(0.32f, 0.36f, 0.32f));
            SpawnPart("PoolFinial_Back", pool, orbMesh, goldMat, new Vector3(innerX, 0.40f, 3.34f), Quaternion.identity, Vector3.one * 0.18f);
        }

        private static void BuildArchPier(
            Transform parent, float x, float z, Mesh boxMesh, Mesh cylMesh,
            Material stoneMat, Material goldMat, Material ironMat)
        {
            var pier = new GameObject(x < 0 ? "PortalPier_Left" : "PortalPier_Right").transform;
            pier.SetParent(parent, false);
            pier.localPosition = new Vector3(x, 0f, z);

            SpawnPart("PierPlinth", pier, boxMesh, stoneMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.84f, 0.48f, 0.94f));
            SpawnPart("PierBaseTrim", pier, boxMesh, goldMat, new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(0.76f, 0.08f, 0.86f));
            SpawnPart("PierShaft", pier, boxMesh, stoneMat, new Vector3(0f, 1.32f, 0f), Quaternion.identity, new Vector3(0.66f, 1.60f, 0.76f));
            SpawnPart("PierPilasterL", pier, cylMesh, stoneMat, new Vector3(-0.24f, 1.32f, -0.37f), Quaternion.identity, new Vector3(0.14f, 1.50f, 0.14f));
            SpawnPart("PierPilasterR", pier, cylMesh, stoneMat, new Vector3(0.24f, 1.32f, -0.37f), Quaternion.identity, new Vector3(0.14f, 1.50f, 0.14f));
            SpawnPart("PierInlay", pier, boxMesh, ironMat, new Vector3(0f, 1.32f, -0.39f), Quaternion.identity, new Vector3(0.24f, 1.34f, 0.05f));
            SpawnPart("PierCapital", pier, boxMesh, goldMat, new Vector3(0f, 2.20f, 0f), Quaternion.identity, new Vector3(0.82f, 0.20f, 0.90f));
        }

        private static void BuildArchVoussoirs(
            Transform parent, float springY, float archZ, Mesh boxMesh, Material stoneMat, Material goldMat)
        {
            const int count = 11;
            const float radius = 2.02f;
            for (int i = 0; i < count; i++)
            {
                if (i == count / 2) continue; // Center occupied by gold keystone
                float t = (i + 0.5f) / count;
                float th = t * Mathf.PI;
                float vx = -Mathf.Cos(th) * radius;
                float vy = springY + Mathf.Sin(th) * radius;
                float deg = (th * Mathf.Rad2Deg) - 90f;
                bool goldAccent = (i % 2 == 1);
                SpawnPart($"ArchVoussoir_{i}", parent, boxMesh, goldAccent ? goldMat : stoneMat,
                    new Vector3(vx, vy, archZ - 0.04f),
                    Quaternion.Euler(0f, 0f, deg),
                    new Vector3(0.20f, goldAccent ? 0.58f : 0.62f, goldAccent ? 0.72f : 0.70f));
            }
        }

        private static void BuildAaohHeraldicCrest(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh quadMesh, Mesh ringMesh,
            Material obsidianMat, Material goldMat, Material crestPlaqueMat,
            List<ArenaLivingMotion.PulseLightElement> lightList)
        {
            var crest = new GameObject("AAOH_HeraldicCrest").transform;
            crest.SetParent(parent, false);
            crest.localPosition = pos;

            // Layered metallic frame backing + engraved 1024x512 HD AAOH Crest Plaque
            SpawnPart("CrestPlaqueBacking", crest, cylMesh, obsidianMat,
                new Vector3(0f, 0f, 0.03f), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.04f, 0.08f, 0.94f));
            SpawnPart("CrestPlaqueRim", crest, ringMesh, goldMat,
                new Vector3(0f, 0f, 0.00f), Quaternion.identity, new Vector3(1.04f, 0.49f, 1.15f));
            SpawnPart("CrestEngravedFace", crest, quadMesh, crestPlaqueMat,
                new Vector3(0f, 0f, -0.045f), Quaternion.identity, new Vector3(2.04f, 0.95f, 1f));

            // Left & right sculpted heraldic wing feathers + pinnacle finial
            for (int side = -1; side <= 1; side += 2)
            {
                for (int w = 0; w < 4; w++)
                {
                    float wy = 0.14f - w * 0.11f;
                    float wx = side * (1.14f + w * 0.11f);
                    float wLen = 0.52f - w * 0.08f;
                    float rotZ = side * (18f - w * 7f);
                    SpawnPart($"WingFeather_{side}_{w}", crest, boxMesh, goldMat,
                        new Vector3(wx, wy, 0.02f), Quaternion.Euler(0f, 0f, rotZ), new Vector3(wLen, 0.07f, 0.05f));
                }
            }

            AddPulseLight(crest, new Vector3(0f, 0.08f, -0.65f), new Color(1.0f, 0.82f, 0.44f, 1f), 2.25f, 0.42f, 0.85f, 4.8f, lightList);
        }

        private static void BuildCypressAndUrn(
            Transform parent, Vector3 pos, float scale, Mesh cypressMesh, Mesh cylMesh,
            Material stoneMat, Material verdigrisMat, Material goldMat, Material cypressMat)
        {
            var tree = new GameObject("CourtyardCypress").transform;
            tree.SetParent(parent, false);
            tree.localPosition = pos;
            tree.localScale = Vector3.one * scale;

            SpawnPart("UrnPedestal", tree, cylMesh, stoneMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.64f, 0.48f, 0.64f));
            SpawnPart("UrnBand", tree, cylMesh, verdigrisMat, new Vector3(0f, 0.44f, 0f), Quaternion.identity, new Vector3(0.70f, 0.08f, 0.70f));
            SpawnPart("UrnBowl", tree, cylMesh, stoneMat, new Vector3(0f, 0.58f, 0f), Quaternion.identity, new Vector3(0.80f, 0.22f, 0.80f));
            SpawnPart("UrnGoldRim", tree, cylMesh, goldMat, new Vector3(0f, 0.68f, 0f), Quaternion.identity, new Vector3(0.84f, 0.05f, 0.84f));
            SpawnPart("FoliageSpire", tree, cypressMesh, cypressMat, new Vector3(0f, 0.69f, 0f), Quaternion.identity, Vector3.one);
        }

        private static void BuildColonnadeWing(
            Transform parent, float sideSign, float baseZ,
            Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh ringMesh, Mesh archMesh, Mesh orbMesh,
            Material stoneMat, Material ironMat, Material goldMat, Material glowMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var wing = new GameObject(sideSign < 0 ? "ColonnadeWing_Left" : "ColonnadeWing_Right").transform;
            wing.SetParent(parent, false);

            Vector3[] postPositions = new[]
            {
                new Vector3(sideSign * 2.42f, 0f, baseZ),
                new Vector3(sideSign * 4.45f, 0f, baseZ - 0.16f),
                new Vector3(sideSign * 6.50f, 0f, baseZ - 0.58f),
                new Vector3(sideSign * 8.32f, 0f, baseZ - 1.62f),
                new Vector3(sideSign * 9.52f, 0f, baseZ - 3.38f),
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

                // Carved plinth wall + coping stone + top/mid rails
                SpawnPart("LowWall", bay, boxMesh, stoneMat, new Vector3(0f, 0.18f, 0f), Quaternion.identity, new Vector3(span, 0.36f, 0.28f));
                SpawnPart("LowWallCoping", bay, boxMesh, goldMat, new Vector3(0f, 0.38f, 0f), Quaternion.identity, new Vector3(span, 0.06f, 0.32f));
                SpawnPart("TopRail", bay, boxMesh, ironMat, new Vector3(0f, 2.66f, 0f), Quaternion.identity, new Vector3(span, 0.09f, 0.13f));
                SpawnPart("MidRail", bay, boxMesh, goldMat, new Vector3(0f, 1.56f, 0f), Quaternion.identity, new Vector3(span, 0.06f, 0.09f));

                // Vertical wrought-iron spears with gilded spearhead cones
                for (int p = -2; p <= 2; p++)
                {
                    float px = (p / 2.5f) * (span * 0.45f);
                    SpawnPart($"Bar_{p}", bay, cylMesh, ironMat, new Vector3(px, 1.50f, 0f), Quaternion.identity, new Vector3(0.05f, 2.32f, 0.05f));
                    SpawnPart($"SpearTip_{p}", bay, coneMesh, goldMat, new Vector3(px, 2.82f, 0f), Quaternion.identity, new Vector3(0.09f, 0.22f, 0.09f));
                }

                // Centered Gothic arch & dual concentric brass solar rosettes inside each bay
                SpawnPart("BayArch", bay, archMesh, ironMat, new Vector3(0f, 1.58f, 0f), Quaternion.identity, new Vector3(span * 0.28f, 0.54f, 0.15f));
                SpawnPart("BayRosetteOuter", bay, ringMesh, goldMat, new Vector3(0f, 1.98f, 0f), Quaternion.identity, new Vector3(0.36f, 0.36f, 0.65f));
                SpawnPart("BayRosetteInner", bay, ringMesh, ironMat, new Vector3(0f, 1.98f, 0f), Quaternion.identity, new Vector3(0.20f, 0.20f, 0.65f));
            }

            int[] lanternPosts = { 1, 3, 4 };
            foreach (int idx in lanternPosts)
            {
                bool tall = idx == 4;
                BuildLanternPillar(wing, postPositions[idx], tall ? 1.24f : 1.0f, boxMesh, cylMesh, coneMesh, orbMesh,
                    stoneMat, goldMat, ironMat, glowMat, lightList, scaleList);
            }
        }

        private static void BuildLanternPillar(
            Transform parent, Vector3 pos, float heightScale, Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh orbMesh,
            Material stoneMat, Material goldMat, Material ironMat, Material glowMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var p = new GameObject("CourtyardLanternPillar").transform;
            p.SetParent(parent, false);
            p.localPosition = pos;
            p.localScale = new Vector3(1f, heightScale, 1f);

            SpawnPart("BasePlinth", p, boxMesh, stoneMat, new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(0.64f, 0.44f, 0.64f));
            SpawnPart("Pedestal", p, boxMesh, stoneMat, new Vector3(0f, 1.54f, 0f), Quaternion.identity, new Vector3(0.50f, 2.30f, 0.50f));
            SpawnPart("FrontInlay", p, boxMesh, ironMat, new Vector3(0f, 1.54f, -0.26f), Quaternion.identity, new Vector3(0.24f, 1.65f, 0.04f));
            SpawnPart("TrimCap", p, boxMesh, goldMat, new Vector3(0f, 2.74f, 0f), Quaternion.identity, new Vector3(0.62f, 0.14f, 0.62f));
            SpawnPart("LanternNeck", p, cylMesh, ironMat, new Vector3(0f, 2.96f, 0f), Quaternion.identity, new Vector3(0.24f, 0.26f, 0.24f));
            GameObject orb = SpawnPart("LanternOrb", p, orbMesh, glowMat, new Vector3(0f, 3.18f, 0f), Quaternion.identity, new Vector3(0.28f, 0.32f, 0.28f));
            SpawnPart("LanternCrown", p, coneMesh, goldMat, new Vector3(0f, 3.44f, 0f), Quaternion.identity, new Vector3(0.36f, 0.28f, 0.36f));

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
                AddPulseLight(p, new Vector3(0f, 3.22f, 0f), new Color(1.0f, 0.72f, 0.30f, 1f), 1.9f, 0.38f, 1.4f, 6.5f, lightList);
            }
        }

        private static void BuildOrreryTower(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh ringMesh, Mesh thinTrackMesh, Mesh orbMesh,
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

            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * 1.16f;
                SpawnPart($"PylonPier_{side}", tower, boxMesh, verdigrisMat,
                    new Vector3(px, 5.75f, 0f), Quaternion.identity, new Vector3(0.30f, 6.00f, 0.34f));
                SpawnPart($"PylonGoldTrim_{side}", tower, boxMesh, goldMat,
                    new Vector3(px, 5.75f, -0.18f), Quaternion.identity, new Vector3(0.11f, 5.80f, 0.04f));
                SpawnPart($"PylonSpire_{side}", tower, coneMesh, goldMat,
                    new Vector3(px, 8.95f, 0f), Quaternion.identity, new Vector3(0.28f, 0.56f, 0.28f));
            }

            SpawnPart("TowerLowerBridge", tower, boxMesh, goldMat, new Vector3(0f, 5.26f, 0f), Quaternion.identity, new Vector3(2.56f, 0.18f, 0.38f));
            SpawnPart("TowerCrownBeam", tower, boxMesh, verdigrisMat, new Vector3(0f, 8.60f, 0f), Quaternion.identity, new Vector3(2.76f, 0.28f, 0.44f));
            SpawnPart("TowerCrownGoldRail", tower, boxMesh, goldMat, new Vector3(0f, 8.78f, -0.05f), Quaternion.identity, new Vector3(2.88f, 0.10f, 0.38f));
            SpawnPart("TowerApexOrb", tower, orbMesh, goldMat, new Vector3(0f, 9.06f, 0f), Quaternion.identity, new Vector3(0.30f, 0.30f, 0.30f));

            // Vertical Elemental Conduit Spine + 3 Aligned Gems
            SpawnPart("LowerConduitRod", tower, cylMesh, goldMat, new Vector3(0f, 4.40f, 0f), Quaternion.identity, new Vector3(0.06f, 1.50f, 0.06f));
            GameObject gem1 = SpawnPart("ConduitOrb_Magma", tower, orbMesh, magmaMat, new Vector3(0f, 4.78f, 0f), Quaternion.identity, Vector3.one * 0.24f);
            GameObject gem2 = SpawnPart("ConduitOrb_Aqua", tower, orbMesh, aquaMat, new Vector3(0f, 4.35f, 0f), Quaternion.identity, Vector3.one * 0.22f);
            GameObject gem3 = SpawnPart("ConduitOrb_Plasma", tower, orbMesh, plasmaMat, new Vector3(0f, 3.92f, 0f), Quaternion.identity, Vector3.one * 0.20f);
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem1.transform, baseLocalPosition = gem1.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 0f, spinYDegreesPerSecond = 35f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem2.transform, baseLocalPosition = gem2.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 1.6f, spinYDegreesPerSecond = -40f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem3.transform, baseLocalPosition = gem3.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 3.2f, spinYDegreesPerSecond = 45f });

            // Upper Celestial Armillary Astrolabe
            var astrolabeCenter = new Vector3(0f, 6.96f, 0f);
            var astrolabe = new GameObject("CelestialAstrolabe").transform;
            astrolabe.SetParent(tower, false);
            astrolabe.localPosition = astrolabeCenter;

            GameObject solarCore = SpawnPart("SolarCoreOrb", astrolabe, orbMesh, sunMat, Vector3.zero, Quaternion.identity, Vector3.one * 0.70f);
            spinList.Add(new ArenaLivingMotion.SpinElement { target = solarCore.transform, localAxis = Vector3.up, degreesPerSecond = 18f });

            GameObject ringOuter = SpawnPart("AstrolabeRing_Outer", astrolabe, ringMesh, goldMat, Vector3.zero, Quaternion.Euler(22f, 0f, 12f), new Vector3(1.18f, 1.18f, 1.18f));
            GameObject ringMid = SpawnPart("AstrolabeRing_Mid", astrolabe, ringMesh, verdigrisMat, Vector3.zero, Quaternion.Euler(-38f, 25f, -18f), new Vector3(0.94f, 0.94f, 0.94f));
            GameObject ringInner = SpawnPart("AstrolabeRing_Inner", astrolabe, ringMesh, goldMat, Vector3.zero, Quaternion.Euler(52f, -30f, 24f), new Vector3(0.68f, 0.68f, 0.68f));

            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringOuter.transform, localAxis = new Vector3(0.2f, 1f, 0.1f), degreesPerSecond = 14f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringMid.transform, localAxis = new Vector3(-0.35f, 0.8f, 0.45f), degreesPerSecond = -20f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringInner.transform, localAxis = new Vector3(0.55f, -0.7f, 0.35f), degreesPerSecond = 26f });

            GameObject track1 = SpawnPart("CelestialTrack_Major", astrolabe, thinTrackMesh, trackMat, Vector3.zero, Quaternion.Euler(68f, 0f, -16f), new Vector3(2.38f, 2.38f, 1.0f));
            GameObject track2 = SpawnPart("CelestialTrack_Minor", astrolabe, thinTrackMesh, trackMat, Vector3.zero, Quaternion.Euler(-66f, 0f, 18f), new Vector3(1.94f, 1.94f, 1.0f));
            spinList.Add(new ArenaLivingMotion.SpinElement { target = track1.transform, localAxis = Vector3.forward, degreesPerSecond = 8f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = track2.transform, localAxis = Vector3.forward, degreesPerSecond = -10f });

            (string Name, Material Mat, float Radius, float DegPerSec, float InitAngle, float TiltX, float TiltZ, float Size)[] orbs =
            {
                ("OrbitOrb_Aqua", aquaMat, 2.38f, 16f, 18f, 22f, -16f, 0.24f),
                ("OrbitOrb_Magma", magmaMat, 2.38f, 16f, 198f, 22f, -16f, 0.26f),
                ("OrbitOrb_Plasma", plasmaMat, 1.94f, -21f, 85f, -24f, 18f, 0.22f),
                ("OrbitOrb_Holy", sunMat, 1.94f, -21f, 265f, -24f, 18f, 0.22f),
                ("OrbitOrb_Gambit", gambitMat, 1.44f, 25f, 130f, 12f, 10f, 0.18f),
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
            Transform parent, Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh archMesh, Mesh thinTrackMesh,
            Material citadelMat, Material ridgeMat, Material goldMat, Material trackMat, List<ArenaLivingMotion.SpinElement> spinList)
        {
            var vista = new GameObject("DistantCitadelVista").transform;
            vista.SetParent(parent, false);
            vista.localPosition = new Vector3(0f, 0f, 13.5f);

            // Viaduct terrace + matte twilight mountain ridges
            SpawnPart("CitadelBridgeDeck", vista, boxMesh, ridgeMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(28.0f, 0.64f, 3.0f));
            SpawnPart("HorizonRidgeLeft", vista, boxMesh, ridgeMat, new Vector3(-8.8f, 1.42f, 2.5f), Quaternion.Euler(0f, 0f, -14f), new Vector3(9.5f, 2.5f, 1.8f));
            SpawnPart("HorizonRidgeRight", vista, boxMesh, ridgeMat, new Vector3(8.8f, 1.50f, 2.6f), Quaternion.Euler(0f, 0f, 13f), new Vector3(9.6f, 2.6f, 1.8f));

            // Detailed Cathedral Keeps, Gables & Gothic Spire Cones framed inside the portal arch
            SpawnPart("CitadelMainKeep", vista, boxMesh, citadelMat, new Vector3(0.32f, 1.24f, 1.2f), Quaternion.identity, new Vector3(1.12f, 2.10f, 1.05f));
            SpawnPart("CitadelMainSpire", vista, cylMesh, citadelMat, new Vector3(0.32f, 2.35f, 1.2f), Quaternion.identity, new Vector3(0.56f, 1.65f, 0.56f));
            SpawnPart("CitadelMainRoof", vista, coneMesh, citadelMat, new Vector3(0.32f, 3.55f, 1.2f), Quaternion.identity, new Vector3(0.68f, 1.05f, 0.68f));
            SpawnPart("CitadelMainFinial", vista, cylMesh, goldMat, new Vector3(0.32f, 4.18f, 1.2f), Quaternion.identity, new Vector3(0.06f, 0.35f, 0.06f));

            SpawnPart("CitadelLeftTower", vista, cylMesh, citadelMat, new Vector3(-0.78f, 1.52f, 0.8f), Quaternion.identity, new Vector3(0.42f, 2.30f, 0.42f));
            SpawnPart("CitadelLeftRoof", vista, coneMesh, citadelMat, new Vector3(-0.78f, 2.95f, 0.8f), Quaternion.identity, new Vector3(0.54f, 0.78f, 0.54f));

            SpawnPart("CitadelRightTower", vista, boxMesh, citadelMat, new Vector3(1.26f, 1.38f, 0.4f), Quaternion.identity, new Vector3(0.62f, 2.20f, 0.62f));
            SpawnPart("CitadelRightRoof", vista, coneMesh, citadelMat, new Vector3(1.26f, 2.75f, 0.4f), Quaternion.identity, new Vector3(0.76f, 0.70f, 0.76f));

            SpawnPart("CitadelPortalArch", vista, archMesh, citadelMat, new Vector3(-0.18f, 0.56f, -0.4f), Quaternion.identity, new Vector3(0.56f, 0.56f, 0.56f));

            GameObject distantHalo = SpawnPart("CitadelAstralHalo", vista, thinTrackMesh, trackMat,
                new Vector3(0.18f, 2.55f, 0.3f), Quaternion.Euler(55f, 12f, 24f), new Vector3(1.28f, 1.28f, 1.0f));
            spinList.Add(new ArenaLivingMotion.SpinElement { target = distantHalo.transform, localAxis = new Vector3(0.3f, 1f, 0.2f), degreesPerSecond = 12f });
        }

        private static void BuildCourtyardBrazier(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh orbMesh,
            Material stoneMat, Material ironMat, Material goldMat, Material glowMat, Material sparkMat,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var b = new GameObject("CourtyardBrazier").transform;
            b.SetParent(parent, false);
            b.localPosition = pos;

            SpawnPart("Plinth", b, boxMesh, stoneMat, new Vector3(0f, 0.32f, 0f), Quaternion.identity, new Vector3(0.58f, 0.64f, 0.58f));
            SpawnPart("PlinthCollar", b, boxMesh, goldMat, new Vector3(0f, 0.66f, 0f), Quaternion.identity, new Vector3(0.64f, 0.08f, 0.64f));
            SpawnPart("Stem", b, cylMesh, ironMat, new Vector3(0f, 0.82f, 0f), Quaternion.identity, new Vector3(0.36f, 0.28f, 0.36f));
            SpawnPart("Bowl", b, cylMesh, goldMat, new Vector3(0f, 1.00f, 0f), Quaternion.identity, new Vector3(0.66f, 0.16f, 0.66f));
            GameObject flameCore = SpawnPart("FlameCore", b, orbMesh, glowMat, new Vector3(0f, 1.16f, 0f), Quaternion.identity, new Vector3(0.32f, 0.44f, 0.32f));

            scaleList.Add(new ArenaLivingMotion.PulseScaleElement
            {
                target = flameCore.transform,
                baseScale = flameCore.transform.localScale,
                pulseAxisGain = new Vector3(0.08f, 0.16f, 0.08f),
                frequencyHz = 2.6f,
                phaseOffset = pos.x * 0.9f
            });
            AddPulseLight(b, new Vector3(0f, 1.36f, 0f), new Color(1.0f, 0.66f, 0.28f, 1f), 1.6f, 0.35f, 2.1f, 5.2f, lightList);
            BuildCourtyardParticleSystem("BrazierSparks", b, new Vector3(0f, 1.20f, 0f), new Vector3(0.26f, 0.20f, 0.26f),
                sparkMat, new Color(1.0f, 0.76f, 0.34f, 0.92f), rate: 10f, sizeMin: 0.03f, sizeMax: 0.065f, upSpeed: 0.42f);
        }

        private static void BuildArchBanner(Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Material clothMat, Material goldMat)
        {
            var g = new GameObject("CourtyardBanner").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            SpawnPart("BannerRod", g, cylMesh, goldMat, new Vector3(0f, 0.68f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.06f, 0.58f, 0.06f));
            SpawnPart("BannerCloth", g, boxMesh, clothMat, Vector3.zero, Quaternion.identity, new Vector3(0.44f, 1.32f, 0.04f));
            SpawnPart("BannerGoldTrim", g, boxMesh, goldMat, new Vector3(0f, -0.62f, -0.01f), Quaternion.identity, new Vector3(0.46f, 0.11f, 0.05f));
            SpawnPart("BannerTopTrim", g, boxMesh, goldMat, new Vector3(0f, 0.58f, -0.01f), Quaternion.identity, new Vector3(0.46f, 0.08f, 0.05f));
        }

        // -----------------------------------------------------------------------------------------
        //  HIGH-DEFINITION 1024px TEXTURE & TANGENT NORMAL MAP GENERATORS
        // -----------------------------------------------------------------------------------------

        private static void BuildAshlarMarbleTextures(out Texture2D albedo, out Texture2D normal)
        {
            string albedoPath = $"{TexturesFolder}/Tex_Menu_AshlarMarble_HD.png";
            string normalPath = $"{TexturesFolder}/Tex_Menu_AshlarMarble_Normal_HD.png";

            SaveTexturePair(albedoPath, normalPath, null, 1024, 1024, 2.6f, TextureWrapMode.Repeat,
                (float u, float v, out Color32 col, out float h, out Color32 emit) =>
                {
                    emit = default;
                    const float rows = 6f;
                    const float cols = 4f;
                    float gy = v * rows;
                    int rowIdx = Mathf.FloorToInt(gy);
                    float fy = gy - rowIdx;
                    float rowOffset = (rowIdx % 2 == 1) ? 0.5f : 0.0f;
                    float gx = (u * cols + rowOffset);
                    int colIdx = Mathf.FloorToInt(gx);
                    float fx = gx - colIdx;

                    // Running-bond chamfered mortar joint + beveled edges
                    float edgeDist = Mathf.Min(Mathf.Min(fx, 1f - fx) * (1f / cols), Mathf.Min(fy, 1f - fy) * (1f / rows)) * 12f;
                    float chamfer = Mathf.Clamp01((edgeDist - 0.08f) / 0.14f);
                    float mortarMask = Mathf.Clamp01(edgeDist / 0.08f);

                    float seed = Hash21(colIdx + rowIdx * 17f, rowIdx * 31f);
                    float warp = FbmTiled(u * 4f + seed * 3.1f, v * 4f - seed * 2.3f, 4);
                    float vein = Mathf.Sin((u * 8f + v * 6f + warp * 5.2f) * Mathf.PI);
                    float veinDark = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(vein)), 5f);
                    float fineGrain = FbmTiled(u * 18f, v * 18f, 2);

                    float blockTone = 0.80f + (seed - 0.5f) * 0.14f + (fineGrain - 0.5f) * 0.08f;
                    float r = blockTone * (1.0f - veinDark * 0.24f);
                    float g = blockTone * 0.96f * (1.0f - veinDark * 0.22f);
                    float b = blockTone * 0.90f * (1.0f - veinDark * 0.15f);

                    // Subtle gold mineral fleck in fine marble
                    float fleck = Hash21(Mathf.FloorToInt(u * 160f), Mathf.FloorToInt(v * 160f));
                    if (fleck > 0.992f && mortarMask > 0.8f)
                    {
                        r = Mathf.Lerp(r, 0.98f, 0.55f);
                        g = Mathf.Lerp(g, 0.82f, 0.55f);
                        b = Mathf.Lerp(b, 0.44f, 0.55f);
                    }

                    // Darken recessed mortar
                    float mortarFade = 0.34f + 0.66f * mortarMask;
                    col = ToColor32(r * mortarFade, g * mortarFade, b * mortarFade, 1f);
                    h = chamfer * 0.72f + fineGrain * 0.16f + (1f - veinDark) * 0.08f;
                },
                out albedo, out normal, out _);
        }

        private static void BuildVerdigrisBronzeTextures(out Texture2D albedo, out Texture2D normal)
        {
            string albedoPath = $"{TexturesFolder}/Tex_Menu_VerdigrisBronze_HD.png";
            string normalPath = $"{TexturesFolder}/Tex_Menu_VerdigrisBronze_Normal_HD.png";

            SaveTexturePair(albedoPath, normalPath, null, 1024, 1024, 2.8f, TextureWrapMode.Repeat,
                (float u, float v, out Color32 col, out float h, out Color32 emit) =>
                {
                    emit = default;
                    // Vertical fluted architectural bronze panels with patina & brass rivets
                    float flute = 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 16f);
                    float panelSeamV = Mathf.Abs(Frac(v * 3f) - 0.5f) * 2f; // 0 at center, 1 at seam
                    float horizBand = Mathf.Clamp01((0.97f - panelSeamV) * 28f);

                    float patinaNoise = FbmTiled(u * 6f, v * 6f, 4);
                    float microNoise = FbmTiled(u * 22f, v * 22f, 2);

                    // Brass rivets near horizontal seams
                    float rivetRingU = Mathf.Abs(Frac(u * 16f) - 0.5f) / 16f;
                    float rivetRingV = Mathf.Abs(Frac(v * 3f) - 0.90f) / 3f;
                    float rivetRingV2 = Mathf.Abs(Frac(v * 3f) - 0.10f) / 3f;
                    float rivetD = Mathf.Min(
                        Mathf.Sqrt(rivetRingU * rivetRingU + rivetRingV * rivetRingV),
                        Mathf.Sqrt(rivetRingU * rivetRingU + rivetRingV2 * rivetRingV2));
                    float rivetBump = Mathf.Clamp01(1f - rivetD * 140f);

                    float baseR = Mathf.Lerp(0.14f, 0.24f, flute) + patinaNoise * 0.09f + microNoise * 0.04f;
                    float baseG = Mathf.Lerp(0.34f, 0.48f, flute) + patinaNoise * 0.14f + microNoise * 0.04f;
                    float baseB = Mathf.Lerp(0.30f, 0.42f, flute) + patinaNoise * 0.12f + microNoise * 0.04f;

                    float trimMix = Mathf.Max(rivetBump, Mathf.Clamp01(1f - horizBand));
                    float r = Mathf.Lerp(baseR, 0.72f, trimMix * 0.75f);
                    float g = Mathf.Lerp(baseG, 0.58f, trimMix * 0.75f);
                    float b = Mathf.Lerp(baseB, 0.28f, trimMix * 0.75f);

                    col = ToColor32(r * (0.45f + 0.55f * horizBand), g * (0.45f + 0.55f * horizBand), b * (0.45f + 0.55f * horizBand), 1f);
                    h = flute * 0.45f * horizBand + microNoise * 0.18f + rivetBump * 0.35f;
                },
                out albedo, out normal, out _);
        }

        private static void BuildPlazaMosaicTextures(out Texture2D albedo, out Texture2D normal, out Texture2D emitTex)
        {
            string albedoPath = $"{TexturesFolder}/Tex_Menu_PlazaMosaic_HD.png";
            string normalPath = $"{TexturesFolder}/Tex_Menu_PlazaMosaic_Normal_HD.png";
            string emitPath = $"{TexturesFolder}/Tex_Menu_PlazaMosaic_Emit_HD.png";

            SaveTexturePair(albedoPath, normalPath, emitPath, 1024, 1024, 2.4f, TextureWrapMode.Clamp,
                (float u, float v, out Color32 col, out float h, out Color32 emit) =>
                {
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    float marbleNoise = FbmTiled(u * 10f, v * 10f, 3);
                    float fineNoise = FbmTiled(u * 26f, v * 26f, 2);

                    // Concentric stone slab bands: twilight slate outer, warm ivory middle, midnight lapis core
                    float br, bg, bb;
                    if (r > 0.72f)
                    {
                        br = 0.26f + marbleNoise * 0.08f;
                        bg = 0.26f + marbleNoise * 0.08f;
                        bb = 0.32f + marbleNoise * 0.09f;
                    }
                    else if (r > 0.42f)
                    {
                        br = 0.38f + marbleNoise * 0.12f;
                        bg = 0.36f + marbleNoise * 0.11f;
                        bb = 0.38f + marbleNoise * 0.10f;
                    }
                    else
                    {
                        br = 0.17f + marbleNoise * 0.07f;
                        bg = 0.22f + marbleNoise * 0.08f;
                        bb = 0.34f + marbleNoise * 0.10f;
                    }

                    // Concentric brass astrolabe rings & degree ticks
                    float brass = 0f;
                    float[] radii = { 0.94f, 0.90f, 0.72f, 0.68f, 0.42f, 0.22f, 0.12f };
                    for (int i = 0; i < radii.Length; i++)
                    {
                        float d = Mathf.Abs(r - radii[i]);
                        brass = Mathf.Max(brass, Mathf.Clamp01(1f - d / 0.009f));
                    }

                    // 24 astrolabe tick marks between r = 0.72 and 0.90
                    if (r > 0.73f && r < 0.89f)
                    {
                        float tickPhase = Mathf.Abs(Frac(((ang / Mathf.PI + 1f) * 12f)) - 0.5f) * 2f;
                        if (tickPhase < 0.06f) brass = Mathf.Max(brass, 0.88f);
                    }

                    // 8-pointed duelist star inside r = 0.66
                    if (r > 0.08f && r < 0.66f)
                    {
                        float diagA = Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) * 0.707f;
                        float ortho = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
                        float rayMask = Mathf.Clamp01(1f - Mathf.Min(diagA, ortho) / 0.011f);
                        brass = Mathf.Max(brass, rayMask);
                    }

                    // Stone slab radial joints
                    float jointA = Mathf.Abs(Frac(((ang / Mathf.PI + 1f) * 6f)) - 0.5f);
                    float jointGroove = (r > 0.22f && r < 0.94f && jointA < 0.012f && brass < 0.2f) ? 1f : 0f;

                    float outR = Mathf.Lerp(br, 0.86f, brass) * (1f - jointGroove * 0.52f);
                    float outG = Mathf.Lerp(bg, 0.70f, brass) * (1f - jointGroove * 0.52f);
                    float outB = Mathf.Lerp(bb, 0.34f, brass) * (1f - jointGroove * 0.52f);

                    col = ToColor32(outR, outG, outB, 1f);
                    h = 0.52f + fineNoise * 0.14f + brass * 0.28f - jointGroove * 0.32f;
                    float eVal = brass * (r < 0.68f ? 0.55f : 0.25f);
                    emit = ToColor32(eVal, eVal * 0.86f, eVal * 0.42f, 1f);
                },
                out albedo, out normal, out emitTex);
        }

        private static void BuildAaohCrestTextures(out Texture2D albedo, out Texture2D normal, out Texture2D emitTex)
        {
            string albedoPath = $"{TexturesFolder}/Tex_Menu_AAOHCrest_HD.png";
            string normalPath = $"{TexturesFolder}/Tex_Menu_AAOHCrest_Normal_HD.png";
            string emitPath = $"{TexturesFolder}/Tex_Menu_AAOHCrest_Emit_HD.png";

            SaveTexturePair(albedoPath, normalPath, emitPath, 1024, 512, 3.0f, TextureWrapMode.Clamp,
                (float u, float v, out Color32 col, out float h, out Color32 emit) =>
                {
                    // Remap u in [0..1], v in [0..1] into centered plaque space x in [-1..1], y in [-0.5..0.5]
                    float x = (u - 0.5f) * 2f;
                    float y = v - 0.5f;

                    float fine = FbmTiled(u * 14f, v * 7f, 2);
                    // Oval shield medallion distance
                    float oval = Mathf.Sqrt((x / 0.94f) * (x / 0.94f) + (y / 0.45f) * (y / 0.45f));
                    float outerRim = Mathf.Clamp01(1f - Mathf.Abs(oval - 0.92f) / 0.048f);
                    float innerFiligree = Mathf.Clamp01(1f - Mathf.Abs(oval - 0.81f) / 0.016f);

                    // Top & bottom heraldic diamond studs
                    float diamondTop = Mathf.Max(0f, 1f - (Mathf.Abs(x) + Mathf.Abs(y - 0.38f)) * 18f);
                    float diamondBot = Mathf.Max(0f, 1f - (Mathf.Abs(x) + Mathf.Abs(y + 0.38f)) * 18f);

                    // Crisp serif SDF glyph distance for "A A O H"
                    float letterMask = SampleAaohLettersSdf(x, y);

                    float goldRelief = Mathf.Clamp01(Mathf.Max(Mathf.Max(outerRim, innerFiligree * 0.85f), Mathf.Max(letterMask, Mathf.Max(diamondTop, diamondBot))));

                    // Obsidian verdigris core plate
                    float plateR = 0.08f + fine * 0.04f;
                    float plateG = 0.14f + fine * 0.05f;
                    float plateB = 0.16f + fine * 0.05f;

                    // Rich sunlit antique gold for carved bezel & letters
                    float goldShade = 0.82f + 0.22f * v + 0.06f * fine;
                    float gr = 0.96f * goldShade;
                    float gg = 0.78f * goldShade;
                    float gb = 0.34f * goldShade;

                    float r = Mathf.Lerp(plateR, gr, goldRelief);
                    float g = Mathf.Lerp(plateG, gg, goldRelief);
                    float b = Mathf.Lerp(plateB, gb, goldRelief);

                    col = ToColor32(r, g, b, 1f);
                    h = 0.25f + fine * 0.06f + outerRim * 0.45f + innerFiligree * 0.22f + letterMask * 0.55f + (diamondTop + diamondBot) * 0.3f;

                    float glow = Mathf.Clamp01(letterMask * 0.92f + (diamondTop + diamondBot) * 0.65f + outerRim * 0.28f);
                    emit = ToColor32(glow, glow * 0.84f, glow * 0.42f, 1f);
                },
                out albedo, out normal, out emitTex);
        }

        private static void BuildCitadelFacadeTextures(out Texture2D albedo, out Texture2D normal, out Texture2D emitTex)
        {
            string albedoPath = $"{TexturesFolder}/Tex_Menu_CitadelVista_HD.png";
            string normalPath = $"{TexturesFolder}/Tex_Menu_CitadelVista_Normal_HD.png";
            string emitPath = $"{TexturesFolder}/Tex_Menu_CitadelVista_Emit_HD.png";

            SaveTexturePair(albedoPath, normalPath, emitPath, 1024, 512, 2.0f, TextureWrapMode.Repeat,
                (float u, float v, out Color32 col, out float h, out Color32 emit) =>
                {
                    float stone = FbmTiled(u * 12f, v * 8f, 3);
                    float buttress = 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 8f);

                    // Arched glowing sanctuary windows across rows
                    float wu = Frac(u * 4f) - 0.5f;
                    float wv = Frac(v * 3f) - 0.42f;
                    bool inUpperRows = v > 0.22f && v < 0.82f;
                    float archDist = (wv > 0f)
                        ? Mathf.Sqrt(wu * wu * 2.2f + wv * wv * 1.4f)
                        : Mathf.Max(Mathf.Abs(wu) * 1.48f, -wv * 1.2f);
                    float windowMask = inUpperRows ? Mathf.Clamp01((0.18f - archDist) * 28f) : 0f;
                    float mullion = (Mathf.Abs(wu) < 0.015f || Mathf.Abs(wv) < 0.018f) ? 1f : 0f;
                    float litGlass = windowMask * (1f - mullion * 0.78f);

                    float baseR = 0.34f + stone * 0.10f + buttress * 0.06f;
                    float baseG = 0.28f + stone * 0.09f + buttress * 0.05f;
                    float baseB = 0.42f + stone * 0.11f + buttress * 0.08f;

                    float r = Mathf.Lerp(baseR, 1.0f, litGlass);
                    float g = Mathf.Lerp(baseG, 0.78f, litGlass);
                    float b = Mathf.Lerp(baseB, 0.40f, litGlass);

                    col = ToColor32(r, g, b, 1f);
                    h = 0.45f + buttress * 0.28f + stone * 0.14f - windowMask * 0.32f;
                    emit = ToColor32(litGlass * 0.95f, litGlass * 0.74f, litGlass * 0.34f, 1f);
                },
                out albedo, out normal, out emitTex);
        }

        private static float SampleAaohLettersSdf(float x, float y)
        {
            const float halfH = 0.22f;
            float stroke = 0.040f;
            float minD = 10f;

            // Letter 1: 'A' centered around x = -0.51
            minD = Mathf.Min(minD, SampleLetterA(x + 0.51f, y, halfH, stroke));
            // Letter 2: 'A' centered around x = -0.17
            minD = Mathf.Min(minD, SampleLetterA(x + 0.17f, y, halfH, stroke));
            // Letter 3: 'O' centered around x = +0.18
            minD = Mathf.Min(minD, SampleLetterO(x - 0.18f, y, halfH, stroke));
            // Letter 4: 'H' centered around x = +0.52
            minD = Mathf.Min(minD, SampleLetterH(x - 0.52f, y, halfH, stroke));

            return Mathf.Clamp01((stroke - minD) * 75f);
        }

        private static float SampleLetterA(float lx, float ly, float halfH, float stroke)
        {
            float d = DistToSegment(lx, ly, -0.105f, -halfH, 0f, halfH);
            d = Mathf.Min(d, DistToSegment(lx, ly, 0.105f, -halfH, 0f, halfH));
            d = Mathf.Min(d, DistToSegment(lx, ly, -0.068f, -0.04f, 0.068f, -0.04f));
            // Subtle bottom serifs
            d = Mathf.Min(d, DistToSegment(lx, ly, -0.135f, -halfH, -0.075f, -halfH) + stroke * 0.28f);
            d = Mathf.Min(d, DistToSegment(lx, ly, 0.075f, -halfH, 0.135f, -halfH) + stroke * 0.28f);
            return d;
        }

        private static float SampleLetterO(float lx, float ly, float halfH, float stroke)
        {
            // Elliptical serif O ring
            float rx = 0.115f;
            float ry = halfH;
            float q = Mathf.Sqrt((lx / rx) * (lx / rx) + (ly / ry) * (ly / ry));
            float approxDist = Mathf.Abs(q - 1f) * Mathf.Min(rx, ry);
            return approxDist;
        }

        private static float SampleLetterH(float lx, float ly, float halfH, float stroke)
        {
            float d = DistToSegment(lx, ly, -0.105f, -halfH, -0.105f, halfH);
            d = Mathf.Min(d, DistToSegment(lx, ly, 0.105f, -halfH, 0.105f, halfH));
            d = Mathf.Min(d, DistToSegment(lx, ly, -0.105f, 0.01f, 0.105f, 0.01f));
            // Top & bottom serifs
            d = Mathf.Min(d, DistToSegment(lx, ly, -0.135f, halfH, -0.075f, halfH) + stroke * 0.28f);
            d = Mathf.Min(d, DistToSegment(lx, ly, 0.075f, halfH, 0.135f, halfH) + stroke * 0.28f);
            d = Mathf.Min(d, DistToSegment(lx, ly, -0.135f, -halfH, -0.075f, -halfH) + stroke * 0.28f);
            d = Mathf.Min(d, DistToSegment(lx, ly, 0.075f, -halfH, 0.135f, -halfH) + stroke * 0.28f);
            return d;
        }

        private static float DistToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax;
            float pay = py - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float denom = bax * bax + bay * bay;
            float h = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void SaveTexturePair(
            string albedoPath, string normalPath, string emitPath,
            int w, int h, float normalStrength, TextureWrapMode wrapMode,
            PixelSampler sampler,
            out Texture2D albedoOut, out Texture2D normalOut, out Texture2D emitOut)
        {
            int count = w * h;
            var albedos = new Color32[count];
            var heights = new float[count];
            var emits = emitPath != null ? new Color32[count] : null;

            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    sampler(u, v, out Color32 col, out float height, out Color32 em);
                    int idx = y * w + x;
                    albedos[idx] = col;
                    heights[idx] = height;
                    if (emits != null) emits[idx] = em;
                }
            }

            WriteTexturePng(albedoPath, w, h, albedos, TextureImporterType.Default, wrapMode, out albedoOut);

            if (normalPath != null)
            {
                var normals = new Color32[count];
                for (int y = 0; y < h; y++)
                {
                    int ym = (y - 1 + h) % h;
                    int yp = (y + 1) % h;
                    for (int x = 0; x < w; x++)
                    {
                        int xm = (x - 1 + w) % w;
                        int xp = (x + 1) % w;

                        float tl = heights[yp * w + xm];
                        float t = heights[yp * w + x];
                        float tr = heights[yp * w + xp];
                        float l = heights[y * w + xm];
                        float r = heights[y * w + xp];
                        float bl = heights[ym * w + xm];
                        float b = heights[ym * w + x];
                        float br = heights[ym * w + xp];

                        float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                        float dY = (tl + 2f * t + tr) - (bl + 2f * b + br);

                        float nx = -dX * normalStrength;
                        float ny = -dY * normalStrength;
                        float nz = 1.0f;
                        float invLen = 1.0f / Mathf.Sqrt(nx * nx + ny * ny + nz * nz);

                        normals[y * w + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt((nx * invLen * 0.5f + 0.5f) * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt((ny * invLen * 0.5f + 0.5f) * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt((nz * invLen * 0.5f + 0.5f) * 255f), 0, 255),
                            255);
                    }
                }
                WriteTexturePng(normalPath, w, h, normals, TextureImporterType.NormalMap, wrapMode, out normalOut);
            }
            else
            {
                normalOut = null;
            }

            if (emitPath != null)
            {
                WriteTexturePng(emitPath, w, h, emits, TextureImporterType.Default, wrapMode, out emitOut);
            }
            else
            {
                emitOut = null;
            }
        }

        private static void WriteTexturePng(
            string assetPath, int w, int h, Color32[] pixels, TextureImporterType importerType,
            TextureWrapMode wrapMode, out Texture2D texAsset)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, linear: importerType == TextureImporterType.NormalMap);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = importerType;
                imp.sRGBTexture = importerType != TextureImporterType.NormalMap;
                imp.mipmapEnabled = true;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 4;
                imp.wrapMode = wrapMode;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }

            texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static float FbmTiled(float x, float y, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x * freq, y * freq) * amp;
                norm += amp;
                freq *= 2.02f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float a = Hash21(ix, iy);
            float b = Hash21(ix + 1, iy);
            float c = Hash21(ix, iy + 1);
            float d = Hash21(ix + 1, iy + 1);

            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static float Hash21(float x, float y)
        {
            float n = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453123f;
            return n - Mathf.Floor(n);
        }

        private static float Frac(float v) => v - Mathf.Floor(v);

        private static Color32 ToColor32(float r, float g, float b, float a)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
        }

        // -----------------------------------------------------------------------------------------
        //  SCENE HELPERS & HIGH-TESSELLATION PROCEDURAL MESHES
        // -----------------------------------------------------------------------------------------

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
            mesh.RecalculateTangents();
            string path = $"{MeshesFolder}/{assetName}";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetTangents(mesh.tangents);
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

        private static Mesh BuildFrontDiscMesh(int segs)
        {
            var m = new Mesh { name = "MenuOvalCrest" };
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts.Add(new Vector3(c * 0.5f, s * 0.5f, 0f));
                uvs.Add(new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f));
            }
            for (int i = 1; i <= segs; i++)
            {
                // Front-facing -Z clockwise in Unity left-handed coords
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
            }
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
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
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                int t0 = verts.Count; verts.Add(new Vector3(c0 * 0.5f, 0.5f, s0 * 0.5f)); uvs.Add(new Vector2(0.5f + c0 * 0.5f, 0.5f + s0 * 0.5f));
                int t1 = verts.Count; verts.Add(new Vector3(c1 * 0.5f, 0.5f, s1 * 0.5f)); uvs.Add(new Vector2(0.5f + c1 * 0.5f, 0.5f + s1 * 0.5f));
                tris.Add(topC); tris.Add(t1); tris.Add(t0);
                int b0 = verts.Count; verts.Add(new Vector3(c0 * 0.5f, -0.5f, s0 * 0.5f)); uvs.Add(new Vector2(0.5f + c0 * 0.5f, 0.5f + s0 * 0.5f));
                int b1 = verts.Count; verts.Add(new Vector3(c1 * 0.5f, -0.5f, s1 * 0.5f)); uvs.Add(new Vector2(0.5f + c1 * 0.5f, 0.5f + s1 * 0.5f));
                tris.Add(botC); tris.Add(b0); tris.Add(b1);
            }
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildConeMesh(int sides)
        {
            var m = new Mesh { name = "MenuCone" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 apex = new Vector3(0f, 0.5f, 0f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                int k = verts.Count;
                verts.Add(new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f));
                verts.Add(new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f));
                verts.Add(apex);
                uvs.Add(new Vector2(i / (float)sides, 0f));
                uvs.Add(new Vector2((i + 1) / (float)sides, 0f));
                uvs.Add(new Vector2((i + 0.5f) / sides, 1f));
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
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

            void AddStrip(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, float u0, float u1)
            {
                int k = verts.Count;
                verts.Add(a0); verts.Add(a1); verts.Add(b0); verts.Add(b1);
                uvs.Add(new Vector2(u0, 0f)); uvs.Add(new Vector2(u1, 0f));
                uvs.Add(new Vector2(u0, 0.35f)); uvs.Add(new Vector2(u1, 0.35f));
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
                tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
            }

            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs;
                float t1 = (i + 1) / (float)segs;
                float th0 = t0 * Mathf.PI;
                float th1 = t1 * Mathf.PI;
                float u0 = t0 * 4f;
                float u1 = t1 * 4f;

                Vector3 iF0 = new Vector3(-Mathf.Cos(th0) * innerR, Mathf.Sin(th0) * innerR, -hz);
                Vector3 iF1 = new Vector3(-Mathf.Cos(th1) * innerR, Mathf.Sin(th1) * innerR, -hz);
                Vector3 oF0 = new Vector3(-Mathf.Cos(th0) * outerR, Mathf.Sin(th0) * outerR, -hz);
                Vector3 oF1 = new Vector3(-Mathf.Cos(th1) * outerR, Mathf.Sin(th1) * outerR, -hz);

                Vector3 iB0 = new Vector3(iF0.x, iF0.y, hz);
                Vector3 iB1 = new Vector3(iF1.x, iF1.y, hz);
                Vector3 oB0 = new Vector3(oF0.x, oF0.y, hz);
                Vector3 oB1 = new Vector3(oF1.x, oF1.y, hz);

                AddStrip(iF0, iF1, oF0, oF1, u0, u1);
                AddStrip(oB0, oB1, iB0, iB1, u0, u1);
                AddStrip(oF0, oF1, oB0, oB1, u0, u1);
                AddStrip(iB0, iB1, iF0, iF1, u0, u1);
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
            int sides = 12;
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
            if (!AssetDatabase.IsValidFolder(TexturesFolder)) AssetDatabase.CreateFolder(MainMenuRoot, "Textures");
        }
    }
}
