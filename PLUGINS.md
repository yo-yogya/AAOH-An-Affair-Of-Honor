# AAOH dependencies

Checked 2026-10-24. Existing pinned versions are retained for the first device build; this is not a claim that they are the newest releases or device-validated.

| Dependency | Installed pin | Status |
| --- | --- | --- |
| Unity | 6000.6.0f1 | Existing editor; do not mislabel as the requested LTS without verifying release channel |
| Universal Render Pipeline | 17.6.0 | Existing mobile renderer includes ARBackgroundRendererFeature |
| AR Foundation / ARCore XR | 6.6.2 / 6.6.2 | Matching pins, camera gate pending |
| XR Management | 4.7.0 | Android ARCore startup configured by build tool |
| Input System | 1.19.0 | TrackedPoseDriver camera bindings |
| MediaPipe Unity | Not installed | Select and validate in Phase 2 |
| Vosk | Not installed | Select and validate in Phase 3 |

Primary installation references:
- [Google AR Foundation setup](https://developers.google.com/ar/develop/unity-arf/getting-started-ar-foundation): match ARCore and AR Foundation versions; enable the Android provider.
- [MediaPipe Unity plugin](https://github.com/homuler/MediaPipeUnityPlugin): import a prebuilt package; Android needs the shared C++ runtime. Verify the selected release's native ABI and camera-image integration before installation.
- [MediaPipe releases](https://github.com/homuler/MediaPipeUnityPlugin/releases): current release listing checked; no plugin version is claimed working yet.
- [Vosk installation](https://alphacephei.com/vosk/install): Android artifacts are distributed through Maven Central; the official page links a Unity integration. Pin an exact native library/model pair in Phase 3 rather than copying the documentation's floating version expression.

Do not install or upgrade all packages at once while diagnosing the first device build.
