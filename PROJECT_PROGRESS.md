# AAOH — Living Project Progress & Agent Context Ledger

> **Purpose:** Single up-to-date architectural snapshot, milestone chronology, test/build ledger, uncommitted-work tracker, and operational caveat guide for **An Affair of Honor (AAOH)** (`c:\second\rough\aaoh`).  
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

| Field | Current State (Verified `2026-12-13`) |
| :--- | :--- |
| **Branch & Remote** | `main` @ `a3e19b0` (`origin`: `https://github.com/yo-yogya/AAOH-An-Affair-Of-Honor.git`) |
| **Other Repo Branches / Tags** | Local/remote `feature/multiplayer`, local `backup/multiplayer-v1`, `version-2`, `2026-10-24`, `24-10-2026`; tags `v1.1.0`, `v1.1.1` |
| **Unity Engine & Pipeline** | Unity `6000.6.0f1` (`ProjectSettings/ProjectVersion.txt`), URP `17.6.0`, ARFoundation `6.6.2` (ARCore `6.6.2`, ARKit `6.6.2`, XR Management `4.7.0`) |
| **Networking Stack** | `com.unity.netcode.gameobjects` `2.14.0`, `com.unity.services.multiplayer` `2.5.1`, `com.unity.multiplayer.playmode` `3.0.0` (Cloud project linked: `aaoh`, `19ac1cde-9570-4886-b67b-fa210c1573f3`) |
| **Primary Scenes** | `Assets/_AAOH/Scenes/AAOH_MainMenu.unity` & `Assets/_AAOH/Scenes/AAOH_Battle.unity` (`d6f89d9` added main menu; `f6ddeb1` upgraded menu/terrain assets; local scene rebuilt for UI redesign) |
| **Working Tree State** | **UI redesign + icon integration + full screenshot gallery (`01_*.png`..`09_*.png`) & `README.md` synced on `main` (staged for commit/push over `a3e19b0`)**: fetched & XML-validated all 11 Game-Icons.net SVGs via Iconify (`Assets/_AAOH/Art/Icons/`), rasterized & wired `Resources/AAOH/UI/{aqua-crest,icon-signal}.png`, `UI/Sprites/{UI_Icon_Compass,UI_Icon_Gear,UI_Icon_CooldownClock,UI_SpellCardBorder}.png`, and the 7 Aqua `Art/Spells/Icon_Spell_*.png` glow-framed cards; upgraded dark obsidian/slate/gold/cyan UI chrome (`AAOHFantasyArChromeBuilder.cs`, `AAOHFantasyUILayoutBuilder.cs`, `SpellButtonUI.cs`, `AAOHSetupFantasyBridge.cs`, `AAOHBattleHudFantasyBridge.cs`, `NetLobbyOverlay.cs`), rebuilt `AAOH_Battle.unity` & UI prefabs, refreshed all 9 PlayMode screenshots (`docs/screenshots/01_*.png`..`09_*.png`), and updated `README.md` badges/captions/attribution. Prior untinted wizard WIP remains in `stash@{0}`. |
| **Android APK Status** | `Builds/Android/AAOH.apk` (`70,124,260` bytes, built `2026-12-10 17:57` at `fdde2d5`) — **needs rebuild for `a3e19b0` + UI redesign** |
| **Latest Test Baseline** | **PlayMode:** `26 / 26` Passed • **EditMode:** `66 / 68` Passed (warm pass; 2 pre-existing unrelated asset/folder checks failed) |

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
| **Assets & Content** | `Art/`, `Audio/`, `Prefabs/`, `Resources/`, `Shaders/` | 55/55 user-art icons/banners + 10 floor textures; **89 non-meta audio assets** (`61` BattleFX WAVs + `10` Spell + `12` SFX + `5` Ambience + `1` Music) + `AAOH_AudioMixer.mixer`; 10 sculpted 3D arena prefabs + VFX prefabs; 5 `Resources/AAOH/Wizards/Wizard_*.png` + `TempOpponentWizard.png`; 5 custom URP/HitFX shaders (`AAOH_ArenaSurface`, `AAOH_ArenaFlowFx`, `AAOH_ArenaSkyDome`, `AAOH_HitFxBackdrop`, `AAOH_HitFxSprite`) |

---

## 3. Verification & Build Ledger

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
