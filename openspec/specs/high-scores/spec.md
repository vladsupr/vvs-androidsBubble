# high-scores Specification

## Purpose

Keeps a local top-10 leaderboard on the device, ranks new scores against it, and shows it to the player.

## Requirements

### Requirement: Top 10 scores, highest first
The game SHALL keep at most 10 scores on the device, sorted from highest to lowest. The best score is the first
entry, or 0 when the table is empty.

#### Scenario: Eleventh score
- **WHEN** the table already holds 10 scores and a score higher than the lowest one is submitted
- **THEN** the new score is inserted in order and the lowest score is dropped

### Requirement: Submitting a score returns its rank
Submitting a score SHALL return its 1-based position in the table, or 0 if it did not make the table. Scores of
0 or less SHALL never be recorded. A score equal to an existing one SHALL rank below it.

#### Scenario: New best
- **WHEN** a score higher than every stored score is submitted
- **THEN** it is stored first and the rank returned is 1

#### Scenario: Not good enough
- **WHEN** the table is full and the submitted score is not higher than the lowest entry
- **THEN** it is not stored and the rank returned is 0

#### Scenario: Zero score
- **WHEN** a run ends with a score of 0
- **THEN** nothing is stored and the rank returned is 0

#### Scenario: Tie
- **WHEN** a score equal to the current best is submitted
- **THEN** it is stored second, below the existing equal score

### Requirement: Scores survive app restarts
Every change to the table SHALL be written to the device's storage immediately, and the table SHALL be loaded
again when the app starts.

#### Scenario: Restart the app
- **WHEN** the player sets a high score, closes the app and opens it again
- **THEN** the score is still in the table

### Requirement: Damaged or old saved data is handled gracefully
When loading, invalid and non-positive entries SHALL be skipped and the rest sorted and capped at 10. If no
table is stored but a best score from the first version of the game is, that score SHALL become the table's
only entry.

#### Scenario: Corrupt entry
- **WHEN** the stored table contains an entry that is not a number
- **THEN** that entry is ignored and the valid scores load normally

#### Scenario: Upgrade from the first version
- **WHEN** the device has only the old single best score of 25
- **THEN** the table loads with 25 as its only entry

### Requirement: High-score screen
The High Scores screen SHALL list ranks 1 to 10 with their scores, showing "-" for empty slots. With no scores
at all it SHALL show "No scores yet. Go pop some circles!" instead. The entry from the player's latest run in
this session SHALL be highlighted.

#### Scenario: Just set a 3rd-place score
- **WHEN** the player's last run ranked 3rd and they open High Scores
- **THEN** row 3 is highlighted

### Requirement: Game-over and menu show the ranking
The game-over screen SHALL show the final score with "NEW BEST!" for rank 1, "#N on the leaderboard" for ranks
2 to 10, and nothing extra otherwise. The main menu SHALL show "BEST <score>" once a best score exists.

#### Scenario: Second place
- **WHEN** a run ends with the second-highest score ever
- **THEN** the game-over screen shows "#2 on the leaderboard"

#### Scenario: First launch
- **WHEN** no score has been recorded yet
- **THEN** the main menu shows no best score

### Requirement: Old scores are converted once
Scores stored before normal pops became worth 10 points SHALL be multiplied by 10 the first time the game starts
with the new rules, and SHALL NOT be converted again afterwards.

#### Scenario: Upgrade
- **WHEN** a device with stored scores 42 and 17 starts the new version for the first time
- **THEN** the table shows 420 and 170

#### Scenario: Second start
- **WHEN** the game starts again later
- **THEN** the scores are not multiplied again
