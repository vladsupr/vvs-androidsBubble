# Tasks

## 1. Smaller pop words

- [x] 1.1 Add a size scale to `ComicPopups.Spawn` (default 1 keeps "MISS!" unchanged). The scale shrinks the font, the rise distance and the outline. Verify: the project compiles with no new warnings from `Assets/_Game`.
- [x] 1.2 Make `GameController.OnTargetPopped` spawn pop words at 0.6 scale. Verify: the call passes 0.6 and the "MISS!" call doesn't, and all EditMode tests still pass in a headless run.
