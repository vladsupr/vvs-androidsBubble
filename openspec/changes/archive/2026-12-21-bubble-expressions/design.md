# Design

## Context

Regular bubbles (`TargetViews`) are a lit sphere with two white eye spheres and two pupils that look at the last tap.
There is no mouth. Evil bubbles draw faces with a small vector painter inside `EvilArt`. The weather already follows
the pattern used here: Core decides, Runtime draws by key.

## Goals / Non-Goals

**Goals:** rare, readable, cute expressions; one place to add more.
**Non-Goals:** sounds, gameplay effects, expressions on evil bubbles, per-bubble moods.

## Decisions

1. **Core `ExpressionDirector`** (no UnityEngine, own `IRandom`): `Update(dt, targets)` counts down a gap that starts
   when an expression *starts* (10–18 s), so starts are never closer than 10 s. When the gap is over and no expression
   is running, it picks a uniformly random eligible target (regular, age ≥ 0.6 s, progress ≤ 0.55) and an entry by
   weight. It ends the expression after its duration or when the target is gone. `TryGet(targetId, out key, out t)`
   gives the presentation the key and progress 0–1. `dt ≤ 0` (pause) changes nothing. No allocation.
2. **Data in `ExpressionSettings`** (`GameConfig.Expressions`): gap min/max, eligibility, and `Entries` (key, weight,
   seconds), validated at construction. Keys in `ExpressionKeys`.
3. **Runtime `IBubbleExpression`**: `Key` and `Pose(ref FacePose pose, float t, float seed)`. `FacePose` holds eye
   openness per eye, eye widening, pupil offset and scale, a mouth sprite with its scale and offset, and body stretch.
   `BubbleExpressions.CreateDefault(art)` registers the eight defaults by key; an unknown key poses nothing.
   Expressions use a shared envelope (ease in over the first 20 %, out over the last 20 %).
4. **Drawing in `TargetViews`**: each pooled view gets a mouth `SpriteRenderer` just in front of the sphere (hidden
   when the pose has no mouth). The pose scales the eye whites and pupils vertically (blinks), offsets pupils, and
   multiplies the body scale. Neutral pose = today's look.
5. **Mouth art** (`ExpressionArt`): smile, grin with teeth, open mouth (yawn and surprise), tongue out, drawn once with
   the painter, now `Rendering/VectorPainter` (moved out of `EvilArt` unchanged).

## Risks / Trade-offs

- With few bubbles on screen expressions are easy to miss; that is fine, they are a bonus. The gap is in settings.
