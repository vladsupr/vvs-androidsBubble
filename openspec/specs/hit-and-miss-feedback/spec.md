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

### Requirement: Lives shown as swaying hearts
During a run the HUD SHALL show one heart per remaining life, up to 5 hearts, all fitting between the score and the
best score. Every heart SHALL slowly sway from side to side, each slightly out of step with its neighbours. The hearts
SHALL NOT react to taps and SHALL freeze while the game is paused.

#### Scenario: Run starts
- **WHEN** a run starts with 3 lives
- **THEN** 3 whole hearts are shown in the HUD, gently swaying

#### Scenario: Paused
- **WHEN** the player pauses the game
- **THEN** the hearts stop swaying until the game is resumed

#### Scenario: Five lives
- **WHEN** the player has 5 lives
- **THEN** 5 hearts are shown, none overlapping the score or the best score

### Requirement: A lost life breaks its heart
When a life is lost, the heart for that life SHALL pulse briefly, crack in two, and its halves SHALL fall apart
and fade out within about one second, leaving its place empty. When a heart flies in for that life, the heart SHALL
start breaking when the flying heart arrives; otherwise it SHALL break at once. The remaining hearts SHALL keep their
positions. Starting a new run SHALL show all hearts whole again.

#### Scenario: Miss with 3 lives
- **WHEN** a target expires while the player has 3 lives
- **THEN** the third heart cracks when the flying heart reaches it, its halves fall apart and disappear, and 2 whole
  hearts remain in place

#### Scenario: Last life lost
- **WHEN** the last life is lost
- **THEN** the last heart breaks at once while the game-over screen appears

#### Scenario: Play again
- **WHEN** the player starts a new run after a game over
- **THEN** all hearts are whole again

### Requirement: A lost life flies to its heart
When a life is lost and the run continues, a red heart SHALL fly from the spot where the life was lost (the expired or
escaped bubble) into the HUD's row of hearts within about half a second. The screen edges SHALL flash red at the same
time. This applies the same way to normal bubbles and to evil bubbles that cost a life.

#### Scenario: Normal bubble expires
- **WHEN** a normal bubble expires in the middle of the screen while the player has 3 lives
- **THEN** a red heart flies from that bubble's spot to the third heart in the row, and the screen edges flash red

#### Scenario: Boss escapes
- **WHEN** a Watcher Eye escapes while the player has 2 lives
- **THEN** a red heart flies from where it left to the second heart, and the screen edges flash red

#### Scenario: Last life
- **WHEN** the last life is lost
- **THEN** no heart flies; the run ends with the game-over feedback

### Requirement: A gained life pops in a new heart
When a life is gained, a new heart SHALL pop into the next place in the row (growing in with a short golden flash),
and the existing hearts SHALL make room for it if needed.

#### Scenario: Health drop caught at 2 lives
- **WHEN** the player collects a health drop with 2 lives
- **THEN** a third heart pops into the row with a golden flash, next to the other two
