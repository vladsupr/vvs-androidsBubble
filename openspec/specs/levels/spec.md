# levels Specification

## Purpose

Gives each run a sense of progress: popped bubbles raise the level, the level sets the bubble pace, and the HUD
shows the level with a breaking-number animation whenever it goes up.

## Requirements

### Requirement: Popped bubbles raise the level
Every run SHALL start at level 1. Only popped bubbles SHALL count towards the next level; misses and taps on
empty space SHALL NOT. Going from level n to level n + 1 SHALL take 7 + 2n pops (9 pops for level 2, 11 more
for level 3, and so on), so level L is reached after 7(L - 1) + L(L - 1) pops in total. There SHALL be no
maximum level.

#### Scenario: First level-up
- **WHEN** the player pops the 9th bubble of a run
- **THEN** the level goes from 1 to 2

#### Scenario: Not quite there
- **WHEN** the player has popped 19 bubbles
- **THEN** the level is 2, and the 20th pop raises it to 3

#### Scenario: Misses don't count
- **WHEN** bubbles expire or the player taps empty space
- **THEN** the level does not change

#### Scenario: No ceiling
- **WHEN** the player keeps popping bubbles past level 28
- **THEN** the level keeps rising

### Requirement: A typical run reaches level 15 at about five minutes
The level steps SHALL be tuned so that a player who pops about 85% of the bubbles reaches level 15 at about
5 minutes of play (between 4 and 6 minutes).

#### Scenario: Simulated typical run
- **WHEN** a run is played for 5 minutes popping 6 of every 7 bubbles and letting the rest expire, with lives
  never running out
- **THEN** the level is between 13 and 17

### Requirement: A new run starts at level 1
Starting a run SHALL reset the level and the pops counted towards it.

#### Scenario: Play again
- **WHEN** a run ends at level 12 and the player starts a new run
- **THEN** the new run is at level 1 and needs 9 pops for level 2

### Requirement: Level shown at the bottom of the screen
During a run the current level SHALL be shown at the bottom centre of the screen as the word "LEVEL" followed by
the number, centred together. It SHALL stay inside the level band below the play area and SHALL NOT react to taps.

#### Scenario: Run starts
- **WHEN** a run starts
- **THEN** "LEVEL 1" is shown at the bottom centre

### Requirement: Level-up breaks the old number
When the level goes up, the old number SHALL pulse briefly, crack in two, and its halves SHALL fall apart and fade
out within about one second, while the new number punches in at the same spot. The animation SHALL freeze while
the game is paused. Starting a new run SHALL show level 1 at once, without the breaking animation.

#### Scenario: Level 4 to 5
- **WHEN** the player reaches level 5
- **THEN** the "4" cracks and falls apart, and "5" appears in its place

#### Scenario: Paused mid-animation
- **WHEN** the player pauses while the old number is falling apart
- **THEN** the pieces stay where they are until the game is resumed

#### Scenario: New run
- **WHEN** a new run starts after a game over at level 9
- **THEN** level 1 is shown straight away, with no breaking number
