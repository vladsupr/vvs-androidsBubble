# Design

## Context

- **Core:**
  - `Target` is an immutable point (X, Y) with a lifetime. It shrinks from `BaseRadius` to `MinRadiusFactor` and
    expires as a miss that costs a life.
  - `TapPopGame.Tick` ages targets, expires them and spawns on a level-driven interval. `TryTap` pops the newest
    target under the finger.
  - Every happening is published as a `GameEvent` (Kind, Time, Target). `AccoladeSystem` listens there, and
    `TargetExpired` resets the streak.
  - Levels count `TargetPopped`.
- **Play area:** about 9 × 12 world units. A normal bubble's radius is 0.9. `GameConfig.MaxTargets` = 8.
- **Runtime:**
  - `TargetViews` pools 3D spheres with googly eyes that look at the last tap (`LookAt`).
  - `Effects` (shatter, deflate), `CameraRig.Shake`, `ComicPopups`, `ProceduralSfx` and `AccoladePresenter` already
    exist.
  - The UI is built in code, sprites are procedural, and `IKeyValueStore` handles persistence.
- **Project rules:**
  - Core has no UnityEngine and needs EditMode tests.
  - No mutable static state.
  - No per-frame allocations.
  - Gameplay events go on `TapPopGame.Event`.
  - Third-party audio must be CC0.

## Goals / Non-Goals

**Goals:**
- All evil rules in Core, data-driven, composable, deterministic under `IRandom`, and unit-tested per behavior and
  per type.
- Adding a type = one definition (+ optionally one behavior class registered by id).
- Normal gameplay untouched when disabled, including the random sequence.
- Evil-looking, readable placeholders that real art and clips can replace by key.

**Non-Goals:**
- No movement for normal bubbles, no change to their lifetime, size or spawning.
- No real art or recorded voices. Placeholders only, swappable later.
- No JSON or remote config loader yet. Definitions are plain C# data objects, shaped so a loader can fill them
  later.
- No new accolade phrases for evil kills. They can be added later as an `IAccoladeRule` on the new events.

## Decisions

### 1. Evil state lives on `Target`, logic lives in `Game.Core.Evil`
`Target` gains:
- mutable `X`, `Y` (set internally)
- `Velocity`
- `HitPoints`
- `IsEvil`
- an `Evil` reference (`EvilBubbleState`): definition, current speed, behavior instances, flags (`Phased`,
  `InvincibleUntil`, `Escaping`) and a small per-bubble timer table

Normal targets keep `Evil == null` and their old shrinking and expiry. Evil targets set `MinRadiusFactor = 1`, so
they never shrink, and get their lifetime from the definition.

*Alternative considered:* a separate evil list. It would duplicate hit-testing, rendering sync, area effects and
possession (which converts a normal bubble in place).

### 2. Definitions, behavior specs and the registry
- `EvilBubbleDefinition` is plain data:
  - Id, Name, Hint, Size, HitPoints, BaseSpeed, MaxSpeed, Points, UnlockLevel, SpawnWeight, Lifetime
  - SpawnZone (Bottom / Anywhere / Middle), ImmuneToAreaEffects, VisualKey, AudioKey, PopText
  - `BehaviorSpec[] Behaviors`, where a `BehaviorSpec` is an id plus named float parameters
- `EvilBubbleRegistry` maps definition ids to definitions, and behavior ids to factories
  `Func<BehaviorSpec, IEvilBehavior>`.
- `EvilBubbleRegistry.CreateDefault(config)` registers the built-in behaviors and the definitions from
  `config.Evil.Types`.
- Validation runs at start-up and throws, naming the type and behavior, for:
  - unknown behavior or definition ids
  - non-positive size, HP or speed
  - a missing required parameter
- Default definitions live in `EvilBubbleDefaults.cs` as data (like the accolade ladder in `GameConfig`), with a
  doc block on how to add a type. The README links to it.

### 3. Behavior hooks (composition)
`IEvilBehavior` is a marker. A behavior implements any of:
- `IMovementBehavior.Update(EvilBubbleState, ref Vector2 velocity, float dt)`, where movements combine:
  - a base heading (Rise / Drift / Hover)
  - plus modifiers (Jitter / SineWave / Wobble / AvoidPointer / Dash)
- `IOnHitBehavior.OnHit(ctx, state)`, after HP is reduced, when the bubble survives
- `IOnPopBehavior.OnPop(ctx, state)`
- `IOnEscapeBehavior.OnEscape(ctx, state)`
- `ITimedBehavior.Update(ctx, state, dt)`, for periodic effects
- `IOnPlayerMissBehavior.OnPlayerMiss(ctx, state)`

A behavior instance is created per bubble at spawn, so it may hold per-bubble state such as timers. That is a few
small allocations per evil spawn (at most ~1/s). Nothing is allocated per frame.

Built-in behaviors and their parameters:

