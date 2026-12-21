# Tasks

## 1. Core: weather data and director

- [x] 1.1 Add `WeatherKey` to `EvilBubbleDefinition`, set `weather.storm` / `weather.thunderstorm` / `weather.inferno` on the Hellbomb, Watcher Eye and Lucifer in `EvilBubbleDefaults`, and add `WeatherSettings` (calm keys, hold 40–80 s, change 20 s, gather 0.6 over 4 s, break 2 s, clear 8 s, fast clear 1 s, default boss weather) to `GameConfig`; verify that Unity compiles with no `error CS` or new warnings
- [x] 1.2 Add `Core/Weather/WeatherDirector` (attach/detach to `VSTapGame.Event`, own `IRandom`, `Update(dt)`, `SkipCalm()`, and the `CalmFrom`/`CalmTo`/`CalmBlend`/`BossWeather`/`BossStrength`/`StormActive` state from design decision 1); verify that it compiles
- [x] 1.3 Add `Tests/EditMode/WeatherDirectorTests.cs` covering: the calm hold and change timings, never the same calm twice, queued → gather without `StormActive`, incoming → full strength with `StormActive` (also with no prior queue), popped → sunny, escaped → cloudy, game over → clear, run started → fast clear, the fallback key for a boss without one, and the default bosses' keys; verify that all EditMode tests pass
- [x] 1.4 Document the weather key in the `EvilBubbleDefaults` summary and the evil-bubbles bullet in `AGENTS.md`; verify that both say a boss names its weather by key, with storm clouds as the fallback

## 2. Calm sky

- [x] 2.1 Add `WeatherPreset` and the presets by key (sunny, fair, cloudy, storm, thunderstorm, inferno) in `Runtime/Weather`; verify that it compiles
- [x] 2.2 Rework `Backdrop`: the two-layer animated sky gradient, the soft sun, about 14 ranked clouds fading with coverage, wind-driven drift, the two scrolling storm-ceiling noise layers, and `Apply(preset blend)`; remove `SetDarkness`; verify that it compiles and nothing is allocated per frame (no `new` or LINQ in the update path)
- [x] 2.3 Wire it in `GameController`: create and attach the `WeatherDirector`, update it and the backdrop with scaled time on every screen, and add the development-only W key (`PointerInput`) to skip to the next calm weather; verify in Play mode that the menu and a run show calm weather, and that W changes it over about 20 s
- [x] 2.4 Remove Lucifer's sky darkening (`EvilBubbleViews.SkyDarkened`, the `EvilPresenter` calls); verify that it compiles and no code references `SetDarkness` or `SkyDarkened`

## 3. Boss weather

- [x] 3.1 Heavy storm clouds: the storm preset (slate sky, dense dark clouds, fast wind, no sun, ceiling on); verify in Play mode with debug key 4 (Hellbomb) that the storm gathers during the warning and clears within about 8 s after the fight
- [ ] 3.2 Add the pooled `WeatherEffects` rain and lightning (flash pulses with the 3 s and two-pulse limits, occasional bolt), `ProceduralSfx.Thunder()` and the looping rain sound (`ProceduralSfx.SetRain`) that fades with the rain; verify in Play mode with debug key 5 (Watcher Eye) that rain falls behind the eye and is heard, strikes come every 3–7 s with thunder, and taps still hit the eye
- [ ] 3.3 Add the inferno: the volcano silhouette with lava, eruptions (crater glow, lava sparks, ash), bottom flames, rising embers and `ProceduralSfx.Rumble()`; verify in Play mode with debug key 6 (Lucifer) that the volcano erupts every 4–7 s with a rumble and that Lucifer and its Imps stay clearly visible
- [ ] 3.4 Check the run edges: pause mid-storm (everything freezes and the rain goes quiet), game over in a storm (it clears behind the game-over screen), play again or return to the menu (calm within about 1 s), and sound off (no thunder, rumble or rain); verify each in Play mode

## 4. Integration

- [ ] 4.1 Play a development build on an Android phone through calm weather and all three boss fights; verify a steady frame rate, no GC allocations in the Profiler during a thunderstorm and an eruption, and that the calm sky never distracts from the bubbles
