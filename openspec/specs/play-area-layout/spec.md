# play-area-layout Specification

## Purpose

Fits the game to every phone and tablet screen: portrait only, clear of notches and system bars, and with
targets kept away from the HUD and the bottom edge.

## Requirements

### Requirement: Portrait only
The game SHALL always run in upright portrait orientation, on Android and iOS phones and tablets. It SHALL NOT
rotate to landscape or to upside-down portrait, whatever the device's rotation setting.

#### Scenario: Rotate the phone
- **WHEN** the player turns the phone sideways
- **THEN** the game stays in portrait

#### Scenario: Turn the phone upside down
- **WHEN** the player turns the phone upside down
- **THEN** the game stays in upright portrait

#### Scenario: iPad
- **WHEN** the game runs on an iPad held in landscape
- **THEN** the game still shows in portrait

### Requirement: Everything stays inside the safe area
All UI and the play area SHALL stay inside the device's safe area, clear of notches, rounded corners, punch-hole
cameras and the home indicator.

#### Scenario: Phone with a notch
- **WHEN** the game runs on a phone with a notch
- **THEN** no button, text or target sits under the notch

### Requirement: HUD band at the top
During a run, the top 10% of the safe area SHALL be a HUD band showing the pause icon, the score, the remaining
lives and the best score. Targets SHALL NOT appear in it.

#### Scenario: HUD visible
- **WHEN** a run is in progress
- **THEN** the pause icon, score, lives and best score are shown along the top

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

### Requirement: Layout adapts when the screen changes
When the screen size or safe area changes, the play area and UI SHALL be recomputed before the next frame of
play.

#### Scenario: Resize in a window
- **WHEN** the screen size changes while the game is running
- **THEN** the play area and UI are refitted to the new safe area

### Requirement: Level band at the bottom
During a run, the bottom 7% of the safe area SHALL be a level band showing the current level. Targets SHALL NOT
appear in it.

#### Scenario: Level visible
- **WHEN** a run is in progress
- **THEN** the level is shown at the bottom centre of the screen, below the play area
