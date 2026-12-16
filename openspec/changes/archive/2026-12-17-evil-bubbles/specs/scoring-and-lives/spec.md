## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Each miss costs a life
A run SHALL start with 3 lives (the default), and every expired normal bubble SHALL cost one life. Evil bubbles SHALL
cost lives only through their own penalties (see evil-bubbles).

#### Scenario: Miss
- **WHEN** a normal bubble expires with 3 lives left
- **THEN** the player has 2 lives left and the run continues

#### Scenario: Evil escape without penalty
- **WHEN** a Wraith escapes with 3 lives left
- **THEN** the player still has 3 lives

## REMOVED Requirements

### Requirement: Each pop scores a point
**Reason**: Normal pops are now worth 10 points so evil bubble points (30–666) fit the same scale.
**Migration**: Replaced by "Each normal pop scores ten points"; stored high scores are converted (see high-scores).
