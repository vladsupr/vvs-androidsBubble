# Tap Pop: Unity cross-platform mobile starter (Android + iOS)

A minimal Unity project in which almost all code is shared between Android and iOS. The sample game
is "Tap Pop": circles appear and shrink, and you tap them before they vanish. A circle you miss costs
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
    Runtime/     Game.Runtime.asmdef   Thin Unity adapter: rendering, input, screen flow, safe area. Shared by both platforms.
      UI/                              Code-built uGUI screens: Main Menu, Settings, High Scores, HUD, Pause, Game Over, comic popups.
      Rendering/                       3D look: perspective camera rig, googly-eyed targets, shatter effects, sky with drifting 3D clouds, frosted-glass pause blur.
      Audio/                           Procedurally synthesized cartoon SFX, plus the accolade clip player.
      Accolades/                       Streak praise phrases ("Good!" … "LEGENDARY!!!"): effects drawn behind the bubbles.
    Resources/Materials/GameLit.mat    Created by the editor setup; makes sure the lit shader ships in builds.
    Resources/Audio/Accolades/         CC0 sound clips by Kenney, see THIRD_PARTY_NOTICES.md.
      Platform/                        The ONLY platform-specific C#: interfaces + #if UNITY_ANDROID / UNITY_IOS.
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
- In-App Purchasing
- Mobile Notifications
- Ads (LevelPlay)
- Unity Gaming Services (Authentication, Cloud Save, Remote Config, Analytics)
- Addressables (content updates)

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

For release builds, also set up an Android keystore in *Player Settings → Publishing Settings*.
Keystore files are ignored by git.

For CI, look at [GameCI](https://game.ci): it provides GitHub Actions for Unity builds for Android and iOS (iOS runs on a macOS runner).

## Next steps

- Initialize git with `git init`. For art and audio files, consider Git LFS.
- Replace the generated circles with sprites. Keep the rules in `Core` and add the visuals in `Runtime`.
- Consider moving to URP (2D Renderer) when you need lighting or post-processing. The current sample uses the Built-in renderer to stay minimal.
