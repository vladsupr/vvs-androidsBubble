# evil-bubble-presentation Specification

## Purpose

Makes evil bubbles instantly recognisable and dramatic: dark looks with a face per type, an aura, their own sounds,
bigger popups, one-time intros and warnings, with placeholder art and sounds that can be swapped by asset key.

## Requirements

### Requirement: Evil bubbles look dangerous and distinct
Evil bubbles SHALL use a dark red, purple or black palette (the Wraith a pale translucent one) with a dark outline
and a subtle glow aura, and each type SHALL show its own face or features: Imp (horns, grin, pitchfork tail), Wraith
(hollow eyes, wispy trail), Hydra (several serpent faces), Hellbomb (glowing cracks, fuse), Watcher Eye (bloodshot
eyeball), Lucifer (curled horns, glowing yellow eyes, goatee, tail, fire aura). Normal bubbles SHALL look as before.

#### Scenario: Mixed screen
- **WHEN** normal and evil bubbles are on screen together
- **THEN** every evil bubble is recognisable at a glance by its dark colours, outline, aura and face

### Requirement: Art and sounds are swappable by asset key
Each type's visuals and sounds SHALL be looked up by the asset keys in its definition. Until real art exists, the
visuals SHALL be procedural placeholders drawn in code. A sound SHALL play a real clip when one exists for its key,
and a procedural placeholder otherwise.

#### Scenario: Real clip added later
- **WHEN** an audio clip is added under an evil type's sound key
- **THEN** that clip plays instead of the placeholder, with no code change

### Requirement: State is visible
The Hydra SHALL look cracked after its first hit. The Hellbomb SHALL show its remaining whole seconds and glow
brighter as the countdown runs. The Wraith SHALL fade to 20% opacity while phased out. The Watcher Eye's pupil SHALL
follow the last tap. Lucifer SHALL flash red just before each dash. While a Lucifer is on screen, the sky SHALL
darken slightly.

#### Scenario: Hellbomb countdown
- **WHEN** a Hellbomb has been on screen for 1.5 s
- **THEN** it shows "3" and glows brighter than when it appeared

### Requirement: Dramatic popups
Popping an evil bubble SHALL show its points ("+30") in bigger, bolder text than normal pop words. Points taken away
SHALL show as a red negative popup ("-50"). Popping a Watcher Eye SHALL show "LEGENDARY!"; popping Lucifer SHALL show
"GODLIKE!" in a fiery style and "Hell Freezes Over" while the slow motion lasts.

#### Scenario: Lucifer pop
- **WHEN** the player pops Lucifer
- **THEN** "+666", a fiery "GODLIKE!" and "Hell Freezes Over" appear

### Requirement: One-time intro per type
The first time each evil type appears on a device, a short banner SHALL show its name and one-line hint for about 2.5
seconds without blocking taps. It SHALL NOT appear again for that type on that device.

#### Scenario: First Imp ever
- **WHEN** the first Imp appears on a fresh install
- **THEN** a banner shows "Imp" and its hint, and later Imps show no banner

### Requirement: Boss warning
During a boss warning, a big fiery "BOSS" text with the boss's name under it SHALL show in the middle of the screen
for the whole warning, with a red flash, a light screen shake and the boss's laugh. It SHALL NOT block taps and SHALL
freeze with the game on the pause screen.

#### Scenario: Lucifer incoming
- **WHEN** the screen clears while a Lucifer is waiting
- **THEN** "BOSS" and "Lucifer" show for 2 seconds with a red flash, and then Lucifer appears

#### Scenario: Intro still shown
- **WHEN** a boss type appears for the first time on a device
- **THEN** its one-time intro banner shows after the boss warning, when the boss appears

### Requirement: Evil sounds
Evil bubbles SHALL make their own sounds: Imp giggle on each direction change, Wraith whisper when it fades, Lucifer
deep laugh on spawn and escape, growl when hit, scream with an ember burst on death, plus explosion, teleport and
split sounds. Sounds SHALL follow the volume and sound settings.

#### Scenario: Muted
- **WHEN** sound is off in Settings
- **THEN** no evil sound is heard

### Requirement: Debug force-spawn
In development builds, the number keys 1 to 6 SHALL spawn an Imp, Wraith, Hydra, Hellbomb, Watcher Eye or Lucifer
during a run, ignoring unlock levels, the evil share and the on-screen limits. A boss forced this way SHALL skip the
wait for an empty screen: its boss warning SHALL start at once, and the fight SHALL then follow the normal boss rules.
Release builds SHALL NOT react to these keys.

#### Scenario: Test Lucifer
- **WHEN** a developer presses 6 during a run in a development build
- **THEN** the boss warning for Lucifer starts at once and Lucifer appears 2 seconds later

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
