# Spec Delta

## MODIFIED Requirements

### Requirement: Pop feedback
Popping a target SHALL shatter it into pieces in its colour, play a pop sound with a random pitch, shake the screen
slightly and give a light vibration. Popping a normal bubble SHALL NOT show any text, so streak accolades stay the
main praise text.

#### Scenario: Pop
- **WHEN** the player pops a target
- **THEN** it shatters, a pop is heard and a light vibration is felt

#### Scenario: Pop word is smaller than a miss
- **WHEN** the player pops one normal bubble while another expires
- **THEN** only "MISS!" appears; the pop shows no comic word or other text
