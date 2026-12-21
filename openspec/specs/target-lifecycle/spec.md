# target-lifecycle Specification

## Purpose

Defines what a bubble (target) is during a run: where it may appear, how it shrinks over its lifetime,
how taps hit it, and when it expires.

## Requirements

### Requirement: Targets appear fully inside the play area
A new target SHALL be placed at a random position whose centre is at least one target radius from every edge
of the play area, so the whole bubble is inside it. If the play area is too small for that, the target SHALL
be centred on that axis.

#### Scenario: Normal play area
- **WHEN** a target spawns in a play area wider and taller than its diameter
- **THEN** its centre is at least one radius away from each edge

#### Scenario: Tiny play area
- **WHEN** the play area is narrower than a target's diameter
- **THEN** the target is centred horizontally

### Requirement: Targets shrink over their lifetime
A target SHALL start at its full radius (0.9 play-area units by default) and shrink linearly with age to 35% of
that radius at the end of its lifetime (2 seconds by default). The same radius SHALL be used for hit testing
and for drawing.

#### Scenario: Halfway through its life
- **WHEN** a target with radius 1 and a minimum factor of 0.5 is halfway through its lifetime
- **THEN** its radius is 0.75

### Requirement: A tap pops the topmost target under the finger
A tap inside a target's current radius SHALL pop it. When several targets overlap the tap, the one whose escape costs
the most SHALL be hit: a life (every normal bubble, and evil bubbles that take a life), then points, then nothing.
Among targets of equal cost, only the most recently spawned one SHALL be hit. The target that a tap would hit SHALL
also be drawn in front of the others it overlaps. A tap that hits no target SHALL have no effect on the game state.

#### Scenario: Tap on a target
- **WHEN** the player taps inside a target
- **THEN** that target is removed and counts as popped

#### Scenario: Overlapping targets
- **WHEN** a tap lands where two targets of equal cost overlap
- **THEN** only the newer target pops and the older one stays

#### Scenario: A life-costing bubble under a harmless one
- **WHEN** a newer harmless or point-stealing evil bubble overlaps a normal bubble and the player taps the overlap
- **THEN** the normal bubble is hit, and it is drawn in front of the evil bubble

#### Scenario: Tap on empty space
- **WHEN** the player taps where there is no target
- **THEN** nothing is popped and score and lives are unchanged

### Requirement: Unpopped targets expire
A target that reaches the end of its lifetime without being popped SHALL be removed and count as a miss.

#### Scenario: Target left alone
- **WHEN** a target is not tapped for its whole lifetime
- **THEN** it disappears and the player loses one life

### Requirement: The number of targets on screen is capped
No new target SHALL spawn while 8 targets (the default maximum) are on screen; the spawn is skipped until the
next spawn time.

#### Scenario: Screen full
- **WHEN** the maximum number of targets is on screen and it is time to spawn
- **THEN** no new target appears
