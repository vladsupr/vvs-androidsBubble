# AGENTS.md

Guidance for AI coding agents (Claude Code, Codex, Cursor, …) working in this repository.
Human-facing docs live in [README.md](README.md).

## Project

**VS Tap**: a small casual mobile game in **Unity 6000.7.0f1** (Built-in Render Pipeline) for **Android and iOS**.
The overriding goal is *maximum shared code*: both platforms run the same C#. Platform-specific code is
the exception and must stay tiny and isolated.

## Layout and dependency rules

```
Assets/_Game/
  Core/      Game.Core.asmdef      Pure C#, noEngineReferences = true. Game rules, high scores, settings.
  Runtime/   Game.Runtime.asmdef   Unity adapter: GameController, rendering, UI, audio, input.
    Platform/                      The ONLY place for #if UNITY_ANDROID / UNITY_IOS code.
    Rendering/ UI/ Audio/          3D views and effects, code-built uGUI screens, procedural SFX.
  Editor/    Game.Editor.asmdef    Scene bootstrap, PlayerSettings, build entry points.
  Tests/EditMode/                  NUnit tests for Game.Core.
Assets/Plugins/iOS/                Native Objective-C++ called through [DllImport("__Internal")].
```

- `Game.Core` must never reference `UnityEngine`. Put game logic there so it stays testable and portable;
  reach Unity features through interfaces such as `IKeyValueStore` and `IRandom`.
- `Game.Runtime` may depend on Core, never the reverse.
- New platform features: an interface in `Runtime/Platform/` plus one implementation per platform plus a
  null implementation (see `IHaptics`, `HapticsFactory`).

## Building and testing

- No .NET SDK is installed: code compiles **only inside Unity**. After editing, Unity must be focused to
  recompile; look for `error CS` / `warning` lines in `Logs/Editor.log`.
- `./build.ps1 test` runs the EditMode tests headless. Other targets: `android-apk`, `android-aab`, `ios`
  (the iOS target exports an Xcode project to finish on a Mac). Add `-Development` for debug builds.
  Batch mode fails while the project is open in the Editor; close it first, or use the Test Runner window.
- Add or extend tests in `Assets/_Game/Tests/EditMode/` whenever Core logic changes.

## Conventions

- **Unity `.meta` files:** every file and folder under `Assets/` needs one. Unity creates it on import. If you
  add a file without Unity running, add a `.meta` with a fresh 32-hex-digit GUID, in the same format as the
  existing ones. Never change an existing GUID, and delete or move a file together with its `.meta`.
- **No mutable static state.** The Unity 6.7 analyzer flags static fields and events (UAL0010/UAL0013).
  `const`, `static readonly` immutable values and static methods are fine.
- **UI is built in code** (`UiFactory`, `UiScreen` subclasses, `UiRoot`). No prefabs, no image files: icons
  come from `ProceduralSprites`. Reference resolution is 1080x1920 portrait, and layouts use anchor
  fractions inside the safe area.
- **Audio:** sounds are generated in code (`ProceduralSfx`) unless a real clip is clearly better. Third-party
  audio must be CC0 (or a licence at least as permissive). Check the licence file itself, not just a listing, and
  record every file in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Clips live under
  `Assets/_Game/Resources/Audio/` and are loaded by name.
- **Input:** Input System package only (`activeInputHandler: 1`). Never use `UnityEngine.Input`.
  The Android back button arrives as Escape.
- **Rendering:** perspective camera over the gameplay plane z = 0. Use `CameraRig.TryScreenToPlane` for
  hit testing, and set per-object colours with `MaterialPropertyBlock` rather than new materials.
- **Mobile performance:** no per-frame allocations in `Update`, so pool objects (see `Effects`, `TargetViews`).
  No shadows, no post-processing stack.
- **Gameplay events:** every gameplay happening must be published on `VSTapGame.Event` (`GameEvent` /
  `GameEventKind`), even if a specific C# event also exists. When you add a new kind of happening, add a
  `GameEventKind` value and publish it. General listeners such as accolade rules then see it without extra wiring.
- **Accolades (praise phrases):** new triggers are `IAccoladeRule` implementations registered in
  `AccoladeSystem.CreateDefault`. The ladder (phrases and streak thresholds) is data in `GameConfig`. Specs:
  `openspec/specs/streak-accolades` and `accolade-presentation`.
- **Evil bubbles:** a new type is data. Add an `EvilBubbleDefinition` in `EvilBubbleDefaults.Create`, built from
  behavior ids. A new behavior is a class in `Core/Evil/EvilBehaviors.cs` that implements one or more hook
  interfaces (`IMovementBehavior`, `IOnHitBehavior`, `IOnPopBehavior`, `IOnEscapeBehavior`, `ITimedBehavior`,
  `IOnPlayerMissBehavior`), registered by id in `EvilBubbleRegistry.CreateDefault`. Behaviors act only through
  `IEvilContext`, and the presentation reacts to the events they cause (`Runtime/Evil/EvilPresenter`). Keep
  every number in the definition or in `EvilSettings`. A new escape behavior that costs the player something also
  implements `IEscapePenaltySource`. The type's `EscapePenalty` (life, points or none) then picks its look: a heart
  flies to the lives row, the bubble wears a coin badge, or it vanishes with a "poof". A boss names its weather by
  `WeatherKey` (see `Core/Weather/WeatherKeys`); without one it brings heavy storm clouds. Specs:
  `openspec/specs/evil-bubbles` and `evil-bubble-presentation`.
