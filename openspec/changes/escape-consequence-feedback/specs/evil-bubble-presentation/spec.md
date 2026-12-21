# Spec Delta

## ADDED Requirements

### Requirement: The escape look matches the penalty
Each evil type SHALL be presented by the worst penalty its escape causes: losing a life, losing points, or nothing.
The penalty SHALL come from the type's escape behaviors, so a new type built from existing behaviors gets the right
look with no extra wiring. A type that both steals points and costs a life SHALL count as costing a life.

#### Scenario: Default types
- **WHEN** the built-in evil types are classified
- **THEN** Hellbomb, Watcher Eye and Lucifer cost a life, the Imp costs points, and Wraith, Hydra and Mini-Hydra cost
  nothing

#### Scenario: New point thief
- **WHEN** a new type is defined with the stealPoints escape behavior and no loseLife behavior
- **THEN** it is shown as a point thief without any presentation change

### Requirement: Point thieves wear a coin badge
While alive, an evil bubble whose escape costs points but not a life SHALL show a small coin icon on its body. The
badge SHALL be an icon only, with no number. It SHALL follow the bubble and fade with it (for example while phased) and
SHALL NOT hide the bubble's face.

#### Scenario: Imp on screen
- **WHEN** an Imp is on screen
- **THEN** it shows a small coin badge that moves with it

#### Scenario: Other types
- **WHEN** a Wraith, Hydra, Hellbomb, Watcher Eye or Lucifer is on screen
- **THEN** it shows no coin badge

### Requirement: Harmless escapes vanish with a poof
An evil bubble whose escape costs nothing SHALL vanish in place with a soft, pale puff and a quiet "pff" sound, with no
laugh, screen shake or vibration. Bubbles whose escape costs points or a life SHALL keep the fly-off and their laugh or
giggle. If the bubble left above the play area, the puff SHALL show at the play area's top edge where it left.

#### Scenario: Wraith gets away
- **WHEN** a Wraith escapes
- **THEN** it vanishes with a soft puff and a quiet "pff", and nothing else happens

#### Scenario: Imp gets away
- **WHEN** an Imp escapes
- **THEN** it zooms off with its giggle and the red "-50" popup appears, as before
