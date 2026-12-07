using System.Collections.Generic;
using System.IO;
using AAOH.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Generates mobile URP elemental VFX prefabs (Fire, WaterIce, ElectricWind, Holy, DarkGambit
    /// plus Impact/Shield/Heal/Status bursts) and lightweight 3D perimeter prop arenas for all 10 TerrainSOs.
    /// Shared SRP-Batcher/Instanced materials keep draw calls minimal within mobile frame budgets.
    /// </summary>
    public static class AAOHVfxAndTerrainBuilder
    {
        public const string VfxFolder = "Assets/_AAOH/Prefabs/VFX";
        public const string VfxMaterialsFolder = VfxFolder + "/Materials";
        public const string VfxTexturesFolder = VfxFolder + "/Textures";
        public const string TerrainsPrefabFolder = "Assets/_AAOH/Prefabs/Terrains";
        public const string TerrainsMaterialsFolder = TerrainsPrefabFolder + "/Materials";
        public const string TerrainsMeshesFolder = TerrainsPrefabFolder + "/Meshes";

        private const string ParticleGlowTexPath = VfxTexturesFolder + "/Tex_ParticleGlow.png";
        private const string ParticleMaterialPath = VfxMaterialsFolder + "/Mat_AAOH_ParticleGlow.mat";
        private const string CoreOrbMaterialPath = VfxMaterialsFolder + "/Mat_AAOH_VfxCore.mat";
        private const string ArenaObsidianMatPath = TerrainsMaterialsFolder + "/Mat_ArenaObsidianBase.mat";
        private const string ArenaBronzeMatPath = TerrainsMaterialsFolder + "/Mat_ArenaBronzeTrim.mat";

        public readonly struct VfxAssetSet
        {
            public readonly GameObject Fire;
            public readonly GameObject WaterIce;
            public readonly GameObject ElectricWind;
            public readonly GameObject Holy;
            public readonly GameObject DarkGambit;
            public readonly GameObject StandardImpact;
            public readonly GameObject CriticalImpact;
            public readonly GameObject ShieldBlock;
            public readonly GameObject HealBurst;
            public readonly GameObject StatusPulse;

            public VfxAssetSet(
                GameObject fire,
                GameObject waterIce,
                GameObject electricWind,
                GameObject holy,
                GameObject darkGambit,
                GameObject standardImpact,
                GameObject criticalImpact,
                GameObject shieldBlock,
                GameObject healBurst,
                GameObject statusPulse)
            {
                Fire = fire;
                WaterIce = waterIce;
                ElectricWind = electricWind;
                Holy = holy;
                DarkGambit = darkGambit;
                StandardImpact = standardImpact;
                CriticalImpact = criticalImpact;
                ShieldBlock = shieldBlock;
                HealBurst = healBurst;
                StatusPulse = statusPulse;
            }
        }

        [MenuItem("AAOH/Phase 5/Build Elemental VFX & 3D Terrain Prefabs", priority = 42)]
        public static void BuildFromMenu()
        {
            EnsureAllVfxAndTerrainPrefabs();
        }

        public static VfxAssetSet EnsureAllVfxAndTerrainPrefabs()
        {
            EnsureFolders();

            Texture2D glowTex = EnsureParticleGlowTexture();
            Material particleMat = EnsureParticleMaterial(glowTex);
            Material coreMat = EnsureUnlitCoreMaterial();

            GameObject fire = EnsureElementalVfxPrefab(
                "VFX_Element_Fire", new Color(1.0f, 0.36f, 0.08f, 1f), new Color(1.0f, 0.78f, 0.22f, 1f),
                particleMat, coreMat, maxParticles: 24, coreScale: 0.20f, burstSpeed: 1.4f, particleSize: 0.22f, gravity: -0.35f);

            GameObject waterIce = EnsureElementalVfxPrefab(
                "VFX_Element_WaterIce", new Color(0.14f, 0.76f, 1.0f, 1f), new Color(0.84f, 0.96f, 1.0f, 1f),
                particleMat, coreMat, maxParticles: 24, coreScale: 0.20f, burstSpeed: 1.2f, particleSize: 0.20f, gravity: 0.15f);

            GameObject electricWind = EnsureElementalVfxPrefab(
                "VFX_Element_ElectricWind", new Color(0.28f, 0.94f, 1.0f, 1f), new Color(0.70f, 0.45f, 1.0f, 1f),
                particleMat, coreMat, maxParticles: 24, coreScale: 0.18f, burstSpeed: 2.3f, particleSize: 0.16f, gravity: 0.0f);

            GameObject holy = EnsureElementalVfxPrefab(
                "VFX_Element_Holy", new Color(1.0f, 0.86f, 0.35f, 1f), new Color(0.95f, 1.0f, 0.85f, 1f),
                particleMat, coreMat, maxParticles: 20, coreScale: 0.21f, burstSpeed: 0.9f, particleSize: 0.21f, gravity: -0.25f);

            GameObject darkGambit = EnsureElementalVfxPrefab(
                "VFX_Element_DarkGambit", new Color(0.62f, 0.24f, 0.96f, 1f), new Color(0.96f, 0.22f, 0.56f, 1f),
                particleMat, coreMat, maxParticles: 22, coreScale: 0.19f, burstSpeed: 1.3f, particleSize: 0.20f, gravity: -0.10f);

            GameObject stdImpact = EnsureBurstVfxPrefab(
                "VFX_Impact_Standard", new Color(1.0f, 0.65f, 0.30f, 1f), particleMat, burstCount: 16, speed: 2.2f, size: 0.22f, radius: 0.08f);
            GameObject critImpact = EnsureBurstVfxPrefab(
                "VFX_Impact_Critical", new Color(1.0f, 0.90f, 0.25f, 1f), particleMat, burstCount: 24, speed: 3.1f, size: 0.30f, radius: 0.14f);
            GameObject shieldBlock = EnsureBurstVfxPrefab(
                "VFX_Shield_Block", new Color(0.96f, 0.54f, 0.16f, 1f), particleMat, burstCount: 18, speed: 1.5f, size: 0.26f, radius: 0.38f);
            GameObject healBurst = EnsureBurstVfxPrefab(
                "VFX_Heal_Burst", new Color(0.28f, 0.95f, 0.52f, 1f), particleMat, burstCount: 18, speed: 1.1f, size: 0.22f, radius: 0.32f, upwardBias: 1.1f);
            GameObject statusPulse = EnsureBurstVfxPrefab(
                "VFX_Status_Pulse", new Color(0.45f, 0.85f, 1.0f, 1f), particleMat, burstCount: 14, speed: 0.9f, size: 0.18f, radius: 0.28f, upwardBias: 0.6f);

            EnsureAllTerrainPrefabs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AAOH VFX & Terrains] Built 5 elemental VFX, 5 event VFX, and 10 lightweight URP terrain prefabs.");

            return new VfxAssetSet(
                fire, waterIce, electricWind, holy, darkGambit,
                stdImpact, critImpact, shieldBlock, healBurst, statusPulse);
        }

        private static GameObject EnsureElementalVfxPrefab(
            string prefabName,
            Color primaryColor,
            Color secondaryColor,
            Material particleMat,
            Material coreMat,
            int maxParticles,
            float coreScale,
            float burstSpeed,
            float particleSize,
            float gravity)
        {
            string path = $"{VfxFolder}/{prefabName}.prefab";
            var root = new GameObject(prefabName);

            // Core glowing orb (shared URP Unlit material, MPB tint compatible)
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "CoreOrb";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * coreScale;
            RemoveCollider(core);
            var coreRenderer = core.GetComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            ConfigureLightweightRenderer(coreRenderer);

            // Lightweight GPU ParticleSystem (<= 24 particles, zero shadow overhead)
            var fxGo = new GameObject("Particles", typeof(ParticleSystem));
            fxGo.transform.SetParent(root.transform, false);
            var ps = fxGo.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.7f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 0.35f;
            main.startSpeed = burstSpeed;
            main.startSize = particleSize;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(primaryColor, secondaryColor);

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(primaryColor, 0f), new GradientColorKey(secondaryColor, 0.7f), new GradientColorKey(secondaryColor, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = grad;

            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = particleMat;
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            ConfigureLightweightRenderer(psRenderer);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject EnsureBurstVfxPrefab(
            string prefabName,
            Color baseColor,
            Material particleMat,
            int burstCount,
            float speed,
            float size,
            float radius,
            float upwardBias = 0.25f)
        {
            string path = $"{VfxFolder}/{prefabName}.prefab";
            var root = new GameObject(prefabName, typeof(ParticleSystem));
            var ps = root.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 0.65f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = 0.45f;
            main.startSpeed = speed;
            main.startSize = size;
            main.maxParticles = burstCount;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = baseColor;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(upwardBias);

            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = particleMat;
            ConfigureLightweightRenderer(psRenderer);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void EnsureAllTerrainPrefabs()
        {
            Mesh obsidianBaseMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_ArenaObsidianBase.asset",
                new[]
                {
                    new Vector2(1.56f, -0.19f),
                    new Vector2(1.98f, -0.19f),
                    new Vector2(2.00f, -0.125f),
                    new Vector2(1.91f, -0.105f),
                    new Vector2(1.91f, -0.045f),
                    new Vector2(1.85f, -0.015f),
                    new Vector2(1.66f, 0.005f),
                    new Vector2(1.56f, 0.005f)
                },
                angularSegments: 48,
                flatFacets: false);

            Mesh bronzeRimMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_ArenaBevelRim.asset",
                new[]
                {
                    new Vector2(1.65f, -0.02f),
                    new Vector2(1.76f, -0.062f),
                    new Vector2(1.88f, -0.045f),
                    new Vector2(1.84f, 0.045f),
                    new Vector2(1.72f, 0.068f),
                    new Vector2(1.65f, 0.042f)
                },
                angularSegments: 48,
                flatFacets: false);

            Mesh energyInlayMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_ArenaEnergyInlay.asset",
                new[]
                {
                    new Vector2(1.56f, 0.002f),
                    new Vector2(1.652f, 0.002f),
                    new Vector2(1.652f, 0.017f),
                    new Vector2(1.575f, 0.017f)
                },
                angularSegments: 48,
                flatFacets: false);

            Mesh pillarPlinthMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_OctagonPlinth.asset",
                new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0.22f, 0f),
                    new Vector2(0.21f, 0.085f),
                    new Vector2(0.145f, 0.14f),
                    new Vector2(0f, 0.14f)
                },
                angularSegments: 8,
                flatFacets: true);

            Mesh pillarColumnMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_OctagonColumn.asset",
                new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0.118f, 0f),
                    new Vector2(0.102f, 0.84f),
                    new Vector2(0.136f, 0.93f),
                    new Vector2(0.148f, 1.0f),
                    new Vector2(0f, 1.0f)
                },
                angularSegments: 8,
                flatFacets: true);

            Mesh brazierCupMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_BronzeBrazierCup.asset",
                new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0.095f, 0f),
                    new Vector2(0.17f, 0.078f),
                    new Vector2(0.135f, 0.098f),
                    new Vector2(0.078f, 0.045f),
                    new Vector2(0f, 0.045f)
                },
                angularSegments: 8,
                flatFacets: true);

            Mesh crystalMesh = EnsureLatheMeshAsset(
                $"{TerrainsMeshesFolder}/Mesh_FacetedCrystal.asset",
                new[]
                {
                    new Vector2(0f, -0.135f),
                    new Vector2(0.088f, -0.02f),
                    new Vector2(0.096f, 0.038f),
                    new Vector2(0f, 0.175f)
                },
                angularSegments: 6,
                flatFacets: true);

            Material obsidianMat = EnsurePbrMaterial(
                ArenaObsidianMatPath,
                new Color(0.09f, 0.11f, 0.16f, 1f),
                metallic: 0.18f,
                smoothness: 0.44f);

            Material bronzeMat = EnsurePbrMaterial(
                ArenaBronzeMatPath,
                new Color(0.77f, 0.57f, 0.25f, 1f),
                metallic: 0.78f,
                smoothness: 0.66f);

            string[] terrainGuids = AssetDatabase.FindAssets("t:TerrainSO", new[] { "Assets/_AAOH/DataAssets/Terrains" });
            for (int i = 0; i < terrainGuids.Length; i++)
            {
                TerrainSO terrain = AssetDatabase.LoadAssetAtPath<TerrainSO>(AssetDatabase.GUIDToAssetPath(terrainGuids[i]));
                if (terrain == null)
                {
                    continue;
                }

                string prefabPath = $"{TerrainsPrefabFolder}/Prefab_Terrain_{terrain.TerrainId}.prefab";
                Material propMat = EnsureTerrainPropMaterial($"{TerrainsMaterialsFolder}/Mat_Props_{terrain.TerrainId}.mat", terrain.AmbientColor);
                Material crystalMat = EnsureEmissiveCrystalMaterial($"{TerrainsMaterialsFolder}/Mat_Crystal_{terrain.TerrainId}.mat", terrain.AmbientColor);
                Material groundMat = terrain.GroundMaterial ?? propMat;

                var root = new GameObject($"Prefab_Terrain_{terrain.TerrainId}");

                // 1. Inner rune floor disc
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                floor.name = "ArenaFloorDisc";
                floor.transform.SetParent(root.transform, false);
                floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(3.36f, 0.06f, 3.36f);
                RemoveCollider(floor);
                var floorRenderer = floor.GetComponent<MeshRenderer>();
                floorRenderer.sharedMaterial = groundMat;
                ConfigureLightweightRenderer(floorRenderer);

                // 2. Stepped dark obsidian architectural stadium plinth & glowing inlay + beveled antique bronze rim
                CreateStaticMeshChild("ArenaObsidianBase", root.transform, obsidianBaseMesh, obsidianMat);
                CreateStaticMeshChild("ArenaEnergyInlay", root.transform, energyInlayMesh, crystalMat);
                CreateStaticMeshChild("ArenaBronzeRim", root.transform, bronzeRimMesh, bronzeMat);

                // 3. Cardinal bronze keystone clasps anchoring North/South/East/West directions cleanly
                Vector3[] claspOffsets =
                {
                    new Vector3(0f, 0.044f, 1.78f),
                    new Vector3(0f, 0.044f, -1.78f),
                    new Vector3(1.78f, 0.044f, 0f),
                    new Vector3(-1.78f, 0.044f, 0f)
                };
                float[] claspYaws = { 0f, 0f, 90f, 90f };
                string[] claspNames = { "RimClasp_North", "RimClasp_South", "RimClasp_East", "RimClasp_West" };
                for (int c = 0; c < 4; c++)
                {
                    GameObject clasp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    clasp.name = claspNames[c];
                    clasp.transform.SetParent(root.transform, false);
                    clasp.transform.localPosition = claspOffsets[c];
                    clasp.transform.localRotation = Quaternion.Euler(0f, claspYaws[c], 0f);
                    clasp.transform.localScale = new Vector3(0.28f, 0.056f, 0.16f);
                    RemoveCollider(clasp);
                    var claspRenderer = clasp.GetComponent<MeshRenderer>();
                    claspRenderer.sharedMaterial = bronzeMat;
                    ConfigureLightweightRenderer(claspRenderer);
                }

                // 4. Four sculpted perimeter corner columns on obsidian plinths, topped with bronze braziers & glowing crystals
                float[] xs = { -1.36f, 1.36f, -1.26f, 1.26f };
                float[] zs = { -0.98f, -0.98f, 1.15f, 1.15f };
                float columnHeight = terrain.FavoredElement == CombatElement.Light || terrain.FavoredElement == CombatElement.Wind ? 0.68f : 0.56f;

                for (int p = 0; p < 4; p++)
                {
                    float px = xs[p];
                    float pz = zs[p];
                    Quaternion cornerYaw = Quaternion.Euler(0f, 22.5f + 45f * p, 0f);

                    GameObject plinth = CreateStaticMeshChild($"PillarPlinth_{p + 1}", root.transform, pillarPlinthMesh, obsidianMat);
                    plinth.transform.localPosition = new Vector3(px, 0.005f, pz);
                    plinth.transform.localRotation = cornerYaw;

                    GameObject pillar = CreateStaticMeshChild($"CornerPillar_{p + 1}", root.transform, pillarColumnMesh, propMat);
                    pillar.transform.localPosition = new Vector3(px, 0.145f, pz);
                    pillar.transform.localRotation = cornerYaw;
                    pillar.transform.localScale = new Vector3(1f, columnHeight, 1f);

                    float topY = 0.145f + columnHeight;
                    GameObject brazier = CreateStaticMeshChild($"PillarBrazier_{p + 1}", root.transform, brazierCupMesh, bronzeMat);
                    brazier.transform.localPosition = new Vector3(px, topY, pz);
                    brazier.transform.localRotation = cornerYaw;

                    GameObject cap = CreateStaticMeshChild($"PillarCrown_{p + 1}", root.transform, crystalMesh, crystalMat);
                    cap.transform.localPosition = new Vector3(px, topY + 0.195f, pz);
                    cap.transform.localRotation = Quaternion.Euler(0f, 30f * (p + 1), 0f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
            }
        }

        private static Texture2D EnsureParticleGlowTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleGlowTexPath);
            if (existing != null)
            {
                return existing;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float r2 = dx * dx + dy * dy;
                    float alpha = Mathf.Clamp01(Mathf.Exp(-r2 * 4.2f) * (1f - Mathf.Clamp01(r2)));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(ParticleGlowTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(ParticleGlowTexPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(ParticleGlowTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleGlowTexPath);
        }

        private static Material EnsureParticleMaterial(Texture2D glowTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ParticleMaterialPath);
            }

            mat.SetTexture("_BaseMap", glowTex);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 2f);   // Additive
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureUnlitCoreMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(CoreOrbMaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, CoreOrbMaterialPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureTerrainPropMaterial(string matPath, Color accentColor)
        {
            Color tinted = Color.Lerp(new Color(0.16f, 0.19f, 0.25f, 1f), accentColor, 0.42f);
            return EnsurePbrMaterial(matPath, tinted, metallic: 0.18f, smoothness: 0.38f);
        }

        private static Material EnsureEmissiveCrystalMaterial(string matPath, Color accentColor)
        {
            Color.RGBToHSV(accentColor, out float h, out float s, out float v);
            if (s < 0.22f)
            {
                // Low-saturation stone/neutral arenas get rich arcane cyan-teal crystal accents instead of flat white.
                accentColor = new Color(0.24f, 0.72f, 0.96f, 1f);
            }
            else
            {
                accentColor = Color.HSVToRGB(h, Mathf.Max(s, 0.78f), Mathf.Clamp(Mathf.Max(v, 0.85f), 0f, 1f));
            }

            Color baseCol = Color.Lerp(accentColor, Color.white, 0.12f);
            baseCol.a = 1f;
            Material mat = EnsurePbrMaterial(matPath, baseCol, metallic: 0.12f, smoothness: 0.90f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty("_EmissionColor"))
            {
                Color emission = accentColor * 0.92f;
                emission.a = 1f;
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsurePbrMaterial(string matPath, Color baseColor, float metallic, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateStaticMeshChild(string childName, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(childName, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            ConfigureLightweightRenderer(renderer);
            return go;
        }

        private static Mesh EnsureLatheMeshAsset(string meshPath, Vector2[] ccwProfile, int angularSegments, bool flatFacets)
        {
            Mesh built = BuildLatheMesh(ccwProfile, angularSegments, flatFacets);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, meshPath);
                return built;
            }

            existing.Clear();
            existing.vertices = built.vertices;
            existing.triangles = built.triangles;
            existing.normals = built.normals;
            existing.uv = built.uv;
            existing.RecalculateBounds();
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Mesh BuildLatheMesh(Vector2[] ccwProfile, int angularSegments, bool flatFacets)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float dTheta = (Mathf.PI * 2f) / angularSegments;
            int n = ccwProfile.Length;

            for (int k = 0; k < n; k++)
            {
                Vector2 p0 = ccwProfile[k];
                Vector2 p1 = ccwProfile[(k + 1) % n];
                Vector2 edge = p1 - p0;
                if (edge.sqrMagnitude < 1e-8f)
                {
                    continue;
                }

                // Profile wound CCW in (r, y) yields outward normal (dy, -dr) around +Y axis.
                Vector2 outProfileNorm = new Vector2(edge.y, -edge.x).normalized;
                float v0 = (float)k / n;
                float v1 = (float)(k + 1) / n;

                if (flatFacets)
                {
                    for (int s = 0; s < angularSegments; s++)
                    {
                        float t0 = s * dTheta;
                        float t1 = (s + 1) * dTheta;
                        float tMid = (t0 + t1) * 0.5f;

                        Vector3 facetNorm = new Vector3(
                            Mathf.Cos(tMid) * outProfileNorm.x,
                            outProfileNorm.y,
                            Mathf.Sin(tMid) * outProfileNorm.x).normalized;

                        float c0 = Mathf.Cos(t0);
                        float s0 = Mathf.Sin(t0);
                        float c1 = Mathf.Cos(t1);
                        float s1 = Mathf.Sin(t1);

                        Vector3 a = new Vector3(p0.x * c0, p0.y, p0.x * s0);
                        Vector3 b = new Vector3(p1.x * c0, p1.y, p1.x * s0);
                        Vector3 c = new Vector3(p0.x * c1, p0.y, p0.x * s1);
                        Vector3 d = new Vector3(p1.x * c1, p1.y, p1.x * s1);

                        float u0 = (float)s / angularSegments;
                        float u1 = (float)(s + 1) / angularSegments;

                        int baseIdx = verts.Count;
                        verts.Add(a); norms.Add(facetNorm); uvs.Add(new Vector2(u0, v0));
                        verts.Add(b); norms.Add(facetNorm); uvs.Add(new Vector2(u0, v1));
                        verts.Add(c); norms.Add(facetNorm); uvs.Add(new Vector2(u1, v0));
                        verts.Add(d); norms.Add(facetNorm); uvs.Add(new Vector2(u1, v1));

                        if (p0.x > 0.0001f)
                        {
                            tris.Add(baseIdx);
                            tris.Add(baseIdx + 1);
                            tris.Add(baseIdx + 2);
                        }
                        if (p1.x > 0.0001f)
                        {
                            tris.Add(baseIdx + 1);
                            tris.Add(baseIdx + 3);
                            tris.Add(baseIdx + 2);
                        }
                    }
                }
                else
                {
                    int ringStart = verts.Count;
                    for (int s = 0; s <= angularSegments; s++)
                    {
                        float t = s * dTheta;
                        float ct = Mathf.Cos(t);
                        float st = Mathf.Sin(t);
                        float u = (float)s / angularSegments;

                        Vector3 ringNorm = new Vector3(ct * outProfileNorm.x, outProfileNorm.y, st * outProfileNorm.x).normalized;

                        verts.Add(new Vector3(p0.x * ct, p0.y, p0.x * st));
                        norms.Add(ringNorm);
                        uvs.Add(new Vector2(u, v0));

                        verts.Add(new Vector3(p1.x * ct, p1.y, p1.x * st));
                        norms.Add(ringNorm);
                        uvs.Add(new Vector2(u, v1));
                    }

                    for (int s = 0; s < angularSegments; s++)
                    {
                        int col0 = ringStart + s * 2;
                        int col1 = col0 + 2;

                        if (p0.x > 0.0001f)
                        {
                            tris.Add(col0);
                            tris.Add(col0 + 1);
                            tris.Add(col1);
                        }
                        if (p1.x > 0.0001f)
                        {
                            tris.Add(col0 + 1);
                            tris.Add(col1 + 1);
                            tris.Add(col1);
                        }
                    }
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void ConfigureLightweightRenderer(Renderer r)
        {
            if (r == null) return;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                Object.DestroyImmediate(c);
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "Prefabs");
            EnsureFolder("Assets/_AAOH/Prefabs", "VFX");
            EnsureFolder(VfxFolder, "Materials");
            EnsureFolder(VfxFolder, "Textures");
            EnsureFolder("Assets/_AAOH/Prefabs", "Terrains");
            EnsureFolder(TerrainsPrefabFolder, "Materials");
            EnsureFolder(TerrainsPrefabFolder, "Meshes");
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
