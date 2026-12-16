# Proposal

## Why

The game gets hard too quickly and then stops changing: bubbles start at one per second, and after about
65 seconds they hit the fastest pace (one every 0.35 s) and stay there. A gentler start and a long,
steady ramp over 10 minutes give new players time to settle in while still rewarding long runs. Because
the ramp is so gradual, players also need a subtle cue that a new bubble has appeared.

## What Changes

- **BREAKING (game balance):** the spawn pace is defined by checkpoints over time instead of a linear interval decay:
  - start of a run: 0.5 bubbles/s (one every 2 s, twice as slow as today's start)
  - 5 minutes: 2 bubbles/s (twice as fast as today's start)
  - 10 minutes and later: 3 bubbles/s (three times as fast as today's start), never faster
  - between checkpoints the pace changes smoothly (linearly)
- The old config fields `InitialSpawnInterval`, `MinSpawnInterval` and `SpawnIntervalDecayPerSecond` are
  replaced by a list of pace checkpoints.
- Each time a bubble appears, the game plays a very quiet tick sound and shows a small, gentle flash
  where it appears.
- Neither cue appears while the game is paused. The tick follows the existing volume and sound-mute settings.

Assumption (from the request "2 times slower than now … 2 times faster … 3 times faster"): "now" means
today's starting pace of one bubble per second. The checkpoints are plain config values, so they can be
retuned without changing code.

## Capabilities

### New Capabilities

- `target-spawning`: when and how often new bubbles (targets) appear during a run, including how the pace
  ramps up over time and where it is capped.
- `spawn-feedback`: the audio and visual cues that tell the player a new bubble has appeared.

### Modified Capabilities

(none: no specs exist yet)

## Impact

- **Game.Core:**
  - `GameConfig`: new pace-checkpoint data replaces the three interval fields
  - `TapPopGame`: computes the current spawn interval from the checkpoints
  - EditMode tests: `SpawnInterval_SpeedsUpAndIsClamped` is replaced with tests for the new curve
- **Game.Runtime:**
  - `ProceduralSfx`: new tick sound
  - new flash effect for spawns
  - `GameController`: subscribes to the existing `TargetSpawned` event
- No platform-specific code, no new packages, no new asset files: the sound and flash are generated in code.
