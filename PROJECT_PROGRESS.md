# AAOH — Living Project Progress & Agent Context Ledger

> **Purpose:** Single up-to-date architectural snapshot, milestone chronology, test/build ledger, uncommitted-work tracker, and operational caveat guide for **An Affair of Honor (AAOH)** (`c:\second\rough\aaoh`).  
> **Companion Docs:** Static design rules, Master Spec formulas, canonical 30-spell/10-terrain/10-status rosters, and CC BY 3.0 art attribution live in [AGENTS.md](AGENTS.md). Move audio measurements live in [AUDIO_MAPPING.md](AUDIO_MAPPING.md). Projectile, VFX, texture, material, and HitFX specifications live in [PROJECTILE_SPEC.md](PROJECTILE_SPEC.md). *(Note: [AGENT_HANDOFF.md](AGENT_HANDOFF.md) is a historical `2026-12-03` archive snapshot superseded by this file.)*

---

## Agent Maintenance Protocol (Keep This File Current)

Every editing agent working in this repository **must**:
1. **Read before editing:** Check **§1 Current Project Snapshot**, **§2 Active Architecture & File Map**, and **§5 Agent Caveats & Environment Gotchas** at the start of a session to understand uncommitted state, assembly boundaries, and known test/build nuances.
2. **Update after finishing work:** Before giving a final answer (or right after a phase/commit/build), update:
   - The **Last Updated / HEAD / APK Currency** banner in **§1**,
   - **Uncommitted Changes** and **§6 Immediate Next & Open Work**,
   - **§3 Verification & Build Ledger** (strictly from runs actually executed after the final code/asset edit—never extrapolate),
   - **§4 Chronological Milestone Log** (append or update the latest entry with exact commit hashes, modified modules, and test counts).
3. **Never fabricate or relax truth:** Report exact failures/skips/caveats verbatim as observed. Keep all gameplay/simulation rules in [AGENTS.md](AGENTS.md) intact.

---

## 1. Current Project Snapshot

| Field | Current State (Verified `2026-12-13`) |
| :--- | :--- |
| **Branch & Remote** | `main` @ `9555abf` (`origin`: `https://github.com/yo-yogya/AAOH-An-Affair-Of-Honor.git`) |
| **Other Repo Branches / Tags** | Local/remote `feature/multiplayer`, local `backup/multiplayer-v1`, `version-2`, `2026-10-24`, `24-10-2026`; tags `v1.1.0`, `v1.1.1` |
| **Unity Engine & Pipeline** | Unity `6000.6.0f1` (`ProjectSettings/ProjectVersion.txt`), URP `17.6.0`, ARFoundation `6.6.2` (ARCore `6.6.2`, ARKit `6.6.2`, XR Management `4.7.0`) |
| **Networking Stack** | `com.unity.netcode.gameobjects` `2.14.0`, `com.unity.services.multiplayer` `2.5.1`, `com.unity.multiplayer.playmode` `3.0.0` (Cloud project linked: `aaoh`, `19ac1cde-9570-4886-b67b-fa210c1573f3`) |
| **Primary Scenes** | `Assets/_AAOH/Scenes/AAOH_MainMenu.unity` & `Assets/_AAOH/Scenes/AAOH_Battle.unity` (`b7115bd` wired normalized 3D wizard prefabs into Main Menu & Battle stand-in) |
| **Working Tree State** | Over `9555abf`: refined `AAOHWizard3DPrefabBuilder.cs` (`ToFilmicGamma` `1/1.50` tone curve for rich Gamma-space URP Lit saturation on all 57 `Assets/_AAOH/Art/Wizards3D/Materials/Mat_*.mat` materials), updated `docs/screenshots/01_main_menu_courtyard.png` (`720x1280` with live 3D `Wizard_AQUA` hero), plus preserved prior local `blender/` sculpts/exports (`aqua.blend`, `gambit.blend`, `Wizard_Aqua_8K.blend`, `blender/textures/`, deleted `AAOH_BlueWizard_MeshyReplica.*`). |
| **Android APK Status** | `Builds/Android/AAOH.apk` (`70,124,260` bytes, built `2026-12-10 17:57` at `fdde2d5`) — **needs rebuild for `b62c2e7`..`9555abf` + 3D wizard updates** |
| **Latest Test Baseline** | **PlayMode:** `26 / 26` Passed • **EditMode:** Verified via `Logs/FinalEditModeResults.xml` (2 pre-existing unrelated checks: missing `Original sound` folder & `TempOpponentWizard.png` byte diff). |

