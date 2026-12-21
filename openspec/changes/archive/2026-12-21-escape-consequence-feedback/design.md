# Design

## Context

- Normal bubbles expire in place: `VSTapGame.Tick` decrements `Lives` and publishes `TargetExpired`. No `LifeLost` is
  published for them. `GameController.OnTargetExpired` shows the deflate, "MISS!", the sad sound and the vibration.
- An evil bubble escapes in `VSTapGame.Escape`, which publishes `EvilEscaped` and then runs its `IOnEscapeBehavior`s.
  `LoseLifeOnEscape` publishes `LifeLost` with the target as source; `StealPoints*` publish `ScoreChanged`.
  `EvilPresenter.OnEscaped` always plays `Effects.FlyOff` and a laugh or giggle. `LifeLost` triggers a shake, a
  full-screen `BlastFlash` and a heavy vibration.
- The HUD already flies a gold heart into the row when a health drop is caught (`HudScreen.FlyHeartToLives`, using
  `LivesHearts.Gain(lives, delay)`). `LivesHearts.Set` breaks lost hearts immediately.

## Goals / Non-Goals

**Goals:**
- One consistent "life lost" look for every source, built on the existing heart flight.
- The escape penalty is computed in Core from behaviors and covered by EditMode tests.

**Non-Goals:**
- No change to game rules, lives, points or the random sequence.
- No marker on bubbles that cost a life, and no special look for harmless bubbles while they are alive. The user chose
  only the coin badge for living bubbles. This can be revisited later.
- Drops that are missed keep their current presentation.

## Decisions

1. **`EscapePenalty` enum in Core (`None`, `Points`, `Life`), exposed as `EvilBubbleState.EscapePenalty`.** Add an
   optional interface `IEscapePenaltySource { EscapePenalty Penalty { get; } }`, implemented by `StealPointsOnEscape`,
   `StealScorePercentOnEscape` (Points) and `LoseLifeOnEscape` (Life). The state takes the maximum over its behaviors
   once, in its constructor. *Alternatives:* checking behavior ids in Runtime would break the "new type is data" rule
   and live outside tests. Adding a field to `EvilBubbleDefinition` would duplicate the behaviors and could go out of
   sync with them.

2. **Presentation chooses the escape feedback by penalty.** `EvilPresenter.OnEscaped`: if the penalty is `None`, use
   `Effects.Poof` and the new `EvilSound.Poof`; otherwise keep FlyOff and the laugh or giggle. The escape point is
   clamped into the play area (the same clamp `OnScoreStolen` uses), so the puff is visible.

3. **A single life-lost presenter path in `GameController`.** It handles `TargetExpired` (normal bubbles) and
   `LifeLost` (evil bubbles, with `e.Target` as source; the play-area top centre if it is null). When the run continues
   it calls `HudScreen.FlyLostHeart(screenPoint, livesNow)` and `EdgeFlash.Play()`. `EvilPresenter` stops showing the
   full-screen `BlastFlash` on `LifeLost`, but keeps its shake and vibration. The `PlayerBlast` cue (bosses that cost a life) also drops its full-screen flash and keeps its embers, shake and explosion sound, so a lost life is shown only by the heart and the edge glow.

4. **The heart breaks on arrival.** Add `LivesHearts.Lose(lives, delay)`, which marks the lost slots to break after
   `delay`, using a `BreakDelay` countdown on the slot (a lost heart stays whole and keeps swaying while it waits). `Set` then sees the count is
   already shown and does nothing, so `SetStats` running in the same frame doesn't break the heart early. The flyer
   `Image` is shared: the flight is red for a loss and gold for a gain. If a new flight starts while one is under way,
   the first flight jumps to its end. For a loss, that means its heart starts breaking at once.

5. **The edge flash is a pooled UI image with a procedural frame sprite.** It is a full-screen `Image` with a
   `ProceduralSprites.CreateEdgeGlow()` sprite: transparent in the centre, red at the borders. Its alpha goes up and
   back down over about 0.4 s, using scaled time. It sits on its own full-screen layer in `UiRoot`, below the HUD (the HUD lives inside the safe area, which would keep the glow off the real screen edges). It is created once, so nothing is allocated per frame.

6. **The coin badge is a pooled `SpriteRenderer` child on each evil view.** It is placed at the lower right of the body
   at about 0.35× the radius, in front of the outline, and uses the view's alpha. Its sprite is
   `ProceduralSprites.CreateCoin()`: a gold disc with a darker rim and a simple embossed mark. It is enabled only when
   `EscapePenalty == Points`.

7. **The poof is a new pooled effect in `Effects`.** 6–8 pale grey-white soft circles spread out slowly, grow and fade
   over about 0.45 s, while the bubble's own silhouette shrinks to nothing. The "pff" sound is a short, quiet noise
   burst through a low-pass filter, generated in `EvilAudio` as a procedural placeholder under `EvilSound.Poof`.

## Risks / Trade-offs

- [The heart breaks ~0.5 s later than today, so the count looks wrong for a moment] → The flight is short and draws the
  eye to the row. The last life still ends the run at once.
- [Two lives lost in the same frame (e.g. two expiries)] → `Lose` marks every lost slot. Only one flyer exists, so the
  later flight takes over and the earlier heart breaks at once (Decision 4). This is acceptable for a rare case.
- [The coin badge clutters the small Imp] → It is small, at the lower right, and away from the face. Check it on a
  device and tune its size and offset as constants.
