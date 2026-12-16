# Design

## Context

- The pace lives in Core: `TapPopGame.CurrentSpawnRate` interpolates `GameConfig.SpawnPace`, an array of
  `SpawnPaceCheckpoint(TimeSeconds, PerSecond)` = (0 s, 0.5), (300 s, 2), (600 s, 3), and `ValidateSpawnPace`
  rejects empty, non-positive or non-increasing checkpoints. Six EditMode tests cover it.
- Gameplay happenings are published on `TapPopGame.Event` (`GameEventKind`); `AccoladeSystem` listens there.
- The HUD (`HudScreen`) is a code-built band (top 10% of the safe area): pause icon on the left, score
  (0.17–0.4), hearts in the centre column (0.4–0.6, the full band height), best score on the right.
  `LivesHearts` already implements a crack-and-fall animation for hearts, with scaled time and pooled pieces.
- Text is the legacy uGUI `Text` with the built-in font; accolades already use a `BaseMeshEffect` (`TextFx`).

## Goals / Non-Goals

**Goals:**
- Level and pace rules in Core, fully covered by EditMode tests, including a simulated typical run.
- Keep the familiar pace curve for a typical player (level 15 ≈ 5 min, level 28 ≈ 10 min).
- A level-up animation that matches the breaking hearts, with no per-frame allocations.

**Non-Goals:**
- No level-up sound, vibration or accolade phrase (can be added later as an `IAccoladeRule` reacting to
  `LevelUp`).
- No saving of the best level and no level in the high-score table.
- No change to scoring, lives, target lifetime or size.

## Decisions

### Level steps: 7 + 2n pops from level n to n + 1
Cumulative pops for level L = 7(L − 1) + L(L − 1): level 2 at 9, level 15 at 308, level 28 at 945.
With the pace tied to the level, a player popping ~85% of bubbles spends a near-constant ~21–23 s per level
(the growing step is matched by the growing pace), which puts level 15 at ~5 minutes and level 28 at ~10.
Past level 28 the pace is capped while steps keep growing, so levels slow down naturally; there is no maximum.
The base (7) and growth (2) are `GameConfig` fields (`LevelStepBase`, `LevelStepGrowth`).
*Alternatives:* a fixed number of pops per level (levels would race by at high pace); exponential steps (would
stall long sessions).

### Pace checkpoints by level, reusing the existing interpolation
`SpawnPaceCheckpoint` changes from `(TimeSeconds, PerSecond)` to `(Level, PerSecond)` with
(1, 0.5), (15, 2), (28, 3). `CurrentSpawnRate` interpolates on `Level` instead of `ElapsedTime`, with the same
"first before, last after" rule; validation checks strictly increasing levels. The level changes the pace at the
next spawn (the running interval is not cut short), which keeps the rhythm smooth.
*Alternative:* interpolate on fractional progress inside a level — smoother, but the step change at a
level-up is a nice, readable "it got faster" moment, and the steps are small (~7%).

### Core API
`TapPopGame.Level` (int, starts at 1), `PopsThisRun`, `PopsForLevel(int level)` (total pops to reach it), a
specific `event Action<int> LevelUp` and `GameEventKind.LevelUp` published right after it (per the project's
event convention). The level is checked after each pop in `TryTap`; `Restart` resets it to 1 and publishes
`RunStarted` as before. `ElapsedTime` stays (events still carry play time).

### Display: a level band at the bottom
A band of 7% of the safe-area height at the bottom shows "LEVEL" (white) followed by the number (highlight
colour), both bold with an outline, centred together. The number keeps its own centred rect, so the crack runs
through its middle, and the group is re-centred whenever the number's width changes. The play area's bottom edge
moves to the band plus a 4% gap (it was a 6% margin), matching the 4% gap under the top HUD. The top HUD is
unchanged. (First tried in the top HUD's centre column over the hearts; moved to the bottom after the Play-mode
check for room.)

### Breaking number: two clipped copies of the text
A small `BaseMeshEffect` (`TextClip`) clips every glyph triangle to one side of a vertical line through the text
centre, recomputing UVs from the triangle's affine mapping, so two `Text` copies of the old number become its left
and right halves. They then reuse the heart's motion: pulse and flash (0.14 s), split, spin outwards, fall under
gravity and fade (0.8 s), with a few shards. The new number punches in (scale 1.7 → 1 with a slight overshoot,
0.35 s) as the halves leave. Pieces live on the HUD canvas, so they can drop briefly below the band over the
play area; they never take raycasts. Scaled time, so pause freezes it. A level-up during a running animation
restarts it from the current number.
*Alternatives:* `RectMask2D` halves (cannot rotate the cut with the pieces); per-digit pieces (reads as letters
flying away, not a number breaking).

### Shared animation helpers
Heart and number use the same timings and motion. Keep them as constants side by side (a tiny static helper for
the fall/fade maths) rather than a shared base class; the two views differ in what they split.

## Risks / Trade-offs

- [The 85% hit-rate assumption is a guess] → steps are config fields; the simulation test pins the current tuning
  and makes retuning explicit.
- [Weak players stay slow for long] → intended: the pace adapts to the player. Lives still end runs.
- [Accolade thresholds were tuned to the time-based pace] → for a typical player the pace curve is nearly the
  same, so they stay; revisit only if play tests say so.
- [Play area is ~5% shorter] → accepted; it keeps bubbles off the level and the gesture bar.
