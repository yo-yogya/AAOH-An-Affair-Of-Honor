using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Upgrades all 10 existing arena prefabs, materials, and texture assets in-place to 2048px HD
    /// micro-detailed surfaces and realistic multi-layered Fire, Water, Magma, Crystal, Lightning,
    /// and 256px organic Particle resources without altering existing animations or geometry.
    /// </summary>
    public static class AAOHUltraRealisticUpgrader
    {
        private const string FxTexRoot = "Assets/_AAOH/Art/Terrains/Biomes/FxTextures";
        private const string BiomeTexRoot = "Assets/_AAOH/Art/Terrains/Biomes/Textures";
        private const string BiomeMatRoot = "Assets/_AAOH/Art/Terrains/Biomes/Materials";
        private const string TerrainsArtRoot = "Assets/_AAOH/Art/Terrains";
        private const string PrefabMatsRoot = "Assets/_AAOH/Prefabs/Terrains/Materials";

        private static readonly string[] AllTerrainIds =
        {
            "ANCIENT_BASIN",
            "CELESTIAL_COURT",
            "FLOODED_TEMPLE",
            "FROZEN_EXPANSE",
            "NULL_NEXUS",
            "SKYREACH",
            "TEMPEST_SANCTUM",
            "UMBRAL_HOLLOW",
            "VERDANT_WILDS",
            "VOLCANIC_RUINS",
        };

        private enum ParticleStyle
        {
            EmberSpark,
            SnowCrystal,
            StreakDrop,
            SmokeWisp,
        }

        private static readonly Dictionary<string, ParticleStyle> AmbientParticleByTerrain = new Dictionary<string, ParticleStyle>(StringComparer.Ordinal)
        {
            { "ANCIENT_BASIN", ParticleStyle.EmberSpark },
            { "CELESTIAL_COURT", ParticleStyle.EmberSpark },
            { "FLOODED_TEMPLE", ParticleStyle.StreakDrop },
            { "FROZEN_EXPANSE", ParticleStyle.SnowCrystal },
            { "NULL_NEXUS", ParticleStyle.SmokeWisp },
            { "SKYREACH", ParticleStyle.StreakDrop },
            { "TEMPEST_SANCTUM", ParticleStyle.StreakDrop },
            { "UMBRAL_HOLLOW", ParticleStyle.SmokeWisp },
            { "VERDANT_WILDS", ParticleStyle.EmberSpark },
            { "VOLCANIC_RUINS", ParticleStyle.EmberSpark },
        };

        [MenuItem("AAOH/Presentation/Upgrade All 10 Arenas to Ultra-Realistic Resources")]
        public static void UpgradeAllFromMenu()
        {
            ApplyAll();
        }

        public static void ApplyAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAllTextureImporters();

            Texture2D microGrain = LoadFxTex("Tex_Fx_MicroDetail_Grain.png");
            Texture2D turbulentFire = LoadFxTex("Tex_Fx_TurbulentFire_HD.png");
            Texture2D realWater = LoadFxTex("Tex_Fx_RealWater_HD.png");
            Texture2D moltenLava = LoadFxTex("Tex_Fx_MoltenLava_HD.png");
            Texture2D crystalAlbedo = LoadFxTex("Tex_Fx_CrystalMineral_Albedo.png");
            Texture2D crystalNormal = LoadFxTex("Tex_Fx_CrystalMineral_Normal.png");
            Texture2D crystalEmit = LoadFxTex("Tex_Fx_CrystalMineral_Emit.png");
            Texture2D lightningCore = LoadFxTex("Tex_Fx_RealLightningCore_HD.png");

            // 1. Upgrade all primary arena surface materials (10 Floors, Volcanic Stone/Bronze/MagmaRiver, 8 Biome Materials)
            UpgradeSurfaceMaterials(microGrain, crystalNormal);

            // 2. Upgrade all Crystal materials across all 10 arenas to fractured translucent mineral gemstones
            UpgradeCrystalMaterials(crystalAlbedo, crystalNormal, crystalEmit, microGrain);

            // 3. Upgrade Fire, Waterfall, Water Moat Pools, Molten Lavafalls, Aurora Rays & Singularity Vortex
            UpgradeFluidAndFireMaterials(turbulentFire, realWater, moltenLava);

            // 4. Upgrade Lightning bolt arc filament texture
            UpgradeLightningMaterial(lightningCore);

            // 5. Build crisp 256px RGBA particle materials and assign in-place on all 10 prefabs
            var particleMats = EnsureRealisticParticleMaterials();
            UpgradePrefabParticlesAndRenderers(particleMats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[AAOHUltraRealisticUpgrader] Successfully upgraded all 10 arenas in-place (2048px surfaces, micro-grain relief, turbulent fire, real waterfalls/caustic pools, cracked magma, mineral crystals, jagged lightning, 256px particles).");
        }

        private static void ConfigureAllTextureImporters()
        {
            // FX Textures
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_MicroDetail_Grain.png", 1024, normalMap: false, srgb: false, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_TurbulentFire_HD.png", 1024, normalMap: false, srgb: true, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_RealWater_HD.png", 1024, normalMap: false, srgb: true, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_MoltenLava_HD.png", 1024, normalMap: false, srgb: true, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_CrystalMineral_Albedo.png", 1024, normalMap: false, srgb: true, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_CrystalMineral_Normal.png", 1024, normalMap: true, srgb: false, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_CrystalMineral_Emit.png", 1024, normalMap: false, srgb: true, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            ConfigureImporter($"{FxTexRoot}/Tex_Fx_RealLightningCore_HD.png", 1024, normalMap: false, srgb: true, alphaTransp: true, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Clamp);

            // 256px Realistic Particle Sprites
            ConfigureImporter($"{FxTexRoot}/Tex_Particle_SmokeWisp_HD.png", 256, normalMap: false, srgb: true, alphaTransp: true, wrapU: TextureWrapMode.Clamp, wrapV: TextureWrapMode.Clamp);
            ConfigureImporter($"{FxTexRoot}/Tex_Particle_EmberSpark_HD.png", 256, normalMap: false, srgb: true, alphaTransp: true, wrapU: TextureWrapMode.Clamp, wrapV: TextureWrapMode.Clamp);
            ConfigureImporter($"{FxTexRoot}/Tex_Particle_SnowCrystal_HD.png", 256, normalMap: false, srgb: true, alphaTransp: true, wrapU: TextureWrapMode.Clamp, wrapV: TextureWrapMode.Clamp);
            ConfigureImporter($"{FxTexRoot}/Tex_Particle_StreakDrop_HD.png", 256, normalMap: false, srgb: true, alphaTransp: true, wrapU: TextureWrapMode.Clamp, wrapV: TextureWrapMode.Clamp);

            // Biome 2048px Masonry & Metal Maps
            string[] biomeGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { BiomeTexRoot });
            foreach (string guid in biomeGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                bool isNormal = path.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                bool isEmit = path.EndsWith("_Emit.png", StringComparison.OrdinalIgnoreCase);
                ConfigureImporter(path, isEmit ? 1024 : 2048, normalMap: isNormal, srgb: !isNormal, alphaTransp: false, wrapU: TextureWrapMode.Repeat, wrapV: TextureWrapMode.Repeat);
            }

            // Volcanic Ruins 2048px Stone/Floor/Sky Maps
            string volcTexDir = $"{TerrainsArtRoot}/VolcanicRuins/Textures";
            if (Directory.Exists(volcTexDir))
            {
                string[] volcGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { volcTexDir });
                foreach (string guid in volcGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    bool isNormal = path.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                    bool isSky = path.Contains("_Sky");
                    bool isEmit = path.EndsWith("_Emit.png", StringComparison.OrdinalIgnoreCase);
                    int size = isEmit ? 1024 : 2048;
                    ConfigureImporter(
                        path, size,
                        normalMap: isNormal,
                        srgb: !isNormal,
                        alphaTransp: false,
                        wrapU: TextureWrapMode.Repeat,
                        wrapV: isSky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
                }
            }

            // Other 9 Arenas: 2048px Floors & 2048px Skies
            foreach (string id in AllTerrainIds)
            {
                if (id == "VOLCANIC_RUINS") continue;
                string dir = $"{TerrainsArtRoot}/{id}/Textures";
                if (!Directory.Exists(dir)) continue;

                string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { dir });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    bool isNormal = path.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                    bool isSky = path.Contains("_Sky_");
                    bool isEmit = path.EndsWith("_Emit.png", StringComparison.OrdinalIgnoreCase);
                    ConfigureImporter(
                        path, isEmit ? 1024 : 2048,
                        normalMap: isNormal,
                        srgb: !isNormal,
                        alphaTransp: false,
                        wrapU: TextureWrapMode.Repeat,
                        wrapV: isSky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
                }
            }
        }

        private static void ConfigureImporter(
            string assetPath, int maxSize, bool normalMap, bool srgb, bool alphaTransp,
            TextureWrapMode wrapU, TextureWrapMode wrapV)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            TextureImporterType targetType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != targetType) { importer.textureType = targetType; dirty = true; }
            if (!normalMap && importer.sRGBTexture != srgb) { importer.sRGBTexture = srgb; dirty = true; }
            if (importer.alphaIsTransparency != alphaTransp) { importer.alphaIsTransparency = alphaTransp; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (importer.mipmapEnabled != true) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; dirty = true; }
            if (importer.wrapModeU != wrapU) { importer.wrapModeU = wrapU; dirty = true; }
            if (importer.wrapModeV != wrapV) { importer.wrapModeV = wrapV; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void UpgradeSurfaceMaterials(Texture2D microGrain, Texture2D crystalNormal)
        {
            foreach (string id in AllTerrainIds)
            {
                Material floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/Mat_Terrain_{id}.mat");
                ApplyMicroDetail(floorMat, microGrain, detailStrength: 0.085f, detailBumpStrength: 0.48f, bumpScale: 1.32f, specStrengthBoost: 0.06f);
            }

            // Volcanic stonework & bronze
            ApplyMicroDetail(AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/VolcanicRuins/Materials/Mat_Volcanic_ObsidianCarved_HD.mat"),
                microGrain, detailStrength: 0.095f, detailBumpStrength: 0.56f, bumpScale: 1.42f, specStrengthBoost: 0.06f);
            ApplyMicroDetail(AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/VolcanicRuins/Materials/Mat_Volcanic_ForgedBronze_HD.mat"),
                microGrain, detailStrength: 0.075f, detailBumpStrength: 0.44f, bumpScale: 1.32f, specStrengthBoost: 0.08f);

            // Magma river floor around Volcanic Ruins gets detailed mineral crust relief
            Material magmaRiver = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/VolcanicRuins/Materials/Mat_Volcanic_MagmaRiver_HD.mat");
            if (magmaRiver != null)
            {
                if (magmaRiver.HasProperty("_BumpMap") && crystalNormal != null)
                    magmaRiver.SetTexture("_BumpMap", crystalNormal);
                if (magmaRiver.HasProperty("_BumpScale"))
                    magmaRiver.SetFloat("_BumpScale", 0.72f);
                ApplyMicroDetail(magmaRiver, microGrain, detailStrength: 0.14f, detailBumpStrength: 0.58f, bumpScale: 0.72f, specStrengthBoost: 0.14f);
            }

            // All biome materials
            string[] biomeMatGuids = AssetDatabase.FindAssets("t:Material", new[] { BiomeMatRoot });
            foreach (string guid in biomeMatGuids)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null && mat.shader != null && mat.shader.name == "AAOH/ArenaSurface")
                {
                    bool isMetal = mat.name.Contains("Bronze") || mat.name.Contains("Gold") || mat.name.Contains("Steel");
                    ApplyMicroDetail(mat, microGrain, detailStrength: isMetal ? 0.075f : 0.095f,
                        detailBumpStrength: isMetal ? 0.42f : 0.54f,
                        bumpScale: isMetal ? 1.32f : 1.40f,
                        specStrengthBoost: isMetal ? 0.08f : 0.05f);
                }
            }
        }

        private static void ApplyMicroDetail(
            Material mat, Texture2D microGrain,
            float detailStrength, float detailBumpStrength, float bumpScale, float specStrengthBoost)
        {
            if (mat == null || mat.shader == null || mat.shader.name != "AAOH/ArenaSurface") return;

            if (mat.HasProperty("_DetailMap")) mat.SetTexture("_DetailMap", microGrain);
            if (mat.HasProperty("_DetailBumpStrength")) mat.SetFloat("_DetailBumpStrength", detailBumpStrength);
            if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", Mathf.Max(mat.GetFloat("_DetailStrength"), detailStrength));
            if (mat.HasProperty("_DetailScale")) mat.SetFloat("_DetailScale", Mathf.Max(mat.GetFloat("_DetailScale"), 7.0f));
            if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null && mat.HasProperty("_BumpScale"))
                mat.SetFloat("_BumpScale", Mathf.Max(mat.GetFloat("_BumpScale"), bumpScale));
            if (mat.HasProperty("_SpecStrength"))
                mat.SetFloat("_SpecStrength", Mathf.Clamp(mat.GetFloat("_SpecStrength") + specStrengthBoost, 0.25f, 0.98f));

            EditorUtility.SetDirty(mat);
        }

        private static void UpgradeCrystalMaterials(
            Texture2D crystalAlbedo, Texture2D crystalNormal, Texture2D crystalEmit, Texture2D microGrain)
        {
            var crystalPaths = new List<string>
            {
                $"{PrefabMatsRoot}/Mat_Volcanic_EmberCrystal_HD.mat",
                $"{PrefabMatsRoot}/Mat_AncientBasin_MagmaCrystal.mat",
            };
            foreach (string id in AllTerrainIds)
            {
                if (id == "VOLCANIC_RUINS") continue;
                crystalPaths.Add($"{PrefabMatsRoot}/Mat_ArenaCrystal_{id}.mat");
            }

            foreach (string path in crystalPaths)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                Color emitCol = mat.HasProperty("_EmitColor") ? mat.GetColor("_EmitColor") : Color.cyan;
                Color deepGemBase = Color.Lerp(emitCol * 0.52f, new Color(0.18f, 0.24f, 0.30f, 1f), 0.35f);
                deepGemBase.a = 1f;

                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", crystalAlbedo);
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", crystalNormal);
                if (mat.HasProperty("_EmitMap")) mat.SetTexture("_EmitMap", crystalEmit);
                if (mat.HasProperty("_DetailMap")) mat.SetTexture("_DetailMap", microGrain);

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", deepGemBase);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.25f);
                if (mat.HasProperty("_DetailBumpStrength")) mat.SetFloat("_DetailBumpStrength", 0.38f);
                if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", 0.08f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
                if (mat.HasProperty("_SpecStrength")) mat.SetFloat("_SpecStrength", 0.96f);
                if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.92f);
                if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 2.4f);
                if (mat.HasProperty("_EmitStrength")) mat.SetFloat("_EmitStrength", 2.35f);
                if (mat.HasProperty("_AmbientBoost")) mat.SetFloat("_AmbientBoost", 0.16f);

                EditorUtility.SetDirty(mat);
            }
        }

        private static void UpgradeFluidAndFireMaterials(Texture2D turbulentFire, Texture2D realWater, Texture2D moltenLava)
        {
            // Volcanic Ruins fluid & flame materials
            ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_Volcanic_BrazierFlame_HD.mat", turbulentFire, 1.0f, 1.0f, 0.82f, useAlphaBlend: false);
            ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_Volcanic_LavaCascade_HD.mat", moltenLava, 4.0f, 1.0f, 1.45f, useAlphaBlend: true);

            // Ancient Basin dual fire/magma overrides
            ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_AncientBasin_UrnFlameE.mat", turbulentFire, 1.0f, 1.0f, 0.82f, useAlphaBlend: false);
            ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_AncientBasin_MagmaFall.mat", moltenLava, 4.0f, 1.0f, 1.40f, useAlphaBlend: true);

            foreach (string id in AllTerrainIds)
            {
                if (id == "VOLCANIC_RUINS") continue;

                // Fires / Urn flames
                ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_ArenaFlame_{id}.mat", turbulentFire, 1.0f, 1.0f, 0.78f, useAlphaBlend: false);

                // Waterfalls / Cascades / Plasma Falls
                ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_ArenaFlow_{id}.mat", realWater, 2.0f, 1.0f, 0.96f, useAlphaBlend: true);

                // Water Moats vs Void Singularity Vortex
                if (id == "NULL_NEXUS")
                {
                    ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_ArenaMoat_{id}.mat", turbulentFire, 0.0f, 0.45f, 1.25f, useAlphaBlend: false);
                }
                else
                {
                    ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_ArenaMoat_{id}.mat", realWater, 3.0f, 1.0f, 0.96f, useAlphaBlend: true);
                }

                // Sky Rays / Aurora / Banners keep variant 0 + soft fluid turbulence
                ConfigureFlowVariant($"{PrefabMatsRoot}/Mat_ArenaRays_{id}.mat", turbulentFire, 0.0f, 0.45f, 0.96f, useAlphaBlend: null);
            }
        }

        private static void ConfigureFlowVariant(string matPath, Texture2D flowTex, float variant, float strength, float alphaGain, bool? useAlphaBlend)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null || flowTex == null) return;

            if (mat.HasProperty("_FlowTex")) mat.SetTexture("_FlowTex", flowTex);
            if (mat.HasProperty("_FlowTexStrength")) mat.SetFloat("_FlowTexStrength", strength);
            if (mat.HasProperty("_FxVariant")) mat.SetFloat("_FxVariant", variant);
            if (mat.HasProperty("_AlphaGain")) mat.SetFloat("_AlphaGain", alphaGain);
            if (useAlphaBlend.HasValue)
            {
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)(useAlphaBlend.Value ? BlendMode.OneMinusSrcAlpha : BlendMode.One));
            }

            EditorUtility.SetDirty(mat);
        }

        private static void UpgradeLightningMaterial(Texture2D lightningCore)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{PrefabMatsRoot}/Mat_ArenaLightningBolt.mat");
            if (mat == null || lightningCore == null) return;

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", lightningCore);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", lightningCore);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.88f, 0.96f, 1.0f, 1f));
            EditorUtility.SetDirty(mat);
        }

        private static Dictionary<ParticleStyle, Material> EnsureRealisticParticleMaterials()
        {
            var dict = new Dictionary<ParticleStyle, Material>
            {
                { ParticleStyle.EmberSpark, CreateOrUpdateParticleMat($"{BiomeMatRoot}/Mat_Particle_EmberSpark_HD.mat", LoadFxTex("Tex_Particle_EmberSpark_HD.png"), additive: true) },
                { ParticleStyle.SnowCrystal, CreateOrUpdateParticleMat($"{BiomeMatRoot}/Mat_Particle_SnowCrystal_HD.mat", LoadFxTex("Tex_Particle_SnowCrystal_HD.png"), additive: true) },
                { ParticleStyle.StreakDrop, CreateOrUpdateParticleMat($"{BiomeMatRoot}/Mat_Particle_StreakDrop_HD.mat", LoadFxTex("Tex_Particle_StreakDrop_HD.png"), additive: true) },
                { ParticleStyle.SmokeWisp, CreateOrUpdateParticleMat($"{BiomeMatRoot}/Mat_Particle_SmokeWisp_HD.mat", LoadFxTex("Tex_Particle_SmokeWisp_HD.png"), additive: false) },
            };
            return dict;
        }

        private static Material CreateOrUpdateParticleMat(string matPath, Texture2D tex, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", 0);
            if (additive)
            {
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_BLENDMODE_ADD");
            }
            else
            {
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_BLENDMODE_ADD");
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void UpgradePrefabParticlesAndRenderers(Dictionary<ParticleStyle, Material> particleMats)
        {
            foreach (string id in AllTerrainIds)
            {
                string prefabPath = $"{TerrainsArtRoot}/Prefab_Terrain_{id}.prefab";
                if (!File.Exists(prefabPath)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    bool modified = false;
                    ParticleStyle ambientStyle = AmbientParticleByTerrain.TryGetValue(id, out var st) ? st : ParticleStyle.EmberSpark;

                    foreach (ParticleSystemRenderer psr in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        string goName = psr.gameObject.name;
                        ParticleStyle chosen;
                        if (goName.Contains("BrazierEmbers") || goName.Contains("UrnEmbers"))
                        {
                            chosen = ParticleStyle.EmberSpark;
                        }
                        else if (goName.Contains("Splash") || goName.Contains("Waterfall"))
                        {
                            chosen = id == "VOLCANIC_RUINS" ? ParticleStyle.EmberSpark : ParticleStyle.StreakDrop;
                        }
                        else
                        {
                            chosen = ambientStyle;
                        }

                        if (particleMats.TryGetValue(chosen, out Material targetMat) && targetMat != null)
                        {
                            psr.sharedMaterial = targetMat;
                            modified = true;
                        }
                    }

                    if (modified)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static Texture2D LoadFxTex(string fileName)
        {
            string full = $"{FxTexRoot}/{fileName}";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(full);
            if (tex == null)
            {
                Debug.LogWarning($"[AAOHUltraRealisticUpgrader] Missing FX texture: {full}");
            }
            return tex;
        }
    }
}
