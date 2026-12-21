# Tasks

## 1. Remove pop words

- [x] 1.1 In `GameController.OnTargetPopped`, stop spawning the comic word popup and remove `_popWords` and `PopWordScale`; verify that Unity compiles with no `error CS` or new warnings and the EditMode tests still pass
- [x] 1.2 Update the comments that mention pop words in `EvilPresenter` and `ComicPopups`; verify with a search that no code mentions pop words any more
- [ ] 1.3 In Play mode, pop normal bubbles; verify that no word appears, while the shatter, sound and vibration remain and evil pops still show their points
