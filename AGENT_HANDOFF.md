# AAOH — Agent Transfer & Improvement Handoff

Welcome. You are taking over **An Affair of Honor (AAOH)**, a mobile-first AR & Tabletop Elemental Spell-Dueling game built on **Unity `6000.6.0f1`** (URP `17.6.0`, ARFoundation `6.6.2`).

Read [`AGENTS.md`](AGENTS.md) alongside this document before editing anything. Both files, [`AAOH_Moves_And_Game_Stats.docx`](AAOH_Moves_And_Game_Stats.docx), and the complete Unity project (`Assets/`, `Packages/`, `ProjectSettings/`) are included in this transfer archive.

---

## 1. Quick Start After Unpacking

1. **Open in Unity:** Extract this archive into a clean folder and open it in **Unity `6000.6.0f1`** (first open will regenerate `Library/`, `Temp/`, `Logs/`, `.csproj`, and `.slnx` automatically from `Packages/manifest.json` and `ProjectSettings/`).
2. **Primary Playable Scene:** `Assets/_AAOH/Scenes/AAOH_Battle.unity` (already enabled first in `ProjectSettings/EditorBuildSettings.asset`).
3. **Single Source of Truth Data:** `Assets/_AAOH/DataAssets/CanonicalRoster.json` drives the `5` Guilds, `3` Combat Paths, `10` Status Effects, `10` Arena Terrains, and `30` Spells (imported/validated cleanly into `.asset` ScriptableObjects via `AAOH/Data/*` and `AAOH/Phase 1/*` menus).
4. **First Verification Run (Before Making Changes):**
   Make sure no interactive Unity Editor holds `Temp\UnityLockfile`, then run batchmode tests:
   ```powershell
   # EditMode (24 tests)
   & "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "<PROJECT_DIR>" -runTests -testPlatform EditMode -testResults "<PROJECT_DIR>\Logs\AllEditModeResults.xml" -logFile "<PROJECT_DIR>\Logs\AllEditModeTests.log"

   # PlayMode (4 tests)
   & "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "<PROJECT_DIR>" -runTests -testPlatform PlayMode -testResults "<PROJECT_DIR>\Logs\AllPlayModeResults.xml" -logFile "<PROJECT_DIR>\Logs\AllPlayModeTests.log"
   ```

---

## 2. Hard Architectural Invariants (Do Not Violate)

```text
AAOH.Data  <──  AAOH.Core  <──┬──  AAOH.AR (ARFoundation + InputSystem + UGUI)
   ▲                          ├──  AAOH.Presentation (Audio + VFX Pooling + Perf)
   └──────────────────────────┴──  AAOH.UI (UGUI HUD, Setup UI, Tooltips, Pool)
```

1. **Keep `AAOH.Core` Pure C# (`Assets/_AAOH/Scripts/Core/AAOH.Core.asmdef`):** It references **only** `AAOH.Data`. Zero `UnityEngine.UI`, `TMPro`, or `UnityEngine.XR.*` references.
2. **Never Mutate `.asset` ScriptableObjects at Runtime:** Runtime combat state lives exclusively in `BattleState`, `CombatantState`, and `ActiveStatusInstance`.
3. **Presentation & UI Stay Event-Driven:** Subscribe to `CombatManager` events (`OnBattleStarted`, `OnTurnChanged`, `OnSpellCast`, `OnDamageDealt`, `OnHealApplied`, `OnStatusApplied`, `OnStatusTicked`, `OnStatusExpired`, `OnActionSkipped`, `OnVitalsChanged`, `OnBattleEnded`) and call explicit command APIs (`TryExecuteAction`, etc.).
4. **Preserve Pooling & Allocation Hygiene:** `VFXPoolManager`, `AudioManager` (8-channel SFX ring), and `FloatingCombatTextPool` reuse pre-warmed objects and `MaterialPropertyBlock` rather than runtime `Instantiate`/`Destroy` or `Material` cloning per cast.
5. **Rebuilding `AAOH_Battle.unity`:** `Assets/_AAOH/Scripts/UI/Editor/AAOHBattleSceneBuilder.cs` (`AAOH/UI/Build Playable Battle UI & Scene`) programmatically builds `AAOH_Battle.unity`, prefabs, and TMP resources. If you change HUD/AR scene wiring, update the builder script so scene rebuilds remain deterministic.

