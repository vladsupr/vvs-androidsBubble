# Design

## Context

`EvilBubbleSpawner.Choose` draws whether a regular spawn is evil and which type, by weight. A boss pick starts the
boss sequence in `VSTapGame.QueueBoss`. Nothing remembers which bosses a run has had.

## Goals / Non-Goals

**Goals:** every unlocked boss is met early, and the same boss doesn't come twice in a row, without changing how
often bosses come.

**Non-Goals:** no change to weights, the evil share, the cooldown or the boss sequence. No new settings: the rules
have no numbers to tune.

## Decisions

1. **A separate step after the pick.** `Choose` stays as it is. When it returns a boss, `VSTapGame` calls
   `EvilBubbleSpawner.VaryBoss(picked, level, met, lastBossId, onScreen, announced, random)`, which may return another
   boss. Keeping it separate leaves the regular draw and its tests untouched.
2. **"Unlocked" uses the effective unlock level** (with the new-type pacing), and "can appear" uses the existing
   `CanAppear` (limits and exclusivity), so a boss is never swapped in where it couldn't spawn.
3. **Unmet first, newest first, no random draw.** The choice is deterministic, so the guarantee holds.
4. **No-repeat re-pick by weight**, with one extra random draw only in that case. This changes the later random
   sequence only after a repeat would have happened, which is acceptable for a gameplay change.
5. **State in `VSTapGame`:** a `HashSet<string>` of met boss ids and the last boss id, set when a boss sequence
   starts (queued or forced) and cleared in `Restart`. No allocation per frame.

## Risks / Trade-offs

- Early levels now always show the newest boss first, which is a little more predictable. That is the intent: the
  player meets each boss as soon as it unlocks.