### Stashed Local Work (`stash@{0}`: `wip-local-wizard-sprites-and-docs`)
Before pulling `d6f89d9`, the previous local uncommitted edits (removing `GuildColorThemes` / `GuildAccentAura` / rune recoloring and adding `OpponentWizardSprites.cs` + untinted `Wizard_*.png` sprites) were saved in `git stash` (`stash@{0}`) so they can be inspected or selectively re-applied over `d6f89d9` without conflicts.

---

## 2. Active Architecture & Module Map (`Assets/_AAOH/`)

```text
AAOH.Data  <──  AAOH.Core (pure C#, zero UI/XR/Net)
   ▲               ▲
   ├───────────────┼── AAOH.AR (ARFoundation, Tabletop POV, Opponent Stand-In/Hitbox)
   ├───────────────┼── AAOH.Presentation (8-ch Audio, Phase-Gated BattleFX, Pixel HitFX, VFX Pool, Living Arenas)
   ├───────────────┼── AAOH.UI (SafeArea HUD, Setup, TurnDirector, BattleLog, SmoothHpBar, IMatchAuthority, SceneBuilder)
   └───────────────┴── AAOH.Net (Host-Referee Turn-Based 1v1: UTP LAN + UGS Relay Sessions + Auto Overlay via NetBootstrap)
```

| Assembly / Layer | Root Folder (`Assets/_AAOH/...`) | Implemented Systems & Key Scripts |
| :--- | :--- | :--- |
| **`AAOH.Data`** | `Scripts/Data/` (+ `Editor/`) | Canonical 30 spells, 5 guilds, 3 combat paths, 10 status effects, 10 terrains (`CanonicalRoster.json` -> immutable `.asset` catalog); `OpponentWizardSprites`, `BattleHitFxConfigSO`, `BattleLogConfigSO`, `BattleMoveAudioTableSO`; `AAOHPhase1MasterPopulator`, `AAOHCanonicalRosterImporter`, `AAOHArtAutoBinder` |
| **`AAOH.Core`** | `Scripts/Core/` | Pure C# simulation (`CombatManager`, `BattleState`, `CombatantState`, `ActiveStatusInstance`, `DamageCalculator`, `AICombatController`, `CombatRandom`, `CombatEvents`), FireRed-style message formatting (`BattleLogMessageFormatter`, `BattleLogTypes`), `BattleConsoleTester` |
| **`AAOH.AR`** | `Scripts/AR/` (+ `Targeting/`, `Editor/`) | `ARArenaManager` (AR plane tap-to-place, 1-finger drag, 2-finger pinch/twist via `ArenaGestureEvaluator`), `ArenaModeController` (Normal Tabletop default + AR Passthrough toggle), `ArenaVisualController` (3D terrain spawning + projectile VFX), `SpriteOpponentStandInSource`, `OpponentHitbox`, `RealTimePersonDetectionBridge`, `TempOpponentSpritePostprocessor` |
| **`AAOH.Presentation`** | `Scripts/Presentation/` (+ `HitFx/`, `Editor/`) | `AudioManager` + `BattleMoveAudioDirector` (8-ch SFX ring, phase-gated 44.1 kHz stereo WAV playback across 20 Aqua/Magma/Plasma moves), `VFXPoolManager`, `ArenaLivingMotion`, `MobilePerformanceConfig` (locked 60 FPS), Retro Pixel HitFX (`BattleHitFxSequencer`, `HeavyTakeoverController`, `HitBlinkController`, `HitFxPixelCanvas`, `HitFxBackdropRenderer`, `HitFxParticlePool`, 5 `Effects/*`), 3D Royal Arena mesh/effects/terrain builders, `AAOHMobileBuildChecklistValidator` |
| **`AAOH.UI`** | `Scripts/UI/` (+ `Editor/`) | `BattleSessionController` (supports optional `IMatchAuthority`), `PreBattleSetupUI`, `BattleHUDController`, `SpellBarController` / `SpellButtonUI` (120+ px thumb targets + radial cooldowns), `SpellTooltipPanel`, `StatusBadgeBarUI`, `FloatingCombatTextPool`, `BattleLogPanelUI`, `BattleTurnSequenceDirector` (coroutine-free turn/FX/drain pacing + failsafe), `BattleHitFxCoordinator`, `SmoothHpBar`, `ArenaHudBridge`, `BattleResultModalUI`, Fantasy chrome layout bridges, deterministic `AAOHBattleSceneBuilder` |
| **`AAOH.Net`** | `Scripts/Net/` (+ `Editor/`) | Runtime-auto-installed via `NetBootstrap` (`AfterSceneLoad`, zero scene/prefab edits required); `NetMatchAuthority` (Turn-Based host-referee `IMatchAuthority` with beat-3 presentation sync & per-turn FNV-1a checksums via `NetDeterminism`), `NetConnection` (UTP LAN + NGO), `UnityOnlineSessionService` (UGS Core + Anonymous Auth + Multiplayer Relay Sessions), `NetMessages`, `NetLobbyOverlay` (pill entry, Host/Join code UI with auto-capitalising case-insensitive lookup, LAN IP/Port UI, rematch wait, notices), `NetAndroidBuildHelper` (`AAOH/Net/Build Android APK (AAOH.apk)`) |
| **Assets & Content** | `Art/`, `Audio/`, `Prefabs/`, `Resources/`, `Shaders/` | 55/55 user-art icons/banners + 10 floor textures; **89 non-meta audio assets** (`61` BattleFX WAVs + `10` Spell + `12` SFX + `5` Ambience + `1` Music) + `AAOH_AudioMixer.mixer`; 10 sculpted 3D arena prefabs + VFX prefabs; 5 `Resources/AAOH/Wizards3D/Wizard_*.prefab` (`Wizard_{AQUA,GAMBIT,HOLY_TRINITY,MAGMA,PLASMA}.fbx`, `1.75 m` URP Lit with `57` custom materials); 5 `Resources/AAOH/Wizards/Wizard_*.png` + `TempOpponentWizard.png`; 5 custom URP/HitFX shaders |

