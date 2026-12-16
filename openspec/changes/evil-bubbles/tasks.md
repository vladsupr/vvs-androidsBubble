# Tasks

## 1. Core foundations

- [x] 1.1 Change `PointsPerPop` to 10 and update existing tests; add the one-time ×10 high-score migration (version key) with tests for upgrade and second start. Verify: all EditMode tests pass headless.
- [x] 1.2 Extend `Target` with mutable position, velocity, HP, `IsEvil` and `EvilBubbleState`; keep normal targets' shrink and expiry unchanged. Verify: existing target-lifecycle tests pass unchanged.
- [x] 1.3 Extend `GameEvent` with `Value` and `EvilCue`, and `GameEventKind` with TargetHit, EvilEscaped, TargetDestroyed, ScoreChanged, LifeLost, TapMissed, EvilAnnounced, EvilCue. Verify: accolade tests still pass (streak ignores the new kinds).
- [x] 1.4 Add `Game.Core.Evil`: `EvilBubbleDefinition`, `BehaviorSpec`, behavior hook interfaces, `IEvilContext`, `EvilBubbleRegistry` with start-up validation, and `EvilSettings` in `GameConfig` (enabled, share, speed unit, intro gap of 3 levels, types). Verify: registry tests for unknown behavior/type ids, bad numbers and missing parameters.
- [x] 1.5 Integrate into `TapPopGame`: evil tick (movement, timers, escape detection), tap resolution (phased pass-through, invincible absorb, hits, pops, missed taps), removal queue for area effects, score clamping, target time scale, `IEvilContext` implementation, `ForceSpawnEvil`. Verify: tests for hits/HP, pass-through, absorb, missed taps, score never below 0, escape without penalty does not cost a life or reset the streak.
- [x] 1.6 Add `EvilBubbleSpawner`: unlocks with the one-new-type-per-3-levels gate, 27% share, weighted pick, on-screen limits, Lucifer exclusivity and 2 s announcement, spawn zones; no random draw when disabled or nothing unlocked. Verify: tests for unlock levels, share and weights over many seeded spawns, limits, exclusivity, and an identical target sequence with evil disabled vs. the pre-change spawner.

## 2. Behaviors and the six types

- [x] 2.1 Movement behaviors: rise, drift (bounce), hover, jitter, sine, wobble, avoidPointer, dash (with rage), stopAtTop. Verify: unit tests per behavior with a fixed random source.
- [x] 2.2 Hit, pop, escape, timed and miss behaviors: crack, teleport, fireRing, summonAtHp, split, areaExplosion (chained, immune flag), slowMotion, stealPoints, loseLife, stealScorePercent, phase, possess, speedUpOnMiss. Verify: unit tests per behavior.
- [x] 2.3 `EvilBubbleDefaults`: Imp, Wraith, Hydra, mini-Hydra, Hellbomb, Watcher Eye and Lucifer definitions with the brief's numbers, plus the "how to add an evil bubble" doc block with a Gremlin example. Verify: one scenario test per type matching each spec scenario (Imp steal, Wraith phase, Hydra split, Hellbomb combo and countdown, Watcher teleport and speed-up, Lucifer summon, ring, escape and slow motion).

## 3. Presentation

- [x] 3.1 `EvilSprites`/`EvilArt`: procedural faces per visual key (Imp, Wraith, Hydra, mini-Hydra, Hellbomb, Watcher Eye, Lucifer), crack overlay, outline ring and aura, swappable by key. Verify: compiles with no new warnings.
- [x] 3.2 `EvilBubbleViews`: pooled views (dark sphere, face, outline, aura, cracks, countdown digit, Wraith fade, Watcher pupil, Lucifer dash flash and fly-off); `TargetViews` skips evil targets; backdrop darkens while Lucifer is present. Verify: no per-frame allocations in the sync path.
- [x] 3.3 `EvilAudio`: clip by key from `Resources/Audio/Evil/` when present, procedural placeholders otherwise (giggle, whisper, laugh, growl, scream, explosion, teleport, split). Verify: muting in Settings silences them.
- [x] 3.4 Popups and texts: big "+N" for evil pops, red "−N" for steals, "LEGENDARY!", fiery "GODLIKE!", "Hell Freezes Over"; screen shakes and effects for explosions, rings and teleports. Verify: compiles; events map to the right popups.
- [x] 3.5 `EvilIntroBanner`: one-time intro per type (persisted) and Lucifer's warning on every announcement. Verify: shown once per type on a fresh install.
- [x] 3.6 Debug force-spawn on keys 1–6 in development builds only. Verify: release builds ignore the keys (`Debug.isDebugBuild` guard).

## 4. Docs and check

- [x] 4.1 README section "Evil bubbles" linking to the defaults doc block; AGENTS note on adding evil types and behaviors. Verify: links resolve.
- [x] 4.2 Full headless run: all EditMode tests pass, no warnings from `Assets/_Game`.
- [x] 4.3 Play mode check: each type via keys 1–6 (looks, sounds, mechanics), natural spawns from level 3 on, scores ×10, high scores converted once.
