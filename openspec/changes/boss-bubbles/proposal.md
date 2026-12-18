# Proposal

## Why

The evil bubbles you must pop to keep your lives (Hellbomb, Watcher Eye, Lucifer) now spawn in the middle of
ordinary bubbles, so their big moments get lost in the crowd. Making them **boss-bubbles** gives them a real stage:
the screen clears, a "BOSS" warning plays, and the player fights the boss one-on-one. The boss is a little tougher
and costs a life if the player lets it get away.

## What Changes

- New data flag on evil types: **boss**. The Hellbomb, the Watcher Eye and Lucifer are bosses by default.
- When a regular spawn picks a boss, a **boss sequence** starts instead of spawning it at once:
  1. **Clearing:** regular spawning stops. Bubbles already on screen carry on as usual (popped, expired or
     escaped) until none is left.
  2. **Warning:** once the screen is empty, a big "BOSS" message with the boss's name shows for 2 s.
  3. **Fight:** the boss appears alone. No regular spawns happen until it is popped or escapes. Bubbles it creates
     itself (Lucifer's Imps) still appear.
  4. Afterwards regular spawning resumes, and no new boss can be picked for a cooldown (30 s of play).
- Every boss costs 1 life if it escapes. This is new for the Watcher Eye, which gains `loseLife`.
- Bosses are a bit harder, with more HP and about 20% more speed:
  - **Hellbomb:** 3 HP (with cracks), speed 1.2x, countdown 6 s.
  - **Watcher Eye:** 4 HP, speed 1.45x (max 2.4x), lifetime 14 s.
  - **Lucifer:** 8 HP, much faster: speed 1.5x (rage 2.2x), dashes at 3.2x every 2 s (1.2 s in rage), lifetime 18 s
    (it still summons at 4 and 2 HP and rages below 3 HP). It also **teleports** to a different part of the screen
    every 3–5 s (0.35 s flash, then 0.3 s invincible).
- **BREAKING (spec):** Lucifer's own "Something wicked this way comes…" announcement is replaced by the boss warning,
  which every boss gets.
- New gameplay events on `TapPopGame.Event`: `BossQueued`, `BossIncoming` and `BossEnded`.
- Debug force-spawn of a boss (keys 4, 5 and 6) skips the clearing wait: the warning starts at once.

## Capabilities

### New Capabilities
- `boss-bubbles`: which evil types are bosses, the boss sequence (clearing, warning, fight, cooldown), escape penalty,
  and how it interacts with regular spawning.

### Modified Capabilities
- `evil-bubbles`: new numbers for the Hellbomb, Watcher Eye and Lucifer; the Watcher Eye's escape now costs a life;
  Lucifer's 2 s announcement is replaced by the boss warning.
- `evil-bubble-presentation`: the "BOSS" warning replaces the Lucifer-only warning; debug force-spawn of a boss
  starts its warning at once.

## Impact

- `Core/Evil/EvilBubbleDefinition.cs` (`IsBoss` flag; boss timings in `EvilSettings`), `EvilBubbleDefaults.cs`
  (new numbers), `EvilBubbleSpawner.cs` (bosses not eligible during a sequence or the cooldown).
- `Core/TapPopGame.cs`: the boss sequence state machine and its effect on regular spawns.
- `Core/GameEvent.cs`: new `GameEventKind` values.
- `Runtime/Evil/EvilPresenter.cs`, `EvilIntroBanner.cs`: the "BOSS" warning.
- `Tests/EditMode/EvilBubbleTests.cs`: new boss tests; existing Hellbomb, Watcher Eye and Lucifer tests updated for
  the new numbers.
- The specs `evil-bubbles` and `evil-bubble-presentation`.
