# accolade-presentation Specification

## Purpose

Defines how an earned accolade is shown and heard: a distinct, escalating screen effect and sound per tier that
celebrates without ever getting in the way of the bubbles.

## Requirements

### Requirement: Phrase is shown when earned
When an accolade is earned, its phrase SHALL appear on screen right away, large and readable, and stay for about
1.2 to 2.5 seconds (longer for higher tiers) before disappearing.

#### Scenario: Earn "Good!"
- **WHEN** "Good!" is earned
- **THEN** the text "Good!" appears at once and disappears within about 1.2 seconds

### Requirement: Accolades never cover bubbles
Accolade phrases and their effects SHALL be drawn behind the bubbles, so every bubble stays fully visible. They
SHALL NOT capture taps, so every bubble stays tappable while an accolade is showing.

#### Scenario: Bubble under the phrase
- **WHEN** a bubble is in the same spot as an accolade phrase
- **THEN** the bubble is drawn in front of the phrase and popping it works as usual

### Requirement: Each tier has its own effect
Each of the 16 accolades SHALL have a visibly different screen effect, built from text animation, colour and
background effects (such as shockwave rings, light rays, confetti and sky flashes). Higher tiers SHALL be bigger,
more colourful and longer than lower ones.

#### Scenario: Two neighbouring tiers
- **WHEN** "Great!" and then "Excellent!" are earned
- **THEN** their animations and effects are clearly different, and "Excellent!" is the more intense

#### Scenario: Top tier
- **WHEN** "LEGENDARY!!!" is earned
- **THEN** it has the largest and longest effect of the whole ladder

### Requirement: Screen shake is reserved for high tiers
Only the top tiers ("GODLIKE!" and above) SHALL shake the screen, and the shake SHALL keep taps accurate.

#### Scenario: Low tier
- **WHEN** "Good!" is earned
- **THEN** the screen does not shake

### Requirement: A newer accolade replaces the current one
If a new accolade is earned while another is still showing, the new one SHALL replace it immediately, with no
queue of old phrases.

#### Scenario: Two accolades in quick succession
- **WHEN** "Good!" is showing and "Great!" is earned
- **THEN** "Good!" disappears and "Great!" plays its full effect

### Requirement: Each tier has a matching sound
Each accolade SHALL play its own short sound effect from the blast, impact or power-up family, more powerful the
higher the tier. Sounds SHALL follow the volume and sound on/off settings.

#### Scenario: Muted
- **WHEN** sound is off and an accolade is earned
- **THEN** the effect is shown and no sound is heard

### Requirement: Accolades freeze while paused
While the game is paused, accolade effects SHALL freeze and their sounds SHALL be silent. They SHALL continue
when the game resumes, and SHALL be cleared when the player leaves the run.

#### Scenario: Pause during an accolade
- **WHEN** the player pauses while "Fantastic!" is animating
- **THEN** the animation freezes and continues on resume

### Requirement: Third-party sounds are freely licensed and credited
Every accolade sound taken from outside the project SHALL be public domain (CC0) or under an equally permissive
licence. Its source and licence SHALL be listed in the project's third-party notice.

#### Scenario: Notice is complete
- **WHEN** the project's third-party notice is checked
- **THEN** every accolade sound file is listed with its source and licence
