## RENAMED Requirements

- FROM: `### Requirement: Spawn pace is capped from level 28`
- TO: `### Requirement: Spawn pace is capped from level 55`

## MODIFIED Requirements

### Requirement: Spawn pace is capped from level 55
From level 55 on, the spawn pace SHALL stay at 3 bubbles per second and SHALL NOT increase further, however high
the level goes.

#### Scenario: Very high level
- **WHEN** the player is at level 70
- **THEN** the spawn pace is still 3 bubbles per second

## REMOVED Requirements

### Requirement: Spawn pace follows level checkpoints
**Reason**: The checkpoints moved to twice as many levels (29 and 55).
**Migration**: See "Spawn pace follows the slower level checkpoints".

## ADDED Requirements

### Requirement: Spawn pace follows the slower level checkpoints
The spawn pace (bubbles per second) SHALL be 0.5 at level 1, 2 at level 29 and 3 at level 55. Between two
checkpoints the pace SHALL change linearly with the level. The time between two spawns SHALL be the inverse of
the current pace. Play time on its own SHALL NOT change the pace.

#### Scenario: Start of a run
- **WHEN** a run has just started (level 1)
- **THEN** the spawn pace is 0.5 bubbles per second (one bubble every 2 seconds)

#### Scenario: Level 29
- **WHEN** the player reaches level 29
- **THEN** the spawn pace is 2 bubbles per second

#### Scenario: Level 55
- **WHEN** the player reaches level 55
- **THEN** the spawn pace is 3 bubbles per second

#### Scenario: Between checkpoints
- **WHEN** the player is at level 15
- **THEN** the spawn pace is 1.25 bubbles per second, halfway between the level-1 and level-29 paces

#### Scenario: Time alone does not speed up
- **WHEN** the player pops nothing for 5 minutes (with lives to spare)
- **THEN** the spawn pace is still 0.5 bubbles per second
