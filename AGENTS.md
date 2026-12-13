# An Affair of Honor (AAOH) — Project Context & Asset Manifest

> **For AI Agents & Contributors:** This document captures the complete architecture, Master Specification rules, scene/editor workflows, verification commands, mobile build checklist, and full generated/free-library art asset attribution registry for **An Affair of Honor (AAOH)**.
>
> **Living Progress & Status Ledger:** Always read [**`PROJECT_PROGRESS.md`**](PROJECT_PROGRESS.md) at the start of any task for current project progress, uncommitted changes, latest verified test/APK results, and environment caveats—and **keep `PROJECT_PROGRESS.md` updated** (Snapshot, Verification/Build Ledger, and Chronological Milestone Log) whenever you complete changes, commits, tests, or builds.

---

## 1. Project Identity & Engine Configuration

* **Title:** An Affair of Honor (AAOH) — Mobile-First AR & Tabletop Elemental Spell-Dueling Game
* **Unity Version:** `6000.6.0f1` (`ProjectSettings/ProjectVersion.txt`)
* **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`)
* **AR / XR Stack:**
  * `com.unity.xr.arfoundation` `6.6.2`
  * `com.unity.xr.arcore` `6.6.2` (Android ARCore)
  * `com.unity.xr.arkit` `6.6.2` (iOS ARKit)
  * `com.unity.xr.management` `4.7.0` + XR Simulation (`SimulationLoader` in Unity Editor)
* **Input & UI:** `com.unity.inputsystem` `1.20.0`, `com.unity.ugui` `2.6.0` (with TextMeshPro), `com.unity.test-framework` `1.8.0`
* **Primary Playable Scene:** `Assets/_AAOH/Scenes/AAOH_Battle.unity`
* **Performance Target:** 60 FPS on mobile Android (ARM64) and iOS (ARM64)

---

## 2. Hard Architecture & Module Isolation Rules

AAOH enforces strict assembly boundaries via `.asmdef` files under `Assets/_AAOH/Scripts/`:

```text
AAOH.Data  <──  AAOH.Core  <──┬──  AAOH.AR (ARFoundation + InputSystem + UGUI)
   ▲                          ├──  AAOH.Presentation (Audio + VFX Pooling + Perf)
   └──────────────────────────┴──  AAOH.UI (UGUI HUD, Setup UI, Tooltips, Pool)
