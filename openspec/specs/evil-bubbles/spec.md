# evil-bubbles Specification

## Purpose

Adds evil bubbles: rarer, dangerous bubbles that move, can take several hits, fight back and punish the player if
ignored, in exchange for big points. Each type is data plus reusable behaviors, so new types need no rule changes.

## Requirements

### Requirement: Evil types are data definitions
Every evil type SHALL be described by a data definition: id, display name, one-line hint, size (relative to a
normal bubble), HP (taps), base and maximum speed, points, unlock level, spawn weight, lifetime, spawn zone, visual
and audio keys, and a list of behaviors with their parameters. All tunable numbers of the subsystem SHALL come from
configuration.

#### Scenario: New type from existing behaviors
- **WHEN** a definition for a new type that only uses existing behaviors is added to the configuration
- **THEN** the new type spawns, moves, takes hits, pops and escapes according to its definition, with no other
  rule change

### Requirement: Behaviors are reusable and parameterised
Behaviors SHALL hook into movement, being hit, being popped, escaping, timed effects and the player missing a tap.
The same behavior SHALL be usable by several types with different parameters. A definition that names an unknown
behavior SHALL be rejected when the game starts.

#### Scenario: Shared behavior
- **WHEN** two types use the rising movement with different speeds
- **THEN** each rises at its own speed

#### Scenario: Unknown behavior id
- **WHEN** a definition names a behavior id that is not registered
- **THEN** the game refuses the configuration at start-up with an error naming the type and the behavior

### Requirement: Evil bubbles unlock by level
Each type SHALL become available at its unlock level: Imp 3, Wraith 6, Hydra 9, Hellbomb 12, Watcher Eye 15,
Lucifer 20. At most one new type SHALL be introduced every 3 levels; a type whose unlock level comes sooner than
3 levels after the previous type's SHALL wait until then. Below the first unlock level, no evil bubble SHALL spawn.

#### Scenario: Level 2
- **WHEN** the player is at level 2
- **THEN** only normal bubbles spawn

#### Scenario: Level 7
- **WHEN** the player is at level 7
- **THEN** Imps and Wraiths can spawn, and no other evil type

### Requirement: Share of evil spawns
Once at least one type is available, each regular spawn SHALL be an evil bubble with probability 27% (configurable;
intended range 25–30%). If no type is eligible at that moment, a normal bubble SHALL spawn instead.

#### Scenario: Long run at level 20
- **WHEN** many spawns happen at level 20 or above
- **THEN** about 27% of them are evil

### Requirement: Weighted choice of evil type
The evil type SHALL be chosen among the eligible types in proportion to their spawn weights (Imp 15, Wraith 10,
Hydra 8, Hellbomb 6, Watcher Eye 4, Lucifer 2), normalised over the eligible types.

#### Scenario: All types available
- **WHEN** many evil spawns happen with every type eligible
- **THEN** Imps are the most common and Lucifers the rarest, in proportion to their weights

### Requirement: Bubble limit and ability-made bubbles
Evil bubbles SHALL count towards the on-screen bubble limit for regular spawns. Bubbles created by abilities
(splits, summons, possession) SHALL NOT be blocked by that limit.

#### Scenario: Full screen
- **WHEN** the screen holds the maximum number of bubbles and a Hydra is popped
- **THEN** its mini-Hydras still appear

### Requirement: On-screen limits and Lucifer exclusivity
At most one Lucifer, one Hellbomb and one Watcher Eye SHALL be on screen at a time. A Lucifer SHALL NOT spawn while
a Hellbomb or a Watcher Eye is on screen, and neither SHALL spawn while a Lucifer is on screen (counting a Lucifer
that has been announced but not yet appeared).

#### Scenario: Hellbomb already present
- **WHEN** a Hellbomb is on screen and an evil spawn is rolled
- **THEN** neither another Hellbomb nor a Lucifer is chosen

### Requirement: Evil bubbles move and do not shrink
Evil bubbles SHALL keep their size for their whole life and move according to their movement behaviors at their
current speed, where 1.0x crosses the play area's height in 5 seconds. Bubbles that rise SHALL appear in the lower
part of the play area. Evil bubbles SHALL bounce off the sides and bottom of the play area; risers SHALL escape
through the top unless their type says otherwise.

