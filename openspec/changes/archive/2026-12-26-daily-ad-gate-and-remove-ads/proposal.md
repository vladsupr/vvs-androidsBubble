# Proposal

## Why

VS Tap has no income. The usual model for a casual game is free play that is now and then interrupted by ads, plus a
one-time purchase that removes them. Here every day starts with a few ad-free runs, so new and occasional players never
see an ad, and keen players either watch a short ad per extra run or pay once to play without ads.

## What Changes

- **Daily free runs:** the first 2 runs of each local calendar day are free. A run counts when it starts, from START or
  PLAY AGAIN. The count resets at local midnight, and setting the clock back does not reset it.
- **Ad offer:** from the 3rd run of the day, START and PLAY AGAIN open a dialog instead of starting the run. It offers
  WATCH AD & PLAY (a rewarded ad that earns one run), REMOVE ADS with the store price, and NOT NOW. An ad closed before
  its end earns nothing, and the dialog stays open. When no ad can be shown (offline, no fill, no consent, a load
  timeout), the run starts anyway (fail open).
- **Remove ads:** a one-time, non-consumable purchase (`remove_ads`) that turns off the ad offer for good. It is offered on
  the main menu and in the ad offer. Purchases are restored automatically on Android, and with RESTORE PURCHASES in
  Settings on iOS (the button is shown on every platform).
- **Consent:** in regions that require it (EEA, UK and others), the Google consent form appears at launch, before any ad
  is requested. While consent is required, Settings shows PRIVACY OPTIONS for changing it. On iOS the same flow shows the
  App Tracking Transparency prompt when it is configured in AdMob. Players who removed ads are never asked.
- **SDKs:** Google Mobile Ads (AdMob) Unity plugin 11.8.0 from OpenUPM, which also brings Unity's External Dependency
  Manager, and Unity In-App Purchasing 5.6.2. Both run the same C# code on Android and iOS. Development builds and the
  Editor never show real ads. The Editor shows a simulated ad, and purchases there go to Unity's fake store.
- The release builds gain the network permissions the ad SDK needs. The store listings must declare ads, the
  advertising ID and the purchase (see Impact).

## Capabilities

### New Capabilities

- `ad-gate`: daily free runs, the ad offer, watching a rewarded ad for a run, and falling back to a free run.
- `remove-ads-purchase`: buying, remembering and restoring the remove-ads purchase.
- `ad-consent`: the privacy consent before ads are requested, privacy options, and the ad content limits.

### Modified Capabilities

- `screen-navigation`: START and PLAY AGAIN can open the ad offer. The main menu offers REMOVE ADS. The back button
  closes the ad offer.

## Impact

- **Core:** new `Core/Monetization` (`AdGateSettings`, `AdGate`: free-run counting and the remove-ads flag, persisted
  through `IKeyValueStore`), with EditMode tests.
- **Runtime/Platform:** `IAds` with `AdMobAds` (Android and iOS), `SimulatedAds` (Editor) and `NullAds`. `IPurchases`
  with `UnityIapPurchases` (Android, iOS and the Editor fake store) and `NullPurchases`. `AdMobIds` holds the AdMob
  identifiers, set to Google's test IDs until the real ones exist.
- **Runtime/UI:** new `AdOfferScreen`. The main menu gains REMOVE ADS and a free-runs line, and Settings gains RESTORE
  PURCHASES and PRIVACY OPTIONS. `GameController` routes START and PLAY AGAIN through the gate.
- **Editor:** `AdMobSettings` writes the AdMob app IDs and the iOS tracking text into the plugin's settings asset from
  `MobilePlayerSettings.Apply`. A release build that still uses test IDs logs a warning.
- **Packages:** `Packages/manifest.json` gains the OpenUPM registry (scope `com.google.ads.mobile`) and both packages.
  The first Android build after this creates `Assets/Plugins/Android/mainTemplate.gradle` and
  `gradleTemplate.properties`, which must be committed. iOS resolves its native SDKs in the exported Xcode project
  (Swift Package Manager by default).
- **Outside the code (the user):** an AdMob account with an Android and an iOS app and a rewarded ad unit each; the
  consent message (and the IDFA explainer for iOS) published in AdMob's Privacy & messaging; the `remove_ads` product in
  the Play Console (needs a payments profile) and in App Store Connect (needs the Paid Apps agreement); an updated
  privacy policy, Data safety form and "Contains ads" declaration; `app-ads.txt` on the developer website.
- **Docs:** `README.md`, `AGENTS.md`, `ReleasePlan.md` and `THIRD_PARTY_NOTICES.md`.
