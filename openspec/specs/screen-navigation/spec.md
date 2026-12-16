# screen-navigation Specification

## Purpose

Defines the game's screens and how the player moves between them, including the platform rules for the back
button and quitting.

## Requirements

### Requirement: Main menu is the hub
The app SHALL open on the main menu, which offers START, HIGH SCORES and a settings (gear) icon in the top-right
corner. START SHALL begin a new run; the others SHALL open their screens.

#### Scenario: Launch
- **WHEN** the app starts
- **THEN** the main menu is shown with START, HIGH SCORES and the settings icon

### Requirement: Every secondary screen returns to the menu
The High Scores and Settings screens SHALL each have a BACK button that returns to the main menu. Returning to
the menu SHALL remove any targets left on screen.

#### Scenario: Back from Settings
- **WHEN** the player taps BACK on the Settings screen
- **THEN** the main menu is shown

### Requirement: Game-over screen
When a run ends, a game-over screen SHALL show the final score and its ranking with PLAY AGAIN and MAIN MENU
buttons. The buttons SHALL ignore taps for the first 0.6 seconds so a last frantic tap doesn't hit one.

#### Scenario: Frantic tap at game over
- **WHEN** the player taps where PLAY AGAIN appears within 0.6 seconds of the game ending
- **THEN** nothing happens, and a tap after that starts a new run

### Requirement: Back button
The back button (Android) or Escape key SHALL return to the main menu from High Scores, Settings and the
game-over screen, and pause or resume during a run.

#### Scenario: Back from High Scores
- **WHEN** the player presses back on the High Scores screen
- **THEN** the main menu is shown

### Requirement: Quitting follows platform rules
On Android, pressing back on the main menu SHALL close the app. On iOS the app SHALL never close itself.

#### Scenario: Android back on the menu
- **WHEN** an Android player presses back on the main menu
- **THEN** the app closes

#### Scenario: iOS
- **WHEN** the same action happens on iOS
- **THEN** the app stays open
