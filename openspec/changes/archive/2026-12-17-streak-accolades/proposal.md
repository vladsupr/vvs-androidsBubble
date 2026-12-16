# Proposal

## Why

Nothing rewards playing *well*: a pop always gives the same small feedback, whether it's the 2nd or the 200th
in a row. Casual mobile players play short sessions (benchmarks put the median hyper-casual session at about
5–7 minutes, and the top quarter at about 7–8), and most never return after the first day. They need frequent,
escalating praise early, with rare big moments to chase later. A ladder of 16 phrases, from "Good!" to
"LEGENDARY!!!", earned by popping bubbles without missing, adds that goal without changing the rules.

## What Changes

- **Accolade ladder:** 16 phrases in rising order of excitement:
  - "Good!", "Great!", "Excellent!", "Awesome!", "Super Combo!", "Fantastic!", "Incredible!"
  - "Unstoppable!", "Legendary!", "GODLIKE!", "Mind-Blowing!", "Mega Smash!", "Ultra Streak!"
  - "Out of This World!", "Beyond Epic!", "LEGENDARY!!!"
- **Streak trigger:** a phrase is earned when the *streak* (bubbles popped in a row without a miss) reaches its
  threshold. Thresholds widen up the ladder: 5 for "Good!", 400 for "LEGENDARY!!!". A miss resets the streak,
  and the ladder can be climbed again.
- **Extensible trigger subsystem:**
  - Every gameplay happening (spawn, pop, miss, run start, game over) goes through one game-event stream.
  - Accolade *rules* watch that stream and award tiers. The streak is the first rule.
  - New gameplay events automatically reach every rule, and new kinds of trigger (for example fast combos)
    are added as new rules without touching the rest.
- **Presentation:** each tier has its own on-screen effect, and effects escalate up the ladder. Phrases and
  effects are drawn *behind* the bubbles, so they never hide or block one.
- **Sound:** each tier plays a matching blast or impact sound effect, bigger further up the ladder. The sounds
  come from public CC0 (public-domain) game-audio packs, credited in a third-party notice. There is no spoken
  voice for now.
- **First audio files:** this adds the project's first audio asset files; until now every sound was
  generated in code. AGENTS.md is updated with the rules for third-party assets and for the event stream.

## Capabilities

### New Capabilities

- `streak-accolades`: which accolade phrases exist, in which order, when they are earned (streak thresholds),
  and how earning works through pluggable rules fed by game events.
- `accolade-presentation`: how an earned accolade is shown and heard: the per-tier screen effect, never
  covering bubbles, the matching sound, and behaviour while paused or muted.

### Modified Capabilities

(none: `hit-and-miss-feedback` and `run-pause` already cover per-pop feedback and freezing all effects and
sounds while paused, and they don't change)

## Impact

- **Game.Core:**
  - new game-event stream on `TapPopGame`
  - new accolade subsystem: tier catalogue, rule interface, streak rule, award resolution
  - default ladder data in `GameConfig`
  - EditMode tests for all of the above
- **Game.Runtime:**
  - new accolade presenter: a canvas layer behind the bubbles, 16 effect recipes built from reusable effect
    pieces, and sound playback
  - `GameController` wiring
- **Assets:** 16 short CC0 sound clips under `Assets/_Game/Resources/Audio/Accolades/`, plus
  `THIRD_PARTY_NOTICES.md` at the repo root.
- **Docs:** AGENTS.md conventions for gameplay events, accolade rules and third-party audio.
- No platform-specific code and no new packages.
