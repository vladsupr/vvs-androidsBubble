# Spec Delta

## MODIFIED Requirements

### Requirement: A new run starts fresh
Starting a run SHALL reset the score to 0, reset lives to the starting count (3 by default, even if the previous run
ended with more), clear every target and drop, and reset play time.

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** the score is 0, lives are full and the screen has no leftover targets

## ADDED Requirements

### Requirement: Lives can be gained up to a maximum
Lives SHALL be gained only through effects such as the health drop, one at a time, up to a maximum of 5 (configurable).
A gain at the maximum SHALL have no effect.

#### Scenario: Gain at four lives
- **WHEN** the player gains a life with 4 lives
- **THEN** the player has 5 lives

#### Scenario: Already at the maximum
- **WHEN** a life would be gained with 5 lives
- **THEN** the player still has 5 lives
