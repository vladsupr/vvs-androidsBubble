# Design

## Context

`VSTapGame.TryTap` walks targets newest first and hits the first one under the tap. All bubble views sit on the
gameplay plane z = 0, so overlapping spheres intersect.

## Decisions

1. **Rank = escape cost.** `Target.EscapePenalty` is `Life` for normal bubbles and the evil type's
   `EscapePenalty` otherwise (`None < Points < Life`, already ordered). `TryTap` keeps the newest-first walk but keeps
   the best-ranked candidate (phased bubbles still let taps through); an invincible winner still absorbs the tap.
2. **Draw in front without moving on screen.** A bubble of rank r is moved toward the camera by `r × 1.5` world
   units along the line from the camera to its plane position, and its scale is multiplied by the same factor
   `k = (distance − offset) / distance`. Its centre projects to the same pixel and its size looks the same, so hit
   testing on the plane stays correct. 1.5 units per rank is more than the largest regular bubble radius, so a higher
   rank is fully in front. Bosses are alone on screen with their own summons, so they need nothing special.
3. **Camera passed in.** `TargetViews` and `EvilBubbleViews` get the camera to compute the line of sight each frame
   (it shakes). No allocation.

## Risks / Trade-offs

- Effects (shatter, game-over explosion) use the view's position, now slightly toward the camera; the difference is a
  few percent and not visible.
