# hit-and-miss-feedback Specification

## Purpose

Makes every pop, miss and game over feel distinct through a matching visual effect, comic word, sound, screen
shake and vibration.

## Requirements

### Requirement: Pop feedback
Popping a target SHALL shatter it into pieces in its colour, show a small random comic word (such as "POP!" or
"BONK!") at that spot, play a pop sound with a random pitch, shake the screen slightly and give a light vibration.
The comic word SHALL be clearly smaller than the "MISS!" word, so streak accolades stay the main praise text.

#### Scenario: Pop
- **WHEN** the player pops a target
- **THEN** it shatters, a small comic word appears there, a pop is heard and a light vibration is felt

#### Scenario: Pop word is smaller than a miss
- **WHEN** a pop word and "MISS!" are shown
- **THEN** the pop word is noticeably smaller than "MISS!"

### Requirement: Miss feedback
An expiring target SHALL deflate, show "MISS!" in red at that spot, play a sad sound, shake the screen a little
and give a strong vibration, so a miss feels clearly different from a pop.

#### Scenario: Miss
- **WHEN** a target expires
- **THEN** it deflates with "MISS!", a sad sound and a strong vibration

### Requirement: Game-over feedback
When the run ends, every target still on screen SHALL shatter at once, the screen SHALL shake strongly and a
game-over sound SHALL play.

#### Scenario: Last life lost with targets on screen
- **WHEN** the run ends while 3 targets are visible
- **THEN** all 3 shatter together with a big shake and the game-over sound

### Requirement: Feedback respects the player's settings and device
Sounds SHALL follow the volume and sound on/off settings. Vibration SHALL only happen when enabled in Settings,
and SHALL do nothing, without errors, on devices that cannot vibrate. Android and iOS SHALL both give a light
vibration for pops and a strong one for misses.

#### Scenario: Device without a vibration motor
- **WHEN** a target is popped on a device with no vibrator
- **THEN** the pop's other feedback still happens and nothing fails
