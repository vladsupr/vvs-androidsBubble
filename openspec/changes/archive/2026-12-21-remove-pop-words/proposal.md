# Proposal

## Why

Every popped normal bubble shows a random comic word ("POP!", "BONK!"…). In a busy run these words clutter the
screen and compete with the streak accolades and the escape feedback. The shatter, sound and vibration already make
a pop feel good without text.

## What Changes

- Popping a normal bubble no longer shows a comic word. The shatter, pop sound, small shake and light vibration stay.
- Evil bubble pops keep their points ("+30") and special words ("LEGENDARY!", "GODLIKE!"). "MISS!" stays.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `hit-and-miss-feedback`: the "Pop feedback" requirement drops the comic word.
- `evil-bubble-presentation`: the "Dramatic popups" requirement no longer compares evil points with pop words.

## Impact

- `Runtime/GameController.cs`: drop the pop word list, its scale constant and the popup on normal pops.
- Comments that mention pop words (`EvilPresenter`, `ComicPopups`).
