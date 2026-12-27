# AAOH — Living Project Progress & Agent Context Ledger

> **Purpose:** Single up-to-date architectural snapshot, milestone chronology, test/build ledger, uncommitted-work tracker, and operational caveat guide for **An Affair of Honor (AAOH)** (`C:\Users\LENOVO\OneDrive\Desktop\AAOH-An-Affair-Of-Honor`).
> **Companion Docs:** Static design rules, Master Spec formulas, canonical 30-spell/10-terrain/10-status rosters, and CC BY 3.0 art attribution live in [AGENTS.md](AGENTS.md). Move audio measurements live in [AUDIO_MAPPING.md](AUDIO_MAPPING.md). *(Note: [AGENT_HANDOFF.md](AGENT_HANDOFF.md) is a historical `2026-12-03` archive snapshot superseded by this file.)*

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

| Field | Current State (Reviewed `2026-12-27`) |
| :--- | :--- |
| **Branch & Remote** | `main` at `74ceb1c` (`5666850` arena glitch + `74ceb1c` ledger) (`origin`: `https://github.com/yo-yogya/AAOH-An-Affair-Of-Honor.git`) |
| **Other branches** | Local `2d-to-3d-enemy-models` tracking `origin/2d-to-3d-enemy-models` at `63403b2`. Remote refs include `origin/feature/multiplayer` and two dated branches. |
| **Unity Engine & Pipeline** | Unity `6000.6.0f1` (`ProjectSettings/ProjectVersion.txt`), URP `17.6.0`, ARFoundation `6.6.2` (ARCore `6.6.2`, ARKit `6.6.2`, XR Management `4.7.0`) |
| **Networking Stack** | `com.unity.netcode.gameobjects` `2.14.0`, `com.unity.services.multiplayer` `2.5.1`, `com.unity.multiplayer.playmode` `3.0.0` (Cloud project linked: `aaoh`, `19ac1cde-9570-4886-b67b-fa210c1573f3`) |
| **Primary Scenes** | `Assets/_AAOH/Scenes/AAOH_MainMenu.unity` & `Assets/_AAOH/Scenes/AAOH_Battle.unity` (`d6f89d9` added main menu; `f6ddeb1` upgraded menu/terrain assets; UI redesign committed at b62c2e7) |
| **Uncommitted changes** | None after the 17-commit chronological UI, Multiplayer Lobby, HUD readability, `.gitignore`, and ledger push on top of `74ceb1c`. APKs remain ignored. |
| **Android APK** | `Builds/Android/AAOH.apk` (165,191,223 bytes, Dec 25), installed on Pixel 9a. Predates the Dec 27 preview selectors, arena glitch transition, and Battle/Lobby UI polish. Previous APK retained as `AAOH-20261214.apk`. |
| **Verification** | Dec 27 (post-pull on `74ceb1c` + final UI/Lobby/HUD polish): warm EditMode `AAOHFantasyUITests;AAOHPhase3UITests;AAOHPhase5CanonicalAndPresentationTests` **18 / 18 Passed** (cold first pass hit known §5.4 `VFX_Element_Fire` cache-identity check `17/18`), PlayMode `AAOH.Tests.Net.PlayMode;AAOHPlayModePlayabilityTests;PreviewSelectorTests` **25 / 25 Passed** (`0` failed, `0` skipped: `NetLanLoopbackTests` 9/9, `NetOnlineTests` 7/7, `AAOHPlayModePlayabilityTests` 8/8, `PreviewSelectorTests` 1/1) + visual UI captures verified (`Temp/UIReview/`). Prior Dec 27 pre-pull full EditMode run hit 73/75 (same 2 pre-existing unrelated audio/wizard asset checks). No new APK. |

