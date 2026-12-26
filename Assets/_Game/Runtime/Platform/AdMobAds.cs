using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Game.Runtime.Platform
{
    /// <summary>
    /// Google AdMob rewarded ads behind Google's consent platform (UMP), the same code on Android and iOS. At launch the
    /// consent information is updated and the consent form shown where the player's region requires it. The SDK starts
    /// only once consent allows ad requests (at once if a choice from an earlier session already does). One rewarded ad
    /// is kept loaded, reloaded after each show and retried with back-off after a failed load. Plugin callbacks can
    /// arrive on other threads, so each one is moved to the main thread first.
    /// </summary>
    public sealed class AdMobAds : AdsBase
    {
        const float FirstRetrySeconds = 2f;
        const float MaxRetrySeconds = 60f;

        /// <summary>A reward that arrives just after the ad closes still counts.</summary>
        const float RewardGraceSeconds = 1f;

        /// <summary>Counts the grace in small steps, so one long frame after the app resumes doesn't use it up.</summary>
        const float MaxGraceStep = 0.1f;

        /// <summary>A loaded ad expires after an hour: reload it a little before.</summary>
        const double AdLifetimeSeconds = 55 * 60;

        readonly string _unitId;
        bool _initialized;
        bool _sdkStarting;
        bool _sdkReady;
        bool _loading;
        bool _privacyRequired;
        float _retryIn = -1f; // seconds to the next retry; below 0 when none is planned
        float _retryDelay = FirstRetrySeconds;

        RewardedAd _ad; // loaded and ready to show
        double _adLoadedAt;

        RewardedAd _shown; // on screen
        bool _earned;
        bool _closed;
        float _graceLeft = -1f;

        public AdMobAds(string unitId)
        {
            _unitId = unitId;
        }

        public override bool PrivacyOptionsRequired => _privacyRequired && !Disabled;

        protected override RewardedState State
        {
            get
            {
                if (Offline) return RewardedState.Unavailable;
                if (_ad != null) return RewardedState.Ready;
                if (_loading || _sdkStarting) return RewardedState.Loading;
                return RewardedState.Unavailable;
            }
        }

        public override void Initialize()
        {
            if (_initialized || Disabled) return;
            _initialized = true;

            if (!Debug.isDebugBuild && AdMobIds.UsesTestIds(Application.platform == RuntimePlatform.IPhonePlayer))
                Debug.LogError("AdMob: this release build still uses Google's test IDs. Set the real ones in AdMobIds.");

            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.PG });

            // A choice stored by an earlier session may already allow ads: start loading while the consent updates.
            if (ConsentInformation.CanRequestAds()) StartSdk();

            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(request, error => MobileAdsEventExecutor.ExecuteInUpdate(() => OnConsentUpdated(error)));
        }

        public override void ShowPrivacyOptions(Action done)
        {
            ConsentForm.ShowPrivacyOptionsForm(error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (error != null) Debug.LogWarning("AdMob: privacy options form failed: " + error.Message);
                RefreshPrivacy();
                StartSdkIfAllowed(); // the new choice may allow ads now
                done?.Invoke();
            }));
        }

        protected override void Show()
        {
            var ad = _ad;
            _ad = null; // an ad shows once
            if (ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                Finish(RewardedOutcome.Unavailable);
                Load();
                return;
            }

            _shown = ad;
            _earned = false;
            _closed = false;
            _graceLeft = -1f;
            ad.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(() => OnRewarded(ad)));
        }

        protected override void OnUpdate(float unscaledDeltaTime)
        {
            if (_shown != null && _graceLeft >= 0f)
            {
                _graceLeft -= Mathf.Min(unscaledDeltaTime, MaxGraceStep);
                if (_graceLeft < 0f) Complete(_earned ? RewardedOutcome.Earned : RewardedOutcome.Dismissed);
            }

            if (_retryIn >= 0f)
            {
                _retryIn -= unscaledDeltaTime;
                if (_retryIn < 0f)
                {
                    if (_sdkReady) Load();
                    else StartSdkIfAllowed();
                }
            }

            if (_ad != null && Time.realtimeSinceStartupAsDouble - _adLoadedAt > AdLifetimeSeconds)
            {
                _ad.Destroy();
                _ad = null;
                Load();
            }
        }

        protected override void OnDisabled()
        {
            _retryIn = -1f;
            if (_ad == null) return;
            _ad.Destroy();
            _ad = null;
        }

        // ---- Consent and SDK start ------------------------------------------------------------------

        void OnConsentUpdated(FormError error)
        {
            RefreshPrivacy();
            if (Disabled) return;
            if (error != null)
            {
                // Offline, for example: carry on with whatever an earlier session allowed.
                Debug.LogWarning("AdMob: consent information update failed: " + error.Message);
                StartSdkIfAllowed();
                return;
            }
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnConsentFormDone(formError)));
        }

        void OnConsentFormDone(FormError error)
        {
            if (error != null) Debug.LogWarning("AdMob: consent form failed: " + error.Message);
            RefreshPrivacy();
            StartSdkIfAllowed();
        }

        void RefreshPrivacy()
        {
            bool required = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            if (required == _privacyRequired) return;
            _privacyRequired = required;
            RaiseChanged();
        }

        void StartSdkIfAllowed()
        {
            if (!Disabled && ConsentInformation.CanRequestAds()) StartSdk();
            else RaiseChanged();
        }

        void StartSdk()
        {
            if (_sdkStarting || _sdkReady || Disabled) return;
            _sdkStarting = true;
            RaiseChanged();
            MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() => OnSdkStarted(status)));
        }

        void OnSdkStarted(InitializationStatus status)
        {
            _sdkStarting = false;
            if (status == null)
            {
                Debug.LogWarning("AdMob: SDK initialization failed.");
                PlanRetry();
                RaiseChanged();
                return;
            }
            _sdkReady = true;
            Load();
        }

        // ---- The rewarded ad --------------------------------------------------------------------------

        void Load()
        {
            if (Disabled || !_sdkReady || _loading || _ad != null || _shown != null) return;
            _loading = true;
            RaiseChanged();
            RewardedAd.Load(_unitId, new AdRequest(), (ad, error) =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnLoaded(ad, error)));
        }

        void OnLoaded(RewardedAd ad, LoadAdError error)
        {
            _loading = false;
            if (Disabled)
            {
                ad?.Destroy();
                return;
            }
            if (error != null || ad == null)
            {
                Debug.LogWarning("AdMob: rewarded ad failed to load: " + error);
                PlanRetry();
                RaiseChanged();
                return;
            }

            _retryDelay = FirstRetrySeconds;
            _ad = ad;
            _adLoadedAt = Time.realtimeSinceStartupAsDouble;
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdClosed(ad));
            ad.OnAdFullScreenContentFailed += adError => MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdFailed(ad, adError));
            RaiseChanged();
        }

        void OnRewarded(RewardedAd ad)
        {
            if (ad != _shown) return;
            _earned = true;
            if (_closed) Complete(RewardedOutcome.Earned);
        }

        void OnAdClosed(RewardedAd ad)
        {
            if (ad != _shown) return;
            _closed = true;
            if (_earned) Complete(RewardedOutcome.Earned);
            else _graceLeft = RewardGraceSeconds; // the reward callback may still be on its way
        }

        void OnAdFailed(RewardedAd ad, AdError error)
        {
            if (ad != _shown) return;
            Debug.LogWarning("AdMob: rewarded ad failed to show: " + error);
            Complete(RewardedOutcome.Unavailable);
        }

        void Complete(RewardedOutcome outcome)
        {
            var ad = _shown;
            _shown = null;
            _graceLeft = -1f;
            ad?.Destroy();
            Finish(outcome);
            Load();
        }

        void PlanRetry()
        {
            _retryIn = _retryDelay;
            _retryDelay = Mathf.Min(_retryDelay * 2f, MaxRetrySeconds);
        }
    }
}
