# sky-and-weather Specification

## Purpose

Gives the play area a living sky: calm weather that drifts slowly between sunny and cloudy in normal play, and a
dramatic weather for each boss fight, without ever competing with the bubbles.

## Requirements

### Requirement: Calm weather drifts slowly
When no boss sequence is in progress, the sky SHALL move between three calm weathers: sunny (a clear blue sky, the sun
visible, a few small clouds), partly cloudy, and cloudy (many clouds, the sun faint). Each SHALL last 40 to 80 s
(configurable) and then change to a different calm weather over about 20 s. Calm weather SHALL also run on the menus.

#### Scenario: Long run without bosses
- **WHEN** 5 minutes of play pass without a boss
- **THEN** the sky has changed weather several times, each change taking about 20 s

#### Scenario: Never the same twice in a row
- **WHEN** a calm weather ends
- **THEN** the next one is one of the other two calm weathers

### Requirement: Calm weather stays in the background
Calm weather SHALL stay soft and low in contrast. Clouds SHALL look out of focus. The sun SHALL be a dim, blurry glow
with no rays, glare or lens flare, and passing clouds SHALL cover it. Calm weather SHALL have no flashes, rain or other
effects besides drifting clouds.

#### Scenario: Sunny sky
- **WHEN** the weather is sunny
- **THEN** the sun shows as a soft glow, and bubbles of every colour stay clearly visible in front of the sky

### Requirement: Each boss brings its own weather
Each boss type SHALL name its weather by key in its data. By default the Hellbomb SHALL bring heavy storm clouds, the
Watcher Eye rain and a thunderstorm, and Lucifer hellfire with an erupting volcano. A boss with no weather key, or an
unknown one, SHALL bring heavy storm clouds. Evil types that are not bosses SHALL NOT change the weather.

#### Scenario: Watcher Eye fight
- **WHEN** a Watcher Eye boss fight is in progress
- **THEN** it rains and lightning strikes

#### Scenario: New boss without a weather key
- **WHEN** a new boss type without a weather key is fought
- **THEN** heavy storm clouds fill the sky

#### Scenario: Imp
- **WHEN** an Imp appears
- **THEN** the weather does not change

### Requirement: The storm gathers, breaks and clears with the boss sequence
When a boss is chosen, its weather SHALL start gathering within about 4 s: the sky darkens and the clouds thicken, with
no rain, lightning or eruptions yet. When the boss warning starts, the weather SHALL reach full strength within 2 s and
its active effects SHALL start. When the fight ends, the sky SHALL clear within about 8 s: to sunny weather after a
popped boss, to cloudy weather after an escape.

#### Scenario: Screen still clearing
- **WHEN** Lucifer is chosen while bubbles are still on screen
- **THEN** the sky darkens towards hellfire, but the volcano does not erupt yet

#### Scenario: Boss warning
- **WHEN** the boss warning for a Watcher Eye starts
- **THEN** rain begins and the first lightning strikes before the warning ends

#### Scenario: Boss popped
- **WHEN** the player pops the Hellbomb
- **THEN** the storm clouds clear within about 8 s and the sun comes out

#### Scenario: Boss escaped
- **WHEN** a Watcher Eye escapes
- **THEN** the rain and lightning stop, and the sky clears to cloudy weather

#### Scenario: Boss forced with a debug key
- **WHEN** a boss is forced in a development build, skipping the wait for an empty screen
- **THEN** its weather gathers and breaks during the boss warning

### Requirement: Weather resets with the run
Game over SHALL clear the weather back to calm within about 8 s, behind the game-over screen. Starting a new run or
returning to the main menu SHALL bring calm weather within about 1 s.

#### Scenario: Game over during a thunderstorm
- **WHEN** the run ends during a Watcher Eye fight
- **THEN** the rain and lightning stop, and the sky clears behind the game-over screen

#### Scenario: Play again at once
- **WHEN** the player starts a new run 2 s after a game over that happened in a storm
- **THEN** the new run starts under calm weather

### Requirement: Heavy storm clouds
Heavy storm weather SHALL turn the sky dark slate grey, fill it with dense, dark, low clouds that drift clearly faster
than calm clouds, and hide the sun.

#### Scenario: Hellbomb fight
- **WHEN** a Hellbomb boss fight is in progress
- **THEN** the sky is dark grey, heavy clouds race across it, and the sun is hidden

### Requirement: Rain and thunderstorm
The thunderstorm SHALL look like heavy storm clouds with slanted rain falling behind the bubbles. Lightning SHALL
strike every 3 to 7 s (random): the sky flashes, and a distant thunder rumble follows after a short delay. Some strikes
SHALL show a jagged bolt far away in the sky. A soft rain sound SHALL play while it rains, fading in and out with the
rain.

#### Scenario: Twenty seconds of thunderstorm
- **WHEN** a Watcher Eye fight lasts 20 s
- **THEN** rain falls and is heard the whole time, and 3 to 6 lightning strikes happen, each followed by thunder

#### Scenario: Thunderstorm ends
- **WHEN** the Watcher Eye fight ends
- **THEN** the rain sound fades out together with the rain

### Requirement: Hellfire and volcano eruption
Hellfire weather SHALL turn the sky dark crimson with a near-black top. A volcano with glowing lava SHALL stand on the
horizon, flames SHALL flicker along the bottom edge, and embers SHALL rise behind the bubbles. The volcano SHALL erupt
every 4 to 7 s (random) with a lava fountain, an ash plume and a deep rumble.

#### Scenario: Lucifer fight
- **WHEN** a Lucifer boss fight lasts 15 s
- **THEN** the volcano erupts two to three times, and Lucifer and its Imps stay clearly visible in front of the sky

### Requirement: Weather never gets in the way
All weather SHALL be drawn behind the bubbles and drops and SHALL NOT block taps. Bubbles and drops SHALL stay clearly
visible in every weather. A lightning strike SHALL brighten the sky at most twice within half a second and never
turn it white, and strikes SHALL be at least 3 s apart. Weather SHALL freeze while the game is paused.

#### Scenario: Tap during rain
- **WHEN** the player taps a bubble while rain falls in front of the sky
- **THEN** the bubble is hit as usual

#### Scenario: Pause during a thunderstorm
- **WHEN** the player pauses during a Watcher Eye fight
- **THEN** the rain stops in place and no lightning strikes until the game resumes

### Requirement: Weather sounds follow the settings
Thunder, volcano rumbles and the rain sound SHALL follow the volume and sound on/off settings, and SHALL go quiet while
the game is paused. Calm weather SHALL make no sound.

#### Scenario: Sound off
- **WHEN** sound is off in Settings during a thunderstorm
- **THEN** lightning still flashes and rain still falls, but no thunder or rain is heard

#### Scenario: Pause during rain
- **WHEN** the player pauses during a Watcher Eye fight
- **THEN** the rain sound stops until the game resumes
