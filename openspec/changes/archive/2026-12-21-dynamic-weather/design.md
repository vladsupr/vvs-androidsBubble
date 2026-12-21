# Design

## Context

- `Runtime/Rendering/Backdrop` draws the sky as a camera-space canvas at the far plane: a fixed 1×128 gradient texture
  at sorting order -100. Nine clouds made of feathered puff sprites sit between 6 and 22 units behind the play plane,
  at sorting order -75. They are tinted towards the sky colour, so they look out of focus without any
  post-processing. `SetDarkness` multiplies everything by a purple tint while Lucifer is on screen
  (`EvilBubbleViews.SkyDarkened` → `EvilPresenter`).
- The boss sequence already publishes `BossQueued` (wait for an empty screen), `BossIncoming` (warning, 2 s) and
  `BossEnded` (value 1 = popped), all tagged with the boss id. A boss forced with a debug key skips `BossQueued`.
  `GameOver` ends a run without `BossEnded`. `RunStarted` is also published when returning to the main menu
  (`ShowMainMenu` restarts the game).
- `AccoladeSystem` (Core) + `AccoladePresenter` (Runtime) set the pattern: Core logic listens to `VSTapGame.Event`
  and is tested, and Runtime only draws.
- The backdrop is updated every frame with scaled time, so it already freezes while paused.

## Goals / Non-Goals

**Goals:**
- One small, tested piece of Core logic decides which weather to show. Rendering only blends presets.
- No per-frame allocations. Every weather element is pooled and created once. Overdraw stays bounded on mid-range
  phones.

**Non-Goals:**
- No day and night cycle: calm weather is always daytime.
- Weather does not react to what a boss does (hits, teleports, dashes); only the boss sequence drives it.
- No real audio clips: thunder, rumble and rain are procedural placeholders.

## Decisions

1. **`WeatherDirector` in Core, attached to the game's events like `AccoladeSystem`.** It owns the state and the
   timing. Runtime reads it each frame:
   - `CalmFrom`, `CalmTo`, `CalmBlend`: the calm cycle, as keys `weather.sunny`, `weather.fair`, `weather.cloudy`.
   - `BossWeather`: the key, or null.
   - `BossStrength`: 0 to 1, moving towards 0.6 while gathering and 1 at full strength.
   - `StormActive`: true from the warning until the fight ends. It switches rain, lightning and eruptions on and off.

   Events: `BossQueued` → gather. `BossIncoming` → break, also without a prior `BossQueued`. `BossEnded` → the calm
   weather underneath jumps to sunny (popped) or cloudy (escaped), then strength falls to 0 over the clear time. The
   jump can't be seen, because the boss weather covers it at full strength. `GameOver` → clear. `RunStarted` → fast
   clear.

   It draws from its own `IRandom`, so it never changes the gameplay sequence. Every number lives in a new
   `WeatherSettings` in `GameConfig`: calm hold 40–80 s, calm change 20 s, gather 0.6 over 4 s, break over 2 s, clear
   over 8 s, fast clear over 1 s.

   *Alternative:* keeping the logic inside Runtime would leave it untested, since the EditMode tests only reference
   `Game.Core`.

2. **`WeatherKey` on `EvilBubbleDefinition`,** next to `VisualKey` and `AudioKey`. The defaults are `weather.storm`
   (Hellbomb), `weather.thunderstorm` (Watcher Eye) and `weather.inferno` (Lucifer). A missing key falls back to
   `WeatherSettings.DefaultBossWeather` (`weather.storm`). The Runtime presets are looked up by key; an unknown key
   gets the storm preset. *Alternative:* putting the weather in `EvilStyle` (by `VisualKey`) would hide a gameplay-facing
   choice inside the art code. The definition is where designers already set a boss's keys.

