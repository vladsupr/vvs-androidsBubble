# Design

## Context

`TapPopGame` (pure Core) owns the bubbles (`Target`s in `_targets`), the lives, and every gameplay event published on
`TapPopGame.Event`. Evil bubbles showed the pattern for extensible content: data definitions (`EvilBubbleDefinition`)
built from behaviors registered by id (`EvilBubbleRegistry`), with the presentation reacting only to events
(`EvilPresenter`). Lives are only ever lost today (`StartLives = 3`), and `LivesHearts` animates losses but has no
"gain" animation; its container is 20% of the screen width (enough for 3 hearts, not 5). See proposal.md for the
motivation and the specs for the behavior.

## Goals / Non-Goals

**Goals:**
- A drop system in Core that knows nothing about health: kinds are data plus a registered appearance rule and effect.
- The health drop as the first kind, fully tested in EditMode.
- Drops must not disturb existing rules: the bubble limit, the boss "empty screen" check and the bubble random
  sequence stay as they are.

**Non-Goals:**
- Other drop kinds (power-ups, score bonuses). They come later as new definitions.
- Drops dropped *by* bubbles (for example from a popped evil bubble). Drops come only from the top.
- Persisting extra lives between runs.

## Decisions

### 1. Drops are their own objects, not `Target`s
A `Drop` class (`Id`, `Definition`, `X`, `Y`, `Radius`, `State` = Warning or Falling, `WarningLeft`, `IsRemoved`) is
kept in its own list (`TapPopGame.Drops`). *Alternative:* a `Target` with a drop flag. Rejected because every rule
that walks `_targets` would need an exception: the bubble limit, the boss clearing check, area explosions, possession,
the fire ring and the miss handling.

