# Spec Delta

## MODIFIED Requirements

### Requirement: Fewer lives, more health drops
While eligible, health drops SHALL come at random moments with an average spacing that depends on the current lives:
about 20 s at 1 life, 40 s at 2, 60 s at 3 and 90 s at 4 (configurable). When lives change, the pace SHALL change
at once, keeping the progress made towards the next drop.

#### Scenario: Last life
- **WHEN** a player stays at 1 life for 10 minutes of play
- **THEN** about 30 health drops are announced (one every 20 s on average)

#### Scenario: Three lives
- **WHEN** a player stays at 3 lives for 15 minutes of play
- **THEN** about 15 health drops are announced (one every 60 s on average)
