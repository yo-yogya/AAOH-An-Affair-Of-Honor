using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Generates Assets/_AAOH/Audio/AAOH_AudioMixer.mixer (Master -> SFX, Ambient, Music)
    /// and lightweight synthesized PCM WAV SFX, elemental cast/impact, ambience, and music clips,
    /// configuring mobile-friendly Vorbis import compression.
    /// </summary>
    public static class AAOHAudioAssetBuilder
    {
        public const string AudioRoot = "Assets/_AAOH/Audio";
        public const string SfxFolder = AudioRoot + "/SFX";
        public const string SpellSfxFolder = AudioRoot + "/Spells";
        public const string AmbienceFolder = AudioRoot + "/Ambience";
        public const string MusicFolder = AudioRoot + "/Music";
        public const string AudioMixerPath = AudioRoot + "/AAOH_AudioMixer.mixer";

        private const int SampleRate = 22050;

        public readonly struct AudioAssetSet
        {
            public readonly AudioMixer Mixer;
            public readonly AudioMixerGroup SfxGroup;
            public readonly AudioMixerGroup AmbientGroup;
            public readonly AudioMixerGroup MusicGroup;

            public readonly AudioClip BattleMusicClip;
            public readonly AudioClip BattleStartClip;
            public readonly AudioClip DefaultCastSfx;
            public readonly AudioClip DefaultMissSfx;
            public readonly AudioClip StandardImpactSfx;
            public readonly AudioClip CriticalImpactSfx;
            public readonly AudioClip ShieldBlockSfx;
            public readonly AudioClip DefaultHealSfx;
            public readonly AudioClip DefaultStatusSfx;
            public readonly AudioClip StatusTickSfx;
            public readonly AudioClip StatusClearSfx;
            public readonly AudioClip VictorySfx;
            public readonly AudioClip DefeatSfx;

            public AudioAssetSet(
                AudioMixer mixer,
                AudioMixerGroup sfxGroup,
                AudioMixerGroup ambientGroup,
                AudioMixerGroup musicGroup,
                AudioClip battleMusicClip,
                AudioClip battleStartClip,
                AudioClip defaultCastSfx,
                AudioClip defaultMissSfx,
                AudioClip standardImpactSfx,
                AudioClip criticalImpactSfx,
                AudioClip shieldBlockSfx,
                AudioClip defaultHealSfx,
                AudioClip defaultStatusSfx,
                AudioClip statusTickSfx,
                AudioClip statusClearSfx,
                AudioClip victorySfx,
                AudioClip defeatSfx)
            {
                Mixer = mixer;
                SfxGroup = sfxGroup;
                AmbientGroup = ambientGroup;
                MusicGroup = musicGroup;
                BattleMusicClip = battleMusicClip;
                BattleStartClip = battleStartClip;
                DefaultCastSfx = defaultCastSfx;
                DefaultMissSfx = defaultMissSfx;
                StandardImpactSfx = standardImpactSfx;
                CriticalImpactSfx = criticalImpactSfx;
                ShieldBlockSfx = shieldBlockSfx;
                DefaultHealSfx = defaultHealSfx;
                DefaultStatusSfx = defaultStatusSfx;
                StatusTickSfx = statusTickSfx;
                StatusClearSfx = statusClearSfx;
                VictorySfx = victorySfx;
                DefeatSfx = defeatSfx;
            }
        }

        [MenuItem("AAOH/Phase 5/Build AudioMixer & Combat Audio Clips", priority = 41)]
        public static void BuildAllAudioAssetsFromMenu()
        {
            AudioAssetSet set = EnsureAllAudioAssets();
            Debug.Log(
                $"[AAOH Audio Builder] Ready: Mixer={(set.Mixer != null ? set.Mixer.name : "null")}, " +
                $"Groups=({(set.SfxGroup != null ? "SFX" : "Missing")}/" +
                $"{(set.AmbientGroup != null ? "Ambient" : "Missing")}/" +
                $"{(set.MusicGroup != null ? "Music" : "Missing")}).");
        }

        public static AudioAssetSet EnsureAllAudioAssets()
        {
            EnsureFolders();

            AudioMixer mixer = EnsureAudioMixer(out AudioMixerGroup sfxGroup, out AudioMixerGroup ambientGroup, out AudioMixerGroup musicGroup);

            // Core Combat SFX
            AudioClip battleStart = EnsureSweepClip(SfxFolder + "/SFX_BattleStart.wav", 0.45f, 330f, 660f, 0.25f, addHarmonic: true);
            AudioClip defaultCast = EnsureSweepClip(SfxFolder + "/SFX_Cast_Default.wav", 0.24f, 440f, 880f, 0.12f, addHarmonic: true);
            AudioClip missClip = EnsureNoiseClip(SfxFolder + "/SFX_Miss.wav", 0.20f, 0.45f, pitchBias: 0.7f);
            AudioClip stdImpact = EnsureImpactClip(SfxFolder + "/SFX_Impact_Standard.wav", 0.22f, 150f, 55f, noiseMix: 0.35f);
            AudioClip critImpact = EnsureImpactClip(SfxFolder + "/SFX_Impact_Critical.wav", 0.34f, 240f, 65f, noiseMix: 0.45f, chimeFreq: 987.77f);
            AudioClip shieldBlock = EnsureMetalClangClip(SfxFolder + "/SFX_ShieldBlock.wav", 0.28f, 520f);
            AudioClip healClip = EnsureChordArpeggioClip(SfxFolder + "/SFX_Heal.wav", 0.38f, 523.25f, 659.25f, 783.99f);
            AudioClip statusApply = EnsureSweepClip(SfxFolder + "/SFX_StatusApply.wav", 0.26f, 620f, 930f, 0.08f, addHarmonic: true);
            AudioClip statusTick = EnsureSweepClip(SfxFolder + "/SFX_StatusTick.wav", 0.16f, 290f, 210f, 0.15f, addHarmonic: false);
            AudioClip statusClear = EnsureChordArpeggioClip(SfxFolder + "/SFX_StatusClear.wav", 0.28f, 659.25f, 880f, 1046.5f);
            AudioClip victory = EnsureChordArpeggioClip(SfxFolder + "/SFX_Victory.wav", 0.78f, 523.25f, 659.25f, 1046.5f);
            AudioClip defeat = EnsureChordArpeggioClip(SfxFolder + "/SFX_Defeat.wav", 0.72f, 392f, 311.13f, 261.63f);

            // Elemental Spell Cast & Impact SFX
            EnsureSweepClip(SpellSfxFolder + "/SFX_Cast_Fire.wav", 0.26f, 280f, 560f, 0.30f, addHarmonic: true);
            EnsureImpactClip(SpellSfxFolder + "/SFX_Impact_Fire.wav", 0.30f, 175f, 50f, noiseMix: 0.50f);
            EnsureSweepClip(SpellSfxFolder + "/SFX_Cast_WaterIce.wav", 0.26f, 520f, 1040f, 0.18f, addHarmonic: false);
            EnsureImpactClip(SpellSfxFolder + "/SFX_Impact_WaterIce.wav", 0.28f, 310f, 110f, noiseMix: 0.28f, chimeFreq: 1174.66f);
            EnsureSweepClip(SpellSfxFolder + "/SFX_Cast_ElectricWind.wav", 0.22f, 740f, 1320f, 0.25f, addHarmonic: true);
            EnsureImpactClip(SpellSfxFolder + "/SFX_Impact_ElectricWind.wav", 0.26f, 420f, 95f, noiseMix: 0.45f, chimeFreq: 1318.51f);
            EnsureChordArpeggioClip(SpellSfxFolder + "/SFX_Cast_Holy.wav", 0.30f, 587.33f, 880f, 1174.66f);
            EnsureImpactClip(SpellSfxFolder + "/SFX_Impact_Holy.wav", 0.30f, 260f, 120f, noiseMix: 0.15f, chimeFreq: 880f);
            EnsureSweepClip(SpellSfxFolder + "/SFX_Cast_DarkGambit.wav", 0.26f, 410f, 210f, 0.22f, addHarmonic: true);
            EnsureImpactClip(SpellSfxFolder + "/SFX_Impact_DarkGambit.wav", 0.28f, 145f, 48f, noiseMix: 0.40f);

            // Terrain Ambience Loops (seamlessly looping 2.0s)
            EnsureAmbienceLoopClip(AmbienceFolder + "/AMB_Fire.wav", 2.0f, baseFreq: 98f, shimmerFreq: 196f, airMix: 0.28f);
            EnsureAmbienceLoopClip(AmbienceFolder + "/AMB_Water.wav", 2.0f, baseFreq: 130.8f, shimmerFreq: 261.6f, airMix: 0.35f);
            EnsureAmbienceLoopClip(AmbienceFolder + "/AMB_Wind.wav", 2.0f, baseFreq: 164.8f, shimmerFreq: 329.6f, airMix: 0.42f);
            EnsureAmbienceLoopClip(AmbienceFolder + "/AMB_HolyNature.wav", 2.0f, baseFreq: 196f, shimmerFreq: 392f, airMix: 0.12f);
            EnsureAmbienceLoopClip(AmbienceFolder + "/AMB_VoidShadow.wav", 2.0f, baseFreq: 82.4f, shimmerFreq: 123.5f, airMix: 0.22f);

            // Combat Music Loop (6.0s seamless bed)
            AudioClip battleMusic = EnsureBattleMusicLoop(MusicFolder + "/BGM_BattleTheme.wav", 6.0f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return new AudioAssetSet(
                mixer,
                sfxGroup,
                ambientGroup,
                musicGroup,
                battleMusic,
                battleStart,
                defaultCast,
                missClip,
                stdImpact,
                critImpact,
                shieldBlock,
                healClip,
                statusApply,
                statusTick,
                statusClear,
                victory,
                defeat);
        }

        private static AudioMixer EnsureAudioMixer(
            out AudioMixerGroup sfxGroup,
            out AudioMixerGroup ambientGroup,
            out AudioMixerGroup musicGroup)
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath);
            Type controllerType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");

            if (mixer == null && controllerType != null)
            {
                MethodInfo createMethod = controllerType.GetMethod(
                    "CreateMixerControllerAtPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (createMethod != null)
                {
                    mixer = createMethod.Invoke(null, new object[] { AudioMixerPath }) as AudioMixer;
                }
            }

            if (mixer != null && controllerType != null && controllerType.IsInstanceOfType(mixer))
            {
                EnsureMixerSubgroup(controllerType, mixer, "SFX");
                EnsureMixerSubgroup(controllerType, mixer, "Ambient");
                EnsureMixerSubgroup(controllerType, mixer, "Music");
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(AudioMixerPath, ImportAssetOptions.ForceUpdate);
                mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath);
            }

            sfxGroup = FindGroup(mixer, "SFX");
            ambientGroup = FindGroup(mixer, "Ambient");
            musicGroup = FindGroup(mixer, "Music");
            return mixer;
        }

        private static void EnsureMixerSubgroup(Type controllerType, AudioMixer mixer, string groupName)
        {
            if (FindGroup(mixer, groupName) != null)
            {
                return;
            }

            PropertyInfo masterProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object masterGroup = masterProp?.GetValue(mixer);
            if (masterGroup == null)
            {
                return;
            }

            MethodInfo createNewGroup = FindMethod(controllerType, "CreateNewGroup", 2) ?? FindMethod(controllerType, "CreateNewGroup", 1);
            MethodInfo addChild = FindMethod(controllerType, "AddChildToParent", 2);

            if (createNewGroup == null || addChild == null)
            {
                return;
            }

            object[] createArgs = createNewGroup.GetParameters().Length == 2
                ? new object[] { groupName, false }
                : new object[] { groupName };

            object newGroup = createNewGroup.Invoke(mixer, createArgs);
            if (newGroup == null)
            {
                return;
            }

            addChild.Invoke(mixer, new[] { newGroup, masterGroup });
            TryAddGroupToActiveView(controllerType, mixer, newGroup);
        }

        private static void TryAddGroupToActiveView(Type controllerType, AudioMixer mixer, object group)
        {
            PropertyInfo viewsProp = controllerType.GetProperty("views", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo currentViewProp = controllerType.GetProperty("currentViewIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo addToView = FindMethod(controllerType, "AddGroupToCurrentView", 1);
            if (viewsProp == null || currentViewProp == null || addToView == null)
            {
                return;
            }

            if (viewsProp.GetValue(mixer) is Array views &&
                currentViewProp.GetValue(mixer) is int viewIndex &&
                viewIndex >= 0 &&
                viewIndex < views.Length)
            {
                addToView.Invoke(mixer, new[] { group });
            }
        }

        private static MethodInfo FindMethod(Type type, string name, int parameterCount)
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == name && methods[i].GetParameters().Length == parameterCount)
                {
                    return methods[i];
                }
            }
            return null;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            if (mixer == null)
            {
                return null;
            }

            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i] != null && string.Equals(groups[i].name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return groups[i];
                }
            }
            return null;
        }

        private static AudioClip EnsureSweepClip(
            string assetPath,
            float durationSeconds,
            float startFreq,
            float endFreq,
            float noiseAmount,
            bool addHarmonic)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(256, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            float phase = 0f;
            uint rng = (uint)assetPath.GetHashCode() | 1u;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float freq = Mathf.Lerp(startFreq, endFreq, t * (2f - t));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase);
                if (addHarmonic)
                {
                    tone = tone * 0.7f + Mathf.Sin(phase * 1.5f) * 0.3f;
                }

                float noise = NextWhiteNoise(ref rng);
                float env = Envelope(t, attack: 0.06f, release: 0.35f);
                samples[i] = (tone * (1f - noiseAmount) + noise * noiseAmount) * env * 0.65f;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: false);
        }

        private static AudioClip EnsureNoiseClip(string assetPath, float durationSeconds, float amplitude, float pitchBias)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(256, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            uint rng = (uint)assetPath.GetHashCode() | 1u;
            float lp = 0f;
            float alpha = Mathf.Clamp(pitchBias, 0.1f, 0.9f);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float w = NextWhiteNoise(ref rng);
                lp += (w - lp) * alpha;
                float env = Envelope(t, 0.08f, 0.45f);
                samples[i] = lp * env * amplitude;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: false);
        }

        private static AudioClip EnsureImpactClip(
            string assetPath,
            float durationSeconds,
            float startFreq,
            float endFreq,
            float noiseMix,
            float chimeFreq = 0f)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(256, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            float phase = 0f;
            float chimePhase = 0f;
            uint rng = (uint)assetPath.GetHashCode() | 1u;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float drop = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.45f));
                phase += (2f * Mathf.PI * drop) / SampleRate;
                float punch = Mathf.Sin(phase) * Mathf.Exp(-t * 7.5f);
                float burst = NextWhiteNoise(ref rng) * Mathf.Exp(-t * 14f) * noiseMix;

                float chime = 0f;
                if (chimeFreq > 1f)
                {
                    chimePhase += (2f * Mathf.PI * chimeFreq) / SampleRate;
                    chime = Mathf.Sin(chimePhase) * Mathf.Exp(-t * 4.5f) * 0.35f;
                }

                samples[i] = Mathf.Clamp((punch * 0.8f + burst + chime) * 0.75f, -0.95f, 0.95f);
            }

            return WriteAndImportWav(assetPath, samples, isLooping: false);
        }

        private static AudioClip EnsureMetalClangClip(string assetPath, float durationSeconds, float baseFreq)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(256, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float sec = (float)i / SampleRate;
                float m1 = Mathf.Sin(2f * Mathf.PI * baseFreq * sec);
                float m2 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.414f) * sec) * 0.55f;
                float m3 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 2.13f) * sec) * 0.35f;
                float env = Mathf.Exp(-t * 7f) * Mathf.Clamp01(t * 60f);
                samples[i] = (m1 + m2 + m3) * 0.35f * env;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: false);
        }

        private static AudioClip EnsureChordArpeggioClip(string assetPath, float durationSeconds, float f1, float f2, float f3)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(256, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float sec = (float)i / SampleRate;

                float n1 = Mathf.Sin(2f * Mathf.PI * f1 * sec) * Envelope(Mathf.Clamp01(t * 2.2f), 0.05f, 0.6f);
                float t2 = Mathf.Clamp01((t - 0.14f) * 1.7f);
                float n2 = t > 0.14f ? Mathf.Sin(2f * Mathf.PI * f2 * sec) * Envelope(t2, 0.05f, 0.65f) : 0f;
                float t3 = Mathf.Clamp01((t - 0.28f) * 1.45f);
                float n3 = t > 0.28f ? Mathf.Sin(2f * Mathf.PI * f3 * sec) * Envelope(t3, 0.05f, 0.7f) : 0f;

                samples[i] = (n1 * 0.42f + n2 * 0.38f + n3 * 0.40f) * 0.65f;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: false);
        }

        private static AudioClip EnsureAmbienceLoopClip(string assetPath, float durationSeconds, float baseFreq, float shimmerFreq, float airMix)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(512, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            uint rng = (uint)assetPath.GetHashCode() | 1u;
            float lp = 0f;

            // Round frequencies so integer cycles fit inside durationSeconds cleanly for zero-click looping
            float cBase = Mathf.Max(1f, Mathf.Round(baseFreq * durationSeconds)) / durationSeconds;
            float cShimmer = Mathf.Max(1f, Mathf.Round(shimmerFreq * durationSeconds)) / durationSeconds;
            float lfoRate = 1f / durationSeconds;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float w = NextWhiteNoise(ref rng);
                lp += (w - lp) * 0.06f;

                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * lfoRate * sec);
                float pad = (Mathf.Sin(2f * Mathf.PI * cBase * sec) * 0.65f +
                             Mathf.Sin(2f * Mathf.PI * cShimmer * sec) * 0.35f) * swell;
                float seamFade = Mathf.Clamp01(Mathf.Min(i, count - 1 - i) / (SampleRate * 0.03f));
                samples[i] = ((pad * (1f - airMix) + lp * airMix * 1.4f) * 0.30f) * seamFade;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: true);
        }

        private static AudioClip EnsureBattleMusicLoop(string assetPath, float durationSeconds)
        {
            if (AssetExists(assetPath, out AudioClip existing))
            {
                return existing;
            }

            int count = Mathf.Max(512, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[count];
            float[] arpNotes = { 220f, 261.63f, 329.63f, 392f, 329.63f, 261.63f, 246.94f, 293.66f };
            float stepSeconds = durationSeconds / 16f;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                int stepIdx = Mathf.FloorToInt(sec / stepSeconds) % arpNotes.Length;
                float stepPos = (sec % stepSeconds) / stepSeconds;

                float noteFreq = Mathf.Round(arpNotes[stepIdx] * durationSeconds) / durationSeconds;
                float bassFreq = Mathf.Round(110f * durationSeconds) / durationSeconds;

                float pluckEnv = Mathf.Exp(-stepPos * 4.5f) * Mathf.Clamp01(stepPos * 20f);
                float pluck = Mathf.Sin(2f * Mathf.PI * noteFreq * sec) * pluckEnv * 0.28f;
                float pad = (Mathf.Sin(2f * Mathf.PI * bassFreq * sec) * 0.65f +
                             Mathf.Sin(2f * Mathf.PI * (bassFreq * 1.5f) * sec) * 0.35f) * 0.22f;

                float seamFade = Mathf.Clamp01(Mathf.Min(i, count - 1 - i) / (SampleRate * 0.04f));
                samples[i] = (pluck + pad) * seamFade;
            }

            return WriteAndImportWav(assetPath, samples, isLooping: true);
        }

        private static bool AssetExists(string assetPath, out AudioClip clip)
        {
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            return clip != null;
        }

        private static float Envelope(float t, float attack, float release)
        {
            float a = attack > 0.0001f ? Mathf.Clamp01(t / attack) : 1f;
            float rStart = 1f - release;
            float r = (t > rStart && release > 0.0001f) ? Mathf.Clamp01((1f - t) / release) : 1f;
            return a * r;
        }

        private static float NextWhiteNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return ((state & 0xFFFFu) / 32767.5f) - 1f;
        }

        private static AudioClip WriteAndImportWav(string assetPath, float[] samples, bool isLooping)
        {
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            int byteRate = SampleRate * 2;
            int dataBytes = samples.Length * 2;

            using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(SampleRate);
                bw.Write(byteRate);
                bw.Write((short)2); // Block align
                bw.Write((short)16); // Bits per sample
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);

                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), -32767, 32767);
                    bw.Write(pcm);
                }
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer != null)
            {
                importer.forceToMono = !isLooping;
                importer.loadInBackground = isLooping;
                AudioImporterSampleSettings def = importer.defaultSampleSettings;
                def.loadType = isLooping ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                def.compressionFormat = AudioCompressionFormat.Vorbis;
                def.quality = 0.68f;
                importer.defaultSampleSettings = def;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "Audio");
            EnsureFolder(AudioRoot, "SFX");
            EnsureFolder(AudioRoot, "Spells");
            EnsureFolder(AudioRoot, "Ambience");
            EnsureFolder(AudioRoot, "Music");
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