### Current asset bindings
All ten TerrainSO arenaVisualPrefab GUIDs resolve to matching prefabs under `Assets/_AAOH/Art/Terrains`. The same names under `Prefabs/Terrains` have separate GUIDs. Editable Solstice Court is in `ArtSource/Solstice/HighCourt.blend`. Its camera faces the terrace. The game uses `Assets/_AAOH/Art/Solstice/SolsticeCourt.prefab` and the matching FBX, shader, 21 materials and four 4K relief/color maps. See `ArtSource/Solstice/README.md` for provenance and re-export instructions. The previous courtyard prefab remains available and is no longer loaded by the launch scene.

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
| **`AAOH.AR`** | `Scripts/AR/` (+ `Targeting/`, `Editor/`) | `ARArenaManager` (AR plane tap-to-place, 1-finger drag, 2-finger pinch/twist via `ArenaGestureEvaluator`), `ArenaModeController` (Normal Tabletop default + AR Passthrough toggle), `ArenaVisualController` (3D terrains and camera-projected spell flights via SpellFlightGraphic, SpellFlightImpact and Resources/AAOH/SpellFlight.shader), `SpriteOpponentStandInSource`, `OpponentHitbox`, `RealTimePersonDetectionBridge`, `TempOpponentSpritePostprocessor` |
| **`AAOH.Presentation`** | `Scripts/Presentation/` (+ `HitFx/`, `Editor/`) | `SolsticeCourt` (aspect framing, astrolabe and parallax), `SolsticeCourtBuilder`, `AudioManager` + `BattleMoveAudioDirector` (pooled cues for 26 attacks, table-based flights for 20 Aqua/Magma/Plasma moves, contact transients, shield chime and heavy accent, independent ambience and music), `VFXPoolManager`, `ArenaLivingMotion`, `MobilePerformanceConfig` (locked 60 FPS), Retro Pixel HitFX (`BattleHitFxSequencer`, `HeavyTakeoverController`, `HitBlinkController`, `HitFxPixelCanvas`, `HitFxBackdropRenderer`, `HitFxParticlePool`, 5 `Effects/*`), 3D Royal Arena mesh/effects/terrain builders, `AAOHMobileBuildChecklistValidator` |
| **`AAOH.UI`** | `Scripts/UI/` (+ `Editor/`) | `BattleSessionController` (supports optional `IMatchAuthority`), `PreBattleSetupUI`, `BattleHUDController`, `SpellBarController` / `SpellButtonUI` (120+ px thumb targets + radial cooldowns), `SpellTooltipPanel`, `StatusBadgeBarUI`, `FloatingCombatTextPool`, `BattleLogPanelUI`, `BattleTurnSequenceDirector` (coroutine-free turn/FX/drain pacing + failsafe), `BattleHitFxCoordinator`, `SmoothHpBar`, `ArenaHudBridge`, `BattleResultModalUI`, Fantasy chrome layout bridges, deterministic `AAOHBattleSceneBuilder` |
| **`AAOH.Net`** | `Scripts/Net/` (+ `Editor/`) | Runtime-auto-installed via `NetBootstrap` (`AfterSceneLoad`, zero scene/prefab edits required); `NetMatchAuthority` (Turn-Based host-referee `IMatchAuthority` with beat-3 presentation sync & per-turn FNV-1a checksums via `NetDeterminism`), `NetConnection` (UTP LAN + NGO), `UnityOnlineSessionService` (UGS Core + Anonymous Auth + Multiplayer Relay Sessions), `NetMessages`, `NetLobbyOverlay` (pill entry, Host/Join code UI with auto-capitalising case-insensitive lookup, LAN IP/Port UI, rematch wait, notices), `NetAndroidBuildHelper` (`AAOH/Net/Build Android APK (AAOH.apk)`) |
| **Assets & Content** | `Art/`, `Audio/`, `Prefabs/`, `Resources/`, `Shaders/` | 55/55 user-art icons/banners + 10 floor textures; **94 WAVs in Audio** (`61` BattleFX + `10` Spell + `15` SFX + `6` Ambience + `2` Music), 5 in Resources/AAOH/Audio + `AAOH_AudioMixer.mixer`; 10 sculpted 3D arena prefabs + VFX prefabs; 5 `Resources/AAOH/Wizards/Wizard_*.png` + `TempOpponentWizard.png`; 5 custom URP/HitFX shaders (`AAOH_ArenaSurface`, `AAOH_ArenaFlowFx`, `AAOH_ArenaSkyDome`, `AAOH_HitFxBackdrop`, `AAOH_HitFxSprite`) |

---

## 3. Verification & Build Ledger

