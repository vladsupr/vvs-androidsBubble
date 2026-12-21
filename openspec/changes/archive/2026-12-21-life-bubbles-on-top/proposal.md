# Proposal

## Why

When bubbles overlap, the most recently spawned one takes the tap, and on screen the spheres simply intersect. A
harmless or point-stealing evil bubble can sit over a bubble that costs a life when it escapes, so the player can't
reach the one that matters.

## What Changes

- Bubbles are ranked by what their escape costs: a life (every normal bubble, and evil bubbles and bosses that take a
  life), then points (coin-badge thieves), then nothing (harmless, "poof" bubbles).
- Where bubbles overlap, a tap hits the highest-ranked one under the finger; among equals, the newest, as today.
- The higher-ranked bubble is also drawn in front: it is moved toward the camera along its line of sight and scaled
  to match, so it looks the same size in the same place and taps still line up.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `target-lifecycle`: "A tap pops the topmost target under the finger" ranks overlapping targets by escape cost
  before age, and the top one is drawn in front.

## Impact

- `Core/Target`: an `EscapePenalty` property (life for normal bubbles).
- `Core/VSTapGame.TryTap`: picks the highest-ranked target under the tap.
- `Runtime/Rendering/TargetViews`, `Runtime/Evil/EvilBubbleViews`: draw by rank in depth, given the camera.
- `Tests/EditMode`: tap-priority tests.
