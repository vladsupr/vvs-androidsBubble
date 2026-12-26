# Design

## Context

Runs start in `GameController.StartRun`, wired to MAIN MENU's START and GAME OVER's PLAY AGAIN. Persistence goes through
`IKeyValueStore` (PlayerPrefs). Platform features follow the `IHaptics` pattern: an interface in `Runtime/Platform`, a
factory that picks the implementation with `#if`, and a null implementation. The release build has no network
permission today and the project has no third-party SDK. Code compiles only in Unity, so the SDK calls below were
checked against the package sources (AdMob plugin 11.8.0, Unity IAP 5.6.2) rather than from memory.

## Goals / Non-Goals

**Goals:** the rules in Core with tests; one C# path for Android and iOS per SDK; the Editor can play the whole flow
(simulated ad, fake store) without accounts; no real ad traffic from development builds.

**Non-Goals:** interstitial or banner ads, mediation, server-side receipt validation or reward verification, analytics,
the Families policy configuration (only needed if the target audience includes children), localization.

## Decisions

1. **Core `AdGate`** (`Core/Monetization`, no UnityEngine). It is constructed with `AdGateSettings` (`FreeRunsPerDay = 2`)
   and the store. Methods: `NeedsAd(DateTime localNow)`, `FreeRunsLeft(localNow)`, `RecordRunStarted(localNow)`,
   `AdsRemoved`, `RemoveAds()`. The day is stored as an int `yyyymmdd` (`adgate_day`) with the run count (`adgate_runs`),
   plus `ads_removed`. A date later than the stored day resets the count, and an earlier date (clock set back) is
   treated as the stored day. Each change is saved at once: a run start or a purchase happens at most a few times per
   session. The local time is passed in, so the tests control the clock. *Alternative:* a server time check. Rejected:
   it needs a backend, and a clock trick gains at most one day of free runs before real time catches up.
2. **`AdGateSettings` stays outside `GameConfig`.** `GameConfig` holds the rules of a run, which `VSTapGame` reads. The gate is
   app flow around runs. `GameController` owns both objects.
3. **`IAds`** (`Runtime/Platform/Ads.cs`): `Initialize()`, `Update(float unscaledDeltaTime)`, `RewardedState`
   (`Unavailable`, `Loading`, `Ready`), `ShowRewarded(Action<RewardedOutcome>)` with outcome `Earned`, `Dismissed` or
   `Unavailable`, `PrivacyOptionsRequired`, `ShowPrivacyOptions(Action)`, `Disable()` (ads removed) and a `Changed` event.
   `ShowRewarded` waits for a loading ad (5 s, the `Update` tick counts it down) and then reports `Unavailable`. The
   factory picks `SimulatedAds` in the Editor, `AdMobAds` on Android and iOS, and `NullAds` (always `Unavailable`)
   elsewhere.
4. **`AdMobAds`**, the same code on both platforms. At `Initialize()`: `MobileAds.SetiOSAppPauseOnBackground(true)` and
   a `RequestConfiguration` with `MaxAdContentRating.PG`, then UMP `ConsentInformation.Update` (with
   `TagForUnderAgeOfConsent = false`), then `ConsentForm.LoadAndShowConsentFormIfRequired`. If
   `ConsentInformation.CanRequestAds()` already allows it from an earlier session, the SDK starts in parallel, as in
   Google's sample. Then `MobileAds.Initialize` runs, and one `RewardedAd` is kept loaded and reloaded after each show.
   A failed load is retried after 2, 4, 8 … 60 s. Every plugin callback is moved to the main thread with
   `MobileAdsEventExecutor.ExecuteInUpdate` (`RaiseAdEventsOnUnityMainThread` is obsolete). The state is
   `Unavailable` when offline (`Application.internetReachability`), without consent, after a failed load that is
   waiting for its retry, or when disabled. A reward that arrives just after the close still counts: after
   `OnAdFullScreenContentClosed` the outcome waits up to 1 s for the reward callback.
5. **Ad IDs in `AdMobIds`** (Runtime): the app IDs and rewarded unit IDs per platform, set to Google's documented test
   IDs. Debug builds always use the test unit. A release build uses the real unit once it is filled in and logs an
   error while it is still the test one. `Editor/AdMobSettings` writes the app IDs and the iOS tracking text into the
   plugin's settings asset (`Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`) from
   `MobilePlayerSettings.Apply`, so they keep one source of truth. The plugin's settings class is internal, so the
   script reaches it by reflection (`LoadInstance`) and sets the serialized fields through `SerializedObject`. If that
   fails, it logs how to set them by hand. An empty Android app ID would fail the build (`ManifestProcessor`), so the test
   ID is always there. `BuildScript` warns about release builds that still use test IDs.