| Hook | Behavior | Parameters |
|---|---|---|
| Movement | `rise` | (uses the definition speed) |
| Movement | `drift` | `bounce` |
| Movement | `hover` | `marginFraction` |
| Movement | `jitter` | `intervalMin` 0.3, `intervalMax` 0.6, `maxAngle` 60, `cue` giggle |
| Movement | `sine` | `amplitudeFraction` 0.15 of width, `period` 2 |
| Movement | `wobble` | `amplitude`, `frequency` |
| Movement | `avoidPointer` | `distanceFraction` 0.25 of width |
| Movement | `dash` | `interval` 2.5, `rageInterval` 1.5, `speed` 2.2, `duration` 0.4, `warning` 0.3, `rageBelowHp` 3, `rageBaseSpeed` 1.5 |
| Movement | `stopAtTop` | |
| Timed | `phase` | `visible` 1.5, `hidden` 1.0, `alpha` 0.2 |
| Timed | `possess` | `interval` 5, `into` imp |
| On-hit | `crack` | |
| On-hit | `teleport` | `minDistanceFraction` 0.3 of height, `flash` 0.3, `invincible` 2 |
| On-hit | `fireRing` | `radiusFactor` 2, `normalOnly` 1, `awardPoints` 0 |
| On-hit | `summonAtHp` | `hp1` 4, `hp2` 2, `count` 2, `into` imp |
| On-pop | `split` | `min` 2, `max` 3, `into` miniHydra |
| On-pop | `areaExplosion` | `radiusFactor` 1.5, `awardPoints` 1 |
| On-pop | `slowMotion` | `duration` 3, `scale` 0.3 |
| On-escape | `stealPoints` | `amount` 50 |
| On-escape | `loseLife` | `count` 1, `shake` |
| On-escape | `stealScorePercent` | `percent` 10 |
| On-player-miss | `speedUpOnMiss` | `step` 0.2 |

The bubble's maximum speed caps `speedUpOnMiss`. The Hellbomb countdown is the definition lifetime (4 s) plus
`loseLife` on escape. `stopAtTop` keeps it from leaving before then. String parameters (`into`, `cue`) are a small
`Strings` map on `BehaviorSpec`, so float parameters stay tunable.

### 4. The context interface decouples effects
Behaviors act only through `IEvilContext`, which `TapPopGame` implements:
- `AddScore(delta, source)` (clamped at 0) and `LoseLife(source)`
- `PopTarget(t, awardPoints)` and `DestroyTarget(t)`
- `SpawnEvil(id, x, y, ignoreLimits)` and `ConvertToEvil(target, id)`
- `TargetsInRadius(...)`, `LastTapPosition`, `PlayAreaWidth` / `PlayAreaHeight`, `Random`
- `SetTargetTimeScale(scale, seconds)`
- `Cue(kind, source)`: presentation hints such as giggle, whisper, teleport, fireRing, explosion, dashWarning, laugh
  and announce

Every effect is published on `TapPopGame.Event`. `GameEvent` gains `int Value` (score delta, HP and so on) and an
`EvilCue Cue`, both value types, so events still don't allocate. Runtime listens and draws popups, shakes and sounds.
That covers the brief's `onScoreChange` / `onLifeLost` / `onPopupText` / `onScreenShake` hooks without Core knowing
about UI.

New `GameEventKind`s:
- `TargetHit`
- `EvilEscaped`
- `TargetDestroyed`
- `ScoreChanged`
- `LifeLost`
- `TapMissed`
- `EvilAnnounced`
- `EvilCue`

The existing `TargetPopped` / `TargetExpired` stay, and `TargetExpired` remains normal-only, so the streak rule needs
no change.

### 5. Spawning and limits: `EvilBubbleSpawner`
`TapPopGame.Spawn()` asks the spawner first. If evil is disabled, or nothing is unlocked at this level, it returns
"normal" **without drawing a random number**, so the random sequence before level 3 and with evil disabled is
identical to today (asserted by a test). Otherwise it:
1. draws once for the 27% share
2. builds the eligible list: unlocked (with the one-new-type-per-3-levels gate computed from sorted unlock levels),
   weight > 0, and within the on-screen and exclusivity limits, with a pending Lucifer counted as present
3. draws a weighted pick, normalised over that list

Spawn position by zone:
- Bottom: lower 25% of the area
- Middle: 30–70% of the height
- Anywhere: same as normal

The Lucifer announcement is a pending spawn with a 2 s timer held by the spawner. It also publishes `EvilAnnounced`.

### 6. Taps, hits and misses
`TryTap` walks the targets newest-first:
- a phased evil target is skipped (pass-through)
- an invincible one absorbs the tap (stop, no event)
- a normal target pops, worth 10 points
- an evil target takes a hit (HP − 1):
  - at 0 HP it pops: points, on-pop behaviors, `TargetPopped`
  - otherwise it publishes `TargetHit` and runs its on-hit behaviors

