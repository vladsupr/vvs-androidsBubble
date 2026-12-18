# Design

## Context

Evil bubbles are data (`EvilBubbleDefinition`) plus behaviors. `EvilBubbleSpawner.Choose` decides, on each regular
spawn, whether to spawn an evil type and which one. `TapPopGame.Tick` drives the spawn timer, the
announcements (`_announced`, currently only Lucifer's 2 s) and the evil updates. The presentation (`EvilPresenter`,
`EvilIntroBanner`) reacts only to `TapPopGame.Event`. Ability-made bubbles go through `IEvilContext.SpawnEvil` and
never touch the spawn timer. See proposal.md for the motivation and the specs for the required behavior.

## Goals / Non-Goals

**Goals:**
- A boss sequence inside `TapPopGame` (pure Core, fully covered by EditMode tests).
- Bosses stay data: one flag on the definition, plus numbers in `EvilSettings`.
- Keep the plain game's random sequence unchanged when evil bubbles are disabled.

**Non-Goals:**
- New art for bosses, a boss health bar or a boss music track.
- Changing how normal bubbles behave while a boss waits (they still expire and cost lives).
- Making the hit area smaller: "harder" comes only from HP and speed.

## Decisions

### 1. `IsBoss` flag on the definition, validated by the registry
`EvilBubbleDefinition.IsBoss` (bool). `EvilBubbleRegistry.RegisterDefinition` rejects a boss that has no `loseLife`
escape behavior, so "every boss costs a life when it escapes" holds as data without the rule applying an extra,
hidden penalty. *Alternative:* the game takes a life from any escaping boss by rule. Rejected because the Hellbomb
and Lucifer already have `loseLife`, so this would either double the penalty or need a special case.

### 2. A small state machine in `TapPopGame`
`BossPhase { None, Clearing, Warning, Fight }` plus `PendingBoss` (definition), the boss `Target`, a warning timer
and a cooldown timer, all reset in `Restart` and `EndGame`.
- **Spawn:** when `Choose` returns a boss, set `Clearing` and publish `BossQueued` (tag = id). Nothing spawns.
- **Tick:** while the phase is not `None`, the spawn timer does not spawn. In `Clearing`, after `FlushRemovals`, if
  `_targets` and `_announced` are both empty, switch to `Warning` with `EvilSettings.BossWarningSeconds` (2 s) and
  publish `BossIncoming` (tag = id). When the warning ends, `SpawnEvilInZone(boss)`, keep the target, and switch to
  `Fight`.
- **End:** `PopTarget`, `Escape` and `DestroyTarget` check `target == _bossTarget`. They publish `BossEnded`
  (value 1 = popped, 0 = otherwise), set `None`, start the cooldown (`EvilSettings.BossCooldownSeconds`, 30 s,
  counted down with real play time) and set `_spawnTimer = CurrentSpawnInterval`.
- Bosses ignore `AnnounceSeconds`: the boss warning replaces it. Lucifer's `AnnounceSeconds` becomes 0, and the
  general announcement mechanism stays for non-boss types.

*Alternative:* model the wait as a long `Announce`. Rejected because announcements are timed, not condition-based,
and they don't pause spawning.

### 3. The spawner leaves bosses out on request
`Choose(level, onScreen, announced, random, bossesAllowed)`. When `bossesAllowed` is false (any phase other than
`None`, or the cooldown is running), boss types are skipped when building the eligible list. The share roll happens
exactly as before, so the random draws stay the same apart from the weights. In the `Clearing`, `Warning` and
`Fight` phases the game never calls `Choose` at all, because spawning is stopped.

### 4. Events
Add `GameEventKind.BossQueued`, `BossIncoming` and `BossEnded`, following the rule that every happening is
published. Accolade rules ignore kinds they don't know about, so nothing else needs wiring.

### 5. Debug force-spawn
`ForceSpawnEvil` on a boss: if no boss sequence is running, go straight to `Warning`, skipping `Clearing`. Otherwise,
do nothing. Bubbles already on screen stay, which is fine for debugging.

### 6. Presentation
`EvilPresenter` handles `BossIncoming`: `EvilIntroBanner.ShowBoss(name, seconds)` shows "BOSS" (large, flame
gradient, reusing the warning text) and the name on a second line, plus the red flash, a light shake for the whole
warning and the type's laugh. The "Something wicked this way comes…" warning is removed together with its
`EvilAnnounced` handling for Lucifer (the handler stays for any future announced type). The one-time intro still
fires on `TargetSpawned`, so it follows the warning.

### 7. Tuning (data only, in `EvilBubbleDefaults`)
| Type | HP | Speed | Max | Lifetime | Other |
|---|---|---|---|---|---|
| Hellbomb | 1 → 3 | 1.0 → 1.2 | 1.2 | 4 → 6 | + `crack` |
| Watcher Eye | 3 → 4 | 1.2 → 1.45 | 2.0 → 2.4 | 12 → 14 | + `loseLife` |
| Lucifer | 6 → 8 | 1.0 → 1.5 | 2.2 → 3.2 | 15 → 18 | dash 3.2 every 2 s (rage 1.2 s), rage base 2.2 (rage below 3 HP and summons at 4 and 2 HP unchanged), + `teleportEvery`, announce 0 |

### 8. Lucifer's timed teleport: a new `teleportEvery` behavior sharing the jump with `teleport`
The Watcher Eye's on-hit teleport (flash, hidden and invincible, reappear far away, invincible for a while) moves
into a shared helper. `teleport` (on hit) and a new timed `teleportEvery` (every `intervalMin`–`intervalMax` s,
with `minDistanceFraction`, `flash` and `invincible`) both use it. The presentation already reacts to
`Teleporting`, `TeleportOut` and `TeleportIn`, so it needs no change. Lucifer: every 3–5 s, at least 0.25 of the
height away, 0.35 s flash, 0.3 s invincible. The timer does not run while a teleport is in progress.
*Alternative:* add a timer to `teleport`. Rejected because one behavior with two triggers is harder to reuse.

## Risks / Trade-offs

- [The clearing wait can be long (up to ~15 s when a slow evil bubble is on screen), and the screen feels empty while
  it drains] → Spawning stops, so the remaining bubbles drain quickly. If playtests show this is too slow, a later
  change can add a cap that removes leftover evil bubbles.
- [With spawning paused during a fight, the time spent on bosses slows level progress] → The cooldown keeps bosses
  rare, and bosses give big points.
- [The Hellbomb's blast combo rarely matters when it is alone] → Accepted. It still blasts Lucifer's summons or
  leftovers in debug, and the rule stays as it is.
- [Existing tests assume the old numbers (Hellbomb 1 HP, Lucifer summons at 4 HP, escape after 15 s)] → They are
  updated in the same change.
- [The intro banner and the boss text could overlap on a boss's first appearance] → The intro shows only when the
  boss spawns, after the warning has ended.
