# Spec Delta

## MODIFIED Requirements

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
