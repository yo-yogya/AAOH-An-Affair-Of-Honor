using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds the high-definition 3D retro-fantasy Celestial Orrery Portal Courtyard prefab
    /// (Assets/_AAOH/Prefabs/MainMenu/Prefab_MainMenu_Courtyard.prefab) using bespoke 1024px-2048px
    /// PBR textures, tangent-space normal maps, alpha-cutout wrought ironwork &amp; sculpted AAOH heraldry,
    /// panoramic twilight cloudscapes, and zero-collider mobile 60 FPS optimization.
    /// </summary>
    public static class AAOHMainMenuEnvironmentBuilder
    {
        public const string MainMenuRoot = "Assets/_AAOH/Prefabs/MainMenu";
        public const string MeshesFolder = MainMenuRoot + "/Meshes";
        public const string MaterialsFolder = MainMenuRoot + "/Materials";
        public const string TexturesFolder = MainMenuRoot + "/Textures";
        public const string PrefabPath = SolsticeCourtBuilder.PathName;
        private const string LegacyPrefabPath = MainMenuRoot + "/Prefab_MainMenu_Courtyard.prefab";

        [MenuItem("AAOH/UI/Build Main Menu 3D Environment Prefab", priority = 31)]
        public static GameObject EnsureMainMenuEnvironmentPrefab() => SolsticeCourtBuilder.Build();

        // Retain the original source recipe for the shared menu textures and legacy asset.
        public static GameObject BuildLegacyCourtyard()
        {
            EnsureFolders();
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim = AAOHRoyalArenaEffectsFactory.EnsureSharedMaterials();

            // 1. Load & configure bespoke High-Definition PBR Texture Maps (1024px-2048px + Tangent Normals + Cutouts)
            Texture2D marbleTex = ConfigureAndLoadTex("Tex_Menu_AshlarMarble_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);
            Texture2D marbleNormal = ConfigureAndLoadTex("Tex_Menu_AshlarMarble_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);

            Texture2D bronzeTex = ConfigureAndLoadTex("Tex_Menu_VerdigrisBronze_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);
            Texture2D bronzeNormal = ConfigureAndLoadTex("Tex_Menu_VerdigrisBronze_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);

            Texture2D goldTex = ConfigureAndLoadTex("Tex_Menu_HammeredGold_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);
            Texture2D goldNormal = ConfigureAndLoadTex("Tex_Menu_HammeredGold_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);

            Texture2D mosaicTex = ConfigureAndLoadTex("Tex_Menu_PlazaMosaic_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);
            Texture2D mosaicNormal = ConfigureAndLoadTex("Tex_Menu_PlazaMosaic_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);
            Texture2D mosaicEmit = ConfigureAndLoadTex("Tex_Menu_PlazaMosaic_Emit_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);

            Texture2D crestTex = ConfigureAndLoadTex("Tex_Menu_AAOHCrest_HD.png", isNormal: false, hasAlphaCutout: true, wrap: TextureWrapMode.Clamp);
            Texture2D crestNormal = ConfigureAndLoadTex("Tex_Menu_AAOHCrest_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);
            Texture2D crestEmit = ConfigureAndLoadTex("Tex_Menu_AAOHCrest_Emit_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);

            Texture2D filigreeTex = ConfigureAndLoadTex("Tex_Menu_FiligreeBay_HD.png", isNormal: false, hasAlphaCutout: true, wrap: TextureWrapMode.Clamp);
            Texture2D filigreeNormal = ConfigureAndLoadTex("Tex_Menu_FiligreeBay_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);

            Texture2D bannerTex = ConfigureAndLoadTex("Tex_Menu_SanctuaryBanner_HD.png", isNormal: false, hasAlphaCutout: true, wrap: TextureWrapMode.Clamp);
            Texture2D bannerNormal = ConfigureAndLoadTex("Tex_Menu_SanctuaryBanner_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);

            Texture2D cypressTex = ConfigureAndLoadTex("Tex_Menu_CypressFoliage_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);
            Texture2D cypressNormal = ConfigureAndLoadTex("Tex_Menu_CypressFoliage_Normal_HD.png", isNormal: true, hasAlphaCutout: false, wrap: TextureWrapMode.Repeat);

            Texture2D skyPanTex = ConfigureAndLoadTex("Tex_Menu_TwilightSky_HD.png", isNormal: false, hasAlphaCutout: false, wrap: TextureWrapMode.Clamp);

            // 2. Harmonized Textured PBR Materials (every architectural surface uses HD albedo + tangent normal map)
            Material verdigrisIron = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_VerdigrisBronze.mat", bronzeTex, null,
                new Color(0.88f, 0.94f, 0.92f, 1f), new Color(0.03f, 0.10f, 0.09f, 1f), 0.10f,
                0.06f, 0.76f, 0.78f, new Color(0.55f, 0.88f, 0.78f, 1f), 0.30f);
            ConfigureSurfaceExtras(verdigrisIron, bronzeNormal, bumpScale: 1.45f, tiling: new Vector2(2f, 3f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material hammeredGold = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_HammeredGold_HD.mat", goldTex, null,
                new Color(0.95f, 0.89f, 0.78f, 1f), new Color(0.24f, 0.16f, 0.05f, 1f), 0.12f,
                0.04f, 0.82f, 0.86f, new Color(1.0f, 0.88f, 0.56f, 1f), 0.36f);
            ConfigureSurfaceExtras(hammeredGold, goldNormal, bumpScale: 1.45f, tiling: new Vector2(2f, 1f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material bronzeDarkCap = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_DarkBronzePatina_HD.mat", bronzeTex, null,
                new Color(0.42f, 0.48f, 0.48f, 1f), Color.black, 0f,
                0.05f, 0.68f, 0.68f, new Color(0.75f, 0.78f, 0.64f, 1f), 0.24f);
            ConfigureSurfaceExtras(bronzeDarkCap, bronzeNormal, bumpScale: 1.35f, tiling: new Vector2(1.5f, 1.5f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material courtyardPaving = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CourtyardStone.mat", marbleTex, null,
                new Color(0.52f, 0.50f, 0.56f, 1f), new Color(0.05f, 0.05f, 0.07f, 1f), 0.06f,
                0.06f, 0.72f, 0.42f, new Color(0.95f, 0.72f, 0.50f, 1f), 0.22f);
            ConfigureSurfaceExtras(courtyardPaving, marbleNormal, bumpScale: 1.45f, tiling: new Vector2(9f, 6.5f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material archMarble = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_ArchMarble_HD.mat", marbleTex, null,
                new Color(0.86f, 0.83f, 0.79f, 1f), new Color(0.06f, 0.05f, 0.05f, 1f), 0.06f,
                0.05f, 0.66f, 0.40f, new Color(1.0f, 0.82f, 0.58f, 1f), 0.26f);
            ConfigureSurfaceExtras(archMarble, marbleNormal, bumpScale: 1.35f, tiling: new Vector2(2.2f, 2.5f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material plinthMarble = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_PlinthMarble_HD.mat", marbleTex, null,
                new Color(0.74f, 0.72f, 0.74f, 1f), new Color(0.04f, 0.04f, 0.05f, 1f), 0.05f,
                0.05f, 0.62f, 0.34f, new Color(1.0f, 0.80f, 0.56f, 1f), 0.22f);
            ConfigureSurfaceExtras(plinthMarble, marbleNormal, bumpScale: 1.30f, tiling: new Vector2(1.5f, 1.5f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material plazaMosaicFloor = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_PlazaMosaic.mat", mosaicTex, mosaicEmit,
                new Color(0.94f, 0.93f, 0.92f, 1f), new Color(1.0f, 0.84f, 0.48f, 1f), 0.38f,
                0.05f, 0.74f, 0.38f, new Color(0.92f, 0.72f, 0.44f, 1f), 0.20f,
                pulseMin: 0.80f, pulseMax: 1.10f, pulseSpeed: 1.1f);
            ConfigureSurfaceExtras(plazaMosaicFloor, mosaicNormal, bumpScale: 1.40f, tiling: Vector2.one, alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material crestPlaqueMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_AAOHCrest_HD.mat", crestTex, crestEmit,
                Color.white, new Color(1.0f, 0.88f, 0.54f, 1f), 0.95f,
                0.02f, 0.82f, 0.84f, new Color(1.0f, 0.86f, 0.52f, 1f), 0.38f,
                pulseMin: 0.88f, pulseMax: 1.12f, pulseSpeed: 1.5f);
            ConfigureSurfaceExtras(crestPlaqueMat, crestNormal, bumpScale: 1.60f, tiling: Vector2.one, alphaClip: true, cutoff: 0.40f, doubleSided: true);

            Material filigreeBayMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_FiligreeBay_HD.mat", filigreeTex, null,
                new Color(0.86f, 0.88f, 0.88f, 1f), new Color(0.05f, 0.06f, 0.06f, 1f), 0.14f,
                0.02f, 0.62f, 0.42f, new Color(0.95f, 0.82f, 0.56f, 1f), 0.22f);
            ConfigureSurfaceExtras(filigreeBayMat, filigreeNormal, bumpScale: 1.25f, tiling: Vector2.one, alphaClip: true, cutoff: 0.42f, doubleSided: true);

            Material bannerMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_SanctuaryBanner_HD.mat", bannerTex, null,
                new Color(0.96f, 0.96f, 0.98f, 1f), new Color(0.10f, 0.08f, 0.04f, 1f), 0.06f,
                0.03f, 0.52f, 0.42f, new Color(0.95f, 0.82f, 0.54f, 1f), 0.26f);
            ConfigureSurfaceExtras(bannerMat, bannerNormal, bumpScale: 1.25f, tiling: Vector2.one, alphaClip: true, cutoff: 0.40f, doubleSided: true);

            Material cypressMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_CypressFoliage.mat", cypressTex, null,
                new Color(0.92f, 0.98f, 0.92f, 1f), new Color(0.03f, 0.08f, 0.05f, 1f), 0.05f,
                0.08f, 0.34f, 0.22f, new Color(0.95f, 0.72f, 0.44f, 1f), 0.24f);
            ConfigureSurfaceExtras(cypressMat, cypressNormal, bumpScale: 1.50f, tiling: new Vector2(2.4f, 3.8f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material shrubMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_GardenShrubs_HD.mat", cypressTex, null,
                new Color(0.76f, 0.86f, 0.78f, 1f), new Color(0.02f, 0.06f, 0.04f, 1f), 0.04f,
                0.08f, 0.30f, 0.18f, new Color(0.95f, 0.72f, 0.44f, 1f), 0.20f);
            ConfigureSurfaceExtras(shrubMat, cypressNormal, bumpScale: 1.40f, tiling: new Vector2(3.5f, 1.8f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material duskSilhouetteMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_DistantCitadel.mat", marbleTex, null,
                new Color(0.32f, 0.28f, 0.38f, 1f), new Color(0.05f, 0.04f, 0.07f, 1f), 0.08f,
                0.04f, 0.45f, 0.22f, new Color(0.95f, 0.72f, 0.48f, 1f), 0.24f);
            ConfigureSurfaceExtras(duskSilhouetteMat, marbleNormal, bumpScale: 0.80f, tiling: new Vector2(6f, 2f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material portalVeilMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_PortalVeil",
                new Color(0.94f, 0.66f, 0.36f, 0.14f),
                new Color(0.38f, 0.78f, 0.88f, 0.16f),
                patternMode: 1,
                scrollA: new Vector2(0.02f, 0.10f),
                scrollB: new Vector2(-0.02f, 0.07f),
                waveAmp: 0.010f,
                waveFreq: 2.0f,
                waveSpeed: 0.8f,
                additive: true,
                pinTopEdge: 0f,
                edgeFade: 0.82f,
                alphaGain: 0.26f,
                noiseScale: 3.4f);

            Material waterPoolMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_ReflectingPool",
                new Color(0.11f, 0.20f, 0.34f, 0.84f),
                new Color(0.88f, 0.58f, 0.42f, 0.46f),
                patternMode: 2,
                scrollA: new Vector2(0.03f, 0.05f),
                scrollB: new Vector2(-0.02f, 0.04f),
                waveAmp: 0.008f,
                waveFreq: 1.8f,
                waveSpeed: 0.65f,
                additive: false,
                pinTopEdge: 0f,
                edgeFade: 0.50f,
                alphaGain: 0.78f,
                noiseScale: 5.2f);

            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial(
                "MAIN_MENU_DUSK",
                zenith: new Color(0.09f, 0.11f, 0.25f, 1f),
                mid: new Color(0.34f, 0.24f, 0.41f, 1f),
                horizon: new Color(0.88f, 0.54f, 0.39f, 1f),
                horizonGlow: new Color(1.0f, 0.77f, 0.45f, 1f),
                horizonGlowStrength: 0.38f,
                cloudTint: new Color(0.95f, 0.67f, 0.56f, 1f),
                cloudStrength: 0.12f,
                cloudSpeed: 0.012f,
                starStrength: 0.46f,
                auroraStrength: 0.10f,
                auroraColor: new Color(0.45f, 0.84f, 0.88f, 1f),
                celestialSize: 0.0f,
                celestialColor: new Color(1.0f, 0.84f, 0.54f, 1f),
                celestialDir: new Vector3(-0.18f, 0.28f, 0.94f));
            if (skyMat != null)
            {
                if (skyPanTex != null && skyMat.HasProperty("_SkyTex")) skyMat.SetTexture("_SkyTex", skyPanTex);
                if (skyMat.HasProperty("_SkyTexStrength")) skyMat.SetFloat("_SkyTexStrength", skyPanTex != null ? 0.95f : 0f);
                EditorUtility.SetDirty(skyMat);
            }

            Material lanternFlameMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_LanternAmber", new Color(1.0f, 0.82f, 0.44f, 1f), new Color(1.0f, 0.68f, 0.24f, 1f), 2.1f, 1.8f, 0.7f);
            Material orbSunMat = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Menu_SolarCore_HD.mat", goldTex, goldTex,
                new Color(0.86f, 0.64f, 0.26f, 1f), new Color(0.95f, 0.68f, 0.22f, 1f), 0.82f,
                0.03f, 0.84f, 0.88f, new Color(1.0f, 0.90f, 0.58f, 1f), 0.42f,
                pulseMin: 0.90f, pulseMax: 1.12f, pulseSpeed: 1.3f);
            ConfigureSurfaceExtras(orbSunMat, goldNormal, bumpScale: 1.45f, tiling: new Vector2(2.2f, 2.2f), alphaClip: false, cutoff: 0.45f, doubleSided: false);

            Material orbAquaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbAqua", new Color(0.28f, 0.76f, 1.0f, 1f), new Color(0.18f, 0.68f, 1.0f, 1f), 1.9f, 1.5f, 0.8f);
            Material orbMagmaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbMagma", new Color(1.0f, 0.34f, 0.14f, 1f), new Color(1.0f, 0.28f, 0.10f, 1f), 2.0f, 1.9f, 0.8f);
            Material orbPlasmaMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbPlasma", new Color(0.68f, 0.42f, 1.0f, 1f), new Color(0.55f, 0.36f, 1.0f, 1f), 2.0f, 2.2f, 0.8f);
            Material orbGambitMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Menu_OrbGambit", new Color(0.88f, 0.30f, 0.66f, 1f), new Color(0.84f, 0.22f, 0.56f, 1f), 1.85f, 1.7f, 0.8f);

            Material starTrackMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Menu_CelestialTrack",
                new Color(0.95f, 0.82f, 0.52f, 0.72f),
                new Color(0.45f, 0.88f, 1.0f, 0.66f),
                patternMode: 0,
                scrollA: new Vector2(0.16f, 0f),
                scrollB: new Vector2(-0.10f, 0f),
                waveAmp: 0f,
                waveFreq: 1f,
                waveSpeed: 0.4f,
                additive: true,
                edgeFade: 0.45f,
                alphaGain: 0.85f,
                noiseScale: 5f);

            // 3. Smooth High-Tessellation Procedural Meshes
            Mesh skyMesh = SaveMesh("Mesh_MenuSkyDome.asset", BuildSphereMesh(36, 20, invertWinding: true));
            Mesh unitBox = SaveMesh("Mesh_MenuBox.asset", BuildUnitBoxMesh());
            Mesh cardMesh = SaveMesh("Mesh_MenuFrontCard.asset", BuildFrontCardMesh());
            Mesh cylMesh = SaveMesh("Mesh_MenuCylinder.asset", BuildCylinderMesh(28));
            Mesh coneMesh = SaveMesh("Mesh_MenuCone.asset", BuildConeMesh(20));
            Mesh discMesh = SaveMesh("Mesh_MenuDisc.asset", BuildDiscMesh(64));
            Mesh ringMesh = SaveMesh("Mesh_MenuRing.asset", BuildTorusRingMesh(64, 16, 1.0f, 0.032f));
            Mesh thinTrackMesh = SaveMesh("Mesh_MenuTrackRing.asset", BuildTorusRingMesh(64, 12, 1.0f, 0.015f));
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

            // 0. Panoramic Painted Twilight SkyDome (soft volumetric clouds & distant sanctuaries)
            SpawnPart("DuskSkyDome", root.transform, skyMesh, skyMat,
                Vector3.zero, Quaternion.identity, new Vector3(48f, 48f, 48f));

            // 1. Ceremonial Royal Ashlar Flagstone Courtyard + Forward Lapis & Gold Astrolabe Plaza
            SpawnPart("CourtyardBaseDeck", root.transform, unitBox, courtyardPaving,
                new Vector3(0f, -0.22f, 2.2f), Quaternion.identity, new Vector3(34f, 0.44f, 24f));

            const float heroDaisZ = -2.25f;
            const float mosaicZ = -1.85f;
            SpawnPart("PlazaCeremonialMedallion", root.transform, discMesh, plazaMosaicFloor,
                new Vector3(0f, 0.010f, mosaicZ), Quaternion.identity, new Vector3(7.4f, 1f, 7.4f));
            SpawnPart("PlazaOuterBronzeRing", root.transform, ringMesh, hammeredGold,
                new Vector3(0f, 0.018f, mosaicZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(3.64f, 3.64f, 0.9f));
            SpawnPart("PlazaMidVerdigrisRing", root.transform, ringMesh, verdigrisIron,
                new Vector3(0f, 0.016f, mosaicZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.42f, 2.42f, 0.9f));

            // 2-Step Elevated Foreground Hero Dais (y = 0.40m top)
            SpawnPart("HeroDaisStep1", root.transform, cylMesh, archMarble,
                new Vector3(0f, 0.10f, heroDaisZ), Quaternion.identity, new Vector3(3.42f, 0.20f, 3.42f));
            SpawnPart("HeroDaisStep1Rim", root.transform, ringMesh, verdigrisIron,
                new Vector3(0f, 0.202f, heroDaisZ), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.69f, 1.69f, 0.72f));

            SpawnPart("HeroDaisBase", root.transform, cylMesh, archMarble,
                new Vector3(0f, 0.30f, heroDaisZ), Quaternion.identity, new Vector3(2.68f, 0.20f, 2.68f));
            SpawnPart("HeroDaisGoldRim", root.transform, ringMesh, hammeredGold,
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

            // Twin Ornate Ceremonial Braziers framing foreground plaza
            BuildCourtyardBrazier(root.transform, new Vector3(-3.00f, 0f, 0.65f), unitBox, cylMesh, orbMesh,
                archMarble, verdigrisIron, hammeredGold, orbMagmaMat, trim.ParticleAddMat, lightList, scaleList);
            BuildCourtyardBrazier(root.transform, new Vector3(3.00f, 0f, 0.65f), unitBox, cylMesh, orbMesh,
                archMarble, verdigrisIron, hammeredGold, orbMagmaMat, trim.ParticleAddMat, lightList, scaleList);

            // 2. Reflecting Water Basins (Left & Right) + Carved Stone Curbs & Hammered Brass Finials
            BuildReflectingPool(root.transform, -5.85f, unitBox, cylMesh, orbMesh, plinthMarble, hammeredGold, waterPoolMat);
            BuildReflectingPool(root.transform, 5.85f, unitBox, cylMesh, orbMesh, plinthMarble, hammeredGold, waterPoolMat);

            // 3. Monumental Portal Archway + Fluted Piers + Voussoirs + Bespoke Sculpted AAOH Winged Heraldic Crest
            const float archZ = 4.4f;
            SpawnPart("PortalThresholdStep", root.transform, unitBox, plinthMarble,
                new Vector3(0f, 0.08f, archZ), Quaternion.identity, new Vector3(6.4f, 0.16f, 1.75f));
            SpawnPart("PortalInnerThresholdStep", root.transform, unitBox, archMarble,
                new Vector3(0f, 0.19f, archZ), Quaternion.identity, new Vector3(5.3f, 0.08f, 1.32f));

            BuildArchPier(root.transform, -2.08f, archZ, unitBox, cylMesh, archMarble, hammeredGold, verdigrisIron);
            BuildArchPier(root.transform, 2.08f, archZ, unitBox, cylMesh, archMarble, hammeredGold, verdigrisIron);

            const float archSpringY = 2.15f;
            SpawnPart("PortalMainArchStone", root.transform, archStoneMesh, archMarble,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchGold", root.transform, archGoldMesh, hammeredGold,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);
            SpawnPart("PortalInnerArchVerdigris", root.transform, archVerdigrisMesh, verdigrisIron,
                new Vector3(0f, archSpringY, archZ), Quaternion.identity, Vector3.one);

            BuildArchVoussoirs(root.transform, archSpringY, archZ, unitBox, archMarble, hammeredGold);

            SpawnPart("PortalKeystone", root.transform, unitBox, hammeredGold,
                new Vector3(0f, 4.18f, archZ - 0.14f), Quaternion.identity, new Vector3(0.56f, 0.64f, 0.50f));
            SpawnPart("PortalVeilCurtain", root.transform, discMesh, portalVeilMat,
                new Vector3(0f, 2.06f, archZ + 0.04f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(3.05f, 1f, 3.30f));

            // Ornate Alpha-Cutout Sanctuary Velvet Tapestry Banners flanking archway piers
            BuildArchBanner(root.transform, new Vector3(-2.62f, 1.88f, archZ - 0.36f), cardMesh, bannerMat);
            BuildArchBanner(root.transform, new Vector3(2.62f, 1.88f, archZ - 0.36f), cardMesh, bannerMat);

            // Bespoke Sculpted Winged AAOH Heraldic Crest Plaque crowning archway
            BuildAaohHeraldicCrest(root.transform, new Vector3(0f, 4.78f, archZ - 0.44f),
                cardMesh, crestPlaqueMat, lightList);

            // Sculpted Dense Emerald Cypress Groves & Ornate Shrubs flanking Arch and Garden Bays
            BuildCypressAndUrn(root.transform, new Vector3(-2.88f, 0f, archZ - 0.65f), 1.06f, cypressMesh, cylMesh, orbMesh, archMarble, verdigrisIron, hammeredGold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(2.88f, 0f, archZ - 0.65f), 1.06f, cypressMesh, cylMesh, orbMesh, archMarble, verdigrisIron, hammeredGold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(-7.75f, 0f, 1.45f), 0.94f, cypressMesh, cylMesh, orbMesh, archMarble, verdigrisIron, hammeredGold, cypressMat);
            BuildCypressAndUrn(root.transform, new Vector3(7.75f, 0f, 1.45f), 0.94f, cypressMesh, cylMesh, orbMesh, archMarble, verdigrisIron, hammeredGold, cypressMat);

            // Exterior textured garden cypress trees and terraced balustrade behind the filigree gates
            BuildGardenTerraceBackdrop(root.transform, archZ, unitBox, cylMesh, cypressMesh, orbMesh,
                duskSilhouetteMat, plinthMarble, hammeredGold, cypressMat, shrubMat);

            // 4. Curved Ornate Alpha-Cutout Filigree Ironwork Colonnade Wings + Gothic Cage Lantern Pillars
            BuildColonnadeWing(root.transform, -1f, archZ, unitBox, cylMesh, coneMesh, cardMesh, orbMesh,
                plinthMarble, verdigrisIron, bronzeDarkCap, hammeredGold, filigreeBayMat, lanternFlameMat, lightList, scaleList);
            BuildColonnadeWing(root.transform, 1f, archZ, unitBox, cylMesh, coneMesh, cardMesh, orbMesh,
                plinthMarble, verdigrisIron, bronzeDarkCap, hammeredGold, filigreeBayMat, lanternFlameMat, lightList, scaleList);

            // Foreground Ornate Stone Lantern Pillars framing entrance
            BuildLanternPillar(root.transform, new Vector3(-4.28f, 0f, 0.15f), 1.02f, unitBox, cylMesh, coneMesh, orbMesh,
                archMarble, hammeredGold, verdigrisIron, bronzeDarkCap, lanternFlameMat, lightList, scaleList);
            BuildLanternPillar(root.transform, new Vector3(4.28f, 0f, 0.15f), 1.02f, unitBox, cylMesh, coneMesh, orbMesh,
                archMarble, hammeredGold, verdigrisIron, bronzeDarkCap, lanternFlameMat, lightList, scaleList);

            // 5. Towering Sculpted Verdigris & Burnished Gold Celestial Orrery Spire
            BuildOrreryTower(root.transform, new Vector3(0f, 0f, 5.20f), unitBox, cylMesh, coneMesh, ringMesh, thinTrackMesh, orbMesh,
                verdigrisIron, bronzeDarkCap, hammeredGold, starTrackMat, orbSunMat, orbAquaMat, orbMagmaMat, orbPlasmaMat, orbGambitMat,
                spinList, bobList, orbitList, lightList);

            // 6. Subtle Ambient Golden Motes & Astrolabe Stardust
            BuildCourtyardParticleSystem("MainMenu_GoldenMotes", root.transform,
                new Vector3(0f, 1.7f, 0.4f), new Vector3(13.5f, 3.8f, 8.5f),
                trim.ParticleAddMat, new Color(1.0f, 0.84f, 0.46f, 0.85f), rate: 26f, sizeMin: 0.042f, sizeMax: 0.095f, upSpeed: 0.24f);

            BuildCourtyardParticleSystem("MainMenu_AstrolabeStardust", root.transform,
                new Vector3(0f, 7.05f, 5.20f), new Vector3(4.2f, 2.5f, 2.5f),
                trim.ParticleShardMat, new Color(0.55f, 0.90f, 1.0f, 0.90f), rate: 18f, sizeMin: 0.055f, sizeMax: 0.115f, upSpeed: 0.07f);

            var livingMotion = root.AddComponent<ArenaLivingMotion>();
            var so = new SerializedObject(livingMotion);
            WriteMotionArrays(so, spinList, bobList, lightList, orbitList, scaleList);
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureNoCollidersAndNoShadowCast(root);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, LegacyPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AAOH MainMenu] Built Ultra-HD PBR 3D Main Menu Celestial Orrery Courtyard prefab at '{LegacyPrefabPath}'.");
            return saved;
        }

        private static Texture2D ConfigureAndLoadTex(string fileName, bool isNormal, bool hasAlphaCutout, TextureWrapMode wrap)
        {
            string assetPath = $"{TexturesFolder}/{fileName}";
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (imp != null)
            {
                TextureImporterType desiredType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool needsSave = imp.textureType != desiredType
                    || imp.wrapMode != wrap
                    || imp.filterMode != FilterMode.Trilinear
                    || imp.anisoLevel != 8
                    || imp.maxTextureSize != 2048
                    || imp.alphaIsTransparency != (!isNormal && hasAlphaCutout);

                if (needsSave)
                {
                    imp.textureType = desiredType;
                    imp.sRGBTexture = !isNormal;
                    imp.mipmapEnabled = true;
                    imp.mipMapsPreserveCoverage = hasAlphaCutout;
                    imp.alphaIsTransparency = !isNormal && hasAlphaCutout;
                    imp.filterMode = FilterMode.Trilinear;
                    imp.anisoLevel = 8;
                    imp.wrapMode = wrap;
                    imp.maxTextureSize = 2048;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                }
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null)
            {
                Debug.LogWarning($"[AAOH MainMenu] Missing expected HD texture at '{assetPath}'.");
            }
            return tex;
        }

        private static void ConfigureSurfaceExtras(
            Material mat, Texture2D normalMap, float bumpScale, Vector2 tiling,
            bool alphaClip, float cutoff, bool doubleSided)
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
            if (mat.HasProperty("_AlphaClip"))
            {
                mat.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
            }
            if (mat.HasProperty("_Cutoff"))
            {
                mat.SetFloat("_Cutoff", cutoff);
            }
            if (mat.HasProperty("_CullMode"))
            {
                mat.SetFloat("_CullMode", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            }
            EditorUtility.SetDirty(mat);
        }

        // -----------------------------------------------------------------------------------------
        //  ARCHITECTURAL BUILDERS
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

            SpawnPart("PierPlinth", pier, boxMesh, stoneMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.86f, 0.48f, 0.96f));
            SpawnPart("PierBaseTrim", pier, boxMesh, goldMat, new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(0.78f, 0.09f, 0.88f));
            SpawnPart("PierShaft", pier, boxMesh, stoneMat, new Vector3(0f, 1.32f, 0f), Quaternion.identity, new Vector3(0.68f, 1.60f, 0.78f));
            SpawnPart("PierPilasterL", pier, cylMesh, stoneMat, new Vector3(-0.24f, 1.32f, -0.38f), Quaternion.identity, new Vector3(0.15f, 1.50f, 0.15f));
            SpawnPart("PierPilasterR", pier, cylMesh, stoneMat, new Vector3(0.24f, 1.32f, -0.38f), Quaternion.identity, new Vector3(0.15f, 1.50f, 0.15f));
            SpawnPart("PierInlay", pier, boxMesh, ironMat, new Vector3(0f, 1.32f, -0.40f), Quaternion.identity, new Vector3(0.24f, 1.34f, 0.05f));
            SpawnPart("PierCapital", pier, boxMesh, goldMat, new Vector3(0f, 2.20f, 0f), Quaternion.identity, new Vector3(0.84f, 0.20f, 0.92f));
        }

        private static void BuildArchVoussoirs(
            Transform parent, float springY, float archZ, Mesh boxMesh, Material stoneMat, Material goldMat)
        {
            const int count = 11;
            const float radius = 2.02f;
            for (int i = 0; i < count; i++)
            {
                if (i == count / 2) continue;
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
            Transform parent, Vector3 pos, Mesh cardMesh, Material crestPlaqueMat,
            List<ArenaLivingMotion.PulseLightElement> lightList)
        {
            var crest = new GameObject("AAOH_HeraldicCrest").transform;
            crest.SetParent(parent, false);
            crest.localPosition = pos;

            // High-definition sculpted winged & jewelled AAOH coat-of-arms alpha cutout plaque
            SpawnPart("CrestSculptedEmblem", crest, cardMesh, crestPlaqueMat,
                Vector3.zero, Quaternion.identity, new Vector3(4.24f, 2.12f, 1f));

            AddPulseLight(crest, new Vector3(0f, 0.08f, -0.95f), new Color(1.0f, 0.86f, 0.52f, 1f), 1.55f, 0.28f, 0.85f, 5.2f, lightList);
        }

        private static void BuildArchBanner(Transform parent, Vector3 pos, Mesh cardMesh, Material bannerMat)
        {
            var g = new GameObject("CourtyardBanner").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            SpawnPart("BannerTapestry", g, cardMesh, bannerMat,
                Vector3.zero, Quaternion.identity, new Vector3(0.92f, 1.84f, 1f));
        }

        private static void BuildCypressAndUrn(
            Transform parent, Vector3 pos, float scale, Mesh cypressMesh, Mesh cylMesh, Mesh orbMesh,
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

            // Multi-layered textured evergreen needle spires & basal shrub collar
            SpawnPart("FoliageBaseCollar", tree, orbMesh, cypressMat, new Vector3(0f, 0.88f, 0f), Quaternion.identity, new Vector3(0.76f, 0.52f, 0.76f));
            SpawnPart("FoliageSpire", tree, cypressMesh, cypressMat, new Vector3(0f, 0.74f, 0f), Quaternion.identity, new Vector3(1.12f, 1.02f, 1.12f));
            SpawnPart("FoliageTopTuft", tree, cypressMesh, cypressMat, new Vector3(0f, 1.38f, 0f), Quaternion.Euler(0f, 36f, 0f), new Vector3(0.82f, 0.76f, 0.82f));
        }

        private static void BuildGardenTerraceBackdrop(
            Transform parent, float archZ, Mesh boxMesh, Mesh cylMesh, Mesh cypressMesh, Mesh orbMesh,
            Material terraceMat, Material balustradeMat, Material goldMat, Material cypressMat, Material shrubMat)
        {
            var garden = new GameObject("CourtyardGardenTerrace").transform;
            garden.SetParent(parent, false);

            // Low sculpted garden curb terrace beyond the colonnades so the horizon blends naturally into sky panorama
            SpawnPart("GardenOuterTerraceFloor", garden, boxMesh, terraceMat,
                new Vector3(0f, -0.32f, archZ + 3.4f), Quaternion.identity, new Vector3(34f, 0.32f, 8f));
            SpawnPart("GardenRearParapetL", garden, boxMesh, balustradeMat,
                new Vector3(-6.2f, 0.24f, archZ + 2.4f), Quaternion.identity, new Vector3(8.5f, 0.48f, 0.36f));
            SpawnPart("GardenRearParapetR", garden, boxMesh, balustradeMat,
                new Vector3(6.2f, 0.24f, archZ + 2.4f), Quaternion.identity, new Vector3(8.5f, 0.48f, 0.36f));
            SpawnPart("GardenRearParapetCapL", garden, boxMesh, goldMat,
                new Vector3(-6.2f, 0.50f, archZ + 2.4f), Quaternion.identity, new Vector3(8.6f, 0.06f, 0.42f));
            SpawnPart("GardenRearParapetCapR", garden, boxMesh, goldMat,
                new Vector3(6.2f, 0.50f, archZ + 2.4f), Quaternion.identity, new Vector3(8.6f, 0.06f, 0.42f));

            // Lush cypresses and manicured garden shrubbery visible softly behind the filigree iron gates
            float[] treeXs = { -9.2f, -6.9f, -4.6f, 4.6f, 6.9f, 9.2f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                float tx = treeXs[i];
                float tz = archZ + 1.55f + (i % 2) * 0.45f;
                float sc = 1.05f + (i % 3) * 0.14f;
                SpawnPart($"GardenCypress_{i}", garden, cypressMesh, cypressMat,
                    new Vector3(tx, 0f, tz), Quaternion.Euler(0f, i * 28f, 0f), Vector3.one * sc);
                SpawnPart($"GardenShrub_{i}", garden, orbMesh, shrubMat,
                    new Vector3(tx + (tx < 0 ? 0.55f : -0.55f), 0.36f, tz - 0.35f), Quaternion.identity, new Vector3(1.1f, 0.72f, 1.0f));
            }
        }

        private static void BuildColonnadeWing(
            Transform parent, float sideSign, float baseZ,
            Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh cardMesh, Mesh orbMesh,
            Material stoneMat, Material verdigrisMat, Material darkBronzeMat, Material goldMat,
            Material filigreeBayMat, Material flameMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var wing = new GameObject(sideSign < 0 ? "ColonnadeWing_Left" : "ColonnadeWing_Right").transform;
            wing.SetParent(parent, false);

            Vector3[] postPositions = new[]
            {
                new Vector3(sideSign * 2.42f, 0f, baseZ),
                new Vector3(sideSign * 4.55f, 0f, baseZ - 0.16f),
                new Vector3(sideSign * 6.70f, 0f, baseZ - 0.62f),
                new Vector3(sideSign * 8.52f, 0f, baseZ - 1.68f),
                new Vector3(sideSign * 9.72f, 0f, baseZ - 3.45f),
            };

            for (int b = 0; b < postPositions.Length - 1; b++)
            {
                Vector3 a = postPositions[b];
                Vector3 c = postPositions[b + 1];
                Vector3 mid = (a + c) * 0.5f;
                Vector3 dir = c - a;
                float span = dir.magnitude;
                Vector3 outwardNormal = Vector3.Cross(Vector3.up, dir.normalized);
                Vector3 toCameraDir = (new Vector3(0f, 0f, -4f) - mid).normalized;
                if (Vector3.Dot(outwardNormal, toCameraDir) < 0f)
                {
                    outwardNormal = -outwardNormal;
                }
                Quaternion rot = Quaternion.LookRotation(-outwardNormal, Vector3.up);

                var bay = new GameObject($"FiligreeBay_{b}").transform;
                bay.SetParent(wing, false);
                bay.localPosition = mid;
                bay.localRotation = rot;

                // Carved dado stone curb + hammered brass coping + intricate alpha-cutout filigree arch panel
                SpawnPart("LowWall", bay, boxMesh, stoneMat, new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(span, 0.44f, 0.30f));
                SpawnPart("LowWallCoping", bay, boxMesh, goldMat, new Vector3(0f, 0.46f, 0f), Quaternion.identity, new Vector3(span, 0.06f, 0.34f));

                float gateW = Mathf.Max(1.0f, span - 0.16f);
                const float gateH = 2.52f;
                SpawnPart("FiligreeGatePanel", bay, cardMesh, filigreeBayMat,
                    new Vector3(0f, 0.48f + gateH * 0.5f, 0f), Quaternion.identity, new Vector3(gateW, gateH, 1f));
            }

            int[] lanternPosts = { 1, 3, 4 };
            foreach (int idx in lanternPosts)
            {
                bool tall = idx == 4;
                BuildLanternPillar(wing, postPositions[idx], tall ? 1.24f : 1.0f, boxMesh, cylMesh, coneMesh, orbMesh,
                    stoneMat, goldMat, verdigrisMat, darkBronzeMat, flameMat, lightList, scaleList);
            }
        }

        private static void BuildLanternPillar(
            Transform parent, Vector3 pos, float heightScale, Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh orbMesh,
            Material stoneMat, Material goldMat, Material verdigrisMat, Material darkBronzeMat, Material flameMat,
            List<ArenaLivingMotion.PulseLightElement> lightList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            var p = new GameObject("CourtyardLanternPillar").transform;
            p.SetParent(parent, false);
            p.localPosition = pos;
            p.localScale = new Vector3(1f, heightScale, 1f);

            // Carved stone pier pedestal + hammered brass collar
            SpawnPart("BasePlinth", p, boxMesh, stoneMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.68f, 0.48f, 0.68f));
            SpawnPart("BaseTrim", p, boxMesh, goldMat, new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(0.60f, 0.06f, 0.60f));
            SpawnPart("Pedestal", p, boxMesh, stoneMat, new Vector3(0f, 1.56f, 0f), Quaternion.identity, new Vector3(0.50f, 2.06f, 0.50f));
            SpawnPart("FrontInlay", p, boxMesh, verdigrisMat, new Vector3(0f, 1.56f, -0.26f), Quaternion.identity, new Vector3(0.24f, 1.62f, 0.04f));
            SpawnPart("TrimCap", p, boxMesh, goldMat, new Vector3(0f, 2.66f, 0f), Quaternion.identity, new Vector3(0.64f, 0.14f, 0.64f));

            // Ornate Gothic Bronze-and-Glass Lantern Cage (replaces simple oval + yellow cone hat!)
            SpawnPart("LanternSeat", p, cylMesh, darkBronzeMat, new Vector3(0f, 2.79f, 0f), Quaternion.identity, new Vector3(0.38f, 0.12f, 0.38f));

            float cornerOff = 0.13f;
            SpawnPart("CageStrut_FL", p, boxMesh, goldMat, new Vector3(-cornerOff, 3.04f, -cornerOff), Quaternion.identity, new Vector3(0.032f, 0.42f, 0.032f));
            SpawnPart("CageStrut_FR", p, boxMesh, goldMat, new Vector3(cornerOff, 3.04f, -cornerOff), Quaternion.identity, new Vector3(0.032f, 0.42f, 0.032f));
            SpawnPart("CageStrut_BL", p, boxMesh, goldMat, new Vector3(-cornerOff, 3.04f, cornerOff), Quaternion.identity, new Vector3(0.032f, 0.42f, 0.032f));
            SpawnPart("CageStrut_BR", p, boxMesh, goldMat, new Vector3(cornerOff, 3.04f, cornerOff), Quaternion.identity, new Vector3(0.032f, 0.42f, 0.032f));

            GameObject orb = SpawnPart("LanternFlameCore", p, orbMesh, flameMat, new Vector3(0f, 3.04f, 0f), Quaternion.identity, new Vector3(0.20f, 0.26f, 0.20f));
            SpawnPart("LanternRoofBase", p, boxMesh, goldMat, new Vector3(0f, 3.26f, 0f), Quaternion.identity, new Vector3(0.38f, 0.06f, 0.38f));
            SpawnPart("LanternVerdigrisHood", p, coneMesh, darkBronzeMat, new Vector3(0f, 3.44f, 0f), Quaternion.identity, new Vector3(0.42f, 0.30f, 0.42f));
            SpawnPart("LanternFinial", p, orbMesh, goldMat, new Vector3(0f, 3.63f, 0f), Quaternion.identity, Vector3.one * 0.09f);

            scaleList.Add(new ArenaLivingMotion.PulseScaleElement
            {
                target = orb.transform,
                baseScale = orb.transform.localScale,
                pulseAxisGain = new Vector3(0.06f, 0.10f, 0.06f),
                frequencyHz = 1.9f,
                phaseOffset = pos.x * 0.7f + pos.z * 0.3f
            });

            if (Mathf.Abs(pos.x) < 5.0f)
            {
                AddPulseLight(p, new Vector3(0f, 3.06f, 0f), new Color(1.0f, 0.72f, 0.30f, 1f), 1.9f, 0.38f, 1.4f, 6.5f, lightList);
            }
        }

        private static void BuildOrreryTower(
            Transform parent, Vector3 pos, Mesh boxMesh, Mesh cylMesh, Mesh coneMesh, Mesh ringMesh, Mesh thinTrackMesh, Mesh orbMesh,
            Material verdigrisMat, Material darkBronzeMat, Material goldMat, Material trackMat,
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
                float px = side * 1.18f;
                SpawnPart($"PylonPier_{side}", tower, boxMesh, verdigrisMat,
                    new Vector3(px, 5.75f, 0f), Quaternion.identity, new Vector3(0.30f, 6.00f, 0.34f));
                SpawnPart($"PylonGoldTrim_{side}", tower, boxMesh, goldMat,
                    new Vector3(px, 5.75f, -0.18f), Quaternion.identity, new Vector3(0.11f, 5.80f, 0.04f));
                SpawnPart($"PylonLattice_{side}", tower, cylMesh, darkBronzeMat,
                    new Vector3(px * 0.76f, 7.05f, 0f), Quaternion.identity, new Vector3(0.055f, 3.20f, 0.055f));
                SpawnPart($"PylonSpireBase_{side}", tower, coneMesh, darkBronzeMat,
                    new Vector3(px, 8.95f, 0f), Quaternion.identity, new Vector3(0.32f, 0.56f, 0.32f));
                SpawnPart($"PylonSpireTip_{side}", tower, orbMesh, goldMat,
                    new Vector3(px, 9.26f, 0f), Quaternion.identity, Vector3.one * 0.12f);
            }

            SpawnPart("TowerLowerBridge", tower, boxMesh, goldMat, new Vector3(0f, 5.26f, 0f), Quaternion.identity, new Vector3(2.60f, 0.18f, 0.38f));
            SpawnPart("TowerCrownBeam", tower, boxMesh, verdigrisMat, new Vector3(0f, 8.60f, 0f), Quaternion.identity, new Vector3(2.80f, 0.30f, 0.44f));
            SpawnPart("TowerCrownGoldRail", tower, boxMesh, goldMat, new Vector3(0f, 8.78f, -0.05f), Quaternion.identity, new Vector3(2.92f, 0.10f, 0.38f));
            SpawnPart("TowerCrownRoof", tower, coneMesh, darkBronzeMat, new Vector3(0f, 9.02f, 0f), Quaternion.identity, new Vector3(0.56f, 0.46f, 0.46f));
            SpawnPart("TowerApexOrb", tower, orbMesh, goldMat, new Vector3(0f, 9.30f, 0f), Quaternion.identity, Vector3.one * 0.22f);

            // Vertical Elemental Conduit Spine + 3 Aligned Gems
            SpawnPart("LowerConduitRod", tower, cylMesh, goldMat, new Vector3(0f, 4.40f, 0f), Quaternion.identity, new Vector3(0.06f, 1.50f, 0.06f));
            GameObject gem1 = SpawnPart("ConduitOrb_Magma", tower, orbMesh, magmaMat, new Vector3(0f, 4.78f, 0f), Quaternion.identity, Vector3.one * 0.22f);
            GameObject gem2 = SpawnPart("ConduitOrb_Aqua", tower, orbMesh, aquaMat, new Vector3(0f, 4.35f, 0f), Quaternion.identity, Vector3.one * 0.20f);
            GameObject gem3 = SpawnPart("ConduitOrb_Plasma", tower, orbMesh, plasmaMat, new Vector3(0f, 3.92f, 0f), Quaternion.identity, Vector3.one * 0.18f);
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem1.transform, baseLocalPosition = gem1.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 0f, spinYDegreesPerSecond = 35f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem2.transform, baseLocalPosition = gem2.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 1.6f, spinYDegreesPerSecond = -40f });
            bobList.Add(new ArenaLivingMotion.BobElement { target = gem3.transform, baseLocalPosition = gem3.transform.localPosition, amplitudeMeters = 0.04f, frequencyHz = 0.9f, phaseOffset = 3.2f, spinYDegreesPerSecond = 45f });

            // Upper Celestial Armillary Astrolabe
            var astrolabeCenter = new Vector3(0f, 6.96f, 0f);
            var astrolabe = new GameObject("CelestialAstrolabe").transform;
            astrolabe.SetParent(tower, false);
            astrolabe.localPosition = astrolabeCenter;

            GameObject solarCore = SpawnPart("SolarCoreOrb", astrolabe, orbMesh, sunMat, Vector3.zero, Quaternion.identity, Vector3.one * 0.64f);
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
                ("OrbitOrb_Aqua", aquaMat, 2.38f, 16f, 18f, 22f, -16f, 0.22f),
                ("OrbitOrb_Magma", magmaMat, 2.38f, 16f, 198f, 22f, -16f, 0.24f),
                ("OrbitOrb_Plasma", plasmaMat, 1.94f, -21f, 85f, -24f, 18f, 0.20f),
                ("OrbitOrb_Holy", sunMat, 1.94f, -21f, 265f, -24f, 18f, 0.20f),
                ("OrbitOrb_Gambit", gambitMat, 1.44f, 25f, 130f, 12f, 10f, 0.16f),
            };

            foreach (var o in orbs)
            {
                float rad = o.InitAngle * Mathf.Deg2Rad;
                Quaternion tilt = Quaternion.Euler(o.TiltX, 0f, o.TiltZ);
                Vector3 localCircle = new Vector3(Mathf.Cos(rad) * o.Radius, 0f, Mathf.Sin(rad) * o.Radius);
                Vector3 initPos = astrolabeCenter + (tilt * localCircle);
                GameObject orb = SpawnPart(o.Name, tower, orbMesh, o.Mat, initPos, Quaternion.identity, Vector3.one * o.Size);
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

            AddPulseLight(astrolabe, new Vector3(0f, 0f, -0.8f), new Color(1.0f, 0.78f, 0.36f, 1f), 2.35f, 0.35f, 0.9f, 9.0f, lightList);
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
            SpawnPart("Bowl", b, cylMesh, goldMat, new Vector3(0f, 0.98f, 0f), Quaternion.identity, new Vector3(0.66f, 0.14f, 0.66f));
            SpawnPart("BowlRim", b, cylMesh, ironMat, new Vector3(0f, 1.06f, 0f), Quaternion.identity, new Vector3(0.70f, 0.05f, 0.70f));

            GameObject flameCore = SpawnPart("FlameCore", b, orbMesh, glowMat, new Vector3(0f, 1.05f, 0f), Quaternion.identity, new Vector3(0.46f, 0.10f, 0.46f));

            scaleList.Add(new ArenaLivingMotion.PulseScaleElement
            {
                target = flameCore.transform,
                baseScale = flameCore.transform.localScale,
                pulseAxisGain = new Vector3(0.04f, 0.12f, 0.04f),
                frequencyHz = 2.6f,
                phaseOffset = pos.x * 0.9f
            });
            AddPulseLight(b, new Vector3(0f, 1.32f, 0f), new Color(1.0f, 0.64f, 0.26f, 1f), 1.65f, 0.35f, 2.1f, 5.2f, lightList);
            BuildCourtyardParticleSystem("BrazierFlameTongues", b, new Vector3(0f, 1.09f, 0f), new Vector3(0.24f, 0.08f, 0.24f),
                sparkMat, new Color(1.0f, 0.58f, 0.16f, 0.92f), rate: 18f, sizeMin: 0.09f, sizeMax: 0.18f, upSpeed: 0.52f);
            BuildCourtyardParticleSystem("BrazierSparks", b, new Vector3(0f, 1.15f, 0f), new Vector3(0.30f, 0.22f, 0.30f),
                sparkMat, new Color(1.0f, 0.84f, 0.38f, 0.94f), rate: 12f, sizeMin: 0.03f, sizeMax: 0.065f, upSpeed: 0.62f);
        }

        // -----------------------------------------------------------------------------------------
        //  SCENE HELPERS & MESH BUILDERS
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

        private static Mesh BuildFrontCardMesh()
        {
            var m = new Mesh { name = "MenuFrontCard" };
            m.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            });
            m.SetUVs(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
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
            int sides = 14;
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