```

1. **`AAOH.Core` (`Assets/_AAOH/Scripts/Core/AAOH.Core.asmdef`)** references **ONLY `AAOH.Data`**. It contains **zero** `UnityEngine.UI`, `TMPro`, or `UnityEngine.XR.*` dependencies. All combat rules, AI, state wrappers, and events are pure C#.
2. **Never mutate `ScriptableObject` `.asset` files at runtime.** `BattleState`, `CombatantState`, and `ActiveStatusInstance` wrap immutable SO definitions cleanly per match.
3. **Strict Event-Driven Presentation:** `AAOH.UI`, `AAOH.AR`, and `AAOH.Presentation` never reach into internal simulation mutation paths; they subscribe to `CombatManager` C# events (`OnBattleStarted`, `OnTurnChanged`, `OnSpellCast`, `OnDamageDealt`, `OnHealApplied`, `OnStatusApplied`, `OnStatusTicked`, `OnStatusExpired`, `OnActionSkipped`, `OnVitalsChanged`, `OnBattleEnded`) and call explicit player input APIs (`TryExecuteAction`, etc.).
4. **Canonical ScriptableObject Asset Naming Alignment:** Both `AAOHPhase1MasterPopulator` and `AAOHCanonicalRosterImporter` share the exact same `.asset` naming convention:
   * Status Effects: `Assets/_AAOH/DataAssets/StatusEffects/Status_<STATUS_ID>.asset` (e.g., `Status_FIRE_CLOAK.asset`)
   * Spells: `Assets/_AAOH/DataAssets/Spells/Spell_<SPELL_ID>.asset` (e.g., `Spell_AURORA_BEAM.asset`)
   * Guilds: `Assets/_AAOH/DataAssets/Guilds/Guild_<PascalSlug>.asset` (e.g., `Guild_HolyTrinity.asset`)
   * Combat Paths: `Assets/_AAOH/DataAssets/Paths/Path_<PascalSlug>.asset` (e.g., `Path_Aggressive.asset`)
   * Terrains: `Assets/_AAOH/DataAssets/Terrains/Terrain_<PascalSlug>.asset` (e.g., `Terrain_VolcanicRuins.asset`)

---

## 3. Repository Directory & Script Inventory

### Runtime Assemblies (`Assets/_AAOH/Scripts/`)
* **Data Layer (`AAOH.Data` — `Scripts/Data/`):**
  * `DataEnums.cs` — `GuildType`, `CombatElement`, `CombatPathType`, `SpellCategory`, `SpellTier`, `DamageClass`, `StatusEffectCategory`, `StatusTickTiming`, `StatusStackRule`, `StatusRemovalCondition`, `StatusTargetType`, `TerrainType`
  * `CombatConfigSO.cs` — Base stats, formula multipliers, turn timers, elemental matchup matrix
  * `CombatPathSO.cs`, `CombatPathConfigSO.cs` — Path modifiers & default selection config
  * `GuildSO.cs` — Guild passives, elemental affinities, starting spell loadouts, fallback spell
  * `SpellSO.cs`, `SpellDatabaseSO.cs` — 30-spell schema, primary/secondary statuses, art/VFX/audio hooks
  * `StatusEffectSO.cs` — Buff/debuff tick behavior, shield/dodge/cleanse rules, badge color/icon
  * `TerrainSO.cs` — Boosted/weakened guilds, arena passives, thumbnail, ground material, prefab/audio hooks
* **Pure C# Combat Engine (`AAOH.Core` — `Scripts/Core/`):**
  * `CombatManager.cs`, `BattleState.cs`, `CombatantState.cs`, `ActiveStatusInstance.cs`
  * `DamageCalculator.cs` — Exact Master Spec damage, shield absorption, crit, accuracy/evasion, healing math
  * `CombatEvents.cs` — `CombatPacingMode` (`TurnBased` / `RealTime`), event structs, `StatusRemovalReason`
  * `CombatRandom.cs`, `AICombatController.cs`, `BattleConsoleTester.cs`
* **AR, Tabletop & Targeting (`AAOH.AR` — `Scripts/AR/` & `Scripts/AR/Targeting/`):**
  * `ARArenaManager.cs` — ARCore/ARKit plane tap-to-place, 1-finger drag, 2-finger pinch/twist scale & yaw (`ArenaGestureEvaluator`), lock/unlock/reset, plus Non-AR Tabletop & Editor mouse controls
  * `ArenaModeController.cs`, `ArenaPlayMode.cs` — Automatic selection between `ARFoundation` on supported hardware and `NonARTabletop` in Editor/fallback devices
  * `ArenaVisualController.cs` — Spawns `TerrainSO.ArenaVisualPrefab` or applies `TerrainSO.GroundMaterial` + `MaterialPropertyBlock` tint on fallback arena disc, applies `CombatPathSO` depth offsets, pools projectile VFX
  * `Targeting/`: `OpponentHitbox.cs`, `IOpponentTrackingSource.cs`, `OpponentTrackingFrame.cs`, `OpponentTrackingSourceBehaviour.cs`, `SpriteOpponentStandInSource.cs`, `RealTimePersonDetectionBridge.cs`
* **Presentation (`AAOH.Presentation` — `Scripts/Presentation/`):**
  * `AudioManager.cs` — 8-channel pooled `AudioSource` SFX ring + music/terrain ambience (`OnBattleStarted`, `OnSpellCast`, `OnDamageDealt` incl. full shield blocks, `OnHealApplied`, `OnStatusApplied`, `OnStatusTicked`, `OnStatusExpired`, `OnBattleEnded`)
  * `VFXPoolManager.cs` — Zero-GC object-pooled projectile & impact VFX with cached `Renderer[]` + shared `MaterialPropertyBlock` accent tinting
  * `MobilePerformanceConfig.cs` — Enforces `Application.targetFrameRate = 60`, `QualitySettings.vSyncCount = 0`, `SleepTimeout.NeverSleep`, background audio pause
* **Mobile-First UI (`AAOH.UI` — `Scripts/UI/`):**
  * `BattleSessionController.cs` — Match orchestrator bridging `CombatManager`, UI HUD, Audio, VFX, and Arena
  * `PreBattleSetupUI.cs` — Player/AI Guild & Combat Path selection, Terrain selector (with 1024x512 banner preview), Turn-Based / Real-Time pacing toggle, setup tooltips
  * `BattleHUDController.cs` — Dual HP/EN bars, Shield (`SHD`) readout, turn banner/pacing readout, pause/rematch/setup controls
  * `SpellBarController.cs`, `SpellButtonUI.cs` — 120x120+ px thumb-zone spell slots with radial cooldown sweeps, effective EN cost, hold-to-inspect tooltip trigger
  * `SpellTooltipPanel.cs` — Rich spell/guild/path/terrain inspection card
  * `StatusBadgeBarUI.cs`, `StatusBadgeItemUI.cs` — Live status icon badges with duration/stack counters
  * `FloatingCombatTextPool.cs`, `FloatingCombatTextItem.cs` — Pooled damage, crit, shield absorb, heal, miss, status popups
  * `BattleResultModalUI.cs`, `ArenaHudBridge.cs` (AR Place/Lock/Reset controls), `SafeAreaFitter.cs`, `MobileCanvasScalerAdapter.cs`

### Editor Tooling & Unity Menu Reference
* `AAOH.Data.Editor` (`Scripts/Data/Editor/`):
  * `AAOH/Phase 1/1. Populate All Data Assets & Placeholders` (`AAOHPhase1MasterPopulator.PopulateAllMasterData`)
  * `AAOH/Phase 1/2. Auto-Bind User Art Assets & Placeholders` (`AAOHArtAutoBinder.BindAllArtAssets`)
  * `AAOH/Phase 1/3. Validate Phase 1 Data & Art` (`AAOHPhase1MasterPopulator.ValidatePhase1Assets`)
  * `AAOH/Phase 1/Ensure Art Intake Folders` (`AAOHArtAutoBinder.EnsureArtFolderStructure`)
  * `AAOH/Data/Export Master Assets -> Canonical Roster JSON` (`AAOHCanonicalRosterImporter.ExportCanonicalRosterJson`)
  * `AAOH/Data/Import Full Canonical Roster (JSON -> Assets)` (`AAOHCanonicalRosterImporter.ImportCanonicalRosterAssets`)
  * `AAOH/Data/Validate Full Canonical Roster` (`AAOHCanonicalRosterImporter.ValidateFullCanonicalRoster`)
  * `AAOH/Data/Generate Starter Data Assets` & `Validate Starter Data Assets` (`AAOHStarterAssetGenerator` — legacy 12-spell starter check restored cleanly in tests)
* `AAOH.AR.Editor` (`Scripts/AR/Editor/`):
  * `AAOH/AR/Configure URP & XR Simulation` (`AAOHXRAndURPConfigurator.ConfigureAllArAndUrpSettings`)
  * `AAOH/Targeting/Create Opponent Hitbox (Sprite Stand-In)` & `Save Opponent Hitbox Prefab` (`OpponentHitboxCreator`)
  * `TempOpponentSpritePostprocessor` — Bottom-center pivot & `1.75m` human scale import for `TempOpponentWizard.png`
* `AAOH.UI.Editor` (`Scripts/UI/Editor/`):
  * `AAOH/UI/Build Playable Battle UI & Scene` (`AAOHBattleSceneBuilder`) — Rebuilds `Assets/_AAOH/Scenes/AAOH_Battle.unity` including URP/XR rigs (`AR Session`, `XR Origin (Mobile AR)`, `Main Camera` + `ARCameraManager` + `ARCameraBackground` + `TrackedPoseDriver`), SafeArea Canvas HUD, Setup UI, Audio/VFX pools, and Reset/Lock Arena controls
* `AAOH.Presentation.Editor` (`Scripts/Presentation/Editor/`):
  * `AAOH/Phase 5/Apply & Verify Mobile Build Checklist` (`AAOHMobileBuildChecklistValidator.ApplyAndVerifyFromMenu`)

---

## 4. Complete Game System & Master Specification

### 4.1 Base Duelist Stats & Combat Formulas
* **Base Stats (`CombatConfig.asset`):** `MaxHP = 1000`, `MaxEN = 100`, `EnergyRegen = +25 EN/turn` (or `+12 EN/sec` in `RealTime` mode), `ATK = 100`, `DEF = 50`, `SPD = 100`, `CritChance = 10%` (`1.5x` damage), `Accuracy = 100%`, `StatusTickInterval = 1.5s` (Real-Time).
* **Damage:** `BasePower * (ATK / 100) * (100 / (100 + TargetDEF)) * GuildMult * TerrainMult * CritMult * StatusMult`
  * `GuildMult`: `1.15` when spell matches caster's Guild, else `1.0`
  * `TerrainMult`: `1.20` if boosted by Terrain, `0.85` if weakened, else `1.0`
  * `CritMult`: `1.5` on crit, else `1.0`
* **Healing:** `BaseHeal * PathHealMult * GuildHealMult`

### 4.2 Combat Paths (3)
| Path ID | Stat Modifiers |
| :--- | :--- |
| `AGGRESSIVE` | `+20% ATK`, `+10% Crit Chance`, `-15% DEF`, `-10% Max HP` |
| `BALANCED` | `+5% Max HP`, `+5% ATK`, `+5% DEF`, `+5 EN` regen per turn |
| `DEFENSIVE` | `+20% Max HP`, `+25% DEF`, `-10% ATK`, `+15%` Healing & Shield effectiveness |

### 4.3 Guilds (5)
| Guild ID | Passive Trait | Starting Spells | Fallback |
| :--- | :--- | :--- | :--- |
| `AQUA` | `+15%` Water/Ice spell damage; heals `+3% Max HP` on Water/Ice cast | `AQUA_IMPACT`, `AURORA_BEAM`, `BLIZZARD`, `FROZEN_HEAT`, `FROZEN_WOOD`, `QUICK_FREEZE`, `STEAM`, `SURF` | `STRUGGLE` |
| `GAMBIT` | `+15% Crit Chance`, `+10% Evasion`; utility/debuff spells cost `-5 EN` | `BLIND`, `BLUFF`, `SUFFOCATING_GAS`, `STRUGGLE` | `STRUGGLE` |
| `HOLY_TRINITY` | `+20%` Healing & Light spell potency; cleanses 1 debuff every 3 turns | `BAPTISE`, `DEATH_LIGHT`, `FLASHING_LIGHT`, `SOLAR_BEAM`, `SPROUT` | `STRUGGLE` |
| `MAGMA` | `+15%` Fire/Earth spell damage; Burn ticks deal `+25%` damage | `BURN_LIFE`, `FIREBALL`, `FIRE_CLOAK`, `FLAME_LEGION`, `GROUND_FALL`, `ROYAL_INFERNO`, `VOLCANIC_ASTEROID` | `STRUGGLE` |
| `PLASMA` | `+15%` Electric/Wind spell damage; `+10% SPD`, `-1` CD on Electric (min 1) | `ELECTRIC_BULLET`, `ELECTRO_SWAMP`, `GUST`, `HEAL_LIGHTNING`, `LIGHTNING`, `VOLT_WAVE` | `STRUGGLE` |

### 4.4 Status Effects (10)
| Status ID | Kind | Duration / Max Stacks | Effect |
| :--- | :--- | :---: | :--- |
| `BLIND` | Debuff | 2t / 1 | `-40%` Accuracy |
| `BLUFF` | Buff | 1t / 1 | Dodges next incoming attack (`100%`) and grants `+20 EN` |
| `BURN` | Debuff | 3t / 3 | `35` DMG/stack/turn; `-20%` healing received |
| `CHILL` | Debuff | 2t / 1 | `-30%` SPD; spell cooldowns `+1` turn |
| `FIRE_CLOAK` | Buff | 3t / 1 | `120 HP` shield; attackers take `35` Burn DMG on hit |
| `FREEZE` | Debuff | 1t / 1 | Skips next action; next incoming hit deals `+15%` DMG and breaks Freeze |
| `PURIFY` | Buff | Instant (0t) | Removes up to 2 active debuffs |
| `ROOT` | Debuff | 2t / 1 | Disables evasion/defensive swaps; `-15%` DEF |
| `SHOCK` | Debuff | 2t / 1 | `+20%` Electric damage taken; `20%` chance to fumble (`-10 EN`) |
| `SUFFOCATE` | Debuff | 3t / 2 | `30` DMG/turn and `-10 EN`/turn |

### 4.5 Terrains (10 Arenas)
| Terrain ID | Boosted (+20%) | Weakened (-15%) | Arena Passive |
| :--- | :--- | :--- | :--- |
| `ANCIENT_BASIN` | `AQUA`, `MAGMA` | `PLASMA` | `+10%` DEF to all units |
| `CELESTIAL_COURT` | `HOLY_TRINITY` | `GAMBIT` | `+15%` Healing effectiveness |
| `FLOODED_TEMPLE` | `AQUA` | `MAGMA` | Electric spells gain `+10%` Shock chance |
| `FROZEN_EXPANSE` | `AQUA` | `MAGMA` | Chill/Freeze durations `+1t` (max 2t Freeze) |
| `NULL_NEXUS` | None | None | Neutral arena; `+5 EN` regen/turn |
| `SKYREACH` | `PLASMA` | `MAGMA` | `+15%` SPD to all units |
| `TEMPEST_SANCTUM` | `PLASMA` | `AQUA` | `+10%` Crit Chance for both duelists |
| `UMBRAL_HOLLOW` | `GAMBIT` | `HOLY_TRINITY` | Blind & Suffocate last `+1t` |
| `VERDANT_WILDS` | `HOLY_TRINITY` | `PLASMA` | Both duelists heal `25 HP/turn` |
| `VOLCANIC_RUINS` | `MAGMA` | `AQUA` | Burn deals `+15` extra DMG/tick |

### 4.6 Complete 30-Spell Roster (`SpellDatabase.asset`)
| Spell ID | Guild | EN | CD | Power / Heal / Shield | Effect |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `AQUA_IMPACT` | `AQUA` | 20 | 1 | 110 DMG | Single-target water strike |
| `AURORA_BEAM` | `AQUA` | 30 | 2 | 135 DMG | 30% chance to apply Chill (2t) |
| `BAPTISE` | `HOLY_TRINITY` | 30 | 3 | 160 HEAL | Restores 160 HP + Purify (cleanses 2 debuffs) |
| `BLIND` | `GAMBIT` | 15 | 2 | 40 DMG | Applies Blind (2t) |
| `BLIZZARD` | `AQUA` | 45 | 4 | 180 DMG | 45% chance to apply Freeze (1t) |
| `BLUFF` | `GAMBIT` | 20 | 3 | 0 | Applies Bluff (dodge next hit + 20 EN) |
| `BURN_LIFE` | `MAGMA` | 25 | 3 | 170 DMG | Costs 80 caster HP; applies Burn (3t) |
| `DEATH_LIGHT` | `HOLY_TRINITY` | 50 | 4 | 210 DMG | `+25%` DMG if target `< 35%` HP |
| `ELECTRIC_BULLET` | `PLASMA` | 15 | 0 | 85 DMG | 0 CD poke; `+10%` Crit Chance |
| `ELECTRO_SWAMP` | `PLASMA` | 35 | 3 | 120 DMG | Applies Shock (2t) + Root (2t) |
| `FIREBALL` | `MAGMA` | 25 | 1 | 125 DMG | 40% chance to apply Burn (3t) |
| `FIRE_CLOAK` | `MAGMA` | 30 | 3 | 120 SHIELD | Applies Fire Cloak (3t, 120 shield + Burn thorns) |
| `FLAME_LEGION` | `MAGMA` | 45 | 4 | 175 DMG | Multi-hit fire barrage; applies 2 stacks Burn |
| `FLASHING_LIGHT` | `HOLY_TRINITY` | 20 | 2 | 90 DMG | Applies Blind (2t); ignores 20% DEF |
| `FROZEN_HEAT` | `AQUA` | 35 | 3 | 145 DMG | Applies Chill + Burn simultaneously |
| `FROZEN_WOOD` | `AQUA` | 30 | 3 | 115 DMG | Applies Root (2t) + Chill (2t) |
| `GROUND_FALL` | `MAGMA` | 30 | 2 | 140 DMG | Ignores 30% of target DEF |
| `GUST` | `PLASMA` | 15 | 1 | 80 DMG | Strips 1 active buff from target |
| `HEAL_LIGHTNING` | `PLASMA` | 35 | 3 | 100 DMG / 100 HEAL | Strikes target + heals caster for 100 HP |
| `LIGHTNING` | `PLASMA` | 35 | 2 | 160 DMG | 35% chance to apply Shock (2t) |
| `QUICK_FREEZE` | `AQUA` | 25 | 3 | 75 DMG | Priority (`+50` SPD); 60% chance to Freeze (1t) |
| `ROYAL_INFERNO` | `MAGMA` | 55 | 5 | 240 DMG | Guaranteed Burn (3t) |
| `SOLAR_BEAM` | `HOLY_TRINITY` | 45 | 4 | 200 DMG | `+20%` DMG if target is Blinded |
| `SPROUT` | `HOLY_TRINITY` | 20 | 2 | 110 HEAL | Heals caster 110 HP + grants `+15%` DEF (2t) |
| `STEAM` | `AQUA` | 25 | 2 | 105 DMG | Applies Blind (2t) + 25% chance to Burn |
| `STRUGGLE` | `GAMBIT` | 0 | 0 | 65 DMG | Emergency fallback; deals 20 recoil DMG |
| `SUFFOCATING_GAS` | `GAMBIT` | 30 | 3 | 95 DMG | Applies Suffocate (3t) |
| `SURF` | `AQUA` | 35 | 2 | 155 DMG | Sweeping wave; cleanses Burn from caster |
| `VOLCANIC_ASTEROID` | `MAGMA` | 50 | 4 | 220 DMG | Applies Burn + reduces target DEF by 15% |
| `VOLT_WAVE` | `PLASMA` | 30 | 2 | 130 DMG | Guaranteed Shock (2t) |

---

## 5. Testing & Mobile Build Verification Workflow

### Running Unity Batchmode Tests (PowerShell on Windows)
Always pass an absolute `-logFile` and ensure no Unity Editor window holds `Temp\UnityLockfile`:
```powershell
# Run all 24 EditMode tests (unfiltered)
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "c:\second\rough\aaoh" -runTests -testPlatform EditMode -testResults "c:\second\rough\aaoh\Logs\AllEditModeResults.xml" -logFile "c:\second\rough\aaoh\Logs\AllEditModeTests.log" | Out-Null