---

## 3. High-Value Improvement Opportunities (Verified from Current Project State)

Based on direct inspection of `Assets/_AAOH/`, all core combat, UI, AR placement, canonical data, art binding (`55/55` icons/banners + `10` floor textures), and mobile build settings (`11/11` checklist checks) are wired. The biggest areas ready for upgrades are:

### Priority 1 — Audio Content & Dynamic Mixing (`AudioManager.cs`)
* **Current State:** `Assets/_AAOH/` currently contains **0 audio asset files** (`.wav`, `.ogg`, `.mp3`). `AudioManager` (`Assets/_AAOH/Scripts/Presentation/AudioManager.cs`) already implements an 8-source pooled SFX ring, music/ambient `AudioSource` channels, `AudioMixerGroup` fields, and `CombatManager` event listeners (`battleStartClip`, `combatMusicClip`, `defaultCastSfx`, `defaultMissSfx`, `standardImpactSfx`, `criticalImpactSfx`, `shieldBlockSfx`, `defaultHealSfx`, `defaultStatusSfx`, `statusTickSfx`, `statusClearSfx`, `victorySfx`, `defeatSfx`), plus per-`SpellSO` and per-`TerrainSO` clip hooks.
* **Improvement Task:** Add/import royalty-free or synthesized `.wav`/`.ogg` clips under `Assets/_AAOH/Audio/`, wire an `AudioMixer` (`SFX`, `Ambient`, `Music`), and bind clips automatically in `AAOHArtAutoBinder` / `AAOHBattleSceneBuilder`.

### Priority 2 — Custom 3D Arena Visuals & Elemental Spell VFX (`ArenaVisualController.cs`, `VFXPoolManager.cs`)
* **Current State:** `Assets/_AAOH/Prefabs/` contains only `SpellProjectile_FallbackVFX.prefab` (tinted via `MaterialPropertyBlock`), AR plane visualizer, stand-in hitbox, and UI slot prefabs. Terrains fall back to `Mat_Placeholder_<TERRAIN_ID>.mat` on a disc (`fallbackSurfaceRenderer`) because `TerrainSO.ArenaVisualPrefab` is currently null.
* **Improvement Task:** Author distinct URP particle/shader VFX prefabs per Guild or Element (Fireball trail, Ice shards, Lightning arcs, Holy beams, Shield aura, Hit bursts) for `VFXPoolManager` / `SpellSO`, plus lightweight 3D arena prop prefabs for `TerrainSO.ArenaVisualPrefab` within mobile URP draw-call budgets.

### Priority 3 — Live AR Person Detection Integration (`RealTimePersonDetectionBridge.cs`)
* **Current State:** Tabletop and fallback modes use `SpriteOpponentStandInSource` (`Assets/_AAOH/Resources/AAOH/TempOpponentWizard.png`, `1.75m` bottom-center pivot). `RealTimePersonDetectionBridge` (`Assets/_AAOH/Scripts/AR/Targeting/RealTimePersonDetectionBridge.cs`) already provides smoothed `PushWorldPersonDetection(...)` and `PushViewportBoundingBox(...)` APIs with occlusion grace handling.
* **Improvement Task:** Wire `com.unity.ai.inference` (`2.6.1`, already present in `Packages/manifest.json`) or ARKit Human Body Tracking / ARCore depth raycasts to feed `RealTimePersonDetectionBridge` cleanly at runtime while keeping `OpponentHitbox` consumers untouched.

