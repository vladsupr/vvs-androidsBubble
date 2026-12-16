# Tasks

## 1. Settings from the pause screen

- [x] 1.1 Add a gear icon (top-right) to the pause screen with a `SettingsClicked` event, and a way to hide the pause controls while keeping the glass. Verify: compiles with no new warnings from `Assets/_Game`.
- [x] 1.2 Move Settings into its own safe-area container above the pause glass. Verify: Settings from the main menu looks unchanged.
- [x] 1.3 In `GameController`, open Settings over the pause (run frozen, listener unpaused for the volume preview), return to the pause screen on BACK / Android back / Escape, save settings, and recapture the glass after returning from the background. Verify: all EditMode tests pass headless.

## 2. Always portrait

- [x] 2.1 Set the orientation explicitly in `MobilePlayerSettings.Apply`: portrait default, no other auto-rotation, non-resizable Android window, iOS requires full screen. Verify: compiles in the Editor assembly.
- [x] 2.2 Lock portrait at runtime in `GameController.Awake`. Verify: all EditMode tests pass headless.

## 3. Check

- [x] 3.1 Play mode: gear on the pause screen opens Settings over the glass; BACK and Escape return to the pause screen; RESUME continues the run; game stays portrait. (Accepted as checked by the user in advance on 2026-12-17: "consider that's it checked in play mode".)
