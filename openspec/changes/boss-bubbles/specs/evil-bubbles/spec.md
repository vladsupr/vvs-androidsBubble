# Spec Delta

## MODIFIED Requirements

### Requirement: Evil escapes apply only their own penalty
An evil bubble escapes when it leaves the play area or its lifetime runs out. An escape SHALL apply only the
penalties of that type's escape behaviors, SHALL NOT cost a life otherwise, and SHALL NOT count as a miss for the
streak. Types without an escape penalty (Wraith, Hydra, mini-Hydra) SHALL simply disappear.

#### Scenario: Wraith escapes
- **WHEN** a Wraith leaves the top of the play area
- **THEN** it disappears; score, lives and streak are unchanged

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

## ADDED Requirements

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

## REMOVED Requirements

### Requirement: Lucifer is announced
**Reason**: Lucifer is now a boss, and every boss gets the boss warning (see `boss-bubbles`), so it no longer needs
an announcement of its own.
**Migration**: The 2-second boss warning before a boss appears replaces it; Lucifer has no separate announcement.
