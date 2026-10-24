using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace AAOH.AR
{
    /// <summary>Device evidence for Gate 0; camera frames alone do not prove visual correctness.</summary>
    [RequireComponent(typeof(ARCameraManager))]
    public sealed class CameraGateMonitor : MonoBehaviour
    {
        private ARCameraManager cameraManager;
        private int frames;
        private float lastFrameAt = -1;
        private float nextLogAt;
        private float fps;
        private float sampleSeconds;
        private int sampleFrames;
        private GUIStyle heading;
        private GUIStyle body;

        private void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            cameraManager = GetComponent<ARCameraManager>();
        }

        private void OnEnable() => GetComponent<ARCameraManager>().frameReceived += OnFrame;
        private void OnDisable() => GetComponent<ARCameraManager>().frameReceived -= OnFrame;

        private void OnFrame(ARCameraFrameEventArgs args)
        {
            frames++;
            lastFrameAt = Time.realtimeSinceStartup;
        }

        private void OnApplicationPause(bool paused)
        {
            // Require fresh frames after resume; never display a stale healthy status.
            lastFrameAt = -1;
        }

        private void Update()
        {
            sampleSeconds += Time.unscaledDeltaTime;
            sampleFrames++;
            if (sampleSeconds >= 1)
            {
                fps = sampleFrames / sampleSeconds;
                sampleFrames = 0;
                sampleSeconds = 0;
            }
            if (Time.realtimeSinceStartup >= nextLogAt)
            {
                nextLogAt = Time.realtimeSinceStartup + 5;
                Debug.Log($"[AAOH CameraGate] state={ARSession.state} reason={ARSession.notTrackingReason} " +
                    $"permission={cameraManager.permissionGranted} frames={frames} fresh={HasFreshFrame} fps={fps:F1}");
            }
        }

        private bool HasFreshFrame => lastFrameAt >= 0 && Time.realtimeSinceStartup - lastFrameAt < 2;

        private void OnGUI()
        {
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
                body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            }
            float scale = Mathf.Max(1, Screen.width / 480f);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var safe = Screen.safeArea;
            var panel = new Rect(safe.x / scale + 12, (Screen.height - safe.yMax) / scale + 12,
                safe.width / scale - 24, 245);
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 14, panel.y + 10, panel.width - 28, panel.height - 20));
            GUILayout.Label("AAOH / CAMERA CHECK", heading);
            GUILayout.Label($"AR: {ARSession.state}  |  {fps:F0} FPS", body);
            GUILayout.Label($"Camera frames: {frames}  |  Permission: {cameraManager.permissionGranted}", body);
            string message = ARSession.state == ARSessionState.Unsupported
                ? "This device does not support ARCore. Use a supported Android phone."
                : !cameraManager.permissionGranted
                    ? "Allow camera access when Android asks. If denied, enable it in this app's Android settings."
                    : HasFreshFrame
                        ? "Live frames received. Check that your room is visible and follows the phone as you move."
                        : "Waiting for camera frames. Move slowly in a well-lit room.";
            GUILayout.Label(message, body);
            GUILayout.Label($"Tracking: {ARSession.notTrackingReason}", body);
            GUILayout.EndArea();
            GUI.matrix = oldMatrix;
        }
    }
}
