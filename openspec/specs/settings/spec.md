# settings Specification

## Purpose

Lets the player control sound volume, mute all sound, and turn vibration on or off, and remembers those
choices on the device.

## Requirements

### Requirement: Default settings
On first launch, volume SHALL be 80%, sound SHALL be on and vibration SHALL be on.

#### Scenario: Fresh install
- **WHEN** the player opens Settings for the first time
- **THEN** volume shows 80%, SOUND: ON and VIBRATION: ON

### Requirement: Master volume
A volume slider SHALL set the master volume for every game sound from 0% to 100% in 1% steps. Values outside
that range SHALL be clamped. While the slider is dragged, a pop sound SHALL preview the new level, at most
about 8 times per second.

#### Scenario: Lower the volume
- **WHEN** the player drags the volume slider to 30%
- **THEN** the value shows "30%" and all game sounds play at 30%

### Requirement: Sound on/off
The SOUND button SHALL toggle all game sound. While sound is off, nothing SHALL be heard, the volume slider SHALL
be disabled and show "muted", and the chosen volume SHALL be kept for when sound is turned back on, which plays
a short pop as confirmation.

#### Scenario: Mute and unmute
- **WHEN** the player turns sound off at 60% volume and later back on
- **THEN** the game is silent while off, and after turning it on the volume is 60% again

### Requirement: Vibration on/off
The VIBRATION button SHALL toggle all haptic feedback. Turning it on SHALL give a short vibration as
confirmation.

#### Scenario: Vibration off
- **WHEN** vibration is off and the player pops a target
- **THEN** the phone does not vibrate

### Requirement: Settings are remembered
Settings SHALL apply immediately and be saved to the device when the player leaves the Settings screen, when
the app goes to the background and when it quits. Unchanged settings SHALL NOT trigger a write.

#### Scenario: Restart after changing settings
- **WHEN** the player turns vibration off, returns to the menu, and restarts the app
- **THEN** vibration is still off
