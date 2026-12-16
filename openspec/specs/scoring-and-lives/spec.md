# scoring-and-lives Specification

## Purpose

Defines how a run is scored and how it ends: points for pops, lives lost to misses, game over, and starting
a fresh run.

## Requirements

### Requirement: Each pop scores a point
Every popped target SHALL add 1 point (the default) to the score of the current run.

#### Scenario: Pop
- **WHEN** the player pops a target
- **THEN** the score increases by 1

### Requirement: Each miss costs a life
A run SHALL start with 3 lives (the default), and every expired target SHALL cost one life.

#### Scenario: Miss
- **WHEN** a target expires with 3 lives left
- **THEN** the player has 2 lives left and the run continues

### Requirement: Losing the last life ends the run
When the last life is lost, the run SHALL end immediately: all remaining targets are removed, no more targets
spawn, and taps no longer score.

#### Scenario: Last life lost
- **WHEN** a target expires while the player has 1 life left
- **THEN** the run is over, the screen is cleared of targets and further taps score nothing

### Requirement: The final score is offered to the high-score table
When a run ends, its final score SHALL be submitted to the high-score table exactly once.

#### Scenario: Game over
- **WHEN** a run ends with a score of 12
- **THEN** 12 is submitted to the high-score table once

### Requirement: A new run starts fresh
Starting a run SHALL reset the score to 0, restore all lives, clear every target and reset play time.

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** the score is 0, lives are full and the screen has no leftover targets
