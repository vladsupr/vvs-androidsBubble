# Proposal

## Why

Bosses are picked by weight alone (Hellbomb 6, Watcher Eye 4, Lucifer 2), so a run is mostly Hellbombs. A player
reached level 29 without ever meeting the Watcher Eye. Over 300 simulated runs to level 29 that happens in 3% of runs,
and Lucifer is only 10% of all bosses. Rare bosses feel missing, and the same boss twice in a row feels repetitive.

## What Changes

- **First meeting guaranteed:** when a regular spawn picks a boss and an unlocked boss has not appeared yet this run,
  that boss comes instead. If several have not appeared, the most recently unlocked one comes first. So the Watcher
  Eye is met as the first boss after level 15, and Lucifer as the first boss after level 20.
- **No repeats:** once every unlocked boss has appeared, a boss is never picked twice in a row. The pick moves to
  another unlocked boss, by weight, when one can appear.
- When a boss is picked, how often and when stay the same (evil share, weights, cooldown, waiting for an empty
  screen). Only *which* boss changes. Forced bosses (debug keys) count as met.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `boss-bubbles`: adds the "Every boss is met early" and "No boss twice in a row" requirements.

## Impact

- `Core/Evil/EvilBubbleSpawner`: a `VaryBoss` step applied after the weighted pick.
- `Core/VSTapGame`: remembers the bosses met this run and the last boss; resets them with the run.
- `Tests/EditMode/EvilBubbleTests`: tests for both rules.
