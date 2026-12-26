# VS Tap: Unity cross-platform mobile starter (Android + iOS)

A minimal Unity project in which almost all code is shared between Android and iOS. The sample game
is "VS Tap": circles appear and shrink, and you tap them before they vanish. A circle you miss costs
a life. Popped circles raise your level, and each level makes circles appear a little faster. The
project ships with no art assets. Everything is generated in code.

## Requirements

- **Unity 6 LTS** (6000.x), installed with Unity Hub, with these modules:
  - Android Build Support (includes the OpenJDK and Android SDK/NDK)
  - iOS Build Support (it exports an Xcode project, even on Windows)
- **A Mac with Xcode** for the final iOS step: signing the app and running it on a device or the App Store.
- VS Code with the *Unity* extension (`visualstudiotoolsforunity.vstuc`) is optional.

## First open

1. In Unity Hub, click **Add → Add project from disk** and pick this folder. Open the project with your Unity 6 editor.
2. If Unity asks to enable the new Input System backends, click **Yes**. The editor restarts.
   The code also works with the old Input Manager.
3. On the first load, `ProjectSetup` does the remaining setup:
   - creates `Assets/Scenes/Main.unity`
   - adds the scene to the Build Settings
   - applies the mobile player settings
4. Press **Play**. Use the Game view's *Simulator* tab to preview phones with notches.

## Architecture: how sharing is maximized

```
Assets/
  _Game/
    Core/        Game.Core.asmdef      Pure C#, noEngineReferences = true. All game rules.
                                       No UnityEngine, so it runs on every platform and in unit tests.
      Evil/                            Evil bubbles: data definitions, composable behaviors, registry, spawner.
      Monetization/                    Daily free runs, the remove-ads flag and the ad offer's texts.
    Runtime/     Game.Runtime.asmdef   Thin Unity adapter: rendering, input, screen flow, safe area. Shared by both platforms.
      UI/                              Code-built uGUI screens: Main Menu, Settings, High Scores, HUD, Pause, Game Over, ad offer, comic popups.
      Rendering/                       3D look: perspective camera rig, googly-eyed targets, shatter effects, sky with drifting 3D clouds, frosted-glass pause blur.
      Audio/                           Procedurally synthesized cartoon SFX, plus the accolade clip player.
      Accolades/                       Streak praise phrases ("Good!" … "LEGENDARY!!!"): effects drawn behind the bubbles.
      Evil/                            Evil bubble looks, sounds, popups, intros and warnings, driven by game events.
      Platform/                        The ONLY platform-specific C#: interfaces + #if UNITY_ANDROID / UNITY_IOS,
                                       including the ads (AdMob) and purchases (Unity IAP) services.
    Resources/Materials/GameLit.mat    Created by the editor setup; makes sure the lit shader ships in builds.
    Resources/Audio/Accolades/         CC0 sound clips by Kenney, see THIRD_PARTY_NOTICES.md.
    Editor/      Game.Editor.asmdef    Scene bootstrap, one PlayerSettings source of truth, build pipeline.
    Tests/EditMode/                    NUnit tests for Core.
  Plugins/
    iOS/GameHaptics.mm                 Native Objective-C++ bridge (an example of the iOS plugin pattern).
```

Rules of thumb as the game grows:

