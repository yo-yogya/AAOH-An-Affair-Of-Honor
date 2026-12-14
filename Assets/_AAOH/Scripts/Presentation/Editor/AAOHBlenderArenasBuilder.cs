using System;
using System.Collections.Generic;
using System.IO;
using AAOH.Data;
using AAOH.Data.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds and binds the 9 remaining Blender sculpted 3D arenas cleanly into
    /// Assets/_AAOH/Art/Terrains/Prefab_Terrain_<ID>.prefab and Mat_Terrain_<ID>.mat
    /// (preserving VOLCANIC_RUINS and leaving AAOHArtAutoBinder priority slots intact).
    /// </summary>
    public static class AAOHBlenderArenasBuilder
    {
        private const string TerrainsArtRoot = "Assets/_AAOH/Art/Terrains";
        private const string BiomesTexFolder = TerrainsArtRoot + "/Biomes/Textures";
        private const string BiomesMatFolder = TerrainsArtRoot + "/Biomes/Materials";
        private const string MenuTexFolder = "Assets/_AAOH/Prefabs/MainMenu/Textures";
        private const string VolcTexFolder = TerrainsArtRoot + "/VolcanicRuins/Textures";
        private const string DataTerrainsFolder = "Assets/_AAOH/DataAssets/Terrains";

        private sealed class ArenaSpec
        {
            public string TerrainId;
            public string AssetSlug;
            public Color PrimaryEmitCol;
            public Color SecondaryCol;
            public Color RimCol;
            public Color LightCol;
            public Color SkyZenith;
            public Color SkyMid;
            public Color SkyHorizon;
            public Color SkyGlow;
            public float SkyGlowStrength;
            public Color CloudTint;
            public float CloudStrength;
            public float StarStrength;
            public float AuroraStrength;
            public Color AuroraCol;
            public float FlashStrength;
            public Color FlashCol;
            public float CelestialSize;
            public Color CelestialCol;
            public Vector3 ParticleVel;
            public float ParticleSpeedMin;
            public float ParticleSpeedMax;
            public ParticleSystemRenderMode ParticleMode;
            public float OrbitSpeed;
        }

        private sealed class BiomeMats
        {
            public Material MarbleGold;
            public Material Sandstone;
            public Material MossyStone;
            public Material Glacial;
            public Material StormSteel;
            public Material CryptSlate;
            public Material DarkWood;
            public Material LushFoliage;
            public Material HammeredGold;
            public Material VerdigrisBronze;
            public Material ForgedBronze;
        }

        [MenuItem("AAOH/Presentation/Build All 9 Other Blender Arenas & Auto-Bind", false, 311)]
        public static void BuildAllFromMenu()
        {
            BuildAllNineArenas();
        }

        public static void BuildAllNineArenas()
        {
            EnsureDir(BiomesMatFolder);
            ConfigureAllTextureAndModelImporters();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            AAOHRoyalArenaRecipes.SharedMeshes shared = AAOHRoyalArenaRecipes.EnsureSharedMeshes();
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim = AAOHRoyalArenaEffectsFactory.EnsureSharedMaterials();
            BiomeMats biomes = EnsureBiomeMaterials();

            ArenaSpec[] specs = GetSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                BuildSingleArena(specs[i], shared, trim, biomes);
            }

            AAOHArtAutoBinder.BindAllArtAssets();
            AssetDatabase.SaveAssets();
            Debug.Log($"[AAOH] Built & bound {specs.Length} Blender 3D Arenas + preserved VOLCANIC_RUINS.");
        }

        private static void BuildSingleArena(
            ArenaSpec spec,
            AAOHRoyalArenaRecipes.SharedMeshes shared,
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            BiomeMats biomes)
        {
            string id = spec.TerrainId;
            string texDir = $"{TerrainsArtRoot}/{id}/Textures";
            string matDir = $"{TerrainsArtRoot}/{id}/Materials";
            EnsureDir(matDir);

            string fbxPath = $"{TerrainsArtRoot}/{id}/Mesh_{id}_Blender.fbx";
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[AAOH] Missing Blender FBX for {id}: {fbxPath}");
                return;
            }

            Texture2D floorAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/Tex_{id}_Floor_Albedo.png");
            Texture2D floorNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/Tex_{id}_Floor_Normal.png");
            Texture2D floorEmit = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/Tex_{id}_Floor_Emit.png");
            Texture2D skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/Tex_{id}_Sky_HD.png");

            // Priority floor material path picked up cleanly by AAOHArtAutoBinder
            Material floorMat = CreateOrUpdateSurfaceMat(
                $"{TerrainsArtRoot}/Mat_Terrain_{id}.mat",
                floorAlbedo, floorNormal, floorEmit,
                baseCol: Color.white, emitCol: spec.PrimaryEmitCol, emitStrength: 1.85f, bumpScale: 1.25f,
                detailStrength: 0.06f, smoothness: id == "FROZEN_EXPANSE" ? 0.78f : 0.56f, specStrength: 0.42f,
                rimColor: spec.RimCol, rimStrength: 0.25f, ambientBoost: 0.18f,
                pulseMin: 0.80f, pulseMax: 1.28f, pulseSpeed: 1.5f,
                shockCol: spec.PrimaryEmitCol, shockSpeed: 0.36f, shockStrength: 1.0f);

            Material skyDomeMat = CreateOrUpdateSkyMat($"{matDir}/Mat_SkyDome_{id}_HD.mat", spec, skyTex);

            // Per-arena animated FlowFx & Crystal materials
            Material moatMat = EnsureFlowFxSafe(
                $"Mat_ArenaMoat_{id}",
                new Color(spec.PrimaryEmitCol.r * 0.48f, spec.PrimaryEmitCol.g * 0.48f, spec.PrimaryEmitCol.b * 0.48f, 0.72f),
                new Color(spec.SecondaryCol.r, spec.SecondaryCol.g, spec.SecondaryCol.b, 0.94f),
                patternMode: 3, scrollA: new Vector2(0.18f, 0f), scrollB: new Vector2(0.32f, 0f),
                waveAmp: 0.014f, waveFreq: 4.5f, waveSpeed: 2.2f, additive: true,
                pinTopEdge: 0f, edgeFade: 0.55f, alphaGain: 1.15f, noiseScale: 6.0f);

            Material fallPrimaryMat = EnsureFlowFxSafe(
                $"Mat_ArenaFlow_{id}",
                new Color(spec.PrimaryEmitCol.r, spec.PrimaryEmitCol.g, spec.PrimaryEmitCol.b, 0.90f),
                new Color(spec.SecondaryCol.r, spec.SecondaryCol.g, spec.SecondaryCol.b, 1.0f),
                patternMode: 1, scrollA: new Vector2(0.03f, 1.35f), scrollB: new Vector2(-0.04f, 1.90f),
                waveAmp: 0.018f, waveFreq: 7.0f, waveSpeed: 4.2f, additive: false,
                pinTopEdge: 1f, edgeFade: 0.22f, alphaGain: 1.25f, noiseScale: 8.0f);

            Material bannerOrRayMat = EnsureFlowFxSafe(
                $"Mat_ArenaRays_{id}",
                new Color(spec.PrimaryEmitCol.r, spec.PrimaryEmitCol.g, spec.PrimaryEmitCol.b, 0.44f),
                new Color(spec.SecondaryCol.r, spec.SecondaryCol.g, spec.SecondaryCol.b, 0.78f),
                patternMode: (id == "CELESTIAL_COURT" || id == "SKYREACH") ? 1 : 2,
                scrollA: new Vector2(0.08f, 0.45f), scrollB: new Vector2(-0.06f, 0.72f),
                waveAmp: id == "SKYREACH" ? 0.032f : 0.014f, waveFreq: 5.5f, waveSpeed: id == "SKYREACH" ? 5.6f : 2.6f,
                additive: !(id == "CELESTIAL_COURT" || id == "SKYREACH"),
                pinTopEdge: (id == "CELESTIAL_COURT" || id == "SKYREACH") ? 1f : 0f,
                edgeFade: 0.55f, alphaGain: 0.92f, noiseScale: 7.0f);

            Material crystalPrimaryMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial(
                $"Mat_ArenaCrystal_{id}", spec.PrimaryEmitCol, spec.SecondaryCol, 1.80f, pulseSpeed: 2.2f, rimStrength: 0.85f);

            // Special dual-element material for Ancient Basin East magma cascade + magma crystal
            Material magmaCascadeMat = id == "ANCIENT_BASIN"
                ? EnsureFlowFxSafe("Mat_AncientBasin_MagmaFall", new Color(1f, 0.34f, 0.05f, 0.92f), new Color(1f, 0.82f, 0.24f, 1f),
                    1, new Vector2(0.03f, 1.30f), new Vector2(-0.04f, 1.85f), 0.018f, 7.0f, 4.2f, false, 1f, 0.20f, 1.30f, 8.0f)
                : fallPrimaryMat;
            Material magmaCrystalMat = id == "ANCIENT_BASIN"
                ? AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_AncientBasin_MagmaCrystal", new Color(1f, 0.34f, 0.05f, 1f), new Color(1f, 0.72f, 0.16f, 1f), 1.85f, 2.4f, 0.88f)
                : crystalPrimaryMat;

            Material brazierFlameMat = EnsureFlowFxSafe(
                $"Mat_ArenaFlame_{id}",
                new Color(spec.PrimaryEmitCol.r * 0.92f, spec.PrimaryEmitCol.g * 0.82f, spec.PrimaryEmitCol.b * 0.85f, 0.88f),
                new Color(spec.SecondaryCol.r, spec.SecondaryCol.g, spec.SecondaryCol.b, 0.96f),
                patternMode: 1, scrollA: new Vector2(0f, 1.85f), scrollB: new Vector2(0.24f, 2.45f),
                waveAmp: 0.022f, waveFreq: 8.5f, waveSpeed: 6.0f, additive: true,
                pinTopEdge: 0f, edgeFade: 0.65f, alphaGain: 0.86f, noiseScale: 7.5f);

            var root = new GameObject($"Prefab_Terrain_{id}");
            var spinList = new List<ArenaLivingMotion.SpinElement>();
            var bobList = new List<ArenaLivingMotion.BobElement>();
            var swingList = new List<ArenaLivingMotion.SwingElement>();
            var lightList = new List<ArenaLivingMotion.PulseLightElement>();
            var boltList = new List<ArenaLivingMotion.LightningBoltSpec>();
            var orbitList = new List<ArenaLivingMotion.OrbitElement>();
            var scaleList = new List<ArenaLivingMotion.PulseScaleElement>();

            // 1. NormalModeBackdropDome (auto-hidden in AR Mode)
            var skyDomeGo = new GameObject("NormalModeBackdropDome", typeof(MeshFilter), typeof(MeshRenderer));
            skyDomeGo.transform.SetParent(root.transform, false);
            skyDomeGo.GetComponent<MeshFilter>().sharedMesh = shared.SkyDome;
            MeshRenderer skyMr = skyDomeGo.GetComponent<MeshRenderer>();
            skyMr.sharedMaterial = skyDomeMat;
            ConfigureStaticRenderer(skyMr);

            // 2. Unpack Blender FBX under an orientation wrapper preserving FBX's (-90,0,0) X transform
            var orientGroup = new GameObject($"{id}_Geometry").transform;
            orientGroup.SetParent(root.transform, false);

            GameObject fbxInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            fbxInstance.name = $"{id}_BlenderGeometry";
            fbxInstance.transform.SetParent(orientGroup, false);
            PrefabUtility.UnpackPrefabInstance(fbxInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            Transform northCheck = FindChildAny(fbxInstance.transform, "BastionTower_W", "VoidGateBase_W", "SkyMonolithPillar_3");
            Renderer northR = northCheck != null ? northCheck.GetComponent<Renderer>() : null;
            if (northR != null && northR.bounds.center.z < 0f)
            {
                orientGroup.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Physics.SyncTransforms();
            }

            var orbPoints = new Dictionary<int, Transform>();
            var brazierBases = new List<Transform>();

            MeshRenderer[] renderers = fbxInstance.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in renderers)
            {
                ConfigureStaticRenderer(mr);
                string n = mr.gameObject.name;

                // Material mapping
                mr.sharedMaterial = ResolveMaterialForPart(id, n, floorMat, biomes, moatMat, fallPrimaryMat, magmaCascadeMat,
                    bannerOrRayMat, crystalPrimaryMat, magmaCrystalMat);

                // Living Motion & Pivot Wrapping
                if (n.StartsWith("Float") && !n.Contains("CrystalCore"))
                {
                    int idx = bobList.Count;
                    var pivot = new GameObject($"FloatPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = n.Contains("Cap") ? mr.transform.position : mr.bounds.center;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);

                    bobList.Add(new ArenaLivingMotion.BobElement
                    {
                        target = pivot,
                        baseLocalPosition = pivot.localPosition,
                        amplitudeMeters = n.Contains("Cap") ? 0.055f : 0.085f + (idx % 2) * 0.02f,
                        frequencyHz = 0.50f + (idx % 3) * 0.12f,
                        phaseOffset = idx * 1.4f,
                        spinYDegreesPerSecond = n.Contains("Cap") ? 0f : (idx % 2 == 0 ? 11f : -13f)
                    });
                }
                else if (n.StartsWith("Orbit") && !n.Contains("CrystalCore"))
                {
                    int idx = orbitList.Count;
                    var pivot = new GameObject($"OrbitPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.bounds.center;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);
                    mr.transform.localPosition = Vector3.zero;

                    bool inner = idx % 2 == 0;
                    orbitList.Add(new ArenaLivingMotion.OrbitElement
                    {
                        target = pivot,
                        orbitCenter = new Vector3(0f, 1.42f + (idx % 2) * 0.16f, 0.52f),
                        radiusMeters = inner ? 2.24f : 2.52f,
                        heightAmplitude = 0.22f,
                        degreesPerSecond = spec.OrbitSpeed * (inner ? 1.15f : 0.85f),
                        bobFrequencyHz = 0.72f + idx * 0.08f,
                        initialAngleDeg = idx * 60f,
                        tiltXDeg = inner ? 7f : -6f,
                        tiltZDeg = idx % 2 == 0 ? 5f : -5f,
                        selfSpinDegPerSec = 52f
                    });
                }
                else if (n.StartsWith("OrreryGimbal_") || n.StartsWith("VoidGyroRing_") || n == "TempestStatorRing")
                {
                    int idx = spinList.Count;
                    var pivot = new GameObject($"SpinPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.transform.position;
                    pivot.rotation = mr.transform.rotation;
                    mr.transform.SetParent(pivot, true);

                    Vector3 axis = n == "TempestStatorRing" ? Vector3.up
                        : (idx % 3 == 0 ? new Vector3(0f, 1f, 0.25f).normalized
                        : (idx % 3 == 1 ? new Vector3(0.35f, 0f, 1f).normalized : Vector3.up));
                    float speed = n == "TempestStatorRing" ? 28f : ((idx % 2 == 0 ? 1f : -1f) * (16f + idx * 9f));
                    spinList.Add(new ArenaLivingMotion.SpinElement
                    {
                        target = pivot,
                        localAxis = axis,
                        degreesPerSecond = speed
                    });
                }
                else if (n.StartsWith("ZephyrTurbineRotor_"))
                {
                    int idx = spinList.Count;
                    var pivot = new GameObject($"TurbinePivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.bounds.center;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);
                    Vector3 forwardHub = mr.transform.TransformDirection(Vector3.up); // Blender Y axis mapped to Unity
                    spinList.Add(new ArenaLivingMotion.SpinElement
                    {
                        target = pivot,
                        localAxis = pivot.InverseTransformDirection(forwardHub).normalized,
                        degreesPerSecond = n.EndsWith("_W") ? 185f : -185f
                    });
                }
                else if (n.StartsWith("CryptGhostLantern_"))
                {
                    int idx = swingList.Count;
                    var pivot = new GameObject($"LanternSwingPivot_{idx + 1}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.position = mr.transform.position;
                    pivot.rotation = Quaternion.identity;
                    mr.transform.SetParent(pivot, true);

                    swingList.Add(new ArenaLivingMotion.SwingElement
                    {
                        target = pivot,
                        localAxis = Vector3.forward,
                        maxAngleDegrees = 9.5f,
                        frequencyHz = 0.55f + idx * 0.09f,
                        phaseOffset = idx * 1.3f,
                        baseLocalRotation = pivot.localRotation
                    });
                }
                else if ((n.StartsWith("TeslaTipOrb_") || n.StartsWith("VoidPylonOrb_")) && int.TryParse(n.Substring(n.LastIndexOf('_') + 1), out int orbIdx))
                {
                    var tipAnchor = new GameObject($"OrbTipAnchor_{orbIdx}").transform;
                    tipAnchor.SetParent(root.transform, false);
                    tipAnchor.position = mr.bounds.center;
                    orbPoints[orbIdx] = tipAnchor;

                    scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                    {
                        target = mr.transform,
                        baseScale = mr.transform.localScale,
                        pulseAxisGain = Vector3.one * 0.22f,
                        frequencyHz = 3.8f + orbIdx * 0.3f,
                        phaseOffset = orbIdx * 0.7f
                    });
                }
                else if (n.EndsWith("_BronzeUrn"))
                {
                    brazierBases.Add(mr.transform);
                }
            }

            // 3. Attach Living Flame Plumes & Sparks to Torch Urns (Ancient Basin, Celestial Court, Flooded Temple, Frozen Expanse, Skyreach, Tempest Sanctum)
            for (int i = 0; i < brazierBases.Count; i++)
            {
                Transform bz = brazierBases[i];
                bool isEastMagmaUrn = id == "ANCIENT_BASIN" && bz.position.x > 0f;
                Material flameMat = isEastMagmaUrn
                    ? EnsureFlowFxSafe("Mat_AncientBasin_UrnFlameE", new Color(0.95f, 0.25f, 0.03f, 0.90f), new Color(1f, 0.65f, 0.14f, 1f),
                        1, new Vector2(0f, 1.9f), new Vector2(0.25f, 2.5f), 0.022f, 8.5f, 6f, true, 0f, 0.65f, 0.86f, 7.5f)
                    : brazierFlameMat;

                var flameGo = new GameObject($"UrnFlamePlume_{i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.position = bz.position + new Vector3(0f, 0.49f, 0f);
                flameGo.transform.rotation = Quaternion.identity;
                flameGo.transform.localScale = new Vector3(0.56f, 0.70f, 0.56f);
                flameGo.GetComponent<MeshFilter>().sharedMesh = shared.FlamePlume;
                MeshRenderer fmr = flameGo.GetComponent<MeshRenderer>();
                fmr.sharedMaterial = flameMat;
                ConfigureStaticRenderer(fmr);

                Color spA = isEastMagmaUrn ? new Color(1f, 0.62f, 0.14f, 0.95f) : spec.SecondaryCol;
                Color spB = isEastMagmaUrn ? new Color(1f, 0.22f, 0.03f, 0.85f) : spec.PrimaryEmitCol;
                AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                    root.transform, $"UrnEmbers_{i + 1}",
                    bz.position + new Vector3(0f, 0.56f, 0f), trim.ParticleAddMat,
                    spA, spB, 10f, 20, 0.6f, 1.2f, 0.32f, 0.68f, 0.024f, 0.048f,
                    ParticleSystemShapeType.Cone, new Vector3(0.11f, 0f, 0f), new Vector3(0f, 0.55f, 0f));

                scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                {
                    target = flameGo.transform,
                    baseScale = flameGo.transform.localScale,
                    pulseAxisGain = new Vector3(0.12f, 0.22f, 0.12f),
                    frequencyHz = 4.4f + i * 0.4f,
                    phaseOffset = i * 1.1f
                });
            }

            // 4. Wire Live Crackling Lightning Arcs (Tempest Sanctum & Null Nexus)
            if (orbPoints.Count >= 6)
            {
                int[][] pairs = id == "TEMPEST_SANCTUM"
                    ? new[] { new[] { 1, 2 }, new[] { 2, 3 }, new[] { 4, 5 }, new[] { 5, 6 }, new[] { 3, 4 }, new[] { 2, 5 } }
                    : new[] { new[] { 1, 2 }, new[] { 2, 3 }, new[] { 4, 5 }, new[] { 5, 6 }, new[] { 3, 4 } };

                for (int b = 0; b < pairs.Length; b++)
                {
                    if (!orbPoints.TryGetValue(pairs[b][0], out Transform sPt) || !orbPoints.TryGetValue(pairs[b][1], out Transform ePt))
                        continue;

                    var boltGo = new GameObject($"ArcBolt_{b + 1}", typeof(LineRenderer));
                    boltGo.transform.SetParent(root.transform, false);
                    LineRenderer lr = boltGo.GetComponent<LineRenderer>();
                    lr.sharedMaterial = trim.LightningBoltMat;
                    ConfigureStaticRenderer(lr);
                    lr.numCapVertices = 2;
                    lr.numCornerVertices = 2;
                    lr.startColor = spec.SecondaryCol;
                    lr.endColor = spec.PrimaryEmitCol;
                    boltList.Add(new ArenaLivingMotion.LightningBoltSpec
                    {
                        line = lr,
                        startPoint = sPt,
                        endPoint = ePt,
                        jagAmplitudeMeters = id == "TEMPEST_SANCTUM" ? 0.16f : 0.12f,
                        retargetIntervalSeconds = id == "TEMPEST_SANCTUM" ? 0.06f + (b % 3) * 0.015f : 0.09f + (b % 3) * 0.02f,
                        widthMeters = id == "TEMPEST_SANCTUM" ? 0.042f : 0.032f
                    });
                }
            }

            // 5. Dynamic Flickering Arena Lights + Ambient Particle Effects
            Light northGlow = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, $"{id}_NorthGlow", new Vector3(0f, 1.45f, 1.85f), spec.LightCol, 1.75f, 6.8f);
            Light rimW = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, $"{id}_RimLightW", new Vector3(-1.62f, 0.88f, 0.15f),
                id == "ANCIENT_BASIN" ? new Color(0.24f, 0.92f, 0.96f, 1f) : spec.LightCol, 1.25f, 4.6f);
            Light rimE = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(
                root.transform, $"{id}_RimLightE", new Vector3(1.62f, 0.88f, 0.15f),
                id == "ANCIENT_BASIN" ? new Color(1.0f, 0.52f, 0.12f, 1f) : spec.LightCol, 1.25f, 4.6f);

            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = northGlow, baseIntensity = 1.70f, pulseAmplitude = 0.42f, frequencyHz = 2.4f, phaseOffset = 0f });
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = rimW, baseIntensity = 1.20f, pulseAmplitude = 0.34f, frequencyHz = 3.1f, phaseOffset = 1.0f });
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = rimE, baseIntensity = 1.20f, pulseAmplitude = 0.34f, frequencyHz = 3.4f, phaseOffset = 2.2f });

            Material pMat = spec.ParticleMode == ParticleSystemRenderMode.Stretch ? trim.ParticleStreakMat : trim.ParticleAddMat;
            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(
                root.transform, $"{id}_AmbientParticles",
                new Vector3(spec.ParticleMode == ParticleSystemRenderMode.Stretch && spec.ParticleVel.x > 1f ? -1.8f : 0f, 0.45f, 0.45f),
                pMat, spec.SecondaryCol, spec.PrimaryEmitCol,
                rateOverTime: 22f, maxParticles: 42, lifetimeMin: 1.4f, lifetimeMax: 2.8f,
                speedMin: spec.ParticleSpeedMin, speedMax: spec.ParticleSpeedMax, sizeMin: 0.035f, sizeMax: 0.080f,
                ParticleSystemShapeType.Donut, new Vector3(2.05f, 0.55f, 0f), spec.ParticleVel,
                renderMode: spec.ParticleMode);

            // 6. Wire ArenaLivingMotion + Clean Physics & Shadow Hygiene
            ArenaLivingMotion motion = root.AddComponent<ArenaLivingMotion>();
            motion.Configure(
                spinList.ToArray(), bobList.ToArray(), swingList.ToArray(),
                lightList.ToArray(), boltList.ToArray(), orbitList.ToArray(), scaleList.ToArray());

            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            string prefabPath = $"{TerrainsArtRoot}/Prefab_Terrain_{id}.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            TerrainSO terrainSo = AssetDatabase.LoadAssetAtPath<TerrainSO>($"{DataTerrainsFolder}/Terrain_{spec.AssetSlug}.asset");
            if (terrainSo != null)
            {
                var so = new SerializedObject(terrainSo);
                so.FindProperty("arenaVisualPrefab").objectReferenceValue = savedPrefab;
                so.FindProperty("groundMaterial").objectReferenceValue = floorMat;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(terrainSo);
            }
        }

        private static Material ResolveMaterialForPart(
            string id, string n, Material floorMat, BiomeMats b, Material moatMat,
            Material fallPrimaryMat, Material magmaCascadeMat, Material bannerOrRayMat,
            Material crystalPrimaryMat, Material magmaCrystalMat)
        {
            if (n.Contains("ArenaFloorDisc")) return floorMat;
            if (n.Contains("Moat") || n.Contains("VoidSingularityVortex")) return moatMat;

            if (n.Contains("Cascade_E") && id == "ANCIENT_BASIN") return magmaCascadeMat;
            if (n.Contains("Cascade") || n.Contains("Waterfall") || n.Contains("PlasmaFall")) return fallPrimaryMat;

            if (n.Contains("Banner") || n.Contains("Pennant") || n.Contains("SunRay") ||
                n.Contains("AuroraMist") || n.Contains("RiftRibbon") || n.Contains("MistVeil") || n.Contains("Sunbeam"))
                return bannerOrRayMat;

            if (id == "ANCIENT_BASIN" && (n.Contains("MagmaBasinCrystal") || n.Contains("Urn_FR") || n.Contains("Urn_BR") ||
                                          n.Contains("_E_CrystalCore") || n.Contains("ME_CrystalCore") || n.Contains("BasinUrn_FR_EmberCore") || n.Contains("BasinUrn_BR_EmberCore")))
                return magmaCrystalMat;

            if (n.Contains("Crystal") || n.Contains("EmberCore") || n.Contains("Orb") ||
                n.Contains("Mushroom") || n.Contains("Flame") || n.Contains("Ice") && n.Contains("Shard"))
                return crystalPrimaryMat;

            if (n.Contains("SunMarble") || n.Contains("Cathedral") || n.Contains("Marble") || n.Contains("SkyMonolithPillar") ||
                n.Contains("SkyIsland") || n.Contains("FloatCloudPillar") || n.Contains("FloatSeraphStone") || n.Contains("BrokenSky") || n.Contains("SkyWingArch"))
                return b.MarbleGold;

            if (n.Contains("Gold") || n.Contains("OrreryGimbal") || n.Contains("ZephyrTurbine") || n.Contains("OrbitStarCore"))
                return b.HammeredGold;

            if (n.Contains("VoidGyroRing") || n.Contains("VoidPylon") || n.Contains("TempestStatorRing") || n.Contains("Silver") || n.Contains("Glacial") && n.Contains("Collar"))
                return b.StormSteel;

            if (n.Contains("Trim") || n.Contains("Rim") || n.Contains("Chain") || n.Contains("Urn") ||
                n.Contains("Collar") || n.Contains("Coil") || n.Contains("TeslaPylon"))
            {
                if (id == "CELESTIAL_COURT" || id == "SKYREACH") return b.HammeredGold;
                if (id == "FROZEN_EXPANSE" || id == "NULL_NEXUS") return b.StormSteel;
                if (id == "UMBRAL_HOLLOW") return b.StormSteel;
                if (id == "TEMPEST_SANCTUM") return b.ForgedBronze;
                return b.VerdigrisBronze;
            }

            if (n.Contains("Iron") || n.Contains("Fence") || n.Contains("Gibbet") || n.Contains("GhostLantern"))
                return b.StormSteel;

            if (n.Contains("Tree")) return b.DarkWood;
            if (n.Contains("CanopyFoliage")) return b.LushFoliage;

            // Default structural masonry by terrain biome
            switch (id)
            {
                case "ANCIENT_BASIN": return n.Contains("BastionTower") ? b.MossyStone : b.Sandstone;
                case "CELESTIAL_COURT":
                case "SKYREACH": return b.MarbleGold;
                case "FLOODED_TEMPLE":
                case "VERDANT_WILDS": return b.MossyStone;
                case "FROZEN_EXPANSE": return b.Glacial;
                case "TEMPEST_SANCTUM": return b.StormSteel;
                case "UMBRAL_HOLLOW": return b.CryptSlate;
                case "NULL_NEXUS": return AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/VolcanicRuins/Materials/Mat_Volcanic_ObsidianCarved_HD.mat") ?? b.StormSteel;
                default: return b.Sandstone;
            }
        }

        private static BiomeMats EnsureBiomeMaterials()
        {
            Texture2D LoadB(string f) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{BiomesTexFolder}/{f}");
            Texture2D LoadM(string f) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{MenuTexFolder}/{f}");
            Texture2D LoadV(string f) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{VolcTexFolder}/{f}");

            Texture2D flatEmit = LoadB("Tex_Biome_Flat_Emit.png");
            return new BiomeMats
            {
                MarbleGold = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_MarbleGold.mat",
                    LoadB("Tex_Biome_MarbleGold_Albedo.png"), LoadB("Tex_Biome_MarbleGold_Normal.png"), flatEmit,
                    Color.white, Color.black, 0f, 1.25f, 0.05f, 0.56f, 0.42f, new Color(1f, 0.92f, 0.72f), 0.28f, 0.24f, 1f, 1f, 0f),
                Sandstone = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_Sandstone.mat",
                    LoadB("Tex_Biome_Sandstone_Albedo.png"), LoadB("Tex_Biome_MarbleGold_Normal.png"), flatEmit,
                    Color.white, Color.black, 0f, 1.28f, 0.08f, 0.42f, 0.25f, new Color(0.95f, 0.78f, 0.52f), 0.24f, 0.20f, 1f, 1f, 0f),
                MossyStone = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_MossyStone.mat",
                    LoadB("Tex_Biome_MossyStone_Albedo.png"), LoadB("Tex_Biome_MossyStone_Normal.png"), flatEmit,
                    Color.white, Color.black, 0f, 1.32f, 0.08f, 0.48f, 0.28f, new Color(0.45f, 0.92f, 0.65f), 0.25f, 0.20f, 1f, 1f, 0f),
                Glacial = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_Glacial.mat",
                    LoadB("Tex_Biome_Glacial_Albedo.png"), LoadB("Tex_Biome_MossyStone_Normal.png"), LoadB("Tex_Biome_Glacial_Emit.png"),
                    Color.white, new Color(0.28f, 0.88f, 1f), 1.35f, 1.32f, 0.06f, 0.80f, 0.58f, new Color(0.55f, 0.94f, 1f), 0.40f, 0.24f, 0.82f, 1.22f, 1.3f),
                StormSteel = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_StormSteel.mat",
                    LoadB("Tex_Biome_StormSteel_Albedo.png"), LoadB("Tex_Biome_StormSteel_Normal.png"), flatEmit,
                    Color.white, Color.black, 0f, 1.25f, 0.05f, 0.74f, 0.80f, new Color(0.52f, 0.84f, 1f), 0.42f, 0.22f, 1f, 1f, 0f),
                CryptSlate = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_CryptSlate.mat",
                    LoadB("Tex_Biome_CryptSlate_Albedo.png"), LoadB("Tex_Biome_MossyStone_Normal.png"), LoadB("Tex_Biome_CryptSlate_Emit.png"),
                    Color.white, new Color(0.78f, 0.28f, 1f), 1.45f, 1.30f, 0.08f, 0.44f, 0.26f, new Color(0.68f, 0.35f, 0.96f), 0.32f, 0.18f, 0.76f, 1.25f, 1.2f),
                DarkWood = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_DarkWood.mat",
                    LoadV("Tex_Volcanic_ObsidianCarved_Albedo.png"), LoadV("Tex_Volcanic_ObsidianCarved_Normal.png"), flatEmit,
                    new Color(0.52f, 0.40f, 0.28f, 1f), Color.black, 0f, 1.35f, 0.12f, 0.30f, 0.14f, new Color(0.55f, 0.48f, 0.32f), 0.18f, 0.18f, 1f, 1f, 0f),
                LushFoliage = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_LushFoliage.mat",
                    LoadM("Tex_Menu_CypressFoliage_HD.png"), LoadM("Tex_Menu_CypressFoliage_Normal_HD.png"), flatEmit,
                    new Color(0.86f, 1.0f, 0.78f, 1f), Color.black, 0f, 1.15f, 0.10f, 0.35f, 0.18f, new Color(0.58f, 0.96f, 0.45f), 0.28f, 0.24f, 1f, 1f, 0f),
                HammeredGold = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_HammeredGold.mat",
                    LoadM("Tex_Menu_HammeredGold_HD.png"), LoadM("Tex_Menu_HammeredGold_Normal_HD.png"), flatEmit,
                    new Color(1.0f, 0.95f, 0.80f, 1f), Color.black, 0f, 1.20f, 0.04f, 0.82f, 0.88f, new Color(1f, 0.88f, 0.45f), 0.48f, 0.24f, 1f, 1f, 0f),
                VerdigrisBronze = CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_VerdigrisBronze.mat",
                    LoadM("Tex_Menu_VerdigrisBronze_HD.png"), LoadM("Tex_Menu_VerdigrisBronze_Normal_HD.png"), flatEmit,
                    Color.white, Color.black, 0f, 1.25f, 0.05f, 0.70f, 0.72f, new Color(0.45f, 0.92f, 0.78f), 0.38f, 0.20f, 1f, 1f, 0f),
                ForgedBronze = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtRoot}/VolcanicRuins/Materials/Mat_Volcanic_ForgedBronze_HD.mat")
                    ?? CreateOrUpdateSurfaceMat($"{BiomesMatFolder}/Mat_Biome_ForgedBronzeFallback.mat",
                        LoadV("Tex_Volcanic_ForgedBronze_Albedo.png"), LoadV("Tex_Volcanic_ForgedBronze_Normal.png"), flatEmit,
                        Color.white, Color.black, 0f, 1.25f, 0.05f, 0.74f, 0.80f, new Color(1f, 0.65f, 0.28f), 0.42f, 0.20f, 1f, 1f, 0f),
            };
        }

        private static Material CreateOrUpdateSkyMat(string matPath, ArenaSpec s, Texture2D skyTex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("AAOH/ArenaSkyDome");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_ZenithColor", s.SkyZenith);
            mat.SetColor("_MidColor", s.SkyMid);
            mat.SetColor("_HorizonColor", s.SkyHorizon);
            mat.SetColor("_HorizonGlowColor", s.SkyGlow);
            mat.SetFloat("_HorizonGlowStrength", s.SkyGlowStrength);
            mat.SetColor("_CloudTint", s.CloudTint);
            mat.SetFloat("_CloudStrength", s.CloudStrength);
            mat.SetFloat("_CloudSpeed", 0.042f);
            mat.SetFloat("_StarStrength", s.StarStrength);
            mat.SetFloat("_AuroraStrength", s.AuroraStrength);
            mat.SetColor("_AuroraColor", s.AuroraStrength > 0.01f ? s.AuroraCol : Color.cyan);
            mat.SetFloat("_FlashStrength", s.FlashStrength);
            mat.SetColor("_FlashColor", s.FlashStrength > 0.01f ? s.FlashCol : Color.white);
            mat.SetFloat("_FlashSpeed", 1.85f);
            mat.SetFloat("_CelestialSize", s.CelestialSize);
            mat.SetColor("_CelestialColor", s.CelestialSize > 0.005f ? s.CelestialCol : Color.white);
            mat.SetVector("_CelestialDir", new Vector4(0f, 0.42f, 0.91f, 0f));
            mat.SetTexture("_SkyTex", skyTex);
            mat.SetFloat("_SkyTexStrength", skyTex != null ? 0.76f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureFlowFxSafe(
            string matName, Color mainCol, Color secCol, int patternMode,
            Vector2 scrollA, Vector2 scrollB, float waveAmp, float waveFreq, float waveSpeed,
            bool additive, float pinTopEdge, float edgeFade, float alphaGain, float noiseScale)
        {
            return AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial(
                matName, mainCol, secCol, patternMode, scrollA, scrollB,
                waveAmp, waveFreq, waveSpeed, additive, pinTopEdge, edgeFade, alphaGain, noiseScale);
        }

        private static Material CreateOrUpdateSurfaceMat(
            string matPath, Texture2D albedo, Texture2D normalMap, Texture2D emitMap,
            Color baseCol, Color emitCol, float emitStrength, float bumpScale,
            float detailStrength, float smoothness, float specStrength,
            Color rimColor, float rimStrength, float ambientBoost,
            float pulseMin, float pulseMax, float pulseSpeed,
            Color? shockCol = null, float shockSpeed = 0f, float shockStrength = 0f)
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
            mat.SetVector("_ScrollSpeed", Vector4.zero);
            mat.SetFloat("_DetailStrength", detailStrength);
            mat.SetFloat("_DetailScale", 8.5f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SpecStrength", specStrength);
            mat.SetColor("_RimColor", rimColor);
            mat.SetFloat("_RimPower", 3.1f);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetFloat("_AmbientBoost", ambientBoost);
            mat.SetColor("_ShockwaveColor", shockCol ?? emitCol);
            mat.SetFloat("_ShockwaveSpeed", shockSpeed);
            mat.SetFloat("_ShockwaveStrength", shockStrength);
            mat.SetFloat("_AlphaClip", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureAllTextureAndModelImporters()
        {
            string[] allFiles = Directory.GetFiles(TerrainsArtRoot, "*.*", SearchOption.AllDirectories);
            foreach (string full in allFiles)
            {
                string path = full.Replace("\\", "/");
                int idx = path.IndexOf("Assets/", StringComparison.Ordinal);
                if (idx < 0) continue;
                path = path.Substring(idx);
                if (path.Contains("/VolcanicRuins/")) continue; // Already configured

                if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && (path.Contains("/Textures/") || path.Contains("/Biomes/")))
                {
                    if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                    {
                        bool isNormal = path.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                        bool isSky = path.Contains("_Sky_HD.png");
                        bool isFloor = path.Contains("_Floor_");
                        bool isFlatEmit = path.EndsWith("Flat_Emit.png", StringComparison.OrdinalIgnoreCase);

                        TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                        int wantSize = isSky ? 2048 : (isFlatEmit ? 128 : 1024);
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
                else if (path.EndsWith("_Blender.fbx", StringComparison.OrdinalIgnoreCase))
                {
                    if (AssetImporter.GetAtPath(path) is ModelImporter mi)
                    {
                        bool dirty = !Mathf.Approximately(mi.globalScale, 1f) || mi.addCollider || mi.importCameras
                            || mi.importLights || mi.importAnimation || mi.isReadable
                            || mi.materialImportMode != ModelImporterMaterialImportMode.None;
                        if (dirty)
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
            }
        }

        private static Transform FindChildAny(Transform root, params string[] names)
        {
            if (root == null) return null;
            for (int i = 0; i < names.Length; i++)
            {
                if (root.name == names[i]) return root;
            }
            for (int c = 0; c < root.childCount; c++)
            {
                Transform hit = FindChildAny(root.GetChild(c), names);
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

        private static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        private static ArenaSpec[] GetSpecs()
        {
            return new[]
            {
                new ArenaSpec
                {
                    TerrainId = "ANCIENT_BASIN", AssetSlug = "AncientBasin",
                    PrimaryEmitCol = new Color(0.24f, 0.90f, 0.96f, 1f), SecondaryCol = new Color(0.70f, 0.98f, 1f, 1f),
                    RimCol = new Color(0.95f, 0.72f, 0.36f, 1f), LightCol = new Color(0.45f, 0.92f, 0.98f, 1f),
                    SkyZenith = new Color(0.05f, 0.08f, 0.16f, 1f), SkyMid = new Color(0.16f, 0.22f, 0.34f, 1f),
                    SkyHorizon = new Color(0.46f, 0.34f, 0.24f, 1f), SkyGlow = new Color(0.96f, 0.68f, 0.32f, 1f),
                    SkyGlowStrength = 0.56f, CloudTint = new Color(0.32f, 0.28f, 0.36f, 1f), CloudStrength = 0.26f,
                    StarStrength = 0.38f, CelestialSize = 0.18f, CelestialCol = new Color(1.0f, 0.82f, 0.48f, 1f),
                    ParticleVel = new Vector3(0f, 0.42f, 0f), ParticleSpeedMin = 0.25f, ParticleSpeedMax = 0.62f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 14f,
                },
                new ArenaSpec
                {
                    TerrainId = "CELESTIAL_COURT", AssetSlug = "CelestialCourt",
                    PrimaryEmitCol = new Color(0.96f, 0.78f, 0.28f, 1f), SecondaryCol = new Color(1f, 0.96f, 0.72f, 1f),
                    RimCol = new Color(1f, 0.88f, 0.46f, 1f), LightCol = new Color(1f, 0.92f, 0.62f, 1f),
                    SkyZenith = new Color(0.05f, 0.10f, 0.24f, 1f), SkyMid = new Color(0.16f, 0.28f, 0.48f, 1f),
                    SkyHorizon = new Color(0.62f, 0.52f, 0.36f, 1f), SkyGlow = new Color(1f, 0.86f, 0.44f, 1f),
                    SkyGlowStrength = 0.64f, CloudTint = new Color(0.90f, 0.84f, 0.68f, 1f), CloudStrength = 0.32f,
                    StarStrength = 0.68f, AuroraStrength = 0.42f, AuroraCol = new Color(0.96f, 0.84f, 0.42f, 1f),
                    CelestialSize = 0.24f, CelestialCol = new Color(1f, 0.92f, 0.56f, 1f),
                    ParticleVel = new Vector3(0f, 0.38f, 0f), ParticleSpeedMin = 0.22f, ParticleSpeedMax = 0.54f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 16f,
                },
                new ArenaSpec
                {
                    TerrainId = "FLOODED_TEMPLE", AssetSlug = "FloodedTemple",
                    PrimaryEmitCol = new Color(0.18f, 0.94f, 0.92f, 1f), SecondaryCol = new Color(0.65f, 1f, 0.98f, 1f),
                    RimCol = new Color(0.32f, 0.92f, 0.96f, 1f), LightCol = new Color(0.24f, 0.92f, 0.98f, 1f),
                    SkyZenith = new Color(0.02f, 0.06f, 0.11f, 1f), SkyMid = new Color(0.06f, 0.18f, 0.28f, 1f),
                    SkyHorizon = new Color(0.14f, 0.42f, 0.48f, 1f), SkyGlow = new Color(0.28f, 0.88f, 0.96f, 1f),
                    SkyGlowStrength = 0.58f, CloudTint = new Color(0.14f, 0.28f, 0.36f, 1f), CloudStrength = 0.38f,
                    StarStrength = 0.22f, FlashStrength = 0.48f, FlashCol = new Color(0.55f, 0.95f, 1f, 1f),
                    CelestialSize = 0.14f, CelestialCol = new Color(0.55f, 0.95f, 1f, 1f),
                    ParticleVel = new Vector3(0f, 0.48f, 0f), ParticleSpeedMin = 0.32f, ParticleSpeedMax = 0.72f,
                    ParticleMode = ParticleSystemRenderMode.Stretch, OrbitSpeed = 15f,
                },
                new ArenaSpec
                {
                    TerrainId = "FROZEN_EXPANSE", AssetSlug = "FrozenExpanse",
                    PrimaryEmitCol = new Color(0.34f, 0.92f, 1f, 1f), SecondaryCol = new Color(0.84f, 0.98f, 1f, 1f),
                    RimCol = new Color(0.55f, 0.92f, 1f, 1f), LightCol = new Color(0.45f, 0.92f, 1f, 1f),
                    SkyZenith = new Color(0.02f, 0.04f, 0.12f, 1f), SkyMid = new Color(0.06f, 0.14f, 0.28f, 1f),
                    SkyHorizon = new Color(0.18f, 0.32f, 0.48f, 1f), SkyGlow = new Color(0.32f, 0.88f, 0.96f, 1f),
                    SkyGlowStrength = 0.50f, CloudTint = new Color(0.24f, 0.36f, 0.52f, 1f), CloudStrength = 0.25f,
                    StarStrength = 0.72f, AuroraStrength = 0.95f, AuroraCol = new Color(0.22f, 0.98f, 0.78f, 1f),
                    CelestialSize = 0.16f, CelestialCol = new Color(0.65f, 0.95f, 1f, 1f),
                    ParticleVel = new Vector3(0.42f, -0.35f, 0f), ParticleSpeedMin = 0.35f, ParticleSpeedMax = 0.85f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 19f,
                },
                new ArenaSpec
                {
                    TerrainId = "NULL_NEXUS", AssetSlug = "NullNexus",
                    PrimaryEmitCol = new Color(0.72f, 0.30f, 1f, 1f), SecondaryCol = new Color(0.48f, 0.92f, 1f, 1f),
                    RimCol = new Color(0.78f, 0.45f, 1f, 1f), LightCol = new Color(0.72f, 0.38f, 1f, 1f),
                    SkyZenith = new Color(0.01f, 0.01f, 0.04f, 1f), SkyMid = new Color(0.08f, 0.04f, 0.18f, 1f),
                    SkyHorizon = new Color(0.22f, 0.09f, 0.34f, 1f), SkyGlow = new Color(0.75f, 0.32f, 1f, 1f),
                    SkyGlowStrength = 0.65f, CloudTint = new Color(0.34f, 0.15f, 0.52f, 1f), CloudStrength = 0.30f,
                    StarStrength = 0.95f, AuroraStrength = 0.55f, AuroraCol = new Color(0.62f, 0.24f, 1f, 1f),
                    CelestialSize = 0.22f, CelestialCol = new Color(0.78f, 0.42f, 1f, 1f),
                    ParticleVel = new Vector3(0f, 0.35f, 0f), ParticleSpeedMin = 0.22f, ParticleSpeedMax = 0.55f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 22f,
                },
                new ArenaSpec
                {
                    TerrainId = "SKYREACH", AssetSlug = "Skyreach",
                    PrimaryEmitCol = new Color(0.28f, 0.96f, 0.84f, 1f), SecondaryCol = new Color(0.88f, 1f, 0.94f, 1f),
                    RimCol = new Color(0.68f, 1f, 0.90f, 1f), LightCol = new Color(0.65f, 1f, 0.86f, 1f),
                    SkyZenith = new Color(0.06f, 0.18f, 0.38f, 1f), SkyMid = new Color(0.18f, 0.42f, 0.68f, 1f),
                    SkyHorizon = new Color(0.56f, 0.74f, 0.86f, 1f), SkyGlow = new Color(0.98f, 0.92f, 0.72f, 1f),
                    SkyGlowStrength = 0.58f, CloudTint = new Color(0.95f, 0.96f, 0.98f, 1f), CloudStrength = 0.42f,
                    StarStrength = 0.14f, CelestialSize = 0.20f, CelestialCol = new Color(1f, 0.94f, 0.72f, 1f),
                    ParticleVel = new Vector3(2.4f, 0.14f, -0.08f), ParticleSpeedMin = 1.8f, ParticleSpeedMax = 3.2f,
                    ParticleMode = ParticleSystemRenderMode.Stretch, OrbitSpeed = 34f,
                },
                new ArenaSpec
                {
                    TerrainId = "TEMPEST_SANCTUM", AssetSlug = "TempestSanctum",
                    PrimaryEmitCol = new Color(0.32f, 0.88f, 1f, 1f), SecondaryCol = new Color(0.75f, 0.96f, 1f, 1f),
                    RimCol = new Color(0.52f, 0.88f, 1f, 1f), LightCol = new Color(0.45f, 0.85f, 1f, 1f),
                    SkyZenith = new Color(0.02f, 0.03f, 0.08f, 1f), SkyMid = new Color(0.07f, 0.10f, 0.22f, 1f),
                    SkyHorizon = new Color(0.18f, 0.24f, 0.38f, 1f), SkyGlow = new Color(0.42f, 0.72f, 1f, 1f),
                    SkyGlowStrength = 0.72f, CloudTint = new Color(0.18f, 0.24f, 0.38f, 1f), CloudStrength = 0.46f,
                    StarStrength = 0.08f, FlashStrength = 1.15f, FlashCol = new Color(0.68f, 0.90f, 1f, 1f),
                    CelestialSize = 0.22f, CelestialCol = new Color(0.45f, 0.85f, 1f, 1f),
                    ParticleVel = new Vector3(0.45f, 0.95f, 0f), ParticleSpeedMin = 0.65f, ParticleSpeedMax = 1.45f,
                    ParticleMode = ParticleSystemRenderMode.Stretch, OrbitSpeed = 24f,
                },
                new ArenaSpec
                {
                    TerrainId = "UMBRAL_HOLLOW", AssetSlug = "UmbralHollow",
                    PrimaryEmitCol = new Color(0.82f, 0.30f, 1f, 1f), SecondaryCol = new Color(0.45f, 1f, 0.76f, 1f),
                    RimCol = new Color(0.78f, 0.34f, 1f, 1f), LightCol = new Color(0.78f, 0.34f, 1f, 1f),
                    SkyZenith = new Color(0.03f, 0.01f, 0.05f, 1f), SkyMid = new Color(0.12f, 0.05f, 0.18f, 1f),
                    SkyHorizon = new Color(0.28f, 0.12f, 0.34f, 1f), SkyGlow = new Color(0.74f, 0.28f, 0.94f, 1f),
                    SkyGlowStrength = 0.62f, CloudTint = new Color(0.22f, 0.10f, 0.30f, 1f), CloudStrength = 0.40f,
                    StarStrength = 0.42f, CelestialSize = 0.22f, CelestialCol = new Color(0.88f, 0.45f, 1f, 1f),
                    ParticleVel = new Vector3(0f, 0.40f, 0f), ParticleSpeedMin = 0.24f, ParticleSpeedMax = 0.60f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 14f,
                },
                new ArenaSpec
                {
                    TerrainId = "VERDANT_WILDS", AssetSlug = "VerdantWilds",
                    PrimaryEmitCol = new Color(0.42f, 1f, 0.48f, 1f), SecondaryCol = new Color(0.95f, 0.98f, 0.46f, 1f),
                    RimCol = new Color(0.62f, 1f, 0.48f, 1f), LightCol = new Color(0.55f, 1f, 0.54f, 1f),
                    SkyZenith = new Color(0.03f, 0.09f, 0.06f, 1f), SkyMid = new Color(0.08f, 0.22f, 0.14f, 1f),
                    SkyHorizon = new Color(0.26f, 0.44f, 0.22f, 1f), SkyGlow = new Color(0.84f, 0.94f, 0.42f, 1f),
                    SkyGlowStrength = 0.60f, CloudTint = new Color(0.22f, 0.38f, 0.22f, 1f), CloudStrength = 0.32f,
                    StarStrength = 0.25f, CelestialSize = 0.18f, CelestialCol = new Color(0.98f, 0.96f, 0.52f, 1f),
                    ParticleVel = new Vector3(0.06f, 0.28f, 0f), ParticleSpeedMin = 0.16f, ParticleSpeedMax = 0.38f,
                    ParticleMode = ParticleSystemRenderMode.Billboard, OrbitSpeed = 13f,
                },
            };
        }
    }
}
