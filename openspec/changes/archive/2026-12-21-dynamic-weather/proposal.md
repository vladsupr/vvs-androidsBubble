# Proposal

## Why

The sky behind the bubbles never changes: the same light-blue gradient and drifting clouds for the whole run. Boss
fights are the game's big moments, but apart from Lucifer slightly darkening the sky, the world doesn't react to them.
A sky that changes slowly in normal play, and turns dramatic when a boss comes, would make runs feel more alive.

## What Changes

- **Calm weather drifts slowly.** Without a boss, the sky moves between three calm weathers: sunny, partly cloudy and
  cloudy. Each lasts 40–80 s, and changing from one to the next takes about 20 s. The sun is a soft, blurry glow with
  no rays or glare. Clouds stay hazy and low in contrast, so nothing competes with the bubbles. This also runs on the
  menus.
- **Each boss brings its own weather,** rising in drama with the bosses' unlock order:
  - Hellbomb: heavy, dark storm clouds racing across a slate-grey sky.
  - Watcher Eye: the same storm plus slanted rain and lightning every few seconds, with distant thunder.
  - Lucifer: hellfire. A dark crimson sky, a volcano on the horizon erupting lava and ash, flames along the bottom
    and embers rising. This replaces the slight darkening Lucifer causes today.
- **The weather follows the boss sequence.** When a boss is chosen, its storm starts gathering while the screen
  clears. At the "BOSS" warning, the storm breaks: rain starts, lightning strikes, or the volcano erupts. When the fight
  ends, the sky clears within about 8 s: the sun comes out after a popped boss, and a cloudy sky follows an escaped one.
  Game over, a new run and the main menu bring calm weather back.
- **Safe and readable.** Weather is always drawn behind the bubbles and drops, never blocks taps, and freezes while
  paused. Lightning never whites out the screen: at most two short pulses per strike, and strikes at least 3 s apart.
- **Sounds:** a soft rain sound while it rains, a thunder rumble after each lightning strike and a deep rumble for
  each eruption. All follow the sound settings and go quiet while paused. Calm weather is silent.
- A boss's weather is data: a `WeatherKey` in its definition, like its art and sound keys. A boss without a key, or
  with an unknown one, gets the storm clouds.

## Capabilities

### New Capabilities

- `sky-and-weather`: the sky behind the play area, its calm weather cycle, the weather for each boss, and how the
  weather follows the boss sequence and the run.

### Modified Capabilities

- `evil-bubble-presentation`: "State is visible" no longer says that Lucifer darkens the sky; its hellfire weather
  takes over.

## Impact

- `Game.Core`: a `WeatherKey` on `EvilBubbleDefinition` with the default bosses' keys, `WeatherSettings` in
  `GameConfig`, and a `WeatherDirector` that reacts to game events (like `AccoladeSystem`). It has its own random
  stream, never the gameplay ones. New EditMode tests cover it.
- `Game.Runtime`: `Backdrop` gets an animated sky, a sun, and clouds that come and go. New weather presets and effects
  cover rain, lightning, the volcano, flames and embers. `ProceduralSfx` gets thunder, a rumble and a rain loop. `GameController`
  wires the director and the presentation together. A development-only W key skips to the next calm weather. Lucifer's
  sky darkening (`SetDarkness`, `SkyDarkened`) is removed.
- No new assets: everything is drawn and synthesized in code. No platform-specific code.
