using UnityEngine;

namespace AAOH.Presentation
{
    /// <summary>
    /// Applies mobile frame pacing (60 FPS target), screen-awake policy for AR sessions,
    /// and clean background pause handling on Android/iOS.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobilePerformanceConfig : MonoBehaviour
    {
        [Header("Frame Pacing")]
        [Range(30, 120)] [SerializeField] private int targetFrameRate = 60;
        [SerializeField] private bool disableVSyncForMobile = true;

        [Header("Device Lifecycle")]
        [SerializeField] private bool keepScreenAwake = true;
        [SerializeField] private bool pauseAudioOnBackground = true;

        private void Awake()
        {
            ApplyRuntimeSettings();
        }

        public void ApplyRuntimeSettings()
        {
            Application.targetFrameRate = targetFrameRate;

            if (disableVSyncForMobile)
            {
                QualitySettings.vSyncCount = 0;
            }

            Screen.sleepTimeout = keepScreenAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        private void OnApplicationPause(bool paused)
        {
            if (pauseAudioOnBackground)
            {
                AudioListener.pause = paused;
            }
        }
    }
}
