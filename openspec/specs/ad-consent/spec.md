# ad-consent Specification

## Purpose

Makes sure ads are only requested with the privacy consent the player's region requires, lets the player change that
choice later, and keeps ad content suitable for the game's audience.

## Requirements

### Requirement: Consent before any ad request
At every launch, before ads are requested, the game SHALL update the player's consent information. Where the player's
region requires consent and no valid choice is stored, the consent form SHALL appear over the main menu. Ads SHALL be
requested only when the consent information allows it.

#### Scenario: First launch in the EEA
- **WHEN** a player in the EEA opens the game for the first time
- **THEN** the consent form appears over the main menu, and no ad is requested before the player answers it

#### Scenario: Region without consent rules
- **WHEN** a player in a region without consent rules opens the game
- **THEN** no consent form appears and ads may be requested

### Requirement: Consent problems never block the game
If the consent information or the form can't be loaded, for example offline, the game SHALL carry on normally. Ads SHALL
then be requested only if a choice stored in an earlier session allows it.

#### Scenario: Offline first launch
- **WHEN** the game is opened for the first time without a network
- **THEN** the main menu works normally and no ad is requested

### Requirement: Players who removed ads are not asked
A player who has removed ads (see remove-ads-purchase) SHALL NOT see the consent form, and no ad SHALL be requested for
them.

#### Scenario: Launch after buying
- **WHEN** a player in the EEA who removed ads opens the game
- **THEN** no consent form appears

### Requirement: Privacy options
While the consent rules require a way to change the choice, Settings SHALL show a PRIVACY OPTIONS button that opens the
consent choices again. Otherwise the button SHALL be hidden.

#### Scenario: Change consent
- **WHEN** a player in the EEA taps PRIVACY OPTIONS in Settings
- **THEN** the consent choices open and the new choice applies to later ad requests

### Requirement: iOS tracking prompt
On iOS, the system's App Tracking Transparency prompt SHALL appear only as part of the consent flow, and the app SHALL
explain the request with "This identifier will be used to deliver personalized ads to you."

#### Scenario: Tracking prompt
- **WHEN** an iOS player goes through the consent flow and the tracking explainer is set up in AdMob
- **THEN** the explainer and then the system prompt appear, and refusing still allows non-personalized ads

### Requirement: Ad content limit
Ads SHALL be limited to content rated for general audiences with parental guidance (maximum ad content rating PG).

#### Scenario: Ad request
- **WHEN** the game requests an ad
- **THEN** the request carries the maximum ad content rating PG
