using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AAOH.Net.Editor
{
    public static class NetAndroidBuildHelper
    {
        private const string MainBattleScenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
        private const string OutputApkPath = "Builds/Android/AAOH.apk";

        [MenuItem("AAOH/Net/Build Android APK (AAOH.apk)", priority = 60)]
        public static void BuildAndroidApkMenu()
        {
            BuildAndroidApkInternal(exitOnComplete: false);
        }

        public static void BuildAndroidApkBatch()
        {
            BuildAndroidApkInternal(exitOnComplete: true);
        }

        private static void BuildAndroidApkInternal(bool exitOnComplete)
        {
            try
            {
                ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
                AndroidArchitecture arch = PlayerSettings.Android.targetArchitectures;
                int minSdk = (int)PlayerSettings.Android.minSdkVersion;

                if (backend != ScriptingImplementation.IL2CPP)
                {
                    throw new InvalidOperationException($"Expected Android ScriptingBackend IL2CPP, found {backend}.");
                }

                if ((arch & AndroidArchitecture.ARM64) == 0)
                {
                    throw new InvalidOperationException($"Expected Android ARM64 architecture, found {arch}.");
                }

                if (minSdk < 24)
                {
                    throw new InvalidOperationException($"Expected Android MinSDK >= 24 for ARCore, found {minSdk}.");
                }

                bool sceneEnabled = false;
                EditorBuildSettingsScene[] configuredScenes = EditorBuildSettings.scenes;
                for (int i = 0; i < configuredScenes.Length; i++)
                {
                    if (configuredScenes[i].enabled &&
                        string.Equals(configuredScenes[i].path, MainBattleScenePath, StringComparison.OrdinalIgnoreCase))
                    {
                        sceneEnabled = true;
                        break;
                    }
                }

                if (!sceneEnabled)
                {
                    throw new InvalidOperationException($"Main battle scene '{MainBattleScenePath}' is not enabled in EditorBuildSettings.");
                }

                string dir = Path.GetDirectoryName(OutputApkPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_AAOH/Scenes/AAOH_MainMenu.unity", MainBattleScenePath },
                    locationPathName = OutputApkPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                Debug.Log($"[AAOH Android Build] Result={summary.result}, Size={summary.totalSize} bytes, Warnings={summary.totalWarnings}, Errors={summary.totalErrors}, Output={summary.outputPath}");

                if (summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"Android APK build failed: {summary.result} (errors={summary.totalErrors}).");
                }

                if (exitOnComplete)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AAOH Android Build] Failed: {ex}");
                if (exitOnComplete)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
