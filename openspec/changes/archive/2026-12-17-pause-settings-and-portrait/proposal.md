# Proposal

## Why

Players often pause to turn the sound down or switch vibration off, but Settings could only be reached from the
main menu, which abandons the run. The game is also meant to be portrait-only; the build settings relied on the
default orientation alone and still allowed every auto-rotation, so the lock was implicit rather than enforced.

## What Changes

- The pause screen gets a settings (gear) icon in the top-right corner, as on the main menu. It opens the same
  Settings screen over the frosted glass; the run stays frozen underneath. BACK (button, Android back or Escape)
  returns to the pause screen, not to the main menu. Settings changes apply at once, and the volume preview is
  audible there.
- Portrait is locked explicitly: auto-rotation to upside-down and landscape is disabled in the player settings,
  the Android window is not resizable, iOS requires full screen (so iPad multitasking cannot force other
  orientations), and the game also locks portrait at runtime on startup.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `run-pause`: the pause screen also shows a settings icon, and Settings can be opened from it.
- `screen-navigation`: Settings returns to the screen it was opened from (main menu or pause screen).
- `play-area-layout`: portrait-only also covers upside-down and tablets.

## Impact

- `Runtime/UI/PauseScreen.cs`: gear icon, `SettingsClicked`, `SetControlsVisible`.
- `Runtime/UI/UiRoot.cs`: Settings moves to its own safe-area container above the pause glass.
- `Runtime/GameController.cs`: settings-over-pause flow, back handling, glass recapture, runtime portrait lock.
- `Editor/MobilePlayerSettings.cs`: explicit orientation, resizable-window and iOS full-screen settings
  (applied by the build scripts).
- No Core or test changes.
