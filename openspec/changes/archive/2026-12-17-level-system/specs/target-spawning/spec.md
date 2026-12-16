## ADDED Requirements

### Requirement: Spawn pace follows level checkpoints
The spawn pace (bubbles per second) SHALL be 0.5 at level 1, 2 at level 15 and 3 at level 28. Between two
checkpoints the pace SHALL change linearly with the level. The time between two spawns SHALL be the inverse of
the current pace. Play time on its own SHALL NOT change the pace.

#### Scenario: Start of a run
- **WHEN** a run has just started (level 1)
- **THEN** the spawn pace is 0.5 bubbles per second (one bubble every 2 seconds)

#### Scenario: Level 15
- **WHEN** the player reaches level 15
- **THEN** the spawn pace is 2 bubbles per second

#### Scenario: Level 28
- **WHEN** the player reaches level 28
- **THEN** the spawn pace is 3 bubbles per second

#### Scenario: Between checkpoints
- **WHEN** the player is at level 8
- **THEN** the spawn pace is 1.25 bubbles per second, halfway between the level-1 and level-15 paces

#### Scenario: Time alone does not speed up
- **WHEN** the player pops nothing for 5 minutes (with lives to spare)
- **THEN** the spawn pace is still 0.5 bubbles per second

### Requirement: Spawn pace is capped from level 28
From level 28 on, the spawn pace SHALL stay at 3 bubbles per second and SHALL NOT increase further, however high
the level goes.

#### Scenario: Very high level
- **WHEN** the player is at level 40
- **THEN** the spawn pace is still 3 bubbles per second

## MODIFIED Requirements

### Requirement: Every run starts at the slowest pace
Starting a new run SHALL reset the level to 1, so the pace starts again at 0.5 bubbles per second.

#### Scenario: Play again after game over
- **WHEN** a run ends at level 20 and the player starts a new run
- **THEN** the new run spawns at 0.5 bubbles per second

## REMOVED Requirements

### Requirement: Spawn pace follows time checkpoints
**Reason**: The pace is now driven by the level the player earns, not by play time.
**Migration**: Replaced by "Spawn pace follows level checkpoints"; level 15 and 28 land near the old 5- and
10-minute checkpoints for a typical player.

### Requirement: Spawn pace is capped after ten minutes
**Reason**: The cap is now expressed as a level.
**Migration**: Replaced by "Spawn pace is capped from level 28".

### Requirement: Paused time does not advance the pace
**Reason**: Play time no longer drives the pace, so pausing cannot change it; the level only changes on pops.
**Migration**: Pausing still freezes the run (see run-pause); no replacement needed here.
