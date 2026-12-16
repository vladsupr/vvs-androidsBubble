# Design

## Context

- **Game events today:** `TapPopGame` (Game.Core) raises separate events: `TargetSpawned`, `TargetPopped`,
  `TargetExpired` and `GameOver`. `Restart()` starts a run. `GameController` subscribes to each event
  individually.
- **Rendering layers today:**
  - The sky is a camera-space canvas at the far plane.
  - Clouds are opaque 3D objects at z = 6…22.
  - Bubbles are opaque spheres on the plane z = 0. The camera is at z ≈ −22 with a 40° field of view.
  - All UI (HUD, popups, spawn flashes, pause glass) is on a screen-space overlay canvas that draws over the 3D scene.
- **Audio:** sounds play through `ProceduralSfx` AudioSources. Master volume and mute come from
  `AudioListener.volume`, and pause uses `AudioListener.pause`. There are no audio files yet.
- **Pause:** pausing sets `timeScale = 0`. Effects that use scaled time freeze automatically.
- **Session benchmarks:** see proposal.md, Why. They drive the thresholds below.

## Goals / Non-Goals

**Goals:**
- A trigger system that new gameplay can feed without editing existing rules.
- Ladder thresholds that reward most first runs early and keep the top tiers rare.
- 16 visibly distinct effects, built from a small set of reusable pieces instead of 16 separate classes.

**Non-Goals:**
- Spoken voice or text-to-speech. The audio clips can be swapped later.
- Haptics for accolades. Pops already vibrate.
- Saving accolade history or best streak between sessions, or showing them on the HUD or high-score screens.
- Extra trigger rules beyond the streak. The system only has to support adding them.

## Decisions

### 1. One game-event stream in Game.Core

- **Event shape:** `GameEvent`, a readonly struct with `Kind` (RunStarted, TargetSpawned, TargetPopped,
  TargetExpired, GameOver), `Time` (play time) and `Target` (or null).
- **Stream:** `TapPopGame` raises `Event(GameEvent)` alongside its existing specific events. Those stay for
  current callers.
- **Coverage:** every place in TapPopGame that changes game state publishes on this stream, so any future
  event kind reaches all rules automatically.
- **Alternative rejected:** rules subscribing to individual C# events. Every new event would then need wiring in
  every rule, which is exactly what the user wants to avoid.

### 2. Accolade subsystem (Game.Core, no UnityEngine)

- **Catalogue:** `AccoladeTier { int Rank; string Phrase; }`, an ordered list in `GameConfig.Accolades`. Rank is
  0 to 15.
- **Rule interface:** `IAccoladeRule` with `void Reset()` and `bool Observe(in GameEvent e, out int rank)`. A
  rule keeps its own state, decides what an event means for it, and may award one rank per event.
- **Streak rule:** `StreakAccoladeRule(int[] thresholds)`. Thresholds map one-to-one to tiers and must strictly
  increase.
  - It counts pops and resets on TargetExpired, RunStarted and GameOver.
  - It awards rank *i* when the count reaches `thresholds[i]`. Only an exact hit awards, so each rank is earned
    once per streak.
- **Coordinator:** `AccoladeSystem(IReadOnlyList<AccoladeTier>, IEnumerable<IAccoladeRule>)`.
  - It subscribes to `TapPopGame.Event` and forwards every event to every rule.
  - It collects the awards and raises `AccoladeEarned(AccoladeTier)` once, for the highest rank.
  - It ignores everything after GameOver until the next RunStarted.
- **Registration:** rules are listed in one place, a factory in `GameConfig` or `AccoladeSystem.CreateDefault`,
  so adding a trigger is one line.
- **Documentation:** AGENTS.md states this so future agents follow it: "publish new gameplay happenings on
  `TapPopGame.Event`; add new accolade triggers as `IAccoladeRule`".

### 3. Thresholds tuned to real session lengths

**Expected time for a flawless streak from the start of a run.** With the pace ramp, the number of spawns by
time *t* (in the first 5 minutes) is 0.5t + 0.0025t².

| Tier | Streak | ≈ flawless time | Who reaches it |
|---|---|---|---|
| Good! | 5 | 10 s | almost everyone, first run |
| Great! / Excellent! / Awesome! | 10 / 15 / 20 | 20–40 s | most first runs |
| Super Combo! / Fantastic! / Incredible! | 30 / 40 / 50 | 50–75 s | decent runs |
| Unstoppable! / Legendary! / GODLIKE! | 65 / 80 / 100 | 1.5–2.2 min | good players, typical session length |
| Mind-Blowing! / Mega Smash! / Ultra Streak! | 130 / 165 / 200 | 2.6–3.3 min flawless at a rising pace | strong players |
| Out of This World! / Beyond Epic! / LEGENDARY!!! | 250 / 320 / 400 | 3.8–5 min flawless at up to 2+/s | rare: the top of the ~5–7 min sessions |

