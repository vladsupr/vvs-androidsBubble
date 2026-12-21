# Proposal

## Why

Players can't tell which bubbles they must pop. Normal bubbles and the bosses cost a life when they get away, the Imp
steals points, and the Wraith, Hydra and Mini-Hydra cost nothing. Today only the one-time intro hint says so, and
every evil escape looks the same: the bubble zooms off with a laugh. Players learn the rules by watching what happens
after an escape, so each consequence should look clearly different.

## What Changes

- **A lost life is shown where it happened.** When a bubble's escape or expiry costs a life, a red heart flies from
  that spot into the HUD's row of hearts, and the matching heart breaks when the flying heart arrives. The screen edges
  flash red. This replaces the full-screen red flash used for evil bubbles today.
- **Point thieves wear a coin badge.** A bubble whose escape only costs points (today: the Imp) shows a small coin icon
  on its body while it is alive. The badge is an icon only, with no number. The existing red "-50" popup on escape
  stays.
- **Harmless escapes "poof".** A bubble whose escape costs nothing (today: Wraith, Hydra, Mini-Hydra) does not zoom off
  laughing. It vanishes in place with a soft, pale puff and a quiet "pff" sound, with no shake and no vibration.
- Which of the three cases applies comes from the bubble type's escape behaviors, so new types are classified without
  extra wiring.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `hit-and-miss-feedback`: a lost life sends a heart flying from the spot where it was lost into the lives row, the
  screen edges flash red, and the heart in the row breaks when the flying heart arrives.
- `evil-bubble-presentation`: a coin badge on bubbles that steal points when they escape; a soft "poof" for escapes
  that cost nothing; the escape look depends on the penalty.

## Impact

- `Game.Core`: an escape-penalty classification for evil types (Life, Points or None), derived from their on-escape
  behaviors, with EditMode tests. No change to game rules or to the random sequence.
- `Game.Runtime`: `HudScreen` / `LivesHearts` (a lost-heart flight and a delayed break), a new red screen-edge flash,
  `EvilBubbleViews` (coin badge), `Effects` (poof), `EvilPresenter` and `GameController` (choosing the escape feedback),
  `ProceduralSprites` (coin icon), `ProceduralSfx` / `EvilAudio` (the poof sound).
- No new assets, no platform-specific code.
