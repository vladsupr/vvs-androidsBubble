# Tasks

## 1. Core: escape penalty

- [x] 1.1 Add the `EscapePenalty` enum (`None`, `Points`, `Life`) and the `IEscapePenaltySource` interface in `Core/Evil`, implement it on `StealPointsOnEscape`, `StealScorePercentOnEscape` and `LoseLifeOnEscape`, and expose `EvilBubbleState.EscapePenalty` as the maximum over its behaviors; verify that Unity compiles with no `error CS` in `Logs/Editor.log`
- [ ] 1.2 Add EditMode tests in `Tests/EditMode/EvilBubbleTests.cs`: the default types classify as in the spec (Imp → Points; Wraith, Hydra, Mini-Hydra → None; Hellbomb, Watcher Eye, Lucifer → Life), and a custom definition with only `stealPoints` → Points; verify with `./build.ps1 test` (or the Test Runner) that all tests pass
- [x] 1.3 Document the penalty classification in the `EvilBubbleDefaults` summary comment and the evil-bubbles bullet in `AGENTS.md`; verify that both mention that escape behaviors decide the badge or poof look

## 2. Lost life flies to its heart

- [ ] 2.1 Add `LivesHearts.Lose(lives, delay)`, which delays a heart's break with a `BreakDelay` countdown, so that a later `Set` with the same count does nothing; verify in Play mode (debug key 5, Watcher Eye) that the heart breaks only when the flight arrives
- [ ] 2.2 Add `HudScreen.FlyLostHeart(screenPoint, lives)`, using the shared flyer in red; a new flight ends the one in progress; verify that a health-drop catch still flies a gold heart
- [ ] 2.3 Add `ProceduralSprites.CreateEdgeGlow()` and an `EdgeFlash` image on its own full-screen UI layer below the HUD (it must reach past the safe area; about 0.45 s, scaled time); verify that the border glows red and the centre stays clear
- [ ] 2.4 In `GameController`, route `TargetExpired` and `LifeLost` (while the run continues) to the heart flight and the edge flash; remove the full-screen `BlastFlash` for `LifeLost` and for the `PlayerBlast` cue in `EvilPresenter`; verify in Play mode that a normal miss and a boss escape both fly a red heart from the right spot, and that the last life goes straight to game over

## 3. Coin badge and poof

- [ ] 3.1 Add `ProceduralSprites.CreateCoin()` and a badge `SpriteRenderer` on each pooled view in `EvilBubbleViews`, shown only for `EscapePenalty.Points`, following the view's alpha; verify in Play mode that the Imp (debug key 1) shows the coin and other types don't
- [ ] 3.2 Add the pooled `Effects.Poof` and `EvilSound.Poof` (procedural placeholder in `EvilAudio`); verify that there are no per-frame allocations (Profiler GC Alloc column is 0 during a poof)
- [ ] 3.3 In `EvilPresenter.OnEscaped`, use poof and "pff" for `EscapePenalty.None` (escape point clamped into the play area) and keep FlyOff and the laugh or giggle otherwise; verify in Play mode with debug keys 2 and 3 (Wraith, Hydra, and the Hydra's heads) that they poof, while the Imp still zooms off with "-50"

## 4. Integration

- [ ] 4.1 Play a full run on an Android device (development build: `./build.ps1 android-apk -Development`), letting each kind of bubble escape at least once; verify that the three consequences are distinguishable at a glance, with no errors in the log
