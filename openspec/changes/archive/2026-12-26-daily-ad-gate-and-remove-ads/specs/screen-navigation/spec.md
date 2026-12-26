# Spec Delta

## MODIFIED Requirements

### Requirement: Main menu is the hub
The app SHALL open on the main menu, which offers START, HIGH SCORES, REMOVE ADS (while ads are not removed and the store
has the product, see remove-ads-purchase) and a settings (gear) icon in the top-right corner. START SHALL begin a new
run, or open the ad offer when the day's free runs are used up (see ad-gate). REMOVE ADS SHALL start the purchase; the
others SHALL open their screens.

#### Scenario: Launch
- **WHEN** the app starts
- **THEN** the main menu is shown with START, HIGH SCORES and the settings icon, and with REMOVE ADS while ads are not
  removed and the store has the product

#### Scenario: Start after the free runs
- **WHEN** the day's free runs are used up, an ad is available and the player taps START
- **THEN** the ad offer opens over the main menu

### Requirement: Game-over screen
When a run ends, a game-over screen SHALL show the final score and its ranking with PLAY AGAIN and MAIN MENU
buttons. The buttons SHALL ignore taps for the first 0.6 seconds so a last frantic tap doesn't hit one. PLAY AGAIN SHALL
begin a new run, or open the ad offer when the day's free runs are used up (see ad-gate).

#### Scenario: Frantic tap at game over
- **WHEN** the player taps where PLAY AGAIN appears within 0.6 seconds of the game ending
- **THEN** nothing happens, and a tap after that starts a new run (or opens the ad offer when the day's free runs are
  used up)

### Requirement: Back button
The back button (Android) or Escape key SHALL do the same as BACK on High Scores, Settings and the game-over screen
(returning to the main menu, or to the pause screen for Settings opened from it), and pause or resume during a run. On
the ad offer it SHALL do the same as NOT NOW, and while an ad is on screen it SHALL be left to the ad.

#### Scenario: Back from High Scores
- **WHEN** the player presses back on the High Scores screen
- **THEN** the main menu is shown

#### Scenario: Back from Settings opened while paused
- **WHEN** the player presses back on Settings opened from the pause screen
- **THEN** the pause screen is shown

#### Scenario: Back on the ad offer
- **WHEN** the player presses back while the ad offer is open
- **THEN** the offer closes and the screen it was opened from is shown, with no run started