**2026-12-27, arena glitch** - Isolated Unity 6000.6.0f1 D3D11. Initial wave1 visual check used a temporary camera canvas. On the revised shader, wave2.xml confirmed the preview selector and existing battle HUD PlayMode tests passed (2/2). The extra capture test completed but its secondary camera used the wrong layer and output blank frames. The corrected wave3.xml capture passed (1/1) and rendered 360 frames. Verified six-second preview with separate HUD compositing and cues mixed at the recorded tap times. All eight files in `5666850` matched the isolated Unity copy by Git blob hash. No Android build or device performance check.

**2026-12-27, pre-battle controls** — Isolated Unity 6000.6.0f1 D3D11 in `%LOCALAPPDATA%/AAOH-Flight-24272`, `dial4.xml` PlayMode 4/4. PreviewSelectorTests checked raycasts at four button centers, five opponent guilds, ten terrains, retained paths and player build, wraparound, restored sprite material, cue availability and immediate start after rapid taps. Existing battle move list and cooldown test passed. Temporary film harness rendered 360 frames with fixed timing. The local preview mixes the two cues separately. Temporary camera harness captured 1080x675, 1280x576 and 540x1100. Original mono PCM cues at 48 kHz measured -2.89 dBFS peak. All 14 changed asset and script files in `8c02c0e` matched the tested copy by Git blob hash. Hardware audio, AR and phone frame time remain unverified.

**2026-12-25, Pixel 9a deployment** — Clean clone of `5a7894d` in `%LOCALAPPDATA%/AAOH-Apk-5a7894d`. Unity 6000.6.0f1, NetAndroidBuildHelper.BuildAndroidApkBatch with the isolated helper adjusted to include MainMenu then Battle as enabled in EditorBuildSettings. ARM64 IL2CPP, API 29–36 (min/target), version 1.0 (1). Unity reported success with 990 warnings and 0 errors. apksigner verified the APK. ADB install -r succeeded and the installed base APK matched local SHA-256 `c7979f02d2b7cd8058d7f8d3ea6f3ee66c81d43af89283ec33864e5534589127`. Activity launch returned OK and Unity started its loop, then paused while the phone was locked and dozing. No visual or gameplay verification. Git blob hashes for the helper in `5299787` and the build copy matched. No additional build or test suite run for publication.

**2026-12-25, publication** — Local and remote main matched before committing. Prior test results below apply to the tested changes. No new tests or APK for publication.

**2026-12-25, Solstice Court at 8afb126** — Unity 6000.6.0f1, Windows D3D11, isolated project at `%LOCALAPPDATA%/AAOH-Flight-24272`. Captured original menu with temporary PlayMode fixture `courtBefore.xml` (1/1), checked FBX import and rendered the new prefab twice using an editor-only harness outside the working tree. Unity counted 57,687 triangles and 71 material slots across 19 mesh renderers. The first integrated `solsticePlay.xml` (3/3) and `solsticeEdit.xml` (2/2) revealed a visual issue in the capture despite passing checks. Removed redundant camera movement and corrected the saved controller tilt, then added a viewport clearance assertion. Final `solsticeFinal.xml` (3/3, 0 skipped) covers singleplayer and multiplayer menu transitions plus a temporary live render harness. `solsticeVerify.xml` (2/2, 0 skipped) covers scene configuration and court modules, shader, mesh budget, mobile overrides and texture settings. Inspected 1920×1080 desktop, 1080×2340 phone and 1024×1024 square render targets, plus 165 frames at 1280×720 and 30 fps. These are simulated aspects. No hardware profiling or APK build. Rebuilt graft and checked whitespace. Verified Blender library contents (one scene, 19 meshes, 10 packed images, two actions). All changes remain local.

