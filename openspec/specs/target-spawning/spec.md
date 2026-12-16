# target-spawning Specification

## Purpose

Defines when new bubbles appear during a run: how often they spawn, how that pace ramps up with the level the
player earns, and the ceiling it never exceeds.

## Requirements

### Requirement: Every run starts at the slowest pace
Starting a new run SHALL reset the level to 1, so the pace starts again at 0.5 bubbles per second.

#### Scenario: Play again after game over
- **WHEN** a run ends at level 20 and the player starts a new run
- **THEN** the new run spawns at 0.5 bubbles per second

### Requirement: The first bubble appears immediately
The first bubble of a run SHALL appear on the first frame of play, without waiting a full spawn interval.

#### Scenario: Run start
- **WHEN** the player starts a run
- **THEN** a bubble is visible right away, and the next one follows after the current spawn interval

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
