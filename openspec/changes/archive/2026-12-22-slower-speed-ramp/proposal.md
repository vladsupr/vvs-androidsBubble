## Why

The bubbles reach full speed too soon. The player wants the speed to rise a bit more slowly, taking twice as many
levels to reach full speed.

## What Changes

- The spawn pace checkpoints move from levels 15 and 28 to levels 29 and 55: 0.5 bubbles/s at level 1, 2 at level 29,
  3 (the cap) from level 55. Twice as many levels for each step of the ramp.
- The level steps stay the same, so with fewer bubbles a typical player (popping ~85%) is at about level 12 after
  5 minutes instead of 15, and reaches full speed after about 33 minutes instead of 10.
- Boss unlock levels are unchanged.

## Capabilities

### New Capabilities

### Modified Capabilities
- `target-spawning`: the pace checkpoints and the level where the pace is capped.
- `levels`: the typical level after five minutes.

## Impact

`Core/GameConfig.cs` (`SpawnPace`), `Tests/EditMode/VSTapGameTests.cs`.
