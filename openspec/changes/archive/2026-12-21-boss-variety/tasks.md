# Tasks

## 1. Core

- [x] 1.1 Add `EvilBubbleSpawner.VaryBoss` (unmet unlocked boss first, newest first; otherwise no repeat, re-picked by weight among bosses that can appear); verify that it compiles
- [x] 1.2 Track the bosses met this run and the last boss in `VSTapGame` (queued and forced bosses, cleared in `Restart`) and apply `VaryBoss` to boss picks; verify that it compiles
- [x] 1.3 Add EditMode tests for: new boss met first, two unmet bosses in newest-first order, no repeat, a single unlocked boss repeating, forced bosses counting as met, and a new run forgetting; verify that all EditMode tests pass
- [x] 1.4 Re-run the 300-run simulation to level 29; verify that every run meets the Watcher Eye and Lucifer and that no boss comes twice in a row once a second boss is unlocked (level 15)

## 2. Play check

- [x] 2.1 Play past level 20 on a phone; verify that the Watcher Eye comes as the first boss after level 15 and Lucifer as the first after level 20, and that bosses don't repeat back to back
