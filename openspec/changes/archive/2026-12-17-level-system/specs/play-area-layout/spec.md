## ADDED Requirements

### Requirement: Level band at the bottom
During a run, the bottom 7% of the safe area SHALL be a level band showing the current level. Targets SHALL NOT
appear in it.

#### Scenario: Level visible
- **WHEN** a run is in progress
- **THEN** the level is shown at the bottom centre of the screen, below the play area

## MODIFIED Requirements

### Requirement: Margins keep targets clear of the HUD and bottom edge
The play area SHALL leave a gap of 4% of the safe-area height below the HUD band and a gap of 4% above the level
band at the bottom of the safe area, so bubbles, even while animating, don't cover the HUD or the level, or reach
the bottom edge.

#### Scenario: Target near the top
- **WHEN** a target spawns as high as allowed
- **THEN** a visible gap remains between it and the score, pause icon and best score

#### Scenario: Target near the bottom
- **WHEN** a target spawns as low as allowed
- **THEN** a visible gap remains between it and the level
