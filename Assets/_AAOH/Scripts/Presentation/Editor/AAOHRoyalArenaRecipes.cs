using System;
using System.Collections.Generic;
using AAOH.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Builds 10 bespoke, brutal, heavily animated 3D battle colosseum prefabs matching every AAOH
    /// TerrainSO's elemental lore, horizon silhouette, and combat atmosphere while framing the duel lane cleanly.
    /// </summary>
    public static class AAOHRoyalArenaRecipes
    {
        private const string MeshesFolder = AAOHRoyalArenaEffectsFactory.TerrainsRoot + "/Meshes";

        public readonly struct SharedMeshes
        {
            public readonly Mesh FloorDisc;
            public readonly Mesh RoyalPlinth;
            public readonly Mesh BronzeTrimRim;
            public readonly Mesh EnergyInlay;
            public readonly Mesh FlutedColumn;
            public readonly Mesh RomanArchIntact;
            public readonly Mesh RomanArchRuined;
            public readonly Mesh GothicArchIntact;
            public readonly Mesh GothicArchBroken;
            public readonly Mesh TieredColosseumArc;
            public readonly Mesh CurvedBalustrade;
            public readonly Mesh GothicIronFence;
            public readonly Mesh MonolithTallA;
            public readonly Mesh MonolithMedB;
            public readonly Mesh IceClusterTall;
            public readonly Mesh IceClusterMed;
            public readonly Mesh FloatingPrism;
            public readonly Mesh StormPylon;
            public readonly Mesh BrazierCup;
            public readonly Mesh GimbalRingOuter;
            public readonly Mesh GimbalRingMid;
            public readonly Mesh GimbalRingInner;
            public readonly Mesh OuterMoatsRing;
            public readonly Mesh HalfMoatsArc;
            public readonly Mesh FlowStripVertical;
            public readonly Mesh FlowStripWide;
            public readonly Mesh GnarledRoot;
            public readonly Mesh MushroomCluster;
            public readonly Mesh SkyDome;
            public readonly Mesh LanternCage;
            public readonly Mesh LanternFlameOrb;
            public readonly Mesh BannerPennant;
            public readonly Mesh VerdantStoneCurb;
            public readonly Mesh BattleSpikesArc;
            public readonly Mesh GiantBattleBlade;
            public readonly Mesh TitanHorn;
            public readonly Mesh FlamePlume;
            public readonly Mesh VortexDisc;
            public readonly Mesh FloatingIsland;
            public readonly Mesh ChainArc;

            public SharedMeshes(
                Mesh floorDisc, Mesh royalPlinth, Mesh bronzeTrimRim, Mesh energyInlay,
                Mesh flutedColumn, Mesh romanArchIntact, Mesh romanArchRuined,
                Mesh gothicArchIntact, Mesh gothicArchBroken, Mesh tieredColosseumArc,
                Mesh curvedBalustrade, Mesh gothicIronFence, Mesh monolithTallA, Mesh monolithMedB,
                Mesh iceClusterTall, Mesh iceClusterMed, Mesh floatingPrism, Mesh stormPylon,
                Mesh brazierCup, Mesh gimbalRingOuter, Mesh gimbalRingMid, Mesh gimbalRingInner,
                Mesh outerMoatsRing, Mesh halfMoatsArc, Mesh flowStripVertical, Mesh flowStripWide,
                Mesh gnarledRoot, Mesh mushroomCluster, Mesh skyDome, Mesh lanternCage, Mesh lanternFlameOrb,
                Mesh bannerPennant, Mesh verdantStoneCurb,
                Mesh battleSpikesArc, Mesh giantBattleBlade, Mesh titanHorn, Mesh flamePlume,
                Mesh vortexDisc, Mesh floatingIsland, Mesh chainArc)
            {
                FloorDisc = floorDisc;
                RoyalPlinth = royalPlinth;
                BronzeTrimRim = bronzeTrimRim;
                EnergyInlay = energyInlay;
                FlutedColumn = flutedColumn;
                RomanArchIntact = romanArchIntact;
                RomanArchRuined = romanArchRuined;
                GothicArchIntact = gothicArchIntact;
                GothicArchBroken = gothicArchBroken;
                TieredColosseumArc = tieredColosseumArc;
                CurvedBalustrade = curvedBalustrade;
                GothicIronFence = gothicIronFence;
                MonolithTallA = monolithTallA;
                MonolithMedB = monolithMedB;
                IceClusterTall = iceClusterTall;
                IceClusterMed = iceClusterMed;
                FloatingPrism = floatingPrism;
                StormPylon = stormPylon;
                BrazierCup = brazierCup;
                GimbalRingOuter = gimbalRingOuter;
                GimbalRingMid = gimbalRingMid;
                GimbalRingInner = gimbalRingInner;
                OuterMoatsRing = outerMoatsRing;
                HalfMoatsArc = halfMoatsArc;
                FlowStripVertical = flowStripVertical;
                FlowStripWide = flowStripWide;
                GnarledRoot = gnarledRoot;
                MushroomCluster = mushroomCluster;
                SkyDome = skyDome;
                LanternCage = lanternCage;
                LanternFlameOrb = lanternFlameOrb;
                BannerPennant = bannerPennant;
                VerdantStoneCurb = verdantStoneCurb;
                BattleSpikesArc = battleSpikesArc;
                GiantBattleBlade = giantBattleBlade;
                TitanHorn = titanHorn;
                FlamePlume = flamePlume;
                VortexDisc = vortexDisc;
                FloatingIsland = floatingIsland;
                ChainArc = chainArc;
            }
        }

        public static SharedMeshes EnsureSharedMeshes()
        {
            Mesh floorDisc = Save("Mesh_RoyalFloorDisc", AAOHRoyalArenaMeshFactory.BuildFloorDiscMesh(1.68f, 0.14f, 48));

            Mesh royalPlinth = Save("Mesh_ArenaObsidianBase", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(1.56f, -0.22f),
                    new Vector2(2.06f, -0.22f),
                    new Vector2(2.10f, -0.14f),
                    new Vector2(1.98f, -0.10f),
                    new Vector2(1.98f, -0.04f),
                    new Vector2(1.88f, -0.01f),
                    new Vector2(1.68f, 0.006f),
                    new Vector2(1.56f, 0.006f)
                }, 48, flatFacets: false));

            Mesh bronzeTrimRim = Save("Mesh_ArenaBevelRim", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(1.64f, 0.002f),
                    new Vector2(1.66f, 0.042f),
                    new Vector2(1.74f, 0.068f),
                    new Vector2(1.86f, 0.056f),
                    new Vector2(1.90f, -0.015f),
                    new Vector2(1.88f, -0.068f),
                    new Vector2(1.76f, -0.068f),
                    new Vector2(1.66f, -0.018f)
                }, 48, flatFacets: false));

            Mesh energyInlay = Save("Mesh_ArenaEnergyInlay", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(1.54f, 0.003f),
                    new Vector2(1.57f, 0.019f),
                    new Vector2(1.64f, 0.019f),
                    new Vector2(1.655f, 0.003f)
                }, 48, flatFacets: false));

            Mesh flutedCol = Save("Mesh_RoyalFlutedColumn", AAOHRoyalArenaMeshFactory.BuildFlutedRoyalColumnMesh(0.115f, 1.38f, 12));
            Mesh romanIntact = Save("Mesh_RoyalRomanArchIntact", AAOHRoyalArenaMeshFactory.BuildRomanArchMesh(0.46f, 1.52f, 0.22f, 0.14f, brokenRightCrown: false));
            Mesh romanRuined = Save("Mesh_RoyalRomanArchRuined", AAOHRoyalArenaMeshFactory.BuildRomanArchMesh(0.48f, 1.56f, 0.24f, 0.15f, brokenRightCrown: true));
            Mesh gothicIntact = Save("Mesh_RoyalGothicArchIntact", AAOHRoyalArenaMeshFactory.BuildGothicPointedArchMesh(0.44f, 1.65f, 0.20f, 0.13f, brokenRight: false));
            Mesh gothicBroken = Save("Mesh_RoyalGothicArchBroken", AAOHRoyalArenaMeshFactory.BuildGothicPointedArchMesh(0.46f, 1.65f, 0.22f, 0.14f, brokenRight: true));
            Mesh colosseumArc = Save("Mesh_ColosseumTieredArc", AAOHRoyalArenaMeshFactory.BuildCurvedTieredArcMesh(24f, 156f, 1.92f, 0.28f, 0.19f, tiers: 3, arcSegments: 20));
            Mesh balustradeArc = Save("Mesh_CurvedBalustradeArc", AAOHRoyalArenaMeshFactory.BuildBalustradeArcMesh(-24f, 24f, 1.82f, 0.34f, postCount: 7, gothicIronSpikes: false));
            Mesh gothicFenceArc = Save("Mesh_GothicIronFenceArc", AAOHRoyalArenaMeshFactory.BuildBalustradeArcMesh(-22f, 22f, 1.82f, 0.38f, postCount: 9, gothicIronSpikes: true));

            Mesh monolithA = Save("Mesh_JaggedMonolithTall", AAOHRoyalArenaMeshFactory.BuildJaggedMonolithMesh(0.24f, 1.48f, 6, seed: 17, tipOffsetX: 0.10f, tipOffsetZ: -0.05f));
            Mesh monolithB = Save("Mesh_JaggedMonolithMed", AAOHRoyalArenaMeshFactory.BuildJaggedMonolithMesh(0.19f, 0.96f, 5, seed: 41, tipOffsetX: -0.07f, tipOffsetZ: 0.04f));

            Mesh iceTall = Save("Mesh_IceClusterTall", AAOHRoyalArenaMeshFactory.BuildFacetedCrystalClusterMesh(0.145f, 1.25f, branchCount: 4, seed: 83));
            Mesh iceMed = Save("Mesh_IceClusterMed", AAOHRoyalArenaMeshFactory.BuildFacetedCrystalClusterMesh(0.115f, 0.78f, branchCount: 3, seed: 109));
            Mesh prism = Save("Mesh_LevitatingPrism", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(0f, -0.22f),
                    new Vector2(0.095f, -0.03f),
                    new Vector2(0.105f, 0.05f),
                    new Vector2(0f, 0.28f)
                }, 6, flatFacets: true));

            Mesh stormPylon = Save("Mesh_StormPylon", AAOHRoyalArenaMeshFactory.BuildStormPylonMesh(1.42f, 0.12f));
            Mesh brazier = Save("Mesh_BronzeBrazierCup", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0.10f, 0f),
                    new Vector2(0.19f, 0.085f),
                    new Vector2(0.15f, 0.11f),
                    new Vector2(0.08f, 0.05f),
                    new Vector2(0f, 0.05f)
                }, 8, flatFacets: true));

            Mesh gimbalOuter = Save("Mesh_GimbalRingOuter", AAOHRoyalArenaMeshFactory.BuildGimbalRingMesh(2.26f, 0.08f, 0.06f, 56));
            Mesh gimbalMid = Save("Mesh_GimbalRingMid", AAOHRoyalArenaMeshFactory.BuildGimbalRingMesh(2.04f, 0.065f, 0.05f, 52));
            Mesh gimbalInner = Save("Mesh_GimbalRingInner", AAOHRoyalArenaMeshFactory.BuildGimbalRingMesh(1.86f, 0.05f, 0.042f, 48));

            Mesh outerMoat = Save("Mesh_OuterMoatsRing", AAOHRoyalArenaMeshFactory.BuildOuterWaterRingMesh(1.66f, 2.75f, -0.04f, segTheta: 48, segRadial: 4));
            Mesh halfMoat = Save("Mesh_HalfMoatsArc", AAOHRoyalArenaMeshFactory.BuildOuterWaterRingMesh(1.74f, 2.65f, -0.03f, segTheta: 24, segRadial: 3));

            Mesh stripVert = Save("Mesh_FlowStripVert", AAOHRoyalArenaMeshFactory.BuildFlowStripMesh(0.32f, 1.15f, 0.04f, segX: 8, segY: 12));
            Mesh bannerPennant = Save("Mesh_HeraldicBanner", AAOHRoyalArenaMeshFactory.BuildFlowStripMesh(0.28f, 0.88f, 0.03f, segX: 8, segY: 12, pointedBottom: true));
            Mesh verdantCurb = Save("Mesh_VerdantStoneCurb", AAOHRoyalArenaMeshFactory.BuildCurvedTieredArcMesh(12f, 168f, 1.78f, 0.16f, 0.13f, tiers: 1, arcSegments: 22));
            Mesh stripWide = Save("Mesh_FlowStripWide", AAOHRoyalArenaMeshFactory.BuildFlowStripMesh(2.60f, 0.72f, 0.42f, segX: 16, segY: 8));

            Mesh gnarledRoot = Save("Mesh_GnarledRoot", AAOHRoyalArenaMeshFactory.BuildGnarledRootMesh(0.95f, 0.075f, steps: 10, radialSides: 6, seed: 5));
            Mesh mushroom = Save("Mesh_BiolumMushroom", AAOHRoyalArenaMeshFactory.BuildMushroomClusterMesh(1.0f));
            Mesh skyDome = Save("Mesh_NormalSkyDome", AAOHRoyalArenaMeshFactory.BuildSkySphereMesh(14.5f, 24, 14));

            Mesh lanternCage = Save("Mesh_GothicLanternCage", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(0f, 0.055f),
                    new Vector2(0.105f, 0.055f),
                    new Vector2(0.088f, 0.10f),
                    new Vector2(0.025f, 0.18f),
                    new Vector2(0f, 0.21f)
                }, 6, flatFacets: true));
            Mesh lanternOrb = Save("Mesh_GothicLanternFlame", AAOHRoyalArenaMeshFactory.BuildLatheMesh(
                new[]
                {
                    new Vector2(0f, -0.10f),
                    new Vector2(0.068f, -0.02f),
                    new Vector2(0.062f, 0.035f),
                    new Vector2(0f, 0.075f)
                }, 8, flatFacets: false));

            Mesh battleSpikesArc = Save("Mesh_BattleSpikeCrown", AAOHRoyalArenaMeshFactory.BuildBattleSpikeCrownMesh(-25f, 25f, 1.88f, 0.44f, 7, 15f));
            Mesh giantBlade = Save("Mesh_GiantBattleBlade", AAOHRoyalArenaMeshFactory.BuildGiantBattleBladeMesh(2.05f, 0.14f, 0.07f));
            Mesh titanHorn = Save("Mesh_TitanBattleHorn", AAOHRoyalArenaMeshFactory.BuildTitanHornMesh(0.24f, 2.35f, steps: 10, sides: 6, curveX: 0.56f));
            Mesh flamePlume = Save("Mesh_RoaringFlamePlume", AAOHRoyalArenaMeshFactory.BuildFlamePlumeMesh(0.16f, 0.62f));
            Mesh vortexDisc = Save("Mesh_ArenaVortexDisc", AAOHRoyalArenaMeshFactory.BuildVortexDiscMesh(2.75f, 44));
            Mesh floatingIsland = Save("Mesh_FloatingRockIsland", AAOHRoyalArenaMeshFactory.BuildFloatingRockIslandMesh(0.65f, 1.05f, seed: 313));
            Mesh chainArc = Save("Mesh_WarChainArc", AAOHRoyalArenaMeshFactory.BuildChainLinkArcMesh(0.62f, 0.20f, 0.032f, linkCount: 9));

            return new SharedMeshes(
                floorDisc, royalPlinth, bronzeTrimRim, energyInlay,
                flutedCol, romanIntact, romanRuined, gothicIntact, gothicBroken,
                colosseumArc, balustradeArc, gothicFenceArc, monolithA, monolithB,
                iceTall, iceMed, prism, stormPylon, brazier,
                gimbalOuter, gimbalMid, gimbalInner, outerMoat, halfMoat,
                stripVert, stripWide, gnarledRoot, mushroom, skyDome, lanternCage, lanternOrb,
                bannerPennant, verdantCurb,
                battleSpikesArc, giantBlade, titanHorn, flamePlume, vortexDisc, floatingIsland, chainArc);
        }

        public static GameObject BuildArenaPrefab(
            TerrainSO terrain,
            SharedMeshes m,
            AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            string prefabPath)
        {
            string tid = terrain.TerrainId;
            var root = new GameObject($"Prefab_Terrain_{tid}");

            var spinList = new List<ArenaLivingMotion.SpinElement>();
            var bobList = new List<ArenaLivingMotion.BobElement>();
            var swingList = new List<ArenaLivingMotion.SwingElement>();
            var lightList = new List<ArenaLivingMotion.PulseLightElement>();
            var boltList = new List<ArenaLivingMotion.LightningBoltSpec>();
            var orbitList = new List<ArenaLivingMotion.OrbitElement>();
            var scaleList = new List<ArenaLivingMotion.PulseScaleElement>();

            switch (tid)
            {
                case "VOLCANIC_RUINS":
                    BuildVolcanicRuins(root.transform, m, trim, spinList, bobList, lightList, orbitList, scaleList);
                    break;
                case "CELESTIAL_COURT":
                    BuildCelestialCourt(root.transform, m, trim, spinList, bobList, lightList, orbitList, scaleList);
                    break;
                case "FLOODED_TEMPLE":
                    BuildFloodedTemple(root.transform, m, trim, spinList, bobList, lightList, orbitList, scaleList);
                    break;
                case "FROZEN_EXPANSE":
                    BuildFrozenExpanse(root.transform, m, trim, spinList, bobList, lightList, boltList, orbitList, scaleList);
                    break;
                case "UMBRAL_HOLLOW":
                    BuildUmbralHollow(root.transform, m, trim, spinList, swingList, lightList, boltList, orbitList, scaleList);
                    break;
                case "ANCIENT_BASIN":
                    BuildAncientBasin(root.transform, m, trim, spinList, bobList, lightList, orbitList, scaleList);
                    break;
                case "NULL_NEXUS":
                    BuildNullNexus(root.transform, m, trim, spinList, bobList, lightList, boltList, orbitList, scaleList);
                    break;
                case "SKYREACH":
                    BuildSkyreach(root.transform, m, trim, spinList, bobList, lightList, orbitList);
                    break;
                case "TEMPEST_SANCTUM":
                    BuildTempestSanctum(root.transform, m, trim, spinList, bobList, lightList, boltList, orbitList, scaleList);
                    break;
                default:
                    BuildVerdantWilds(root.transform, m, trim, spinList, bobList, lightList, orbitList, scaleList);
                    break;
            }

            if (spinList.Count > 0 || bobList.Count > 0 || swingList.Count > 0 || lightList.Count > 0
                || boltList.Count > 0 || orbitList.Count > 0 || scaleList.Count > 0)
            {
                var motion = root.AddComponent<ArenaLivingMotion>();
                motion.Configure(
                    spinList.ToArray(),
                    bobList.ToArray(),
                    swingList.ToArray(),
                    lightList.ToArray(),
                    boltList.ToArray(),
                    orbitList.ToArray(),
                    scaleList.ToArray());
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        // -----------------------------------------------------------------------------------------
        // 1. VOLCANIC RUINS — Fierce Caldera Horns + Roaring Fire Braziers + Swirling Lava Vortex
        // -----------------------------------------------------------------------------------------
        private static void BuildVolcanicRuins(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("VOLCANIC_RUINS",
                new Color(1.0f, 0.36f, 0.06f, 1f), 1.65f, 0.50f, 0.16f, new Color(1.0f, 0.45f, 0.12f, 1f),
                new Color(1.0f, 0.58f, 0.10f, 1f), shockSpeed: 0.48f, shockStrength: 1.45f);
            Material lavaCrystal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_EmberCrystal_VOLCANIC",
                new Color(1.0f, 0.38f, 0.05f, 1f), new Color(1.0f, 0.30f, 0.02f, 1f), 1.85f, 2.2f, 0.85f);
            Material fireFlameMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_BrazierFire_VOLCANIC",
                new Color(1.0f, 0.28f, 0.02f, 0.88f), new Color(1.0f, 0.88f, 0.24f, 1.0f),
                patternMode: 1, new Vector2(0.0f, -1.2f), new Vector2(0.08f, -0.7f), 0.028f, 5.5f, 6.0f, additive: true, edgeFade: 0.22f, alphaGain: 1.35f);
            Material lavaMoatMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_LavaVortex_VOLCANIC",
                new Color(0.86f, 0.14f, 0.02f, 0.94f), new Color(1.0f, 0.84f, 0.18f, 1.0f),
                patternMode: 3, new Vector2(0.18f, 0.0f), new Vector2(0.46f, 0f), 0.015f, 4.0f, 2.2f, additive: false, edgeFade: 0.5f, alphaGain: 1.25f, noiseScale: 5f);
            Material lavaFallMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_LavaFall_VOLCANIC",
                new Color(1.0f, 0.26f, 0.02f, 0.88f), new Color(1.0f, 0.90f, 0.28f, 1.0f),
                patternMode: 1, new Vector2(0f, 0.95f), new Vector2(0.05f, 0.65f), 0.02f, 5.5f, 3.8f, additive: true, edgeFade: 0.35f, alphaGain: 1.35f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("VOLCANIC_RUINS",
                new Color(0.06f, 0.02f, 0.03f, 1f), new Color(0.24f, 0.06f, 0.04f, 1f), new Color(0.55f, 0.16f, 0.04f, 1f),
                new Color(1.0f, 0.40f, 0.06f, 1f), 1.05f, new Color(0.55f, 0.16f, 0.08f, 1f), 0.48f, 0.05f, 0.12f,
                flashStrength: 0.85f, flashColor: new Color(1.0f, 0.45f, 0.12f, 1f), flashSpeed: 1.9f,
                celestialSize: 0.22f, celestialColor: new Color(1.0f, 0.36f, 0.06f, 1f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.Obsidian, trim.CopperBronze, lavaCrystal);

            // Swirling molten magma caldera vortex engulfing the pit
            CreatePlacedMesh("MagmaCalderaVortex", root, m.VortexDisc, lavaMoatMat, new Vector3(0f, -0.028f, 0f), Quaternion.identity, Vector3.one * 1.32f);

            // Wicked serrated obsidian spike battlements along West & East rim
            CreatePlacedMesh("VolcanicSpikes_W", root, m.BattleSpikesArc, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one);
            CreatePlacedMesh("VolcanicSpikes_E", root, m.BattleSpikesArc, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            // Twin colossal curving Obsidian Caldera Dragon-Horns framing back skyline!
            CreatePlacedMesh("VolcanoTitanHorn_W", root, m.TitanHorn, trim.Obsidian,
                new Vector3(-1.95f, -0.05f, 1.85f), Quaternion.Euler(4f, 148f, 0f), Vector3.one * 1.18f);
            CreatePlacedMesh("VolcanoTitanHorn_E", root, m.TitanHorn, trim.Obsidian,
                new Vector3(1.95f, -0.05f, 1.85f), Quaternion.Euler(4f, 32f, 0f), Vector3.one * 1.18f);

            // Symmetric shattered obsidian magma arches pouring burning lava curtains!
            CreatePlacedMesh("NorthRuinedLavaGate_L", root, m.RomanArchRuined, trim.Obsidian,
                new Vector3(-1.32f, 0f, 1.82f), Quaternion.Euler(0f, 32f, -4f), Vector3.one * 0.96f);
            CreatePlacedMesh("NorthRuinedLavaGate_R", root, m.RomanArchRuined, trim.Obsidian,
                new Vector3(1.32f, 0f, 1.82f), Quaternion.Euler(0f, 148f, -4f), Vector3.one * 0.96f);
            CreatePlacedMesh("LavaCascade_L", root, m.FlowStripVertical, lavaFallMat,
                new Vector3(-1.30f, 0.56f, 1.80f), Quaternion.Euler(0f, 32f, 0f), new Vector3(0.88f, 0.92f, 1f));
            CreatePlacedMesh("LavaCascade_R", root, m.FlowStripVertical, lavaFallMat,
                new Vector3(1.30f, 0.56f, 1.80f), Quaternion.Euler(0f, -32f, 0f), new Vector3(0.88f, 0.92f, 1f));

            // Jagged basalt crags + heavy draped war-chains
            float[] mAngles = { 16f, 64f, 116f, 164f };
            for (int i = 0; i < mAngles.Length; i++)
            {
                Vector3 pos = RadialPos(mAngles[i], i == 1 || i == 2 ? 2.15f : 1.96f, -0.05f);
                CreatePlacedMesh($"CalderaSpike_{i + 1}", root, i == 1 || i == 2 ? m.MonolithTallA : m.MonolithMedB,
                    trim.Obsidian, pos, RadialInwardRot(mAngles[i]) * Quaternion.Euler(-10f, i * 24f, 0f), Vector3.one * (i == 1 || i == 2 ? 1.15f : 0.88f));
            }
            CreatePlacedMesh("WarChain_W", root, m.ChainArc, trim.CopperBronze, new Vector3(-1.55f, 0.62f, 0.92f), Quaternion.Euler(0f, 70f, 0f), Vector3.one);
            CreatePlacedMesh("WarChain_E", root, m.ChainArc, trim.CopperBronze, new Vector3(1.55f, 0.62f, 0.92f), Quaternion.Euler(0f, -70f, 0f), Vector3.one);

            // 4 Roaring Bronze Fire Braziers with fiercely pulsing flame tongues!
            float[] brazierAngles = { 26f, 72f, 108f, 154f };
            for (int b = 0; b < brazierAngles.Length; b++)
            {
                Vector3 bPos = RadialPos(brazierAngles[b], 1.78f, 0.04f);
                CreatePlacedMesh($"LavaBrazier_{b + 1}", root, m.BrazierCup, trim.CopperBronze, bPos, Quaternion.identity, Vector3.one * 1.1f);
                Vector3 fPos = bPos + new Vector3(0f, 0.08f, 0f);
                Vector3 flameScale = new Vector3(0.68f, 1.05f, 0.68f);
                GameObject flame = CreatePlacedMesh($"BrazierFlame_{b + 1}", root, m.FlamePlume, fireFlameMat, fPos, Quaternion.Euler(0f, b * 45f, 0f), flameScale);
                scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                {
                    target = flame.transform, baseScale = flameScale,
                    pulseAxisGain = new Vector3(0.10f, 0.34f, 0.10f), frequencyHz = 3.2f + b * 0.4f, phaseOffset = b * 1.1f
                });
            }

            // Distant hovering volcanic rock islands in the smoky eruption sky
            float[] islAngles = { 38f, 74f, 106f, 142f };
            for (int k = 0; k < islAngles.Length; k++)
            {
                Vector3 ip = RadialPos(islAngles[k], 3.15f + (k % 2) * 0.35f, 0.55f + (k % 2) * 0.48f);
                GameObject isl = CreatePlacedMesh($"CalderaFloatCrag_{k + 1}", root, m.FloatingIsland, trim.Obsidian, ip, Quaternion.Euler(0f, k * 55f, 0f), Vector3.one * (0.88f + (k % 2) * 0.25f));
                bobList.Add(new ArenaLivingMotion.BobElement { target = isl.transform, baseLocalPosition = ip, amplitudeMeters = 0.07f, frequencyHz = 0.32f, phaseOffset = k * 1.4f, spinYDegreesPerSecond = 8f });
            }

            // 6 Orbiting fiery cinder boulders whipping continuously in opposing planes!
            for (int c = 0; c < 6; c++)
            {
                GameObject cinder = CreatePlacedMesh($"OrbitingCinder_{c + 1}", root, m.FloatingPrism,
                    c % 2 == 0 ? lavaCrystal : trim.Obsidian, Vector3.zero, Quaternion.Euler(18f, c * 45f, 12f), new Vector3(0.85f, 1.2f, 0.85f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = cinder.transform, orbitCenter = new Vector3(0f, 1.35f, 0.55f),
                    radiusMeters = c < 3 ? 2.18f : 2.48f, heightAmplitude = 0.18f,
                    degreesPerSecond = c < 3 ? 26f : -19f, bobFrequencyHz = 0.65f,
                    initialAngleDeg = c * 60f, tiltXDeg = c < 3 ? 10f : -12f, tiltZDeg = c < 3 ? -8f : 10f, selfSpinDegPerSec = 55f
                });
            }

            Light magmaLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "VolcanicNorthGlow",
                new Vector3(0f, 1.15f, 1.95f), new Color(1.0f, 0.38f, 0.08f, 1f), 2.15f, 6.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = magmaLight, baseIntensity = 2.0f, pulseAmplitude = 0.65f, frequencyHz = 2.1f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "VolcanicBlazingEmbers",
                new Vector3(0f, 0.05f, 0.45f), trim.ParticleAddMat,
                new Color(1.0f, 0.62f, 0.12f, 0.98f), new Color(1.0f, 0.18f, 0.02f, 0.90f),
                rateOverTime: 16f, maxParticles: 34, lifetimeMin: 1.6f, lifetimeMax: 2.9f,
                speedMin: 0.45f, speedMax: 0.95f, sizeMin: 0.045f, sizeMax: 0.105f,
                ParticleSystemShapeType.Donut, new Vector3(1.88f, 0.25f, 0f), new Vector3(0.12f, 0.65f, 0f), gravity: -0.10f);

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "VolcanicScorchSparks",
                new Vector3(0f, 2.5f, 0.85f), trim.ParticleStreakMat,
                new Color(1.0f, 0.48f, 0.10f, 0.72f), new Color(0.65f, 0.22f, 0.12f, 0.55f),
                rateOverTime: 9f, maxParticles: 20, lifetimeMin: 1.8f, lifetimeMax: 2.8f,
                speedMin: 0.20f, speedMax: 0.45f, sizeMin: 0.03f, sizeMax: 0.06f,
                ParticleSystemShapeType.Box, new Vector3(3.6f, 0.3f, 2.8f), new Vector3(0.18f, -0.35f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 2. CELESTIAL COURT — Angelic Greatsword Shrine + Twin Solar Eclipse Halos + Orbiting Runeblades
        // -----------------------------------------------------------------------------------------
        private static void BuildCelestialCourt(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("CELESTIAL_COURT",
                new Color(1.0f, 0.84f, 0.34f, 1f), 0.72f, 0.54f, 0.10f, new Color(1.0f, 0.92f, 0.65f, 1f),
                new Color(1.0f, 0.88f, 0.38f, 1f), shockSpeed: 0.42f, shockStrength: 1.25f);
            Material prismMat = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_SolarPrism_CELESTIAL",
                new Color(0.92f, 0.84f, 0.52f, 1f), new Color(1.0f, 0.76f, 0.20f, 1f), 1.25f, 1.8f, 0.80f);
            Material sunRayMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_SunRays_CELESTIAL",
                new Color(1.0f, 0.88f, 0.42f, 0.22f), new Color(1.0f, 0.98f, 0.78f, 0.38f),
                patternMode: 2, new Vector2(0.03f, -0.06f), new Vector2(-0.02f, -0.04f), 0.015f, 2.4f, 1.1f, additive: true, edgeFade: 0.8f, alphaGain: 0.85f);
            Material solarVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_SolarVortex_CELESTIAL",
                new Color(1.0f, 0.76f, 0.22f, 0.26f), new Color(1.0f, 0.96f, 0.72f, 0.52f),
                patternMode: 3, new Vector2(0.14f, 0f), new Vector2(0.45f, 0f), 0.01f, 3.0f, 1.8f, additive: true, edgeFade: 0.4f, alphaGain: 1.0f, noiseScale: 6f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("CELESTIAL_COURT",
                new Color(0.14f, 0.22f, 0.45f, 1f), new Color(0.46f, 0.45f, 0.58f, 1f), new Color(0.92f, 0.76f, 0.44f, 1f),
                new Color(1.0f, 0.90f, 0.48f, 1f), 0.85f, new Color(1.0f, 0.90f, 0.72f, 1f), 0.38f, 0.03f, 0.25f,
                celestialSize: 0.28f, celestialColor: new Color(1.0f, 0.88f, 0.46f, 1f), celestialDir: new Vector3(0f, 0.38f, 0.92f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.IvoryMarble, trim.Gold, prismMat);

            // Radiant golden solar mandala vortex pulsing silently beneath the marble pit rim
            CreatePlacedMesh("SolarSanctumVortex", root, m.VortexDisc, solarVortexMat, new Vector3(0f, -0.015f, 0f), Quaternion.identity, Vector3.one * 1.02f);

            // Grand flanking marble colonnade arches & gold-rimmed curved balustrades
            CreatePlacedMesh("CelestialColonnade_NW", root, m.RomanArchIntact, trim.IvoryMarble,
                new Vector3(-1.28f, 0f, 1.76f), Quaternion.Euler(0f, 34f, 0f), new Vector3(0.98f, 1.12f, 0.98f));
            CreatePlacedMesh("CelestialColonnade_NE", root, m.RomanArchIntact, trim.IvoryMarble,
                new Vector3(1.28f, 0f, 1.76f), Quaternion.Euler(0f, -34f, 0f), new Vector3(0.98f, 1.12f, 0.98f));
            CreatePlacedMesh("CelestialBalustrade_W", root, m.CurvedBalustrade, trim.IvoryMarble, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one);
            CreatePlacedMesh("CelestialBalustrade_E", root, m.CurvedBalustrade, trim.IvoryMarble, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one);
            CreatePlacedMesh("CelestialGoldSpikes_W", root, m.BattleSpikesArc, trim.Gold, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one * 1.04f);
            CreatePlacedMesh("CelestialGoldSpikes_E", root, m.BattleSpikesArc, trim.Gold, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one * 1.04f);

            // 6 Monumental Angelic Golden Greatswords planted into outer guardian shrines!
            float[] swordAngles = { 18f, 48f, 70f, 110f, 132f, 162f };
            for (int s = 0; s < swordAngles.Length; s++)
            {
                Vector3 sPos = RadialPos(swordAngles[s], 2.02f, -0.04f);
                Quaternion rot = RadialInwardRot(swordAngles[s]) * Quaternion.Euler(s < 2 || s > 3 ? -10f : -4f, 0f, 0f);
                CreatePlacedMesh($"CelestialTitanSword_{s + 1}", root, m.GiantBattleBlade, trim.Gold, sPos, rot,
                    Vector3.one * (s == 2 || s == 3 ? 1.18f : 0.96f));
            }

            // Dual Counter-Rotating Golden Astrolabe Crown Rings towering behind/above Wizard!
            GameObject solarHaloA = CreatePlacedMesh("CelestialSolarHalo_Outer", root, m.GimbalRingOuter, trim.Gold,
                new Vector3(0f, 2.05f, 2.15f), Quaternion.Euler(76f, 0f, 0f), Vector3.one * 0.62f);
            GameObject solarHaloB = CreatePlacedMesh("CelestialSolarHalo_Inner", root, m.GimbalRingMid, prismMat,
                new Vector3(0f, 2.05f, 2.15f), Quaternion.Euler(68f, 0f, 18f), Vector3.one * 0.50f);
            spinList.Add(new ArenaLivingMotion.SpinElement { target = solarHaloA.transform, localAxis = Vector3.up, degreesPerSecond = 22f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = solarHaloB.transform, localAxis = Vector3.up, degreesPerSecond = -34f });

            // 6 Orbiting Solar Judgment Swords/Prisms soaring across the sanctuary
            for (int p = 0; p < 6; p++)
            {
                GameObject blade = CreatePlacedMesh($"OrbitingSolarLance_{p + 1}", root, m.FloatingPrism, prismMat,
                    Vector3.zero, Quaternion.Euler(0f, p * 30f, 0f), new Vector3(0.85f, 1.55f, 0.85f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = blade.transform, orbitCenter = new Vector3(0f, 1.38f, 0.65f),
                    radiusMeters = p < 3 ? 2.05f : 2.38f, heightAmplitude = 0.16f,
                    degreesPerSecond = p < 3 ? 22f : -16f, bobFrequencyHz = 0.55f,
                    initialAngleDeg = p * 60f, tiltXDeg = p < 3 ? 8f : -10f, tiltZDeg = 0f, selfSpinDegPerSec = 42f
                });
            }

            // Descending golden sunbeams + holy starlight motes
            CreatePlacedMesh("SolarGodRay_L", root, m.FlowStripWide, sunRayMat,
                new Vector3(-0.68f, 1.58f, 1.98f), Quaternion.Euler(14f, 12f, -20f), new Vector3(0.68f, 2.2f, 1f));
            CreatePlacedMesh("SolarGodRay_R", root, m.FlowStripWide, sunRayMat,
                new Vector3(0.68f, 1.58f, 1.98f), Quaternion.Euler(14f, -12f, -14f), new Vector3(0.68f, 2.2f, 1f));

            Light sunKey = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "CelestialHaloLight",
                new Vector3(0f, 2.05f, 2.15f), new Color(1.0f, 0.88f, 0.48f, 1f), 1.45f, 6.0f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = sunKey, baseIntensity = 1.4f, pulseAmplitude = 0.32f, frequencyHz = 0.9f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "CelestialGoldenSparks",
                new Vector3(0f, 0.42f, 0.55f), trim.ParticleShardMat,
                new Color(1.0f, 0.92f, 0.48f, 0.92f), new Color(1.0f, 0.98f, 0.88f, 0.80f),
                rateOverTime: 13f, maxParticles: 28, lifetimeMin: 2.0f, lifetimeMax: 3.3f,
                speedMin: 0.18f, speedMax: 0.40f, sizeMin: 0.045f, sizeMax: 0.095f,
                ParticleSystemShapeType.Donut, new Vector3(1.85f, 0.35f, 0f), new Vector3(0f, 0.32f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 3. FLOODED TEMPLE — Spinning Leviathan Maelstrom + Twin Serpent Fangs + Roaring Waterfalls
        // -----------------------------------------------------------------------------------------
        private static void BuildFloodedTemple(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("FLOODED_TEMPLE",
                new Color(0.18f, 0.88f, 1.0f, 1f), 1.05f, 0.58f, 0.14f, new Color(0.28f, 0.90f, 1.0f, 1f),
                new Color(0.24f, 0.92f, 1.0f, 1f), shockSpeed: 0.44f, shockStrength: 1.25f);
            Material aquaCrystal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_AquaCrystal_TEMPLE",
                new Color(0.14f, 0.78f, 0.98f, 1f), new Color(0.12f, 0.88f, 1.0f, 1f), 1.15f, 1.8f, 0.80f);
            Material whirlpoolMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Whirlpool_FLOODED",
                new Color(0.05f, 0.42f, 0.65f, 0.90f), new Color(0.45f, 0.98f, 1.0f, 1.0f),
                patternMode: 3, new Vector2(0.16f, 0f), new Vector2(0.46f, 0f), 0.016f, 4.5f, 2.4f, additive: false, edgeFade: 0.55f, alphaGain: 1.15f, noiseScale: 6f);
            Material waterfallMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Waterfall_FLOODED",
                new Color(0.22f, 0.80f, 1.0f, 0.70f), new Color(0.88f, 0.99f, 1.0f, 0.96f),
                patternMode: 1, new Vector2(0.0f, 1.15f), new Vector2(0.04f, 0.75f), 0.022f, 6.2f, 4.0f, additive: true, pinTopEdge: 0f, edgeFade: 0.42f, alphaGain: 1.25f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("FLOODED_TEMPLE",
                new Color(0.03f, 0.10f, 0.18f, 1f), new Color(0.08f, 0.24f, 0.34f, 1f), new Color(0.14f, 0.40f, 0.50f, 1f),
                new Color(0.22f, 0.90f, 1.0f, 1f), 0.75f, new Color(0.32f, 0.65f, 0.76f, 1f), 0.42f, 0.04f, 0.10f,
                flashStrength: 0.35f, flashColor: new Color(0.45f, 0.92f, 1.0f, 1f), flashSpeed: 1.1f);

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.TempleStone, trim.CopperBronze, aquaCrystal);

            // Furious spinning oceanic whirlpool maelstrom encircling the drowned arena stone!
            CreatePlacedMesh("SunkenWhirlpoolMaelstrom", root, m.VortexDisc, whirlpoolMat, new Vector3(0f, -0.025f, 0f), Quaternion.identity, Vector3.one * 1.32f);

            // Carving stone aqueduct porticos pouring raging waterfalls cleanly beneath solid arches
            CreatePlacedMesh("TempleArch_NW", root, m.RomanArchIntact, trim.TempleStone,
                new Vector3(-1.30f, 0f, 1.72f), Quaternion.Euler(0f, 36f, 0f), Vector3.one * 0.98f);
            CreatePlacedMesh("TempleArch_NE", root, m.RomanArchIntact, trim.TempleStone,
                new Vector3(1.30f, 0f, 1.72f), Quaternion.Euler(0f, -36f, 0f), Vector3.one * 0.98f);
            CreatePlacedMesh("WaterfallCurtain_NW", root, m.FlowStripVertical, waterfallMat,
                new Vector3(-1.28f, 0.56f, 1.70f), Quaternion.Euler(0f, 36f, 0f), new Vector3(1.04f, 0.96f, 1f));
            CreatePlacedMesh("WaterfallCurtain_NE", root, m.FlowStripVertical, waterfallMat,
                new Vector3(1.28f, 0.56f, 1.70f), Quaternion.Euler(0f, -36f, 0f), new Vector3(1.04f, 0.96f, 1f));

            // Colossal Abyssal Sea-Serpent Fangs curving sharply up from the churning waters
            CreatePlacedMesh("LeviathanFang_W", root, m.TitanHorn, trim.TempleStone,
                new Vector3(-1.95f, -0.05f, 1.68f), Quaternion.Euler(4f, 146f, 0f), Vector3.one * 1.12f);
            CreatePlacedMesh("LeviathanFang_E", root, m.TitanHorn, trim.TempleStone,
                new Vector3(1.95f, -0.05f, 1.68f), Quaternion.Euler(4f, 34f, 0f), Vector3.one * 1.12f);

            // Serrated temple battlements + War-trident greatswords + Fluted columns
            CreatePlacedMesh("TempleSpikes_W", root, m.BattleSpikesArc, trim.CopperBronze, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one);
            CreatePlacedMesh("TempleSpikes_E", root, m.BattleSpikesArc, trim.CopperBronze, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            float[] colAngles = { 22f, 158f };
            for (int c = 0; c < colAngles.Length; c++)
            {
                Vector3 pos = RadialPos(colAngles[c], 1.88f, -0.05f);
                CreatePlacedMesh($"TempleFlankColumn_{c + 1}", root, m.FlutedColumn, trim.TempleStone, pos, RadialInwardRot(colAngles[c]), Vector3.one * 0.90f);
                Vector3 crysPos = pos + new Vector3(0f, 1.38f, 0f);
                GameObject crys = CreatePlacedMesh($"TempleConduitPrism_{c + 1}", root, m.FloatingPrism, aquaCrystal, crysPos, Quaternion.identity, Vector3.one * 0.92f);
                bobList.Add(new ArenaLivingMotion.BobElement { target = crys.transform, baseLocalPosition = crysPos, amplitudeMeters = 0.055f, frequencyHz = 0.65f, phaseOffset = c * 1.5f, spinYDegreesPerSecond = 28f });

                Vector3 tridentPos = RadialPos(c == 0 ? 44f : 136f, 2.08f, -0.04f);
                CreatePlacedMesh($"AquaGuardianBlade_{c + 1}", root, m.GiantBattleBlade, trim.CopperBronze, tridentPos, RadialInwardRot(c == 0 ? 44f : 136f), Vector3.one * 1.05f);
            }

            // Orbiting sea-rune crystals circling cleanly around the maelstrom
            for (int r = 0; r < 4; r++)
            {
                GameObject orb = CreatePlacedMesh($"MaelstromShard_{r + 1}", root, m.FloatingPrism, aquaCrystal, Vector3.zero, Quaternion.identity, Vector3.one * 0.85f);
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = orb.transform, orbitCenter = new Vector3(0f, 0.95f, 0.55f),
                    radiusMeters = 2.08f, heightAmplitude = 0.14f,
                    degreesPerSecond = 25f, bobFrequencyHz = 0.7f,
                    initialAngleDeg = r * 90f, tiltXDeg = 6f, tiltZDeg = -4f, selfSpinDegPerSec = 45f
                });
            }

            // Sunken rocky sea-stacks looming beyond the horizon
            for (int k = 0; k < 2; k++)
            {
                float ang = k == 0 ? 52f : 128f;
                Vector3 rp = RadialPos(ang, 3.15f, 0.45f);
                CreatePlacedMesh($"SunkenSeaCliff_{k + 1}", root, m.FloatingIsland, trim.TempleStone, rp, Quaternion.Euler(0f, k * 45f, 0f), Vector3.one * 0.95f);
            }

            Light aquaLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "TemplePoolGlow",
                new Vector3(0f, 1.05f, 1.95f), new Color(0.18f, 0.92f, 1.0f, 1f), 1.65f, 6.0f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = aquaLight, baseIntensity = 1.6f, pulseAmplitude = 0.35f, frequencyHz = 1.1f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "WaterfallSprayMist",
                new Vector3(0f, 0.08f, 1.52f), trim.ParticleSoftAlphaMat,
                new Color(0.56f, 0.96f, 1.0f, 0.42f), new Color(0.88f, 1.0f, 1.0f, 0.25f),
                rateOverTime: 11f, maxParticles: 24, lifetimeMin: 1.3f, lifetimeMax: 2.2f,
                speedMin: 0.22f, speedMax: 0.45f, sizeMin: 0.25f, sizeMax: 0.52f,
                ParticleSystemShapeType.Box, new Vector3(2.5f, 0.16f, 0.65f), new Vector3(0f, 0.35f, -0.08f));

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "AbyssalAquaSparks",
                new Vector3(0f, 0.15f, 0.45f), trim.ParticleAddMat,
                new Color(0.24f, 0.95f, 1.0f, 0.92f), new Color(0.70f, 1.0f, 1.0f, 0.78f),
                rateOverTime: 12f, maxParticles: 24, lifetimeMin: 1.4f, lifetimeMax: 2.5f,
                speedMin: 0.22f, speedMax: 0.48f, sizeMin: 0.04f, sizeMax: 0.08f,
                ParticleSystemShapeType.Donut, new Vector3(1.88f, 0.28f, 0f), new Vector3(0f, 0.38f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 4. FROZEN EXPANSE — Razor Glacier Horns + Crackling Cryo Lightning + Orbiting Ice Lances
        // -----------------------------------------------------------------------------------------
        private static void BuildFrozenExpanse(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.LightningBoltSpec> boltList,
            List<ArenaLivingMotion.OrbitElement> orbitList, List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("FROZEN_EXPANSE",
                new Color(0.32f, 0.90f, 1.0f, 1f), 1.05f, 0.76f, 0.10f, new Color(0.72f, 0.95f, 1.0f, 1f),
                new Color(0.45f, 0.94f, 1.0f, 1f), shockSpeed: 0.52f, shockStrength: 1.35f);
            Material iceCrystal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_GlacialIce_FROZEN",
                new Color(0.16f, 0.62f, 0.96f, 1f), new Color(0.22f, 0.82f, 1.0f, 1f), 0.78f, 1.6f, 0.86f);
            Material frostStone = AAOHRoyalArenaEffectsFactory.EnsureArenaSurfaceMaterial(
                $"{AAOHRoyalArenaEffectsFactory.MaterialsFolder}/Mat_Trim_FrostStone.mat", trim.StoneGrainTex, null,
                new Color(0.42f, 0.54f, 0.68f, 1f), new Color(0.16f, 0.42f, 0.74f, 1f), 0.18f, 0.14f, 0.62f, 0.38f,
                new Color(0.72f, 0.92f, 1.0f, 1f), 0.44f);
            Material auroraMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Aurora_FROZEN",
                new Color(0.18f, 0.98f, 0.82f, 0.42f), new Color(0.68f, 0.38f, 1.0f, 0.58f),
                patternMode: 2, new Vector2(0.08f, 0.03f), new Vector2(-0.05f, 0.04f), 0.08f, 3.2f, 1.45f, additive: true, edgeFade: 0.9f, alphaGain: 1.25f);
            Material frostVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_FrostVortex_FROZEN",
                new Color(0.18f, 0.75f, 0.98f, 0.35f), new Color(0.85f, 0.98f, 1.0f, 0.68f),
                patternMode: 3, new Vector2(-0.18f, 0f), new Vector2(0.58f, 0f), 0.014f, 4.0f, 2.2f, additive: true, edgeFade: 0.45f, alphaGain: 1.1f, noiseScale: 6f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("FROZEN_EXPANSE",
                new Color(0.02f, 0.04f, 0.14f, 1f), new Color(0.06f, 0.14f, 0.30f, 1f), new Color(0.16f, 0.34f, 0.52f, 1f),
                new Color(0.42f, 0.92f, 1.0f, 1f), 0.72f, new Color(0.45f, 0.68f, 0.88f, 1f), 0.25f, 0.03f, 1.0f,
                auroraStrength: 0.95f, auroraColor: new Color(0.24f, 0.98f, 0.85f, 1f),
                celestialSize: 0.18f, celestialColor: new Color(0.55f, 0.95f, 1.0f, 1f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, frostStone, trim.SilverTitanium, iceCrystal);

            // Swirling glacial cyclone ice ring around the pit
            CreatePlacedMesh("GlacialCyroVortex", root, m.VortexDisc, frostVortexMat, new Vector3(0f, -0.02f, 0f), Quaternion.identity, Vector3.one * 1.05f);

            // Serrated glacier ice spikes & razor giant ice-blades rimming the pit!
            CreatePlacedMesh("IceBattleSpikes_W", root, m.BattleSpikesArc, iceCrystal, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one * 1.05f);
            CreatePlacedMesh("IceBattleSpikes_E", root, m.BattleSpikesArc, iceCrystal, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.05f);

            // Sweeping jagged Frost Horns framing left & right skyline
            CreatePlacedMesh("FrostTitanHorn_W", root, m.TitanHorn, iceCrystal,
                new Vector3(-1.92f, -0.05f, 1.72f), Quaternion.Euler(4f, 146f, 0f), Vector3.one * 1.15f);
            CreatePlacedMesh("FrostTitanHorn_E", root, m.TitanHorn, iceCrystal,
                new Vector3(1.92f, -0.05f, 1.72f), Quaternion.Euler(4f, 34f, 0f), Vector3.one * 1.15f);

            // Jagged spire crown + cryo lightning conductors at upper tips
            float[] spireAngles = { 22f, 52f, 70f, 110f, 128f, 158f };
            float[] spireRadii = { 1.88f, 2.04f, 2.18f, 2.18f, 2.04f, 1.88f };
            float[] spireScale = { 0.92f, 1.24f, 1.12f, 1.12f, 1.24f, 0.92f };
            Transform[] frostTips = new Transform[4];
            for (int i = 0; i < spireAngles.Length; i++)
            {
                Vector3 pos = RadialPos(spireAngles[i], spireRadii[i], -0.05f);
                Quaternion rot = RadialInwardRot(spireAngles[i]) * Quaternion.Euler(10f, i * 26f, 0f);
                Mesh cl = (i == 1 || i == 4) ? m.IceClusterTall : m.IceClusterMed;
                GameObject sp = CreatePlacedMesh($"GlacialSpire_{i + 1}", root, cl, iceCrystal, pos, rot, Vector3.one * spireScale[i]);
                if (i >= 1 && i <= 4)
                {
                    var tip = new GameObject($"FrostTip_{i}");
                    tip.transform.SetParent(sp.transform, false);
                    tip.transform.localPosition = new Vector3(0f, i == 1 || i == 4 ? 1.15f : 0.78f, 0f);
                    frostTips[i - 1] = tip.transform;
                }
            }

            // Planted Cryo Greatsword Ice Lances + Hovering floating glacier rocks
            for (int s = 0; s < 2; s++)
            {
                float ang = s == 0 ? 38f : 142f;
                Vector3 bp = RadialPos(ang, 2.0f, -0.04f);
                CreatePlacedMesh($"GlacierIceLance_{s + 1}", root, m.GiantBattleBlade, iceCrystal, bp, RadialInwardRot(ang) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one * 1.1f);

                Vector3 ip = RadialPos(s == 0 ? 54f : 126f, 3.25f, 0.65f);
                GameObject isl = CreatePlacedMesh($"ArcticFloatGlacier_{s + 1}", root, m.FloatingIsland, frostStone, ip, Quaternion.Euler(0f, s * 60f, 0f), Vector3.one);
                bobList.Add(new ArenaLivingMotion.BobElement { target = isl.transform, baseLocalPosition = ip, amplitudeMeters = 0.08f, frequencyHz = 0.35f, phaseOffset = s * 1.7f, spinYDegreesPerSecond = 10f });
            }

            // Crackling cryo static lightning between upper crystal crown spires
            for (int b = 0; b < frostTips.Length - 1; b++)
            {
                if (b == 1) continue; // keep center Wizard hat completely unobstructed; flash left-pair and right-pair + high arch!
                AddBolt(root, trim.LightningBoltMat, frostTips[b], frostTips[b + 1],
                    new Color(0.58f, 0.96f, 1.0f, 0.85f), new Color(0.32f, 0.72f, 1.0f, 0.85f),
                    0.09f, 0.11f, 0.038f, boltList, $"CryoArc_{b + 1}");
            }

            // Dual undulating Aurora ribbons across high sky
            CreatePlacedMesh("AuroraRibbon_North", root, m.FlowStripWide, auroraMat,
                new Vector3(0f, 2.22f, 2.40f), Quaternion.Euler(18f, 0f, 0f), new Vector3(1.38f, 1.05f, 1f));

            // 6 Fast Orbiting Razor Ice Lances whistling continuously around the frost pit
            for (int k = 0; k < 6; k++)
            {
                GameObject shard = CreatePlacedMesh($"OrbitingIceLance_{k + 1}", root, m.FloatingPrism, iceCrystal,
                    Vector3.zero, Quaternion.Euler(78f, k * 60f, 0f), new Vector3(0.72f, 1.48f, 0.72f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = shard.transform, orbitCenter = new Vector3(0f, 1.25f, 0.55f),
                    radiusMeters = k < 3 ? 2.02f : 2.34f, heightAmplitude = 0.16f,
                    degreesPerSecond = k < 3 ? 28f : -22f, bobFrequencyHz = 0.75f,
                    initialAngleDeg = k * 60f, tiltXDeg = k < 3 ? 11f : -9f, tiltZDeg = 6f, selfSpinDegPerSec = 60f
                });
            }

            Light frostLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "FrozenAuroraLight",
                new Vector3(0f, 1.45f, 2.05f), new Color(0.38f, 0.90f, 1.0f, 1f), 1.55f, 6.0f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = frostLight, baseIntensity = 1.5f, pulseAmplitude = 0.35f, frequencyHz = 0.8f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "BlizzardDiamondSnow",
                new Vector3(0f, 2.45f, 0.55f), trim.ParticleShardMat,
                new Color(0.84f, 0.98f, 1.0f, 0.90f), new Color(0.45f, 0.92f, 1.0f, 0.78f),
                rateOverTime: 16f, maxParticles: 34, lifetimeMin: 2.2f, lifetimeMax: 3.6f,
                speedMin: 0.15f, speedMax: 0.35f, sizeMin: 0.045f, sizeMax: 0.095f,
                ParticleSystemShapeType.Box, new Vector3(3.4f, 0.25f, 2.8f), new Vector3(0.32f, -0.58f, -0.05f));

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "GaleIceWindStreaks",
                new Vector3(-1.9f, 0.95f, 1.15f), trim.ParticleStreakMat,
                new Color(0.75f, 0.96f, 1.0f, 0.55f), new Color(0.35f, 0.82f, 1.0f, 0.45f),
                rateOverTime: 9f, maxParticles: 20, lifetimeMin: 0.9f, lifetimeMax: 1.5f,
                speedMin: 1.8f, speedMax: 2.8f, sizeMin: 0.03f, sizeMax: 0.055f,
                ParticleSystemShapeType.Box, new Vector3(0.4f, 1.3f, 2.0f), new Vector3(2.4f, -0.15f, 0f),
                renderMode: ParticleSystemRenderMode.Stretch);
        }

        // -----------------------------------------------------------------------------------------
        // 5. UMBRAL HOLLOW — Shadow-Scythe Necropolis + Abyssal Vortex + Eclipse Moon + Soul Lanterns
        // -----------------------------------------------------------------------------------------
        private static void BuildUmbralHollow(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.SwingElement> swingList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.LightningBoltSpec> boltList,
            List<ArenaLivingMotion.OrbitElement> orbitList, List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("UMBRAL_HOLLOW",
                new Color(0.92f, 0.28f, 1.0f, 1f), 1.45f, 0.48f, 0.14f, new Color(0.86f, 0.42f, 1.0f, 1f),
                new Color(0.92f, 0.24f, 0.98f, 1f), shockSpeed: 0.48f, shockStrength: 1.45f);
            Material lanternGlow = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_UmbralLantern_UMBRAL",
                new Color(0.96f, 0.28f, 0.80f, 1f), new Color(0.95f, 0.20f, 0.88f, 1f), 1.95f, 2.5f, 0.90f);
            Material voidVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_VoidVortex_UMBRAL",
                new Color(0.18f, 0.04f, 0.28f, 0.72f), new Color(0.95f, 0.24f, 0.92f, 0.92f),
                patternMode: 3, new Vector2(-0.15f, 0f), new Vector2(0.42f, 0f), 0.015f, 3.8f, 2.0f, additive: true, edgeFade: 0.55f, alphaGain: 1.15f, noiseScale: 5f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("UMBRAL_HOLLOW",
                new Color(0.04f, 0.01f, 0.07f, 1f), new Color(0.13f, 0.06f, 0.22f, 1f), new Color(0.28f, 0.10f, 0.36f, 1f),
                new Color(0.88f, 0.22f, 0.92f, 1f), 0.85f, new Color(0.35f, 0.16f, 0.46f, 1f), 0.45f, 0.04f, 0.55f,
                flashStrength: 0.70f, flashColor: new Color(0.92f, 0.32f, 0.98f, 1f), flashSpeed: 1.6f,
                celestialSize: 0.25f, celestialColor: new Color(0.96f, 0.26f, 0.85f, 1f), celestialDir: new Vector3(0f, 0.42f, 0.90f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.WroughtIron, trim.SilverTitanium, lanternGlow);

            // Swirling abyssal shadow vortex portal spiraling beneath/behind the pit rim
            CreatePlacedMesh("AbyssalVoidMoat", root, m.VortexDisc, voidVortexMat, new Vector3(0f, -0.025f, 0f), Quaternion.identity, Vector3.one * 1.04f);

            // Gothic spiked iron spear fencing + outer obsidian battle spikes
            CreatePlacedMesh("GothicFence_W", root, m.GothicIronFence, trim.WroughtIron, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one);
            CreatePlacedMesh("GothicFence_E", root, m.GothicIronFence, trim.WroughtIron, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one);
            CreatePlacedMesh("UmbralBattleSpikes_W", root, m.BattleSpikesArc, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one * 1.06f);
            CreatePlacedMesh("UmbralBattleSpikes_E", root, m.BattleSpikesArc, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.06f);

            // Twin colossal Gothic Scythe Horns & symmetric broken Gothic arches framing Wizard!
            CreatePlacedMesh("UmbralScytheHorn_W", root, m.TitanHorn, trim.WroughtIron,
                new Vector3(-1.98f, -0.05f, 1.72f), Quaternion.Euler(4f, 148f, 0f), Vector3.one * 1.18f);
            CreatePlacedMesh("UmbralScytheHorn_E", root, m.TitanHorn, trim.WroughtIron,
                new Vector3(1.98f, -0.05f, 1.72f), Quaternion.Euler(4f, 32f, 0f), Vector3.one * 1.18f);
            CreatePlacedMesh("GothicArch_NW", root, m.GothicArchBroken, trim.WroughtIron,
                new Vector3(-1.28f, 0f, 1.84f), Quaternion.Euler(0f, 34f, 0f), Vector3.one * 1.02f);
            CreatePlacedMesh("GothicArch_NE", root, m.GothicArchBroken, trim.WroughtIron,
                new Vector3(1.28f, 0f, 1.84f), Quaternion.Euler(0f, 146f, 0f), Vector3.one * 1.02f);

            // Giant Executioner Greatswords & Heavy Wrought Iron War-Chains
            CreatePlacedMesh("ShadowExecutionBlade_W", root, m.GiantBattleBlade, trim.WroughtIron,
                RadialPos(155f, 1.94f, -0.04f), RadialInwardRot(155f) * Quaternion.Euler(-12f, 0f, 0f), Vector3.one * 1.05f);
            CreatePlacedMesh("ShadowExecutionBlade_E", root, m.GiantBattleBlade, trim.WroughtIron,
                RadialPos(25f, 1.94f, -0.04f), RadialInwardRot(25f) * Quaternion.Euler(-12f, 0f, 0f), Vector3.one * 1.05f);
            CreatePlacedMesh("GothicChain_W", root, m.ChainArc, trim.WroughtIron, new Vector3(-1.55f, 0.72f, 0.92f), Quaternion.Euler(0f, 70f, 0f), Vector3.one);
            CreatePlacedMesh("GothicChain_E", root, m.ChainArc, trim.WroughtIron, new Vector3(1.55f, 0.72f, 0.92f), Quaternion.Euler(0f, -70f, 0f), Vector3.one);

            // 4 Gothic lampposts with wide-swinging pulsing Soul Lanterns & shadow-lightning between outer posts
            float[] lampAngles = { 32f, 66f, 114f, 148f };
            Transform[] postTips = new Transform[4];
            for (int l = 0; l < lampAngles.Length; l++)
            {
                Vector3 postPos = RadialPos(lampAngles[l], 1.86f, -0.02f);
                Quaternion inward = RadialInwardRot(lampAngles[l]);
                GameObject post = CreatePlacedMesh($"GothicLampPost_{l + 1}", root, m.StormPylon, trim.WroughtIron, postPos, inward, new Vector3(0.74f, 0.94f, 0.74f));
                var tip = new GameObject($"LampArcTip_{l + 1}").transform;
                tip.SetParent(post.transform, false);
                tip.localPosition = new Vector3(0f, 1.38f, 0f);
                postTips[l] = tip;

                var pivot = new GameObject($"LanternPivot_{l + 1}").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = postPos + inward * new Vector3(0f, 1.24f, 0.24f);
                Quaternion baseRot = inward;
                pivot.localRotation = baseRot;

                CreatePlacedMesh("LanternCap", pivot, m.LanternCage, trim.WroughtIron, new Vector3(0f, -0.10f, 0f), Quaternion.identity, Vector3.one);
                GameObject flame = CreatePlacedMesh("LanternFlame", pivot, m.LanternFlameOrb, lanternGlow, new Vector3(0f, -0.14f, 0f), Quaternion.identity, Vector3.one * 1.15f);
                scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                {
                    target = flame.transform, baseScale = Vector3.one * 1.15f,
                    pulseAxisGain = new Vector3(0.18f, 0.28f, 0.18f), frequencyHz = 2.6f + l * 0.3f, phaseOffset = l
                });
                swingList.Add(new ArenaLivingMotion.SwingElement
                {
                    target = pivot, localAxis = Vector3.forward, maxAngleDegrees = 11.5f,
                    frequencyHz = 0.65f + l * 0.08f, phaseOffset = l * 1.3f, baseLocalRotation = baseRot
                });
            }

            // Shadow-lightning arcs snapping along East & West lantern pairs
            AddBolt(root, trim.LightningBoltMat, postTips[0], postTips[1], new Color(0.95f, 0.26f, 0.96f, 0.9f), new Color(0.55f, 0.15f, 0.95f, 0.9f), 0.10f, 0.14f, 0.042f, boltList, "UmbralBolt_E");
            AddBolt(root, trim.LightningBoltMat, postTips[2], postTips[3], new Color(0.95f, 0.26f, 0.96f, 0.9f), new Color(0.55f, 0.15f, 0.95f, 0.9f), 0.10f, 0.14f, 0.042f, boltList, "UmbralBolt_W");

            // 4 Orbiting dark shadow-blade shards slicing through the twilight fog
            for (int r = 0; r < 4; r++)
            {
                GameObject orb = CreatePlacedMesh($"OrbitingShadowBlade_{r + 1}", root, m.FloatingPrism, lanternGlow, Vector3.zero, Quaternion.Euler(24f, r * 90f, 0f), new Vector3(0.75f, 1.45f, 0.75f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = orb.transform, orbitCenter = new Vector3(0f, 1.32f, 0.55f),
                    radiusMeters = 2.08f, heightAmplitude = 0.16f,
                    degreesPerSecond = -24f, bobFrequencyHz = 0.68f,
                    initialAngleDeg = r * 90f, tiltXDeg = -9f, tiltZDeg = 8f, selfSpinDegPerSec = 52f
                });
            }

            Light violetLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "UmbralLanternLight",
                new Vector3(0f, 1.25f, 1.95f), new Color(0.92f, 0.25f, 0.96f, 1f), 1.85f, 6.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = violetLight, baseIntensity = 1.75f, pulseAmplitude = 0.55f, frequencyHz = 1.8f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "UmbralSoulWisps",
                new Vector3(0f, 0.15f, 0.55f), trim.ParticleAddMat,
                new Color(0.92f, 0.26f, 0.95f, 0.88f), new Color(0.45f, 0.12f, 0.85f, 0.72f),
                rateOverTime: 14f, maxParticles: 30, lifetimeMin: 1.8f, lifetimeMax: 3.1f,
                speedMin: 0.18f, speedMax: 0.42f, sizeMin: 0.05f, sizeMax: 0.10f,
                ParticleSystemShapeType.Donut, new Vector3(1.85f, 0.28f, 0f), new Vector3(0f, 0.36f, 0f));

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "UmbralShadowFog",
                new Vector3(0f, 0.08f, 0.55f), trim.ParticleSoftAlphaMat,
                new Color(0.28f, 0.08f, 0.42f, 0.34f), new Color(0.55f, 0.14f, 0.52f, 0.22f),
                rateOverTime: 8f, maxParticles: 20, lifetimeMin: 2.2f, lifetimeMax: 3.6f,
                speedMin: 0.06f, speedMax: 0.15f, sizeMin: 0.35f, sizeMax: 0.65f,
                ParticleSystemShapeType.Donut, new Vector3(1.85f, 0.25f, 0f), new Vector3(0f, 0.12f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 6. ANCIENT BASIN — Brutal Clash of Titans (West Leviathan Frost vs. East Molten Magma!)
        // -----------------------------------------------------------------------------------------
        private static void BuildAncientBasin(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("ANCIENT_BASIN",
                Color.white, 1.15f, 0.42f, 0.14f, new Color(0.95f, 0.78f, 0.46f, 1f),
                new Color(1.0f, 0.72f, 0.32f, 1f), shockSpeed: 0.45f, shockStrength: 1.15f);
            Material crystalAqua = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_AquaSide_ANCIENT",
                new Color(0.14f, 0.76f, 0.85f, 1f), new Color(0.10f, 0.94f, 0.90f, 1f), 1.05f, 1.8f, 0.80f);
            Material crystalMagma = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_MagmaSide_ANCIENT",
                new Color(0.96f, 0.36f, 0.08f, 1f), new Color(1.0f, 0.32f, 0.04f, 1f), 1.35f, 2.0f, 0.80f);
            Material westWater = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_AquaPool_ANCIENT",
                new Color(0.08f, 0.68f, 0.78f, 0.85f), new Color(0.38f, 1.0f, 0.96f, 0.98f),
                patternMode: 0, new Vector2(0.09f, 0.08f), new Vector2(-0.07f, 0.06f), 0.015f, 4.5f, 2.4f, additive: false);
            Material eastLava = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_MagmaPool_ANCIENT",
                new Color(0.95f, 0.24f, 0.03f, 0.92f), new Color(1.0f, 0.82f, 0.22f, 1.0f),
                patternMode: 0, new Vector2(-0.08f, 0.07f), new Vector2(0.05f, 0.06f), 0.012f, 4.0f, 2.0f, additive: false);
            Material fireFlameMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Flame_ANCIENT",
                new Color(1.0f, 0.32f, 0.04f, 0.88f), new Color(1.0f, 0.88f, 0.26f, 1.0f),
                patternMode: 1, new Vector2(0f, -1.1f), new Vector2(0.06f, -0.7f), 0.024f, 5.5f, 5.5f, additive: true, edgeFade: 0.24f, alphaGain: 1.30f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("ANCIENT_BASIN",
                new Color(0.08f, 0.08f, 0.22f, 1f), new Color(0.28f, 0.18f, 0.34f, 1f), new Color(0.62f, 0.38f, 0.28f, 1f),
                new Color(0.96f, 0.56f, 0.24f, 1f), 0.75f, new Color(0.55f, 0.42f, 0.54f, 1f), 0.36f, 0.03f, 0.32f,
                flashStrength: 0.45f, flashColor: new Color(0.95f, 0.65f, 0.35f, 1f), flashSpeed: 1.4f);

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.Sandstone, trim.Gold, crystalAqua);

            // Split opposing Aqua West & Magma East moats + Tiered Colosseum walls & battle spikes!
            CreatePlacedMesh("AncientWestAquaBasin", root, m.HalfMoatsArc, westWater, Vector3.zero, Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.04f);
            CreatePlacedMesh("AncientEastMagmaBasin", root, m.HalfMoatsArc, eastLava, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.04f);
            CreateMesh("ColosseumAmphitheaterTiers", root, m.TieredColosseumArc, trim.Sandstone);
            CreatePlacedMesh("ColosseumSpikes_W", root, m.BattleSpikesArc, crystalAqua, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one);
            CreatePlacedMesh("ColosseumSpikes_E", root, m.BattleSpikesArc, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            // Symmetric shattered Colosseum arches + draped heavy war-chains
            CreatePlacedMesh("ColosseumArch_NW", root, m.RomanArchRuined, trim.Sandstone,
                new Vector3(-1.32f, 0.16f, 2.02f), Quaternion.Euler(0f, 32f, 0f), Vector3.one * 0.96f);
            CreatePlacedMesh("ColosseumArch_NE", root, m.RomanArchRuined, trim.Sandstone,
                new Vector3(1.32f, 0.16f, 2.02f), Quaternion.Euler(0f, 148f, 0f), Vector3.one * 0.96f);
            CreatePlacedMesh("BasinChain_W", root, m.ChainArc, trim.Gold, new Vector3(-1.60f, 0.65f, 0.95f), Quaternion.Euler(0f, 68f, 0f), Vector3.one);
            CreatePlacedMesh("BasinChain_E", root, m.ChainArc, trim.CopperBronze, new Vector3(1.60f, 0.65f, 0.95f), Quaternion.Euler(0f, -68f, 0f), Vector3.one);

            // West Elemental Ice Titan Horn + Giant Crystal Cluster + Greatsword vs. East Basalt Horn + Obsidian Crag + Flaming Brazier!
            CreatePlacedMesh("BasinWestAquaHorn", root, m.TitanHorn, crystalAqua,
                new Vector3(-1.95f, -0.04f, 1.72f), Quaternion.Euler(4f, 146f, 0f), Vector3.one * 1.10f);
            CreatePlacedMesh("BasinEastMagmaHorn", root, m.TitanHorn, trim.Obsidian,
                new Vector3(1.95f, -0.04f, 1.72f), Quaternion.Euler(4f, 34f, 0f), Vector3.one * 1.10f);
            CreatePlacedMesh("AncientAquaSpire_W", root, m.IceClusterMed, crystalAqua,
                RadialPos(156f, 1.88f, -0.02f), RadialInwardRot(156f), Vector3.one * 1.05f);
            CreatePlacedMesh("AncientMagmaMonolith_E", root, m.MonolithMedB, trim.Obsidian,
                RadialPos(24f, 1.88f, -0.02f), RadialInwardRot(24f), Vector3.one * 1.08f);

            CreatePlacedMesh("BasinAquaBlade_W", root, m.GiantBattleBlade, crystalAqua,
                RadialPos(136f, 2.05f, -0.02f), RadialInwardRot(136f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);
            CreatePlacedMesh("BasinMagmaBlade_E", root, m.GiantBattleBlade, crystalMagma,
                RadialPos(44f, 2.05f, -0.02f), RadialInwardRot(44f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);

            Vector3 eBrazPos = RadialPos(30f, 1.78f, 0.04f);
            CreatePlacedMesh("EastMagmaBrazier", root, m.BrazierCup, trim.CopperBronze, eBrazPos, Quaternion.identity, Vector3.one * 1.15f);
            Vector3 eFlameScale = new Vector3(0.70f, 1.02f, 0.70f);
            GameObject brazFire = CreatePlacedMesh("EastBrazierFlame", root, m.FlamePlume, fireFlameMat, eBrazPos + new Vector3(0f, 0.08f, 0f), Quaternion.identity, eFlameScale);
            scaleList.Add(new ArenaLivingMotion.PulseScaleElement { target = brazFire.transform, baseScale = eFlameScale, pulseAxisGain = new Vector3(0.10f, 0.32f, 0.10f), frequencyHz = 3.1f, phaseOffset = 0.5f });

            // Counter-Orbiting Aqua & Magma War-Runes clashing cleanly around the arena!
            for (int q = 0; q < 4; q++)
            {
                bool isAqua = (q % 2 == 0);
                GameObject orb = CreatePlacedMesh($"DualClashOrb_{q + 1}", root, m.FloatingPrism, isAqua ? crystalAqua : crystalMagma,
                    Vector3.zero, Quaternion.identity, Vector3.one * 0.92f);
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = orb.transform, orbitCenter = new Vector3(0f, 1.25f, 0.60f),
                    radiusMeters = isAqua ? 2.04f : 2.30f, heightAmplitude = 0.15f,
                    degreesPerSecond = isAqua ? 25f : -25f, bobFrequencyHz = 0.7f,
                    initialAngleDeg = q * 90f, tiltXDeg = isAqua ? 9f : -9f, tiltZDeg = 0f, selfSpinDegPerSec = 45f
                });
            }

            Light wLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "AncientAquaLight", new Vector3(-1.72f, 1.05f, 1.05f), new Color(0.15f, 0.96f, 0.90f, 1f), 1.55f, 5.2f);
            Light eLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "AncientMagmaLight", new Vector3(1.72f, 1.05f, 1.05f), new Color(1.0f, 0.40f, 0.08f, 1f), 1.65f, 5.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = wLight, baseIntensity = 1.45f, pulseAmplitude = 0.38f, frequencyHz = 1.2f, phaseOffset = 0f });
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = eLight, baseIntensity = 1.55f, pulseAmplitude = 0.45f, frequencyHz = 1.6f, phaseOffset = 1.4f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "AncientAquaMotes",
                new Vector3(-1.35f, 0.15f, 0.85f), trim.ParticleAddMat,
                new Color(0.18f, 0.98f, 0.92f, 0.88f), new Color(0.55f, 1.0f, 0.98f, 0.80f),
                rateOverTime: 8f, maxParticles: 18, lifetimeMin: 1.5f, lifetimeMax: 2.5f,
                speedMin: 0.18f, speedMax: 0.36f, sizeMin: 0.045f, sizeMax: 0.085f,
                ParticleSystemShapeType.Box, new Vector3(0.8f, 0.25f, 1.7f), new Vector3(0f, 0.36f, 0f));

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "AncientMagmaEmbers",
                new Vector3(1.35f, 0.15f, 0.85f), trim.ParticleAddMat,
                new Color(1.0f, 0.58f, 0.12f, 0.92f), new Color(1.0f, 0.22f, 0.04f, 0.82f),
                rateOverTime: 9f, maxParticles: 18, lifetimeMin: 1.5f, lifetimeMax: 2.5f,
                speedMin: 0.20f, speedMax: 0.42f, sizeMin: 0.045f, sizeMax: 0.09f,
                ParticleSystemShapeType.Box, new Vector3(0.8f, 0.25f, 1.7f), new Vector3(0f, 0.42f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 7. NULL NEXUS — Astral Singularity Rift + Fast Gyroscopes + Cracking Plasma Pylon Network
        // -----------------------------------------------------------------------------------------
        private static void BuildNullNexus(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.LightningBoltSpec> boltList,
            List<ArenaLivingMotion.OrbitElement> orbitList, List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("NULL_NEXUS",
                new Color(0.68f, 0.86f, 1.0f, 1f), 1.05f, 0.72f, 0.08f, new Color(0.84f, 0.92f, 1.0f, 1f),
                new Color(0.70f, 0.88f, 1.0f, 1f), shockSpeed: 0.55f, shockStrength: 1.35f);
            Material astralGlow = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_AstralCrystal_NEXUS",
                new Color(0.52f, 0.78f, 1.0f, 1f), new Color(0.58f, 0.82f, 1.0f, 1f), 1.15f, 1.8f, 0.86f);
            Material nexusVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Singularity_NEXUS",
                new Color(0.18f, 0.35f, 0.85f, 0.38f), new Color(0.75f, 0.94f, 1.0f, 0.85f),
                patternMode: 3, new Vector2(0.24f, 0f), new Vector2(0.52f, 0f), 0.015f, 4.5f, 2.6f, additive: true, edgeFade: 0.5f, alphaGain: 1.2f, noiseScale: 7f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("NULL_NEXUS",
                new Color(0.01f, 0.02f, 0.06f, 1f), new Color(0.05f, 0.09f, 0.18f, 1f), new Color(0.14f, 0.22f, 0.38f, 1f),
                new Color(0.66f, 0.84f, 1.0f, 1f), 0.65f, new Color(0.28f, 0.42f, 0.68f, 1f), 0.32f, 0.03f, 1.35f,
                auroraStrength: 0.45f, auroraColor: new Color(0.45f, 0.72f, 1.0f, 1f),
                celestialSize: 0.24f, celestialColor: new Color(0.68f, 0.88f, 1.0f, 1f), celestialDir: new Vector3(0f, 0.42f, 0.90f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.Obsidian, trim.SilverTitanium, astralGlow);

            // Swirling cosmic singularity vortex spinning around pit perimeter
            CreatePlacedMesh("NexusCosmicVortex", root, m.VortexDisc, nexusVortexMat, new Vector3(0f, -0.02f, 0f), Quaternion.identity, Vector3.one * 1.06f);

            // Razor titanium-obsidian battle spikes + 4 Observatory Pylons firing crackling astral bolts!
            CreatePlacedMesh("NexusSpikes_W", root, m.BattleSpikesArc, trim.SilverTitanium, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one);
            CreatePlacedMesh("NexusSpikes_E", root, m.BattleSpikesArc, trim.SilverTitanium, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            float[] pylonAngles = { 28f, 58f, 122f, 152f };
            Transform[] pylonTips = new Transform[4];
            for (int p = 0; p < pylonAngles.Length; p++)
            {
                Vector3 pos = RadialPos(pylonAngles[p], 1.94f, -0.03f);
                Quaternion inward = RadialInwardRot(pylonAngles[p]);
                CreatePlacedMesh($"NexusObservatoryPylon_{p + 1}", root, m.StormPylon, trim.SilverTitanium,
                    pos, inward, new Vector3(0.80f, 0.88f, 0.80f));
                GameObject tip = CreatePlacedMesh($"NexusPylonBeacon_{p + 1}", root, m.LanternFlameOrb, astralGlow,
                    pos + new Vector3(0f, 1.28f, 0f), Quaternion.identity, Vector3.one * 1.08f);
                pylonTips[p] = tip.transform;
                scaleList.Add(new ArenaLivingMotion.PulseScaleElement { target = tip.transform, baseScale = Vector3.one * 1.08f, pulseAxisGain = Vector3.one * 0.18f, frequencyHz = 2.0f + p * 0.25f, phaseOffset = p });
            }

            // Crackling Astral Energy Arcs jumping between East & West observatory towers!
            AddBolt(root, trim.LightningBoltMat, pylonTips[0], pylonTips[1], new Color(0.75f, 0.92f, 1.0f, 0.92f), new Color(0.45f, 0.72f, 1.0f, 0.92f), 0.09f, 0.12f, 0.042f, boltList, "AstralArc_E");
            AddBolt(root, trim.LightningBoltMat, pylonTips[2], pylonTips[3], new Color(0.75f, 0.92f, 1.0f, 0.92f), new Color(0.45f, 0.72f, 1.0f, 0.92f), 0.09f, 0.12f, 0.042f, boltList, "AstralArc_W");

            // Fast counter-rotating giant titanium gyroscope battle rings + elevated astral portal gate
            GameObject ringA = CreatePlacedMesh("GyroscopeRing_Outer", root, m.GimbalRingOuter, trim.SilverTitanium,
                new Vector3(0f, 0.22f, 0f), Quaternion.Euler(16f, 0f, 10f), Vector3.one);
            GameObject ringB = CreatePlacedMesh("GyroscopeRing_Mid", root, m.GimbalRingMid, trim.SilverTitanium,
                new Vector3(0f, 0.26f, 0f), Quaternion.Euler(-18f, 24f, -12f), Vector3.one);
            GameObject ringC = CreatePlacedMesh("GyroscopeRing_Inner", root, m.GimbalRingInner, astralGlow,
                new Vector3(0f, 0.06f, 0f), Quaternion.Euler(8f, 0f, -8f), Vector3.one);
            GameObject haloGate = CreatePlacedMesh("NexusAstralGateRing", root, m.GimbalRingMid, trim.SilverTitanium,
                new Vector3(0f, 1.55f, 2.25f), Quaternion.Euler(78f, 0f, 0f), Vector3.one * 0.68f);

            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringA.transform, localAxis = Vector3.up, degreesPerSecond = 20f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringB.transform, localAxis = new Vector3(0.18f, 1f, 0.12f).normalized, degreesPerSecond = -28f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = ringC.transform, localAxis = Vector3.up, degreesPerSecond = 38f });
            spinList.Add(new ArenaLivingMotion.SpinElement { target = haloGate.transform, localAxis = Vector3.up, degreesPerSecond = 26f });

            // Floating shattered space cliffs + 6 orbiting astral shards
            for (int k = 0; k < 2; k++)
            {
                Vector3 ip = RadialPos(k == 0 ? 44f : 136f, 3.25f, 0.65f);
                GameObject isl = CreatePlacedMesh($"NexusShatteredRock_{k + 1}", root, m.FloatingIsland, trim.Obsidian, ip, Quaternion.Euler(0f, k * 60f, 0f), Vector3.one);
                bobList.Add(new ArenaLivingMotion.BobElement { target = isl.transform, baseLocalPosition = ip, amplitudeMeters = 0.08f, frequencyHz = 0.38f, phaseOffset = k * 1.5f, spinYDegreesPerSecond = 12f });
            }
            for (int i = 0; i < 6; i++)
            {
                GameObject ob = CreatePlacedMesh($"NexusOrbitBlade_{i + 1}", root, m.FloatingPrism, astralGlow, Vector3.zero, Quaternion.identity, new Vector3(0.85f, 1.55f, 0.85f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = ob.transform, orbitCenter = new Vector3(0f, 1.32f, 0.55f),
                    radiusMeters = i < 3 ? 2.02f : 2.38f, heightAmplitude = 0.18f,
                    degreesPerSecond = i < 3 ? 26f : -20f, bobFrequencyHz = 0.65f,
                    initialAngleDeg = i * 60f, tiltXDeg = i < 3 ? 12f : -14f, tiltZDeg = 5f, selfSpinDegPerSec = 50f
                });
            }

            Light nexusLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "NexusAstralLight",
                new Vector3(0f, 1.50f, 1.95f), new Color(0.75f, 0.88f, 1.0f, 1f), 1.55f, 6.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = nexusLight, baseIntensity = 1.5f, pulseAmplitude = 0.35f, frequencyHz = 1.2f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "NexusStarlightMotes",
                new Vector3(0f, 0.35f, 0.35f), trim.ParticleShardMat,
                new Color(0.88f, 0.96f, 1.0f, 0.92f), new Color(0.55f, 0.84f, 1.0f, 0.78f),
                rateOverTime: 14f, maxParticles: 30, lifetimeMin: 1.8f, lifetimeMax: 3.1f,
                speedMin: 0.14f, speedMax: 0.34f, sizeMin: 0.042f, sizeMax: 0.088f,
                ParticleSystemShapeType.Donut, new Vector3(1.94f, 0.32f, 0f), new Vector3(0f, 0.28f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 8. SKYREACH — Shattered Sky-Citadel + Sweeping Gale Vortex + Dragon-Wing Horns + Snapping Banners
        // -----------------------------------------------------------------------------------------
        private static void BuildSkyreach(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("SKYREACH",
                new Color(0.24f, 0.90f, 0.68f, 1f), 0.78f, 0.50f, 0.12f, new Color(0.84f, 0.96f, 0.84f, 1f),
                new Color(0.32f, 0.96f, 0.76f, 1f), shockSpeed: 0.50f, shockStrength: 1.15f);
            Material windCrystal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_WindJade_SKYREACH",
                new Color(0.20f, 0.82f, 0.62f, 1f), new Color(0.22f, 0.94f, 0.70f, 1f), 1.05f, 2.0f, 0.80f);
            Material bannerMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Banner_SKYREACH",
                new Color(0.08f, 0.56f, 0.42f, 0.98f), new Color(0.88f, 0.74f, 0.28f, 1.0f),
                patternMode: 1, new Vector2(0.07f, -0.28f), new Vector2(-0.04f, -0.18f), 0.055f, 5.5f, 5.4f, additive: false, pinTopEdge: 1f, edgeFade: 0.08f, alphaGain: 1.05f);
            Material windVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_Cyclone_SKYREACH",
                new Color(0.25f, 0.85f, 0.70f, 0.28f), new Color(0.88f, 1.0f, 0.92f, 0.65f),
                patternMode: 3, new Vector2(0.30f, 0f), new Vector2(0.65f, 0f), 0.018f, 4.0f, 3.0f, additive: true, edgeFade: 0.45f, alphaGain: 1.1f, noiseScale: 6f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("SKYREACH",
                new Color(0.08f, 0.32f, 0.66f, 1f), new Color(0.26f, 0.56f, 0.86f, 1f), new Color(0.70f, 0.86f, 0.92f, 1f),
                new Color(0.94f, 0.98f, 1.0f, 1f), 0.55f, new Color(0.95f, 0.98f, 1.0f, 1f), 0.46f, 0.08f, 0.0f);

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.Sandstone, trim.Gold, windCrystal);

            // Swirling high-altitude cyclone wind vortex around sky terrace
            CreatePlacedMesh("SkyreachGaleVortex", root, m.VortexDisc, windVortexMat, new Vector3(0f, -0.02f, 0f), Quaternion.identity, Vector3.one * 1.05f);

            // Carved balustrades + Gold-tipped war-spikes + Giant Dragon-Wing Citadel Horns
            CreatePlacedMesh("SkyreachBalustrade_W", root, m.CurvedBalustrade, trim.IvoryMarble, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one);
            CreatePlacedMesh("SkyreachBalustrade_E", root, m.CurvedBalustrade, trim.IvoryMarble, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one);
            CreatePlacedMesh("SkyreachSpikes_W", root, m.BattleSpikesArc, trim.Gold, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one * 1.05f);
            CreatePlacedMesh("SkyreachSpikes_E", root, m.BattleSpikesArc, trim.Gold, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one * 1.05f);
            CreatePlacedMesh("SkyDragonHorn_W", root, m.TitanHorn, trim.IvoryMarble,
                new Vector3(-1.98f, -0.04f, 1.72f), Quaternion.Euler(4f, 148f, 0f), Vector3.one * 1.15f);
            CreatePlacedMesh("SkyDragonHorn_E", root, m.TitanHorn, trim.IvoryMarble,
                new Vector3(1.98f, -0.04f, 1.72f), Quaternion.Euler(4f, 32f, 0f), Vector3.one * 1.15f);

            // 6 Wind Obelisk Columns flying fiercely snapping banners + Jade Guardian Swords!
            float[] pillarAngles = { 26f, 58f, 80f, 100f, 122f, 154f };
            for (int p = 0; p < pillarAngles.Length; p++)
            {
                Vector3 pos = RadialPos(pillarAngles[p], 1.92f, -0.02f);
                Quaternion rot = RadialInwardRot(pillarAngles[p]);
                float hScale = (p == 1 || p == 4) ? 1.22f : ((p == 2 || p == 3) ? 1.32f : 1.0f);
                CreatePlacedMesh($"SkyObelisk_{p + 1}", root, m.FlutedColumn, trim.IvoryMarble, pos, rot, new Vector3(0.88f, hScale, 0.88f));

                Vector3 banPos = pos + rot * new Vector3(0f, 0.76f * hScale, 0.14f);
                CreatePlacedMesh($"WindBanner_{p + 1}", root, m.BannerPennant, bannerMat, banPos, rot * Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.76f, 0.78f, 1f));
            }
            CreatePlacedMesh("WindKnightSword_W", root, m.GiantBattleBlade, trim.Gold,
                RadialPos(140f, 2.02f, -0.04f), RadialInwardRot(140f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);
            CreatePlacedMesh("WindKnightSword_E", root, m.GiantBattleBlade, trim.Gold,
                RadialPos(40f, 2.02f, -0.04f), RadialInwardRot(40f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);

            // Distant floating citadel cliff islands in sky
            for (int k = 0; k < 4; k++)
            {
                float ang = 36f + k * 36f;
                if (ang > 72f && ang < 108f) ang += 18f;
                Vector3 ip = RadialPos(ang, 3.25f + (k % 2) * 0.35f, 0.45f + (k % 2) * 0.45f);
                GameObject isl = CreatePlacedMesh($"SkyFloatIsland_{k + 1}", root, m.FloatingIsland, trim.Sandstone, ip, Quaternion.Euler(0f, k * 40f, 0f), Vector3.one * 0.92f);
                bobList.Add(new ArenaLivingMotion.BobElement { target = isl.transform, baseLocalPosition = ip, amplitudeMeters = 0.08f, frequencyHz = 0.38f, phaseOffset = k * 1.4f, spinYDegreesPerSecond = 8f });
            }

            // 6 High-speed cyclonic orbiting emerald wind blades!
            for (int r = 0; r < 6; r++)
            {
                GameObject stone = CreatePlacedMesh($"CycloneWindBlade_{r + 1}", root, m.FloatingPrism, windCrystal, Vector3.zero, Quaternion.Euler(75f, r * 60f, 0f), new Vector3(0.76f, 1.42f, 0.76f));
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = stone.transform, orbitCenter = new Vector3(0f, 1.28f, 0.55f),
                    radiusMeters = r < 3 ? 2.04f : 2.38f, heightAmplitude = 0.22f,
                    degreesPerSecond = r < 3 ? 38f : 28f, bobFrequencyHz = 0.85f,
                    initialAngleDeg = r * 60f, tiltXDeg = r < 3 ? 10f : -10f, tiltZDeg = 6f, selfSpinDegPerSec = 70f
                });
            }

            Light skyLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "SkyreachWindGlow",
                new Vector3(0f, 1.65f, 1.75f), new Color(0.55f, 0.98f, 0.82f, 1f), 1.35f, 6.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = skyLight, baseIntensity = 1.3f, pulseAmplitude = 0.28f, frequencyHz = 0.85f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "SkyreachWindStreaks",
                new Vector3(-1.9f, 0.90f, 1.15f), trim.ParticleStreakMat,
                new Color(0.68f, 1.0f, 0.88f, 0.85f), new Color(0.95f, 1.0f, 0.96f, 0.75f),
                rateOverTime: 14f, maxParticles: 28, lifetimeMin: 0.8f, lifetimeMax: 1.4f,
                speedMin: 2.2f, speedMax: 3.4f, sizeMin: 0.032f, sizeMax: 0.065f,
                ParticleSystemShapeType.Box, new Vector3(0.4f, 1.4f, 2.2f), new Vector3(2.8f, 0.12f, -0.1f),
                renderMode: ParticleSystemRenderMode.Stretch);
        }

        // -----------------------------------------------------------------------------------------
        // 9. TEMPEST SANCTUM — Overlord Tesla Storm Cage + 9 Criss-Cross Lightning Bolts + Supercell Eye
        // -----------------------------------------------------------------------------------------
        private static void BuildTempestSanctum(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.LightningBoltSpec> boltList,
            List<ArenaLivingMotion.OrbitElement> orbitList, List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("TEMPEST_SANCTUM",
                new Color(0.36f, 0.90f, 1.0f, 1f), 1.35f, 0.80f, 0.10f, new Color(0.56f, 0.88f, 1.0f, 1f),
                new Color(0.42f, 0.95f, 1.0f, 1f), shockSpeed: 0.72f, shockStrength: 1.65f);
            Material arcCrystal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_TempestArc_TEMPEST",
                new Color(0.35f, 0.90f, 1.0f, 1f), new Color(0.45f, 0.78f, 1.0f, 1f), 1.95f, 3.8f, 0.92f);
            Material stormVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_StormVortex_TEMPEST",
                new Color(0.18f, 0.25f, 0.58f, 0.42f), new Color(0.42f, 0.92f, 1.0f, 0.78f),
                patternMode: 3, new Vector2(0.32f, 0f), new Vector2(0.55f, 0f), 0.018f, 5.0f, 3.2f, additive: true, edgeFade: 0.45f, alphaGain: 1.25f, noiseScale: 7f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("TEMPEST_SANCTUM",
                new Color(0.02f, 0.03f, 0.08f, 1f), new Color(0.08f, 0.11f, 0.22f, 1f), new Color(0.18f, 0.22f, 0.36f, 1f),
                new Color(0.42f, 0.62f, 1.0f, 1f), 0.95f, new Color(0.24f, 0.28f, 0.45f, 1f), 0.58f, 0.10f, 0.12f,
                flashStrength: 1.45f, flashColor: new Color(0.68f, 0.88f, 1.0f, 1f), flashSpeed: 2.9f,
                celestialSize: 0.24f, celestialColor: new Color(0.45f, 0.85f, 1.0f, 1f), celestialDir: new Vector3(0f, 0.44f, 0.89f));

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.Obsidian, trim.CopperBronze, arcCrystal);

            // Swirling high-voltage plasma cyclone around perimeter
            CreatePlacedMesh("TempestPlasmaVortex", root, m.VortexDisc, stormVortexMat, new Vector3(0f, -0.02f, 0f), Quaternion.identity, Vector3.one * 1.06f);

            // Storm balustrades + serrated copper battle spikes + High-voltage Trident Blades!
            CreatePlacedMesh("TempestBalustrade_W", root, m.CurvedBalustrade, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -152f, 0f), Vector3.one);
            CreatePlacedMesh("TempestBalustrade_E", root, m.CurvedBalustrade, trim.Obsidian, Vector3.zero, Quaternion.Euler(0f, -28f, 0f), Vector3.one);
            CreatePlacedMesh("TempestSpikes_W", root, m.BattleSpikesArc, trim.CopperBronze, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one * 1.04f);
            CreatePlacedMesh("TempestSpikes_E", root, m.BattleSpikesArc, trim.CopperBronze, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.04f);

            // Spinning electrified copper stator ring encircling pit rim!
            GameObject statorRing = CreatePlacedMesh("TempestStatorRing", root, m.GimbalRingOuter, trim.CopperBronze,
                new Vector3(0f, 0.08f, 0f), Quaternion.Euler(0f, 0f, 0f), Vector3.one);
            spinList.Add(new ArenaLivingMotion.SpinElement { target = statorRing.transform, localAxis = Vector3.up, degreesPerSecond = 26f });

            // 6 Main Tesla Pylons + 2 Foreground Discharge Spikes -> 8 conductor tips + multi-tier web of 9 lightning arcs!
            float[] pylonAngles = { 18f, 44f, 68f, 112f, 136f, 162f };
            Transform[] pylonTips = new Transform[pylonAngles.Length];
            Transform[] pylonMidRings = new Transform[pylonAngles.Length];
            for (int p = 0; p < pylonAngles.Length; p++)
            {
                Vector3 pos = RadialPos(pylonAngles[p], 1.94f, -0.02f);
                Quaternion rot = RadialInwardRot(pylonAngles[p]) * Quaternion.Euler(3f, 0f, 0f);
                float hScale = (p == 2 || p == 3) ? 1.28f : ((p == 1 || p == 4) ? 1.12f : 0.98f);
                GameObject pylon = CreatePlacedMesh($"StormPylon_{p + 1}", root, m.StormPylon, trim.CopperBronze, pos, rot, new Vector3(1.04f, hScale, 1.04f));

                var tipGo = new GameObject($"PylonTip_{p + 1}");
                tipGo.transform.SetParent(pylon.transform, false);
                tipGo.transform.localPosition = new Vector3(0f, 1.42f, 0f);
                pylonTips[p] = tipGo.transform;

                var midGo = new GameObject($"PylonMid_{p + 1}");
                midGo.transform.SetParent(pylon.transform, false);
                midGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                pylonMidRings[p] = midGo.transform;

                GameObject orb = CreatePlacedMesh("ConductorOrb", tipGo.transform, m.LanternFlameOrb, arcCrystal, Vector3.zero, Quaternion.identity, Vector3.one * 1.1f);
                scaleList.Add(new ArenaLivingMotion.PulseScaleElement { target = orb.transform, baseScale = Vector3.one * 1.1f, pulseAxisGain = Vector3.one * 0.25f, frequencyHz = 4.2f + p * 0.4f, phaseOffset = p });
            }

            // Lightning conductor Trident Swords framing clearly beside outer Tesla pylons
            CreatePlacedMesh("TempestBlade_W", root, m.GiantBattleBlade, trim.CopperBronze, RadialPos(152f, 2.04f, -0.04f), RadialInwardRot(152f) * Quaternion.Euler(-12f, 0f, 0f), Vector3.one * 0.96f);
            CreatePlacedMesh("TempestBlade_E", root, m.GiantBattleBlade, trim.CopperBronze, RadialPos(28f, 2.04f, -0.04f), RadialInwardRot(28f) * Quaternion.Euler(-12f, 0f, 0f), Vector3.one * 0.96f);

            // Top-to-top perimeter lightning crown (5 bolts) + Lower criss-cross high-voltage arcs (4 bolts) = 9 LIVE ARCS!
            for (int b = 0; b < pylonTips.Length - 1; b++)
            {
                AddBolt(root, trim.LightningBoltMat, pylonTips[b], pylonTips[b + 1],
                    new Color(0.55f, 0.95f, 1.0f, 1.0f), new Color(0.78f, 0.50f, 1.0f, 1.0f),
                    b == 2 ? 0.19f : 0.13f, 0.065f + b * 0.012f, b == 2 ? 0.075f : 0.056f, boltList, $"TempestTopArc_{b + 1}");
            }
            AddBolt(root, trim.LightningBoltMat, pylonTips[0], pylonMidRings[1], new Color(0.45f, 0.92f, 1.0f, 0.95f), new Color(0.82f, 0.48f, 1.0f, 0.95f), 0.11f, 0.075f, 0.042f, boltList, "TempestDiagArc_E1");
            AddBolt(root, trim.LightningBoltMat, pylonTips[1], pylonMidRings[2], new Color(0.45f, 0.92f, 1.0f, 0.95f), new Color(0.82f, 0.48f, 1.0f, 0.95f), 0.11f, 0.085f, 0.042f, boltList, "TempestDiagArc_E2");
            AddBolt(root, trim.LightningBoltMat, pylonTips[5], pylonMidRings[4], new Color(0.45f, 0.92f, 1.0f, 0.95f), new Color(0.82f, 0.48f, 1.0f, 0.95f), 0.11f, 0.078f, 0.042f, boltList, "TempestDiagArc_W1");
            AddBolt(root, trim.LightningBoltMat, pylonTips[4], pylonMidRings[3], new Color(0.45f, 0.92f, 1.0f, 0.95f), new Color(0.82f, 0.48f, 1.0f, 0.95f), 0.11f, 0.082f, 0.042f, boltList, "TempestDiagArc_W2");

            // 4 Fast-orbiting charged capacitor crystals whipping inside the lightning cage
            for (int c = 0; c < 4; c++)
            {
                GameObject cap = CreatePlacedMesh($"OrbitingCapacitor_{c + 1}", root, m.FloatingPrism, arcCrystal, Vector3.zero, Quaternion.identity, Vector3.one * 0.86f);
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = cap.transform, orbitCenter = new Vector3(0f, 1.38f, 0.55f),
                    radiusMeters = 2.08f, heightAmplitude = 0.16f,
                    degreesPerSecond = 34f, bobFrequencyHz = 0.95f,
                    initialAngleDeg = c * 90f, tiltXDeg = 8f, tiltZDeg = -6f, selfSpinDegPerSec = 85f
                });
            }

            Light stormLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "TempestArcLight",
                new Vector3(0f, 1.65f, 1.95f), new Color(0.45f, 0.88f, 1.0f, 1f), 1.95f, 6.5f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = stormLight, baseIntensity = 1.7f, pulseAmplitude = 0.85f, frequencyHz = 4.2f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "TempestHeavyRainStreaks",
                new Vector3(0f, 2.55f, 0.65f), trim.ParticleStreakMat,
                new Color(0.60f, 0.88f, 1.0f, 0.56f), new Color(0.75f, 0.60f, 1.0f, 0.45f),
                rateOverTime: 22f, maxParticles: 40, lifetimeMin: 0.45f, lifetimeMax: 0.80f,
                speedMin: 2.6f, speedMax: 3.8f, sizeMin: 0.025f, sizeMax: 0.05f,
                ParticleSystemShapeType.Box, new Vector3(3.6f, 0.2f, 3.0f), new Vector3(-0.75f, -3.5f, 0f),
                renderMode: ParticleSystemRenderMode.Stretch);

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "TempestCracklingSparks",
                new Vector3(0f, 0.85f, 0.75f), trim.ParticleShardMat,
                new Color(0.42f, 0.95f, 1.0f, 0.96f), new Color(0.84f, 0.52f, 1.0f, 0.88f),
                rateOverTime: 14f, maxParticles: 28, lifetimeMin: 0.6f, lifetimeMax: 1.4f,
                speedMin: 0.4f, speedMax: 0.9f, sizeMin: 0.035f, sizeMax: 0.075f,
                ParticleSystemShapeType.Donut, new Vector3(1.94f, 0.30f, 0f), new Vector3(0f, 0.55f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // 10. VERDANT WILDS — Savage Elder-Thorn Colosseum + Pulsing Spore Pods + Spirit Vortex
        // -----------------------------------------------------------------------------------------
        private static void BuildVerdantWilds(
            Transform root, SharedMeshes m, AAOHRoyalArenaEffectsFactory.SharedTrimPalette trim,
            List<ArenaLivingMotion.SpinElement> spinList, List<ArenaLivingMotion.BobElement> bobList,
            List<ArenaLivingMotion.PulseLightElement> lightList, List<ArenaLivingMotion.OrbitElement> orbitList,
            List<ArenaLivingMotion.PulseScaleElement> scaleList)
        {
            Material floorMat = AAOHRoyalArenaEffectsFactory.EnsureFloorMaterial("VERDANT_WILDS",
                new Color(0.28f, 0.94f, 0.58f, 1f), 0.92f, 0.38f, 0.14f, new Color(0.72f, 0.98f, 0.58f, 1f),
                new Color(0.35f, 0.98f, 0.65f, 1f), shockSpeed: 0.40f, shockStrength: 1.25f);
            Material bioTeal = AAOHRoyalArenaEffectsFactory.EnsureCrystalMaterial("Mat_BiolumTeal_VERDANT",
                new Color(0.14f, 0.84f, 0.64f, 1f), new Color(0.18f, 0.96f, 0.68f, 1f), 1.15f, 1.9f, 0.82f);
            Material sunRayMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_ForestRays_VERDANT",
                new Color(0.95f, 0.95f, 0.48f, 0.22f), new Color(0.85f, 1.0f, 0.68f, 0.36f),
                patternMode: 2, new Vector2(0.02f, -0.05f), new Vector2(-0.02f, -0.03f), 0.015f, 2.2f, 0.95f, additive: true, edgeFade: 0.8f, alphaGain: 0.85f);
            Material spiritVortexMat = AAOHRoyalArenaEffectsFactory.EnsureFlowFxMaterial("Mat_Flow_SpiritVortex_VERDANT",
                new Color(0.14f, 0.65f, 0.42f, 0.35f), new Color(0.45f, 1.0f, 0.68f, 0.72f),
                patternMode: 3, new Vector2(0.16f, 0f), new Vector2(0.58f, 0f), 0.014f, 4.0f, 2.0f, additive: true, edgeFade: 0.5f, alphaGain: 1.1f, noiseScale: 5f);
            Material skyMat = AAOHRoyalArenaEffectsFactory.EnsureSkyDomeMaterial("VERDANT_WILDS",
                new Color(0.04f, 0.16f, 0.12f, 1f), new Color(0.12f, 0.36f, 0.22f, 1f), new Color(0.36f, 0.66f, 0.34f, 1f),
                new Color(0.94f, 0.94f, 0.44f, 1f), 0.72f, new Color(0.55f, 0.84f, 0.50f, 1f), 0.38f, 0.03f, 0.22f);

            CreateMesh("NormalModeBackdropDome", root, m.SkyDome, skyMat);
            CreateFoundation(root, m, floorMat, trim.MossStone, trim.DarkRoot, bioTeal);

            // Swirling emerald nature spirit vortex ring
            CreatePlacedMesh("VerdantSpiritVortex", root, m.VortexDisc, spiritVortexMat, new Vector3(0f, -0.02f, 0f), Quaternion.identity, Vector3.one * 1.04f);
            CreateMesh("VerdantMossyStoneCurb", root, m.VerdantStoneCurb, trim.MossStone);

            // Savage thorny bramble battle spikes flanking West & East!
            CreatePlacedMesh("VerdantThornSpikes_W", root, m.BattleSpikesArc, trim.DarkRoot, Vector3.zero, Quaternion.Euler(0f, -155f, 0f), Vector3.one * 1.04f);
            CreatePlacedMesh("VerdantThornSpikes_E", root, m.BattleSpikesArc, trim.DarkRoot, Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.04f);

            // Colossal Elder-Thorn Horns framing the forest pit + Towering Standing Rune Stones
            CreatePlacedMesh("ElderThornHorn_W", root, m.TitanHorn, trim.DarkRoot,
                new Vector3(-1.95f, -0.04f, 1.72f), Quaternion.Euler(4f, 148f, 0f), Vector3.one * 1.15f);
            CreatePlacedMesh("ElderThornHorn_E", root, m.TitanHorn, trim.DarkRoot,
                new Vector3(1.95f, -0.04f, 1.72f), Quaternion.Euler(4f, 32f, 0f), Vector3.one * 1.15f);
            CreatePlacedMesh("DruidStandingStone_W", root, m.MonolithTallA, trim.MossStone,
                RadialPos(126f, 1.98f, -0.05f), RadialInwardRot(126f) * Quaternion.Euler(0f, 18f, 6f), Vector3.one * 1.12f);
            CreatePlacedMesh("DruidStandingStone_E", root, m.MonolithTallA, trim.MossStone,
                RadialPos(54f, 1.98f, -0.05f), RadialInwardRot(54f) * Quaternion.Euler(0f, -18f, -6f), Vector3.one * 1.12f);

            // Emerald-infused Guardian Blades planted among ancient stone monoliths
            CreatePlacedMesh("ElderRuneBlade_W", root, m.GiantBattleBlade, bioTeal,
                RadialPos(146f, 2.02f, -0.04f), RadialInwardRot(146f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);
            CreatePlacedMesh("ElderRuneBlade_E", root, m.GiantBattleBlade, bioTeal,
                RadialPos(34f, 2.02f, -0.04f), RadialInwardRot(34f) * Quaternion.Euler(-8f, 0f, 0f), Vector3.one);

            // Gnarled ancient tree roots weaving tangentially along the outer mossy stone curb
            float[] rootAngles = { 44f, 64f, 116f, 136f };
            for (int r = 0; r < rootAngles.Length; r++)
            {
                Vector3 pos = RadialPos(rootAngles[r], 2.02f, 0.02f);
                Quaternion rot = RadialInwardRot(rootAngles[r]) * Quaternion.Euler(14f, r < 2 ? -82f : 82f, 0f);
                CreatePlacedMesh($"AncientTreeRoot_{r + 1}", root, m.GnarledRoot, trim.DarkRoot, pos, rot, Vector3.one * 1.0f);
            }

            // Living breathing pulsing Bioluminescent Flora Clusters!
            float[] bioAngles = { 30f, 72f, 108f, 150f };
            for (int b = 0; b < bioAngles.Length; b++)
            {
                Vector3 pos = RadialPos(bioAngles[b], 1.78f, 0.08f);
                float baseS = 1.25f + (b % 2) * 0.25f;
                GameObject shroom = CreatePlacedMesh($"BiolumMushroom_{b + 1}", root, m.MushroomCluster, bioTeal, pos, RadialInwardRot(bioAngles[b]), Vector3.one * baseS);
                scaleList.Add(new ArenaLivingMotion.PulseScaleElement
                {
                    target = shroom.transform, baseScale = Vector3.one * baseS,
                    pulseAxisGain = new Vector3(0.12f, 0.22f, 0.12f), frequencyHz = 1.15f + b * 0.2f, phaseOffset = b * 1.3f
                });
            }

            // 6 Orbiting Forest Spirit Spore Crystals circling the glade!
            for (int i = 0; i < 6; i++)
            {
                GameObject sp = CreatePlacedMesh($"OrbitingSpiritShard_{i + 1}", root, m.FloatingPrism, bioTeal, Vector3.zero, Quaternion.identity, Vector3.one * 0.80f);
                orbitList.Add(new ArenaLivingMotion.OrbitElement
                {
                    target = sp.transform, orbitCenter = new Vector3(0f, 1.20f, 0.55f),
                    radiusMeters = i < 3 ? 2.02f : 2.34f, heightAmplitude = 0.20f,
                    degreesPerSecond = i < 3 ? 22f : -16f, bobFrequencyHz = 0.72f,
                    initialAngleDeg = i * 60f, tiltXDeg = i < 3 ? 9f : -8f, tiltZDeg = 4f, selfSpinDegPerSec = 40f
                });
            }

            // Sunlit forest canopy beams + pulsing light + golden firefly swarms!
            CreatePlacedMesh("ForestSunbeam_NW", root, m.FlowStripWide, sunRayMat,
                new Vector3(-0.62f, 1.54f, 1.92f), Quaternion.Euler(14f, 12f, -22f), new Vector3(0.62f, 2.15f, 1f));
            CreatePlacedMesh("ForestSunbeam_NE", root, m.FlowStripWide, sunRayMat,
                new Vector3(0.62f, 1.54f, 1.92f), Quaternion.Euler(14f, -12f, -16f), new Vector3(0.62f, 2.15f, 1f));

            Light gladeLight = AAOHRoyalArenaEffectsFactory.AddAccentPointLight(root, "VerdantGladeLight",
                new Vector3(0f, 1.35f, 1.85f), new Color(0.55f, 1.0f, 0.54f, 1f), 1.55f, 6.2f);
            lightList.Add(new ArenaLivingMotion.PulseLightElement { target = gladeLight, baseIntensity = 1.45f, pulseAmplitude = 0.35f, frequencyHz = 0.85f, phaseOffset = 0f });

            AAOHRoyalArenaEffectsFactory.AddAmbientParticleSystem(root, "VerdantFireflies",
                new Vector3(0f, 0.45f, 0.45f), trim.ParticleAddMat,
                new Color(0.95f, 0.98f, 0.38f, 0.95f), new Color(0.28f, 1.0f, 0.68f, 0.85f),
                rateOverTime: 16f, maxParticles: 34, lifetimeMin: 1.8f, lifetimeMax: 3.2f,
                speedMin: 0.14f, speedMax: 0.34f, sizeMin: 0.048f, sizeMax: 0.095f,
                ParticleSystemShapeType.Donut, new Vector3(1.85f, 0.35f, 0f), new Vector3(0.06f, 0.22f, 0f));
        }

        // -----------------------------------------------------------------------------------------
        // Shared Structural & Utility Helpers
        // -----------------------------------------------------------------------------------------
        private static void CreateFoundation(Transform root, SharedMeshes m, Material floorMat, Material plinthMat, Material trimMat, Material inlayMat)
        {
            CreateMesh("ArenaFloorDisc", root, m.FloorDisc, floorMat);
            CreateMesh("ArenaSteppedPlinth", root, m.RoyalPlinth, plinthMat);
            CreateMesh("ArenaRoyalTrimRim", root, m.BronzeTrimRim, trimMat);
            CreateMesh("ArenaEnergyInlay", root, m.EnergyInlay, inlayMat);
        }

        private static void AddBolt(
            Transform root, Material mat, Transform startPt, Transform endPt,
            Color startCol, Color endCol, float jag, float interval, float width,
            List<ArenaLivingMotion.LightningBoltSpec> boltList, string name)
        {
            var boltGo = new GameObject(name, typeof(LineRenderer));
            boltGo.transform.SetParent(root, false);
            var lr = boltGo.GetComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.startColor = startCol;
            lr.endColor = endCol;
            boltList.Add(new ArenaLivingMotion.LightningBoltSpec
            {
                line = lr,
                startPoint = startPt,
                endPoint = endPt,
                jagAmplitudeMeters = jag,
                retargetIntervalSeconds = interval,
                widthMeters = width
            });
        }

        private static Mesh Save(string assetName, Mesh built)
        {
            return AAOHRoyalArenaMeshFactory.SaveOrUpdateMeshAsset($"{MeshesFolder}/{assetName}.asset", built);
        }

        private static GameObject CreateMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos = default)
        {
            return CreatePlacedMesh(name, parent, mesh, mat, localPos, Quaternion.identity, Vector3.one);
        }

        private static GameObject CreatePlacedMesh(string name, Transform parent, Mesh mesh, Material mat,
            Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static Vector3 RadialPos(float angleDeg, float radius, float y)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);
        }

        private static Quaternion RadialInwardRot(float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 inward = new Vector3(-Mathf.Cos(rad), 0f, -Mathf.Sin(rad)).normalized;
            return Quaternion.LookRotation(inward, Vector3.up);
        }
    }
}
