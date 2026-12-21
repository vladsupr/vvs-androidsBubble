# Proposal

## Why

The health drop is easy to miss: it is small, and its gold colour doesn't say "life" the way the red hearts in the
HUD do. It also comes rarely, so a run under pressure gets little chance to recover.

## What Changes

- The health drop is a red heart instead of a gold one. Its warning glow, halo, sparkle trail and catch
  burst use matching reds. The heart that then flies into the HUD row stays gold, to mark a gained life.
- Instead of a fast blink, its colour shifts slowly and smoothly between red and a yellowish red.
- It is a bit bigger: 50% of a normal bubble's size instead of 40%.
- It comes more often. The average spacing becomes 20 s at 1 life, 40 s at 2, 60 s at 3 and 90 s at 4, so 4 lives
  gets the pace 3 lives had before. Still none at 5 lives.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `drops`: "Fewer lives, more health drops" gets the new spacing.
- `drop-presentation`: the warning glow, the falling heart and the catch burst are red, and the heart is bigger.

## Impact

- `Core/Drops/DropDefaults.cs`: size and pacing numbers (data only).
- `Runtime/Drops/DropViews.cs`: a red look for the health drop; unknown kinds keep the gold fallback.
- `Tests/EditMode/DropTests.cs`: expected size and pacing.