# Run all 4 PlayMode tests (unfiltered)
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "c:\second\rough\aaoh" -runTests -testPlatform PlayMode -testResults "c:\second\rough\aaoh\Logs\AllPlayModeResults.xml" -logFile "c:\second\rough\aaoh\Logs\AllPlayModeTests.log" | Out-Null
```
* **Latest Verified Status:**
  * EditMode (`Assets/_AAOH/Tests/Editor/` — `AAOHPhase1AndHitboxTests`, `AAOHPhase1MasterSpecTests`, `AAOHPhase2CombatTests`, `AAOHPhase3UITests`, `AAOHPhase4ARTests`, `AAOHPhase5CanonicalAndPresentationTests`): **24 / 24 passed**, 0 failed, 0 skipped, 0 warnings/errors.
  * PlayMode (`Assets/_AAOH/Tests/PlayMode/` — `AAOHPlayModePlayabilityTests`): **4 / 4 passed**, 0 failed, 0 skipped.
* **Verified Mobile Build Checklist (`AAOHMobileBuildChecklistValidator` — 11/11 Checks Passed):**
  * **Android:** `ScriptingImplementation.IL2CPP`, `AndroidArchitecture.ARM64`, Min SDK API Level `26` (`>= 24` ARCore), `renderOutsideSafeArea = true`, `ARCoreLoader` enabled.
  * **iOS:** `ScriptingImplementation.IL2CPP`, `ARM64` (`1`), target OS `15.0`, `cameraUsageDescription` populated (`NSCameraUsageDescription`), `ARKitLoader` enabled.
  * **URP & XR:** `Assets/_AAOH/Settings/AAOH_URP_Pipeline.asset` (`useSRPBatcher = true`, `supportsHDR = false`, `msaaSampleCount = 2`, `shadowDistance = 20m`), `Assets/_AAOH/Settings/AAOH_URP_Renderer.asset` (`ARBackgroundRendererFeature` active), XR `SimulationLoader` active on Standalone, `Assets/_AAOH/Scenes/AAOH_Battle.unity` enabled in `EditorBuildSettings.scenes`.

---

## 6. Art Asset Inventory & Attribution Manifest

All 55 primary art slots (plus 10 top-down arena ground textures) have been populated under `Assets/_AAOH/Art/` and bound to ScriptableObjects via `AAOHArtAutoBinder` (**55/55 User Art, 0 Color-Coded Placeholders**). Whenever adding or swapping files manually, follow these exact filenames and re-run **AAOH -> Phase 1 -> 2. Auto-Bind User Art Assets & Placeholders**.

### 6.1 Guild Emblems (`Assets/_AAOH/Art/Guilds/` — `512x512` RGBA Transparent PNG)
Generated via bespoke Gemini image generation (`image-generator` subagents) on solid black backing and isolated to transparent RGBA via corner flood-fill + anti-aliased edge smoothing.

| Asset File | Guild ID | Spec | Source / Origin |
| :--- | :--- | :--- | :--- |
| `Assets/_AAOH/Art/Guilds/Icon_Guild_AQUA.png` | `AQUA` | 512x512 RGBA | Generated custom crest (`image-generator`: sapphire trident, waves, ice facets) |
| `Assets/_AAOH/Art/Guilds/Icon_Guild_GAMBIT.png` | `GAMBIT` | 512x512 RGBA | Generated custom crest (`image-generator`: obsidian-indigo dagger, mask, playing cards) |
| `Assets/_AAOH/Art/Guilds/Icon_Guild_HOLY_TRINITY.png` | `HOLY_TRINITY` | 512x512 RGBA | Generated custom crest (`image-generator`: golden-ivory shield, radiant halo chalice, emerald tri-leaf) |
| `Assets/_AAOH/Art/Guilds/Icon_Guild_MAGMA.png` | `MAGMA` | 512x512 RGBA | Generated custom crest (`image-generator`: obsidian-bronze molten core, flame crown, basalt spikes) |
| `Assets/_AAOH/Art/Guilds/Icon_Guild_PLASMA.png` | `PLASMA` | 512x512 RGBA | Generated custom crest (`image-generator`: silver-violet shield, cyan/violet lightning & cyclone arcs) |

### 6.2 Terrain Banners & Arena Floor Textures (`Assets/_AAOH/Art/Terrains/`)
* **Arena Thumbnails (`1024x512` RGBA PNG):** Generated as wide 16:9 painterly arena banners (`image-generator`), center-cropped and resized to `1024x512` (`Thumb_Terrain_<TERRAIN_ID>.png`).
* **Top-Down Arena Floor Textures (`512x512` RGB PNG):** Procedurally generated concentric rune & radial paver textures (`Tex_Terrain_<TERRAIN_ID>.png`) luminance-normalized into `[150..255]` and bound to `_BaseMap` on each `TerrainSO.GroundMaterial` (`Assets/_AAOH/Art/Placeholders/Materials/Mat_Placeholder_<TERRAIN_ID>.mat`).

| Terrain ID | Thumbnail (`1024x512`) | Ground Texture (`512x512`) | Origin |
| :--- | :--- | :--- | :--- |
| `ANCIENT_BASIN` | `Thumb_Terrain_ANCIENT_BASIN.png` | `Tex_Terrain_ANCIENT_BASIN.png` | Generated painterly arena banner + procedural circular rune floor |
| `CELESTIAL_COURT` | `Thumb_Terrain_CELESTIAL_COURT.png` | `Tex_Terrain_CELESTIAL_COURT.png` | Generated painterly arena banner + procedural circular rune floor |
| `FLOODED_TEMPLE` | `Thumb_Terrain_FLOODED_TEMPLE.png` | `Tex_Terrain_FLOODED_TEMPLE.png` | Generated painterly arena banner + procedural circular rune floor |
| `FROZEN_EXPANSE` | `Thumb_Terrain_FROZEN_EXPANSE.png` | `Tex_Terrain_FROZEN_EXPANSE.png` | Generated painterly arena banner + procedural circular rune floor |
| `NULL_NEXUS` | `Thumb_Terrain_NULL_NEXUS.png` | `Tex_Terrain_NULL_NEXUS.png` | Generated painterly arena banner + procedural circular rune floor |
| `SKYREACH` | `Thumb_Terrain_SKYREACH.png` | `Tex_Terrain_SKYREACH.png` | Generated painterly arena banner + procedural circular rune floor |
| `TEMPEST_SANCTUM` | `Thumb_Terrain_TEMPEST_SANCTUM.png` | `Tex_Terrain_TEMPEST_SANCTUM.png` | Generated painterly arena banner + procedural circular rune floor |
| `UMBRAL_HOLLOW` | `Thumb_Terrain_UMBRAL_HOLLOW.png` | `Tex_Terrain_UMBRAL_HOLLOW.png` | Generated painterly arena banner + procedural circular rune floor |
| `VERDANT_WILDS` | `Thumb_Terrain_VERDANT_WILDS.png` | `Tex_Terrain_VERDANT_WILDS.png` | Generated painterly arena banner + procedural circular rune floor |
| `VOLCANIC_RUINS` | `Thumb_Terrain_VOLCANIC_RUINS.png` | `Tex_Terrain_VOLCANIC_RUINS.png` | Generated painterly arena banner + procedural circular rune floor |

### 6.3 Spell Icons (`Assets/_AAOH/Art/Spells/` — `256x256` RGBA PNG)
* **Free Library Source:** **[Game-Icons.net](https://game-icons.net/)** (`https://github.com/game-icons/icons`), licensed under **Creative Commons Attribution 3.0 Unported (CC BY 3.0)** (`https://creativecommons.org/licenses/by/3.0/`).
* **Composite Treatment:** Each vector silhouette fetched cleanly from `game-icons.net` is composited onto a `256x256` rounded beveled RPG ability card with gradient backdrop and glowing inner rim matching the spell's `AccentColor`, drop shadow, and high-contrast glyph highlight for 120x120+ px mobile touch readability.
* **Public Release Attribution Note:** When publishing builds, include credit to **Game-Icons.net** contributors listed below (**Lorc**, **Delapouite**, **Sbed**, **Carl Olsen**) under CC BY 3.0.

