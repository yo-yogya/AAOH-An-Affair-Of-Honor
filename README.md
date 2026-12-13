<div align="center">

# An Affair of Honor (AAOH)

**Mobile-First AR & Tabletop Elemental Spell-Dueling Game**

[![Unity](https://img.shields.io/badge/Unity-6000.6.0f1-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![URP](https://img.shields.io/badge/Render_Pipeline-URP_17.6.0-1C64F2?style=for-the-badge)](Assets/_AAOH/Settings/AAOH_URP_Pipeline.asset)
[![ARFoundation](https://img.shields.io/badge/AR-ARFoundation_6.6.2-00B4D8?style=for-the-badge)](Packages/manifest.json)
[![Platforms](https://img.shields.io/badge/Target-Android_ARM64_%7C_iOS_ARKit-34D399?style=for-the-badge)](Assets/_AAOH/MOBILE_BUILD_CHECKLIST.md)
[![Tests](https://img.shields.io/badge/Tests-26_PlayMode_%7C_66%2F68_EditMode-16A34A?style=for-the-badge)](#testing--verification)

*Duel elemental wizards across 10 living 3D battle colosseums—place the arena right on your floor in AR or step straight onto the battleground in Normal Tabletop POV.*

[Overview](#overview) • [Screenshots](#feature-screenshots) • [Core Features](#core-features) • [Guilds & Combat](#guilds-combat-paths--mechanics) • [10 Battle Arenas](#10-living-3d-battle-arenas) • [Architecture](#architecture--repo-layout) • [Getting Started](#getting-started) • [Testing & Build](#testing--verification) • [Attribution](#documentation--attribution)

</div>

---

## Overview

**An Affair of Honor (AAOH)** is a 1v1 elemental spell-dueling game built in Unity 6 for Android (ARCore) and iOS (ARKit), targeting a locked **60 FPS** mobile budget with zero runtime `ScriptableObject` mutation and strict assembly isolation.

Matches open with pre-battle customization (**5 Elemental Guilds**, **3 Combat Paths**, **10 Battle Arenas**, and **Turn-Based** or **Real-Time** pacing). During combat, you stand inside your anchored duelist ring facing an opponent wizard across a reactive 3D colosseum—in either **Normal Tabletop Mode** (full atmospheric sky dome, eclipses, and lighting) or **AR Passthrough Mode** (real-world camera plane detection with tap-to-place and two-finger pinch/twist scaling).

---

## Feature Screenshots

Captured directly from Unity PlayMode (`720×1280` mobile portrait) across `AAOH_MainMenu.unity` and `AAOH_Battle.unity`:

<table>
  <thead>
    <tr>
      <th align="center">3D Courtyard Main Menu</th>
      <th align="center">Character Build &amp; Guilds</th>
      <th align="center">Pre-Battle Setup</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><img src="docs/screenshots/01_main_menu_courtyard.png" width="230" alt="3D Courtyard Main Menu"/></td>
      <td align="center"><img src="docs/screenshots/02_main_menu_character_build.png" width="230" alt="Character Build Modal"/></td>
      <td align="center"><img src="docs/screenshots/03_pre_battle_setup.png" width="230" alt="Pre-Battle Setup"/></td>
    </tr>
    <tr>
      <td align="center"><em>Celestial courtyard, dusk sky dome, hero wizard &amp; mode dock</em></td>
      <td align="center"><em>5 Guild crests, 3 Combat Paths, stats &amp; spell kit preview</em></td>
      <td align="center"><em>Arena preview, Guild selection, spell deck &amp; Multiplayer entry</em></td>
    </tr>
  </tbody>
</table>

<table>
  <thead>
    <tr>
      <th align="center">1v1 Multiplayer Lobby</th>
      <th align="center">Volcanic Ruins Duel</th>
      <th align="center">Pixel HitFX &amp; Battle Log</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><img src="docs/screenshots/04_multiplayer_lobby.png" width="230" alt="1v1 Multiplayer Lobby"/></td>
      <td align="center"><img src="docs/screenshots/05_battle_volcanic_magma.png" width="230" alt="Volcanic Ruins Duel"/></td>
      <td align="center"><img src="docs/screenshots/06_battle_hitfx_tempest_plasma.png" width="230" alt="Tempest Sanctum HitFX and Battle Log"/></td>
    </tr>
    <tr>
      <td align="center"><em>Online Relay join codes &amp; direct LAN Wi-Fi host/join</em></td>
      <td align="center"><em>Turn-Based duel vs Magma wizard with HP/EN HUD, Burn badge &amp; spell deck</em></td>
      <td align="center"><em>Tempest Sanctum lightning cage, pixel-art Strike VFX &amp; Battle Log</em></td>
    </tr>
  </tbody>
</table>

<table>
  <thead>
    <tr>
      <th align="center">Spell Inspection Tooltip</th>
      <th align="center">AR Passthrough &amp; Controls</th>
      <th align="center">Post-Match Victory Modal</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><img src="docs/screenshots/07_battle_aqua_tooltip.png" width="230" alt="Spell Tooltip in Flooded Temple"/></td>
      <td align="center"><img src="docs/screenshots/08_ar_mode_hud.png" width="230" alt="AR Passthrough and Placement Controls"/></td>
      <td align="center"><img src="docs/screenshots/09_victory_modal.png" width="230" alt="Victory Modal"/></td>
    </tr>
    <tr>
      <td align="center"><em>Long-press spell inspection card in Flooded Temple vs Magma wizard</em></td>
      <td align="center"><em>AR live floor placement popover, Reset, Lock &amp; Normal-mode toggle</em></td>
      <td align="center"><em>Match summary, Rematch &amp; Setup controls</em></td>
    </tr>
  </tbody>
</table>

---

## Core Features

| System | Highlights |
| :--- | :--- |
| **Dual AR & Tabletop Camera POV** | Seamless switching via `ArenaModeController`, `ARArenaManager`, and `ArenaVisualController`. Automatic XR plane placement, 1-finger drag, 2-finger pinch/twist scale & yaw (`ArenaGestureEvaluator`), and clean AR passthrough toggling (`NormalModeBackdropDome` hides automatically in AR mode). |
| **1v1 LAN & Online Multiplayer** | Deterministic host-authoritative PvP (`AAOH.Net`: `NetBootstrap`, `NetLobbyOverlay`, `NetMatchAuthority`, `NetConnection`, `UnityOnlineSessionService`) supporting both local LAN IP matches and Unity Gaming Services Relay join codes (`Netcode for GameObjects 2.14.0`). |
| **Dual Combat Pacing & Setup Synergy** | **Turn-Based** and **Real-Time** pacing alongside pre-battle **Guild × Arena Synergy badges** (`BOOSTED +20%` / `WEAKENED -15%` / `NEUTRAL`) surfaced live in `PreBattleSetupUI` and `AAOHSetupFantasyBridge`. |
| **5 Bespoke Pixel-Art Guild Wizards** | Custom 16-bit bottom-grounded (`1.75 m`) stand-in sprites (`AQUA`, `MAGMA`, `PLASMA`, `HOLY_TRINITY`, `GAMBIT`) paired dynamically with `GuildColorThemes` opponent rune and aura sync (`SpriteOpponentStandInSource`). |
| **10 Fierce Living 3D Colosseums** | Custom URP shaders (`AAOH_ArenaSurface`, `AAOH_ArenaFlowFx`, `AAOH_ArenaSkyDome`), sculpted horizon horns, guardian greatswords, spinning vortexes, flickering braziers, multi-bolt lightning cages, orbiting hazards, and dual particle emitters driven zero-GC by `ArenaLivingMotion`. |
| **Retro HitFX & First-Person Impact** | Multi-stage `Strike -> Overlay -> Blink` elemental pixel HitFX (`BattleHitFxSequencer`) on player strikes, projectile-only enemy attacks, plus `PlayerImpactFeedbackUI` elemental screen-edge vignette flash and AR-safe `arenaRoot` delta recoil (respecting Reduce Flashing). |
| **Battle Log & Pixel-Stepped HP** | Classic RPG bottom battle dock (`BattleLogPanelUI`), coroutine-free turn orchestration (`BattleTurnSequenceDirector`), and stepped `SmoothHpBar` drains synced cleanly to hit flicker beats. |
| **Full 44.1 kHz Stereo Audio Stack** | `BattleMoveAudioDirector` & `BattleMoveAudioTableSO` driving **61 phase-gated stereo WAV cues** across `PLASMA`, `MAGMA` (except `FIRE_CLOAK`), and `AQUA` ([AUDIO_MAPPING.md](AUDIO_MAPPING.md)), complemented by **28 upgraded 44.1 kHz stereo** Music (`16s`), Terrain Ambience (`6s` seamless loops), Holy/DarkGambit/Fire/WaterIce/ElectricWind, and core combat SFX in `AudioManager`. |
| **Mobile-First SafeArea UI** | Portrait/landscape adaptive HUD (`SafeAreaFitter`, `MobileCanvasScalerAdapter`), thumb-zone `120x120+ px` spell buttons with radial cooldown sweeps, long-press tooltip inspection cards, live status badge counters, and pooled floating combat text. |

---

## Guilds, Combat Paths & Mechanics

### The 5 Elemental Guilds (`30` Canonical Spells)

Each duelist picks a Guild granting passive combat traits, elemental spell affinity (`1.15x` Guild multiplier), and a curated spell deck (falling back to `STRUGGLE` when out of energy):

<table>
  <thead>
    <tr>
      <th align="center">Crest</th>
      <th>Guild</th>
      <th>Elements</th>
      <th>Passive Trait</th>
      <th>Signature &amp; Starting Spells</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Guilds/Icon_Guild_AQUA.png" width="44" alt="Aqua Crest"/></td>
      <td><strong>AQUA</strong></td>
      <td>Water / Ice</td>
      <td><code>+15%</code> Water/Ice damage; heals <code>+3% Max HP</code> on Water/Ice cast</td>
      <td><code>AQUA_IMPACT</code>, <code>AURORA_BEAM</code>, <code>BLIZZARD</code>, <code>FROZEN_HEAT</code>, <code>FROZEN_WOOD</code>, <code>QUICK_FREEZE</code>, <code>STEAM</code>, <code>SURF</code></td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Guilds/Icon_Guild_MAGMA.png" width="44" alt="Magma Crest"/></td>
      <td><strong>MAGMA</strong></td>
      <td>Fire / Earth</td>
      <td><code>+15%</code> Fire/Earth damage; Burn ticks deal <code>+25%</code> extra damage</td>
      <td><code>BURN_LIFE</code>, <code>FIREBALL</code>, <code>FIRE_CLOAK</code>, <code>FLAME_LEGION</code>, <code>GROUND_FALL</code>, <code>ROYAL_INFERNO</code>, <code>VOLCANIC_ASTEROID</code></td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Guilds/Icon_Guild_PLASMA.png" width="44" alt="Plasma Crest"/></td>
      <td><strong>PLASMA</strong></td>
      <td>Electric / Wind</td>
      <td><code>+15%</code> Electric/Wind damage; <code>+10% SPD</code>; <code>-1</code> CD on Electric (min 1)</td>
      <td><code>ELECTRIC_BULLET</code>, <code>ELECTRO_SWAMP</code>, <code>GUST</code>, <code>HEAL_LIGHTNING</code>, <code>LIGHTNING</code>, <code>VOLT_WAVE</code></td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Guilds/Icon_Guild_HOLY_TRINITY.png" width="44" alt="Holy Trinity Crest"/></td>
      <td><strong>HOLY TRINITY</strong></td>
      <td>Light / Restoration</td>
      <td><code>+20%</code> Healing &amp; Light potency; cleanses <code>1</code> debuff every <code>3</code> turns</td>
      <td><code>BAPTISE</code>, <code>DEATH_LIGHT</code>, <code>FLASHING_LIGHT</code>, <code>SOLAR_BEAM</code>, <code>SPROUT</code></td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Guilds/Icon_Guild_GAMBIT.png" width="44" alt="Gambit Crest"/></td>
      <td><strong>GAMBIT</strong></td>
      <td>Dark / Trickery</td>
      <td><code>+15%</code> Crit Chance, <code>+10%</code> Evasion; utility/debuff spells cost <code>-5 EN</code></td>
      <td><code>BLIND</code>, <code>BLUFF</code>, <code>SUFFOCATING_GAS</code>, <code>STRUGGLE</code></td>
    </tr>
  </tbody>
</table>

### Combat Paths (`3`) & Status Effects (`10`)

- **Combat Paths (`CombatPathConfig.asset`):**
  - **`AGGRESSIVE`** — `+20% ATK`, `+10% Crit Chance`, `-15% DEF`, `-10% Max HP`
  - **`BALANCED`** — `+5% Max HP`, `+5% ATK`, `+5% DEF`, `+5 EN` turn regen
  - **`DEFENSIVE`** — `+20% Max HP`, `+25% DEF`, `-10% ATK`, `+15%` Healing & Shield effectiveness
- **Status Effects (`StatusEffectSO`):** `BLIND` (`-40%` Accuracy), `BLUFF` (100% dodge + `+20 EN`), `BURN` (stacking DoT + healing reduction), `CHILL` (`-30% SPD`, `+1` CD), `FIRE_CLOAK` (`120 HP` shield + Burn thorns), `FREEZE` (action skip + `+15%` shatter vulnerability), `PURIFY` (cleanse 2 debuffs), `ROOT` (`-15% DEF`, disables evasion), `SHOCK` (`+20%` Electric vuln + fumble chance), and `SUFFOCATE` (HP + EN drain).

---

## 10 Living 3D Battle Arenas

Every terrain (`TerrainSO`) spawns a bespoke prefab (`Assets/_AAOH/Prefabs/Terrains/Prefab_Terrain_<ID>.prefab`) with custom surface shaders, radial floor shockwaves, orbital props, dynamic point lighting, and ambient particle layers while keeping **`0` Colliders** (clean AR raycasts) and **`ShadowCastingMode.Off`** for mobile GPU throughput.

<table>
  <thead>
    <tr>
      <th align="center">Preview</th>
      <th>Arena (`TerrainId`)</th>
      <th>Boosted (`1.20x`)</th>
      <th>Weakened (`0.85x`)</th>
      <th>Arena Passive &amp; 3D Visual Spectacle</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_VOLCANIC_RUINS.png" width="160" alt="Volcanic Ruins"/></td>
      <td><strong>Volcanic Ruins</strong><br/><code>VOLCANIC_RUINS</code></td>
      <td><code>MAGMA</code></td>
      <td><code>AQUA</code></td>
      <td>Burn deals <code>+15</code> extra DMG/tick • Obsidian dragon horns, pouring lava cascades, 4 flickering fire braziers, molten vortex moat, volcanic eclipse &amp; orbiting cinders.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_CELESTIAL_COURT.png" width="160" alt="Celestial Court"/></td>
      <td><strong>Celestial Court</strong><br/><code>CELESTIAL_COURT</code></td>
      <td><code>HOLY_TRINITY</code></td>
      <td><code>GAMBIT</code></td>
      <td><code>+15%</code> Healing effectiveness • Sunburst ivory marble, 6 colossal golden greatswords, counter-rotating solar astrolabe halos, god-rays &amp; orbiting lances.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_FLOODED_TEMPLE.png" width="160" alt="Flooded Temple"/></td>
      <td><strong>Flooded Temple</strong><br/><code>FLOODED_TEMPLE</code></td>
      <td><code>AQUA</code></td>
      <td><code>MAGMA</code></td>
      <td>Electric spells gain <code>+10%</code> Shock chance • Aqueduct waterfalls, curved sea-serpent fangs, spinning oceanic whirlpool maelstrom &amp; guardian blades.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_FROZEN_EXPANSE.png" width="160" alt="Frozen Expanse"/></td>
      <td><strong>Frozen Expanse</strong><br/><code>FROZEN_EXPANSE</code></td>
      <td><code>AQUA</code></td>
      <td><code>MAGMA</code></td>
      <td>Chill/Freeze durations <code>+1t</code> (max 2t Freeze) • Towering frost horns, glacier ice-lances, crackling cryo lightning arcs, northern aurora &amp; blizzard snow.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_UMBRAL_HOLLOW.png" width="160" alt="Umbral Hollow"/></td>
      <td><strong>Umbral Hollow</strong><br/><code>UMBRAL_HOLLOW</code></td>
      <td><code>GAMBIT</code></td>
      <td><code>HOLY_TRINITY</code></td>
      <td>Blind &amp; Suffocate last <code>+1t</code> • Wrought-iron scythe horns, abyssal eclipse halo, swaying soul lanterns, shadow-lightning arcs &amp; spectral wisps.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_ANCIENT_BASIN.png" width="160" alt="Ancient Basin"/></td>
      <td><strong>Ancient Basin</strong><br/><code>ANCIENT_BASIN</code></td>
      <td><code>AQUA</code>, <code>MAGMA</code></td>
      <td><code>PLASMA</code></td>
      <td><code>+10%</code> DEF to all units • Split elemental clash arena: West Frost Horn &amp; Aqua Blade vs. East Basalt Horn, Magma Blade &amp; Brazier with counter-orbiting runes.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_NULL_NEXUS.png" width="160" alt="Null Nexus"/></td>
      <td><strong>Null Nexus</strong><br/><code>NULL_NEXUS</code></td>
      <td>—</td>
      <td>—</td>
      <td>Neutral arena; <code>+5 EN</code> regen/turn • Singularity event-horizon halo, 4 titanium observatory pylons with astral lightning arcs, fast gyroscope rings &amp; space crags.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_SKYREACH.png" width="160" alt="Skyreach"/></td>
      <td><strong>Skyreach</strong><br/><code>SKYREACH</code></td>
      <td><code>PLASMA</code></td>
      <td><code>MAGMA</code></td>
      <td><code>+15%</code> SPD to all units • Cloud-citadel balustrades, stone dragon-wing horns, snapping emerald/gold war banners, floating islands &amp; high-speed cyclone blades.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_TEMPEST_SANCTUM.png" width="160" alt="Tempest Sanctum"/></td>
      <td><strong>Tempest Sanctum</strong><br/><code>TEMPEST_SANCTUM</code></td>
      <td><code>PLASMA</code></td>
      <td><code>AQUA</code></td>
      <td><code>+10%</code> Crit Chance for both duelists • High-voltage overlord cage: 6 Tesla pylons firing 9 criss-crossing live lightning bolts, spinning stator ring &amp; storm rain.</td>
    </tr>
    <tr>
      <td align="center"><img src="Assets/_AAOH/Art/Terrains/Thumb_Terrain_VERDANT_WILDS.png" width="160" alt="Verdant Wilds"/></td>
      <td><strong>Verdant Wilds</strong><br/><code>VERDANT_WILDS</code></td>
      <td><code>HOLY_TRINITY</code></td>
      <td><code>PLASMA</code></td>
      <td>Both duelists heal <code>25 HP/turn</code> • Elder-thorn horns, mossy rune monoliths, emerald guardian blades, pulsing bioluminescent flora pods, sunbeams &amp; fireflies.</td>
    </tr>
  </tbody>
</table>

> [!TIP]
> Custom user-authored arena overrides placed at `Assets/_AAOH/Art/Terrains/Prefab_Terrain_<ID>.prefab` automatically take precedence over procedurally generated prefabs in `AAOHArtAutoBinder`.

---

## Architecture & Repo Layout

### Strictly Enforced Assembly Boundaries (`.asmdef`)

```text
AAOH.Data  <──  AAOH.Core  <──┬──  AAOH.AR (ARFoundation + InputSystem + Targeting)
   ▲                          ├──  AAOH.Presentation (Audio + HitFX + VFX Pool + Living Arenas)
   │                          ├──  AAOH.UI (SafeArea UGUI HUD, Battle Log, Setup, Impact Vignette)
   └──────────────────────────┴──  AAOH.Net (LAN + UGS Relay Multiplayer, Determinism, Lobby)
```

1. **Zero UI/XR Coupling in Simulation:** `AAOH.Core` references **only** `AAOH.Data`—no `UnityEngine.UI`, `TMPro`, or `UnityEngine.XR.*` imports.
2. **Immutable Balance Assets:** Runtime match objects (`BattleState`, `CombatantState`, `ActiveStatusInstance`) wrap immutable `ScriptableObject` assets per match and never write back to `.asset` files.
3. **Event-Driven Presentation:** `AAOH.UI`, `AAOH.AR`, `AAOH.Presentation`, and `AAOH.Net` react cleanly to `CombatManager` events and submit actions through public APIs.

### Tech Stack (`Packages/manifest.json`)

| Dependency | Version | Purpose |
| :--- | :---: | :--- |
| **Unity Editor** | `6000.6.0f1` | Core engine & Android/iOS IL2CPP build toolchain |
| `com.unity.render-pipelines.universal` | `17.6.0` | Mobile URP Forward rendering (`AAOH_URP_Pipeline`, SRP Batcher on, HDR off, 2x MSAA) |
| `com.unity.netcode.gameobjects` | `2.14.0` | Runtime transport & deterministic LAN / Relay multiplayer messaging |
| `com.unity.services.multiplayer` | `2.5.1` | Unity Gaming Services Relay sessions & join-code matchmaking |
| `com.unity.xr.arfoundation` | `6.6.2` | Cross-platform AR plane tracking & camera background |
| `com.unity.xr.arcore` / `com.unity.xr.arkit` | `6.6.2` | Android ARCore & iOS ARKit platform loaders |
| `com.unity.xr.management` | `4.7.0` | Runtime XR loader initialization + Editor `SimulationLoader` |
| `com.unity.inputsystem` | `1.20.0` | Touch gestures, multi-touch pinch/twist, desktop mouse fallback |
| `com.unity.ugui` | `2.6.0` | UGUI + TextMeshPro + SpriteAtlas v2 HUD chrome |
| `com.unity.test-framework` | `1.8.0` | Automated EditMode & PlayMode verification |

### Directory Structure

```text
Assets/_AAOH/
├── Art/                  # Guild emblems, 30 spell icons, 10 status icons, 10 arena banners & 1024x1024 floor textures
├── Audio/                # 61 phase-gated BattleFX WAVs + 28 upgraded 44.1 kHz stereo Music, Ambience & Global SFX
├── DataAssets/           # Immutable ScriptableObject catalog (Config, Guilds, Paths, Spells, StatusEffects, Terrains)
├── Prefabs/              # UI slot prefabs, Opponent hitbox prefab, and all 10 sculpted 3D arena prefabs
├── Resources/AAOH/       # Bespoke 5 Guild Wizard sprites (Wizards/Wizard_*.png), fallback stand-in & preloaded configs
├── Scenes/               # Primary playable scene: AAOH_Battle.unity
├── Scripts/
│   ├── Data/             # Schema SOs, GuildColorThemes, Canonical JSON importer & art auto-binder Editor tooling
│   ├── Core/             # Pure C# combat engine, AI controller, battle log formatting, RNG
│   ├── AR/               # AR/Tabletop arena placement, gestures, visuals & opponent targeting
│   ├── Presentation/     # Living arena animator, HitFX sequencer, phase-gated audio, VFX pooling, mobile perf
│   ├── Net/              # Host-authoritative LAN & Unity Online Relay 1v1 multiplayer (`AAOH.Net`)
│   └── UI/               # SafeArea HUD, PreBattleSetupUI (+ Synergy), PlayerImpactFeedbackUI, TurnSequenceDirector & scene builder
├── Settings/             # Mobile URP pipeline/renderer configs (ARBackgroundRendererFeature enabled)
├── Shaders/              # Custom URP surface, vortex/flow FX, backdrop sky dome & pixel HitFX shaders
├── Tests/                # EditMode (68 tests) & PlayMode (26 tests) NUnit suites across Core/AR/UI/Audio/Net
└── MOBILE_BUILD_CHECKLIST.md
```

---

## Getting Started

1. **Open the Project** in **Unity `6000.6.0f1`** (ensure **Android Build Support + SDK/NDK/OpenJDK** or **iOS Build Support** modules are installed if building device players).
2. **Open the Main Scene:** [`Assets/_AAOH/Scenes/AAOH_Battle.unity`](Assets/_AAOH/Scenes/AAOH_Battle.unity).
3. **Press Play** in the Unity Editor:
   - Use **Pre-Battle Setup** to select Player/AI **Guild**, **Combat Path**, **Arena**, and **Turn-Based** or **Real-Time** mode, or launch immediately.
   - **Normal Mode (Default):** Stands inside the Player anchor facing the opponent across the full 3D colosseum.
   - **AR Mode Toggle:** Use the in-HUD AR mode switch to run with live XR camera passthrough / XR Simulation planes in Editor.
4. **Helpful Editor Menu Tools (`AAOH/...`):**
   - `AAOH > UI > Build Playable Battle UI & Scene` — Deterministically rebuilds the UI hierarchy, pools, XR rigs, and saves `AAOH_Battle.unity`.
   - `AAOH > Phase 1 > 1. Populate All Data Assets & Placeholders` / `2. Auto-Bind User Art Assets & Placeholders` / `3. Validate Phase 1 Data & Art`
   - `AAOH > AR > Configure URP & XR Simulation`
   - `AAOH > Phase 5 > Apply & Verify Mobile Build Checklist`

---

## Testing & Verification

Run automated tests via the Unity Test Runner window or Unity Batchmode (make sure no Unity Editor holds `Temp/UnityLockfile` when launching batchmode):

```powershell
# Run all EditMode tests (unfiltered)
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics `
  -projectPath "." -runTests -testPlatform EditMode `
  -testResults "Logs/EditModeResults.xml" -logFile "Logs/EditModeTests.log"

# Run all PlayMode tests (unfiltered)
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -nographics `
  -projectPath "." -runTests -testPlatform PlayMode `
  -testResults "Logs/PlayModeResults.xml" -logFile "Logs/PlayModeTests.log"
```

| Suite | Coverage | Latest Verified Status |
| :--- | :--- | :--- |
| **EditMode** (`Assets/_AAOH/Tests/Editor/`, `Tests/Net/`) | Canonical roster, Phase 1–5 specs, Guild Wizards, Combat math & AI, AR & Collider hygiene, HitFX stages, Impact Vignette, Synergy Badges, Audio mapping, UI chrome, Net determinism | **66 / 68 Passed** (`0` skipped; `2` pre-existing checks: missing external SFX originals folder & legacy `TempOpponentWizard.png` byte comparison) |
| **PlayMode** (`Assets/_AAOH/Tests/PlayMode/`, `Tests/Net/PlayMode/`) | End-to-end game loop, Turn Sequence Director failsafe & vignette clear, Radial cooldown HUD, AR/Tabletop stand-in, Phase-gated audio & voice cap, LAN & Online Relay loopback | **26 / 26 Passed** (`0` failed, `0` skipped) |

### Android APK Build & Device Install

The latest **Android ARM64 IL2CPP** build is output at [`Builds/Android/AAOH.apk`](Builds/Android/AAOH.apk) (`API 26+` min SDK, ARCore `6.6.2`). To deploy to an ADB-connected phone:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r "Builds/Android/AAOH.apk"
```

For full Android & iOS store configuration, URP settings, and SRP Batcher verification steps, see [MOBILE_BUILD_CHECKLIST.md](Assets/_AAOH/MOBILE_BUILD_CHECKLIST.md).

---

## Branches & Releases

- **`main`**: Active release combining single-player AI & synced 1v1 Online/LAN PvP (`AAOH.Net`), the 30-spell canonical roster, 10 living 3D colosseums, 5 bespoke pixel-art Guild Wizards, setup Guild × Arena synergy badges, first-person enemy hit feedback, retro HitFX, FireRed-style battle log, and full 44.1 kHz stereo audio.
- **`v1.1.0` / `v1.1.1`**: Historical milestone tags marking early multiplayer integration (`origin/feature/multiplayer`).

---

## Documentation & Attribution

- **Project Architecture & Master Spec:** [AGENTS.md](AGENTS.md)
- **Move Audio Mapping & Measurements:** [AUDIO_MAPPING.md](AUDIO_MAPPING.md)
- **Mobile URP & AR Build Guide:** [Assets/_AAOH/MOBILE_BUILD_CHECKLIST.md](Assets/_AAOH/MOBILE_BUILD_CHECKLIST.md)
- **UI Chrome, Spell & Utility Iconography:** Spell icons and dark-fantasy UI utility/crest glyphs (`water-splash`, `sunbeams`, `snowflake-1`, `frostfire`, `ice-spear`, `ice-spell-cast`, `steam`, `water-drop`, `paper-arrow`, `cog`, `radio-tower`) are sourced/adapted from **[Game-Icons.net](https://game-icons.net/)** (via Iconify) under the **Creative Commons Attribution 3.0 Unported (CC BY 3.0)** license, with contributions by **Lorc**, **Delapouite**, **Sbed**, and **Carl Olsen** (detailed asset attribution ledger in [AGENTS.md](AGENTS.md#6-art-asset-inventory--attribution-manifest)).
