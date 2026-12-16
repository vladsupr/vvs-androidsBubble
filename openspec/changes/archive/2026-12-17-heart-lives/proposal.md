# Proposal

## Why

The HUD shows lives as a row of plain "●" dots. They are hard to read as lives and give no feedback when one is
lost. Hearts are the familiar symbol for lives, and a heart breaking makes losing a life clear and a bit funny.

## What Changes

- Lives in the HUD are shown as red hearts that slowly sway from side to side, each slightly out of step with
  its neighbours.
- When a life is lost, its heart pulses, cracks down the middle, and the two halves fall apart and fade away.
  The space it used stays empty; the other hearts don't move.
- A new run shows all hearts whole again at once.
- The hearts freeze while the game is paused, like the rest of the play animation.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `hit-and-miss-feedback`: adds the lives display (swaying hearts) and the breaking-heart animation on a lost life.

## Impact

- `Game.Runtime/UI/LivesHearts.cs` (new): heart row, sway and break animation, pooled per heart.
- `Game.Runtime/UI/ProceduralSprites.cs`: heart sprite and its two cracked halves.
- `Game.Runtime/UI/HudScreen.cs`: replaces the dots text with the hearts; `GameController.Update` animates them.
- No Core, test, asset or platform changes.