### 2. Data-driven kinds, reusing `BehaviorSpec`
`DropDefinition`: `Id`, `Name`, `Size` (relative to a bubble's radius), `FallSpeed` (play-area heights per second),
`WarningSeconds`, `VisualKey`, `AudioKey`, `Rule` (a `BehaviorSpec`) and `Effect` (a `BehaviorSpec`).
`DropRegistry.CreateDefault(settings)` registers the rule and effect factories by id and validates every definition
at start-up, the same way `EvilBubbleRegistry` does. `BehaviorSpec` (id + named numbers and texts) is reused as it is.
- Rule `livesPaced`: numbers `meanAt1`..`meanAt4` (seconds; a missing entry means "never at that life count") and
  `jitter` (0.5, so each threshold falls between 0.5 and 1.5).
- Effect `gainLife`: number `count` (1).

### 3. Pacing with a progress meter
Each kind gets one rule instance per run (`IDropRule`). `livesPaced` keeps `progress`. Every tick in which the kind is
eligible (lives below the maximum, with a mean defined for the current lives), it adds `dt / mean(lives)`. The meter
keeps running while a drop of the kind is on screen. A drop that comes due then waits until that one is gone (at
most one per kind), so the average spacing is the configured mean rather than the mean plus the time a drop takes to
fall. When `progress` reaches a random threshold in `[1 - jitter, 1 + jitter]`, the
drop is due, `progress` resets and a new threshold is drawn. The result is a random moment with the configured
average, and the pace changes at once when lives change while the progress made is kept. *Alternative:* a fixed timer
drawn when the drop becomes eligible. Rejected because it ignores life changes until the next drop.

### 4. A separate random stream for drops
Drop thresholds and columns are drawn from a second `IRandom`. The constructor gets an optional
`TapPopGame(config, random, width, height, dropRandom = null)`; when it is null, the game seeds its own
`SystemRandom` from `DropSettings.Seed`. The bubble sequence therefore stays exactly as it was, so existing tests and
the evil "same random sequence" guarantees hold. `GameController` passes a time-seeded random.

### 5. Flow inside `Tick` and `TryTap`
- `Tick`: drops are updated after the evil update and before spawning. A drop in its warning counts down with real
  time. A falling drop moves down by `FallSpeed * Height * targetDelta` (paused with the game, slowed by
  `TargetTimeScale`). Below `-Radius` it is missed (`DropMissed`). Rules advance with real play time.
- When a drop is due: draw a column `x` in `[r, Width - r]`, add a `Drop` in the Warning state at `y = Height - r`,
  and publish `DropIncoming`. When the warning ends, switch to Falling and publish `DropSpawned`.
- `TryTap`: falling drops are checked first, newest first, with a hit radius of `max(Radius * 1.6, 0.5 *
  TargetRadius)`. They are small and fast, so the hit area is a bit larger than what is drawn. A hit applies the
  effect and publishes `DropCollected`, then `TryTap` returns true without publishing `TapMissed`, a pop or a hit.
- `Restart` and `EndGame` clear the drops and reset the rule instances.

### 6. Events and lives
New `GameEventKind` values: `DropIncoming`, `DropSpawned`, `DropCollected`, `DropMissed` (`Tag` = kind id) and
`LifeGained` (`Value` = lives now). `GameEvent` gets an optional `Drop` field, so the presentation knows the column
and position. `GameConfig.MaxLives = 5`, and `IDropContext.GainLife()` clamps to it. An accolade rule ignores the
new kinds (they hit its `default` branch).

### 7. Presentation (`Runtime/Drops/`)
`DropPresenter` subscribes to `TapPopGame.Event`, mirroring `EvilPresenter`.
- **Views:** a small pool of drop views (`DropViews`). Each is a `SpriteRenderer` with a gold heart from
  `ProceduralSprites.CreateHeart`, plus a glow halo sprite. They are tinted with `SpriteRenderer.color` (vertex
  colour on the shared sprite material, so no material copies, like a `MaterialPropertyBlock`). The view is drawn
  pulled toward the camera along its line of sight and shrunk to match, so it shows in front of the bubbles but sits
  on screen exactly where the tap test on z = 0 expects it.
  The blink is a fast brightness pulse with a slow halo pulse, and a few pooled sparkles trail behind.
- **Top glow:** one pooled glow sprite per warning, placed at the top edge over the drop's column. Its alpha rises
  over `WarningSeconds`.
- **Collect:** `Effects.Embers` in gold, a "+1" popup through `ComicPopups`, and `HudScreen.FlyHeartToLives(screen
  point)` animating a UI heart into the row. A chime is generated by `ProceduralSfx` (a new `Chime` sound), plus
  `IHaptics.Light()`.
- **Miss:** a quick fade with no sound.
- The look is chosen by `VisualKey`. Unknown keys get a generic gold drop.

### 8. Hearts row fits 5 and animates gains
The `Lives` container in `HudScreen` widens to 0.34–0.66 of the width. The score's area shrinks to 0.17–0.34 and the
best score's to 0.66–0.95. `LivesHearts` computes the spacing as `min(72, containerWidth / count)` and scales the
hearts to match. `Set(lives)` with more lives than shown and *during* a run pops the new heart in: scale 0 → 1.2 → 1
with a golden flash, and the others slide to their new places. Only the first `Set` and a new run reset the row.
`HudScreen` must tell a new run apart from a gain: it gets a `ResetLives(int)` called on run start, so `Set` alone
always means "changed during the run".

## Risks / Trade-offs

- [Taps aimed at bubbles get caught by a drop passing in front] → Accepted, and it's the intent: drops are rare and
  brief, and collecting one counts as a hit (it isn't a miss).
- [Long-running tests with automated taps may now collect drops and change lives] → Tests that assert exact lives
  over long runs set `Drops.Enabled = false`. The drop stream is separate, so bubble sequences are unchanged either
  way.
- [5 hearts plus a 6-digit score on a narrow screen] → The row scales to fit its container. Check at 1080x1920 and
  with a notched safe area.
- [A drop warned about during the last second of a boss fight's clearing] → Harmless: drops aren't targets, so the
  boss check ignores them.