**2026-12-25, elemental reactions and mix at 8afb126** — Isolated Unity 6000.6.0f1 D3D11 on Windows, under `%LOCALAPPDATA%/AAOH-Flight-24272`. Focused PlayMode iterations `storm.xml` 9/9, `guildmix.xml` 11/11, `realtime.xml` 12/12. The first focused EditMode run `stormedit.xml` passed 31/32. After adjusting WAV headroom and loop endpoints, `mixfinal.xml` passed 12/12 PlayMode with zero skips including two temporary rendering checks, real-time Royal Inferno contact, live shader restoration and clock advancement, two menu transitions, abort/mute, duel flow, and all spells in both directions. `mixedit.xml` passed 31/32 EditMode with zero skips. The sole failure in both EditMode runs was `PlayerPreferences_Defaults_AndTempOpponentWizardIsMagma` — “Default TempOpponentWizard.png placeholder must be the Magma Wizard sprite, not the old blue wizard.” Expected 632018 bytes and got 49227 bytes. Both PNGs are unchanged from HEAD. The original audio inventory test passed on this machine. All 49 edited/new files under Assets matched the isolated test copy by hash, excluding the pre-existing empty builder and its meta. Verified 14 edited WAVs at 44.1 kHz with source peaks of −3 dBFS for effects and −9 dBFS for ambience. Rebuilt graft and checked Git whitespace. No full-suite, APK, phone playback, or live AR verification.

**2026-12-25, impact refinement on 8afb126** — Windows Unity 6000.6.0f1 D3D11, isolated local project. Initial contact test failed with "Expected: 1 But was: 0" after fixed capture timing and unscaled timing diverged. Switched the linked reaction and flight to the same scaled delta. Follow-up 8/8 passed, then final PlayMode refined.xml 9 passed, zero failed/skipped. Includes seven repository tests and two temporary offscreen render checks (12 attacks in motion, 30 effects on a sheet). EditMode reaction.xml 22 passed, zero failed/skipped. Includes simulated 30/60/120 Hz contact timing, reduced flashing, player feedback, old standalone pixel timing and arena fallback tests. All 15 tested source/scene/shader files matched the workspace. No device performance test or build.
**2026-12-25 on 8afb126 with local changes** — Unity 6000.6.0f1, Windows Editor D3D11, isolated PlayMode run `polish.xml`, 7 passed, 0 failed, 0 skipped. Filter covered SpellFlightTests, BuiltBattleScene_HitFxPipeline, AAOHBattleMoveAudioPlayModeTests, FullPlayableGameLoop and BuiltBattleScene_LoadsHealth. Six repository tests plus a temporary render harness. Rendered all 30 at 0.25s and inspected the sheet. Initial missing CanvasRenderer fixed. First capture was blank and a subsequent diagnostic reported "DrawBuffers() got a range of indices but no index buffer". The successful harness used the actual Graphic vertex builder and shader directly. These are isolated effect renders. No physical phone, AR, GPU frame budget, full suite or APK verification.
**2026-12-24 at 8afb126** — GitHub main matched local HEAD. Unity MCP returned console logs (zero entries for Error, Account API timeout warning in general logs). Blender 5.3.1 returned default scene objects and protocol 23 via MCP. Local aaoh-editors skill validation passed. Checked both build scenes, Core assembly reference, 30 spell assets and 10 terrain bindings. No tests or APK build run. Local Dec 10 XML reports (66/66 EditMode, 23/24 PlayMode) predate the subsequent ledger results below.

