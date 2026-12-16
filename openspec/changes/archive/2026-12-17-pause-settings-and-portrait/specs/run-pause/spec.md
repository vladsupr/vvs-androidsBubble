## MODIFIED Requirements

### Requirement: Frosted-glass pause screen
The pause screen SHALL show "PAUSED" over a blurred, slightly milky view of the frozen game, with RESUME and
MAIN MENU buttons, a play icon in the top-left corner where the pause icon was, and a settings (gear) icon in the
top-right corner.

#### Scenario: Pause screen contents
- **WHEN** the run is paused
- **THEN** the game behind is blurred and "PAUSED", RESUME, MAIN MENU, the play icon and the settings icon are
  visible

## ADDED Requirements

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
