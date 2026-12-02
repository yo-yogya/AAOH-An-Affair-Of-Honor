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

        private const string ParticleGlowTexPath = VfxTexturesFolder + "/Tex_ParticleGlow.png";
        private const string ParticleMaterialPath = VfxMaterialsFolder + "/Mat_AAOH_ParticleGlow.mat";
        private const string CoreOrbMaterialPath = VfxMaterialsFolder + "/Mat_AAOH_VfxCore.mat";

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
                Material groundMat = terrain.GroundMaterial ?? propMat;

                var root = new GameObject($"Prefab_Terrain_{terrain.TerrainId}");

                // Arena rune floor disc matching ArenaTabletopPlatform footprint
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                floor.name = "ArenaFloorDisc";
                floor.transform.SetParent(root.transform, false);
                floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(3.4f, 0.06f, 3.4f);
                RemoveCollider(floor);
                var floorRenderer = floor.GetComponent<MeshRenderer>();
                floorRenderer.sharedMaterial = groundMat;
                ConfigureLightweightRenderer(floorRenderer);

                // 4 lightweight perimeter corner pillars (outside center duel lane so OpponentHitbox sightline stays clear)
                float[] xs = { -1.32f, 1.32f, -1.24f, 1.24f };
                float[] zs = { -0.95f, -0.95f, 1.12f, 1.12f };
                float heightScale = terrain.FavoredElement == CombatElement.Light || terrain.FavoredElement == CombatElement.Wind ? 0.56f : 0.44f;

                for (int p = 0; p < 4; p++)
                {
                    GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pillar.name = $"CornerPillar_{p + 1}";
                    pillar.transform.SetParent(root.transform, false);
                    pillar.transform.localPosition = new Vector3(xs[p], heightScale * 0.5f, zs[p]);
                    pillar.transform.localRotation = Quaternion.Euler(0f, 45f * (p + 1), 0f);
                    pillar.transform.localScale = new Vector3(0.18f, heightScale, 0.18f);
                    RemoveCollider(pillar);
                    var r = pillar.GetComponent<MeshRenderer>();
                    r.sharedMaterial = propMat;
                    ConfigureLightweightRenderer(r);

                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cap.name = $"PillarCrown_{p + 1}";
                    cap.transform.SetParent(root.transform, false);
                    cap.transform.localPosition = new Vector3(xs[p], heightScale + 0.12f, zs[p]);
                    cap.transform.localScale = Vector3.one * 0.13f;
                    RemoveCollider(cap);
                    var cr = cap.GetComponent<MeshRenderer>();
                    cr.sharedMaterial = propMat;
                    ConfigureLightweightRenderer(cr);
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
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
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
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            Color tinted = Color.Lerp(new Color(0.22f, 0.24f, 0.28f, 1f), accentColor, 0.55f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tinted);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tinted);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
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
