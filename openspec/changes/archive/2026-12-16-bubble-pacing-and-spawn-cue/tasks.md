# Tasks

## 1. Spawn pacing in Game.Core

- [x] 1.1 Add `SpawnPaceCheckpoint` (TimeSeconds, PerSecond) and a `SpawnPace` list to `GameConfig`, with defaults (0 s, 0.5/s), (300 s, 2/s) and (600 s, 3/s). Remove `InitialSpawnInterval`, `MinSpawnInterval` and `SpawnIntervalDecayPerSecond`. Verify: a grep of `Assets/` finds no remaining references to the removed fields.
- [x] 1.2 In `TapPopGame`, add `CurrentSpawnRate`: linear interpolation in rate between checkpoints, the first rate before the first checkpoint, and the last rate held after the last one. Make `CurrentSpawnInterval = 1 / CurrentSpawnRate`. Validate the checkpoints in the constructor: none, times not strictly increasing, or a rate ≤ 0 throws `ArgumentOutOfRangeException`. Verify: `Logs/Editor.log` shows no `error CS` after Unity recompiles.
- [x] 1.3 Replace `SpawnInterval_SpeedsUpAndIsClamped` in `TapPopGameTests` with tests for:
  - the rate at 0 s (0.5), 150 s (1.25), 300 s (2), 450 s (2.5), 600 s (3) and 1200 s (3)
  - the interval being the inverse of the rate
  - `Restart` resetting to 0.5
  - invalid checkpoints throwing
  - the first spawn still happening on the first tick and the second one about 2 s later

  Verify: all EditMode tests pass in the Test Runner, or with `./build.ps1 test` while the Editor is closed.

## 2. Spawn tick sound

- [x] 2.1 In `ProceduralSfx`, add a second `AudioSource` and a ~25 ms high, fast-decaying tick clip. Expose `Tick()`, which plays it at a volume scale of about 0.12 with ±3% pitch variation and leaves the main source's pitch alone. Dispose of the new clip. Verify: the project compiles with no new warnings in `Logs/Editor.log`.

## 3. Spawn flash

- [x] 3.1 Add `ProceduralSprites.CreateGlow()`: a white radial sprite whose alpha falls smoothly to 0 at the edge. Verify: it compiles, and the sprite shows a soft round glow with no hard edge when assigned to a test `Image` in Play mode.
- [x] 3.2 Add `UI/SpawnFlashes`, a pooled set of `Image`s on a full-screen layer. Its `Spawn(screenPosition, screenRadius, color)` starts a flash at 1.1× the bubble's diameter that grows to 1.6× over 0.4 s, with alpha going from about 0.25 to 0 on an ease-out curve. `Update(deltaTime)` uses scaled time and returns finished flashes to the pool, with no allocations once the pool is warm. Add a `.meta` if Unity isn't running. Verify: it compiles and has no per-frame allocations, checked in the Profiler's GC Alloc column during a run.
- [x] 3.3 In `UiRoot`, create the flash layer first under the canvas, before the safe area, so it draws below the HUD, the screens, the popups and the pause glass. Expose it as `SpawnFlashes`. Verify: in Play mode a flash near the top never covers the score or the pause icon.

## 4. Wiring and integration

- [x] 4.1 In `GameController`:
  - subscribe to `TapPopGame.TargetSpawned`, and unsubscribe in `OnDestroy`
  - on each spawn, call `_sfx.Tick()` and start a flash sized from the bubble's projected radius
  - call `SpawnFlashes.Update(Time.deltaTime)` each frame

  Verify: in Play mode every new bubble gets a faint flash and a quiet tick, and nothing happens on the menus.
- [x] 4.2 Playtest the pacing and pause behaviour. Verify:
  - for the first minute bubbles appear about every 2 s
  - with the Inspector or a temporary larger `ElapsedTime`, the pace at 5 and 10 minutes matches the spec
  - pausing freezes flashes, stops ticks and doesn't advance the pace
  - with sound off in Settings, the tick is silent
- [x] 4.3 Check `Logs/Editor.log` after the final recompile for any `error CS`, `warning CS` or `UAL0` lines introduced by this change. Verify: none are present.

## Workflow follow-up

- Archive the change with `/openspec-archive-change` after implementation and playtest.
- Commit and push once the user asks.

## Verification notes

- 1.1–1.3, 2.1 and 4.3 were verified by a headless Unity compile and EditMode test run on a copy of the project: 27/27 tests passed, with no compiler or analyzer warnings in `Assets/_Game`.
- 3.1–3.3, 4.1 and 4.2 are implemented, but their Play-mode checks (look and feel, profiler, playtest) were not run before archiving. The user asked to finish without them, so they are still open for a manual playtest.
