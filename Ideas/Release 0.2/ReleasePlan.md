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
| Version | `0.2.0`, build 2, in `MobilePlayerSettings.cs` |
| Ads (AdMob rewarded ad, consent form) | In the code, with **Google's test IDs**: the real IDs still have to be created (below) |
| Remove-ads purchase `remove_ads` | In the code; **the product still has to be created** in the Play Console (below) |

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

### AdMob (ads)

- [ ] Create an [AdMob](https://admob.google.com) account and add the Android app. Until the game is on Google Play, add
      it as not published and link it to the store listing later.
- [ ] Create a **rewarded** ad unit for it.
- [ ] Put the app ID and the ad unit ID into `Assets/_Game/Runtime/Platform/AdMobIds.cs` (`AndroidAppId`,
      `AndroidRewardedUnitId`). A release build logs a warning while test IDs are left; development builds always use
      the test ad unit, so testing never shows real ads.
- [ ] **Privacy & messaging:** create and publish a GDPR consent message (European regulations) for the app. The game
      shows it through Google's consent SDK; without a published message, players in the EEA and UK may get no ads.
- [ ] Publish `app-ads.txt` at the root of the developer website named on the store listing. AdMob shows the line to
      put in it.
- [ ] Set up payments in AdMob to receive the earnings.
- [ ] Never tap ads in your own release build. Add your phone as a test device in AdMob before playing a release build.

For the App Store later: an iOS app and rewarded ad unit in AdMob (`IosAppId`, `IosRewardedUnitId`), the IDFA explainer
message in Privacy & messaging, `remove_ads` in App Store Connect (needs the Paid Apps agreement) and the App Privacy
answers.

### In-app product (remove ads)

- [ ] Set up a payments profile in the Play Console; selling in-app products needs one.
- [ ] Upload a build first (step 4, internal testing): the Play Console only lets you add products once a build with
      the billing permission is uploaded. Unity IAP adds that permission.
- [ ] Under **Monetize → Products → In-app products**, create a one-time product with the id `remove_ads`, set its
      price and activate it. The game reads the price from Google Play.
- [ ] Add your Google account as a **license tester** (Setup → License testing), so test purchases are free.
- [ ] Check on a phone: buy, reinstall (the purchase comes back by itself), RESTORE PURCHASES in Settings.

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

- [ ] **Privacy policy:** a public link. It must say that the game shows ads through Google AdMob, which collects
      device identifiers (the advertising ID) and usage data, and that purchases go through Google Play.
- [ ] **Data safety:** the game itself keeps scores, settings, the day's game count and the purchase on the device only.
      The AdMob SDK does collect and share data: declare it as Google describes in
      [the Mobile Ads SDK data disclosure](https://developers.google.com/admob/android/privacy/play-data-disclosure).
      The build now asks for the internet, network state, advertising ID (`AD_ID` and the Android ad-services
      permissions) and billing permissions, besides vibration.
- [ ] **Ads:** yes, the app contains ads (rewarded ads, by choice of the player).
- [ ] **Content rating:** answer the questionnaire accurately. The game has cartoon demons, including Lucifer, and it
      sells a digital product (remove ads).
- [ ] **Target audience:** keep it 13 and over. Including children under 13 brings in the Families policy, which also
      applies to ads: the ad requests would have to be marked as child-directed, which the code doesn't do (it only
      limits ad content to rating PG).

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