### Historical runs
| Check | Command / Target | Latest Result (Post-Final Edit) | Notes / Details |
| :--- | :--- | :--- | :--- |
| **PlayMode (Unfiltered)** | `Unity.exe -batchmode ... -runTests -testPlatform PlayMode` | **26 / 26 Passed** (`0` failed, `0` skipped) | Verified `2026-12-13` after final dark-fantasy UI redesign (`AAOH.Tests.PlayMode` + `AAOH.Tests.Net.PlayMode`, `Logs/FinalRedesignPlayModeResults.xml`) |
| **EditMode (Unfiltered)** | `Unity.exe -batchmode -nographics ... -runTests -testPlatform EditMode` | **66 / 68 Passed** (`2` failed, `0` skipped; warm pass) | Verified `2026-12-13` (`Logs/FinalRedesignEditModeResults2.xml`). All UI/Combat/Data/AR/Net tests passed (`66/68`). Pre-existing unrelated failures: `AAOHBattleMoveAudioTests.BattleFxProcessedWavs_AreCleanNoClipAndOriginalsAreUntouched` (missing `C:\Users\LENOVO\OneDrive\Desktop\sound effects`) and `AAOHMainMenuTests.PlayerPreferences_Defaults_AndTempOpponentWizardIsMagma` (`TempOpponentWizard.png` byte size mismatch vs replaced Magma sprite). Cold first pass after `DataAssets/` revert reported `65 / 68` with `AudioVfxAndTerrainBuilders_PopulateMixerClipsElementalPrefabsAndTerrainProps`, passing on run 2. |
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
- **`2026-12-13` (`[UNCOMMITTED]` on `main` over `a3e19b0`):** Completed full dark-fantasy UI redesign and autonomous Game-Icons.net SVG/PNG asset acquisition:
  - Downloaded & XML-validated all 11 Game-Icons.net SVGs via Iconify API into `Assets/_AAOH/Art/Icons/Skills/` and `Assets/_AAOH/Art/Icons/UI/`, rasterized transparent RGBA PNGs into `Assets/_AAOH/Resources/AAOH/UI/{aqua-crest,icon-signal}.png`, `Assets/_AAOH/UI/Sprites/{UI_Icon_Compass,UI_Icon_Gear,UI_Icon_CooldownClock,UI_SpellCardBorder}.png`, and composited all 7 Aqua skill cards (`Assets/_AAOH/Art/Spells/Icon_Spell_*.png`) with radial glows & elemental borders (`#38BDF8`, `#2DD4BF`, `#A855F7`, `#94A3B8`).
  - Re-skinned dark obsidian/slate/gold/cyan UI chrome (`AAOHFantasyArChromeBuilder.cs`, `AAOHFantasyUILayoutBuilder.cs`), wired elemental card borders & top-right cooldown clocks (`SpellButtonUI.cs`), updated HUD/setup crests & uppercase cyan Aqua labels (`AAOHSetupFantasyBridge.cs`, `AAOHBattleHudFantasyBridge.cs`), fixed `NetLobbyOverlay.cs` (`icon-signal` on `HOST ONLINE`, compact `Offline` pill), fixed `VerticalLayoutGroup` height control (`SpellTooltipPanel`, `DetailCardBody`, `ArControlsPopover`) and `BATTLE SETTINGS` compact pill spacing, rebuilt `AAOH_Battle.unity`, refreshed all 9 PlayMode screenshots (`docs/screenshots/01_*.png`..`09_*.png`), synced `README.md` badges/captions/attribution, and verified `26 / 26` PlayMode + `66 / 68` EditMode tests pass.

---

**2026-12-24** — Reviewed main after `b62c2e7` (HUD and gallery) and `8afb126` (arenas, HD textures, effects and framing). Configured local Codex Unity and Blender MCP servers and verified GitHub read access. Updated Blender add-on and installed the local AAOH skill. No game changes, commits, test runs or builds.

**2026-12-25** — Local changes on `8afb126`. AR ArenaVisualController and SpellFlightGraphic now draw 26 incoming/outgoing attacks and four self-cast effects on a shared overlay. Gambit uses rotating gilt playing cards. UI BattleTurnSequenceDirector waits for contact before HitFX and keeps HP drain at blink. Presentation VFXPoolManager defers real-time direct impacts and avoids duplicate cast visuals. Added SpellFlightTests and strengthened AAOHPlayModePlayabilityTests. Targeted PlayMode 7/7 including render harness. No commit or push.

**2026-12-25, impact refinement** — Local work at `8afb126`. Set ArenaVisualController and AAOH_Battle travel to 0.74 s. SpellFlightGraphic and SpellFlightImpact share the flight mesh and shader. Elemental effects continue through contact with shield and reduced-flashing variants. BattleHitFxSequencer and UI keep the three callback stages for linked hits with continuous recoil/tint instead of replaying the pixel animation. Updated PlayerImpactFeedbackUI and HitFxSprite shader. Added timing and contact checks. Focused EditMode 22/22 and PlayMode 9/9. No commit or push.

**2026-12-25, elemental reactions and mix** — Local work on `8afb126`. Added stable forked electrical leaders, an overhead discharge, Blizzard sleet and a curling water splash to SpellFlightGraphic/Impact. HitResponse uses HP lost, crit result, attack tier, defending affinity and caster terrain. The original damage calculation is unchanged. Absent a block or reduced flashing, heavy hits give a 105 ms opponent negative and up to 290 ms of damped movement. Incoming hits use an inverted edge tint and arena recoil. Real-time reactions leave simulation and commands live. Reworked GameObject audio ownership, menu fade, all terrain beds, cast/landing timing, combat ducking and Gambit/Holy audio. See `AUDIO_MAPPING.md` for asset provenance and routing. Final focused PlayMode 12/12, EditMode 31/32 (existing wizard PNG mismatch).