6. **`SimulatedAds`** (Editor): it "loads" in 1 s, and offline it reports `Unavailable`. Its ad is a full-screen overlay
   on its own canvas (sorting order above the UI): "TEST AD", a 5 s countdown and CLOSE. Closing early reports `Dismissed`.
   *Alternative:* the plugin's Editor placeholder ads. Rejected: they are prefabs outside our UI code and input setup,
   and only show that the plugin is wired, which a device test shows better.
7. **`IPurchases`** (`Runtime/Platform/Purchases.cs`): `Initialize()`, `RemoveAdsAvailable`, `RemoveAdsPrice`,
   `BuyRemoveAds()`, `Restore(Action<RestoreOutcome>)`, and the events `RemoveAdsOwned`, `PurchaseFailed(bool cancelled)`
   and `Changed`. `UnityIapPurchases` runs on Android, iOS and the Editor (Unity IAP's fake store). `NullPurchases` runs
   elsewhere. It uses one `PurchasingController` over `UnityIAPServices.GetDefaultStore()`. The sequence is
   `await Connect()`, then `FetchProducts([remove_ads, NonConsumable])`, then `FetchPurchases()` on products fetched. A
   `ConfirmedOrder` for `remove_ads` in `OnPurchasesFetched` means it is owned. `OnPurchasePending` grants the product,
   then calls `ConfirmPurchase`: a pending order left from an earlier session also arrives there. `OnPurchaseDeferred`
   only waits. `OnPurchaseFailed` with `UserCancelled` is silent. Restore calls `RestoreTransactions`, then
   `FetchPurchases`, and reports from the fetched result. Nothing ever revokes ownership (spec: removal is never undone).
   `UnityServices.InitializeAsync` is not needed with a local product list and native stores, so it is not called.
   *Alternative:* `StoreController`. Rejected: since IAP 5.5 the samples use `PurchasingController`.
8. **Flow in `GameController`:** START and PLAY AGAIN call `RequestRun()`. If the gate doesn't need an ad, or
   `RewardedState` is `Unavailable`, the run starts. Otherwise a new `Phase.AdOffer` opens `AdOfferScreen` over the current
   screen and remembers which phase to return to. WATCH AD sets the button to "LOADING AD..." (input locked), pauses
   `AudioListener` and calls `ShowRewarded`. The outcome then decides: `Earned` or `Unavailable` start the run,
   `Dismissed` brings the offer back with the note. `StartRun()` records the run in the gate. A purchase that completes
   while the offer is open starts the run. Back on the offer means NOT NOW and is ignored while an ad is showing. The
   ads `Initialize()` runs at launch only if ads aren't removed. When the purchase arrives, `Disable()` stops them.
9. **UI** (built in code like the rest). `AdOfferScreen` is a full-screen dim layer that swallows taps, with an opaque
   panel in its own safe-area container holding the title, the text, the note and three buttons. `UiRoot` creates it
   after Settings, so it draws above every screen. While it is open over the main menu, the menu's own REMOVE ADS is
   hidden: the panel has one, and the menu's would peek out below the panel. `MainMenuScreen` gains the free-games line
   above START and REMOVE ADS below HIGH SCORES. `SettingsScreen` stacks RESTORE PURCHASES and PRIVACY OPTIONS below
   VIBRATION, showing only those that apply. Messages use a second `ComicPopups` layer (`UiRoot.Messages`), created
   last so it draws above everything, in the screen centre.
10. **Packages:** the OpenUPM scoped registry is limited to `com.google.ads.mobile`, which pulls
    `com.unity.external-dependency-manager` from the Unity registry. IAP is pinned to 5.6.2, newer than the editor's
    recommended 5.5.1, for its fixes to the Editor memory leak on 6000.7, the fake store under the Input System and
    StoreKit 2 verification.

## Risks / Trade-offs

- [The SDK paths can only be proven on devices] → the tasks keep device checks open for the user. The Editor covers the
  flow with the simulated ad and the fake store.
- [Reflection on the plugin's internal settings can break in a later plugin version] → it fails with a clear log
  message and a manual fallback. The plugin version is pinned.
- [The first Android build generates Gradle templates and EDM files] → commit them (listed in the tasks and the README).
- [Fail open gives free runs to offline players] → accepted: blocking offline players is worse, and it is the standard
  practice.
- [A refunded purchase keeps ads off] → accepted for a one-time purchase of about US$2. Server-side validation is out of
  scope.
- [Release with test IDs earns nothing] → the build warning and the runtime error log, plus the release checklist.
- [Consent forms appear only after the message is published in AdMob] → until then UMP reports "not required". The
  release plan lists the AdMob setup.
- [Target audience under 13 would need the Families policy settings] → out of scope. The release plan says what to
  change.

## Migration Plan

No data migration: players updating from an earlier version start with today's count at 0. To roll back, revert the
change and remove the two packages and the OpenUPM registry from `Packages/manifest.json`.

## Open Questions

- The real AdMob IDs and the store price are set later by the user. They change neither the specs nor the code
  structure.
