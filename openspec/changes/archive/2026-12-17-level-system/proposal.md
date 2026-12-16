# Proposal

## Why

A run has no sense of progress beyond the score: the bubble pace simply speeds up with the clock, whether the
player is doing well or struggling. Levels earned by popping bubbles give a clear milestone to chase, and tying
the pace to the level makes the game speed up as the player proves they can keep up.

## What Changes

- New level system: every run starts at level 1, and popped bubbles raise the level. Each level needs a few more
  pops than the one before, so a typical player reaches level 15 at about 5 minutes. There is no maximum level.
- **BREAKING (gameplay):** the spawn pace now follows the level instead of play time. The pace keeps its old
  shape: 0.5 bubbles/s at level 1, 2/s at level 15 (about 5 minutes) and 3/s at level 28 (about 10 minutes),
  capped from there. A player who misses a lot levels up more slowly, so the pace grows more slowly too.
- The current level is shown as "LEVEL n" in a new band at the bottom of the screen; the play area's bottom edge
  moves up above that band, so bubbles never cover it.
- On level-up the old number cracks in two, its halves fall apart and fade, and the new number punches in.
- A level-up is published on the gameplay event stream, so accolade rules and other listeners can react to it.

## Capabilities

### New Capabilities

- `levels`: how levels are earned during a run, how the level is shown, and the level-up animation.

### Modified Capabilities

- `target-spawning`: the pace checkpoints are levels instead of play time; the cap moves from "10 minutes" to
  "level 28"; a new run resets the level (and with it the pace).
- `play-area-layout`: a level band at the bottom of the safe area; the play area's bottom margin now clears it.

## Impact

- `Game.Core`: `TapPopGame` gains a level, a level-up event and a `LevelUp` gameplay event kind; `GameConfig`
  gains the level step settings and its pace checkpoints switch from seconds to levels. EditMode tests for
  levels and the reworked pace.
- `Game.Runtime/UI`: new level display (caption, number, break and punch-in animation) in a bottom band.
- `GameController`: the play area's bottom edge is the level band plus a 4% gap (was a 6% margin).
- Streak accolade thresholds stay as they are; they were tuned to the old pace, which the new one closely matches
  for a typical player.
- No new assets, no platform code.