- **Sky and weather:** `Core/Weather/WeatherDirector` decides the weather from the game events (the calm cycle and each
  boss's weather), with every timing in `WeatherSettings`. `Runtime/Weather` only draws it: each weather's look is a
  `WeatherPreset` looked up by key, and unknown keys fall back to the storm. A new weather is a key plus a preset.
  Spec: `openspec/specs/sky-and-weather`.
- **Drops** (items that fall from the top and are caught by tapping, such as the health drop): a new kind is data, a
  `DropDefinition` in `DropDefaults.Create` (size, fall speed, warning time, visual and audio keys) that names an
  appearance rule (`IDropRule`) and an effect (`IDropEffect`) by id. New rules and effects are classes in
  `Core/Drops/DropParts.cs`, registered by id in `DropRegistry.CreateDefault`, acting only through `IDropContext`.
  Drops use their own random stream, so they never change the bubble sequence. The look is picked by `VisualKey` in
  `Runtime/Drops/DropViews`, and `DropPresenter` reacts to the drop events. Specs: `openspec/specs/drops` and
  `drop-presentation`.
- **Bubble expressions:** now and then a regular bubble makes a face (blink, smile, grin, yawn...).
  `Core/Expressions/ExpressionDirector` decides when and which (one at a time, 10–18 s from one start to the next, all in
  `ExpressionSettings`). Each look is an `IBubbleExpression` in `Runtime/Expressions`, registered by key in
  `BubbleExpressions.CreateDefault`; it writes a `FacePose` that `TargetViews` applies. A new expression is a key in
  `ExpressionKeys`, an `ExpressionEntry` and one look class. Spec: `openspec/specs/bubble-expressions`.
- **Ads and purchases:** the daily free runs and the remove-ads flag are `Core/Monetization/AdGate` (numbers in
  `AdGateSettings`, player-facing text in `MonetizationText`). The SDKs stay behind `IAds` (`AdMobAds` on devices,
  `SimulatedAds` in the Editor, `NullAds`) and `IPurchases` (`UnityIapPurchases`, `NullPurchases`) in `Runtime/Platform`.
  Only `AdMobAds` and `UnityIapPurchases` reference the SDK namespaces (`GoogleMobileAds`, `UnityEngine.Purchasing`).
  Ads fail open: when no ad can be shown, the run starts anyway. A purchase is never revoked by a later store check.
  `AdGate` saves each change at once (an exception to the batching below), so a killed app can't lose the day's count
  or the purchase. AdMob IDs live only in `Runtime/Platform/AdMobIds`
  (Google's test IDs until release; the Editor and development builds always use the test ad unit), and
  `Editor/AdMobSettings` copies them into the plugin's settings asset. The product id is `remove_ads` (non-consumable).
  Specs: `openspec/specs/ad-gate`, `remove-ads-purchase` and `ad-consent`.
- **Persistence:** go through `IKeyValueStore`. Writes are batched and flushed on pause/quit.
- **iOS rules:** never call `Application.Quit()` on iOS (App Store guideline). Quitting is Android-only.
- App identity and player settings are set in code in `Editor/MobilePlayerSettings.cs`, which is the single
  source of truth. Don't edit them by hand in `ProjectSettings.asset`.
- **App icon:** the one exception to "no image files". Edit `Store/icon/render.mjs` and run it with Node (needs Chrome)
  instead of editing the PNGs; `Editor/AppIcons.cs` assigns them.
- **Release signing:** `Editor/AndroidSigning.cs` reads `android-signing.properties` (ignored by git, holds passwords).
  Never commit or print its contents. Google Play steps are in [ReleasePlan.md](Ideas/Release%200.1/ReleasePlan.md).

## Ideas

`Ideas/` holds idea and planning documents, not code and not OpenSpec changes: brainstorms, strategies, ranked
proposals and the release plan. Each release has its own subfolder, `Ideas/Release <version>/`. The release being
planned now is 0.1 (the app version in `Editor/MobilePlayerSettings.cs` is `0.1.0`), so new ideas go into
`Ideas/Release 0.1/`, next to its [ReleasePlan.md](Ideas/Release%200.1/ReleasePlan.md) (the Google Play steps). Start a
folder for another release only when the user says so. Link sibling documents with relative links. `Ideas/` is outside
`Assets/`, so its files need no `.meta`. Building an idea follows the OpenSpec workflow below.

## Spec-driven changes (OpenSpec)

Specs live in `openspec/specs/` and proposed changes in `openspec/changes/`. For any non-trivial feature or
behaviour change, use the OpenSpec workflow: propose (`/openspec-propose`), apply
(`/openspec-apply-change`), then archive (`/openspec-archive-change`). Skills are in `.claude/skills/` and
`.agents/skills/`. Small fixes don't need a change proposal.

**Propose and apply in one go by default.** When asked for a feature or behaviour change, create the proposal and
then go straight on to apply it in the same turn, without waiting for approval. This standing instruction is the
user's authorization to apply, even though the propose skill otherwise stops after planning. Stop after proposing
and ask only when a decision is genuinely the user's: an ambiguity that changes scope or visible behaviour, a choice
between real alternatives, or anything outward-facing or hard to undo. After applying, report which tasks still need
the user (Play-mode or device checks); tick only what was verified.

**Archive before you commit and push.** An unarchived change must never reach the remote. When asked to commit and
push work that includes an OpenSpec change, first archive it with `/openspec-archive-change`: sync its delta specs
into `openspec/specs/` and move it to `openspec/changes/archive/`. Then commit and push the code, the archived change
and the updated main specs together. Tasks the user hasn't verified yet stay unticked in the archived `tasks.md`;
list them in your reply.

## Git

- Work directly on `main`: commit and push there. Create a branch or a pull request only when the user asks for one.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, build output, or signing files (keystores,
  provisioning profiles); `.gitignore` covers them.
- Commit `.meta` files together with their assets.