**2026-12-25, Solstice Court** — Uncommitted on `8afb126`. Built a separate scene through Blender MCP 5.3.1. Packed 10 textures, two preview rotation actions and 19 mesh modules. Imported the 57,687-triangle FBX into the main menu, kept the live wizard and controls and replaced the duplicate UI label with a beveled Cinzel title. Added wind in the standards, fire, airborne motes, swallows, moving light on the letters, sky drift and a rotating two-ring instrument. Poly Haven 4K sandstone and monastery floor maps use 2K mobile overrides. Main menu rebuilds select the new asset. Focused menu tests passed 3/3 PlayMode and 2/2 EditMode. No push, build or commit.

**2026-12-25** — Committed the full pending menu, battle, audio, source and test changes as `d7ef875` on main for the authorized GitHub push.

**2026-12-25** — Verified GitHub main at `5e79c57` including `d7ef875`. Included Unity’s subsequent font atlas reset, verified identical to `8afb126`.

**2026-12-25** — Built both scenes from `5a7894d`, updated AAOH in place on Pixel 9a and verified installed bytes. Committed the same two-scene list in NetAndroidBuildHelper at `5299787`.

**2026-12-27** — Committed selectors in `8c02c0e` on top of `38d899b`. AAOHSetupFantasyBridge and PreBattleSetupUI now separate opponent choice from arena selection. PreviewDialGraphic draws the keys and shutter, DuelistShift handles the scanline effect. Targeted PlayMode 4/4. No new APK.

**2026-12-27** - Committed `5666850` on `ae5b76d`. ArenaShiftEffect adds a temporary URP pass for scene distortion with the existing arena cue. Removed the shutter and thumbnail animation. Two gameplay PlayMode tests passed. Opponent shader and audio files unchanged. (Followed by `74ceb1c` ledger update.)

**2026-12-27, Local UI / Lobby / HUD Readability & Framing Polish (Committed in 17 chronological commits over `74ceb1c`)** — Merged cleanly over `5666850`..`74ceb1c`, excluded generated `.vsconfig` in `.gitignore`, and pushed in 17 chronological commits:
- **Setup Crest, Affinities & AR Popover:** Switched `ResolveHudGuildCrest` to `guild.Icon`, upgraded top HUD plaques and `ArControlsPopover` to `BtnRoyalSlate` + gold headers, rebuilt `AffinityRow` into dark-obsidian high-contrast pills (`WTR`, `ICE`, `+20%`/`-15%`), and made `SetupSettingsModal` and `ArControlsPopover` mutually exclusive (`AAOHSetupFantasyBridge.cs`).
- **Multiplayer Theme & Mobile Alignment:** Added `AAOHThemeChromeSO` (`Resources/AAOH/UI/AAOHThemeChrome.asset`) and re-themed `NetLobbyOverlay.cs` (`NetLobbyCard`, `NetRematchCard`, `NetNoticePanel`), expanded `PicksSummaryCard` (`preferredHeight = 64`), and adjusted landscape `LobbyCrest` top clearance (`safeH - 60`) alongside mobile safe-area/portrait scroll support.
- **Battle Settings, Leave Modal & Vitals Framing:** Fixed `BattleModalScroll` overflow, dark `TB` tint (`BattleHUDController.cs`), and `RematchQuickButton` height; separated `LeaveConfirmPanel` into its own themed modal (`AAOHBattleHudFantasyBridge.cs`, `AAOHFantasyResponsiveLayout.cs`); deepened HP/EN bar fills, added `Assets/_AAOH/UI/AAOH_TMP_HudOutline.mat` for dark-outlined bar figures, and inset `OpponentVitalsCard` (`314x128`) and `PlayerVitalsCard` headers/sliders inside their gold frames (`AAOHFantasyUILayoutBuilder.cs`); rebuilt `AAOH_Battle.unity` and added modal/scroll assertions in `AAOHFantasyUITests.cs`. Verified post-pull over `74ceb1c`: warm EditMode 18/18 (`AAOHFantasyUITests`, `AAOHPhase3UITests`, `AAOHPhase5CanonicalAndPresentationTests`) and PlayMode 25/25 (`AAOH.Tests.Net.PlayMode`, `AAOHPlayModePlayabilityTests`, `PreviewSelectorTests`).