### Priority 4 — Elemental Matchup Wiring (`CombatConfigSO.cs` vs `DamageCalculator.cs`)
* **Current State:** `CombatConfigSO.CreateDefaultElementalMatchups()` and `GetSpellTypeMultiplier()` define `1.25x` Super Effective and `0.80x` Resisted matchups across all 9 elements (`Ground` -> `Earth`, `Lightning` -> `Electric`), whereas `DamageCalculator.ResolveSpell` (`Assets/_AAOH/Scripts/Core/DamageCalculator.cs`) computes damage using `BasePower * (ATK / 100) * (100 / (100 + EffectiveTargetDEF)) * GuildMult * TerrainMult * CritMult * StatusMult * SpellCondMult * BluffScale` (Master Spec formula).
* **Improvement Task:** Decide with the user whether to incorporate `GetSpellTypeMultiplier()` into `DamageCalculator.ResolveSpell` (updating `AAOHPhase2CombatTests.cs` expectations explicitly) or keep `GuildMult * TerrainMult` strictly as-is and expose matchup hints only in UI/AI.

### Priority 5 — UX, Responsiveness & AI / Match Depth
* **Pre-Battle & Mobile Layout Audit:** Test `PreBattleSetupUI`, `BattleHUDController`, `SpellTooltipPanel`, `SafeAreaFitter`, and `MobileCanvasScalerAdapter` across tall phone aspect ratios (`20:9`), tablets (`4:3`), and notch safe areas. Make sure setup screens and AR controls (`ArenaHudBridge`: Searching -> Place -> Adjust -> Lock) give crisp visual prompts on first launch.
* **AI Difficulty & Progression:** `AICombatController.cs` scores candidate moves via `CombatPathSO` weights (`aiDamageWeight`, `aiDefenseAndHealWeight`, `aiStatusAndControlWeight`). You can add difficulty tiers (e.g., Novice/Tactical/Master), battle telemetry/post-match breakdown in `BattleResultModalUI`, or local/network PvP above `CombatManager`.

---

## 4. Key Files Reference Map

| Layer | Key Files (`Assets/_AAOH/...`) |
| :--- | :--- |
| **Canonical Data & Roster** | `DataAssets/CanonicalRoster.json`, `Scripts/Data/CombatConfigSO.cs`, `SpellSO.cs`, `GuildSO.cs`, `CombatPathSO.cs`, `StatusEffectSO.cs`, `TerrainSO.cs` |
| **Data & Art Editors** | `Scripts/Data/Editor/AAOHPhase1MasterPopulator.cs`, `AAOHArtAutoBinder.cs`, `AAOHCanonicalRosterImporter.cs` |
| **Pure C# Combat Core** | `Scripts/Core/CombatManager.cs`, `BattleState.cs`, `CombatantState.cs`, `ActiveStatusInstance.cs`, `DamageCalculator.cs`, `AICombatController.cs`, `CombatEvents.cs` |
| **AR & Targeting** | `Scripts/AR/ARArenaManager.cs`, `ArenaModeController.cs`, `ArenaVisualController.cs`, `Targeting/OpponentHitbox.cs`, `Targeting/RealTimePersonDetectionBridge.cs` |
| **Presentation & Perf** | `Scripts/Presentation/AudioManager.cs`, `VFXPoolManager.cs`, `MobilePerformanceConfig.cs`, `Editor/AAOHMobileBuildChecklistValidator.cs` |
| **UI & Scene Builder** | `Scripts/UI/BattleSessionController.cs`, `PreBattleSetupUI.cs`, `BattleHUDController.cs`, `SpellBarController.cs`, `SpellTooltipPanel.cs`, `Editor/AAOHBattleSceneBuilder.cs` |
| **Tests** | `Tests/Editor/AAOHPhase1AndHitboxTests.cs`, `AAOHPhase1MasterSpecTests.cs`, `AAOHPhase2CombatTests.cs`, `AAOHPhase3UITests.cs`, `AAOHPhase4ARTests.cs`, `AAOHPhase5CanonicalAndPresentationTests.cs`, `Tests/PlayMode/AAOHPlayModePlayabilityTests.cs` |

---

## 5. Ready-to-Paste Prompt for the Next Agent

> "Unpack this AAOH Unity 6 project, read `AGENT_HANDOFF.md` and `AGENTS.md`, run the EditMode (`24`) and PlayMode (`4`) tests to verify baseline health, and then help me improve [describe goal: e.g., custom 3D elemental VFX & arena prefabs / SFX & AudioMixer / mobile UI polish / AR person detection / gameplay balance] while preserving the `AAOH.Core` pure C# architecture boundary."
