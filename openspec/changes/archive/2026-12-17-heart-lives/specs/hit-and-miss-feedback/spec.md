## ADDED Requirements

### Requirement: Lives shown as swaying hearts
During a run the HUD SHALL show one heart per remaining life. Every heart SHALL slowly sway from side to side,
each slightly out of step with its neighbours. The hearts SHALL NOT react to taps and SHALL freeze while the game
is paused.

#### Scenario: Run starts
- **WHEN** a run starts with 3 lives
- **THEN** 3 whole hearts are shown in the HUD, gently swaying

#### Scenario: Paused
- **WHEN** the player pauses the game
- **THEN** the hearts stop swaying until the game is resumed

### Requirement: A lost life breaks its heart
When a life is lost, the heart for that life SHALL pulse briefly, crack in two, and its halves SHALL fall apart
and fade out within about one second, leaving its place empty. The remaining hearts SHALL keep their positions.
Starting a new run SHALL show all hearts whole again.

#### Scenario: Miss with 3 lives
- **WHEN** a target expires while the player has 3 lives
- **THEN** the third heart cracks, its halves fall apart and disappear, and 2 whole hearts remain in place

#### Scenario: Last life lost
- **WHEN** the last life is lost
- **THEN** the last heart breaks the same way while the game-over screen appears

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** all hearts are whole again
