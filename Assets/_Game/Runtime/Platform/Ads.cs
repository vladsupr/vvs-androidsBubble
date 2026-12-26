using System;
using UnityEngine;

namespace Game.Runtime.Platform
{
    public enum RewardedState
    {
        /// <summary>No ad can be shown (offline, no consent, a failed load waiting for its retry, disabled...).</summary>
        Unavailable,
        Loading,
        Ready,
    }

    public enum RewardedOutcome
    {
        /// <summary>The ad granted its reward: the player earned a run.</summary>
        Earned,
        /// <summary>The player closed the ad before the reward.</summary>
        Dismissed,
        /// <summary>No ad could be shown (none loaded in time, or it failed to open): the run starts anyway.</summary>
        Unavailable,
    }

    /// <summary>
    /// Rewarded ads and the privacy consent they need. Game code depends on this interface only, and
    /// <see cref="AdsFactory"/> picks the implementation: a simulated ad in the Editor, AdMob on Android and iOS.
    /// Every callback runs on the main thread.
    /// </summary>
    public interface IAds
    {
        /// <summary>Starts the consent flow and the ads SDK, then keeps one rewarded ad loaded. Call once, at launch, only while ads aren't removed.</summary>
        void Initialize();

        /// <summary>Call every frame with unscaled time: it counts down the wait for a loading ad and the retries.</summary>
        void Update(float unscaledDeltaTime);

        RewardedState RewardedState { get; }

        /// <summary>
        /// Shows the rewarded ad. An ad that is still loading is waited for up to <see cref="AdsBase.LoadWaitSeconds"/>.
        /// <paramref name="done"/> runs exactly once, possibly before this method returns.
        /// </summary>
        void ShowRewarded(Action<RewardedOutcome> done);

        /// <summary>True while the consent rules require a way to change the choice (the PRIVACY OPTIONS button).</summary>
        bool PrivacyOptionsRequired { get; }

        /// <summary>Opens the consent choices again; <paramref name="done"/> runs when the form closes or fails.</summary>
        void ShowPrivacyOptions(Action done);

        /// <summary>Ads were removed: stop loading, release the ad and never show one again.</summary>
        void Disable();

        /// <summary>Raised when <see cref="RewardedState"/> or <see cref="PrivacyOptionsRequired"/> may have changed.</summary>
        event Action Changed;
    }

    /// <summary>The part every implementation shares: waiting for a loading ad, disabling, and the single callback.</summary>
    public abstract class AdsBase : IAds
    {
        /// <summary>How long WATCH AD waits for an ad that is still loading before the run starts without one.</summary>
        public const float LoadWaitSeconds = 5f;

        Action<RewardedOutcome> _waiting;   // a ShowRewarded call waiting for the ad to load
        float _waitLeft;
        Action<RewardedOutcome> _showing;   // the callback of the ad on screen

        public event Action Changed;

        public RewardedState RewardedState => Disabled ? RewardedState.Unavailable : State;

        public abstract bool PrivacyOptionsRequired { get; }

        protected bool Disabled { get; private set; }

        /// <summary>The implementation's own view of the ad, ignoring <see cref="Disable"/>.</summary>
        protected abstract RewardedState State { get; }

        public abstract void Initialize();

        public abstract void ShowPrivacyOptions(Action done);

        /// <summary>Shows the ready ad. The implementation reports how it ended through <see cref="Finish"/>, exactly once.</summary>
        protected abstract void Show();

        protected virtual void OnUpdate(float unscaledDeltaTime) { }

        protected virtual void OnDisabled() { }

        public void ShowRewarded(Action<RewardedOutcome> done)
        {
            if (done == null) throw new ArgumentNullException(nameof(done));
            if (_waiting != null || _showing != null)
            {
                done(RewardedOutcome.Unavailable); // one ad at a time; the UI locks input, so this is only a safety net
                return;
            }

            switch (RewardedState)
            {
                case RewardedState.Ready:
                    _showing = done;
                    Show();
                    break;
                case RewardedState.Loading:
                    _waiting = done;
                    _waitLeft = LoadWaitSeconds;
                    break;
                default:
                    done(RewardedOutcome.Unavailable);
                    break;
            }
        }

        public void Update(float unscaledDeltaTime)
        {
            OnUpdate(unscaledDeltaTime);
            if (_waiting == null) return;

            var state = RewardedState;
            if (state == RewardedState.Ready)
            {
                _showing = _waiting;
                _waiting = null;
                Show();
            }
            else if (state == RewardedState.Unavailable || (_waitLeft -= unscaledDeltaTime) <= 0f)
            {
                var done = _waiting;
                _waiting = null;
                done(RewardedOutcome.Unavailable);
            }
        }

        public void Disable()
        {
            if (Disabled) return;
            Disabled = true;
            OnDisabled();
            if (_waiting != null)
            {
                var done = _waiting;
                _waiting = null;
                done(RewardedOutcome.Unavailable);
            }
            RaiseChanged();
        }

        protected void Finish(RewardedOutcome outcome)
        {
            var done = _showing;
            _showing = null;
            done?.Invoke(outcome);
            RaiseChanged();
        }

        protected void RaiseChanged() => Changed?.Invoke();

        protected static bool Offline => Application.internetReachability == NetworkReachability.NotReachable;
    }

    /// <summary>Platforms without ads: never an ad, so every run starts at once.</summary>
    public sealed class NullAds : AdsBase
    {
        public override bool PrivacyOptionsRequired => false;
        protected override RewardedState State => RewardedState.Unavailable;
        public override void Initialize() { }
        public override void ShowPrivacyOptions(Action done) => done?.Invoke();
        protected override void Show() => Finish(RewardedOutcome.Unavailable);
    }

    public static class AdsFactory
    {
        public static IAds Create()
        {
#if UNITY_EDITOR
            return new SimulatedAds();
#elif UNITY_ANDROID || UNITY_IOS
            return new AdMobAds(AdMobIds.RewardedUnitId(Debug.isDebugBuild));
#else
            return new NullAds();
#endif
        }
    }
}
