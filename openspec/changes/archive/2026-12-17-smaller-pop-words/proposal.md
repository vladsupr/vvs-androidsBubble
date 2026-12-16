# Proposal

## Why

Streak accolades ("Good!" … "LEGENDARY!!!") are now the game's main motivational text. The comic word shown on
every pop is as big as a headline, so it competes with them and clutters the play area at higher spawn rates. It
should become a small flourish.

## What Changes

- Pop words ("POP!", "BONK!", …) are shown about 40% smaller, rise less, and have a thinner outline.
- "MISS!" keeps its current size, because it signals a lost life and must stay noticeable.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `hit-and-miss-feedback`: the pop-feedback requirement now asks for a *small* comic word, smaller than "MISS!".

## Impact

- `Game.Runtime/UI/ComicPopups.cs`: per-popup size scale.
- `GameController.OnTargetPopped`: passes the small scale.
- No Core, test, asset or platform changes.
