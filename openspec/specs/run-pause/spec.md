# run-pause Specification

## Purpose

Lets the player pause a run at any time, and pauses it automatically when they leave the app, so a run is
never lost to an interruption.

## Requirements

### Requirement: Pause button during a run
During a run, a pause icon SHALL be shown in the top-left corner of the screen, inside the safe area. Tapping it
SHALL pause the run.

#### Scenario: Pause by tapping
- **WHEN** the player taps the pause icon during a run
- **THEN** the run pauses and the pause screen appears

### Requirement: Paused state freezes the run
While paused, play time SHALL NOT advance, no targets SHALL spawn or expire, animations and effects SHALL freeze,
and game sounds SHALL be silenced. Taps on the pause screen SHALL NOT reach the game.

#### Scenario: Wait while paused
- **WHEN** a run is paused for one minute
- **THEN** no target expires, no life is lost and play time is unchanged when resumed

### Requirement: Frosted-glass pause screen
The pause screen SHALL show "PAUSED" over a blurred, slightly milky view of the frozen game, with RESUME and
MAIN MENU buttons, a play icon in the top-left corner where the pause icon was, and a settings (gear) icon in the
top-right corner.

#### Scenario: Pause screen contents
- **WHEN** the run is paused
- **THEN** the game behind is blurred and "PAUSED", RESUME, MAIN MENU, the play icon and the settings icon are
  visible

### Requirement: Resuming and leaving
RESUME or the play icon SHALL continue the run exactly where it stopped. MAIN MENU SHALL abandon the run without
recording its score.

#### Scenario: Resume
- **WHEN** the player taps RESUME
- **THEN** the run continues with the same score, lives, targets and pace

#### Scenario: Quit to menu
- **WHEN** the player taps MAIN MENU while paused
- **THEN** the main menu appears and the abandoned run's score is not added to the high scores

### Requirement: Automatic pause when leaving the app
If the app loses focus or goes to the background during a run (another app, the home screen, a call, the
notification shade), the run SHALL pause and stay paused when the player returns.

#### Scenario: Switch apps
- **WHEN** the player switches to another app mid-run and comes back
- **THEN** the pause screen is shown and nothing happened to the run in the meantime

### Requirement: Back button pauses and resumes
During a run, the back button (Android) or Escape key SHALL pause it; while paused it SHALL resume it.

#### Scenario: Back during a run
- **WHEN** the player presses back mid-run
- **THEN** the run pauses instead of ending

### Requirement: Settings from the pause screen
The settings icon on the pause screen SHALL open the Settings screen over the frosted glass while the run stays
frozen. Changes SHALL apply immediately, and the volume preview SHALL be audible. Leaving Settings SHALL return to
the pause screen with the run still paused and unchanged.

#### Scenario: Turn the sound down mid-run
- **WHEN** the player pauses, taps the settings icon, lowers the volume and taps BACK
- **THEN** the pause screen is shown again, the new volume is in effect, and RESUME continues the same run

#### Scenario: Run stays frozen
- **WHEN** Settings is open from the pause screen
- **THEN** no target spawns or expires and no life is lost
