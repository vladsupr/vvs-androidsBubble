# streak-accolades Specification

## Purpose

Rewards skilful play with a ladder of escalating praise phrases. It defines which phrases exist, their order,
when each is earned, and how new kinds of trigger can be added without changing the ladder.

## Requirements

### Requirement: Accolade ladder
The game SHALL have 16 accolades in this order of rising excitement: "Good!", "Great!", "Excellent!",
"Awesome!", "Super Combo!", "Fantastic!", "Incredible!", "Unstoppable!", "Legendary!", "GODLIKE!",
"Mind-Blowing!", "Mega Smash!", "Ultra Streak!", "Out of This World!", "Beyond Epic!", "LEGENDARY!!!".
"Legendary!" (9th) and "LEGENDARY!!!" (16th) are separate tiers.

#### Scenario: Ladder order
- **WHEN** the accolades are listed from lowest to highest
- **THEN** they appear in exactly the order above, starting with "Good!" and ending with "LEGENDARY!!!"

### Requirement: Streak counts consecutive pops
The streak SHALL count bubbles popped in a row during a run. A miss (an expired bubble) SHALL reset it to 0, as
SHALL starting a new run. Taps on empty space SHALL NOT affect it.

#### Scenario: Miss breaks the streak
- **WHEN** the player pops 12 bubbles in a row and then misses one
- **THEN** the streak goes back to 0

#### Scenario: Tapping empty space
- **WHEN** the player has a streak of 7 and taps where there is no bubble
- **THEN** the streak is still 7

### Requirement: Streak thresholds
Each accolade SHALL be earned when the streak reaches its threshold: Good! 5, Great! 10, Excellent! 15,
Awesome! 20, Super Combo! 30, Fantastic! 40, Incredible! 50, Unstoppable! 65, Legendary! 80, GODLIKE! 100,
Mind-Blowing! 130, Mega Smash! 165, Ultra Streak! 200, Out of This World! 250, Beyond Epic! 320,
LEGENDARY!!! 400.

#### Scenario: First accolade
- **WHEN** the streak reaches 5
- **THEN** "Good!" is earned

#### Scenario: Between thresholds
- **WHEN** the streak goes from 21 to 29
- **THEN** no accolade is earned

#### Scenario: Top of the ladder
- **WHEN** the streak reaches 400
- **THEN** "LEGENDARY!!!" is earned

### Requirement: Each accolade once per streak
Within one unbroken streak each accolade SHALL be earned at most once. After the streak breaks, the ladder
SHALL start again from "Good!". Going beyond the last threshold SHALL NOT earn anything more.

#### Scenario: Climbing again after a miss
- **WHEN** the player reached "Great!", missed, and then pops 5 in a row
- **THEN** "Good!" is earned again

#### Scenario: Past the top
- **WHEN** the streak goes from 400 to 600
- **THEN** no further accolade is earned

### Requirement: Accolades are earned through pluggable rules
Accolades SHALL be awarded by rules that observe a single stream of gameplay events (at least: run started,
bubble spawned, bubble popped, bubble missed, game over). The streak SHALL be one such rule. Several rules SHALL
be able to run together, and every rule SHALL receive every gameplay event, including kinds added later.

#### Scenario: A second rule
- **WHEN** a test adds a rule that awards "Great!" on every 3rd pop and runs it next to the streak rule
- **THEN** both rules receive the same events and both can award accolades

### Requirement: One accolade per event, highest wins
When one gameplay event makes several rules award accolades at once, only the highest accolade SHALL be
announced for that event.

#### Scenario: Two awards together
- **WHEN** one pop makes one rule award "Good!" and another award "Fantastic!"
- **THEN** only "Fantastic!" is announced

### Requirement: Accolades only during a run
Accolades SHALL only be earned while a run is being played, never on menus, while paused or after game over.

#### Scenario: Game over
- **WHEN** the run ends
- **THEN** no accolade is earned until the next run starts