#### Scenario: Imp rises out
- **WHEN** an Imp is left alone
- **THEN** it zig-zags upwards and escapes through the top of the play area

### Requirement: Hits and HP
A tap on an evil bubble SHALL be a hit that removes 1 HP; the bubble SHALL pop when its HP reaches 0. A hit that
does not pop it SHALL NOT score points. While an evil bubble is phased out, taps SHALL pass through it (they can hit
a bubble behind it, or miss). While it is invincible, taps on it SHALL be absorbed: no hit, no pass-through and no
missed tap.

#### Scenario: Three-HP bubble
- **WHEN** a Watcher Eye with 3 HP is hit once
- **THEN** it has 2 HP left, is not popped and no points are scored

### Requirement: Evil pops score and count as pops
Popping an evil bubble SHALL add its points to the score and SHALL count as one pop for the level and for the streak,
like a normal pop. Bubbles popped by an evil ability that awards points (the Hellbomb's blast) SHALL count the same
way. Bubbles destroyed by an evil ability that awards no points (Lucifer's Hellfire Ring) SHALL count as neither a
pop nor a miss.

#### Scenario: Imp pop
- **WHEN** the player pops an Imp
- **THEN** the score rises by 30 and the pop counts towards the next level and the streak

### Requirement: Evil escapes apply only their own penalty
An evil bubble escapes when it leaves the play area or its lifetime runs out. An escape SHALL apply only the
penalties of that type's escape behaviors, SHALL NOT cost a life otherwise, and SHALL NOT count as a miss for the
streak. Types without an escape penalty (Wraith, Hydra, mini-Hydra) SHALL simply disappear.

#### Scenario: Wraith escapes
- **WHEN** a Wraith leaves the top of the play area
- **THEN** it disappears; score, lives and streak are unchanged

### Requirement: Missed taps are noticed
A tap that hits no bubble at all SHALL be reported as a missed tap to the evil bubbles on screen. Missed taps SHALL
still cost nothing on their own and SHALL NOT break the streak.

#### Scenario: Tap on empty sky
- **WHEN** the player taps where there is no bubble while a Watcher Eye is on screen
- **THEN** the Watcher Eye speeds up, and score, lives and streak are unchanged

### Requirement: Imp
The Imp SHALL have size 0.6, 1 HP, speed 1.8x and 30 points. It SHALL rise while turning to a new random direction
within ±60° of straight up every 0.3–0.6 s. If it escapes, the player SHALL lose 50 points.

#### Scenario: Imp escapes
- **WHEN** an Imp escapes while the score is 120
- **THEN** the score becomes 70

### Requirement: Wraith
The Wraith SHALL have size 1.0, 1 HP, speed 0.8x and 50 points. It SHALL rise in a sine wave with an amplitude of
15% of the play area's width and a period of 2 s. It SHALL repeat a cycle of 1.5 s visible then 1.0 s phased out
(shown at 20% opacity, taps pass through).

#### Scenario: Tap while phased
- **WHEN** the player taps a Wraith while it is phased out
- **THEN** the Wraith is not hit

### Requirement: Hydra and mini-Hydras
The Hydra SHALL have size 1.3, 2 HP, speed 0.7x, 20 points and a slow drift with a slight wobble. When popped it
SHALL split into 2 or 3 mini-Hydras (size 0.5, 1 HP, speed 1.5x, 15 points each) that scatter in random directions.
Mini-Hydras SHALL NOT split.

#### Scenario: Pop a Hydra
- **WHEN** the player hits a Hydra twice
- **THEN** it pops for 20 points and 2–3 mini-Hydras appear where it was, worth 15 points each

### Requirement: Hellbomb
The Hellbomb SHALL be a boss with size 1.1, 3 HP (cracking when hit), speed 1.2x and 40 points. It SHALL rise
straight up and stop at the top of the play area instead of leaving it, and carry a 6-second countdown. If popped
before the countdown ends, it SHALL explode and pop every bubble within 1.5 times its radius (measured to their
edges), awarding their points, except bubbles whose type is immune to area effects (Lucifer). If the countdown ends,
it SHALL explode on the player: 1 life lost and a strong screen shake.

#### Scenario: Combo
- **WHEN** the player pops a Hellbomb with two normal bubbles touching it
- **THEN** all three pop and the player scores 40 + 10 + 10 points

#### Scenario: Three taps
- **WHEN** the player taps a Hellbomb twice
- **THEN** it is cracked, has 1 HP left and has not exploded

#### Scenario: Countdown runs out
- **WHEN** a Hellbomb is not popped within 6 seconds
- **THEN** it explodes, the player loses 1 life and the screen shakes

### Requirement: Watcher Eye
The Watcher Eye SHALL be a boss with size 0.9, 4 HP, a starting speed of 1.45x (maximum 2.4x), 100 points and a
14-second lifetime, drifting inside the play area. When hit without popping, it SHALL teleport to a random point at
least 30% of the play area's height away (after a 0.3 s flash) and then be invincible for 2 s. Every missed tap while
it is on screen SHALL raise its speed by 0.2x up to 2.4x. If it escapes, the player SHALL lose 1 life.

#### Scenario: Hit and teleport
- **WHEN** the player hits a Watcher Eye that has 4 HP
- **THEN** it flashes, reappears at least 30% of the play area's height away, and ignores taps for 2 s

#### Scenario: Watcher Eye gets away
- **WHEN** a Watcher Eye is not popped within 14 seconds
- **THEN** it disappears and the player loses 1 life

### Requirement: Lucifer movement
Lucifer SHALL be a boss with size 1.6, 8 HP, base speed 1.5x, 666 points and an 18-second lifetime. It SHALL hover in
the play area and drift away from the last tap, keeping about 25% of the play area width from it, and every 2 s
dash in a random direction at 3.2x for 0.4 s after a short warning flash. In rage mode (fewer than 3 HP) it SHALL
dash every 1.2 s with a base speed of 2.2x.

#### Scenario: Rage
- **WHEN** Lucifer drops to 2 HP
- **THEN** it dashes every 1.2 s and moves faster between dashes

### Requirement: Lucifer teleports
Every 3 to 5 seconds (chosen at random each time) Lucifer SHALL teleport: it flashes for 0.35 s, during which it
does not move and taps on it are absorbed, then reappears at a random point at least 25% of the play area's height
away and stays invincible for another 0.3 s.

#### Scenario: Left alone
- **WHEN** Lucifer has been on screen for 5 seconds
- **THEN** it has teleported at least once to a point at least 25% of the play area's height from where it was

#### Scenario: Tap during the flash
- **WHEN** the player taps Lucifer while it flashes before a teleport
- **THEN** the tap is absorbed: Lucifer loses no HP and the tap is not a miss

### Requirement: Lucifer abilities
On every hit, Lucifer SHALL release a Hellfire Ring that destroys every normal bubble within 2 times its radius,
with no points. When its HP drops to 4 and again to 2, it SHALL summon 2 Imps. Every 5 s it SHALL turn one random
normal bubble on screen into an Imp.

#### Scenario: Summon at 4 HP
- **WHEN** Lucifer is hit twice (6 → 4 HP)
- **THEN** 2 Imps appear near it

#### Scenario: Hellfire Ring
- **WHEN** Lucifer is hit with a normal bubble next to it
- **THEN** that bubble is destroyed without points, and it counts as neither a pop nor a miss

### Requirement: Lucifer escape and death
If not popped within its lifetime, Lucifer SHALL laugh, fly off the top, and cost the player 1 life and 10% of the
current score (rounded down). When popped it SHALL give 666 points and slow every bubble to 30% speed for 3 s
("Hell Freezes Over").

#### Scenario: Lucifer escapes
- **WHEN** Lucifer survives 18 seconds while the score is 2000 and the player has 3 lives
- **THEN** it flies off, the score becomes 1800 and the player has 2 lives

#### Scenario: Hell Freezes Over
- **WHEN** the player pops Lucifer
- **THEN** 666 points are scored and every bubble moves and ages at 30% speed for 3 seconds

### Requirement: Evil bubbles can be switched off
With evil bubbles disabled in configuration, no evil bubble SHALL spawn and the game SHALL behave exactly as it did
without the subsystem (same spawns, timing and random sequence), apart from the scoring rules.

#### Scenario: Disabled
- **WHEN** evil bubbles are disabled and a run reaches level 25
- **THEN** only normal bubbles have spawned, at the same times and places as without the subsystem