| Asset File (`Icon_Spell_<ID>.png`) | Spell ID | Game-Icons.net Icon (`author/slug`) | Author & License |
| :--- | :--- | :--- | :--- |
| `Icon_Spell_AQUA_IMPACT.png` | `AQUA_IMPACT` | `lorc/water-splash` | Lorc (CC BY 3.0) |
| `Icon_Spell_AURORA_BEAM.png` | `AURORA_BEAM` | `lorc/beams-aura` | Lorc (CC BY 3.0) |
| `Icon_Spell_BAPTISE.png` | `BAPTISE` | `delapouite/holy-water` | Delapouite (CC BY 3.0) |
| `Icon_Spell_BLIND.png` | `BLIND` | `delapouite/blindfold` | Delapouite (CC BY 3.0) |
| `Icon_Spell_BLIZZARD.png` | `BLIZZARD` | `lorc/person-in-blizzard` | Lorc (CC BY 3.0) |
| `Icon_Spell_BLUFF.png` | `BLUFF` | `lorc/drama-masks` | Lorc (CC BY 3.0) |
| `Icon_Spell_BURN_LIFE.png` | `BURN_LIFE` | `lorc/heartburn` | Lorc (CC BY 3.0) |
| `Icon_Spell_DEATH_LIGHT.png` | `DEATH_LIGHT` | `lorc/grim-reaper` | Lorc (CC BY 3.0) |
| `Icon_Spell_ELECTRIC_BULLET.png` | `ELECTRIC_BULLET` | `lorc/sonic-lightning` | Lorc (CC BY 3.0) |
| `Icon_Spell_ELECTRO_SWAMP.png` | `ELECTRO_SWAMP` | `delapouite/swamp` | Delapouite (CC BY 3.0) |
| `Icon_Spell_FIREBALL.png` | `FIREBALL` | `lorc/fireball` | Lorc (CC BY 3.0) |
| `Icon_Spell_FIRE_CLOAK.png` | `FIRE_CLOAK` | `lorc/fire-shield` | Lorc (CC BY 3.0) |
| `Icon_Spell_FLAME_LEGION.png` | `FLAME_LEGION` | `lorc/three-burning-balls` | Lorc (CC BY 3.0) |
| `Icon_Spell_FLASHING_LIGHT.png` | `FLASHING_LIGHT` | `lorc/expanded-rays` | Lorc (CC BY 3.0) |
| `Icon_Spell_FROZEN_HEAT.png` | `FROZEN_HEAT` | `lorc/frostfire` | Lorc (CC BY 3.0) |
| `Icon_Spell_FROZEN_WOOD.png` | `FROZEN_WOOD` | `lorc/ice-spear` | Lorc (CC BY 3.0) |
| `Icon_Spell_GROUND_FALL.png` | `GROUND_FALL` | `lorc/earth-crack` | Lorc (CC BY 3.0) |
| `Icon_Spell_GUST.png` | `GUST` | `lorc/wind-slap` | Lorc (CC BY 3.0) |
| `Icon_Spell_HEAL_LIGHTNING.png` | `HEAL_LIGHTNING` | `lorc/lightning-arc` | Lorc (CC BY 3.0) |
| `Icon_Spell_LIGHTNING.png` | `LIGHTNING` | `lorc/heavy-lightning` | Lorc (CC BY 3.0) |
| `Icon_Spell_QUICK_FREEZE.png` | `QUICK_FREEZE` | `delapouite/ice-spell-cast` | Delapouite (CC BY 3.0) |
| `Icon_Spell_ROYAL_INFERNO.png` | `ROYAL_INFERNO` | `lorc/wildfires` | Lorc (CC BY 3.0) |
| `Icon_Spell_SOLAR_BEAM.png` | `SOLAR_BEAM` | `lorc/sunbeams` | Lorc (CC BY 3.0) |
| `Icon_Spell_SPROUT.png` | `SPROUT` | `lorc/sprout` | Lorc (CC BY 3.0) |
| `Icon_Spell_STEAM.png` | `STEAM` | `delapouite/steam-blast` | Delapouite (CC BY 3.0) |
| `Icon_Spell_STRUGGLE.png` | `STRUGGLE` | `lorc/fist` | Lorc (CC BY 3.0) |
| `Icon_Spell_SUFFOCATING_GAS.png` | `SUFFOCATING_GAS` | `lorc/poison-gas` | Lorc (CC BY 3.0) |
| `Icon_Spell_SURF.png` | `SURF` | `lorc/wave-crest` | Lorc (CC BY 3.0) |
| `Icon_Spell_VOLCANIC_ASTEROID.png` | `VOLCANIC_ASTEROID` | `lorc/meteor-impact` | Lorc (CC BY 3.0) |
| `Icon_Spell_VOLT_WAVE.png` | `VOLT_WAVE` | `lorc/static-waves` | Lorc (CC BY 3.0) |

