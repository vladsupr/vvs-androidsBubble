# Spec Delta

## ADDED Requirements

### Requirement: A lost life flies to its heart
When a life is lost and the run continues, a red heart SHALL fly from the spot where the life was lost (the expired or
escaped bubble) into the HUD's row of hearts within about half a second. The screen edges SHALL flash red at the same
time. This applies the same way to normal bubbles and to evil bubbles that cost a life.

#### Scenario: Normal bubble expires
- **WHEN** a normal bubble expires in the middle of the screen while the player has 3 lives
- **THEN** a red heart flies from that bubble's spot to the third heart in the row, and the screen edges flash red

#### Scenario: Boss escapes
- **WHEN** a Watcher Eye escapes while the player has 2 lives
- **THEN** a red heart flies from where it left to the second heart, and the screen edges flash red

#### Scenario: Last life
- **WHEN** the last life is lost
- **THEN** no heart flies; the run ends with the game-over feedback

## MODIFIED Requirements

### Requirement: A lost life breaks its heart
When a life is lost, the heart for that life SHALL pulse briefly, crack in two, and its halves SHALL fall apart
and fade out within about one second, leaving its place empty. When a heart flies in for that life, the heart SHALL
start breaking when the flying heart arrives; otherwise it SHALL break at once. The remaining hearts SHALL keep their
positions. Starting a new run SHALL show all hearts whole again.

#### Scenario: Miss with 3 lives
- **WHEN** a target expires while the player has 3 lives
- **THEN** the third heart cracks when the flying heart reaches it, its halves fall apart and disappear, and 2 whole
  hearts remain in place

#### Scenario: Last life lost
- **WHEN** the last life is lost
- **THEN** the last heart breaks at once while the game-over screen appears

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** all hearts are whole again
