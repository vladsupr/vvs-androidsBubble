# Tasks

## 1. Core: levels and level-driven pace

- [x] 1.1 Add `LevelStepBase = 7` and `LevelStepGrowth = 2` to `GameConfig`, and switch `SpawnPaceCheckpoint` from seconds to levels with the defaults (1, 0.5), (15, 2), (28, 3). Verify: `GameConfig` and its doc comments mention no time-based pace.
- [x] 1.2 Add `Level`, `PopsThisRun`, `PopsForLevel(level)`, the `LevelUp` event and `GameEventKind.LevelUp` to `TapPopGame`; raise the level after pops in `TryTap`, reset it in `Restart`, interpolate `CurrentSpawnRate` on the level and validate strictly increasing levels. Verify: Core still has no `UnityEngine` reference.
- [x] 1.3 Rewrite the spawn-pace tests for levels (checkpoints, halfway, cap at 40, time alone does not speed up, restart, invalid checkpoints) and add level tests (9th pop → 2, 19 vs 20 pops, misses and empty taps don't count, no ceiling, restart, `LevelUp` event and stream order, simulated typical 5-minute run lands on level 13–17). Verify: all EditMode tests pass in a headless run.

## 2. HUD: level display and breaking number

- [x] 2.1 Add a `TextClip` mesh effect that clips glyphs to one side of a vertical line. Verify: compiles with no new warnings from `Assets/_Game`.
- [x] 2.2 Add a pooled level view (caption, number, two clipped halves, shards) with the pulse → crack → fall-and-fade animation and the punch-in of the new number, scaled time, instant reset on a new run. Verify: no allocations in its per-frame update (strings only built on a level change).
- [x] 2.3 Lay out the HUD centre column: level in the upper part, hearts in the lower part; feed the level from `GameController`. Verify: the project compiles and all EditMode tests pass headless.

## 3. Docs and check

- [x] 3.1 Update README/AGENTS mentions of the time-based pace if any, and the `target-spawning` spec purpose after archiving (it still says the pace ramps with play time). README intro now mentions levels; AGENTS had no pace mention. The spec purpose was updated right after archiving.
- [x] 3.2 Check in Play mode: level 1 at start; level 2 after 9 pops with the old number breaking and the new one punching in; hearts still sway below the level; pausing freezes the animation; Play Again shows level 1 at once; pace visibly rises with levels. (Checked by the user on 2026-12-17; asked to move the level to the bottom and add a "LEVEL" caption before the number.)
- [x] 3.3 Move the level to a band at the bottom as "LEVEL n", and raise the play area's bottom edge above it. Verify: compiles with no new warnings and all EditMode tests pass headless; the user checks it in Play mode. (Checked by the user in Play mode on 2026-12-17: "ok".)

## Implementation notes

- Headless EditMode run: 56/56 passed (13 new level and level-pace tests), no warnings or errors from `Assets/_Game`.
- The number halves are clipped by `TextClip`, which must run before `Outline`: `UiFactory.CreateText` adds a
  `Shadow` first (turning glyph quads into triangles), so the number texts are built by `LevelDisplay` itself.
