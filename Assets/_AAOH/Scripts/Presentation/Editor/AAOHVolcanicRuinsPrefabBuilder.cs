using System.Collections.Generic;
using AAOH.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds and binds the sculpted Blender 3D Volcanic Ruins arena prefab cleanly to
    /// Assets/_AAOH/Art/Terrains/Prefab_Terrain_VOLCANIC_RUINS.prefab (priority slot preserved
    /// by AAOHArtAutoBinder across full project rebuilds).
    /// </summary>
    public static class AAOHVolcanicRuinsPrefabBuilder
    {
        private const string ArtFolder = "Assets/_AAOH/Art/Terrains/VolcanicRuins";
        private const string TexFolder = ArtFolder + "/Textures";
        private const string MatFolder = ArtFolder + "/Materials";
        private const string FbxPath = ArtFolder + "/Mesh_VolcanicRuins_Blender.fbx";
        private const string PrefabOutPath = "Assets/_AAOH/Art/Terrains/Prefab_Terrain_VOLCANIC_RUINS.prefab";
        private const string FloorMatOutPath = "Assets/_AAOH/Art/Terrains/Mat_Terrain_VOLCANIC_RUINS.mat";
        private const string TerrainAssetPath = "Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset";

        [MenuItem("AAOH/Presentation/Build Blender Volcanic Ruins Arena Prefab", false, 310)]
        public static void BuildFromMenu()
        {
            BuildVolcanicRuinsPrefab(rebindTerrainSo: true);
        }

        public static GameObject BuildVolcanicRuinsPrefab(bool rebindTerrainSo = true)
        {
            EnsureFolder(ArtFolder);
            EnsureFolder(TexFolder);
            EnsureFolder(MatFolder);

            ConfigureTextureImporters();
            ConfigureFbxImporter();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Load bespoke HD textures
            Texture2D floorAlbedo = LoadTex("Tex_Volcanic_BasaltFloor_Albedo.png");
            Texture2D floorNormal = LoadTex("Tex_Volcanic_BasaltFloor_Normal.png");
            Texture2D floorEmit = LoadTex("Tex_Volcanic_BasaltFloor_Emit.png");

            Texture2D obsAlbedo = LoadTex("Tex_Volcanic_ObsidianCarved_Albedo.png");
            Texture2D obsNormal = LoadTex("Tex_Volcanic_ObsidianCarved_Normal.png");
            Texture2D obsEmit = LoadTex("Tex_Volcanic_ObsidianCarved_Emit.png");

            Texture2D bronzeAlbedo = LoadTex("Tex_Volcanic_ForgedBronze_Albedo.png");
            Texture2D bronzeNormal = LoadTex("Tex_Volcanic_ForgedBronze_Normal.png");
            Texture2D bronzeEmit = LoadTex("Tex_Volcanic_ForgedBronze_Emit.png");

            Texture2D magmaAlbedo = LoadTex("Tex_Volcanic_MagmaRiver_Albedo.png");
            Texture2D magmaEmit = LoadTex("Tex_Volcanic_MagmaRiver_Emit.png");

            Texture2D skyTex = LoadTex("Tex_Volcanic_SkyCaldera_HD.png");

            // Create URP mobile-safe normal-mapped & emissive arena materials
            Material floorMat = CreateOrUpdateSurfaceMat(
                FloorMatOutPath,
                floorAlbedo, floorNormal, floorEmit,
                baseCol: Color.white,
                emitCol: new Color(1.0f, 0.44f, 0.08f, 1f),
                emitStrength: 2.05f, bumpScale: 1.25f,
                detailStrength: 0.06f, smoothness: 0.56f, specStrength: 0.34f,
                rimColor: new Color(1.0f, 0.52f, 0.16f, 1f), rimStrength: 0.24f,
                ambientBoost: 0.16f, pulseMin: 0.82f, pulseMax: 1.28f, pulseSpeed: 1.55f,
                shockwaveColor: new Color(1.0f, 0.52f, 0.12f, 1f), shockSpeed: 0.38f, shockStrength: 1.05f);

            Material obsidianMat = CreateOrUpdateSurfaceMat(
                $"{MatFolder}/Mat_Volcanic_ObsidianCarved_HD.mat",
                obsAlbedo, obsNormal, obsEmit,
                baseCol: new Color(0.95f, 0.94f, 0.96f, 1f),
                emitCol: new Color(1.0f, 0.34f, 0.05f, 1f),
                emitStrength: 1.80f, bumpScale: 1.35f,
                detailStrength: 0.08f, smoothness: 0.54f, specStrength: 0.32f,
                rimColor: new Color(1.0f, 0.44f, 0.10f, 1f), rimStrength: 0.36f,
                ambientBoost: 0.18f, pulseMin: 0.78f, pulseMax: 1.25f, pulseSpeed: 1.35f);

            Material bronzeMat = CreateOrUpdateSurfaceMat(
                $"{MatFolder}/Mat_Volcanic_ForgedBronze_HD.mat",
                bronzeAlbedo, bronzeNormal, bronzeEmit,
                baseCol: new Color(1.0f, 0.96f, 0.92f, 1f),
                emitCol: Color.black,
                emitStrength: 0.0f, bumpScale: 1.25f,
                detailStrength: 0.05f, smoothness: 0.72f, specStrength: 0.82f,
                rimColor: new Color(1.0f, 0.68f, 0.30f, 1f), rimStrength: 0.45f,
                ambientBoost: 0.20f, pulseMin: 1f, pulseMax: 1f, pulseSpeed: 0f);

            Material magmaRiverMat = CreateOrUpdateSurfaceMat(
                $"{MatFolder}/Mat_Volcanic_MagmaRiver_HD.mat",
                magmaAlbedo, null, magmaEmit,
                baseCol: Color.white,
                emitCol: new Color(1.0f, 0.48f, 0.08f, 1f),
                emitStrength: 2.35f, bumpScale: 0.0f,
                detailStrength: 0.05f, smoothness: 0.65f, specStrength: 0.28f,
                rimColor: new Color(1.0f, 0.55f, 0.12f, 1f), rimStrength: 0.30f,
                ambientBoost: 0.12f, pulseMin: 0.85f, pulseMax: 1.32f, pulseSpeed: 2.1f,
                scrollSpeed: new Vector4(0.032f, -0.022f, 0f, 0f));

            Material emberCrystalMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                "Mat_Volcanic_EmberCrystal_HD",
                new Color(1.0f, 0.30f, 0.04f, 1f),
                new Color(1.0f, 0.66f, 0.14f, 1f),
                1.85f, pulseSpeed: 2.4f, rimStrength: 0.88f);

            Material lavaCascadeMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Volcanic_LavaCascade_HD",
                new Color(1.0f, 0.30f, 0.03f, 0.94f),
                new Color(1.0f, 0.84f, 0.24f, 1.0f),
                patternMode: 1,
                scrollA: new Vector2(0.03f, 1.35f),
                scrollB: new Vector2(-0.04f, 1.95f),
                waveAmp: 0.020f, waveFreq: 7.5f, waveSpeed: 4.5f,
                additive: false, pinTopEdge: 1f, edgeFade: 0.18f, alphaGain: 1.35f, noiseScale: 8.5f);

            Material brazierFlameMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                "Mat_Volcanic_BrazierFlame_HD",
                new Color(0.88f, 0.14f, 0.01f, 0.90f),
                new Color(1.0f, 0.56f, 0.06f, 0.98f),
                patternMode: 1,
                scrollA: new Vector2(0f, 1.95f),
                scrollB: new Vector2(0.28f, 2.55f),
                waveAmp: 0.024f, waveFreq: 9.0f, waveSpeed: 6.4f,
                additive: true, pinTopEdge: 0f, edgeFade: 0.65f, alphaGain: 0.86f, noiseScale: 7.5f);

            Material skyDomeMat = CreateOrUpdateVolcanicSkyMat(skyTex);

            // Ensure shared meshes for SkyDome & Brazier Flames exist
            AAOHRoyalArenaRecipes.SharedMeshes shared = AAOHRoyalArenaRecipes.EnsureSharedMeshes();
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim = AAOHRoyalArenaEffectsFactory.EnsureSharedMaterials();

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[AAOH] Blender FBX missing at {FbxPath}");
                return null;
            }

            var root = new GameObject("Prefab_Terrain_VOLCANIC_RUINS");
            var bobList = new List<ArenaLivingMotion.BobElement>();
            var orbitList = new List<ArenaLivingMotion.OrbitElement>();
            var lightList = new List<ArenaLivingMotion.PulseLightElement>();
            var scaleList = new List<ArenaLivingMotion.PulseScaleElement>();
            var swingList = new List<ArenaLivingMotion.SwingElement>();

            // 1. Panoramic Sky Dome (named strictly NormalModeBackdropDome so AR mode auto-hides it cleanly!)
            var skyDomeGo = new GameObject("NormalModeBackdropDome", typeof(MeshFilter), typeof(MeshRenderer));
            skyDomeGo.transform.SetParent(root.transform, false);
            skyDomeGo.GetComponent<MeshFilter>().sharedMesh = shared.SkyDome;
            var skyMr = skyDomeGo.GetComponent<MeshRenderer>();
            skyMr.sharedMaterial = skyDomeMat;
            ConfigureStaticRenderer(skyMr);

            // 2. Unpack Blender FBX inside an orientation wrapper so the FBX importer's (-90,0,0) Z-up->Y-up root rotation stays completely intact!
            var orientGroup = new GameObject("VolcanicRuins_Geometry").transform;
            orientGroup.SetParent(root.transform, false);

            GameObject fbxInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            fbxInstance.name = "VolcanicRuins_BlenderGeometry";
            fbxInstance.transform.SetParent(orientGroup, false);
            PrefabUtility.UnpackPrefabInstance(fbxInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // Verify FBX world-space alignment using renderer bounds center (since multi-part Blender meshes store baked world vertices around zero pivot).
            Transform checkBastionW = FindChildRecursive(fbxInstance.transform, "AqueductBastion_W");
            Renderer checkBastionRenderer = checkBastionW != null ? checkBastionW.GetComponent<Renderer>() : null;
            if (checkBastionRenderer != null && checkBastionRenderer.bounds.center.z < 0f)
            {
                orientGroup.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Physics.SyncTransforms();
                Debug.Log($"[AAOH] Rotated VolcanicRuins_Geometry 180° around Unity +Y so North Bastions align to +Z Opponent side (boundsCenter={checkBastionRenderer.bounds.center}).");
            }
            if (checkBastionRenderer != null)
            {
                Debug.Log($"[AAOH] VolcanicRuins AqueductBastion_W final bounds center: {checkBastionRenderer.bounds.center}");
            }

            // Re-assign Unity URP HD materials cleanly across every mesh child
            MeshRenderer[] fbxRenderers = fbxInstance.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in fbxRenderers)
            {
                ConfigureStaticRenderer(mr);
                string n = mr.gameObject.name;
                if (n.Contains("ArenaFloorDisc"))
                {
                    mr.sharedMaterial = floorMat;
                }
                else if (n.Contains("MagmaCalderaMoat"))
                {
                    mr.sharedMaterial = magmaRiverMat;
                }
                else if (n.Contains("CalderaLavaFall"))
                {
                    mr.sharedMaterial = lavaCascadeMat;
                }
                else if (n.Contains("Crystal") || n.Contains("EmberCore") || n.Contains("RuneGlow"))
                {
                    mr.sharedMaterial = emberCrystalMat;
                }
                else if (n.Contains("Bronze") || n.Contains("WarChain") || n.Contains("RuneMarker"))
                {
                    mr.sharedMaterial = bronzeMat;
                }
                else
                {
                    mr.sharedMaterial = obsidianMat;
                }

                // Wrap dynamic pieces in unrotated Unity-space pivots under root so ArenaLivingMotion bob/orbit always runs in clean Y-up space
                if (n.StartsWith("FloatCrag_") && !n.Contains("CrystalCore"))
                {
                    int idx = bobList.Count;
                    var pivot = new GameObject($"FloatPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.transform.position;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);

                    bobList.Add(new ArenaLivingMotion.BobElement
                    {
                        target = pivot,
                        baseLocalPosition = pivot.localPosition,
                        amplitudeMeters = 0.085f + (idx % 2) * 0.025f,
                        frequencyHz = 0.48f + (idx % 3) * 0.11f,
                        phaseOffset = idx * 1.45f,
                        spinYDegreesPerSecond = (idx % 2 == 0 ? 11f : -13f)
                    });
                }
                else if (n.StartsWith("OrbitCinder_") && !n.Contains("CrystalCore"))
                {
                    int idx = orbitList.Count;
                    var pivot = new GameObject($"OrbitPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.transform.position;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);

                    bool innerBand = idx % 2 == 0;
                    orbitList.Add(new ArenaLivingMotion.OrbitElement
                    {
                        target = pivot,
                        orbitCenter = new Vector3(0f, 1.42f + (idx % 2) * 0.18f, 0.52f),
                        radiusMeters = innerBand ? 2.24f : 2.52f,
                        heightAmplitude = 0.22f,
                        degreesPerSecond = innerBand ? 18f : 13f,
                        bobFrequencyHz = 0.72f + idx * 0.07f,
                        initialAngleDeg = idx * 60f,
                        tiltXDeg = innerBand ? 7f : -6f,
                        tiltZDeg = (idx % 2 == 0 ? 5f : -5f),
                        selfSpinDegPerSec = 48f
                    });
                }
            }

            // 3. Attach Dynamic Roaring Fire Plumes directly under root (unrotated Unity Y-up space) over each Dragon-Claw Brazier
            string[] brazierNames = { "LavaBrazier_FL_Bronze", "LavaBrazier_FR_Bronze", "LavaBrazier_BL_Bronze", "LavaBrazier_BR_Bronze" };
            for (int i = 0; i < brazierNames.Length; i++)
            {
                Transform bz = FindChildRecursive(fbxInstance.transform, brazierNames[i]);
                if (bz == null) continue;

                var flameGo = new GameObject($"BrazierFlamePlume_{i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.position = bz.position + new Vector3(0f, 0.50f, 0f);
                flameGo.transform.rotation = Quaternion.identity;
                flameGo.transform.localScale = new Vector3(0.58f, 0.72f, 0.58f);
                flameGo.GetComponent<MeshFilter>().sharedMesh = shared.FlamePlume;
                MeshRenderer fmr = flameGo.GetComponent<MeshRenderer>();
                fmr.sharedMaterial = brazierFlameMat;
                ConfigureStaticRenderer(fmr);

                AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                    root.transform, $"BrazierEmbers_{i + 1}",
                    bz.position + new Vector3(0f, 0.58f, 0f), trim.ParticleAddMat,
                    new Color(1.0f, 0.62f, 0.14f, 0.95f), new Color(1.0f, 0.20f, 0.03f, 0.85f),
                    rateOverTime: 12f, maxParticles: 24, lifetimeMin: 0.65f, lifetimeMax: 1.25f,
                    speedMin: 0.35f, speedMax: 0.75f, sizeMin: 0.024f, sizeMax: 0.052f,
                    ParticleSystemShapeType.Cone, new Vector3(0.11f, 0f, 0f), new Vector3(0f, 0.58f, 0f));

                scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                {
                    target = flameGo.transform,
                    baseScale = flameGo.transform.localScale,
                    pulseAxisGain = new Vector3(0.12f, 0.24f, 0.12f),
                    frequencyHz = 4.6f + i * 0.5f,
                    phaseOffset = i * 1.1f
                });
                swingList.Add(new ArenaLivingMotion.SwingElement
                {
                    target = flameGo.transform,
                    localAxis = Vector3.forward,
                    maxAngleDegrees = 6.5f,
                    frequencyHz = 2.8f + i * 0.35f,
                    phaseOffset = i * 0.9f,
                    baseLocalRotation = flameGo.transform.localRotation
                });
            }

            // 3b. Twin Lava Cascade Plunge Pool Splash Sparks
            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                root.transform, "LavaSplashSparks_W",
                new Vector3(-1.32f, 0.04f, 1.72f), trim.ParticleStreakMat,
                new Color(1.0f, 0.78f, 0.24f, 0.95f), new Color(1.0f, 0.30f, 0.04f, 0.85f),
                rateOverTime: 14f, maxParticles: 26, lifetimeMin: 0.45f, lifetimeMax: 0.90f,
                speedMin: 0.65f, speedMax: 1.35f, sizeMin: 0.025f, sizeMax: 0.055f,
                ParticleSystemShapeType.Cone, new Vector3(0.16f, 0f, 0f), new Vector3(0f, 0.95f, -0.25f),
                gravity: 1.6f, renderMode: ParticleSystemRenderMode.Stretch);
            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                root.transform, "LavaSplashSparks_E",
                new Vector3(1.32f, 0.04f, 1.72f), trim.ParticleStreakMat,
                new Color(1.0f, 0.78f, 0.24f, 0.95f), new Color(1.0f, 0.30f, 0.04f, 0.85f),
                rateOverTime: 14f, maxParticles: 26, lifetimeMin: 0.45f, lifetimeMax: 0.90f,
                speedMin: 0.65f, speedMax: 1.35f, sizeMin: 0.025f, sizeMax: 0.055f,
                ParticleSystemShapeType.Cone, new Vector3(0.16f, 0f, 0f), new Vector3(0f, 0.95f, -0.25f),
                gravity: 1.6f, renderMode: ParticleSystemRenderMode.Stretch);

            // 4. Flickering Dynamic Volcanic Point Lights (zero shadows for 60fps mobile!)
            Light northMagma = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, "VolcanicCalderaNorthGlow",
                new Vector3(0f, 1.35f, 1.85f), new Color(1.0f, 0.38f, 0.08f, 1f), 2.1f, 7.2f);
            Light brazierGlowW = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, "VolcanicBrazierRimGlow_W",
                new Vector3(-1.62f, 0.85f, 0.15f), new Color(1.0f, 0.44f, 0.10f, 1f), 1.45f, 4.6f);
            Light brazierGlowE = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, "VolcanicBrazierRimGlow_E",
                new Vector3(1.62f, 0.85f, 0.15f), new Color(1.0f, 0.44f, 0.10f, 1f), 1.45f, 4.6f);

            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = northMagma, baseIntensity = 2.0f, pulseAmplitude = 0.55f, frequencyHz = 3.2f, phaseOffset = 0f });
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = brazierGlowW, baseIntensity = 1.40f, pulseAmplitude = 0.42f, frequencyHz = 4.1f, phaseOffset = 0.9f });
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = brazierGlowE, baseIntensity = 1.40f, pulseAmplitude = 0.42f, frequencyHz = 4.3f, phaseOffset = 2.1f });

            // 5. Rising Glowing Ember Sparks + Fast Upward Heat Streaks (ambient atmospheric life)
            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                root.transform, "VolcanicRisingEmbers",
                new Vector3(0f, 0.25f, 0.35f), trim.ParticleAddMat,
                new Color(1.0f, 0.56f, 0.10f, 1f), new Color(1.0f, 0.18f, 0.03f, 0.92f),
                rateOverTime: 26f, maxParticles: 52, lifetimeMin: 1.8f, lifetimeMax: 3.1f,
                speedMin: 0.45f, speedMax: 1.05f, sizeMin: 0.038f, sizeMax: 0.088f,
                ParticleSystemShapeType.Donut, new Vector3(2.10f, 0.45f, 0f), new Vector3(0f, 0.65f, 0f));

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                root.transform, "VolcanicWaterfallSparks",
                new Vector3(0f, 0.22f, 1.65f), trim.ParticleStreakMat,
                new Color(1.0f, 0.78f, 0.22f, 0.95f), new Color(1.0f, 0.32f, 0.06f, 0.85f),
                rateOverTime: 18f, maxParticles: 34, lifetimeMin: 0.9f, lifetimeMax: 1.7f,
                speedMin: 0.65f, speedMax: 1.45f, sizeMin: 0.030f, sizeMax: 0.065f,
                ParticleSystemShapeType.Box, new Vector3(3.4f, 0.35f, 1.1f), new Vector3(0f, 0.92f, 0f),
                renderMode: ParticleSystemRenderMode.Stretch);

            // 6. Wire ArenaLivingMotion
            ArenaLivingMotion motion = root.AddComponent<ArenaLivingMotion>();
            motion.Configure(
                spinElements: null,
                bobElements: bobList.ToArray(),
                swingElements: swingList.ToArray(),
                lightElements: lightList.ToArray(),
                boltElements: null,
                orbitElements: orbitList.ToArray(),
                scalePulseElements: scaleList.ToArray());

            // 7. Strip any accidental Colliders anywhere inside prefab hierarchy
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(col);
            }

            // Save prefab asset at priority Art/Terrains path
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabOutPath);
            Object.DestroyImmediate(root);

            if (rebindTerrainSo)
            {
                TerrainSO terrainSo = AssetDatabase.LoadAssetAtPath<TerrainSO>(TerrainAssetPath);
                if (terrainSo != null)
                {
                    var so = new SerializedObject(terrainSo);
                    so.FindProperty("arenaVisualPrefab").objectReferenceValue = savedPrefab;
                    so.FindProperty("groundMaterial").objectReferenceValue = floorMat;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(terrainSo);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AAOH] Built & bound Blender Volcanic Ruins Arena Prefab -> {PrefabOutPath} (bobbers={bobList.Count}, orbiters={orbitList.Count}, lights={lightList.Count}, flames={scaleList.Count})");
            return savedPrefab;
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), exactName);
                if (hit != null) return hit;
            }
            return null;
        }

        private static void ConfigureStaticRenderer(Renderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Texture2D LoadTex(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{filename}");
        }

        private static void ConfigureTextureImporters()
        {
            string[] allFiles = System.IO.Directory.GetFiles(TexFolder, "*.png");
            foreach (string fullPath in allFiles)
            {
                string assetPath = fullPath.Replace("\\", "/");
                int idx = assetPath.IndexOf("Assets/");
                if (idx >= 0) assetPath = assetPath.Substring(idx);

                if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
                {
                    bool isNormal = assetPath.EndsWith("_Normal.png");
                    bool isSky = assetPath.Contains("SkyCaldera");
                    bool isFloor = assetPath.Contains("BasaltFloor");

                    TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    int wantSize = isSky ? 2048 : (assetPath.Contains("MagmaRiver") ? 512 : 1024);
                    TextureWrapMode wantWrap = (isSky || isFloor) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;

                    if (ti.textureType != wantType || ti.maxTextureSize != wantSize || ti.wrapMode != wantWrap || !ti.mipmapEnabled)
                    {
                        ti.textureType = wantType;
                        ti.sRGBTexture = !isNormal;
                        ti.maxTextureSize = wantSize;
                        ti.mipmapEnabled = true;
                        ti.wrapMode = wantWrap;
                        ti.filterMode = FilterMode.Bilinear;
                        ti.anisoLevel = 4;
                        ti.SaveAndReimport();
                    }
                }
            }
        }

        private static void ConfigureFbxImporter()
        {
            if (AssetImporter.GetAtPath(FbxPath) is ModelImporter mi)
            {
                bool changed = !Mathf.Approximately(mi.globalScale, 1.0f)
                    || mi.addCollider
                    || mi.importCameras
                    || mi.importLights
                    || mi.importAnimation
                    || mi.isReadable
                    || mi.materialImportMode != ModelImporterMaterialImportMode.None;
                if (changed)
                {
                    mi.globalScale = 1.0f;
                    mi.useFileScale = true;
                    mi.addCollider = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.importAnimation = false;
                    mi.isReadable = false;
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.SaveAndReimport();
                }
            }
        }

        private static Material CreateOrUpdateSurfaceMat(
            string matPath, Texture2D albedo, Texture2D normalMap, Texture2D emitMap,
            Color baseCol, Color emitCol, float emitStrength, float bumpScale,
            float detailStrength, float smoothness, float specStrength,
            Color rimColor, float rimStrength, float ambientBoost,
            float pulseMin, float pulseMax, float pulseSpeed,
            Color? shockwaveColor = null, float shockSpeed = 0f, float shockStrength = 0f,
            Vector4? scrollSpeed = null)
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

            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", baseCol);
            mat.SetTexture("_BumpMap", normalMap);
            mat.SetFloat("_BumpScale", normalMap != null ? bumpScale : 0f);
            mat.SetTexture("_EmitMap", emitMap);
            mat.SetColor("_EmitColor", emitCol);
            mat.SetFloat("_EmitStrength", emitStrength);
            mat.SetFloat("_EmitPulseMin", pulseMin);
            mat.SetFloat("_EmitPulseMax", pulseMax);
            mat.SetFloat("_EmitPulseSpeed", pulseSpeed);
            mat.SetVector("_ScrollSpeed", scrollSpeed ?? Vector4.zero);
            mat.SetFloat("_DetailStrength", detailStrength);
            mat.SetFloat("_DetailScale", 8.5f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SpecStrength", specStrength);
            mat.SetColor("_RimColor", rimColor);
            mat.SetFloat("_RimPower", 3.1f);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetFloat("_AmbientBoost", ambientBoost);
            mat.SetColor("_ShockwaveColor", shockwaveColor ?? emitCol);
            mat.SetFloat("_ShockwaveSpeed", shockSpeed);
            mat.SetFloat("_ShockwaveStrength", shockStrength);
            mat.SetFloat("_AlphaClip", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateVolcanicSkyMat(Texture2D skyTex)
        {
            string path = $"{MatFolder}/Mat_SkyDome_VOLCANIC_RUINS_HD.mat";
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

            mat.SetColor("_ZenithColor", new Color(0.03f, 0.014f, 0.016f, 1f));
            mat.SetColor("_MidColor", new Color(0.16f, 0.045f, 0.025f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.45f, 0.12f, 0.04f, 1f));
            mat.SetColor("_HorizonGlowColor", new Color(1.0f, 0.36f, 0.06f, 1f));
            mat.SetFloat("_HorizonGlowStrength", 0.58f);
            mat.SetColor("_CloudTint", new Color(0.28f, 0.09f, 0.05f, 1f));
            mat.SetFloat("_CloudStrength", 0.24f);
            mat.SetFloat("_CloudSpeed", 0.045f);
            mat.SetFloat("_StarStrength", 0.52f);
            mat.SetFloat("_AuroraStrength", 0f);
            mat.SetFloat("_FlashStrength", 0.42f);
            mat.SetColor("_FlashColor", new Color(1.0f, 0.46f, 0.14f, 1f));
            mat.SetFloat("_FlashSpeed", 1.25f);
            mat.SetFloat("_CelestialSize", 0.19f);
            mat.SetColor("_CelestialColor", new Color(1.0f, 0.46f, 0.10f, 1f));
            mat.SetVector("_CelestialDir", new Vector4(0f, 0.44f, 0.90f, 0f));
            mat.SetTexture("_SkyTex", skyTex);
            mat.SetFloat("_SkyTexStrength", skyTex != null ? 0.88f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetPath)
        {
            string full = System.IO.Path.GetFullPath(assetPath);
            if (!System.IO.Directory.Exists(full))
            {
                System.IO.Directory.CreateDirectory(full);
            }
        }
    }
}
