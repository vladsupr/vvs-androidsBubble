# Proposal

## Why

Regular bubbles have googly eyes that follow the finger, but otherwise the same face all the time. Small, rare facial
expressions (a blink, a smile, a grin, a yawn) make them feel alive without distracting from the game.

## What Changes

- Now and then one regular bubble on screen makes a short expression. The default set: **blink**, **wink**,
  **smile**, **grin** (bared teeth), **yawn**, **surprised** (round mouth, wide eyes), **tongue out** and
  **look around** (eyes roll side to side).
- **Rare:** at most one expression starts every 10–18 s across the whole screen (never more than once per 10 s). Only
  one bubble makes a face at a time, and only a fully appeared bubble that isn't about to escape.
- **A separate subsystem built to grow:** Core decides when and who (`ExpressionDirector`, timings, keys and weights
  in `ExpressionSettings`); Runtime draws each expression by key (`IBubbleExpression` writing a face pose: eyes open
  or closed, pupils, mouth sprite, body stretch). A new expression is a settings entry plus one small class.
- Evil bubbles are left out (they have their own faces). Expressions freeze with the pause and have no sound and no
  effect on the game.

## Capabilities

### New Capabilities

- `bubble-expressions`: when and how regular bubbles make faces.

### Modified Capabilities

None.

## Impact

- New `Core/Expressions` (`ExpressionKeys`, `ExpressionSettings`, `ExpressionDirector`) and `GameConfig.Expressions`.
- New `Runtime/Expressions` (`FacePose`, `IBubbleExpression`, the expressions, `BubbleExpressions` registry,
  `ExpressionArt` mouth sprites).
- `Runtime/Rendering/TargetViews`: a mouth sprite per bubble and the pose applied to eyes, pupils and body.
- `Runtime/Rendering/VectorPainter`: the evil faces' painter moved out of `EvilArt` to be shared.
- `GameController`: creates and updates the director. `AGENTS.md`: how to add an expression.
- New EditMode tests for the director.