- **Spacing:** gaps widen up the ladder (5 → 10 → 15 → 20 → 30 … → 80). Early praise comes about every 10 s,
  then becomes a long-term goal, matching the "frequent early rewards, rare late peaks" pattern for short
  sessions.
- **Tuning:** all numbers are config data, so retuning means editing numbers.

### 4. Presentation layer behind the bubbles

- **Layer:** a second camera-space canvas, `Accolade Layer`.
  - Its `planeDistance` is about 25, just behind the play plane at about 22 and in front of the nearest clouds
    at about 28.
  - UI renders after opaque geometry with a depth test, so every bubble occludes the phrase. "Never covers a
    bubble" is therefore guaranteed by depth, whatever the layout.
  - It has no GraphicRaycaster and every Graphic has `raycastTarget = false`, so taps go straight through.
- **Alternative rejected: placing the text in an empty area of the overlay.** Bubbles keep spawning during the
  effect, so a spot that is free now may not be free in 0.3 s.
- **Alternative rejected: drawing it on the sky canvas.** Clouds would cover it.
- **Placement:** the phrase is centred in the play area, slightly above the middle. Effects such as rings, rays
  and confetti spread from there across the layer.

### 5. Effects as data-driven recipes

- **Pieces:** a small set of reusable pieces in `Runtime/Accolades/`, each pooled and driven by scaled time:
  - text animations: FadeUp, PunchIn, SlideIn, SpinIn, ZoomSlam, Wobble, Shake, LetterWave
  - text styles: solid colour, outline, gradient, rainbow cycle
  - background effects: ShockwaveRing (count, colour), LightRays (rotating), ConfettiBurst (count), SkyFlash
    (tint, strength), SparkleField
  - camera shake, through the existing `CameraRig.Shake`
- **Recipes:** each tier's look is an `AccoladeStyle` record that picks pieces and intensities. There are 16
  recipes in one table, so variety comes from combining pieces rather than from 16 classes.
- **Escalation:** effects grow along the ladder in size, colour and duration (1.2 s at the bottom to 2.5 s at
  the top). The top tiers stack the most pieces.
- **Sprites:** all generated in code with `ProceduralSprites` (rings, rays, confetti shapes), so no image files
  are added.

### 6. Sounds: CC0 clips from Kenney packs

- **Source:** the official Kenney audio packs on kenney.nl, for example "Sci-Fi Sounds", "Impact Sounds" and
  "Digital Audio". They are CC0 and each zip contains a License.txt.
- **Choosing the clips:** during implementation, download them to a scratch folder, confirm the licence file,
  listen to the candidates and pick 16 clips. The choice escalates from light zaps and power-ups for the low
  tiers, through impacts and booms, to big explosions for the top tiers.
- **Fallback:** if a pack can't be fetched or its licence isn't CC0, use other CC0 game-audio sources such as
  CC0-tagged OpenGameArt packs, after checking each licence on its page. Attribution-only licences (CC-BY) are
  allowed only with a credit line in the notice. Anything more restrictive is rejected.
- **Storage:**
  - Save the clips as `Assets/_Game/Resources/Audio/Accolades/accolade-01.ogg` … `-16.ogg` and load them by
    rank. Loading from Resources keeps the code-only bootstrap and guarantees the clips ship in builds.
  - An editor import rule (an `AssetPostprocessor` limited to that folder) makes them mono, Vorbis-compressed
    and decompressed on load, to keep build size and memory small.
- **Credits:** `THIRD_PARTY_NOTICES.md` lists each file with its source pack, URL and licence.
- **Playback:** a dedicated AudioSource in a small `AccoladeAudio` class, so volume, mute and pause work like
  every other game sound. A missing clip logs a warning once and the effect still plays.

### 7. Wiring

- `GameController` creates the `AccoladeSystem` and subscribes to `AccoladeEarned`. On each award it calls the
  presenter (effect plus sound).
- The presenter is updated with `Time.deltaTime`, so it freezes while paused, and cleared in `ShowMainMenu`,
  matching `SpawnFlashes`.

## Risks / Trade-offs

- **Bubbles can hide parts of the phrase.** → This is the trade-off for never covering bubbles. Mitigations:
  large text, a strong outline, and placement near the middle. The phrase stays readable in the gaps.
- **Downloaded audio is third-party content in the repo.** → Use CC0 only, verify the licence file, and
  record each clip in `THIRD_PARTY_NOTICES.md`. Downloads go to a separate scratch folder and only the chosen
  `.ogg` files are copied in.
- **APK size grows.** → 16 short mono Vorbis clips are well under 1 MB in total.
- **Thresholds may feel off in real play.** → They are config data. A playtest is part of the tasks.
- **Camera-space canvas sorting on some GPUs.** → It uses the same technique as the existing sky canvas,
  already in use. The playtest checks bubbles in front of the text.
