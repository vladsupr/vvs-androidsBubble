# scoring-and-lives Specification

## Purpose

Defines how a run is scored and how it ends: points for pops, lives lost to misses, game over, and starting
a fresh run.

## Requirements

### Requirement: Each miss costs a life
A run SHALL start with 3 lives (the default), and every expired normal bubble SHALL cost one life. Evil bubbles SHALL
cost lives only through their own penalties (see evil-bubbles).

#### Scenario: Miss
- **WHEN** a normal bubble expires with 3 lives left
- **THEN** the player has 2 lives left and the run continues

#### Scenario: Evil escape without penalty
- **WHEN** a Wraith escapes with 3 lives left
- **THEN** the player still has 3 lives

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
Starting a run SHALL reset the score to 0, reset lives to the starting count (3 by default, even if the previous run
ended with more), clear every target and drop, and reset play time.

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** the score is 0, lives are full and the screen has no leftover targets

### Requirement: Each normal pop scores ten points
Every popped normal bubble SHALL add 10 points (the default) to the score of the current run. Evil bubbles SHALL
score their own points (see evil-bubbles).

#### Scenario: Normal pop
- **WHEN** the player pops a normal bubble
- **THEN** the score increases by 10

### Requirement: Score never drops below zero
Points taken away by evil bubbles SHALL never make the score negative; the score SHALL stop at 0.

#### Scenario: Imp steals from a small score
- **WHEN** an Imp escapes while the score is 20
- **THEN** the score becomes 0

### Requirement: Lives can be gained up to a maximum
Lives SHALL be gained only through effects such as the health drop, one at a time, up to a maximum of 5 (configurable).
A gain at the maximum SHALL have no effect.

#### Scenario: Gain at four lives
- **WHEN** the player gains a life with 4 lives
- **THEN** the player has 5 lives

#### Scenario: Already at the maximum
- **WHEN** a life would be gained with 5 lives
- **THEN** the player still has 5 lives

### Requirement: Long scores are shown in thousands
Wherever a score or best score is shown, up to 5 digits SHALL be written in full. Longer scores SHALL be shown in
thousands with one decimal and a "K", rounded down. In the HUD the score and the best score SHALL each stay on one line.

#### Scenario: Five digits
- **WHEN** the score is 99999
- **THEN** it is shown as "99999" on one line

#### Scenario: Six digits or more
- **WHEN** the score is 1000100
- **THEN** it is shown as "1000.1K" on one line
