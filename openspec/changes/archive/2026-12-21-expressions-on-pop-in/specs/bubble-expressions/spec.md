## MODIFIED Requirements

### Requirement: Who makes a face
Only a regular bubble SHALL make an expression, and only one that is just popping in: when the wait is over, the face
SHALL start on the next regular bubble to appear, within its first moments on screen (0.15 s, configurable). Evil
bubbles SHALL never make one.

#### Scenario: Face as the bubble pops in
- **WHEN** the wait is over and a new regular bubble appears
- **THEN** its expression starts as it pops in

#### Scenario: Only evil bubbles on screen
- **WHEN** the wait is over and only evil bubbles are on screen
- **THEN** no expression starts

#### Scenario: Bubble about to escape
- **WHEN** a regular bubble is in its last part of life (shaking in panic)
- **THEN** it is not picked
