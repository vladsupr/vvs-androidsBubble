# boss-bubbles Specification

## Purpose

Turns the most dangerous evil bubbles into boss-bubbles: the screen clears, a "BOSS" warning plays, and the player
fights the boss alone. Popping it is the only way to avoid losing a life.

## Requirements

### Requirement: Boss types are data
Whether an evil type is a boss SHALL be part of its data definition. By default the Hellbomb, the Watcher Eye and
Lucifer SHALL be bosses, and every other type SHALL NOT be. The boss timings (warning length, cooldown) SHALL come from
configuration.

#### Scenario: Default bosses
- **WHEN** the game starts with the default configuration
- **THEN** the Hellbomb, Watcher Eye and Lucifer are bosses, and the Imp, Wraith, Hydra and mini-Hydra are not

#### Scenario: New boss type
- **WHEN** a definition marked as a boss is added to the configuration
- **THEN** it gets the full boss sequence with no other rule change

### Requirement: A chosen boss waits for an empty screen
When a regular spawn picks a boss type, nothing SHALL spawn on that spawn, and regular spawning SHALL stop. Bubbles
already on screen SHALL keep behaving as usual (they can be popped, expire or escape, with their normal effects). The
boss sequence SHALL continue only once no bubble is on screen and none is waiting to appear.

#### Scenario: Boss picked with bubbles on screen
- **WHEN** a boss is picked while three normal bubbles are on screen
- **THEN** no new bubble spawns until all three are popped or expired

#### Scenario: Missed bubbles still cost lives
- **WHEN** a boss is waiting and a normal bubble on screen expires
- **THEN** the player loses a life as usual

### Requirement: Boss warning before the boss appears
Once the screen is empty, a boss warning SHALL start, and the boss SHALL appear when it ends, 2 seconds later
(configurable). Nothing else SHALL spawn during the warning.

#### Scenario: Screen clears
- **WHEN** a boss is waiting and the last bubble on screen is popped
- **THEN** the boss warning starts at once, and the boss appears 2 seconds later

### Requirement: The boss is fought alone
While a boss is on screen, regular spawning SHALL stay stopped. Bubbles the boss creates itself (such as Lucifer's
summoned Imps) SHALL still appear. The fight SHALL end when the boss is popped or escapes, and regular spawning SHALL
then resume, with the next regular spawn one spawn interval later.

#### Scenario: Lucifer summons during the fight
- **WHEN** Lucifer drops to its first summon threshold during a boss fight
- **THEN** its Imps appear, and no regular bubble spawns

#### Scenario: Boss popped
- **WHEN** the player pops the boss
- **THEN** regular bubbles start spawning again after one spawn interval

### Requirement: Only one boss sequence at a time
While a boss sequence is in progress (waiting, warning or fight), no other boss SHALL be picked. After a boss fight
ends, no boss SHALL be picked for 30 seconds of play (configurable); during that time regular spawns choose only
among the other types.

#### Scenario: Cooldown after a fight
- **WHEN** a boss fight ended 10 seconds ago at level 25
- **THEN** regular spawns pick only normal bubbles, Imps, Wraiths and Hydras

#### Scenario: Cooldown over
- **WHEN** 30 seconds of play have passed since the last boss fight ended
- **THEN** bosses can be picked again

### Requirement: Escaping bosses cost a life
Every boss SHALL cost the player 1 life when it escapes, in addition to any other penalty of its type.

#### Scenario: Watcher Eye escapes
- **WHEN** a Watcher Eye survives its whole lifetime
- **THEN** it disappears and the player loses 1 life

### Requirement: Boss sequence events
The start of the wait, the start of the warning and the end of the fight SHALL each be published as gameplay events
naming the boss type; the end event SHALL tell whether the boss was popped or escaped.

#### Scenario: Full sequence
- **WHEN** a boss is picked, the screen clears, and the player pops the boss
- **THEN** a wait event, a warning event and an end event (popped) are published, in that order

### Requirement: Boss state resets with the run
A new run, or the end of a run, SHALL cancel any boss sequence and the boss cooldown.

#### Scenario: Game over while waiting
- **WHEN** the game ends while a boss is waiting for the screen to clear and the player starts a new run
- **THEN** the new run spawns normally and no boss warning appears

### Requirement: Every boss is met early
When a regular spawn picks a boss and an unlocked boss that can appear has not appeared yet in this run, that boss
SHALL come instead; with several, the one unlocked most recently SHALL come first. Only which boss comes SHALL change,
not when. A forced boss (development keys) SHALL count as having appeared, and a new run SHALL forget them all.

#### Scenario: New boss met first
- **WHEN** the Hellbomb has already appeared this run, the Watcher Eye has just unlocked, and the weighted pick is
  the Hellbomb
- **THEN** the Watcher Eye comes instead

#### Scenario: Two unmet bosses
- **WHEN** at level 20 no boss has appeared yet this run and a boss is picked three times
- **THEN** Lucifer comes first, then the Watcher Eye, then the Hellbomb

#### Scenario: New run
- **WHEN** a run ends and a new one starts
- **THEN** no boss counts as having appeared

### Requirement: No boss twice in a row
When every unlocked boss has appeared and a regular spawn picks the same boss as the last one in this run, another
unlocked boss that can appear SHALL come instead, chosen by weight. If there is none, the same boss SHALL come again.

#### Scenario: Repeat avoided
- **WHEN** every unlocked boss has appeared, the last boss was the Hellbomb, and the weighted pick is the Hellbomb
- **THEN** the Watcher Eye or Lucifer comes instead

#### Scenario: Only one boss unlocked
- **WHEN** only the Hellbomb is unlocked and it was also the last boss
- **THEN** the Hellbomb comes again