If nothing is hit or absorbed, `TapMissed` is published and the on-player-miss behaviors run. `LastTapPosition` is
recorded for every tap (it drives avoidPointer and the Watcher's pupil).

### 7. Area effects without recursion bugs
`PopTarget` and `DestroyTarget` mark targets as removed and queue on-pop effects. They run after the current
behavior call, from a queue processed until empty. A Hellbomb blast can then chain into another Hellbomb without
re-entrancy and without modifying the list while iterating it. Lucifer has `ImmuneToAreaEffects`.

### 8. Slow motion
`TapPopGame.TargetTimeScale` (1 normally) multiplies the `dt` used for target aging, movement and evil timers. It
does not affect the spawn timer or play time. `slowMotion` sets it to 0.3 for 3 s of real play time. The pause
screen still freezes everything through `Time.timeScale`.

### 9. Scoring and migration
- `GameConfig.PointsPerPop` changes to 10.
- `HighScoreService` reads `score_scale_version`. If it is below 2, it multiplies every stored score by 10, then
  writes version 2 and persists.
- Existing tests are updated for 10-point pops, with new tests for the migration.

### 10. Runtime presentation
- **`EvilBubbleViews`:** a pool keyed by `VisualKey`. `TargetViews` skips evil targets. Each view is:
  - a dark sphere (`MaterialPropertyBlock` colour from the palette)
  - a camera-facing face quad with a procedural texture per key (`EvilArt.FaceFor(key)`, drawn by a new
    `EvilSprites` with horns, eyes, grin, skull, cracks, serpent heads and an eyeball)
  - an outline ring and an additive glow aura quad
  - optional overlays: a crack texture after the first hit, a `TextMesh` countdown digit, a Wraith alpha fade
- **Pupils:** the Watcher's pupil follows the last tap.
- **Lucifer's sky:** `Backdrop` gets a `Darken(amount)` lerp while a Lucifer is present.
- **Art swap:** art can be replaced by registering a sprite or texture for a key in `EvilArt`. Nothing else changes.
- **`EvilAudio`:** sound for a key loads `Resources/Audio/Evil/<key>` if it exists, otherwise a procedural
  placeholder generated by `ProceduralSfx`-style synthesis:
  - giggle: fast rising chirps
  - whisper: filtered noise
  - laugh: low pulsed tone
  - growl: low noise
  - scream: falling saw
  - explosion: noise burst
  - teleport: sweep
  - split: double pop

  It shares master volume and mute through `AudioListener`.
- **Popups:**
  - `ComicPopups.Spawn` at scale 1.4 for "+N"
  - red for "−N"
  - "LEGENDARY!" / "GODLIKE!" through `ComicPopups` with a new fiery style (yellow-to-red gradient through
    `TextFx`)
  - "Hell Freezes Over" while slow motion lasts
- **`EvilIntroBanner`:** a non-raycasting UI strip under the HUD band. It shows the name and hint for 2.5 s the
  first time each type appears. Shown types are persisted as `evil_intro_<id>` through `IKeyValueStore`
  (presentation only). The same banner shows Lucifer's warning on every announcement.
- **Debug:** `PointerInput.DebugEvilKey()` returns 1–6 in debug builds. `TapPopGame.ForceSpawnEvil(id)` bypasses
  unlocks, share and limits. It is a real API, also used by the tests.

### 11. Speed unit and lifetimes
- 1.0x = 20% of the play-area height per second, so 5 s to cross the area. This is config: `Evil.SpeedUnitFraction`.
- Lifetimes, used as escape timers:

  | Type | Lifetime |
  |---|---|
  | Imp | 8 s |
  | Wraith | 9 s |
  | Hydra | 10 s |
  | mini-Hydra | 4 s |
  | Hellbomb | 4 s |
  | Watcher Eye | 12 s |
  | Lucifer | 15 s |

  These are my assumptions, all in config.
- Risers escape when their bottom edge passes the top of the play area.

## Risks / Trade-offs

- **Scope is large.** Tasks are grouped so Core and its tests land first, then the six types one by one, then the
  presentation. Each group compiles and passes tests headless on its own.
- **Balance is guesswork** (27% share, lifetimes, radii). Everything is config, and Play-mode tuning is expected.
- **Lucifer's warning shows before every Lucifer, not only the first one.** The brief says "before its first
  appearance". I chose every time because Lucifer costs a life and 10% of the score, so fair warning matters each
  time. The first-ever appearance still also shows the one-time intro. This is easy to restrict to first-only in
  config (`announceEveryTime`).
- **Scores change scale (×10).** The one-time migration keeps the table comparable. It is guarded by a version key
  and tested.
- **Placeholder art may read as "programmer art".** It is acceptable by the brief, and asset keys make swapping
  trivial.
- **More events per frame.** These are value-type structs and remain allocation-free.