### 6.4 Status Effect Icons (`Assets/_AAOH/Art/StatusEffects/` — `128x128` RGBA Transparent PNG)
Composited from **Game-Icons.net** (CC BY 3.0) silhouettes onto crisp antialiased transparent circular medallions tinted by `StatusEffectSO.BadgeColor` (crimson-dark interior for debuffs, teal/sapphire-dark interior for buffs).

| Asset File (`Icon_Status_<ID>.png`) | Status ID | Game-Icons.net Icon (`author/slug`) | Author & License |
| :--- | :--- | :--- | :--- |
| `Icon_Status_BLIND.png` | `BLIND` | `lorc/semi-closed-eye` | Lorc (CC BY 3.0) |
| `Icon_Status_BLUFF.png` | `BLUFF` | `delapouite/jester-hat` | Delapouite (CC BY 3.0) |
| `Icon_Status_BURN.png` | `BURN` | `carl-olsen/flame` | Carl Olsen (CC BY 3.0) |
| `Icon_Status_CHILL.png` | `CHILL` | `lorc/snowflake-2` | Lorc (CC BY 3.0) |
| `Icon_Status_FIRE_CLOAK.png` | `FIRE_CLOAK` | `lorc/fire-ring` | Lorc (CC BY 3.0) |
| `Icon_Status_FREEZE.png` | `FREEZE` | `lorc/frozen-block` | Lorc (CC BY 3.0) |
| `Icon_Status_PURIFY.png` | `PURIFY` | `lorc/holy-symbol` | Lorc (CC BY 3.0) |
| `Icon_Status_ROOT.png` | `ROOT` | `lorc/thorny-vine` | Lorc (CC BY 3.0) |
| `Icon_Status_SHOCK.png` | `SHOCK` | `sbed/electric` | Sbed (CC BY 3.0) |
| `Icon_Status_SUFFOCATE.png` | `SUFFOCATE` | `sbed/poison-cloud` | Sbed (CC BY 3.0) |

