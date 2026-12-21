## Why

Faces start on bubbles that have been on screen for a while, so they show up late and are easy to miss. The player
wants a face to appear right as its bubble pops in.

## What Changes

- When the wait between expressions is over, the face goes to the next regular bubble that pops in, starting as it
  appears (within its first 0.15 s), instead of to a bubble that has already been on screen.
- `ExpressionSettings.MinAge` (0.6 s) is replaced by `MaxAge` (0.15 s). The 10–18 s gap and one-at-a-time rule stay.

## Capabilities

### New Capabilities

### Modified Capabilities
- `bubble-expressions`: who makes a face (a bubble that is just popping in).

## Impact

`Core/Expressions/ExpressionSettings.cs`, `ExpressionDirector.cs`, `Tests/EditMode/ExpressionDirectorTests.cs`.
