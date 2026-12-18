# Tasks

Code compiles only inside Unity: after each group, focus the Editor and check `Logs/Editor.log` for `error CS` and
new warnings, then run the EditMode tests (Test Runner window, or `./build.ps1 test` with the Editor closed).

## 1. Boss data

- [x] 1.1 Add `IsBoss` to `EvilBubbleDefinition` and `BossWarningSeconds` (2) and `BossCooldownSeconds` (30) to
  `EvilSettings`, with XML docs; verify the project compiles with no new warnings.
- [x] 1.2 Make the registry validation (`EvilBubbleRegistry.Validate`, run by `CreateDefault`) reject a boss with no `loseLife` behavior, with an error naming
  the type; verify with a new test in `EvilBubbleTests` that registers such a definition and expects the error.
- [x] 1.3 Retune `EvilBubbleDefaults` per design §7 (bosses flagged; Hellbomb 3 HP + `crack`, 1.2x, 6 s; Watcher Eye
  4 HP, 1.45x / 2.4x, 14 s, + `loseLife`; Lucifer 8 HP, 1.5x / 3.2x, 18 s, dash 3.2 every 2 s (rage 1.2 s), rage base 2.2, `teleportEvery` 3–5 s, `AnnounceSeconds` 0), and update the "how to add a type" doc comment to mention `IsBoss`; verify with a
  test that the Hellbomb, Watcher Eye and Lucifer are bosses and the other types are not.
- [x] 1.4 Update the existing Hellbomb, Watcher Eye and Lucifer tests to the new numbers (3 taps to pop a Hellbomb,
  6 s countdown, Lucifer 8 HP, escape after 18 s), and add a test that an escaping Watcher Eye costs
  a life; verify that all `EvilBubbleTests` pass.

## 2. Boss sequence in the game rules

- [x] 2.1 Add `GameEventKind.BossQueued`, `BossIncoming` and `BossEnded` (value 1 = popped) with docs; verify that it
  compiles and that `AccoladeTests` still pass.
- [x] 2.2 Add the `bossesAllowed` parameter to `EvilBubbleSpawner.Choose`, skipping boss types when it is false;
  verify with a test that at level 30 with bosses not allowed, 2000 choices contain no boss, and that the existing
  spawner tests still pass.
- [x] 2.3 Add `BossPhase` and the state machine to `TapPopGame` (`Clearing` → `Warning` → `Fight` → cooldown; see
  design §2), with the public `BossPhase` and `PendingBoss` properties; reset them in `Restart` and `EndGame`. Verify
  with tests: picking a boss stops regular spawns and publishes `BossQueued`; the warning starts only once the screen
  is empty; the boss appears `BossWarningSeconds` later; there are no regular spawns during the fight while summoned
  Imps still appear; popping the boss publishes `BossEnded` (1) and spawning resumes one interval later; an escape
  publishes `BossEnded` (0) and costs a life.
- [x] 2.4 Enforce the cooldown: no boss is picked within `BossCooldownSeconds` of play after a fight; verify with a
  test that advances time just under and just over the cooldown.
- [x] 2.5 Make `ForceSpawnEvil` on a boss go straight to `Warning` (and ignore it while a sequence is running);
  replace `Lucifer_IsAnnouncedTwoSecondsAhead` with a test that forcing Lucifer publishes `BossIncoming` and it
  appears 2 s later. Verify the tests pass.
- [x] 2.6 Verify the "disabled" test (evil off, same spawns and random sequence) and a test that game over while
  `Clearing`, followed by a restart, leaves the phase at `None` both still pass.

- [x] 2.7 Move the teleport jump into a shared helper, and add the timed `teleportEvery` behavior (registered by
  id; see design §8) to Lucifer. Verify that the Watcher Eye teleport test still passes, and add a test that a lone
  Lucifer teleports at least 25% of the height within 5 s, absorbing taps while it flashes.

## 3. Presentation

- [ ] 3.1 Add `EvilIntroBanner.ShowBoss(name, seconds)`: a large "BOSS" text with the flame gradient and the name on a
  second line, not blocking taps, cleared by `Clear()`. Verify by eye in Play mode (press 6 in a development run).
- [ ] 3.2 Handle `BossIncoming` in `EvilPresenter` (banner, red flash, light shake for the warning, the type's
  laugh), and remove the Lucifer-only "Something wicked this way comes…" text. Verify in Play mode that keys 4, 5
  and 6 show "BOSS" + the name for 2 s and the boss then appears, and that natural bosses (debug-raise the level, or
  play to level 12+) wait for an empty screen first.
- [ ] 3.3 Check on a phone-sized Game view (1080x1920 and a notched safe area) that the boss text stays inside the
  safe area and doesn't overlap the HUD or the intro banner; verify by screenshot.

## 4. Integration

- [x] 4.1 Run the full EditMode suite and confirm a clean `Logs/Editor.log` (no `error CS`, no new analyzer warnings
  such as UAL0010/UAL0013); record the result.
- [x] 4.2 Run `npx -y @fission-ai/openspec@2.4.1 validate boss-bubbles` and fix any errors (the long-"Hellbomb"-text warning is expected: that requirement already exists and is kept whole).

## Workflow follow-up

- Archive the change (`/openspec-archive-change`) after the user has playtested and approved it.
