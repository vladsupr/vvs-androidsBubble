# spawn-feedback Specification

## Purpose

Gives the player a subtle audio and visual cue each time a new bubble appears, so the slowly rising pace is
noticeable without distracting from the game.

## Requirements

### Requirement: Quiet tick on spawn
Each time a bubble appears during a run, the game SHALL play a short tick sound. The tick SHALL be much quieter
than the pop and miss sounds, so it stays in the background.

#### Scenario: Bubble appears
- **WHEN** a new bubble appears during a run
- **THEN** a short, quiet tick plays once

#### Scenario: Tick is quieter than gameplay sounds
- **WHEN** a tick and a pop play at the same master volume
- **THEN** the tick is clearly quieter than the pop

### Requirement: Tick follows the sound settings
The tick SHALL follow the master volume setting and SHALL be silent when sound is turned off.

#### Scenario: Sound muted
- **WHEN** sound is turned off in Settings and a bubble appears
- **THEN** no tick is heard

### Requirement: Gentle flash on spawn
Each time a bubble appears during a run, the game SHALL show a small, soft, short-lived flash centred where the
bubble appears. The flash SHALL be only slightly larger than the bubble, fade out within half a second, and stay
faint enough that the bubble and the HUD remain readable.

#### Scenario: Bubble appears
- **WHEN** a new bubble appears during a run
- **THEN** a faint glow briefly brightens the area where it appears, then fades out completely

#### Scenario: Many spawns at top pace
- **WHEN** bubbles appear at 3 per second
- **THEN** each one gets its own flash, and the flashes never build up into a bright or flickering screen

### Requirement: No spawn cues while paused
While the game is paused, the game SHALL NOT play ticks or start new flashes. Flashes already showing SHALL
freeze and continue when the game resumes.

#### Scenario: Pause during a flash
- **WHEN** the player pauses while a flash is fading
- **THEN** no new ticks or flashes happen until the game resumes
