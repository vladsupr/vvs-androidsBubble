# Spec Delta

## MODIFIED Requirements

### Requirement: Lives shown as swaying hearts
During a run the HUD SHALL show one heart per remaining life, up to 5 hearts, all fitting between the score and the
best score. Every heart SHALL slowly sway from side to side, each slightly out of step with its neighbours. The hearts
SHALL NOT react to taps and SHALL freeze while the game is paused.

#### Scenario: Run starts
- **WHEN** a run starts with 3 lives
- **THEN** 3 whole hearts are shown in the HUD, gently swaying

#### Scenario: Paused
- **WHEN** the player pauses the game
- **THEN** the hearts stop swaying until the game is resumed

#### Scenario: Five lives
- **WHEN** the player has 5 lives
- **THEN** 5 hearts are shown, none overlapping the score or the best score

## ADDED Requirements

### Requirement: A gained life pops in a new heart
When a life is gained, a new heart SHALL pop into the next place in the row (growing in with a short golden flash),
and the existing hearts SHALL make room for it if needed.

#### Scenario: Health drop caught at 2 lives
- **WHEN** the player collects a health drop with 2 lives
- **THEN** a third heart pops into the row with a golden flash, next to the other two
