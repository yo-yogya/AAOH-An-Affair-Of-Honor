# AAOH — Projectile, VFX & Attack Animation Technical Specification

> **Purpose:** Complete, shareable agent reference covering how projectiles, elemental orbs, particle bursts, impact reactions, textures, materials, shaders, audio triggers, and turn-based pixel HitFX animations currently work in **An Affair of Honor (AAOH)** (`Unity 6000.6.0f1`, URP `17.6.0`).  
> **Companion Docs:** [AGENTS.md](AGENTS.md) (architecture & combat rules) • [PROJECT_PROGRESS.md](PROJECT_PROGRESS.md) (living snapshot) • [AUDIO_MAPPING.md](AUDIO_MAPPING.md) (44.1 kHz move audio specs).

---

## 1. High-Level Routing & Mode Behavior

AAOH currently runs **two separate 3D projectile pool/flight systems** ([`ArenaVisualController`](Assets/_AAOH/Scripts/AR/ArenaVisualController.cs) and [`VFXPoolManager`](Assets/_AAOH/Scripts/Presentation/VFXPoolManager.cs)) plus a **2D logical-pixel Turn-Based attack system** ([`BattleHitFxCoordinator`](Assets/_AAOH/Scripts/UI/BattleHitFxCoordinator.cs) / [`BattleHitFxSequencer`](Assets/_AAOH/Scripts/Presentation/HitFx/BattleHitFxSequencer.cs)), coordinated by [`BattleTurnSequenceDirector`](Assets/_AAOH/Scripts/UI/BattleTurnSequenceDirector.cs).

| Combat Mode | Attacker & Cast Type | What Plays Visually | Code Path |
| :--- | :--- | :--- | :--- |
| **Turn-Based** (`CombatPacingMode.TurnBased`) | **Player** dealing damage or hitting shield (`Amount > 0` or `shieldBlocked > 0`) | **No 3D projectile is launched.** Plays the **3-stage 2D Pixel-Art HitFX** (`Strike -> Overlay -> Blink`), then spawns a stationary impact burst on the Opponent at blink start via `VFXPoolManager.PlayDeferredDamageImpact`. | `BattleTurnSequenceDirector` sets `DeferTurnBasedSpellVfxToSequencer = true` and `DeferTurnBasedVfxToDirector = true` -> `StepKind.PlayPlayerHitFxAndDrain` -> `BattleHitFxCoordinator.PlayHitSequenceForLog` |
| **Turn-Based** (`CombatPacingMode.TurnBased`) | **Opponent** attacking Player (or opposing non-damage cast `ActorId != TargetId`) | **3D Traveling Projectile Orb** from Opponent toward Player's camera (`0.45 s` arc), followed by `PlayDeferredDamageImpact` and `PlayerImpactFeedbackUI` (screen-edge vignette + `ArenaRoot` micro-recoil). | `BattleTurnSequenceDirector` -> `StepKind.PlayEnemyProjectileAndDrain` -> `ArenaVisualController.PlaySpellVisual` -> `TriggerHitImpactEffects` |
| **Turn-Based / Real-Time** | **Self-cast** (`ActorId == TargetId`, e.g., `BLUFF`, `FIRE_CLOAK`, `SPROUT`, `BAPTISE`) | **No traveling projectile.** Self-target checks early-return; Heal (`VFX_Heal_Burst`) and Status (`VFX_Status_Pulse`) bursts trigger separately where applicable. | `BattleTurnSequenceDirector` (`ActorId != TargetId` guard); `ArenaVisualController` & `VFXPoolManager` (`caster == Opponent && target == Opponent` guard) |
| **Real-Time** (`CombatPacingMode.RealTime`) | Either combatant casting on opposing side | Auto-launch deferral flags are inactive, so **both** `ArenaVisualController.HandleSpellCast` and `VFXPoolManager.HandleSpellCast` subscribe to `CombatManager.OnSpellCast` and launch pooled 3D projectiles simultaneously, plus `VFXPoolManager` plays `DamageDealt`, `HealApplied`, `StatusApplied`, and `StatusTicked` bursts. | `ArenaVisualController.HandleSpellCast` & `VFXPoolManager.HandleSpellCast` |

---

## 2. Images, Textures, Meshes, Materials & Shaders

