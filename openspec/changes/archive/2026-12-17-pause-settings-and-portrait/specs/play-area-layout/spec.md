## MODIFIED Requirements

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
