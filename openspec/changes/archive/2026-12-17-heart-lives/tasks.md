# Tasks

## 1. Hearts

- [x] 1.1 Add a procedural heart sprite and its left and right halves, split along a zig-zag crack. Verify: the project compiles with no new warnings from `Assets/_Game`.
- [x] 1.2 Add a pooled heart row that sways each heart, breaks hearts for lost lives (pulse, crack, halves and shards fall and fade) and resets on a new run, using scaled time. Verify: no allocation in the per-frame update path.
- [x] 1.3 Replace the HUD's dots text with the heart row and animate it from `GameController.Update`. Verify: all EditMode tests pass in a headless run.

## 2. Check in Play mode

- [ ] 2.1 Hearts sway slowly and out of step; a miss breaks the right-most remaining heart; the last heart breaks at game over; Play Again restores all hearts; pausing freezes them. (Not confirmed at archive time: the user asked to commit before a Play-mode check was reported.)