### 2.1 Static Bitmap Image (Sole Projectile Texture Asset)
- **File:** [`Assets/_AAOH/Prefabs/VFX/Textures/Tex_ParticleGlow.png`](Assets/_AAOH/Prefabs/VFX/Textures/Tex_ParticleGlow.png)
- **Dimensions & Import Settings:** `64 × 64` px, `RGBA32`, `alphaIsTransparency = true`, `mipmapEnabled = false`, `FilterMode.Bilinear` (`filterMode: 1`), `TextureWrapMode.Clamp`, `maxTextureSize = 2048`.
- **Visual Characteristics:** Generated procedurally in [`AAOHVfxAndTerrainBuilder.EnsureParticleGlowTexture`](Assets/_AAOH/Scripts/Presentation/Editor/AAOHVfxAndTerrainBuilder.cs#L253-L290). Pure white RGB `(1, 1, 1)` with a smooth Gaussian radial falloff alpha:
  $$\alpha(r^2) = \operatorname{Clamp}_{0..1}\!\left(e^{-4.2 r^2} \cdot \left(1 - \operatorname{Clamp}_{0..1}(r^2)\right)\right)$$
- **No static 2D projectile sprite sheets exist on disk.** All 2D pixel-art bolts, fireballs, streams, and light beams are drawn programmatically per frame into the runtime pixel buffer (`Tex_AAOH_HitFxLogicalCanvas`).

### 2.2 Runtime-Generated Image Buffers
| Buffer Name | Resolution & Format | Filter / Wrap | Overlay Layer & Purpose | Source |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerImpactVignetteTex` | `128 × 128` px `RGBA32` (`linear: false`, `DontSave`) | `Bilinear` / `Clamp` | `PlayerImpactVignetteCanvas` (`ScreenSpaceOverlay`, `sortingOrder = 9`, non-raycast). Transparent interior (`edgeMetric <= 0.48`), outer perimeter ramp `Pow((edgeMetric - 0.48) / 0.52, 1.75)` tinted by incoming spell element. | [`PlayerImpactFeedbackUI.cs`](Assets/_AAOH/Scripts/UI/PlayerImpactFeedbackUI.cs#L385-L418) |
| `Tex_AAOH_HitFxLogicalCanvas` | Default `320 × 160` px `RGBA32` (`logicalShortAxisPx = 160`, clamped `[64..640]`) | `Point` (nearest-neighbor) / `Clamp` | `ScreenSpaceOverlay` (`sortingOrder = 5`, under HUD). Rasterizes procedural pixel-art projectiles, particles, arcs, beams, and bursts at `15 Hz` without heap allocations after init. | [`HitFxPixelCanvas.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/HitFxPixelCanvas.cs) |

