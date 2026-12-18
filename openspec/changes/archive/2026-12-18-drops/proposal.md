# Proposal

## Why

Once a player is down to one or two lives, nothing can bring a life back, so a run usually ends shortly after. A rare
**health drop** gives a struggling player a chance to recover, and makes for a rewarding "catch it!" moment.
The game will also want other drops later (power-ups, score bonuses…), so the drop is built as a general,
data-driven system with health as its first kind, not as a one-off.

## What Changes

- **New universal drop system:** a drop is a small item that falls from the top of the play area straight down and
  is collected by tapping it. Every drop kind is data: a size, a fall speed, how long the top glows before it falls,
  a rule for when it appears, and an effect on collection. Adding a kind later is a new definition plus, if needed,
  one rule or effect class.
- **Drop flow:**
  1. A warning glow lights the top of the play area where the drop will appear, for 1 s.
  2. The drop falls from there to the bottom, fast (it crosses the play area in about 2 s).
  3. Tapping it collects it, and its effect applies. If it reaches the bottom, it's gone and costs nothing.
  4. Taps check drops before bubbles. Collecting a drop is not a pop and not a miss, and doesn't affect the streak.
- **Health drop**, the first kind:
  - Collecting it gives +1 life.
  - Lives can now go up to **5**; the run still starts with 3.
  - It only appears while the player has fewer than 5 lives, and the fewer lives they have, the more often it
    comes. On average it falls every **30 s at 1 life, 60 s at 2, 90 s at 3 and 150 s at 4**. Each drop comes at a
    random moment around that average, and the countdown adapts at once when lives change.
  - It's small (about 40% of a bubble's size), a gold, shining and blinking heart.
- **New gameplay events:** `DropIncoming` (the glow starts), `DropSpawned`, `DropCollected`, `DropMissed`, and
  `LifeGained` (a general event for any life gained).
- **HUD:** a collected heart flies into the hearts row and a new heart pops in. The row fits up to 5 hearts.

## Capabilities

### New Capabilities
- `drops`: the universal drop system (glow, fall, collect, miss, how taps treat drops, data-driven kinds) and the
  health drop's rules (when it appears, how often, its effect).
- `drop-presentation`: how drops look and sound: the top-area glow, the gold blinking heart, effects on collection
  and miss.

### Modified Capabilities
- `scoring-and-lives`: lives can be gained (up to a maximum of 5); a new run still starts with 3.
- `hit-and-miss-feedback`: a gained life shows a new heart popping into the row; up to 5 hearts fit in the HUD.

## Impact

- New `Core/Drops/` folder (definitions, rules, effects, the drop object and its spawner), plus `GameConfig.Drops`
  and `GameConfig.MaxLives`.
- `Core/TapPopGame.cs`: updates drops each tick, checks taps on drops first, publishes the new `GameEventKind` values.
- New `Runtime/Drops/` folder (a pooled drop view, the top glow, effects), wired in `GameController`.
- `Runtime/UI/LivesHearts.cs`: the gain animation, and a row that fits 5 hearts.
- New EditMode tests (`DropTests`).