### 6.5 Auxiliary Visual & UI Assets
| Asset Path | Role | Source |
| :--- | :--- | :--- |
| `Assets/_AAOH/Resources/AAOH/TempOpponentWizard.png` | Tabletop / non-AR opponent wizard stand-in sprite (`1.75m` bottom-center pivot) | Generated project stand-in asset (`OpponentHitboxCreator`) |
| `Assets/_AAOH/UI/Sprites/UI_Card.png` | 9-sliced rounded UI card panel | Generated procedural UI sprite (`AAOHBattleSceneBuilder`) |
| `Assets/_AAOH/UI/Sprites/UI_Circle.png` | Radial cooldown sweep / status ring UI sprite | Generated procedural UI sprite (`AAOHBattleSceneBuilder`) |
| `Assets/_AAOH/UI/Sprites/UI_Rect.png` | Solid UI bar / fill sprite | Generated procedural UI sprite (`AAOHBattleSceneBuilder`) |
| `Assets/_AAOH/Prefabs/AR/Mat_ARPlaneVisualizer.mat` | Translucent cyan horizontal surface overlay for detected AR planes | Procedural URP Unlit material (`AAOHXRAndURPConfigurator`) |
| `Assets/_AAOH/Prefabs/SpellProjectile_FallbackVFX.prefab` | Pooled fallback projectile/impact VFX orb tinted at runtime via `MaterialPropertyBlock` | Procedural scene prefab (`AAOHBattleSceneBuilder`) |

