# bubble-expressions Specification

## Purpose

Gives regular bubbles rare, short facial expressions (blinking, smiling, grinning, yawning and more) so they feel
alive, through a subsystem where new expressions are easy to add.

## Requirements

### Requirement: Expressions are rare
At most one expression SHALL start every 10 seconds across the whole screen; after one starts, the next SHALL wait a
random 10 to 18 seconds (configurable). Only one bubble SHALL show an expression at a time.

#### Scenario: Long run
- **WHEN** regular bubbles are on screen for 5 minutes
- **THEN** no two expressions start less than 10 seconds apart

#### Scenario: Nothing to animate
- **WHEN** the wait is over but no bubble can make a face
- **THEN** the next expression starts as soon as one can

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

### Requirement: The default expressions
The game SHALL offer at least these expressions, picked by weight: blink, wink, smile, grin (bared teeth), yawn,
surprised, tongue out and look around. Each SHALL last at most about 2 seconds, ease in and out, and leave the bubble
with its normal face. An expression SHALL end early if its bubble is popped or escapes.

#### Scenario: Yawn
- **WHEN** a bubble yawns
- **THEN** its eyes close, its mouth opens wide and closes again, and its body stretches slightly, within 2 seconds

#### Scenario: Popped mid-expression
- **WHEN** the player pops a bubble while it smiles
- **THEN** the expression ends and the next one still waits at least 10 seconds from when the smile started

### Requirement: Expressions are extensible
Which expressions exist, their weights and durations SHALL be data in the settings, and each expression's look SHALL be
found by its key. Adding an expression SHALL need only a settings entry and one look; an unknown key SHALL show
nothing rather than fail.

#### Scenario: New expression
- **WHEN** a developer adds an entry and a look for a new key
- **THEN** bubbles start making that expression with no other change

### Requirement: Expressions never get in the way
Expressions SHALL not change hit areas, scoring or lives, SHALL make no sound, SHALL freeze while the game is paused,
and SHALL allocate nothing per frame.

#### Scenario: Pause during a yawn
- **WHEN** the game is paused while a bubble yawns
- **THEN** the yawn stops where it is and continues after resuming
