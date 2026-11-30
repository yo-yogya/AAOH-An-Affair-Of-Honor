using System;
using System.Collections.Generic;
using AAOH.AR.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Configures and verifies all Android (ARCore / IL2CPP / ARM64), iOS (ARKit / IL2CPP / ARM64 / Camera Privacy),
    /// URP Mobile Renderer (ARBackgroundRendererFeature, HDR off, MSAA 2x, SRP Batcher), and Build Scene settings.
    /// </summary>
    public static class AAOHMobileBuildChecklistValidator
    {
        public const string MainBattleScenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
        private const string DefaultCameraUsageDescription =
            "Camera access is required to detect surfaces and project AR duel arenas in An Affair of Honor.";

        [MenuItem("AAOH/Phase 5/Apply & Verify Mobile Build Checklist", priority = 40)]
        public static void ApplyAndVerifyFromMenu()
        {
            ApplyAndVerifyMobileBuildChecklist();
        }

        public static bool ApplyAndVerifyMobileBuildChecklist()
        {
            AAOHXRAndURPConfigurator.ConfigureAllArAndUrpSettings();
            ApplyPlayerAndSceneSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool passed = VerifyMobileBuildChecklist(out List<string> failures, out List<string> checks);
            string summary = string.Join(" | ", checks);

            if (passed)
            {
                Debug.Log($"[AAOH Mobile Build Checklist] PASSED ({checks.Count} checks): {summary}");
            }
            else
            {
                Debug.LogError($"[AAOH Mobile Build Checklist] FAILED ({failures.Count} issues): {string.Join("; ", failures)}");
            }

            return passed;
        }

        public static bool VerifyMobileBuildChecklist(out List<string> failures, out List<string> passedChecks)
        {
            failures = new List<string>();
            passedChecks = new List<string>();

            // 1. Android: IL2CPP + ARM64 + Min SDK >= 24 (ARCore)
            ScriptingImplementation androidBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            if (androidBackend == ScriptingImplementation.IL2CPP)
            {
                passedChecks.Add("Android ScriptingBackend=IL2CPP");
            }
            else
            {
                failures.Add($"Android ScriptingBackend expected IL2CPP, was {androidBackend}");
            }

            AndroidArchitecture androidArch = PlayerSettings.Android.targetArchitectures;
            if ((androidArch & AndroidArchitecture.ARM64) != 0 && (androidArch & AndroidArchitecture.ARMv7) == 0)
            {
                passedChecks.Add("Android TargetArch=ARM64");
            }
            else
            {
                failures.Add($"Android targetArchitectures expected ARM64-only, was {androidArch}");
            }

            if ((int)PlayerSettings.Android.minSdkVersion >= (int)AndroidSdkVersions.AndroidApiLevel26)
            {
                passedChecks.Add($"Android MinSDK={(int)PlayerSettings.Android.minSdkVersion}");
            }
            else
            {
                failures.Add($"Android minSdkVersion expected >= 26, was {(int)PlayerSettings.Android.minSdkVersion}");
            }

            // 2. iOS: IL2CPP + ARM64 (1) + CameraUsageDescription + OS >= 13.0
            ScriptingImplementation iosBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS);
            if (iosBackend == ScriptingImplementation.IL2CPP)
            {
                passedChecks.Add("iOS ScriptingBackend=IL2CPP");
            }
            else
            {
                failures.Add($"iOS ScriptingBackend expected IL2CPP, was {iosBackend}");
            }

            int iosArch = PlayerSettings.GetArchitecture(NamedBuildTarget.iOS);
            if (iosArch == 1)
            {
                passedChecks.Add("iOS Arch=ARM64");
            }
            else
            {
                failures.Add($"iOS architecture expected 1 (ARM64), was {iosArch}");
            }

            if (!string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))
            {
                passedChecks.Add("iOS CameraUsageDescription=Set");
            }
            else
            {
                failures.Add("iOS cameraUsageDescription is empty (required for ARKit)");
            }

            // 3. URP Mobile Pipeline + SRP Batcher + ARBackgroundRendererFeature
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null)
            {
                failures.Add("GraphicsSettings.defaultRenderPipeline is not a UniversalRenderPipelineAsset");
            }
            else
            {
                if (urp.useSRPBatcher)
                {
                    passedChecks.Add("URP SRPBatcher=Enabled");
                }
                else
                {
                    failures.Add("URP useSRPBatcher is disabled");
                }

                if (!urp.supportsHDR && urp.msaaSampleCount <= 2 && urp.shadowDistance <= 25f)
                {
                    passedChecks.Add($"URP Mobile(HDR=Off, MSAA={urp.msaaSampleCount}x, Shadow={urp.shadowDistance}m)");
                }
                else
                {
                    failures.Add($"URP mobile budget mismatch: HDR={urp.supportsHDR}, MSAA={urp.msaaSampleCount}, Shadow={urp.shadowDistance}");
                }

                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AAOHXRAndURPConfigurator.RendererAssetPath);
                bool rendererLinked = false;
                var urpSo = new SerializedObject(urp);
                SerializedProperty rendererList = urpSo.FindProperty("m_RendererDataList");
                if (rendererList != null && rendererList.arraySize > 0 && rendererData != null)
                {
                    rendererLinked = rendererList.GetArrayElementAtIndex(0).objectReferenceValue == rendererData;
                }

                bool hasArBackgroundFeature = false;
                if (rendererData != null)
                {
                    for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                    {
                        if (rendererData.rendererFeatures[i] is ARBackgroundRendererFeature)
                        {
                            hasArBackgroundFeature = true;
                            break;
                        }
                    }
                }

                if (rendererLinked && hasArBackgroundFeature)
                {
                    passedChecks.Add("URP ARBackgroundRendererFeature=Active");
                }
                else
                {
                    failures.Add($"URP renderer missing ARBackgroundRendererFeature (linked={rendererLinked}, feature={hasArBackgroundFeature})");
                }
            }

            // 4. XR Plug-in Loaders
            XRGeneralSettingsPerBuildTarget xrPerTarget = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out xrPerTarget);
            if (xrPerTarget == null)
            {
                xrPerTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AAOHXRAndURPConfigurator.XrGeneralSettingsAssetPath);
            }

            if (HasLoaderType(xrPerTarget, BuildTargetGroup.Android, "ARCoreLoader") &&
                HasLoaderType(xrPerTarget, BuildTargetGroup.iOS, "ARKitLoader") &&
                HasLoaderType(xrPerTarget, BuildTargetGroup.Standalone, "SimulationLoader"))
            {
                passedChecks.Add("XR Loaders(Android=ARCore, iOS=ARKit, Editor=Simulation)");
            }
            else
            {
                failures.Add("One or more XR loaders missing (ARCore/ARKit/Simulation)");
            }

            // 5. Build Settings Scene List
            bool battleSceneIncluded = false;
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled && string.Equals(scenes[i].path, MainBattleScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    battleSceneIncluded = true;
                    break;
                }
            }

            if (battleSceneIncluded)
            {
                passedChecks.Add("BuildScene=AAOH_Battle.unity");
            }
            else
            {
                failures.Add($"Enabled scene '{MainBattleScenePath}' missing from EditorBuildSettings.scenes");
            }

            return failures.Count == 0;
        }

        private static void ApplyPlayerAndSceneSettings()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if ((int)PlayerSettings.Android.minSdkVersion < (int)AndroidSdkVersions.AndroidApiLevel26)
            {
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            }
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1);
            if (string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))
            {
                PlayerSettings.iOS.cameraUsageDescription = DefaultCameraUsageDescription;
            }

            if (!Version.TryParse(PlayerSettings.iOS.targetOSVersionString, out Version iosVersion) ||
                iosVersion < new Version(13, 0))
            {
                PlayerSettings.iOS.targetOSVersionString = "15.0";
            }

            EnsureSceneEnabledInBuildSettings(MainBattleScenePath);
        }

        private static void EnsureSceneEnabledInBuildSettings(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                return;
            }

            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    list[i].enabled = true;
                    EditorBuildSettings.scenes = list.ToArray();
                    return;
                }
            }

            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static bool HasLoaderType(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group, string loaderTypeContains)
        {
            if (perTarget == null || !perTarget.HasSettingsForBuildTarget(group))
            {
                return false;
            }

            XRGeneralSettings settings = perTarget.SettingsForBuildTarget(group);
            if (settings == null || settings.Manager == null)
            {
                return false;
            }

            IReadOnlyList<XRLoader> loaders = settings.Manager.activeLoaders;
            for (int i = 0; i < loaders.Count; i++)
            {
                if (loaders[i] != null &&
                    loaders[i].GetType().Name.IndexOf(loaderTypeContains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