## 5. Agent Caveats & Environment Gotchas

1. **Test-Runner Side-Effect Dirt:** Running Unity EditMode/PlayMode tests resaves asset headers, line endings, or defines across `Assets/XR/`, `Assets/_AAOH/Art/`, `Assets/_AAOH/Audio/`, `Assets/_AAOH/DataAssets/`, `Assets/_AAOH/Prefabs/`, `Assets/_AAOH/Settings/`, `Assets/_AAOH/UI/`, and `ProjectSettings/`. Always inspect `git status` / `git diff` after Unity batchmode runs and revert unintended test-runner noise before staging commits.
2. **Batchmode Locking & Hanging:** Ensure no interactive Unity Editor holds `Temp\UnityLockfile` before running batchmode tests or APK builds, and use `$p | Wait-Process` in PowerShell rather than `Start-Process -Wait`.
3. **Machine-dependent inventory check** — `AAOHBattleMoveAudioTests.BattleFxProcessedWavs_AreCleanNoClipAndOriginalsAreUntouched` passed locally with the original sound folder present. Other machines without the original MP3 folder may still fail this historical assertion. The unrelated main-menu placeholder comparison fails on current assets.
4. **Cold Cache on `VFX_Element_Fire` Test:** Immediately after reverting test-modified `DataAssets/`/`Prefabs/`, a first EditMode pass can fail `AudioVfxAndTerrainBuilders_PopulateMixerClipsElementalPrefabsAndTerrainProps` on `VFX_Element_Fire` object-reference identity; a second EditMode run passes cleanly.
5. **Hard Architecture Rules:**
   - Never add `UnityEngine.UI`, `TMPro`, `UnityEngine.XR.*`, or Netcode references to `AAOH.Core`.
   - Never mutate `.asset` ScriptableObjects at runtime.
   - Offline AI matches (`BattleSessionController.MatchAuthority == null`, both `TurnBased` and `RealTime`) must remain untouched by multiplayer additions.
6. **Stale Artifacts / Files to Ignore Carefully:**
   - `AAOH.Network.csproj` & `AAOH.Network.Editor.csproj` at root (`2026-12-08`) are ignored leftover VS/solution files from an earlier branch naming; the active runtime assembly is `AAOH.Net` (`Assets/_AAOH/Scripts/Net/AAOH.Net.asmdef`).
   - `AGENT_HANDOFF.md` (`2026-12-03`) is a historical snapshot superseded by `PROJECT_PROGRESS.md`.
   - Graft is installed on this workstation. Run `graft map` and use the graph before opening source.
---

## 6. Immediate Next & Open Work

1. **Establish a current baseline**
   - Check pre-battle selector tap feel, mix, URP glitch frame time and arena load timing on the next Android build.
   - Profile Solstice Court cold launch, texture residency, and GPU frame time on phones. Check notches, UI safe areas, and the widest PC aspect ratios on hardware.
   - Review the intended default wizard artwork before changing the existing placeholder or its test. Check hit weight, lightning contrast and SFX headroom on mobile speakers.
   - Verify the menu on the unlocked Pixel, run both full suites and profile simultaneous spell impacts and HD arenas on mobile hardware.
   - Compare the 3D wizard branch with main before implementing models. Preserve the untracked builder and metadata until their purpose is confirmed.
2. **Hardware & Cloud Validation (Manual / Device):**
   - Real-device Android/iOS two-player test over UGS Relay (verifying room join code, host-referee turn sync, opponent guild wizard sprite swap, AR placement, and leave/rematch).
3. **Future Feature Backlog (Not Started):**
   - Optional live AR person segmentation (`com.unity.ai.inference` `2.6.1` -> `RealTimePersonDetectionBridge`).
   - Sync `README.md` badges/branch notes once `main` APK + commit settle.
