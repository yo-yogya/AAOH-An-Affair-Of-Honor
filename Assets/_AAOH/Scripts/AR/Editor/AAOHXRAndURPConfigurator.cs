using System;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace AAOH.AR.Editor
{
    /// <summary>
    /// Configures URP Mobile Render Pipeline + ARBackgroundRendererFeature (required for ARCore/ARKit/XR Simulation camera feed),
    /// creates the ARPlaneVisualizer prefab, and enables XR Simulation (Standalone Editor), ARCore (Android), and ARKit (iOS).
    /// </summary>
    public static class AAOHXRAndURPConfigurator
    {
        public const string SettingsFolder = "Assets/_AAOH/Settings";
        public const string ArPrefabsFolder = "Assets/_AAOH/Prefabs/AR";
        public const string RendererAssetPath = SettingsFolder + "/AAOH_URP_Renderer.asset";
        public const string PipelineAssetPath = SettingsFolder + "/AAOH_URP_Pipeline.asset";
        public const string PlaneVisualizerPrefabPath = ArPrefabsFolder + "/ARPlaneVisualizer.prefab";
        public const string PlaneVisualizerMatPath = ArPrefabsFolder + "/Mat_ARPlaneVisualizer.mat";
        public const string XrGeneralSettingsAssetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        public const string SimulationPreferencesPath = "Assets/XR/UserSimulationSettings/Resources/XRSimulationPreferences.asset";
        public const string StandaloneSimulationLoaderPath = "Assets/XR/Loaders/SimulationLoader.asset";
        public const string AndroidArCoreLoaderPath = "Assets/XR/Loaders/ARCoreLoader.asset";
        public const string IosArKitLoaderPath = "Assets/XR/Loaders/ARKitLoader.asset";

        [MenuItem("AAOH/AR/Configure URP & XR Simulation", priority = 25)]
        public static void ConfigureAllArAndUrpSettings()
        {
            EnsureFolders();
            EnsureUrpPipelineWithArBackground();
            EnsureArPlaneVisualizerPrefab();
            EnsureXrPlugInManagementLoaders();
            EnsureSimulationEnvironmentAssigned();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AAOH AR Configurator] Configured URP Mobile Pipeline (ARBackgroundRendererFeature + SRP Batcher), ARPlaneVisualizer, and XR Loaders (Simulation / ARCore / ARKit).");
        }

        public static UniversalRenderPipelineAsset EnsureUrpPipelineWithArBackground()
        {
            EnsureFolders();

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "AAOH_URP_Renderer";
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
                AssetDatabase.SaveAssets();
            }

            // Ensure ARBackgroundRendererFeature is attached as a persistent sub-asset so ARCore/ARKit/XR Simulation renders camera background.
            bool hasArFeature = false;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is ARBackgroundRendererFeature)
                {
                    hasArFeature = true;
                    break;
                }
            }

            if (!hasArFeature)
            {
                var arBg = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                arBg.name = "ARBackgroundRendererFeature";
                AssetDatabase.AddObjectToAsset(arBg, rendererData);
                AssetDatabase.SaveAssets();

                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(arBg, out _, out long localId))
                {
                    var so = new SerializedObject(rendererData);
                    SerializedProperty featProp = so.FindProperty("m_RendererFeatures");
                    SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");
                    if (featProp != null && mapProp != null)
                    {
                        featProp.arraySize++;
                        featProp.GetArrayElementAtIndex(featProp.arraySize - 1).objectReferenceValue = arBg;
                        mapProp.arraySize++;
                        mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = localId;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        rendererData.rendererFeatures.Add(arBg);
                    }
                }
                else
                {
                    rendererData.rendererFeatures.Add(arBg);
                }

                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "AAOH_URP_Pipeline";
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            }

            // Configure Mobile 60 FPS settings + SRP Batcher
            pipeline.useSRPBatcher = true;
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 1.0f;
            pipeline.shadowDistance = 20f;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int prevQuality = QualitySettings.GetQualityLevel();
            for (int q = 0; q < QualitySettings.names.Length; q++)
            {
                QualitySettings.SetQualityLevel(q, applyExpensiveChanges: false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(prevQuality, applyExpensiveChanges: false);

            AssetDatabase.SaveAssets();
            return pipeline;
        }

        public static GameObject EnsureArPlaneVisualizerPrefab()
        {
            EnsureFolders();

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PlaneVisualizerMatPath);
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

            if (mat == null && unlitShader != null)
            {
                mat = new Material(unlitShader);
                mat.name = "Mat_ARPlaneVisualizer";
                AssetDatabase.CreateAsset(mat, PlaneVisualizerMatPath);
            }
            else if (mat != null && unlitShader != null && mat.shader != unlitShader)
            {
                mat.shader = unlitShader;
            }

            if (mat != null)
            {
                // Translucent cyan horizontal surface overlay
                Color cyanOverlay = new Color(0.18f, 0.78f, 1.0f, 0.28f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cyanOverlay);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", cyanOverlay);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.renderQueue = (int)RenderQueue.Transparent;
                EditorUtility.SetDirty(mat);
            }

            var root = new GameObject("ARPlaneVisualizer",
                typeof(ARPlane),
                typeof(ARPlaneMeshVisualizer),
                typeof(MeshFilter),
                typeof(MeshRenderer),
                typeof(MeshCollider));

            var mr = root.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PlaneVisualizerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        public static void EnsureXrPlugInManagementLoaders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR"))
            {
                AssetDatabase.CreateFolder("Assets", "XR");
            }

            XRGeneralSettingsPerBuildTarget perTarget = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out perTarget);

            if (perTarget == null)
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XrGeneralSettingsAssetPath);
            }

            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, XrGeneralSettingsAssetPath);
                AssetDatabase.SaveAssets();
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);

            EnsureLoaderForBuildTarget(perTarget, BuildTargetGroup.Standalone, StandaloneSimulationLoaderPath, "UnityEngine.XR.Simulation.SimulationLoader");
            EnsureLoaderForBuildTarget(perTarget, BuildTargetGroup.Android, AndroidArCoreLoaderPath, "UnityEngine.XR.ARCore.ARCoreLoader");
            EnsureLoaderForBuildTarget(perTarget, BuildTargetGroup.iOS, IosArKitLoaderPath, "UnityEngine.XR.ARKit.ARKitLoader");

            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureSimulationEnvironmentAssigned()
        {
            ScriptableObject prefs = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SimulationPreferencesPath);
            if (prefs == null)
            {
                return;
            }

            var so = new SerializedObject(prefs);
            SerializedProperty envProp = so.FindProperty("m_EnvironmentPrefab");
            SerializedProperty fallbackProp = so.FindProperty("m_FallbackEnvironmentPrefab");
            if (envProp != null && envProp.objectReferenceValue == null && fallbackProp != null && fallbackProp.objectReferenceValue != null)
            {
                envProp.objectReferenceValue = fallbackProp.objectReferenceValue;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(prefs);
            }
        }

        private static void EnsureLoaderForBuildTarget(
            XRGeneralSettingsPerBuildTarget perTarget,
            BuildTargetGroup group,
            string loaderAssetPath,
            string loaderTypeFullName)
        {
            if (!perTarget.HasSettingsForBuildTarget(group))
            {
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            }

            XRGeneralSettings targetSettings = perTarget.SettingsForBuildTarget(group);
            if (targetSettings == null)
            {
                return;
            }

            targetSettings.InitManagerOnStart = true;

            if (targetSettings.Manager == null)
            {
                var mgr = ScriptableObject.CreateInstance<XRManagerSettings>();
                mgr.name = $"{group} XRManagerSettings";
                string hostPath = AssetDatabase.GetAssetOrScenePath(perTarget);
                if (!string.IsNullOrEmpty(hostPath))
                {
                    AssetDatabase.AddObjectToAsset(mgr, hostPath);
                }
                targetSettings.Manager = mgr;
                EditorUtility.SetDirty(targetSettings);
            }

            XRLoader existingAsset = AssetDatabase.LoadAssetAtPath<XRLoader>(loaderAssetPath);
            if (existingAsset != null)
            {
                bool alreadyActive = false;
                var loaders = targetSettings.Manager.activeLoaders;
                for (int i = 0; i < loaders.Count; i++)
                {
                    if (loaders[i] == existingAsset)
                    {
                        alreadyActive = true;
                        break;
                    }
                }

                if (!alreadyActive)
                {
                    targetSettings.Manager.TryAddLoader(existingAsset);
                }
            }
            else if (!string.IsNullOrEmpty(loaderTypeFullName))
            {
                XRPackageMetadataStore.AssignLoader(targetSettings.Manager, loaderTypeFullName, group);
            }

            EditorUtility.SetDirty(targetSettings.Manager);
            EditorUtility.SetDirty(targetSettings);
        }

        private static void EnsureFolders()
        {
            EnsureSubFolder("Assets", "_AAOH");
            EnsureSubFolder("Assets/_AAOH", "Settings");
            EnsureSubFolder("Assets/_AAOH", "Prefabs");
            EnsureSubFolder("Assets/_AAOH/Prefabs", "AR");
        }

        private static void EnsureSubFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
