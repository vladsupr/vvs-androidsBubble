# Tasks

## 1. Core

- [x] 1.1 Add `Core/Expressions`: `ExpressionKeys`, `ExpressionSettings` (gap 10–18 s, eligibility, the eight entries with weights and durations, validation) and `GameConfig.Expressions`; verify that it compiles
- [x] 1.2 Add `ExpressionDirector` (start gap counted from each start, one at a time, regular and eligible bubbles only, weighted pick, ends after its duration or when the bubble is gone, frozen at dt 0); verify that it compiles
- [x] 1.3 Add EditMode tests: no two starts within 10 s over a long run, waits for an eligible bubble, never evil or panicking bubbles, ends on time and when the bubble is popped, pause freezes it, zero-weight entries are never picked, settings validation; verify that all EditMode tests pass

## 2. Runtime

- [x] 2.1 Move the painter out of `EvilArt` into `Rendering/VectorPainter` unchanged; verify that it compiles and evil faces look the same
- [x] 2.2 Add `Runtime/Expressions`: `FacePose`, `IBubbleExpression`, the eight expressions, `BubbleExpressions` and `ExpressionArt`; verify that it compiles
- [x] 2.3 Apply the pose in `TargetViews` (mouth sprite, eyes, pupils, body stretch) and wire the director in `GameController`; verify that it compiles with no allocations per frame
- [x] 2.4 Render every expression at its peak and check the shots; update `AGENTS.md` with how to add an expression

## 3. Play check

- [ ] 3.1 Play on a phone: expressions are cute, readable and rare (not more than one per 10 s), and never distracting
