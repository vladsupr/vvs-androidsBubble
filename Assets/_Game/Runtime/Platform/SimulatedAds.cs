using System;
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.Platform
{
    /// <summary>
    /// The Editor's stand-in for rewarded ads, so the whole flow can be played without an ad account or network calls.
    /// It "loads" in a second (unavailable while the computer is offline), and its ad is a full-screen overlay on its own
    /// canvas above the game's UI: "TEST AD", a countdown to the reward and CLOSE. Closing before the countdown ends
    /// earns nothing, like closing a real rewarded ad early.
    /// </summary>
    public sealed class SimulatedAds : AdsBase
    {
        const float LoadSeconds = 1f;
        const float AdSeconds = 5f;
        const int SortingOrder = 100; // the game's UI canvas is 10

        bool _initialized;
        float _loadLeft = -1f; // below 0 when not loading
        bool _loaded;
        bool _onScreen;
        float _adLeft;
        int _shownSeconds = -1;

        GameObject _overlay;
        Text _countdown;

        public override bool PrivacyOptionsRequired => false;

        protected override RewardedState State
        {
            get
            {
                if (Offline) return RewardedState.Unavailable;
                if (_loaded) return RewardedState.Ready;
                return _loadLeft >= 0f ? RewardedState.Loading : RewardedState.Unavailable;
            }
        }

        public override void Initialize()
        {
            if (_initialized || Disabled) return;
            _initialized = true;
            StartLoad();
        }

        public override void ShowPrivacyOptions(Action done) => done?.Invoke();

        protected override void Show()
        {
            _loaded = false;
            _onScreen = true;
            _adLeft = AdSeconds;
            _shownSeconds = -1;
            EnsureOverlay();
            _overlay.SetActive(true);
            RefreshCountdown();
        }

        protected override void OnUpdate(float unscaledDeltaTime)
        {
            if (_loadLeft >= 0f)
            {
                _loadLeft -= unscaledDeltaTime;
                if (_loadLeft < 0f)
                {
                    _loaded = !Disabled;
                    RaiseChanged();
                }
            }

            if (_onScreen)
            {
                _adLeft -= unscaledDeltaTime;
                RefreshCountdown();
            }
        }

        protected override void OnDisabled()
        {
            _loaded = false;
            _loadLeft = -1f;
        }

        void StartLoad()
        {
            if (Disabled) return;
            _loaded = false;
            _loadLeft = LoadSeconds;
            RaiseChanged();
        }

        void Close()
        {
            if (!_onScreen) return;
            _onScreen = false;
            _overlay.SetActive(false);
            Finish(_adLeft <= 0f ? RewardedOutcome.Earned : RewardedOutcome.Dismissed);
            StartLoad();
        }

        void RefreshCountdown()
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(_adLeft));
            if (seconds == _shownSeconds) return; // text changes once a second, not every frame
            _shownSeconds = seconds;
            _countdown.text = seconds > 0 ? "Reward in " + seconds : "Reward earned: close the ad to play";
        }

        void EnsureOverlay()
        {
            if (_overlay != null) return;

            var canvas = UiFactory.CreateCanvas(null, "Simulated Ad");
            canvas.sortingOrder = SortingOrder;
            _overlay = canvas.gameObject;

            var background = UiFactory.CreateRect(canvas.transform, "Background", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            background.raycastTarget = true; // like a real ad, nothing underneath reacts

            UiFactory.CreateText(canvas.transform, "Title", "TEST AD", 140, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.58f), new Vector2(1f, 0.72f));
            UiFactory.CreateText(canvas.transform, "Subtitle", "Simulated rewarded ad (Editor only)", 44, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.58f), UiTheme.MutedText);
            _countdown = UiFactory.CreateText(canvas.transform, "Countdown", string.Empty, 52, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.49f), UiTheme.Highlight);
            UiFactory.CreateButton(canvas.transform, "CLOSE", new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.28f),
                UiTheme.SecondaryButton, Close);
        }
    }
}
