# ad-gate Specification

## Purpose

Keeps the game free for casual play: each day starts with a few runs without ads, and after that every extra run is
earned by watching a rewarded ad, unless the player has removed ads.

## Requirements

### Requirement: Free runs each day
The first 2 runs that start on each local calendar day SHALL start without an ad. A run counts when it starts, from START
or from PLAY AGAIN, whether it was free or earned with an ad. A run left early through the pause menu still counts.

#### Scenario: First two runs of the day
- **WHEN** the player starts a run twice on a day with no earlier runs
- **THEN** both runs start at once, without an ad offer

#### Scenario: Third run of the day
- **WHEN** the player taps PLAY AGAIN after the second run of the day ends
- **THEN** the ad offer opens instead of a run

### Requirement: The count resets each day
The run count SHALL reset when the local date changes. If the device clock is set back to a date earlier than the day
of the last counted run, the count SHALL NOT reset until the clock reaches a later date than that day.

#### Scenario: Next day
- **WHEN** the player used both free runs yesterday and starts a run today
- **THEN** the run starts without an ad offer

#### Scenario: Clock set back
- **WHEN** the player used both free runs today, sets the device date to yesterday and taps START
- **THEN** the ad offer opens

### Requirement: The count is remembered
The day and the number of runs started on it SHALL be saved on the device when a run starts, so that closing or
restarting the app does not give back free runs.

#### Scenario: Restart after two runs
- **WHEN** the player plays two runs, closes the app, opens it again the same day and taps START
- **THEN** the ad offer opens

### Requirement: The ad offer replaces the run
When the day's free runs are used up and ads are not removed, START and PLAY AGAIN SHALL open the ad offer instead of
starting a run, if an ad is ready or loading. The offer SHALL say that today's free games are used up and that watching
an ad earns one game. It SHALL offer WATCH AD & PLAY, REMOVE ADS (see remove-ads-purchase) and NOT NOW.

#### Scenario: Offer contents
- **WHEN** the ad offer opens and the store has the remove-ads product
- **THEN** it shows the explanation, WATCH AD & PLAY, REMOVE ADS with the price, and NOT NOW

### Requirement: Watching the whole ad earns a run
WATCH AD & PLAY SHALL show a rewarded ad. If the ad grants its reward, the offer SHALL close and a run SHALL start. If the
player closes the ad before the reward, no run SHALL start, and the offer SHALL stay open and say that the whole ad must
be watched to play.

#### Scenario: Ad watched to the end
- **WHEN** the player taps WATCH AD & PLAY and watches the ad until it grants the reward, then closes it
- **THEN** a run starts

#### Scenario: Ad closed early
- **WHEN** the player closes the ad before it grants the reward
- **THEN** no run starts and the offer is shown again with a note that the whole ad must be watched

### Requirement: Waiting for an ad that is still loading
If the ad is still loading when the player taps WATCH AD & PLAY, the button SHALL say that the ad is loading and stop
responding, and the game SHALL wait up to 5 seconds for the ad before giving up.

#### Scenario: Ad arrives while waiting
- **WHEN** the player taps WATCH AD & PLAY while the ad is loading and it finishes loading 2 seconds later
- **THEN** the ad is shown

### Requirement: No ad means a free run
When no ad can be shown, the run SHALL start without one. This covers no network, no ad available, consent not given,
ads not supported on the platform, a load that fails or takes longer than 5 seconds, and an ad that fails to open. If
no ad is ready or loading when START or PLAY AGAIN is tapped, the run SHALL start without showing the offer.

#### Scenario: Offline
- **WHEN** the device is offline, the free runs are used up and the player taps START
- **THEN** a run starts at once, without the offer

#### Scenario: Loading takes too long
- **WHEN** the player taps WATCH AD & PLAY and the ad has not loaded after 5 seconds
- **THEN** the offer closes and a run starts

### Requirement: Declining the offer
NOT NOW SHALL close the offer and return to the screen it was opened from (the main menu or the game-over screen) without
starting a run.

#### Scenario: Not now from the game-over screen
- **WHEN** the player opened the offer with PLAY AGAIN and taps NOT NOW
- **THEN** the game-over screen is shown again and no run starts

### Requirement: No ads once removed
Once ads are removed (see remove-ads-purchase), START and PLAY AGAIN SHALL always start a run at once, and no ad SHALL be
requested or shown.

#### Scenario: Third run after removing ads
- **WHEN** a player who removed ads taps START for the fifth time in a day
- **THEN** the run starts at once

### Requirement: Free runs left are shown
While ads are not removed, the main menu SHALL show how many free games are left today: "2 free games left today",
"1 free game left today" or "No free games left today".

#### Scenario: After one run
- **WHEN** the player has started one run today and returns to the main menu
- **THEN** the menu shows "1 free game left today"

### Requirement: Game sounds pause during an ad
While an ad is on screen, the game's own sounds SHALL be paused. They SHALL resume when the ad closes.

#### Scenario: Thunderstorm during an ad
- **WHEN** an ad opens while a boss's thunderstorm is sounding
- **THEN** the game's sounds are silent until the ad closes

### Requirement: No real ads outside release builds
Development builds SHALL request only Google's test ads, and the Editor SHALL show a simulated ad instead of a real one,
so that testing never produces real ad traffic.

#### Scenario: Development build
- **WHEN** a development build shows a rewarded ad
- **THEN** it is a test ad
