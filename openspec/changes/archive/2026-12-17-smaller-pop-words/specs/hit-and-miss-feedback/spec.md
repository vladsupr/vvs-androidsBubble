# Spec Delta

## MODIFIED Requirements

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
