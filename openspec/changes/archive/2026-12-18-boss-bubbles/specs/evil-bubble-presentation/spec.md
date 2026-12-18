# Spec Delta

## ADDED Requirements

### Requirement: Boss warning
During a boss warning, a big fiery "BOSS" text with the boss's name under it SHALL show in the middle of the screen
for the whole warning, with a red flash, a light screen shake and the boss's laugh. It SHALL NOT block taps and SHALL
freeze with the game on the pause screen.

#### Scenario: Lucifer incoming
- **WHEN** the screen clears while a Lucifer is waiting
- **THEN** "BOSS" and "Lucifer" show for 2 seconds with a red flash, and then Lucifer appears

#### Scenario: Intro still shown
- **WHEN** a boss type appears for the first time on a device
- **THEN** its one-time intro banner shows after the boss warning, when the boss appears

## MODIFIED Requirements

### Requirement: Debug force-spawn
In development builds, the number keys 1 to 6 SHALL spawn an Imp, Wraith, Hydra, Hellbomb, Watcher Eye or Lucifer
during a run, ignoring unlock levels, the evil share and the on-screen limits. A boss forced this way SHALL skip the
wait for an empty screen: its boss warning SHALL start at once, and the fight SHALL then follow the normal boss rules.
Release builds SHALL NOT react to these keys.

#### Scenario: Test Lucifer
- **WHEN** a developer presses 6 during a run in a development build
- **THEN** the boss warning for Lucifer starts at once and Lucifer appears 2 seconds later

## REMOVED Requirements

### Requirement: Lucifer warning
**Reason**: Lucifer's own announcement is replaced by the boss warning that every boss gets.
**Migration**: See "Boss warning" above.
