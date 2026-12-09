using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Creates bespoke URP materials (AAOH/ArenaSurface, AAOH/ArenaFlowFx, AAOH/ArenaSkyDome),
    /// crisp particle textures, ambient ParticleSystems, and shadowless local PointLights for all 10 arenas.
    /// </summary>
    public static class AAOHRoyalArenaEffectsFactory
    {
        public const string TerrainsRoot = "Assets/_AAOH/Prefabs/Terrains";
        public const string MaterialsFolder = TerrainsRoot + "/Materials";
        public const string TexturesFolder = TerrainsRoot + "/Textures";
        public const string ArtTerrainsFolder = "Assets/_AAOH/Art/Terrains";

        public readonly struct SharedTrimPalette
        {
            public readonly Texture2D StoneGrainTex;
            public readonly Material Obsidian;
            public readonly Material Gold;
            public readonly Material IvoryMarble;
            public readonly Material Sandstone;
            public readonly Material TempleStone;
            public readonly Material WroughtIron;
            public readonly Material SilverTitanium;
            public readonly Material CopperBronze;
            public readonly Material DarkRoot;
            public readonly Material MossStone;
            public readonly Material ParticleAddMat;
            public readonly Material ParticleSoftAlphaMat;
            public readonly Material ParticleShardMat;
            public readonly Material ParticleStreakMat;
            public readonly Material LightningBoltMat;

            public SharedTrimPalette(
                Texture2D stoneGrainTex, Material obsidian, Material gold, Material ivoryMarble,
                Material sandstone, Material templeStone, Material wroughtIron, Material silverTitanium,
                Material copperBronze, Material darkRoot, Material mossStone,
                Material particleAddMat, Material particleSoftAlphaMat, Material particleShardMat,
                Material particleStreakMat, Material lightningBoltMat)
            {
                StoneGrainTex = stoneGrainTex;
                Obsidian = obsidian;
                Gold = gold;
                IvoryMarble = ivoryMarble;
                Sandstone = sandstone;
                TempleStone = templeStone;
                WroughtIron = wroughtIron;
                SilverTitanium = silverTitanium;
                CopperBronze = copperBronze;
                DarkRoot = darkRoot;
                MossStone = mossStone;
                ParticleAddMat = particleAddMat;
                ParticleSoftAlphaMat = particleSoftAlphaMat;
                ParticleShardMat = particleShardMat;
                ParticleStreakMat = particleStreakMat;
                LightningBoltMat = lightningBoltMat;
            }
        }

        public static SharedTrimPalette EnsureSharedMaterials()
        {
            Texture2D stoneGrain = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/Tex_RoyalStoneTrim.png");

            Material obsidian = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_Obsidian.mat", stoneGrain, null,
                new Color(0.11f, 0.12f, 0.16f, 1f), Color.black, 0f, 0.16f, 0.56f, 0.42f, new Color(0.45f, 0.52f, 0.68f, 1f), 0.28f);

            Material gold = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_RoyalGold.mat", null, null,
                new Color(0.84f, 0.65f, 0.25f, 1f), new Color(0.45f, 0.30f, 0.08f, 1f), 0.35f, 0.04f, 0.72f, 0.85f, new Color(1.0f, 0.90f, 0.56f, 1f), 0.42f);

            Material ivory = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_IvoryMarble.mat", stoneGrain, null,
                new Color(0.84f, 0.79f, 0.69f, 1f), new Color(0.16f, 0.12f, 0.06f, 1f), 0.04f, 0.14f, 0.52f, 0.34f, new Color(0.95f, 0.86f, 0.60f, 1f), 0.25f);

            Material sandstone = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_Sandstone.mat", stoneGrain, null,
                new Color(0.50f, 0.41f, 0.31f, 1f), Color.black, 0f, 0.18f, 0.30f, 0.18f, new Color(0.84f, 0.68f, 0.44f, 1f), 0.20f);

            Material templeStone = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_TempleStone.mat", stoneGrain, null,
                new Color(0.32f, 0.35f, 0.32f, 1f), Color.black, 0f, 0.22f, 0.40f, 0.24f, new Color(0.36f, 0.82f, 0.90f, 1f), 0.24f);

            Material wroughtIron = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_WroughtIron.mat", stoneGrain, null,
                new Color(0.14f, 0.13f, 0.18f, 1f), Color.black, 0f, 0.10f, 0.62f, 0.55f, new Color(0.68f, 0.36f, 0.85f, 1f), 0.30f);

            Material silver = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_SilverTitanium.mat", stoneGrain, null,
                new Color(0.58f, 0.64f, 0.74f, 1f), new Color(0.22f, 0.32f, 0.52f, 1f), 0.04f, 0.08f, 0.78f, 0.85f, new Color(0.82f, 0.90f, 1.0f, 1f), 0.36f);

            Material copperBronze = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_CopperBronze.mat", stoneGrain, null,
                new Color(0.46f, 0.33f, 0.22f, 1f), Color.black, 0f, 0.14f, 0.62f, 0.62f, new Color(0.45f, 0.85f, 1.0f, 1f), 0.30f);

            Material darkRoot = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_DarkRoot.mat", stoneGrain, null,
                new Color(0.22f, 0.17f, 0.13f, 1f), Color.black, 0f, 0.24f, 0.24f, 0.14f, new Color(0.40f, 0.62f, 0.36f, 1f), 0.20f);

            Material mossStone = EnsureArenaSurfaceMaterial($"{MaterialsFolder}/Mat_Trim_MossStone.mat", stoneGrain, null,
                new Color(0.28f, 0.37f, 0.24f, 1f), new Color(0.08f, 0.32f, 0.18f, 1f), 0.12f, 0.22f, 0.28f, 0.14f, new Color(0.50f, 0.88f, 0.56f, 1f), 0.20f);

            Texture2D softDot = EnsureParticleShapeTex($"{TexturesFolder}/Tex_RoyalParticleSoft.png", shapeKind: 0);
            Texture2D shardTex = EnsureParticleShapeTex($"{TexturesFolder}/Tex_RoyalParticleShard.png", shapeKind: 1);
            Texture2D streakTex = EnsureParticleShapeTex($"{TexturesFolder}/Tex_RoyalParticleStreak.png", shapeKind: 2);
            Texture2D beamTex = EnsureParticleShapeTex($"{TexturesFolder}/Tex_RoyalLightningBeam.png", shapeKind: 3);

            Material pAdd = EnsureParticleMat($"{MaterialsFolder}/Mat_ArenaParticleAdd.mat", softDot, additive: true);
            Material pAlpha = EnsureParticleMat($"{MaterialsFolder}/Mat_ArenaParticleMist.mat", softDot, additive: false);
            Material pShard = EnsureParticleMat($"{MaterialsFolder}/Mat_ArenaParticleShard.mat", shardTex, additive: true);
            Material pStreak = EnsureParticleMat($"{MaterialsFolder}/Mat_ArenaParticleStreak.mat", streakTex, additive: true);
            Material boltMat = EnsureParticleMat($"{MaterialsFolder}/Mat_ArenaLightningBolt.mat", beamTex, additive: true);

            return new SharedTrimPalette(
                stoneGrain, obsidian, gold, ivory, sandstone, templeStone, wroughtIron, silver, copperBronze,
                darkRoot, mossStone, pAdd, pAlpha, pShard, pStreak, boltMat);
        }

        public static Material EnsureFloorMaterial(
            string terrainId, Color glowTint, float emitStrength, float smoothness, float detailStrength, Color rimColor,
            Color? shockColor = null, float shockSpeed = 0.35f, float shockStrength = 0.85f)
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtTerrainsFolder}/Tex_Terrain_{terrainId}.png");
            Texture2D emit = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/Emit_Terrain_{terrainId}.png");
            Material mat = EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/Mat_Floor_{terrainId}.mat",
                albedo, emit, Color.white, glowTint, emitStrength,
                detailStrength, smoothness, 0.16f, rimColor, 0.24f);
            mat.SetColor("_ShockwaveColor", shockColor ?? glowTint);
            mat.SetFloat("_ShockwaveSpeed", shockSpeed);
            mat.SetFloat("_ShockwaveStrength", shockStrength);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material EnsureCrystalMaterial(string matName, Color baseCol, Color emitCol, float emitStrength, float pulseSpeed = 1.6f, float rimStrength = 0.65f)
        {
            return EnsureArenaSurfaceMaterial(
                $"{MaterialsFolder}/{matName}.mat",
                null, null, baseCol, emitCol, emitStrength,
                0.08f, 0.88f, 0.95f, Color.Lerp(emitCol, Color.white, 0.35f), rimStrength,
                pulseMin: 0.78f, pulseMax: 1.32f, pulseSpeed: pulseSpeed);
        }

        public static Material EnsureFlowFxMaterial(
            string matName,
            Color mainCol,
            Color secondaryCol,
            int patternMode,
            Vector2 scrollA,
            Vector2 scrollB,
            float waveAmp,
            float waveFreq,
            float waveSpeed,
            bool additive,
            float pinTopEdge = 0f,
            float edgeFade = 0.65f,
            float alphaGain = 1.0f,
            float noiseScale = 6.5f)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("AAOH/ArenaFlowFx");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_MainColor", mainCol);
            mat.SetColor("_SecondaryColor", secondaryCol);
            mat.SetFloat("_FlowPattern", patternMode);
            mat.SetVector("_ScrollA", new Vector4(scrollA.x, scrollA.y, 0f, 0f));
            mat.SetVector("_ScrollB", new Vector4(scrollB.x, scrollB.y, 0f, 0f));
            mat.SetFloat("_NoiseScale", noiseScale);
            mat.SetFloat("_WaveAmp", waveAmp);
            mat.SetFloat("_WaveFreq", waveFreq);
            mat.SetFloat("_WaveSpeed", waveSpeed);
            mat.SetFloat("_PinTopEdge", pinTopEdge);
            mat.SetFloat("_EdgeFade", edgeFade);
            mat.SetFloat("_AlphaGain", alphaGain);
            mat.SetFloat("_FresnelPower", 2.2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material EnsureSkyDomeMaterial(
            string terrainId,
            Color zenith,
            Color mid,
            Color horizon,
            Color horizonGlow,
            float horizonGlowStrength,
            Color cloudTint,
            float cloudStrength,
            float cloudSpeed,
            float starStrength,
            float auroraStrength = 0f,
            Color auroraColor = default,
            float flashStrength = 0f,
            Color flashColor = default,
            float flashSpeed = 1.6f,
            float celestialSize = 0f,
            Color celestialColor = default,
            Vector3? celestialDir = null)
        {
            string path = $"{MaterialsFolder}/Mat_SkyDome_{terrainId}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("AAOH/ArenaSkyDome");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_ZenithColor", zenith);
            mat.SetColor("_MidColor", mid);
            mat.SetColor("_HorizonColor", horizon);
            mat.SetColor("_HorizonGlowColor", horizonGlow);
            mat.SetFloat("_HorizonGlowStrength", horizonGlowStrength);
            mat.SetColor("_CloudTint", cloudTint);
            mat.SetFloat("_CloudStrength", cloudStrength);
            mat.SetFloat("_CloudSpeed", cloudSpeed);
            mat.SetFloat("_StarStrength", starStrength);
            mat.SetFloat("_AuroraStrength", auroraStrength);
            mat.SetColor("_AuroraColor", auroraStrength > 0.01f ? auroraColor : Color.cyan);
            mat.SetFloat("_FlashStrength", flashStrength);
            mat.SetColor("_FlashColor", flashStrength > 0.01f ? flashColor : Color.white);
            mat.SetFloat("_FlashSpeed", flashSpeed);
            mat.SetFloat("_CelestialSize", celestialSize);
            mat.SetColor("_CelestialColor", celestialSize > 0.005f ? celestialColor : Color.white);
            Vector3 cd = celestialDir ?? new Vector3(0f, 0.36f, 0.93f);
            mat.SetVector("_CelestialDir", new Vector4(cd.x, cd.y, cd.z, 0f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material EnsureArenaSurfaceMaterial(
            string matPath,
            Texture2D baseTex,
            Texture2D emitTex,
            Color baseColor,
            Color emitColor,
            float emitStrength,
            float detailStrength,
            float smoothness,
            float specStrength,
            Color rimColor,
            float rimStrength,
            float pulseMin = 0.76f,
            float pulseMax = 1.24f,
            float pulseSpeed = 1.4f)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("AAOH/ArenaSurface");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", baseTex);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_EmitMap", emitTex);
            mat.SetColor("_EmitColor", emitColor);
            mat.SetFloat("_EmitStrength", emitStrength);
            mat.SetFloat("_EmitPulseMin", pulseMin);
            mat.SetFloat("_EmitPulseMax", pulseMax);
            mat.SetFloat("_EmitPulseSpeed", pulseSpeed);
            mat.SetFloat("_DetailStrength", detailStrength);
            mat.SetFloat("_DetailScale", 8.5f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SpecStrength", specStrength);
            mat.SetColor("_RimColor", rimColor);
            mat.SetFloat("_RimPower", 3.1f);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetFloat("_AmbientBoost", 0.14f);
            mat.SetFloat("_ShockwaveStrength", 0f);
            mat.SetFloat("_ShockwaveSpeed", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static ParticleSystem AddAmbientParticleSystem(
            Transform parent,
            string name,
            Vector3 localPos,
            Material mat,
            Color colorA,
            Color colorB,
            float rateOverTime,
            int maxParticles,
            float lifetimeMin,
            float lifetimeMax,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            ParticleSystemShapeType shapeType,
            Vector3 shapeScaleOrRadius,
            Vector3 velocityXYZ,
            float gravity = 0f,
            ParticleSystemRenderMode renderMode = ParticleSystemRenderMode.Billboard)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 4.0f;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.shapeType = shapeType;
            if (shapeType == ParticleSystemShapeType.Donut || shapeType == ParticleSystemShapeType.Circle)
            {
                shape.radius = shapeScaleOrRadius.x;
                shape.radiusThickness = shapeScaleOrRadius.y > 0f ? shapeScaleOrRadius.y : 0.25f;
                shape.rotation = new Vector3(-90f, 0f, 0f);
            }
            else if (shapeType == ParticleSystemShapeType.Box)
            {
                shape.scale = shapeScaleOrRadius;
            }
            else
            {
                shape.radius = shapeScaleOrRadius.x;
            }

            if (velocityXYZ.sqrMagnitude > 0.0001f)
            {
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = velocityXYZ.x;
                vel.y = velocityXYZ.y;
                vel.z = velocityXYZ.z;
            }

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.22f), new GradientAlphaKey(0.8f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = grad;

            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = mat;
            psRenderer.renderMode = renderMode;
            if (renderMode == ParticleSystemRenderMode.Stretch)
            {
                psRenderer.velocityScale = 0.14f;
                psRenderer.lengthScale = 2.6f;
            }
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
            return ps;
        }

        public static Light AddAccentPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        private static Material EnsureParticleMat(string path, Texture2D tex, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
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

        private static Texture2D EnsureParticleShapeTex(string path, int shapeKind)
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float alpha;
                    if (shapeKind == 1)
                    {
                        // Diamond snowflake / crystal spark
                        float manh = Mathf.Abs(dx) + Mathf.Abs(dy);
                        float core = Mathf.Clamp01(1f - manh * 1.05f);
                        float cross = Mathf.Max(Mathf.Exp(-dx * dx * 48f) * (1f - Mathf.Abs(dy)), Mathf.Exp(-dy * dy * 48f) * (1f - Mathf.Abs(dx)));
                        alpha = Mathf.Clamp01(core * 0.85f + cross * 0.55f);
                    }
                    else if (shapeKind == 2)
                    {
                        // Elongated vertical streak / raindrop / wind spark
                        float ell = dx * dx * 16f + dy * dy * 1.15f;
                        alpha = Mathf.Clamp01(Mathf.Exp(-ell * 1.8f) * (1f - Mathf.Clamp01(ell * 0.25f)));
                    }
                    else if (shapeKind == 3)
                    {
                        // Continuous horizontal electric plasma beam for LineRenderers (full intensity across u=0..1)
                        float core = Mathf.Exp(-dy * dy * 12f);
                        float halo = Mathf.Exp(-dy * dy * 2.8f) * 0.55f;
                        alpha = Mathf.Clamp01((core + halo) * (1f - Mathf.Pow(Mathf.Abs(dy), 4f)));
                    }
                    else
                    {
                        // Smooth glowing bokeh / mist orb
                        float r2 = dx * dx + dy * dy;
                        alpha = Mathf.Clamp01(Mathf.Exp(-r2 * 4.5f) * (1f - Mathf.Clamp01(r2)));
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
