# Tasks

## 1. Core: daily free runs

- [x] 1.1 Add `Core/Monetization/AdGateSettings.cs` and `AdGate.cs` (runs per local day with the clock-back rule, the remove-ads flag, saved through `IKeyValueStore` on each change); verify that it compiles in the EditMode test run
- [x] 1.2 Add `Tests/EditMode/AdGateTests.cs`: two free runs then an ad, the next day resets, a clock set back keeps the count, the count survives a new instance, removed ads never need an ad and are remembered, each change saves, settings validation; verify that all EditMode tests pass (`./build.ps1 test`)

## 2. Packages

- [x] 2.1 Add the OpenUPM registry (scope `com.google.ads.mobile`), `com.google.ads.mobile` 11.8.0 and `com.unity.purchasing` 5.6.2 to `Packages/manifest.json`; verify that Unity resolves them (updated `packages-lock.json`, no package errors in the log)

## 3. Platform services

- [x] 3.1 Add `Runtime/Platform/Ads.cs` (`IAds`, `RewardedState`, `RewardedOutcome`, `NullAds`, `AdsFactory`) and `AdMobIds.cs` (Google's test IDs; debug builds always use the test unit); verify that it compiles
- [x] 3.2 Add `AdMobAds` (consent, SDK start, one preloaded rewarded ad with retry back-off, main-thread callbacks, reward grace after close, offline and disabled states, PG rating); verify that it compiles
- [x] 3.3 Add `SimulatedAds` for the Editor (1 s load, full-screen overlay with a 5 s countdown and CLOSE, unavailable offline); verify that it compiles
- [x] 3.4 Add `Runtime/Platform/Purchases.cs` (`IPurchases`, outcomes, `NullPurchases`, `PurchasesFactory`) and `UnityIapPurchases` (the `PurchasingController` flow from the design); verify that it compiles

## 4. UI and flow

- [x] 4.1 Add `UI/AdOfferScreen` (dim layer, panel, explanation, note, WATCH AD & PLAY with a loading state, REMOVE ADS with the price, NOT NOW) and create it in `UiRoot`; verify that it compiles
- [x] 4.2 Main menu: the free-games line and REMOVE ADS; Settings: RESTORE PURCHASES and PRIVACY OPTIONS stacked below VIBRATION, shown only when they apply; verify that it compiles
- [x] 4.3 `GameController`: `RequestRun` and the gate, `Phase.AdOffer` with back handling, the ad flow with paused sound, purchase and restore messages, privacy options, ads started only while ads aren't removed; verify that it compiles and all EditMode tests pass
- [x] 4.4 Render the new screens in batch mode (ad offer, its loading state and note, main menu with REMOVE ADS and the free-games line, Settings with both new buttons) and check the images for layout, overlap and safe area

## 5. Editor, build and docs

- [x] 5.1 Add `Editor/AdMobSettings.cs` (writes the app IDs and the iOS tracking text into the plugin's settings asset, called from `MobilePlayerSettings.Apply`) and the warning in `BuildScript` for release builds with test IDs; verify that the settings asset holds the IDs after the batch run
- [x] 5.2 Build a development APK (`./build.ps1 android-apk -Development`) and verify that it succeeds; keep the generated Gradle templates and dependency-manager settings for commit
- [x] 5.3 Update `README.md` (monetization), `AGENTS.md` (ads and purchases conventions), `ReleasePlan.md` (AdMob, products, consent, store forms) and `THIRD_PARTY_NOTICES.md` (the SDKs); verify that every name and path in them matches the code

## 6. Checks for the user

- [x] 6.1 Editor Play mode: two free runs, then the offer; the simulated ad watched to the end starts a run; CLOSE early keeps the offer with the note; NOT NOW and Escape return to the right screen; offline starts the run without the offer; a fake-store purchase removes ads (thank-you message, buttons gone); restore messages
- [x] 6.2 Android device, development build: consent form (debug geography EEA in the plugin settings), rewarded test ad, airplane mode starts the run, PRIVACY OPTIONS; purchase with a license tester from an internal test track; reinstall restores the purchase
- [ ] 6.3 iOS device: consent form and tracking prompt, test ad, sandbox purchase, RESTORE PURCHASES on a second device (postponed: Android only for now)
- [ ] 6.4 Before release: real AdMob IDs in `AdMobIds`, the AdMob consent message (and the iOS IDFA explainer) published, `remove_ads` created in both stores, privacy policy, Data safety, ads declaration and `app-ads.txt` updated (Android side confirmed by the user, except that `AdMobIds` still holds the test IDs; iOS postponed)

## Workflow follow-up

- Archive the change before committing and pushing it (AGENTS.md). User checks that were not done stay unticked.
