# drops Specification

## Purpose

Rare items that fall from the top of the play area and are collected by tapping them, each with its own effect and
pace. The health drop is the first kind: it gives a struggling player a life back.

## Requirements

### Requirement: Drop kinds are data
Every drop kind SHALL be described by data: id, size (relative to a normal bubble), fall speed, warning time, when it
appears, and what collecting it does. A new kind built from existing appearance rules and effects SHALL need no other
rule change. All drop numbers SHALL come from configuration.

#### Scenario: New kind from existing parts
- **WHEN** a drop kind that reuses an existing appearance rule and effect is added to the configuration
- **THEN** it is warned about, falls, and can be collected or missed like any other drop

### Requirement: A drop is announced at the top first
Before a drop falls, a warning SHALL mark the spot at the top of the play area where it will appear, for 1 second
(the kind's warning time). Then the drop SHALL appear at that spot.

#### Scenario: Warning then fall
- **WHEN** a health drop is due
- **THEN** the top of the play area is marked above its column for 1 s, and then the drop appears there and starts to fall

### Requirement: Drops fall straight down, fast
A drop SHALL fall straight down from the top of the play area at its kind's speed (the health drop crosses the whole
play area in about 2 seconds). A drop that reaches the bottom SHALL disappear as missed, with no penalty.

#### Scenario: Missed drop
- **WHEN** a health drop reaches the bottom of the play area without being tapped
- **THEN** it disappears; score, lives and streak are unchanged

### Requirement: Tapping a drop collects it
A tap on a falling drop SHALL collect it and apply its effect. Taps SHALL be checked against drops before bubbles. A
collected drop SHALL count as neither a pop nor a miss, SHALL score nothing by itself, and SHALL NOT change the streak.
A tap on the top-area warning SHALL do nothing.

#### Scenario: Collect over a bubble
- **WHEN** the player taps a health drop that is falling in front of a bubble
- **THEN** the drop is collected and the bubble is not popped

#### Scenario: Streak kept
- **WHEN** the player collects a drop during a streak of 12 pops
- **THEN** the streak is still 12

### Requirement: Drops follow the game's time
Drops SHALL freeze while the game is paused and SHALL slow down with every bubble during slow motion ("Hell Freezes
Over"). A new run or the end of a run SHALL remove every drop and warning.

#### Scenario: Game over while falling
- **WHEN** the run ends while a health drop is falling
- **THEN** the drop is gone and the next run starts with no drop on screen

### Requirement: Health drop gives a life
Collecting a health drop SHALL give the player 1 life, up to a maximum of 5 lives.

#### Scenario: Catch at 2 lives
- **WHEN** the player collects a health drop with 2 lives
- **THEN** the player has 3 lives

### Requirement: Health drop appears only below 5 lives
A health drop SHALL be announced only while the player has fewer than 5 lives, and at most one SHALL be announced or
falling at a time.

#### Scenario: Full health
- **WHEN** the player has 5 lives for a long time
- **THEN** no health drop appears

### Requirement: Fewer lives, more health drops
While eligible, health drops SHALL come at random moments with an average spacing that depends on the current lives:
about 30 s at 1 life, 60 s at 2, 90 s at 3 and 150 s at 4 (configurable). When lives change, the pace SHALL change
at once, keeping the progress made towards the next drop.

#### Scenario: Last life
- **WHEN** a player stays at 1 life for 10 minutes of play
- **THEN** about 20 health drops are announced (one every 30 s on average)

#### Scenario: Three lives
- **WHEN** a player stays at 3 lives for 15 minutes of play
- **THEN** about 10 health drops are announced (one every 90 s on average)

### Requirement: Drop events
The start of a drop's warning, its appearance, its collection and its miss SHALL each be published as gameplay events
naming the drop kind. Every life gained SHALL be published as a gameplay event, whatever its source.

#### Scenario: Collected health drop
- **WHEN** a health drop is warned about, falls and is collected
- **THEN** a warning event, a spawn event, a collect event and a life-gained event are published, in that order
