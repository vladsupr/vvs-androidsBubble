# Proposal

## Why

Once a run settles into a rhythm, every bubble is the same: tap it before it shrinks away. Evil bubbles add
variety, risk and big rewards to the mid and late game: devilish bubbles that move, take several hits, fight back
and punish the player if ignored. They must be built so new types can be added as data plus small reusable
behaviors, not as special cases inside the normal bubble code.

## What Changes

- **New evil bubble subsystem in Core** (pure C#, testable):
  - one data definition per type: id, name, hint, size, HP, base and max speed, points, unlock level, spawn weight,
    lifetime, spawn zone, visual and audio keys, and a list of behaviors with parameters
  - composable, parameterised behaviors on six hooks: movement, on-hit, on-pop, on-escape, timed, and
    on-player-miss (a tap that hits nothing)
  - a registry of definitions and behavior factories by id, and a spawner that handles unlock levels, weighted
    choice, the global evil share and per-type on-screen limits
  - the subsystem reaches score, lives, spawning and presentation only through a context interface and gameplay
    events, never through UI or scoring code directly
  - every number is config, with defaults in one data file
- **Six evil types** from the design brief: Imp, Wraith, Hydra (with mini-Hydras), Hellbomb, Watcher Eye and
  Lucifer, with their movement, HP, abilities, penalties, points and unlock levels (3, 6, 9, 12, 15, 20).
- **Spawn rules:** once a type is unlocked, about 27% of spawns are evil (configurable). At most one Lucifer, one
  Hellbomb and one Watcher Eye can be on screen at a time. Lucifer never shares the screen with a Hellbomb or a
  Watcher Eye. At most one new type is introduced every 3 levels.
- **BREAKING (scoring):** a normal pop is worth **10 points** (was 1). Evil values stay as designed (Imp 30 …
  Lucifer 666). Stored high scores are multiplied by 10 once, so old records stay comparable.
- **Escapes:** an evil bubble that escapes (leaves the play area or runs out of time) applies only its own listed
  penalty: the Imp steals 50 points, and the Hellbomb and Lucifer cost a life (Lucifer also takes 10% of the score).
  Other escapes cost nothing, and no evil escape counts as a miss for streaks.
- **Presentation:**
  - dark, outlined evil looks with a per-type face (horns, eyes, skull, cracks …) and a glow aura, drawn as
    labelled procedural placeholders behind asset keys
  - per-type sounds: real clips are used when present under an asset key, otherwise procedural placeholders
  - bigger, more dramatic score popups
  - a one-time intro (name and hint) the first time each type appears on the device
  - Lucifer's warning, darker sky and "GODLIKE!"; Watcher Eye's "LEGENDARY!"
- **Debug:** in development builds, number keys 1–6 force-spawn each evil type.
- **Off switch:** with evil bubbles disabled in config, normal gameplay is exactly as before (apart from the 10-point
  pops).
- Docs: a "How to add an evil bubble" section with a small example made only from existing behaviors.

## Capabilities

### New Capabilities

- `evil-bubbles`: the rules for evil bubbles: definitions, behaviors, hits and HP, pops, escapes, spawning,
  limits, the six types, and how they affect score, lives, level and streak.
- `evil-bubble-presentation`: how evil bubbles look and sound, their popups, intros and warnings, and the debug
  force-spawn.

### Modified Capabilities

- `scoring-and-lives`: a normal pop scores 10 points; evil bubbles score their own points, can take points away
  (the score never drops below 0) and can cost lives.
- `high-scores`: scores stored before this change are multiplied by 10 once.

## Impact

- `Game.Core`:
  - new `Evil/` folder: definitions, behaviors, registry, spawner, system and defaults
  - `Target` gains movement, HP and evil state
  - `TapPopGame` routes ticks, taps, spawns and removals through the evil system, adds a target time scale (slow
    motion) and new `GameEventKind`s
  - `GameConfig` gains `Evil` settings and `PointsPerPop = 10`
  - `HighScoreService` gets the one-time ×10 migration
- `Game.Runtime`:
  - evil bubble views (procedural faces, aura, cracks, countdown) separate from `TargetViews`
  - evil audio (clip-or-procedural by key), the intro banner, darker backdrop while Lucifer is present, popups
  - debug keys
- Tests: new EditMode tests for the registry, behaviors, spawner rules, each type's mechanic, scoring and the
  migration; existing tests updated for 10-point pops.
- No new third-party assets (placeholders are procedural); any real clips added later must follow the CC0 rule.
