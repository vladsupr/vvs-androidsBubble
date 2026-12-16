# Design

## Context

- **Spawn pacing today:** it lives in `Game.Core`.
  - `TapPopGame.CurrentSpawnInterval` is `max(MinSpawnInterval, InitialSpawnInterval - SpawnIntervalDecayPerSecond × ElapsedTime)`.
  - After each spawn, the spawn timer is reset to the interval at that moment.
  - The first spawn happens on the first tick.
- **Play time:** `ElapsedTime` only advances inside `Tick`. `GameController` doesn't call `Tick` while the
  game is paused, in a menu, or in the background, so paused time already doesn't count.
- **Spawn event:** `TapPopGame.TargetSpawned` already exists, but nothing in `Game.Runtime` subscribes to it.
- **Sounds:** `ProceduralSfx` synthesizes clips at startup and plays them through one `AudioSource` using
  `PlayOneShot`, changing that source's pitch each time. The master volume and mute come from
  `AudioListener.volume`.
- **Visual effects so far:**
  - `Effects` uses opaque, lit 3D pieces drawn with the single Standard material.
  - `ComicPopups` uses pooled uGUI text on the screen-space overlay canvas.
- **Constraints:**
  - Game rules stay in `Game.Core` with EditMode tests.
  - No asset files and no platform-specific code.
  - No allocations per frame.

## Goals / Non-Goals

**Goals:**
- A pacing curve that is plain data, easy to retune and fully unit-tested.
- Spawn cues cheap enough to run three times a second on low-end phones.

**Non-Goals:**
- Changing target lifetime, size, `MaxTargets`, scoring or lives.
- Haptics on spawn: three buzzes a second would be unpleasant.
- Showing the current pace or play time in the HUD.

## Decisions

### 1. Pace checkpoints in spawns per second, interpolated linearly in rate

- **Config:** `GameConfig` gets an ordered list of `SpawnPaceCheckpoint { float TimeSeconds; float PerSecond; }`.
  The defaults are (0 s, 0.5), (300 s, 2), (600 s, 3).
- **Interpolation:**
  - `TapPopGame.CurrentSpawnRate` interpolates the rate linearly between the two checkpoints around `ElapsedTime`.
  - Before the first checkpoint it uses the first rate; after the last checkpoint it holds the last rate.
  - `CurrentSpawnInterval` becomes `1 / CurrentSpawnRate`.
- **Why rate rather than interval:** interpolating the interval would put most of the speed-up at the end
  of each segment. Interpolating the rate means "twice as many bubbles" arrives evenly, which matches how
  players feel the difficulty.
- **Alternative rejected:** a smooth curve such as an exponential. It's harder to reason about, and the
  request is stated as checkpoints.
- **Validation:** the constructor checks the checkpoints and throws `ArgumentOutOfRangeException` when
  there are none, when the times don't strictly increase, or when a rate isn't positive. This matches how
  it already validates `MinSpawnInterval`.
- **Removed config fields:** `InitialSpawnInterval`, `MinSpawnInterval` and `SpawnIntervalDecayPerSecond`.
  This sample has no other consumers and no saved config, so no migration is needed.

### 2. Spawn timing stays "interval sampled at spawn time"

- After a spawn the timer resets to the current interval, as it does today. At these rates, sampling once
  per spawn is indistinguishable from integrating the rate continuously, and the existing behaviour and
  tests keep their structure.
- The first spawn still happens immediately.
- **Edge case:** the 2 s starting interval is now as long as a bubble's lifetime, so for the first minute
  only about one bubble is on screen at a time. This is intended: it's the "2 times slower" start.

### 3. Tick on its own AudioSource

- `ProceduralSfx` gets a very short tick clip: a high, fast-decaying sine click of about 25 ms with a little
  noise. It plays through a second `AudioSource` at a low volume scale, around 0.12 relative to the other
  sounds.
- **Why a separate source:** changing the shared source's pitch also retunes pops that are still playing.
  At three ticks a second that would audibly warble the pop sounds.
- Pitch varies only slightly (±3%), so the tick sounds alive without becoming a melody.
- Master volume and mute apply automatically through `AudioListener`, and pausing silences it through
  `AudioListener.pause`.

### 4. Flash as pooled uGUI glow sprites on a layer below the HUD

- **Look:** a new `ProceduralSprites.CreateGlow()` makes a soft radial gradient: white, with alpha falling
  smoothly to 0 at the edge.
- **Pool:** a new `SpawnFlashes` class in `Runtime/UI` keeps a pool of `Image`s on its own full-screen layer.
- **Layer order:** the layer is created first under the canvas, so it draws above the 3D scene but below
  the HUD, the menus, the comic popups and the pause glass. A flash can never cover the score or the
  buttons.
- **Animation:**
  - Each flash starts at about 1.1× the bubble's on-screen diameter and grows to about 1.6× over 0.4 s.
  - Its alpha starts at about 0.25 and eases out to 0.
  - It is tinted toward white from the bubble's colour.
- **Size on screen:** project the bubble's centre and centre + radius with the camera, then convert to
  canvas units with `RectTransformUtility`, the same way `ComicPopups` does.
- **Freezing on pause:** flashes advance with the scaled `Time.deltaTime`, so they freeze while paused
  (`timeScale = 0`) and continue afterwards. `ComicPopups` uses unscaled time and doesn't freeze.
- **Alternative rejected: a transparent 3D quad or particle.** It needs a transparent or additive shader to
  ship in mobile builds; Standard's Fade mode depends on keyword variants that can be stripped. The UI
  shader is always included.
- **Alternative rejected: adding the flash to `Effects`.** `Effects` is built around opaque lit pieces.

### 5. Wiring

- `GameController` subscribes to `TapPopGame.TargetSpawned` and unsubscribes in `OnDestroy`. The handler
  plays the tick and starts a flash at the bubble's world position.
- `TargetSpawned` only fires from `Tick`, and `Tick` only runs while playing. The "no cues while paused"
  rule therefore needs no extra checks.

## Risks / Trade-offs

- **The first minutes may feel slow or empty.** → The checkpoints are config data, so retuning means
  editing numbers. A quick playtest of the first 60 seconds is part of the tasks.
- **At 3 per second the tick could become tiring.** → It is very quiet with almost no pitch change, and the
  sound settings can mute it. It could be dropped later without touching pacing.
- **`MaxTargets` (8) could limit the top pace.** At 3/s with a 2 s lifetime about 6 bubbles are alive at
  once, so the cap is only reached if the player stops tapping. → Unchanged on purpose.
- **Overdraw from overlapping flashes on low-end GPUs.** → At most about 2 flashes are alive at the top
  pace (0.4 s × 3/s), each small. → Negligible.
