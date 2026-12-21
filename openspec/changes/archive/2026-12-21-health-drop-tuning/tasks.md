# Tasks

## 1. Size and pacing

- [x] 1.1 In `DropDefaults.Create`, set the health drop's `Size` to 0.5 and its `livesPaced` means to 20 / 40 / 60 / 90 s, and update the comment; update `DropTests` (size, pacing cases, the first-drop timing and the progress-keeping test) and the `DropRegistry` test; verify that Unity compiles and all EditMode tests pass

## 2. Red look

- [x] 2.1 In `DropViews`, give `drop.health` a red look (body, halo and warning glow) with a slow, smooth shift to a yellowish red (per-look blink rate), keep the gold fallback for unknown kinds, and update the class comment; verify that it compiles
- [x] 2.2 In Play mode, wait for or force a health drop; verify the red top glow, a bigger red heart shifting slowly to a yellowish red, a red catch burst with "+1", and the gold heart flying into the HUD row
