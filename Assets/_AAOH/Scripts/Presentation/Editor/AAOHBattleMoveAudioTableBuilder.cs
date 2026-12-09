using System;
using System.Collections.Generic;
using System.IO;
using AAOH.Data;
using UnityEditor;
using UnityEngine;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Configures import settings for processed BattleFX WAV clips under Assets/_AAOH/Audio/BattleFX/
    /// and populates Assets/_AAOH/DataAssets/Config/BattleMoveAudioTable.asset for Plasma, Magma & Aqua moves only.
    /// </summary>
    public static class AAOHBattleMoveAudioTableBuilder
    {
        public const string BattleFxFolder = "Assets/_AAOH/Audio/BattleFX";
        public const string TableAssetPath = "Assets/_AAOH/DataAssets/Config/BattleMoveAudioTable.asset";

        [MenuItem("AAOH/Presentation/Populate BattleFX Audio Table", priority = 42)]
        public static BattleMoveAudioTableSO PopulateAudioTable()
        {
            ConfigureAudioImporters();
            AssetDatabase.Refresh();

            Directory.CreateDirectory(Path.GetDirectoryName(TableAssetPath) ?? "Assets/_AAOH/DataAssets/Config");
            BattleMoveAudioTableSO table = AssetDatabase.LoadAssetAtPath<BattleMoveAudioTableSO>(TableAssetPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<BattleMoveAudioTableSO>();
                AssetDatabase.CreateAsset(table, TableAssetPath);
            }

            var cues = new List<BattleSoundCueEntry>(120);

            // ==================== PLASMA (6 moves) ====================
            // 1. ELECTRIC_BULLET (Light 85 DMG, 0 CD rapid poke)
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_ZapBright_Short", 0.52f, 1.12f, 1.18f, 0.005f, 0.03f, -0.15f, "Fast charge sparks");
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_BoltSnap_Light", 0.62f, 1.07f, 1.10f, 0.004f, 0.02f, 0.05f, "Quick bolt 1");
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.StrikeBolt2, "Plasma/SFX_Pla_BoltSnap_Light", 0.62f, 1.14f, 1.17f, 0.004f, 0.02f, 0.12f, "Quick bolt 2");
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_BoltSnap_Light", 0.65f, 1.20f, 1.24f, 0.004f, 0.02f, 0.18f, "Quick bolt 3");
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_ZapBright_Short", 0.68f, 1.06f, 1.12f, 0.005f, 0.04f, 0.18f, "Clean electric contact flare", maxDur: 0.45f);
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_ZapBright_Short", 0.64f, 1.10f, 1.16f, 0.005f, 0.04f, 0f, "Quick dart throw toward player", maxDur: 0.40f);
            AddOneShot(cues, "ELECTRIC_BULLET", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_ZapBright_Short", 0.64f, 1.08f, 1.16f, 0.005f, 0.04f, 0f, "Real-time quick zap", maxDur: 0.45f);

            // 2. GUST (Light 80 DMG, Wind mapped visually to Lightning hit FX)
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_WindSwell", 0.50f, 1.00f, 1.05f, 0.08f, 0.08f, -0.15f, "Rising storm air swirl");
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_WindWhip", 0.54f, 1.10f, 1.14f, 0.01f, 0.04f, 0.08f, "Wind shear flash 1");
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_WindWhip", 0.56f, 1.20f, 1.25f, 0.01f, 0.04f, 0.16f, "Wind shear flash 2");
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_WindGaleHit", 0.70f, 1.02f, 1.08f, 0.03f, 0.22f, 0.16f, "Rushing gale gust contact wash", maxDur: 1.75f);
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_WindWhip", 0.62f, 1.12f, 1.18f, 0.015f, 0.05f, 0f, "Wind gust throw toward player", maxDur: 0.40f);
            AddOneShot(cues, "GUST", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_WindWhip", 0.64f, 1.04f, 1.12f, 0.015f, 0.06f, 0f, "Real-time wind whip", maxDur: 0.50f);

            // 3. HEAL_LIGHTNING (Medium 100 DMG + 100 HEAL)
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_HealSparkCharge", 0.56f, 1.16f, 1.22f, 0.05f, 0.04f, -0.15f, "Ascending chime charge");
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_BoltSnap_Light", 0.64f, 1.00f, 1.03f, 0.004f, 0.02f, 0.06f, "Harmonic bolt 1");
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.StrikeBolt2, "Plasma/SFX_Pla_BoltSnap_Light", 0.64f, 1.10f, 1.14f, 0.004f, 0.02f, 0.12f, "Harmonic bolt 2");
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_BoltSnap_Light", 0.66f, 1.22f, 1.26f, 0.004f, 0.02f, 0.18f, "Harmonic bolt 3");
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_StrikeMed", 0.76f, 1.06f, 1.10f, 0.005f, 0.06f, 0.18f, "Bright restorative electric contact");
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.OverlayWave1, "Plasma/SFX_Pla_ZapBright_Short", 0.44f, 1.14f, 1.18f, 0.005f, 0.03f, 0.14f, "Hotspot shimmer 1", maxDur: 0.30f);
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.OverlayWave2, "Plasma/SFX_Pla_ZapBright_Short", 0.44f, 1.20f, 1.24f, 0.005f, 0.03f, 0.18f, "Hotspot shimmer 2", maxDur: 0.30f);
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.OverlayHotspot3, "Plasma/SFX_Pla_ZapBright_Short", 0.44f, 1.25f, 1.30f, 0.005f, 0.03f, 0.18f, "Hotspot shimmer 3", maxDur: 0.28f);
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_HealSparkCharge", 0.66f, 1.12f, 1.18f, 0.01f, 0.04f, 0f, "Sparkling projectile launch", maxDur: 0.40f);
            AddOneShot(cues, "HEAL_LIGHTNING", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_StrikeMed", 0.70f, 1.06f, 1.12f, 0.005f, 0.06f, 0f, "Real-time sparkling discharge", maxDur: 0.65f);

            // 4. ELECTRO_SWAMP (Medium 120 DMG, Shock + Root)
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_DarkStormSwell", 0.58f, 0.90f, 0.95f, 0.06f, 0.06f, -0.12f, "Dark moody storm dip");
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_StrikeLow", 0.68f, 0.86f, 0.89f, 0.005f, 0.03f, 0.08f, "Heavy bog bolt 1");
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.StrikeBolt2, "Plasma/SFX_Pla_StrikeLow", 0.68f, 0.90f, 0.93f, 0.005f, 0.03f, 0.12f, "Heavy bog bolt 2");
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_StrikeLow", 0.70f, 0.94f, 0.97f, 0.005f, 0.03f, 0.18f, "Heavy bog bolt 3");
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_DarkThunderBody", 0.82f, 0.92f, 0.96f, 0.008f, 0.25f, 0.16f, "Brooding storm rumble & arc snare", maxDur: 2.65f);
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.OverlayWave1, "Plasma/SFX_Pla_ZapDark", 0.46f, 0.88f, 0.92f, 0.005f, 0.03f, 0.16f, "Low bog static crackle 1", maxDur: 0.30f);
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.OverlayWave2, "Plasma/SFX_Pla_ZapDark", 0.46f, 0.92f, 0.96f, 0.005f, 0.03f, 0.18f, "Low bog static crackle 2", maxDur: 0.30f);
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_StrikeLow", 0.70f, 0.88f, 0.93f, 0.005f, 0.04f, 0f, "Dark electric toss toward player", maxDur: 0.41f);
            AddOneShot(cues, "ELECTRO_SWAMP", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_StrikeLow", 0.72f, 0.88f, 0.94f, 0.005f, 0.05f, 0f, "Real-time swamp bolt", maxDur: 0.65f);

            // 5. VOLT_WAVE (Medium 130 DMG, guaranteed Shock)
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_HealSparkCharge", 0.60f, 0.98f, 1.04f, 0.04f, 0.04f, -0.15f, "Electric voltage surge");
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_StrikeMed", 0.72f, 1.00f, 1.04f, 0.005f, 0.03f, 0.08f, "Volt pulse 1");
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.StrikeBolt2, "Plasma/SFX_Pla_ZapBright_Short", 0.70f, 0.96f, 1.00f, 0.005f, 0.03f, 0.14f, "Volt pulse 2 alternating");
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_StrikeMed", 0.74f, 1.05f, 1.10f, 0.005f, 0.03f, 0.18f, "Volt pulse 3");
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_ThunderClapMed", 0.82f, 1.03f, 1.07f, 0.005f, 0.24f, 0.18f, "Medium crackling thunder surge", maxDur: 1.95f);
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.OverlayWave1, "Plasma/SFX_Pla_ZapBright_Short", 0.48f, 1.03f, 1.07f, 0.005f, 0.03f, 0.16f, "Hotspot discharge 1", maxDur: 0.28f);
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.OverlayWave2, "Plasma/SFX_Pla_ZapBright_Short", 0.48f, 1.08f, 1.12f, 0.005f, 0.03f, 0.18f, "Hotspot discharge 2", maxDur: 0.28f);
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.OverlayHotspot3, "Plasma/SFX_Pla_ZapBright_Short", 0.46f, 0.99f, 1.03f, 0.005f, 0.03f, 0.18f, "Hotspot discharge 3", maxDur: 0.26f);
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_StrikeMed", 0.72f, 1.04f, 1.10f, 0.005f, 0.04f, 0f, "Volt wave throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "VOLT_WAVE", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_StrikeMed", 0.74f, 1.00f, 1.06f, 0.005f, 0.06f, 0f, "Real-time volt strike", maxDur: 0.70f);

            // 6. LIGHTNING (Heavy 160 DMG)
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.StrikeStart, "Plasma/SFX_Pla_DarkStormSwell", 0.62f, 0.96f, 1.00f, 0.05f, 0.06f, -0.10f, "Storm sky darkening charge");
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.StrikeBolt1, "Plasma/SFX_Pla_StrikeMed", 0.76f, 0.93f, 0.97f, 0.005f, 0.03f, -0.05f, "Heavy sky bolt 1");
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.StrikeBolt2, "Plasma/SFX_Pla_StrikeMed", 0.78f, 0.98f, 1.02f, 0.005f, 0.03f, 0.08f, "Heavy sky bolt 2");
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.StrikeBolt3, "Plasma/SFX_Pla_StrikeMed", 0.80f, 1.04f, 1.08f, 0.005f, 0.03f, 0.18f, "Heavy sky bolt 3");
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.StrikeLand, "Plasma/SFX_Pla_ZapBright_Short", 0.56f, 0.98f, 1.02f, 0.005f, 0.04f, 0.18f, "Landing flare arc spark", maxDur: 0.35f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.OverlayStart, "Plasma/SFX_Pla_ThunderClapHeavy", 0.92f, 0.98f, 1.02f, 0.003f, 0.28f, 0.16f, "Full trimmed thunderclap slam on contact", maxDur: 2.65f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.OverlayWave1, "Plasma/SFX_Pla_StrikeMed", 0.52f, 1.02f, 1.06f, 0.005f, 0.03f, 0.16f, "Hotspot crackle arc 1", maxDur: 0.32f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.OverlayWave2, "Plasma/SFX_Pla_ZapBright_Short", 0.52f, 0.96f, 1.00f, 0.005f, 0.03f, 0.18f, "Hotspot crackle arc 2", maxDur: 0.30f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.OverlayHotspot3, "Plasma/SFX_Pla_StrikeMed", 0.50f, 1.06f, 1.10f, 0.005f, 0.03f, 0.18f, "Hotspot crackle arc 3", maxDur: 0.28f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.EnemyProjectile, "Plasma/SFX_Pla_ThunderSnapShort", 0.82f, 1.00f, 1.05f, 0.003f, 0.05f, 0f, "Fierce compact thunder throw toward player", maxDur: 0.42f);
            AddOneShot(cues, "LIGHTNING", BattleSoundVisualBeat.RealTimeCast, "Plasma/SFX_Pla_ThunderSnapShort", 0.84f, 0.98f, 1.04f, 0.003f, 0.06f, 0f, "Real-time heavy thunder bolt", maxDur: 0.70f);

            // ==================== MAGMA (6 Animated; FIRE_CLOAK intentionally omitted) ====================
            // 7. FIREBALL (Medium 125 DMG)
            AddOneShot(cues, "FIREBALL", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_EmberCharge", 0.52f, 1.02f, 1.08f, 0.04f, 0.06f, -0.15f, "Gathering ember spiral");
            AddOneShot(cues, "FIREBALL", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_Whoosh1", 0.76f, 0.98f, 1.04f, 0.02f, 0.12f, 0.04f, "Arcing pixel fireball swoosh", maxDur: 1.85f);
            AddOneShot(cues, "FIREBALL", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_FireBurstMed", 0.80f, 0.98f, 1.03f, 0.008f, 0.22f, 0.16f, "Medium flame burst contact", maxDur: 2.20f);
            AddOneShot(cues, "FIREBALL", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileFire1", 0.74f, 1.04f, 1.10f, 0.008f, 0.05f, 0f, "Fireball orb throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "FIREBALL", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileFire1", 0.74f, 0.98f, 1.06f, 0.008f, 0.06f, 0f, "Real-time fireball cast", maxDur: 0.65f);

            // 8. GROUND_FALL (Medium 140 DMG, Earth affinity -> seismic LPF Magma)
            AddOneShot(cues, "GROUND_FALL", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_SubRumbleSwell", 0.58f, 0.96f, 1.02f, 0.06f, 0.05f, -0.10f, "Deep sub-bass seismic swell");
            AddOneShot(cues, "GROUND_FALL", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_Whoosh2Low", 0.78f, 0.96f, 1.02f, 0.025f, 0.12f, 0.04f, "Heavy seismic earth arc", maxDur: 1.90f);
            AddOneShot(cues, "GROUND_FALL", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_SeismicCrash", 0.86f, 0.95f, 1.01f, 0.008f, 0.26f, 0.16f, "Heavy seismic rupture & debris", maxDur: 2.40f);
            AddOneShot(cues, "GROUND_FALL", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileEarth", 0.76f, 0.96f, 1.02f, 0.008f, 0.05f, 0f, "Seismic boulder throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "GROUND_FALL", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileEarth", 0.76f, 0.95f, 1.02f, 0.008f, 0.06f, 0f, "Real-time seismic cast", maxDur: 0.65f);

            // 9. BURN_LIFE (Heavy 170 DMG)
            AddOneShot(cues, "BURN_LIFE", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_EmberCharge", 0.64f, 0.92f, 0.98f, 0.03f, 0.05f, -0.15f, "Visceral searing ignition");
            AddOneShot(cues, "BURN_LIFE", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_Whoosh2Fast", 0.82f, 1.02f, 1.07f, 0.015f, 0.10f, 0.05f, "Fast scorching flame rush", maxDur: 1.75f);
            AddOneShot(cues, "BURN_LIFE", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_FireBurstMed", 0.82f, 0.94f, 0.99f, 0.008f, 0.18f, 0.16f, "Scorching impact burst", maxDur: 1.90f);
            AddLoop(cues, "BURN_LIFE", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_BlazeCrackLoop", 0.52f, 0.98f, 1.02f, 0.10f, 0.14f, 0.16f, BattleSoundStopRule.OnExitAnimationPhase, 2.55f, "Sustained searing heat loop during shimmer");
            AddOneShot(cues, "BURN_LIFE", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileFire2", 0.78f, 1.06f, 1.12f, 0.008f, 0.05f, 0f, "Aggressive flame throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "BURN_LIFE", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileFire2", 0.78f, 1.02f, 1.08f, 0.008f, 0.06f, 0f, "Real-time scorch cast", maxDur: 0.65f);

            // 10. FLAME_LEGION (Heavy 175 DMG, multi-hit barrage)
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_EmberCharge", 0.62f, 1.08f, 1.14f, 0.02f, 0.05f, -0.12f, "Dense barrage spark gather");
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_WhooshBarrage", 0.82f, 1.00f, 1.04f, 0.015f, 0.10f, 0.05f, "Overlapping dual flame rush", maxDur: 1.90f);
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_FlameWhipHit", 0.78f, 1.02f, 1.06f, 0.008f, 0.08f, 0.12f, "Barrage flame-lash hit 1");
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.OverlayWave1, "Magma/SFX_Mag_FlameWhipHit", 0.76f, 1.10f, 1.15f, 0.008f, 0.08f, 0.18f, "Barrage flame-lash hit 2");
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.OverlayWave2, "Magma/SFX_Mag_FlameWhipHit", 0.74f, 0.96f, 1.01f, 0.008f, 0.12f, 0.16f, "Barrage flame-lash hit 3", maxDur: 0.75f);
            AddLoop(cues, "FLAME_LEGION", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_CrackleStreamLoop", 0.54f, 1.03f, 1.06f, 0.06f, 0.14f, 0.16f, BattleSoundStopRule.OnExitAnimationPhase, 2.45f, "Rapid fire crackle bed behind barrage streaks");
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileFire1", 0.80f, 1.08f, 1.14f, 0.008f, 0.05f, 0f, "Rapid flame barrage throw", maxDur: 0.41f);
            AddOneShot(cues, "FLAME_LEGION", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileFire1", 0.80f, 1.06f, 1.12f, 0.008f, 0.06f, 0f, "Real-time barrage fire cast", maxDur: 0.65f);

            // 11. VOLCANIC_ASTEROID (SuperHeavy 220 DMG, 4.0s Blackout Overlay)
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_SubRumbleSwell", 0.68f, 0.94f, 0.98f, 0.06f, 0.05f, -0.10f, "Ominous magma core build");
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_MeteorPlummet", 0.88f, 0.96f, 1.00f, 0.02f, 0.12f, 0.06f, "Falling volcanic asteroid roar", maxDur: 1.90f);
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.StrikeLand, "Magma/SFX_Mag_InfernoSwell", 0.70f, 0.92f, 0.96f, 0.05f, 0.04f, 0.15f, "Pre-blackout edge swell", maxDur: 0.42f);
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_VolcanicImpact", 0.95f, 0.96f, 1.00f, 0.005f, 0.30f, 0.15f, "SuperHeavy asteroid detonation", maxDur: 3.30f);
            AddLoop(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_InfernoHeavyLoop", 0.62f, 0.94f, 0.98f, 0.12f, 0.20f, 0.15f, BattleSoundStopRule.OnExitAnimationPhase, 3.65f, "Subterranean heavy magma roar loop during 4s blackout");
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileEarth", 0.86f, 0.92f, 0.98f, 0.008f, 0.05f, 0f, "Heavy volcanic projectile throw", maxDur: 0.41f);
            AddOneShot(cues, "VOLCANIC_ASTEROID", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileEarth", 0.86f, 0.92f, 0.98f, 0.008f, 0.06f, 0f, "Real-time asteroid throw", maxDur: 0.70f);

            // 12. ROYAL_INFERNO (SuperHeavy 240 DMG, Strongest Magma Blackout Overlay)
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.StrikeStart, "Magma/SFX_Mag_EmberCharge", 0.70f, 1.00f, 1.04f, 0.04f, 0.05f, -0.12f, "Royal flame crown spiral");
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.StrikeMid, "Magma/SFX_Mag_WhooshBarrage", 0.90f, 0.98f, 1.02f, 0.02f, 0.10f, 0.04f, "Towering firestorm arc", maxDur: 1.90f);
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.StrikeLand, "Magma/SFX_Mag_InfernoSwell", 0.74f, 1.00f, 1.04f, 0.04f, 0.04f, 0.15f, "Rising furnace climax swell", maxDur: 0.42f);
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_RoyalDetonation", 1.00f, 0.98f, 1.02f, 0.004f, 0.32f, 0.14f, "Loudest full-spectrum furnace detonation", maxDur: 2.85f);
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.OverlayWave1, "Magma/SFX_Mag_FlameWhipHit", 0.74f, 0.96f, 1.00f, 0.02f, 0.12f, 0.18f, "Blackout firestorm sweep 1", maxDur: 0.75f);
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.OverlayWave2, "Magma/SFX_Mag_FlameWhipHit", 0.72f, 1.04f, 1.08f, 0.02f, 0.14f, 0.16f, "Blackout firestorm sweep 2", maxDur: 0.75f);
            AddLoop(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.OverlayStart, "Magma/SFX_Mag_RoyalInfernoLoop", 0.66f, 0.99f, 1.01f, 0.12f, 0.22f, 0.14f, BattleSoundStopRule.OnExitAnimationPhase, 3.65f, "All-consuming roaring furnace loop during 4s blackout");
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.EnemyProjectile, "Magma/SFX_Mag_ProjectileFire2", 0.90f, 1.00f, 1.05f, 0.006f, 0.05f, 0f, "Blazing crimson inferno throw", maxDur: 0.41f);
            AddOneShot(cues, "ROYAL_INFERNO", BattleSoundVisualBeat.RealTimeCast, "Magma/SFX_Mag_ProjectileFire2", 0.90f, 0.98f, 1.04f, 0.006f, 0.06f, 0f, "Real-time inferno blast", maxDur: 0.70f);

            // ==================== AQUA (8 moves) ====================
            // 13. QUICK_FREEZE (Light 75 DMG, +50 Priority snap)
            AddOneShot(cues, "QUICK_FREEZE", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_IceSparkleShort", 0.54f, 1.02f, 1.08f, 0.01f, 0.04f, -0.15f, "Fast cold droplet glint");
            AddOneShot(cues, "QUICK_FREEZE", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_StreamLight", 0.56f, 1.02f, 1.08f, 0.03f, 0.12f, 0.04f, "Light airy ice stream", maxDur: 1.50f);
            AddOneShot(cues, "QUICK_FREEZE", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_SplashSnapIce", 0.72f, 1.02f, 1.08f, 0.005f, 0.08f, 0.16f, "Crisp tight ice-freeze snap");
            AddOneShot(cues, "QUICK_FREEZE", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_SplashSnapIce", 0.62f, 1.04f, 1.10f, 0.005f, 0.04f, 0f, "Fast icy splash toss", maxDur: 0.40f);
            AddOneShot(cues, "QUICK_FREEZE", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_SplashSnapIce", 0.64f, 1.02f, 1.08f, 0.005f, 0.06f, 0f, "Real-time quick freeze", maxDur: 0.55f);

            // 14. AQUA_IMPACT (Medium 110 DMG)
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_StreamSwell", 0.55f, 1.00f, 1.05f, 0.05f, 0.06f, -0.14f, "Bubbling droplet gather");
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_StreamSurgeMed", 0.68f, 1.00f, 1.05f, 0.03f, 0.12f, 0.04f, "Flowing water sine stream", maxDur: 1.75f);
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_SplashPunch", 0.82f, 0.98f, 1.03f, 0.005f, 0.14f, 0.16f, "Clean bright water splash punch", maxDur: 1.40f);
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.OverlayWave1, "Aqua/SFX_Aqu_SplashWashLight", 0.46f, 1.02f, 1.06f, 0.025f, 0.18f, 0.16f, "Secondary diamond splash wash", maxDur: 0.90f);
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_ProjectileSplash", 0.72f, 1.00f, 1.05f, 0.006f, 0.045f, 0f, "Water splash toss toward player", maxDur: 0.41f);
            AddOneShot(cues, "AQUA_IMPACT", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_ProjectileSplash", 0.72f, 0.98f, 1.05f, 0.006f, 0.06f, 0f, "Real-time aqua cast", maxDur: 0.55f);

            // 15. AURORA_BEAM (Medium 135 DMG)
            AddOneShot(cues, "AURORA_BEAM", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_IceSparkleShort", 0.56f, 0.98f, 1.04f, 0.04f, 0.04f, -0.14f, "Crystalline cold halo");
            AddLoop(cues, "AURORA_BEAM", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_AuroraBeamLoop", 0.56f, 1.00f, 1.02f, 0.08f, 0.18f, 0.08f, BattleSoundStopRule.OnOverlayWave2, 3.80f, "Continuous shimmering beam across travel -> overlay");
            AddOneShot(cues, "AURORA_BEAM", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_SplashSnapIce", 0.76f, 0.96f, 1.02f, 0.01f, 0.18f, 0.16f, "Crystalline contact burst", maxDur: 1.00f);
            AddOneShot(cues, "AURORA_BEAM", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_IceSparkleShort", 0.72f, 1.00f, 1.05f, 0.008f, 0.045f, 0f, "Bright crystalline beam throw", maxDur: 0.41f);
            AddOneShot(cues, "AURORA_BEAM", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_SplashSnapIce", 0.72f, 0.98f, 1.04f, 0.008f, 0.08f, 0f, "Real-time aurora cast", maxDur: 0.65f);

            // 16. FROZEN_WOOD (Medium 115 DMG, Root + Chill)
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_StreamSwell", 0.54f, 0.86f, 0.90f, 0.05f, 0.06f, -0.12f, "Cold heavy stream gather");
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_StreamLow", 0.68f, 0.96f, 1.01f, 0.03f, 0.12f, 0.04f, "Heavy chilled water stream", maxDur: 1.80f);
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_SplashHeavyLow", 0.80f, 0.96f, 1.00f, 0.006f, 0.20f, 0.16f, "Pitched-down weighty freeze crash", maxDur: 1.85f);
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.OverlayWave1, "Aqua/SFX_Aqu_IceCrackShard", 0.54f, 1.04f, 1.09f, 0.004f, 0.06f, 0.14f, "Rectangular shard frost crack 1");
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.OverlayWave2, "Aqua/SFX_Aqu_IceCrackShard", 0.52f, 1.12f, 1.16f, 0.004f, 0.06f, 0.18f, "Rectangular shard frost crack 2");
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_ProjectileHeavy", 0.70f, 0.94f, 0.98f, 0.008f, 0.05f, 0f, "Heavy frost throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "FROZEN_WOOD", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_ProjectileHeavy", 0.70f, 0.94f, 0.98f, 0.008f, 0.06f, 0f, "Real-time frozen wood cast", maxDur: 0.60f);

            // 17. STEAM (Medium 105 DMG, Blind + 25% Burn -> Aqua + Magma thermal hiss)
            AddOneShot(cues, "STEAM", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_SteamBubbleSwell", 0.56f, 1.00f, 1.06f, 0.05f, 0.06f, -0.14f, "Simmering water-heat gather (Aqua+Magma)");
            AddOneShot(cues, "STEAM", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_SteamJetHiss", 0.72f, 1.00f, 1.06f, 0.025f, 0.12f, 0.05f, "Pressurized scalding steam jet", maxDur: 1.75f);
            AddOneShot(cues, "STEAM", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_SteamScaldBurst", 0.80f, 0.98f, 1.04f, 0.006f, 0.22f, 0.16f, "Scalding splash & steam hiss blowout", maxDur: 1.60f);
            AddOneShot(cues, "STEAM", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_SteamScaldShort", 0.70f, 1.02f, 1.08f, 0.006f, 0.05f, 0f, "Pressurized steam projectile throw", maxDur: 0.41f);
            AddOneShot(cues, "STEAM", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_SteamScaldShort", 0.72f, 1.00f, 1.06f, 0.006f, 0.06f, 0f, "Real-time steam spray", maxDur: 0.60f);

            // 18. FROZEN_HEAT (Heavy 145 DMG, Chill + Burn -> Aqua + Magma thermal clash)
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_FrozenHeatSwell", 0.60f, 1.00f, 1.04f, 0.05f, 0.05f, -0.14f, "Twin water droplet & spark gather (Aqua+Magma)");
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_FrozenHeatStream", 0.78f, 0.98f, 1.02f, 0.02f, 0.12f, 0.05f, "Intertwined torrent & flame whoosh", maxDur: 1.80f);
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_FrozenHeatImpact", 0.86f, 0.98f, 1.02f, 0.006f, 0.25f, 0.16f, "Fire-meets-ice thermal shock explosion", maxDur: 2.00f);
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.OverlayWave1, "Aqua/SFX_Aqu_IceCrackShard", 0.56f, 1.00f, 1.06f, 0.005f, 0.08f, 0.16f, "Frost & sizzle wave 1");
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.OverlayWave2, "Aqua/SFX_Aqu_IceCrackShard", 0.54f, 1.06f, 1.12f, 0.005f, 0.08f, 0.18f, "Frost & sizzle wave 2");
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_ProjectileSteam", 0.78f, 1.02f, 1.06f, 0.008f, 0.05f, 0f, "Thermal frozen-heat orb throw", maxDur: 0.41f);
            AddOneShot(cues, "FROZEN_HEAT", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_ProjectileSteam", 0.80f, 0.98f, 1.04f, 0.008f, 0.06f, 0f, "Real-time frozen-heat cast", maxDur: 0.65f);

            // 19. SURF (Heavy 155 DMG, sweeping wave)
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_StreamSwell", 0.64f, 0.92f, 0.96f, 0.06f, 0.05f, -0.14f, "Rising deep ocean tide");
            AddLoop(cues, "SURF", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_TidalStreamLoop", 0.72f, 0.98f, 1.01f, 0.06f, 0.10f, 0.04f, BattleSoundStopRule.OnOverlayStart, 2.20f, "Surging tidal wave stream up to crash");
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_TidalCrashHeavy", 0.90f, 0.98f, 1.02f, 0.005f, 0.26f, 0.14f, "Heavy plunging tidal wave slam", maxDur: 2.35f);
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.OverlayWave1, "Aqua/SFX_Aqu_SplashPunch", 0.66f, 0.94f, 0.98f, 0.01f, 0.14f, 0.16f, "Diamond wave surge 2", maxDur: 0.95f);
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.OverlayWave2, "Aqua/SFX_Aqu_SplashWashLight", 0.54f, 0.98f, 1.02f, 0.02f, 0.20f, 0.18f, "Receding wave wash 3 pre-Blink", maxDur: 0.80f);
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_ProjectileHeavy", 0.82f, 0.96f, 1.01f, 0.006f, 0.05f, 0f, "Tidal crest throw toward player", maxDur: 0.41f);
            AddOneShot(cues, "SURF", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_ProjectileHeavy", 0.82f, 0.94f, 1.00f, 0.006f, 0.06f, 0f, "Real-time surf cast", maxDur: 0.65f);

            // 20. BLIZZARD (Heavy 180 DMG, Strongest Aqua glacial storm)
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.StrikeStart, "Aqua/SFX_Aqu_BlizzardWindSwell", 0.66f, 0.96f, 1.00f, 0.06f, 0.05f, -0.14f, "Freezing vortex spin-up");
            AddLoop(cues, "BLIZZARD", BattleSoundVisualBeat.StrikeMid, "Aqua/SFX_Aqu_BlizzardLoop", 0.68f, 0.98f, 1.01f, 0.08f, 0.18f, 0.10f, BattleSoundStopRule.OnExitAnimationPhase, 4.70f, "Continuous howling glacial storm spanning Strike -> Overlay");
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.OverlayStart, "Aqua/SFX_Aqu_BlizzardImpact", 0.92f, 0.98f, 1.02f, 0.005f, 0.26f, 0.14f, "Heavy frozen gale crash & splash crown", maxDur: 2.30f);
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.OverlayWave1, "Aqua/SFX_Aqu_IceCrackShard", 0.70f, 1.12f, 1.18f, 0.004f, 0.08f, 0.16f, "Blizzard ice hail burst 1");
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.OverlayWave2, "Aqua/SFX_Aqu_IceCrackShard", 0.66f, 1.18f, 1.24f, 0.004f, 0.09f, 0.18f, "Blizzard ice hail burst 2");
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.EnemyProjectile, "Aqua/SFX_Aqu_ProjectileBlizzard", 0.84f, 1.02f, 1.08f, 0.006f, 0.05f, 0f, "Glacial squall throw toward player", maxDur: 0.42f);
            AddOneShot(cues, "BLIZZARD", BattleSoundVisualBeat.RealTimeCast, "Aqua/SFX_Aqu_ProjectileBlizzard", 0.84f, 1.00f, 1.06f, 0.006f, 0.06f, 0f, "Real-time blizzard cast", maxDur: 0.65f);

            table.SetCues(cues);
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AAOH BattleFX Audio] Populated BattleMoveAudioTable with {cues.Count} visual-beat cues across 20 Plasma/Magma/Aqua moves (GAMBIT, HOLY_TRINITY & FIRE_CLOAK untouched/silent).");
            return table;
        }

        private static void ConfigureAudioImporters()
        {
            if (!AssetDatabase.IsValidFolder(BattleFxFolder))
            {
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { BattleFxFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                bool isLoopClip = path.IndexOf("Loop", StringComparison.OrdinalIgnoreCase) >= 0;
                bool changed = false;

                if (importer.forceToMono)
                {
                    importer.forceToMono = false;
                    changed = true;
                }
                if (importer.loadInBackground)
                {
                    importer.loadInBackground = false;
                    changed = true;
                }

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType desiredLoad = isLoopClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                AudioCompressionFormat desiredFmt = isLoopClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;

                if (settings.loadType != desiredLoad ||
                    settings.compressionFormat != desiredFmt ||
                    Mathf.Abs(settings.quality - 0.88f) > 0.02f)
                {
                    settings.loadType = desiredLoad;
                    settings.compressionFormat = desiredFmt;
                    settings.quality = 0.88f;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void AddOneShot(
            List<BattleSoundCueEntry> cues,
            string spellId,
            BattleSoundVisualBeat beat,
            string relClipPath,
            float gain,
            float pitchMin,
            float pitchMax,
            float fadeIn,
            float fadeOut,
            float pan,
            string notes,
            float maxDur = 0f)
        {
            AudioClip clip = LoadClip(relClipPath);
            cues.Add(new BattleSoundCueEntry
            {
                spellId = spellId,
                visualBeat = beat,
                primaryClip = clip,
                layerClip = null,
                layerDelaySeconds = 0f,
                layerGainScale = 1f,
                isLoop = false,
                stopRule = BattleSoundStopRule.OnExitAnimationPhase,
                maxDurationSeconds = maxDur,
                gain = gain,
                pitchMin = pitchMin,
                pitchMax = pitchMax,
                fadeInSeconds = fadeIn,
                fadeOutSeconds = fadeOut,
                stereoPan = pan,
                notes = notes
            });
        }

        private static void AddLoop(
            List<BattleSoundCueEntry> cues,
            string spellId,
            BattleSoundVisualBeat beat,
            string relClipPath,
            float gain,
            float pitchMin,
            float pitchMax,
            float fadeIn,
            float fadeOut,
            float pan,
            BattleSoundStopRule stopRule,
            float maxDur,
            string notes)
        {
            AudioClip clip = LoadClip(relClipPath);
            cues.Add(new BattleSoundCueEntry
            {
                spellId = spellId,
                visualBeat = beat,
                primaryClip = clip,
                layerClip = null,
                layerDelaySeconds = 0f,
                layerGainScale = 1f,
                isLoop = true,
                stopRule = stopRule,
                maxDurationSeconds = maxDur,
                gain = gain,
                pitchMin = pitchMin,
                pitchMax = pitchMax,
                fadeInSeconds = fadeIn,
                fadeOutSeconds = fadeOut,
                stereoPan = pan,
                notes = notes
            });
        }

        private static AudioClip LoadClip(string relPath)
        {
            string full = $"{BattleFxFolder}/{relPath}.wav";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(full);
            if (clip == null)
            {
                Debug.LogWarning($"[AAOH BattleFX Audio] Clip not found at '{full}'.");
            }
            return clip;
        }
    }
}
