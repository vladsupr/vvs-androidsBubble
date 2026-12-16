# Tasks

## 1. Game-event stream (Game.Core)

- [x] 1.1 Add the `GameEvent` struct and `GameEventKind` (RunStarted, TargetSpawned, TargetPopped, TargetExpired, GameOver) and raise `TapPopGame.Event` from `Restart`, `Spawn`, `TryTap`, expiry and `EndGame`, keeping the existing specific events. Verify: new EditMode tests show each action publishes exactly one matching event, in order (for example, the last life lost gives TargetExpired then GameOver).

## 2. Accolade subsystem (Game.Core)

- [x] 2.1 Add `AccoladeTier` and the default 16-tier ladder to `GameConfig.Accolades`, in the exact spec order (with "Awesome!" including the "!"). Verify: an EditMode test checks the count, the order and that "Legendary!" and "LEGENDARY!!!" are separate tiers.
- [x] 2.2 Add `IAccoladeRule` and `StreakAccoladeRule`. Exact-hit awarding gives each rank once per streak; reset happens on miss, run start and game over; thresholds are validated (strictly increasing, one per tier). Verify: EditMode tests cover every threshold from the spec, no award between thresholds or past 400, reset on miss and re-earning "Good!", unaffected by empty taps, and invalid thresholds throwing.
- [x] 2.3 Add `AccoladeSystem`. It fans every `GameEvent` out to all rules, announces only the highest award per event, stays silent between GameOver and the next RunStarted, and has a `CreateDefault(config)` registration point. Verify: EditMode tests with a fake second rule cover "both rules see all events", "highest wins", "nothing after game over" and "a new event kind reaches the rules".
- [x] 2.4 Document the conventions in AGENTS.md: new gameplay happenings go on `TapPopGame.Event`, and new accolade triggers are `IAccoladeRule` instances registered in `AccoladeSystem.CreateDefault`. Verify: AGENTS.md has the rule, and `openspec validate --specs` still passes.

## 3. Accolade sounds (assets)

- [x] 3.1 Download the official Kenney CC0 audio packs into a new, empty scratch folder outside the project, and confirm each pack's License.txt says CC0. Verify: the licence text is quoted in the task notes. If a pack isn't CC0 or can't be fetched, use the fallback from design.md and verify that licence instead.
- [x] 3.2 Pick 16 clips that escalate from light zaps and power-ups to impacts and booms to big explosions. Copy them to `Assets/_Game/Resources/Audio/Accolades/accolade-01.ogg` … `-16.ogg`, with `.meta` files. Verify: all 16 files exist, each is under about 3 s, and they total under about 1 MB.
- [x] 3.3 Add an editor `AssetPostprocessor` limited to that folder (mono, Vorbis, decompress on load). Verify: after a reimport, Unity's inspector shows those import settings for the clips.
- [x] 3.4 Write `THIRD_PARTY_NOTICES.md` (each file → pack, URL, licence) and mention it in README and AGENTS.md (third-party audio: CC0 preferred, always credited). Verify: all 16 files are listed.

## 4. Presentation (Game.Runtime)

- [x] 4.1 Add the accolade layer: a camera-space canvas with `planeDistance` between the play plane and the nearest clouds, no raycaster and no raycast targets. Verify: in Play mode a test phrase shows behind the bubbles and in front of the clouds, and a bubble overlapping it can still be popped.
- [x] 4.2 Add the procedural sprites the effects need (ring, ray fan, confetti shapes) to `ProceduralSprites`. Verify: it compiles, and the sprites look right on a test `Image`.
- [x] 4.3 Implement the pooled effect pieces: the text animations (FadeUp, PunchIn, SlideIn, SpinIn, ZoomSlam, Wobble, Shake, LetterWave), the text styles (colour, outline, gradient, rainbow), and the background effects (ShockwaveRing, LightRays, ConfettiBurst, SkyFlash, SparkleField). All run on scaled time. Verify: no per-frame allocations once warm (Profiler GC Alloc during a run).
- [x] 4.4 Define the 16 `AccoladeStyle` recipes with escalating intensity and duration (about 1.2 s → 2.5 s), with camera shake only from "GODLIKE!" up. Verify: a temporary debug key or menu item cycles all 16 in Play mode, and each looks clearly different and escalates.
- [x] 4.5 Add `AccoladePresenter`, where a new accolade replaces the current one; `Update(Time.deltaTime)` freezes while paused, and `Clear()` empties it. Also add `AccoladeAudio`, a dedicated AudioSource that loads clips by rank and warns once when one is missing. Verify: in Play mode, sound follows the volume and mute settings, and pausing freezes the effect and silences the sound.

## 5. Wiring and integration

- [x] 5.1 In `GameController`, create the `AccoladeSystem` from config, subscribe to `AccoladeEarned` to show and play it, update the presenter each frame, clear it in `ShowMainMenu`, and unsubscribe in `OnDestroy`. Verify: in Play mode, 5 pops in a row show "Good!" with its sound, and a miss followed by 5 more shows "Good!" again.
- [x] 5.2 Compile and run all EditMode tests (headless on a copy of the project if the Editor is open). Verify: every test passes and the log has no `error CS`, `warning CS` or `UAL0` lines from `Assets/_Game`.
- [x] 5.3 Playtest. Verify:
  - the first accolades arrive within the first minute
  - no accolade ever hides a bubble or blocks a tap
  - higher tiers feel bigger
  - pausing and muting behave as specified

## Workflow follow-up

- Archive the change with `/openspec-archive-change` after the playtest.
- Commit when the user asks.

## Implementation notes

- **3.1 licences:**
  - Sci-Fi Sounds 1.0 (`sci-fi_sounds.zip` from the OpenGameArt mirror): `License.txt` says "License: (Creative Commons Zero, CC0) http://creativecommons.org/publicdomain/zero/1.0/".
  - Digital SFX Set (`Digital_SFX_Set.zip`): licensed CC0 on its OpenGameArt page. Its readme says "You may use these sounds in personal and commercial projects. Credit (www.kenney.nl) would be nice but is not mandatory."
  - The kenney.nl download links sit behind a JavaScript donation dialog, so the official OpenGameArt mirrors were used.
- **3.2 deviations from design.md:**
  - Seven clips stay `.mp3` (the Digital pack ships only MP3 and no converter was available). Unity imports MP3 and recompresses it to Vorbis, and loading by name ignores the extension.
  - The clips were chosen by name, kind and measured length, without listening. Low-frequency explosions (inaudible on phone speakers) and the 5 s thruster loops were excluded. In total the 16 clips are 480 KB, each 0.47–1.98 s.
- **3.3:** verified in a headless import, where the clip `.meta` shows `forceToMono: 1`.
- **5.2:** headless compile and EditMode run: 43/43 passed, with no `error CS`, `warning CS`, `UAL0` or `UAC` lines from `Assets/_Game`. One UAC0009 warning from a `DEVELOPMENT_BUILD` `#if` was fixed by using `Debug.isDebugBuild` instead.
- **Play mode (4.1–4.5, 5.1, 5.3):** checked by the user in Play mode on 2026-12-17, cycling all 16 accolades with the A key ("everything is good").
