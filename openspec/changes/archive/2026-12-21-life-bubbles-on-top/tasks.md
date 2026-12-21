# Tasks

## 1. Core

- [x] 1.1 Add `Target.EscapePenalty` and make `TryTap` hit the highest-ranked target under the tap (ties: newest); verify that it compiles
- [x] 1.2 Add EditMode tests: a normal bubble under a newer harmless and a newer point-stealing evil bubble is hit; equal ranks keep newest-first; a phased bubble still lets the tap through; verify that all EditMode tests pass

## 2. Runtime

- [x] 2.1 Draw bubbles in depth by rank in `TargetViews` and `EvilBubbleViews` (moved toward the camera and scaled to match); verify that it compiles with no allocations per frame
- [x] 2.2 Verify with a rendered shot that a normal bubble overlapped by an Imp draws in front and that a tap on its centre still hits it

## 3. Play check

- [ ] 3.1 Play on a phone; verify that bubbles that cost a life are always drawn on top and tappable where they overlap others, and that nothing looks shifted or resized
