# Tasks

Code compiles only inside Unity. After each group, compile and run the EditMode tests: Test Runner window, or
`./build.ps1 test` with the Editor closed. If the Editor is open, run the build on a copy of `Assets`, `Packages` and
`ProjectSettings`. Check the log for `error CS` and new warnings. Every new file under `Assets/` needs a `.meta` with a
fresh GUID.

## 1. Lives can be gained

- [x] 1.1 Add `GameConfig.MaxLives = 5` and `GameEventKind.LifeGained` (`Value` = lives now); give `TapPopGame` a
  clamped `GainLife` used by effects; verify with tests that a gain at 4 lives gives 5, at 5 lives it changes nothing
  and publishes nothing, and that `Restart` resets to `StartLives` after a run that ended with 5.

## 2. Drop system core (`Core/Drops/`)

- [x] 2.1 Add `DropDefinition`, `DropSettings` (`Enabled`, `Seed`, `Types`), `Drop` (state Warning or Falling) and
  the `IDropRule` / `IDropEffect` / `IDropContext` interfaces; add `GameConfig.Drops`. Verify that it compiles and that
  `Game.Core` still has no `UnityEngine` reference.
- [x] 2.2 Add `DropRegistry.CreateDefault` (factories by id, start-up validation naming the kind and the bad part)
  with the `livesPaced` rule and the `gainLife` effect, and `DropDefaults.Create` with the health drop (size 0.4, fall
  speed 0.5 heights/s, warning 1 s, means 30/60/90/150 s, jitter 0.5, gold keys). Verify with tests: the defaults are
  valid; an unknown rule id, a missing number, and a fall speed of 0 are each rejected.
- [x] 2.3 Add the drop flow to `TapPopGame` (design §3–§5): the optional `dropRandom` constructor parameter, rules
  ticking with play time, warning → falling → missed, at most one per kind, cleared on `Restart` and `EndGame`, the
  `Drops` list, `GameEvent.Drop`, and the `DropIncoming`, `DropSpawned` and `DropMissed` events. Verify with tests:
  the warning lasts 1 s and then the drop falls from the top; it crosses the area in about 2 s and is missed with no
  penalty; nothing appears at 5 lives; the timing follows the time scale and pauses with no ticks; game over clears
  drops.
- [x] 2.4 Check drops in `TryTap` before bubbles, with the enlarged hit radius: collecting applies the effect and
  publishes `DropCollected` then `LifeGained`; no pop, miss or hit events; the streak is unchanged; a tap on a drop
  still in its warning does nothing to it. Verify with tests, including a drop in front of a bubble.
- [x] 2.5 Verify the pacing statistically: with lives held at 1, 2, 3 and 4 (drops left to fall), the average spacing
  over a long simulated time is within 10% of 30, 60, 90 and 150 s; changing lives mid-way keeps the progress. Verify
  with tests.
- [x] 2.6 Confirm that the existing suites (`TapPopGameTests`, `EvilBubbleTests`, `AccoladeTests`) still pass. Set
  `Drops.Enabled = false` only in tests that assert exact lives over long runs, and record which ones.
  *Result:* one config: `TapPopGameTests.LongLivedTargets()`. Its runs tap the centre hundreds of times, and a falling
  drop (hit-tested first, as intended) took one counted tap, so `GameAtLevel(28/40)` ended one level short.

## 3. Presentation

- [x] 3.1 Add the `Runtime/Drops/` views (pooled gold heart with a halo and a sparkle trail, blinking, tinted through
  `SpriteRenderer.color` (no material copies), look chosen by `VisualKey` with a generic gold fallback) and the top glow over the column
  during the warning. Verify in Play mode with a debug key that forces a health drop (add `H` to the debug keys in
  development builds).
- [x] 3.2 Add `DropPresenter`, reacting to the drop events: gold sparkle burst, "+1" popup, new `Chime` sound in
  `ProceduralSfx`, light haptic on collect, a quiet fade on miss. Wire it in `GameController`, and pass a time-seeded
  drop random to `TapPopGame`. Verify by eye and ear in Play mode (sound follows the settings).
- [x] 3.3 Widen the hearts container and scale the row to fit 5 (design §8). Add `HudScreen.ResetLives` on run start,
  the pop-in gain animation with a golden flash, and the heart flying from the catch point to the row. Verify in Play
  mode at 1080x1920 and with a notched safe area: 5 hearts and a 6-digit score don't overlap. Take a screenshot.
- [x] 3.4 Play a few runs normally: drops feel rare at 3 lives and frequent at 1 life, and catching one feels
  rewarding. Note any tuning in the design.

## 4. Integration

- [x] 4.1 Run the full EditMode suite; confirm a clean compile log (no `error CS`, no new analyzer warnings such as
  UAL0010/UAL0013, no per-frame allocations added to `Update`). Record the result.
  *Result (2026-12-18):* 119/119 passed (20 new in `DropTests`); no `error CS` or warnings in `Assets/_Game`.
- [x] 4.2 Run `npx -y @fission-ai/openspec@2.4.1 validate drops` and fix any errors.
- [x] 4.3 Update `AGENTS.md` with a short "Drops" convention (new kinds are data in `DropDefaults`, new rules and
  effects are registered in `DropRegistry`, specs `drops` and `drop-presentation`). Verify that it reads correctly
  next to the evil-bubbles entry.

## Workflow follow-up

- Archive the change (`/openspec-archive-change`) after the user has playtested and approved it.
