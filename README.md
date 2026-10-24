# AAOH

Android AR spellcasting project. The new mode follows the supplied pose-plus-incantation plan. The repository also contains an earlier turn-based combat prototype; its automated tests do not prove the new game's device gates.

## Current milestone: Android camera gate

Open this project in Unity 6000.6.0f1 with Android Build Support, SDK, NDK, and OpenJDK installed.

Run from PowerShell at the repository root:

```powershell
./scripts/build-camera-gate.ps1
```

Or use **AAOH > Build Android camera gate APK** in Unity. The build tool creates `Assets/Scenes/AAOH_CameraGate.unity`, configures ARCore and the mobile URP camera background, and builds only that scene. Existing combat scenes are preserved. Output: `Builds/Android/AAOH-CameraGate.apk`; detailed log: `Logs/aaoh-build.log`.

For an authorized USB-connected phone:

```powershell
./scripts/build-camera-gate.ps1 -Install -Device YOUR_ADB_SERIAL
```

The test APK uses development/debug signing. It is not the final signed release.

## Gate 0 device check

1. Use an ARCore-supported Android phone (Android 8/API 26 or later) with Google Play Services for AR installed.
2. Enable USB debugging, connect USB, and accept the phone's authorization prompt.
3. Install and launch the camera gate APK. Allow camera permission on the phone.
4. Verify the real room is visible, the frame counter increases, and moving the phone changes the view naturally.
5. Record phone model, Android version, AR state, FPS, and any error. Check background/resume too.

A growing camera frame counter is diagnostic evidence; visual confirmation is still required. Microphone permission is deferred until voice recognition exists. No body or voice recognition is implemented in this milestone.

## Existing regression checks

```powershell
dotnet run --project VerificationTests/VerificationTests.csproj
```

See `PROGRESS.md` for actual gates and work time, and `PLUGINS.md` for dependency pins and references.