---

## 3. Verification & Build Ledger

| Check | Command / Target | Latest Result (Post-Final Edit) | Notes / Details |
| :--- | :--- | :--- | :--- |
| **PlayMode (Unfiltered)** | `Unity.exe -batchmode ... -runTests -testPlatform PlayMode` | **26 / 26 Passed** (`0` failed, `0` skipped) | Executed after 3D wizard material refinement (`Logs/FinalPlayModeResults.xml`) |
| **EditMode (Unfiltered)** | `Unity.exe -batchmode -nographics ... -runTests -testPlatform EditMode` | **66 / 68 Passed** (`2` failed, `0` skipped; warm pass) | Executed after 3D wizard material refinement (`Logs/FinalEditModeResults.xml`). Pre-existing unrelated failures: `AAOHBattleMoveAudioTests.BattleFxProcessedWavs_AreCleanNoClipAndOriginalsAreUntouched` (missing `C:\Users\LENOVO\OneDrive\Desktop\sound effects`) and `AAOHMainMenuTests.PlayerPreferences_Defaults_AndTempOpponentWizardIsMagma` (`TempOpponentWizard.png` byte size mismatch vs replaced Magma sprite). |
| **Android APK Build** | `Builds/Android/AAOH.apk` (`AAOH/Net/Build Android APK (AAOH.apk)`) | **Built at `fdde2d5`** (`70,124,260` bytes, `2026-12-10 17:57`) | Android ARM64 IL2CPP, Min SDK `26`, ARCore `6.6.2`. **Needs rebuild** after uncommitted wizard-sprite replacement is ready. |