### 2.3 Meshes, Materials & Shaders
| Asset | Type / Shader | Render Queue / Surface / Blend | Key Properties |
| :--- | :--- | :--- | :--- |
| [`Assets/_AAOH/Prefabs/SpellProjectile_FallbackVFX.prefab`](Assets/_AAOH/Prefabs/SpellProjectile_FallbackVFX.prefab) | Unity built-in `Sphere` mesh (`0.22 × 0.22 × 0.22`, no collider) + default URP Lit material | Standard Opaque, `CastShadows: 1`, `ReceiveShadows: 1` | Emergency fallback in [`AAOHBattleSceneBuilder.cs`](Assets/_AAOH/Scripts/UI/Editor/AAOHBattleSceneBuilder.cs#L259) only when `VFX_Element_Fire.prefab` is null. |
| [`Assets/_AAOH/Prefabs/VFX/Materials/Mat_AAOH_VfxCore.mat`](Assets/_AAOH/Prefabs/VFX/Materials/Mat_AAOH_VfxCore.mat) | `Universal Render Pipeline/Unlit` (fallback `Unlit/Color`) | Opaque (`_Surface = 0`, `_ZWrite = 1`, `_Cull = 2`), `RenderQueue = -1` | `_BaseColor = (1, 1, 1, 1)`, `enableInstancing = true`. Supports `MaterialPropertyBlock` overrides (`_BaseColor`, `_Color`). Used on `CoreOrb` child sphere in all 5 `VFX_Element_*` prefabs. |
| [`Assets/_AAOH/Prefabs/VFX/Materials/Mat_AAOH_ParticleGlow.mat`](Assets/_AAOH/Prefabs/VFX/Materials/Mat_AAOH_ParticleGlow.mat) | `Universal Render Pipeline/Particles/Unlit` (fallback `Particles/Standard Unlit`) | Transparent Additive (`_Surface = 1`, `_Blend = 2`, `SrcAlpha` / `One`, `_ZWrite = 0`), `renderQueue = 3000`, `DepthOnly` & `SHADOWCASTER` disabled | `_BaseMap = Tex_ParticleGlow.png`. Used by `Particles` child on all 5 `VFX_Element_*` prefabs and all 5 burst prefabs. |
| [`Assets/_AAOH/Shaders/AAOH_HitFxSprite.shader`](Assets/_AAOH/Shaders/AAOH_HitFxSprite.shader) & [`AAOH_HitFxBackdrop.shader`](Assets/_AAOH/Shaders/AAOH_HitFxBackdrop.shader) | Custom URP HitFX shaders | — | Drives defender opponent sprite outline, squash, tint/pseudocolour, rainbow hotspots, horizontal glitch slicing, negative flash, wavy horizontal bands, and SuperHeavy blackout backdrop. |

---

## 3. Complete Prefab Catalog & 30-Spell Assignment

All 10 VFX prefabs are built deterministically by [`AAOHVfxAndTerrainBuilder.cs`](Assets/_AAOH/Scripts/Presentation/Editor/AAOHVfxAndTerrainBuilder.cs) with `shadowCastingMode = Off`, `receiveShadows = false`, `lightProbeUsage = Off`, and `reflectionProbeUsage = Off`.

### 3.1 Five Elemental Traveling Projectile Prefabs
Each prefab has:
1. **`CoreOrb`** — Collider-free `PrimitiveType.Sphere` with `Mat_AAOH_VfxCore.mat` (solid white unlit sphere; `Scale` below).
2. **`Particles`** — World-space Billboard `ParticleSystem` with `Mat_AAOH_ParticleGlow.mat`:
   - `duration = 0.7 s`, `loop = true`, `playOnAwake = true`, `startLifetime = 0.35 s`
   - `emission.rateOverTime = 24`, `shape = Sphere` (`radius = 0.12`)
   - `startColor = MinMaxGradient(primaryColor, secondaryColor)`
   - `colorOverLifetime`: color key `primaryColor (0%) -> secondaryColor (70%..100%)`, alpha key `0.95 (0%) -> 0.75 (50%) -> 0.00 (100%)`.

| Prefab (`Assets/_AAOH/Prefabs/VFX/`) | Primary Color (RGBA) | Secondary Color (RGBA) | `CoreOrb` Scale | `maxParticles` | `burstSpeed` | `particleSize` | `gravity` | Bound Spells (`Spell_*.asset` -> `vfxPrefab`) |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `VFX_Element_Fire.prefab` | `(1.00, 0.36, 0.08, 1)` | `(1.00, 0.78, 0.22, 1)` | `0.20` | `24` | `1.4` | `0.22` | `-0.35` | `BURN_LIFE`, `FIREBALL`, `FIRE_CLOAK`, `FLAME_LEGION`, `GROUND_FALL`, `ROYAL_INFERNO`, `VOLCANIC_ASTEROID` |
| `VFX_Element_WaterIce.prefab` | `(0.14, 0.76, 1.00, 1)` | `(0.84, 0.96, 1.00, 1)` | `0.20` | `24` | `1.2` | `0.20` | `+0.15` | `AQUA_IMPACT`, `AURORA_BEAM`, `BLIZZARD`, `FROZEN_HEAT`, `FROZEN_WOOD`, `QUICK_FREEZE`, `STEAM`, `SURF` |
| `VFX_Element_ElectricWind.prefab` | `(0.28, 0.94, 1.00, 1)` | `(0.70, 0.45, 1.00, 1)` | `0.18` | `24` | `2.3` | `0.16` | `0.00` | `ELECTRIC_BULLET`, `ELECTRO_SWAMP`, `GUST`, `HEAL_LIGHTNING`, `LIGHTNING`, `VOLT_WAVE` |
| `VFX_Element_Holy.prefab` | `(1.00, 0.86, 0.35, 1)` | `(0.95, 1.00, 0.85, 1)` | `0.21` | `20` | `0.9` | `0.21` | `-0.25` | `BAPTISE`, `DEATH_LIGHT`, `FLASHING_LIGHT`, `SOLAR_BEAM`, `SPROUT` |
| `VFX_Element_DarkGambit.prefab` | `(0.62, 0.24, 0.96, 1)` | `(0.96, 0.22, 0.56, 1)` | `0.19` | `22` | `1.3` | `0.20` | `-0.10` | `BLIND`, `BLUFF`, `STRUGGLE`, `SUFFOCATING_GAS` |

### 3.2 Five Stationary Event Burst VFX Prefabs (`VFXPoolManager`)
Common settings: single `ParticleSystem` on root with `Mat_AAOH_ParticleGlow.mat`, `duration = 0.65 s`, `loop = false`, `playOnAwake = true`, `startLifetime = 0.45 s`, `simulationSpace = Local`, single emission burst at `t = 0`, `Sphere` emitter shape, and constant `velocityOverLifetime.y` upward bias.

| Prefab (`Assets/_AAOH/Prefabs/VFX/`) | Base Color (RGBA) | Burst Count | Speed | Size | Radius | Upward Bias | Trigger & MPB Tint Behavior |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `VFX_Impact_Standard.prefab` | `(1.00, 0.65, 0.30, 1)` | `16` | `2.2` | `0.22` | `0.08` | `0.25` | Damage on Opponent (`!isCritical`); tinted by `sourceSpell.AccentColor` |
| `VFX_Impact_Critical.prefab` | `(1.00, 0.90, 0.25, 1)` | `24` | `3.1` | `0.30` | `0.14` | `0.25` | Damage on Opponent (`isCritical`); tinted by `sourceSpell.AccentColor` |
| `VFX_Shield_Block.prefab` | `(0.96, 0.54, 0.16, 1)` | `18` | `1.5` | `0.26` | `0.38` | `0.25` | Non-Player defender with `shieldAbsorbed > 0` |
| `VFX_Heal_Burst.prefab` | `(0.28, 0.95, 0.52, 1)` | `18` | `1.1` | `0.22` | `0.32` | `1.10` | `HealApplied` (`healAmount > 0`); tinted `(0.28, 0.92, 0.52, 1)` |
| `VFX_Status_Pulse.prefab` | `(0.45, 0.85, 1.00, 1)` | `14` | `0.9` | `0.18` | `0.28` | `0.60` | `StatusApplied` / `StatusTicked` (`duration = 0.7 s` on tick); tinted by `StatusEffectSO.BadgeColor` |

---

## 4. Trajectories, Spawn Anchors & Timing

### 4.1 Flight Math & Lifetimes
Both 3D projectile managers advance instances in `Update()` using linear interpolation plus a vertical half-sine parabolic arc (no rigidbodies, no rotation spin, no scale tween, no homing steering):

| Characteristic | `ArenaVisualController` ([ArenaVisualController.cs](Assets/_AAOH/Scripts/AR/ArenaVisualController.cs)) | `VFXPoolManager` ([VFXPoolManager.cs](Assets/_AAOH/Scripts/Presentation/VFXPoolManager.cs)) |
| :--- | :--- | :--- |
| **Position Formula** | `Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f` | `Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f` |
| **Travel Duration** | `projectileTravelSeconds = 0.45 s` (clamped `>= 0.05 s`) | `projectileFlightSeconds = 0.40 s` (clamped `>= 0.05 s`) |
| **Arc Peak Height** | `anchorArcHeightMeters = 0.35 m` | Hardcoded `0.25 m` |
| **Lifetime (`Target == Opponent`)** | `0.45 + 0.65 (impactLingerSeconds) = 1.10 s` | `Mathf.Max(flight + 0.35f, defaultVfxDurationSeconds)` (`1.25 s`) |
| **Lifetime (`Target == Player`)** | `0.45 + 0.15 = 0.60 s` | `0.40 + 0.15 = 0.55 s` |
| **Arrival Detection** | Time-based (`travelT >= 1f`): calls `opponentHitbox.NotifyHit(endPos, Vector3.back, "ARENA_VFX")` when `Target == Opponent` | Time-based pooling return at `Elapsed >= TotalLifetime` (`PlayDeferredDamageImpact` is invoked separately by `BattleTurnSequenceDirector` or `HandleDamageDealt`) |
| **Tint Override** | None (`RentVfx` leaves prefab materials intact) | Only applies `MaterialPropertyBlock` tint (`SpellSO.AccentColor`) if using the generic fallback prefab (not custom/elemental prefabs) |

### 4.2 Scene Anchor Coordinates & Target Offsets
Configured by [`AAOHBattleSceneBuilder`](Assets/_AAOH/Scripts/UI/Editor/AAOHBattleSceneBuilder.cs#L170-L202):
- **`PlayerAnchor`:** Local `(0, 0.005, -1.28)` under `ArenaRoot`; VFX spawn offset adds `+0.85 m` Y (`(0, 0.855, -1.28)` fallback world origin). Adjusted along Z by `CombatPathSO.ArenaAnchorDepthOffset` in `ApplyPathOffsets`.
- **`OpponentAnchor`:** Local `(0, 0.005, +1.14)` rotated `(0, 180, 0)` under `ArenaRoot`.
  - `ArenaVisualController` uses `OpponentHitbox.GetWorldBounds().center` when targeting/launching from Opponent (falling back to `opponentAnchor.position + Vector3.up * 0.85f`).
  - `VFXPoolManager` uses `opponentAnchor.position + anchorHeightOffset` (`(0, 0.85, 0)`).
- **Incoming Player Target (`Target == Player`):** Both systems aim directly toward `Camera.main` rather than ground level:
  $$\text{targetPos} = \text{cam.position} + 0.55 \cdot \text{cam.forward} - 0.14 \cdot \text{cam.up}$$
- **Miss Offsets (`didMiss == true`):**
  - Target = Player (with `Camera.main`): `+0.36 * cam.right + 0.14 * cam.up`
  - Target = Opponent (or camera missing): `+(0.45, 0.25, 0)` world offset

---

## 5. Impact Reactions, Vignette & Micro-Recoil

### 5.1 Hitbox Integration ([`OpponentHitbox.cs`](Assets/_AAOH/Scripts/AR/Targeting/OpponentHitbox.cs))
- Requires a trigger `BoxCollider` driven by an `OpponentTrackingSourceBehaviour` (`SpriteOpponentStandInSource` in Tabletop/Stand-In AR mode or `RealTimePersonDetectionBridge`).
- Exposes `TryScreenRaycast(...)` and `NotifyHit(worldPoint, hitNormal, sourceTag)` (invoked by `ArenaVisualController` at `travelT >= 1f` with tag `"ARENA_VFX"`). Projectile flight does **not** use physics trigger sweeps (`OnTriggerEnter`).

### 5.2 First-Person Player Impact Feedback ([`PlayerImpactFeedbackUI.cs`](Assets/_AAOH/Scripts/UI/PlayerImpactFeedbackUI.cs))
Invoked by `BattleTurnSequenceDirector.TriggerHitImpactEffects` after Opponent projectile arrival (`DamageAmount > 0 || ShieldAbsorbed > 0`):
- **Vignette Animation:** `12%` linear attack rise into `Pow(1 - (t - 0.12) / 0.88, 1.8)` tail decay over `0.34 s` (`0.44 s` crit).
  - **Alpha Peaks:** `0.62` standard, `0.44` full shield block (`damageAmount <= 0 && shieldAbsorbed > 0`), `Min(0.82, 0.62 * 1.24)` crit; capped at `0.24` when `ReduceFlashing` is active.
  - **Element Colors:** Shield Block `(0.32, 0.86, 1.00)`, Fire/Earth `(1.00, 0.32, 0.12)`, Water/Ice `(0.24, 0.74, 1.00)`, Electric/Wind `(0.76, 0.42, 1.00)`, Light/Grass `(1.00, 0.84, 0.36)`, Dark `(0.68, 0.16, 0.86)`.
- **AR-Safe Micro-Recoil:** Moves `ArenaRoot` via additive delta cancellation (`(arenaRoot.position - _lastAppliedRecoilWorld) + desiredDelta`) so AR camera tracking is never overwritten. Duration `0.22 s` (`×1.18` crit), `maxRecoilMeters = 0.030 m` (`×1.45` crit, `×0.55` shield block, disabled when `ReduceFlashing` is active):
  - `lateral = sin(28t + phase) * amp * (1 - t)^2`
  - `depthPush = -sin(PI * t) * amp * 0.72 * (1 - t)^2`
  - `vertical = sin(20t + 0.7) * amp * 0.35 * (1 - t)^2`

---

## 6. Turn-Based Player Pixel-Art Animations (`BattleHitFxSequencer`)

When the Player deals damage or strikes a shield in Turn-Based mode, the game substitutes procedural `15 Hz` pixel animations (`BattleHitFxConfig.asset`, [BattleHitFxConfigSO.cs](file:///c:/second/rough/aaoh/Assets/_AAOH/Scripts/Data/BattleHitFxConfigSO.cs)) across `Stage 1 Strike -> Stage 2 Overlay -> Stage 3 Blink` (`maxDtMs = 50 ms`, `maxParticles = 150`, `worldMetersPerLogicalPixel = 0.028`):

- **Heavy Detection:** Triggered when `DamageClass == SuperHeavy`, `BaseDamage >= 200`, or `damageDealt >= 30%` of defender max HP (`Solar Beam`, `Death Light`, `Volcanic Asteroid`, `Royal Inferno`). Forces `heavyOverlayMs = 4000 ms`, `×1.5` particle spawn rate, `5 px` shake, white outline (`#F8F8D8`), blackout scanlines, and Stage 3 glitch frames.

| Element Profile | Stage 1 Strike (`Duration` & Visual) | Stage 2 Overlay (`Duration` & Visual) | Shake (`Normal / Heavy`) | Implementation |
| :--- | :--- | :--- | :---: | :--- |
| **Fire** (`Fire`, `Earth`, `Ground`) | `3000 ms` — spiraling embers -> arcing pixel fireball (`FlameTeardrop`, `size 3..5 px`, `vy = 22`) -> edge swell | `3000 ms` — burst ring + 3–4 horizontal left->right flame streak lanes (`30/s` base), `±1 px` heat shimmer, `~2.5 Hz` orange tint | `2 px` / `5 px` (`15 Hz`) | [`FireHitFxEffect.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/Effects/FireHitFxEffect.cs) |
| **Water** (`Water`, `Ice`) | `3000 ms` — orbiting diamond droplets -> 12-droplet sine stream -> edge bunch-up | `3000 ms` — 12-droplet splash + 2-row crown, 3 diamond-scatter/shard waves (`0.0 / 0.9 / 1.8 s`), `1 px` drips, `-2 px` sprite squash | `1 px` / `5 px` | [`WaterHitFxEffect.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/Effects/WaterHitFxEffect.cs) |
| **Lightning** (`Electric`, `Lightning`, `Wind`) | `2000 ms` — backdrop `-20%` dip + `2 px` charge sparks -> 3 stepped `3 px` top-down bolts -> landing flare | `3000 ms` — 2–3 zig-zag crackling arcs (rerolled every 3 ticks), 3 rainbow hotspot flashes (`0.4 / 1.3 / 2.2 s` at `12 Hz`), `+15%` backdrop pulse | `2 px` / `5 px` (`20 Hz`) | [`LightningHitFxEffect.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/Effects/LightningHitFxEffect.cs) |
| **Light** (`Light`, `Grass`) | `3000 ms` — growing white+gold orb + 4-pt sparkle -> straight ease-in beam shoot (`3-tick` fade) -> flare | `3000 ms` — 3 concentric rings + 8 burst rays, 3 whiteout pulses (`0.0 / 0.8 / 1.6 s`, `2 ticks`), 10–12 rotating rays (`15° / 4 ticks`), `<= +30%` lift | `1 px` / `5 px` (`12 Hz`) | [`LightHitFxEffect.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/Effects/LightHitFxEffect.cs) |
| **Normal** (`Dark`, `Null`) | `2000 ms` — 3-step attacker lunge + dust (or converging 8-point white charge particles) | `2000 ms` — triple 8-point white burst star (`100% / 70% / 45%`), debris, white flash | `3 px` / `5 px` | [`NormalHitFxEffect.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/Effects/NormalHitFxEffect.cs) |
| **Stage 3 Blink** | — | `2000 ms` — `60 ms` off / `60 ms` on visibility strobe; Heavy adds 1–3 horizontal glitch slices (`2–6 px` tall, `30%` chance) & negative frames (`10%`, max 2 consecutive). `ReduceFlashing` converts strobe to smooth `2 Hz` alpha oscillation (`1.0 -> 0.3 -> 1.0`). | `3 px` whole-battlefield shake if Player is defender | [`HitBlinkController.cs`](Assets/_AAOH/Scripts/Presentation/HitFx/HitBlinkController.cs) |

---

## 7. Audio Trigger Integration (`BattleMoveAudioDirector`)

Configured in [`AAOHBattleMoveAudioTableBuilder.cs`](Assets/_AAOH/Scripts/Presentation/Editor/AAOHBattleMoveAudioTableBuilder.cs) and gated by [`BattleMoveAudioDirector.cs`](Assets/_AAOH/Scripts/Presentation/BattleMoveAudioDirector.cs):
- **Turn-Based Opponent Projectile Launch:** `BattleTurnSequenceDirector` enters the animation phase for `projSec` (`0.45 s`), triggers `BattleSoundVisualBeat.EnemyProjectile`, and exits (`ExitAnimationPhase(0.05f)`) upon arrival.
- **Covered Spells (`20` of `30`):**
  - **Plasma (`6/6`):** `ELECTRIC_BULLET` (`SFX_Pla_ZapBright_Short`), `GUST` (`SFX_Pla_WindWhip`), `HEAL_LIGHTNING` (`SFX_Pla_HealSparkCharge`), `ELECTRO_SWAMP` (`SFX_Pla_StrikeLow`), `VOLT_WAVE` (`SFX_Pla_StrikeMed`), `LIGHTNING` (`SFX_Pla_ThunderSnapShort`). All 6 also bind `BattleSoundVisualBeat.RealTimeCast`.
  - **Magma (`6/7`):** `FIREBALL` (`SFX_Mag_ProjectileFire1`), `GROUND_FALL` (`SFX_Mag_ProjectileEarth`), `BURN_LIFE` (`SFX_Mag_ProjectileFire2`), `FLAME_LEGION` (`SFX_Mag_ProjectileFire1`), `VOLCANIC_ASTEROID` (`SFX_Mag_ProjectileEarth`), `ROYAL_INFERNO` (`SFX_Mag_ProjectileFire2`). All 6 also bind `RealTimeCast`.
  - **Aqua (`8/8`):** `QUICK_FREEZE` (`SFX_Aqu_SplashSnapIce`), `AQUA_IMPACT` (`SFX_Aqu_ProjectileSplash`), `AURORA_BEAM` (`SFX_Aqu_IceSparkleShort` / `SplashSnapIce`), `FROZEN_WOOD` (`SFX_Aqu_ProjectileHeavy`), `STEAM` (`SFX_Aqu_SteamScaldShort`), `FROZEN_HEAT` (`SFX_Aqu_ProjectileSteam`), `SURF` (`SFX_Aqu_ProjectileHeavy`), `BLIZZARD` (`SFX_Aqu_ProjectileBlizzard`). All 8 also bind `RealTimeCast`.
- **Silent / Excluded (`10` of `30`):** `FIRE_CLOAK` (`Magma` self-shield) and all `GAMBIT` (`4`) and `HOLY_TRINITY` (`5`) moves have no BattleFX/projectile entries in `BattleMoveAudioTable.asset`.

---

## 8. Pooling, Performance & Known Architectural Notes

- **Zero-GC Pooling:**
  - `VFXPoolManager` pre-warms `2` instances per slot across its `11` prefab fields plus every `SpellDatabaseSO` prefab (`Awake -> PrewarmDefaults`), caching `Renderer[]`, `ParticleSystem[]`, and `TrailRenderer[]` at instantiation, resetting trails (`Clear()`) and restarting emitters cleanly on rent.
  - `ArenaVisualController` uses a separate `Dictionary<GameObject, Queue<GameObject>>` (`_vfxPool`) and `_activeVfx` list (`capacity = 8`), instantiated on demand.
- **Current Architectural Caveats / Improvement Targets for Agents:**
  1. **Duplicate Projectile Pools & Flight Params:** `ArenaVisualController` (`0.45 s` flight, `0.35 m` arc, no `CoreOrb` tinting) and `VFXPoolManager` (`0.40 s` flight, `0.25 m` arc, `prewarmCountPerPrefab = 2`) duplicate traveling-orb logic and both listen to `OnSpellCast` in `RealTime` mode.
  2. **Shared Uniform Sphere Visual:** All 30 spells currently resolve to just 5 `CoreOrb + Tex_ParticleGlow` prefabs (one per `ElementalVisualFamily`), with no `TrailRenderer`, directional elongation/rotation, or spell-specific projectile silhouette/sprite.
  3. **Time-Only Hit Detection:** Projectiles ignore physics collision bounds and simply trigger arrival when `travelT >= 1f`, using identical timing regardless of distance between Player and Opponent (`CombatPathSO.ArenaAnchorDepthOffset`).
  4. **Audio Gaps:** `GAMBIT` (`4` moves), `HOLY_TRINITY` (`5` moves), and `FIRE_CLOAK` have no projectile or Strike/Overlay audio cues.
