# Release plan: VS Tap on Google Play

What it takes to publish VS Tap on Google Play, in order. Tick items off as they are done.
Google's requirements were checked on 2026-12-19. Check the linked pages again before you submit.

**Longest wait:** a new personal developer account needs a closed test with at least 12 testers for 14 days in a row
before the game can go public. Start looking for testers now.

## 1. Developer account

- [ ] Register at the [Play Console](https://play.google.com/console). It costs US$25, once.
- [ ] Verify your identity with a government ID and a card, both in your legal name.
      [This takes about 3 business days](https://support.google.com/googleplay/android-developer/answer/6112435?hl=en),
      and nothing can be published before it is done.

## 2. Project

| Item | Status |
|---|---|
| App Bundle (AAB), ARM64, IL2CPP | Done |
| Target API level, [36 or higher](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) | Done: the build targets 36 (checked in the built bundle) |
| Bundle ID `com.vladsupr.vstapgame` | Done. It is permanent after the first upload |
| App icon | Done: sources in `Store/icon/`, assigned by `AppIcons.cs` |
| Unused Unity Analytics packages | Done: removed |
| Release signing | Set up in the build; **the key still has to be created** (below) |
| Version | `0.1.0`, build 1, in `MobilePlayerSettings.cs` |

### Create the upload key (once)

```powershell
./create-keystore.ps1
```

It asks for a password, then creates:

- the key, at `~\.android-keystores\vstap-upload.keystore`, outside the repository
- `android-signing.properties` in the project root, which the release build reads. Git ignores it, and it contains the
  password in plain text.

- [ ] Run the script.
- [ ] Back up the keystore and its password, for example in a password manager.

When you create the app, keep **Play App Signing** on. Google then holds the key that signs what players install, and a
lost upload key can be reset through the Play Console.

### Build and check

- [ ] For every upload after the first, raise `BuildNumber` in `Assets/_Game/Editor/MobilePlayerSettings.cs`. Google Play
      rejects a number it has already seen. Raise `Version` when players should see a new version.
- [ ] Close the project in Unity and run `./build.ps1 android-aab`. The result is `Builds/Android/VSTap.aab`.
- [ ] Play the release version on a real phone. The easiest way is the internal test in step 4.

## 3. Store page

### Graphics ([requirements](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en))

- [x] App icon, 512 x 512 PNG: `Store/icon/play-store-icon-512.png`
- [ ] Feature graphic, 1024 x 500, JPEG or PNG without transparency
- [ ] Phone screenshots, portrait, 1080 x 1920. Aim for at least 4; the maximum is 8

### Text

- [ ] App name, up to 30 characters
- [ ] Short description, up to 80 characters
- [ ] Full description, up to 4000 characters
- [ ] Contact email, which is shown publicly

### App content forms

- [ ] **Privacy policy:** a public link, needed even though the game collects nothing.
- [ ] **Data safety:** the game sends no data and keeps scores and settings on the device only. The release build does
      not even have the internet permission; vibration is the only one it asks for. Check this
      again if you add ads, analytics or online features.
- [ ] **Ads:** none.
- [ ] **Content rating:** answer the questionnaire accurately. The game has cartoon demons, including Lucifer.
- [ ] **Target audience:** including children under 13 brings in the stricter Families policy.

## 4. Testing and release

1. [ ] Create the app in the Play Console.
2. [ ] Upload the AAB to **internal testing**, install it from Google Play and play it.
3. [ ] Finish the store page and the app content forms.
4. [ ] Start a **closed test**. At least
       [12 testers must stay opted in for 14 days in a row](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en).
       This applies to personal accounts created after 13 November 2023.
5. [ ] Collect feedback and fix problems. Google asks about the test when you apply.
6. [ ] Apply for **production access**.
7. [ ] Once approved, release to production and wait for Google's review.