3. **Presets plus blending.** A `WeatherPreset` is a plain set of numbers and colours: sky top and bottom, cloud
   tint, opacity and coverage, wind, sun strength, storm-ceiling strength, rain, lightning interval, and inferno on or
   off. Each frame: calm = lerp(CalmFrom, CalmTo, CalmBlend); final = lerp(calm, boss, BossStrength). Rain, lightning
   and eruptions run only while `StormActive`; rain fades in and out over about 1 s.

4. **Animated sky without rewriting textures.** The sky becomes two stacked full-screen images: a solid bottom colour,
   and an alpha gradient (clear at the bottom, opaque at the top) tinted with the top colour. Changing colours only sets
   two `Image.color` values. A lightning flash adds a brightness on top of both, capped well below white.

5. **Clouds come and go in place.** A pool of about 14 puff clouds. Each has a fixed rank, and it fades in when
   `coverage` rises past that rank and out when coverage falls below it, so clouds form and dissolve. Speed follows the
   wind; tint and opacity follow the preset. For storms, two full-width layers of soft procedural noise scroll at
   different speeds near the top. They give a heavy overcast ceiling for the cost of two quads, instead of dozens of
   overlapping puffs.

6. **Sun:** a feathered glow sprite at the far end of the cloud depth range, drawn before the clouds so they pass in
   front of it. Its alpha follows `sun` and is capped low. It drifts very slowly across the upper sky.

7. **Storm effects** live in a pooled `WeatherEffects`, all behind the play plane at sorting orders between the sky and
   the accolades:
   - Rain: about 80 thin streaks, slanted by the wind.
   - Lightning: a strike every 3–7 s, never closer than 3 s, with one or two flash pulses within 0.5 s. A third of the
     strikes show a jagged bolt; a few bolt sprites are generated once at startup. Thunder follows after 0.3–1.2 s.
   - Inferno:
     - A procedural volcano silhouette with pulsing lava streaks, low at the far end of the sky.
     - Eruptions every 4–7 s: a crater glow, about 30 lava sparks arcing up and falling back, and a few ash puffs that
       rise and spread.
     - A row of flickering flame sprites along the bottom.
     - About 40 rising embers.

8. **Sounds:** `ProceduralSfx.Thunder()` (a crack, then a long low-passed rumble) and `ProceduralSfx.Rumble()` (a deep
   boom), played on their own source so they never change the pitch of the gameplay sounds. Rain is a loop: about 3 s
   of filtered noise with soft droplet ticks, made seamless by crossfading its ends, on a looping source.
   `ProceduralSfx.SetRain(amount)` sets its volume from the rain amount, so it fades in and out with the rain, and
   stops the source when there is no rain. All are placeholders synthesized at startup. The existing settings already
   cover them: `AudioListener.volume` for volume and mute, and `AudioListener.pause` while paused.

9. **Lucifer's darkening is replaced.** `Backdrop.SetDarkness`, `EvilBubbleViews.SkyDarkened` and the
   `EvilPresenter` calls go away. `EvilStyle.Infernal` keeps its fiery aura and popups.

10. **Development helper:** in Editor and development builds, the W key makes the director move to the next calm
    weather at once (over the normal 20 s change), so the calm cycle can be checked without waiting minutes.

## Risks / Trade-offs

- [Overdraw from large transparent puffs and the storm ceiling on low-end phones] → The cloud count is capped, storms
  use the two-quad ceiling, and particle pools are fixed. Check the frame rate on a device during a Lucifer fight.
- [Dark storm or hellfire skies make dark evil bubbles harder to see] → Keep the middle of the sky dark but not
  saturated, and keep the brightest fire in the bottom quarter. Every evil bubble keeps its outline and aura; check
  Lucifer and the Imps during an eruption.
- [Lightning and photosensitivity] → Hard limits: two pulses at most, 3 s apart at least, and never more than a capped
  brightening of the sky.
- [Calm changes too subtle or too strong] → All timings live in `WeatherSettings` and all looks in the presets, so
  tuning is data only.