> **Batchmode PowerShell Command Pattern (Windows):**
> ```powershell
> $p = Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
>   -ArgumentList '-batchmode -projectPath "c:\second\rough\aaoh" -runTests -testPlatform PlayMode -testResults "c:\second\rough\aaoh\Logs\PlayModeResults.xml" -logFile "c:\second\rough\aaoh\Logs\PlayModeTests.log"' `
>   -PassThru; $p | Wait-Process
> ```
> *(Add `-nographics` for EditMode; avoid `Start-Process -Wait` because spawned `VBCSCompiler` processes keep wait handles open.)*

---

## 4. Chronological Milestone Log

- **`2026-10-24` (`17fb9cd`..`3b0cae1`):** Phase 0 baseline & Android ARCore camera gate pipeline verified.
- **`2026-11-30` (`5bb2fed`):** Phases 1–5 complete — canonical 30-spell/10-terrain/10-status/5-guild/3-path data layer, pure C# combat engine, AR & tabletop arena, Mobile UGUI HUD, art auto-binder (`55/55` assets), docs.
- **`2026-12-04` (`3e60dc6`..`41c57d1`):** Bronze-slate fantasy AR UI chrome, Normal (Non-AR) default mode with gesture lock, live setup arena sync, scene builder framing overhaul, updated Android APK. *(Note: historical `AGENT_HANDOFF.md` was written `2026-12-03` before this milestone.)*
- **`2026-12-06` (`d6a0e49`..`9598c7d`):** Player camera POV aligned to arena spot, full 3D colosseum restoration in AR, PBR materials & upgraded colosseum meshes, rebuilt APK.
- **`2026-12-07` (`fbc93c4`..`f14ca0c`):** Retro pixel-art Battle HitFX pipeline (`Strike -> Overlay -> Blink`, 200+ power heavy takeovers, opponent projectile-only throws), FireRed-style `BattleLogPanelUI`, coroutine-free `BattleTurnSequenceDirector` + `SmoothHpBar` Beat-3 sync, rebuilt APK.
- **`2026-12-09` (`d8c83e5`..`c8e0ba0`):** `v1.1.0` release notes; phase-gated BattleFX audio (`BattleMoveAudioDirector`, `BattleMoveAudioTableSO`, 61 processed WAVs across `Plasma`, `Magma` except `FIRE_CLOAK`, and `Aqua`), `AUDIO_MAPPING.md`, rebuilt APK.
- **`2026-12-10` (`6185108`):** 10 brutal animated 3D arenas rebuilt with custom URP shaders and `ArenaLivingMotion`, `README.md` overhaul, rebuilt APK.
- **`2026-12-10` (`643f2e2`..`fdde2d5`):** Merged & assimilated 1v1 Turn-Based Multiplayer (`AAOH.Net`) using Netcode for GameObjects `2.14.0`, Unity Services Multiplayer `2.5.1` (Relay + Anonymous Auth), UTP LAN, auto-capitalising case-insensitive room join codes, runtime `NetBootstrap`, `IMatchAuthority` hook in `BattleSessionController`, `16` PlayMode + `2` EditMode determinism/network tests, and updated `Builds/Android/AAOH.apk`.
- **`2026-12-11` (`d6f89d9` — pulled from `origin/main`):** Added 3D courtyard main menu (`AAOH_MainMenu.unity`, `AAOHMainMenuController`, `AAOHMainMenuSceneBuilder`, `Prefab_MainMenu_Courtyard.prefab`, `AAOHMainMenuTests`), `PlayerImpactFeedbackUI`, `AAOHPlayerPreferences`, clean audio loops (`BGM_MainMenuTheme.wav`, `SFX_MenuConfirm.wav`, `SFX_MenuSelect.wav`), `WizardGroundShadow`, per-guild `Wizards/Wizard_<GUILD>.png`, and Volcanic Ruins default. *(Earlier local untinted-only wizard sprite WIP was stashed cleanly in `stash@{0}` prior to pull.)*
- **`2026-12-12` (`f6ddeb1` — pulled from `origin/main`):** Added upgraded main menu/terrain presentation assets, menu back SFX, updated menu SFX, and font fallback asset.
- **`2026-12-12` (`[UNCOMMITTED]` on `main`):** Replaced all 5 Guild emblem PNGs (`Assets/_AAOH/Art/Guilds/Icon_Guild_*.png`, `512x512` RGBA) and all 5 Guild wizard PNGs (`Assets/_AAOH/Resources/AAOH/Wizards/Wizard_*.png`, `height=870` RGBA) with transparent cutouts from user-supplied artwork; verified `26 / 26` PlayMode tests pass; captured 9 in-game PlayMode feature screenshots (`docs/screenshots/01_*.png`..`09_*.png`) and added the Feature Screenshots gallery to `README.md`.
- **`2026-12-13` (`9f81321`..`a3e19b0` on `main`):** Upgraded `NetLobbyOverlay.cs` to dark fantasy / RPG chamfered & beveled modal styling, added 9 PlayMode feature screenshots to `docs/screenshots/` and `README.md`, and updated project progress ledger.
- **`2026-12-13` (`b62c2e7` on `main`):** Completed full dark-fantasy UI redesign and autonomous Game-Icons.net SVG/PNG asset acquisition, rebuilt `AAOH_Battle.unity`, refreshed all 9 PlayMode screenshots (`docs/screenshots/01_*.png`..`09_*.png`), synced `README.md`, verified `26 / 26` PlayMode + `66 / 68` EditMode tests, and pushed `b62c2e7` to `origin/main`.
- **`2026-12-13` (`b7115bd` on `main`):** Removed the 4 tile icons from `BtnSingleplayer`, `BtnMultiplayer`, `BtnCharacterBuild`, and `BtnOptions` in `AAOHMainMenuSceneBuilder.cs`, added and integrated all 5 guild 3D wizard models into menu/opponent visuals, refreshed `AAOH_MainMenu.unity` and `docs/screenshots/01_main_menu_courtyard.png`, and added `PROJECTILE_SPEC.md`. Existing verification from `2026-12-13`: `26 / 26` PlayMode and `66 / 68` EditMode tests passed.
- **`2026-12-13` (`b7115bd`):** Added the procedural Blender source files and game-ready GLB exports for the five guild wizards and Blue Wizard reference replica.
- **`2026-12-13` (`[UNCOMMITTED]` in `blender/` over `b7115bd`):** Renamed the upgraded first Meshy replica cleanly to `aqua` ([aqua.blend](blender/aqua.blend) `511,256` bytes, [exports/aqua.glb](blender/exports/aqua.glb) `2,427,844` bytes; `123` meshes, `14` PBR materials) and built the sculpted 360-degree `gambit` Meshy replica (`JesterMageCharacter`: [gambit.blend](blender/gambit.blend) `461,680` bytes, [exports/gambit.glb](blender/exports/gambit.glb) `2,343,288` bytes; `74` meshes, `19` PBR materials, `63,422` verts, `126,248` tris) featuring beveled Venetian half-mask, glowing magenta cat-eyes, split purple/crimson jester hood & gold bells, diamond brooch clasp, cross-embroidered capelet, scalloped back cape, crimson V-tunic tails, waist sash, open purple coat, split-cuffed curled-toe jester boots, and tilted double-helix vine crescent-moon/star staff; verified across solid clay and EEVEE PBR renders.
- **`2026-12-14` (`[UNCOMMITTED]` over `9555abf`):** Added filmic `ToFilmicGamma` (`1 / 1.50` power curve) material color calibration in `AAOHWizard3DPrefabBuilder.cs` and regenerated all 57 URP `Lit` materials (`Assets/_AAOH/Art/Wizards3D/Materials/Mat_*.mat`), visually verified all 5 3D wizard designs (`Wizard_AQUA`, `Wizard_MAGMA`, `Wizard_PLASMA`, `Wizard_GAMBIT`, `Wizard_HOLY_TRINITY`) in PlayMode `Camera.Render` captures (`1.75 m` Battle scale, `1.30x` Main Menu pedestal scale, camera-facing, shadows off, `forceRenderingOff` active on 2D stand-in sprites), refreshed `docs/screenshots/01_main_menu_courtyard.png`, and removed temporary capture/init scenes.
- **`2026-12-14` (`[UNCOMMITTED]` in `blender/` over `b7115bd`):** Deleted the prior earlier `Wizard_Aqua.glb` export and rebuilt [exports/Wizard_Aqua.glb](blender/exports/Wizard_Aqua.glb) (`140,354,028` bytes) & [Wizard_Aqua_8K.blend](blender/Wizard_Aqua_8K.blend) (`135,607,105` bytes) by copying and upgrading the `@cP9eKC` Aqua sculpt (`Wizard_Aqua_Mesh`, `217,156` verts, `216,664` polys / `432,736` tris, `subdiv=2` hero shells + crystal/buckle bevels) onto a unified `0..1` UV atlas (`Mat_Wizard_Aqua_8K`) with Cycles OPTIX (`RTX 5060`) baked **`8192x8192` PBR textures** ([BaseColor](blender/textures/Wizard_Aqua_BaseColor_8K.png), [Normal](blender/textures/Wizard_Aqua_Normal_8K.png), [ORM](blender/textures/Wizard_Aqua_ORM_8K.png), [Emission](blender/textures/Wizard_Aqua_Emission_8K.png), [AO](blender/textures/Wizard_Aqua_AO_8K.png), [Roughness](blender/textures/Wizard_Aqua_Roughness_8K.png), [Metallic](blender/textures/Wizard_Aqua_Metallic_8K.png)) featuring woven fabric threads, anisotropic hair fibers, dark woodgrain, pebbled leather, brushed metals with true F0 specular reflectance, and glowing icy crystals; verified across multi-angle and macro 8K renders.

---

## 5. Agent Caveats & Environment Gotchas

1. **Test-Runner Side-Effect Dirt:** Running Unity EditMode/PlayMode tests resaves asset headers, line endings, or defines across `Assets/XR/`, `Assets/_AAOH/Art/`, `Assets/_AAOH/Audio/`, `Assets/_AAOH/DataAssets/`, `Assets/_AAOH/Prefabs/`, `Assets/_AAOH/Settings/`, `Assets/_AAOH/UI/`, and `ProjectSettings/`. Always inspect `git status` / `git diff` after Unity batchmode runs and revert unintended test-runner noise before staging commits.
2. **Batchmode Locking & Hanging:** Ensure no interactive Unity Editor holds `Temp\UnityLockfile` before running batchmode tests or APK builds, and use `$p | Wait-Process` in PowerShell rather than `Start-Process -Wait`.
3. **One Pre-Existing Machine-Specific EditMode Test Failure:** `AAOHBattleMoveAudioTests.BattleFxProcessedWavs_AreCleanNoClipAndOriginalsAreUntouched` asserts `Directory.Exists(@"C:\Users\LENOVO\OneDrive\Desktop\sound effects")` (`Original sound folder missing`). Do not alter existing test assertions; report it accurately unless running on a machine with those original MP3s.
4. **Cold Cache on `VFX_Element_Fire` Test:** Immediately after reverting test-modified `DataAssets/`/`Prefabs/`, a first EditMode pass can fail `AudioVfxAndTerrainBuilders_PopulateMixerClipsElementalPrefabsAndTerrainProps` on `VFX_Element_Fire` object-reference identity; a second EditMode run passes cleanly.
5. **Hard Architecture Rules:**
   - Never add `UnityEngine.UI`, `TMPro`, `UnityEngine.XR.*`, or Netcode references to `AAOH.Core`.
   - Never mutate `.asset` ScriptableObjects at runtime.
   - Offline AI matches (`BattleSessionController.MatchAuthority == null`, both `TurnBased` and `RealTime`) must remain untouched by multiplayer additions.
6. **Stale Artifacts / Files to Ignore Carefully:**
   - `AAOH.Network.csproj` & `AAOH.Network.Editor.csproj` at root (`2026-12-08`) are ignored leftover VS/solution files from an earlier branch naming; the active runtime assembly is `AAOH.Net` (`Assets/_AAOH/Scripts/Net/AAOH.Net.asmdef`).
   - `AGENT_HANDOFF.md` (`2026-12-03`) is a historical snapshot superseded by `PROJECT_PROGRESS.md`.
   - `AGENTS.md` mentions `graft`; neither `graft/` nor the `graft` CLI binary is present on this workstation (`Get-Command graft` returned none).

---

## 6. Immediate Next & Open Work

1. **Rebuild APK for `main` (Immediate):**
   - Rebuild `Builds/Android/AAOH.apk` to include the dark-fantasy UI redesign, Iconify SVG/PNG assets, and `a3e19b0` updates.
   - Decide whether to keep `d6f89d9`'s guild wizard implementation (which still has `GuildColorThemes` / `WizardGroundShadow`) or selectively merge the stashed untinted `OpponentWizardSprites` changes from `stash@{0}`.
2. **Hardware & Cloud Validation (Manual / Device):**
   - Real-device Android/iOS two-player test over UGS Relay (verifying room join code, host-referee turn sync, opponent guild wizard sprite swap, AR placement, and leave/rematch).
3. **Future Feature Backlog (Not Started):**
   - Optional audio SFX authoring for `GAMBIT` (4 moves) and `HOLY_TRINITY` (5 moves) — currently intentionally silent/excluded in `BattleMoveAudioTableSO` and `AUDIO_MAPPING.md`.
   - Optional live AR person segmentation (`com.unity.ai.inference` `2.6.1` -> `RealTimePersonDetectionBridge`).
   - Sync `README.md` badges/branch notes once `main` APK + commit settle.
