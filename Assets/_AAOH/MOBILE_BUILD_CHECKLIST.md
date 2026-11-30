# AAOH Mobile Build & Optimization Checklist (Android ARCore & iOS ARKit)

## 1. Android Build Settings (ARCore)
- **File > Build Profiles (or Build Settings) > Android:**
  - **Scripting Backend:** `IL2CPP`
  - **Target Architectures:** Enable **ARM64** only for store builds (disable ARMv7 unless supporting legacy 32-bit hardware; ARCore requires ARM64 on modern Play Store releases).
  - **Minimum API Level:** Android 8.0 Oreo (`API 26`) or higher (required by ARCore 6.x).
  - **Target API Level:** Automatic (highest installed / Play Store compliant).
  - **Graphics APIs:** Uncheck *Auto Graphics API* if targeting wide device compatibility; prioritize **OpenGLES3** or **Vulkan** (verify AR Camera Background rendering on target ARCore device if Vulkan is enabled).
  - **Multithreaded Rendering:** Enabled.
- **XR Plug-in Management (Android tab):**
  - Enable **Google ARCore**.
  - Set ARCore Requirement to **Optional** (recommended so `ArenaModeController` can fall back cleanly to Non-AR Tabletop Mode on non-ARCore devices) or **Required** if AR is mandatory.
- **Permissions:**
  - Camera permission (`android.permission.CAMERA`) is auto-merged by ARCore XR Plug-in; verify runtime camera prompt handling on first launch.

## 2. iOS Build Settings (ARKit)
- **File > Build Profiles > iOS:**
  - **Scripting Backend:** `IL2CPP`
  - **Architecture:** `ARM64`
  - **Target minimum iOS Version:** `13.0` or `14.0`+.
  - **Graphics APIs:** `Metal` (Auto Graphics API enabled).
- **Player Settings > iOS > Other Settings:**
  - **Camera Usage Description (`NSCameraUsageDescription`):** Set a clear user-facing string (e.g., *"Camera access is required to place the AR battle arena in your space."*). **Required** or iOS App Store submission / ARKit launch will crash/reject.
  - **Requires ARKit Support:** Leave unchecked if supporting older non-ARKit devices via `ArenaModeController` Non-AR fallback; check only if restricting App Store eligibility strictly to ARKit hardware.
- **XR Plug-in Management (iOS tab):**
  - Enable **Apple ARKit**.

## 3. URP Mobile Renderer & AR Background Setup
- **Graphics / Quality Settings:**
  - Assign a Mobile `UniversalRenderPipelineAsset` (e.g., `URP-Balanced` or custom mobile URP asset) in **Project Settings > Graphics** and **Project Settings > Quality** (Android/iOS levels).
- **Renderer Features (Mobile `UniversalRendererData`):**
  - Add **`AR Background Renderer Feature`** to the active URP Renderer asset; without it, the physical AR camera feed renders black in URP.
- **Mobile Quality Budget (60 FPS Target):**
  - **Render Scale:** `0.85` – `1.0`
  - **MSAA:** `Disabled` or `2x` (avoid `4x`+ on mid-tier mobile GPUs with AR passthrough).
  - **HDR:** `Disabled` (saves bandwidth on tile-based mobile GPUs unless bloom specifically requires it).
  - **Shadows:** `Main Light Cast Shadows` off or `Hard Shadows` / `1024` single cascade (`Max Distance <= 10m`) for Tabletop/AR tabletop props.
  - **Post-Processing:** Keep disabled or limit to lightweight mobile color grading.

## 4. SRP Batcher & Draw Call Verification
- **Enable SRP Batcher:**
  - Select your `UniversalRenderPipelineAsset` -> expand **Advanced** -> confirm **`SRP Batcher`** is **checked (`true`)**.
- **Shader & Material Rules:**
  - Use SRP-Batcher-compatible URP shaders (`Universal Render Pipeline/Lit`, `Universal Render Pipeline/Simple Lit`, `Universal Render Pipeline/Unlit`, or URP-compatible Shader Graphs).
  - Avoid runtime `renderer.material` property clones—use `MaterialPropertyBlock` (as implemented in `ArenaVisualController`) for per-terrain tints where needed, or share material presets across pooled props/VFX.
  - Enable **GPU Instancing** on repeated arena prop/environment materials where applicable.
- **Verify in Editor / Device Profiling:**
  1. Open **Window > Analysis > Frame Debugger** in Play Mode (or connected to a development device build).
  2. Expand `RenderOpaque` / `RenderTransparent` passes and confirm draw calls group under **`SRP Batch`** rather than individual unbatched `DrawMesh` calls.
  3. Keep total scene draw calls `< 100` during active AR combat.

## 5. Texture, Audio & Memory Optimization
- **Textures & Sprites:**
  - Set Android/iOS override format to **ASTC 6x6** (or **ASTC 4x4** for crisp UI icons / pixel-art wizard sprites with `Point` filtering and mipmaps disabled on UI/2D sprites).
  - Cap arena environment textures at `1024x1024` (UI icons `256x256`–`512x512`).
- **Audio Clips:**
  - Short SFX (`CastSfx`, `ImpactSfx`, UI taps): `Decompress On Load` + `ADPCM` (or `Vorbis` quality ~70%).
  - Looping terrain ambience / music (`AmbientLoopSfx`, `combatMusicClip`): `Streaming` + `Vorbis` to minimize RAM usage.
- **Runtime Hygiene:**
  - Ensure `MobilePerformanceConfig` is present in the boot/battle scene (`targetFrameRate = 60`, `vSyncCount = 0`).
  - Confirm `AudioManager`, `VFXPoolManager`, and `FloatingCombatTextPool` are wired so casts/impacts reuse pooled components with zero `Instantiate`/`Destroy` spikes.
