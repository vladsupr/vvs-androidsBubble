# Spec Delta

## RENAMED Requirements

- FROM: `### Requirement: Health drop looks like a shining gold heart`
- TO: `### Requirement: Health drop looks like a shining red heart`

## MODIFIED Requirements

### Requirement: Top-area glow before a drop
During a drop's warning, a soft glow SHALL light the top edge of the play area above the drop's column, brightening
over the warning time. The glow SHALL use the drop kind's colour (red for the health drop) and SHALL NOT block taps.

#### Scenario: Health drop warning
- **WHEN** a health drop is announced
- **THEN** a red glow brightens at the top above its column for 1 s, then the heart appears there

### Requirement: Health drop looks like a shining red heart
The health drop SHALL be a red heart about 50% of a normal bubble's size. While it falls it SHALL shine, with a glow
halo and a short sparkle trail, and its colour SHALL shift slowly and smoothly between red and a yellowish red (about
one full cycle per second, not a fast blink), so it stands out from every bubble.

#### Scenario: Falling heart
- **WHEN** a health drop is falling among bubbles
- **THEN** it is clearly smaller than the bubbles and glows red, shifting smoothly towards a yellowish red and back

### Requirement: Collecting a drop is rewarding
Collecting a drop SHALL burst it into sparkles in the drop's colour with a bright chime and a light vibration. For the
health drop, a "+1" popup SHALL appear and a gold heart SHALL fly from the catch point to the hearts row in the HUD.

#### Scenario: Catch a health drop
- **WHEN** the player taps a falling health drop
- **THEN** it bursts into sparkles with a chime, "+1" appears, and a heart flies to the hearts row
