## ADDED Requirements

### Requirement: Old scores are converted once
Scores stored before normal pops became worth 10 points SHALL be multiplied by 10 the first time the game starts
with the new rules, and SHALL NOT be converted again afterwards.

#### Scenario: Upgrade
- **WHEN** a device with stored scores 42 and 17 starts the new version for the first time
- **THEN** the table shows 420 and 170

#### Scenario: Second start
- **WHEN** the game starts again later
- **THEN** the scores are not multiplied again