| Concern | Where it goes | Why |
|---|---|---|
| Rules, state, scoring, progression, economy | `Core` (plain C#) | Same on every platform, fast to unit test, no editor needed |
| Visuals, audio, input, UI | `Runtime` | Unity APIs behave the same on Android and iOS |
| Haptics, share sheet, store review, notifications, native SDKs | `Runtime/Platform`, behind an interface | Keeps `#if` code in one small place |
| Native code | `Plugins/Android` (`.java`/`.kt`/`.aar`), `Plugins/iOS` (`.mm`/`.swift`) | Only when no cross-platform package exists |

Unity APIs that already handle both platforms, so you don't need per-platform code:
- input: the Input System (touch and mouse), see `PointerInput`
- saved data: `PlayerPrefs` and `Application.persistentDataPath`
- notches: `Screen.safeArea`
- screen sizes: `CanvasScaler` with *Scale With Screen Size*

Before writing native code for a feature, check these Unity packages, which cover both platforms:
- In-App Purchasing (already used, see [Monetization](#monetization-free-runs-ads-and-remove-ads))
- Mobile Notifications
- Unity Gaming Services (Authentication, Cloud Save, Remote Config, Analytics)
- Addressables (content updates)

## Evil bubbles

From level 3, some bubbles are evil: dark, horned and dangerous. A new type joins every few levels:

| Key | Type | Hits | Points | Trick |
|---|---|---|---|---|
| 1 | Imp | 1 | 30 | Zig-zags; if it escapes it steals 50 points |
| 2 | Wraith | 1 | 50 | Fades out, and taps pass through it while faded |
| 3 | Hydra | 2 | 20 | Cracks, then splits into 2–3 mini-Hydras |
| 4 | Hellbomb | 1 | 40 | Pop it in time for a combo blast, or it blows up and costs a life |
| 5 | Watcher Eye | 3 | 100 | Teleports when hit, speeds up on your misses |
| 6 | Lucifer | 6 | 666 | Announced 2 s ahead; burns bubbles, summons Imps, steals a life and 10% |

A normal pop is worth 10 points.

- **Data, not code.** Every type is an `EvilBubbleDefinition` in
  [`EvilBubbleDefaults.cs`](Assets/_Game/Core/Evil/EvilBubbleDefaults.cs): numbers plus a list of behaviors by id
  (`rise`, `jitter`, `teleport`, `split`, `stealPoints`, …). Its doc comment shows how to add a type (a
  "Gremlin" example). Behaviors live in [`EvilBehaviors.cs`](Assets/_Game/Core/Evil/EvilBehaviors.cs) and are
  registered by id in [`EvilBubbleRegistry.cs`](Assets/_Game/Core/Evil/EvilBubbleRegistry.cs), which checks every
  definition at startup.
- **All numbers are in config.** The global spawn rules (share of spawns, speed unit, levels between new types,
  spawn zones, and an on/off switch) are in `GameConfig.Evil`. With `Enabled = false` the game plays exactly as it
  did without evil bubbles.
- **Presentation follows events.** The rules publish `VSTapGame.Event`, and
  [`EvilPresenter`](Assets/_Game/Runtime/Evil/EvilPresenter.cs) turns those events into visuals and sounds.
  Placeholder art and sounds are generated in code, chosen by each type's `VisualKey` and `AudioKey`. A clip at
  `Resources/Audio/Evil/<AudioKey>/<sound>` (e.g. `Audio/Evil/evil.lucifer/laugh`) replaces the matching
  placeholder with no code change.
- **Debug:** in the Editor and development builds, press **1–6** during a run to spawn the types in the table.

## Monetization: free runs, ads and remove ads

- **Free runs:** the first 2 runs of each local day are free (`AdGateSettings.FreeRunsPerDay`). From the 3rd, START and
  PLAY AGAIN open an offer: WATCH AD & PLAY (a rewarded ad that earns one run), REMOVE ADS with the store price, or NOT
  NOW. An ad closed before its end earns nothing. When no ad can be shown (offline, no fill, no consent), the run just
  starts.
- **Remove ads:** one non-consumable product, `remove_ads`, sold through Google Play and the App Store with Unity
  In-App Purchasing. Owned purchases are restored at every launch, and with RESTORE PURCHASES in Settings. Once removed
  on a device, ads stay removed.
- **Consent:** Google's User Messaging Platform shows the consent form where the law requires one (for example in the
  EEA and the UK), before any ad is requested. PRIVACY OPTIONS in Settings reopens the choices. Ad content is limited
  to rating PG. Players who removed ads are never asked.
- **Code:** the rules are in `Core/Monetization` (`AdGate`, tested in `AdGateTests`). The SDKs stay behind `IAds`
  (`AdMobAds` on devices, `SimulatedAds` in the Editor, `NullAds`) and `IPurchases` (`UnityIapPurchases`,
  `NullPurchases`) in `Runtime/Platform`. `GameController` routes START and PLAY AGAIN through the gate.
- **AdMob IDs:** `Runtime/Platform/AdMobIds.cs` holds the app IDs and the rewarded ad unit IDs. They are Google's test
  IDs until the real ones are filled in (see [ReleasePlan.md](Ideas/Release%200.2/ReleasePlan.md)), and the Editor and development builds
  always use the test ad unit. `Editor/AdMobSettings.cs` copies the app IDs and the iOS tracking text into the plugin's
  settings asset, `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`.
- **In the Editor:** the ad is simulated: a full-screen "TEST AD" with a 5-second countdown, where CLOSE before the end
  earns nothing. Purchases go to Unity's fake store. **Edit → Clear All PlayerPrefs** resets the day's count and the
  purchase, together with the high scores and settings.
- **Packages:** `com.google.ads.mobile` comes from the [OpenUPM](https://openupm.com) registry, scoped in
  `Packages/manifest.json`, and `com.unity.purchasing` from Unity's registry. Unity 6.7 checks package signatures, and
  with the default policy it logs "Your security settings don't allow packages from unrecognized publishers" for the
  OpenUPM package. The Editor may ask you to approve it. The policy is in **Project Settings → Package Manager →
  Security**.
- **Generated files (committed):** the plugin's settings and `link.xml` in `Assets/GoogleMobileAds/`, its runtime
  settings in `Assets/StreamingAssets/GoogleMobileAds/`, the Gradle templates in `Assets/Plugins/Android/` (the External
  Dependency Manager writes the native ad SDKs into `mainTemplate.gradle` and `settingsTemplate.gradle`), and the
  dependency manager's settings in `ProjectSettings/` (`AndroidResolverDependencies.xml`, `GvhProjectSettings.xml`,
  `ExternalDependencyManager*`). Builds may update them.

## Building

From the editor, use the **Game** menu:
- **Game → Build → Android APK (device testing)**
- **Game → Build → Android AAB (Google Play)**
- **Game → Build → iOS Xcode Project**: open `Builds/iOS/Unity-iPhone.xcodeproj` on a Mac, set your signing team, then click Run.

From the command line (this is also the CI entry point):

```powershell
./build.ps1 test                 # EditMode tests -> TestResults-EditMode.xml
./build.ps1 android-apk
./build.ps1 android-aab -Development
./build.ps1 ios
```

Change the app identity in `Assets/_Game/Editor/MobilePlayerSettings.cs`:
- company name
- product name
- bundle id
- version number

Release bundles (`android-aab` without `-Development`) are signed with your upload key. Create it once with
`./create-keystore.ps1`. The key and its passwords are never committed. See [ReleasePlan.md](Ideas/Release%200.2/ReleasePlan.md) for
everything else Google Play needs. A release build logs a warning while `AdMobIds` still holds Google's test IDs.

The app icon is drawn by `node Store/icon/render.mjs` (needs Google Chrome).

For CI, look at [GameCI](https://game.ci): it provides GitHub Actions for Unity builds for Android and iOS (iOS runs on a macOS runner).

## Next steps

- Initialize git with `git init`. For art and audio files, consider Git LFS.
- Replace the generated circles with sprites. Keep the rules in `Core` and add the visuals in `Runtime`.
- Consider moving to URP (2D Renderer) when you need lighting or post-processing. The current sample uses the Built-in renderer to stay minimal.
