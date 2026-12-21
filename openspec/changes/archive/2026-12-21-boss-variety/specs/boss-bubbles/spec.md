# Spec Delta

## ADDED Requirements

### Requirement: Every boss is met early
When a regular spawn picks a boss and an unlocked boss that can appear has not appeared yet in this run, that boss
SHALL come instead; with several, the one unlocked most recently SHALL come first. Only which boss comes SHALL change,
not when. A forced boss (development keys) SHALL count as having appeared, and a new run SHALL forget them all.

#### Scenario: New boss met first
- **WHEN** the Hellbomb has already appeared this run, the Watcher Eye has just unlocked, and the weighted pick is
  the Hellbomb
- **THEN** the Watcher Eye comes instead

#### Scenario: Two unmet bosses
- **WHEN** at level 20 no boss has appeared yet this run and a boss is picked three times
- **THEN** Lucifer comes first, then the Watcher Eye, then the Hellbomb

#### Scenario: New run
- **WHEN** a run ends and a new one starts
- **THEN** no boss counts as having appeared

### Requirement: No boss twice in a row
When every unlocked boss has appeared and a regular spawn picks the same boss as the last one in this run, another
unlocked boss that can appear SHALL come instead, chosen by weight. If there is none, the same boss SHALL come again.

#### Scenario: Repeat avoided
- **WHEN** every unlocked boss has appeared, the last boss was the Hellbomb, and the weighted pick is the Hellbomb
- **THEN** the Watcher Eye or Lucifer comes instead

#### Scenario: Only one boss unlocked
- **WHEN** only the Hellbomb is unlocked and it was also the last boss
- **THEN** the Hellbomb comes again
