## MODIFIED Requirements

### Requirement: Every secondary screen returns to the menu
The High Scores and Settings screens SHALL each have a BACK button. BACK on High Scores, and on Settings opened from
the main menu, SHALL return to the main menu; BACK on Settings opened from the pause screen SHALL return to the
pause screen. Returning to the menu SHALL remove any targets left on screen.

#### Scenario: Back from Settings
- **WHEN** the player opened Settings from the main menu and taps BACK
- **THEN** the main menu is shown

#### Scenario: Back from Settings opened while paused
- **WHEN** the player opened Settings from the pause screen and taps BACK
- **THEN** the pause screen is shown and the run is still paused

### Requirement: Back button
The back button (Android) or Escape key SHALL do the same as BACK on High Scores, Settings and the game-over screen
(returning to the main menu, or to the pause screen for Settings opened from it), and pause or resume during a run.

#### Scenario: Back from High Scores
- **WHEN** the player presses back on the High Scores screen
- **THEN** the main menu is shown

#### Scenario: Back from Settings opened while paused
- **WHEN** the player presses back on Settings opened from the pause screen
- **THEN** the pause screen is shown