<!-- graft:start -->
## Graft — repo context graph

This repo is indexed in `graft/`: small linked markdown nodes that explain each
system and carry exact file:line spans, kept in sync with the code through git.

For ANY task here — understanding how something works, finding where code lives,
or scoping a change — get context from the graph before grepping or opening
source files. Re-ask freely (it's cheap) and reuse literal identifiers you
already have (symbol, error string, file name) as the query. New to this repo?
Run `graft map` first — a token-budgeted orientation (dir clusters, hubs,
hotspots), no LLM, no key.

- Run `graft ask "<your question>" --source` → ranked nodes with the relevant
  code spans inlined (each hit's ≤8-line crux by default; `--full` for whole
  definitions when the crux isn't enough). Match the tool to the task shape:
  for understanding or editing, the top node IS the answer — cite its
  `covers:` file:line spans and edit straight from `--source`. For
  exhaustive tasks ("every occurrence / every caller of this pattern"), ranked
  results are top-N, not complete — run `graft grep "<literal>"` instead
  (exhaustive over indexed files, grouped by enclosing symbol), falling back
  to raw `grep -rn` only for unindexed files.
- `graft skeleton <file>` → every definition's signature + span, ~10× cheaper
  than reading the file; use it to skim an API surface.
- `graft callers <symbol>` gives precomputed, exact edges — who calls this.
  Add `--direction out` for what it calls, or `--depth N` to walk
  transitively for the full blast radius. For structural questions, skip
  ranking and use this directly.
- Or browse: `graft/INDEX.md` lists every node; follow the links.
- Monorepos and folders of multiple repos rank fairly across sub-projects —
  hits carry `[scope/]` labels naming which one they're from. Narrow with
  `graft ask "<task>" --in <scope>/` once you know where you're working.

If a returned span is truncated ("+N more lines"), open the file at that exact
range before finalizing. Only open source files when a node genuinely lacks a
needed detail, and then at the exact file:line the node points to — never
re-read whole files.

After big code changes, refresh the graph with `graft build` (deterministic,
no API key, $0).
<!-- graft:end -->
