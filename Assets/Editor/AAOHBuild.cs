using System;
using System.IO;
using System.Linq;
using AAOH.AR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;

namespace AAOH.Editor
{
    public static class AAOHBuild
    {
        public const string ScenePath = "Assets/Scenes/AAOH_CameraGate.unity";

        [MenuItem("AAOH/Prepare Android camera gate")]
        public static void PrepareCameraGate()
        {
            // Do not discard unsaved scene edits when invoked interactively.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException("Scene save was cancelled; preparation and build stopped.");

            PlayerSettings.productName = "AAOH";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.aaoh.spellcasting");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (xr == null || xr.Manager == null)
                throw new InvalidOperationException("Android XR settings are missing. Enable ARCore in XR Plug-in Management.");
            xr.InitManagerOnStart = true;
            xr.Manager.automaticLoading = true;
            xr.Manager.automaticRunning = true;
            foreach (var loader in xr.Manager.activeLoaders.ToArray())
                if (loader.GetType().FullName != "UnityEngine.XR.ARCore.ARCoreLoader") xr.Manager.TryRemoveLoader(loader);
            if (!xr.Manager.activeLoaders.Any(loader => loader.GetType().FullName == "UnityEngine.XR.ARCore.ARCoreLoader"))
                throw new InvalidOperationException("ARCore loader is not configured for Android.");
            EditorUtility.SetDirty(xr);
            EditorUtility.SetDirty(xr.Manager);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
            if (pipeline == null || renderer == null || !renderer.rendererFeatures.Any(f => f is ARBackgroundRendererFeature && f.isActive))
                throw new InvalidOperationException("Mobile URP renderer must contain an enabled ARBackgroundRendererFeature.");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            // An Android quality override must not silently select a different renderer.
            int originalQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            var originObject = new GameObject("XR Origin");
            var origin = originObject.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originObject.transform, false);
            var cameraObject = new GameObject("AR Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(offset.transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            var manager = cameraObject.AddComponent<ARCameraManager>();
            manager.requestedFacingDirection = CameraFacingDirection.World;
            cameraObject.AddComponent<ARCameraBackground>();
            var driver = cameraObject.AddComponent<TrackedPoseDriver>();
            var position = new InputAction("Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            var tracking = new InputAction("Tracking State", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer");
            tracking.AddBinding("<HandheldARInputDevice>/trackingState");
            driver.positionInput = new InputActionProperty(position);
            driver.rotationInput = new InputActionProperty(rotation);
            driver.trackingStateInput = new InputActionProperty(tracking);
            cameraObject.AddComponent<CameraGateMonitor>();
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            origin.CameraYOffset = 0;
            if (!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath))
                throw new IOException("Could not save camera gate scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("[AAOH] Camera gate prepared: ARCore, URP camera background, IL2CPP ARM64, GLES3, API 26+.");
        }

        [MenuItem("AAOH/Build Android camera gate APK")]
        public static void BuildCameraGate()
        {
            PrepareCameraGate();
            Directory.CreateDirectory("Builds/Android");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Android/AAOH-CameraGate.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/aaoh-build-result.txt", $"{DateTimeOffset.Now:O}\nResult: {report.summary.result}\nErrors: {report.summary.totalErrors}\nSize: {report.summary.totalSize}\n");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"AAOH Android build failed: {report.summary.result}, {report.summary.totalErrors} errors. See Logs/aaoh-build.log.");
            Debug.Log($"[AAOH] APK built: {report.summary.outputPath}");
        }
    }
}
