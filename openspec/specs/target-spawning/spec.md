# target-spawning Specification

## Purpose

Defines when new bubbles appear during a run: how often they spawn, how that pace ramps up with play time,
and the ceiling it never exceeds.

## Requirements

### Requirement: Spawn pace follows time checkpoints
The spawn pace (bubbles per second) SHALL be 0.5 at the start of a run, 2 at 5 minutes of play, and 3 at
10 minutes of play. Between two checkpoints the pace SHALL change linearly with play time. The time between
two spawns SHALL be the inverse of the current pace.

#### Scenario: Start of a run
- **WHEN** a run has just started
- **THEN** the spawn pace is 0.5 bubbles per second (one bubble every 2 seconds)

#### Scenario: Five minutes in
- **WHEN** the run has been played for 5 minutes
- **THEN** the spawn pace is 2 bubbles per second (one bubble every 0.5 seconds)

#### Scenario: Ten minutes in
- **WHEN** the run has been played for 10 minutes
- **THEN** the spawn pace is 3 bubbles per second (one bubble about every 0.33 seconds)

#### Scenario: Between checkpoints
- **WHEN** the run has been played for 2.5 minutes
- **THEN** the spawn pace is 1.25 bubbles per second, halfway between the 0- and 5-minute paces

### Requirement: Spawn pace is capped after ten minutes
After 10 minutes of play the spawn pace SHALL stay at 3 bubbles per second and SHALL NOT increase further.

#### Scenario: Long run
- **WHEN** the run has been played for 20 minutes
- **THEN** the spawn pace is still 3 bubbles per second

### Requirement: Paused time does not advance the pace
Play time for the pace SHALL count only while the run is actively being played. Time spent paused or in the
background SHALL NOT advance the pace.

#### Scenario: Pause mid-run
- **WHEN** the player pauses at 1 minute of play, waits 3 minutes, and resumes
- **THEN** the spawn pace on resume is the 1-minute pace, not the 4-minute pace

### Requirement: Every run starts at the slowest pace
Starting a new run SHALL reset play time, so the pace starts again at 0.5 bubbles per second.

#### Scenario: Play again after game over
- **WHEN** a run ends after 7 minutes and the player starts a new run
- **THEN** the new run spawns at 0.5 bubbles per second

### Requirement: The first bubble appears immediately
The first bubble of a run SHALL appear on the first frame of play, without waiting a full spawn interval.

#### Scenario: Run start
- **WHEN** the player starts a run
- **THEN** a bubble is visible right away, and the next one follows after the current spawn interval
