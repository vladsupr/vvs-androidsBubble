using System;
using Game.Core.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// The ad offer that replaces a run once the day's free games are used up: a dim layer over the screen it was opened
    /// from (it swallows taps), and a panel with the explanation, WATCH AD &amp; PLAY, REMOVE ADS with the price and NOT NOW.
    /// The dim covers the whole screen, while the panel stays inside the safe area (<see cref="Content"/>).
    /// </summary>
    public sealed class AdOfferScreen : UiScreen
    {
        readonly Text _body;
        readonly Text _note;
        readonly Text _watchLabel;
        readonly Button _removeAds;
        readonly Text _removeAdsLabel;

        public AdOfferScreen(Transform canvas) : base(canvas, "Ad Offer")
        {
            var dim = UiFactory.CreateRect(Root, "Dim", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.04f, 0.12f, 0.6f);
            dim.raycastTarget = true; // swallows taps so the screen underneath doesn't react

            Content = UiFactory.CreateRect(Root, "Content", Vector2.zero, Vector2.one);

            var panel = UiFactory.CreateRect(Content, "Panel", new Vector2(0.05f, 0.21f), new Vector2(0.95f, 0.79f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = ProceduralSprites.CreateRoundedRect();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = UiTheme.Panel;

            UiFactory.CreateText(panel, "Title", MonetizationText.OfferTitle, 76, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.96f), UiTheme.Highlight);
            _body = UiFactory.CreateText(panel, "Body", string.Empty, 48, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.84f));
            _note = UiFactory.CreateText(panel, "Note", MonetizationText.WatchWholeAd, 44, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.62f), UiTheme.Warning);

            var watch = UiFactory.CreateButton(panel, MonetizationText.WatchAd, new Vector2(0.1f, 0.38f), new Vector2(0.9f, 0.52f),
                UiTheme.PrimaryButton, () => WatchAdClicked?.Invoke());
            _watchLabel = watch.GetComponentInChildren<Text>();

            _removeAds = UiFactory.CreateButton(panel, "REMOVE ADS", new Vector2(0.1f, 0.21f), new Vector2(0.9f, 0.35f),
                UiTheme.PurchaseButton, () => RemoveAdsClicked?.Invoke());
            _removeAdsLabel = _removeAds.GetComponentInChildren<Text>();

            UiFactory.CreateButton(panel, MonetizationText.NotNow, new Vector2(0.1f, 0.04f), new Vector2(0.9f, 0.18f),
                UiTheme.SecondaryButton, () => NotNowClicked?.Invoke());
        }

        public event Action WatchAdClicked;
        public event Action RemoveAdsClicked;
        public event Action NotNowClicked;

        /// <summary>Safe-area container for the panel; kept in sync by <see cref="UiRoot"/>.</summary>
        public RectTransform Content { get; }

        /// <param name="removeAdsLabel">"REMOVE ADS  $2.99", or null to hide the button.</param>
        public void Show(int freeRunsPerDay, string removeAdsLabel)
        {
            _body.text = MonetizationText.OfferBody(freeRunsPerDay);
            _note.gameObject.SetActive(false);
            ShowRoot();
            SetRemoveAds(removeAdsLabel);
            SetWaiting(false);
        }

        /// <summary>While an ad loads or shows, the button says so and the offer stops responding.</summary>
        public void SetWaiting(bool waiting)
        {
            _watchLabel.text = waiting ? MonetizationText.LoadingAd : MonetizationText.WatchAd;
            Interactable = !waiting;
        }

        /// <summary>The ad was closed before its reward: say that the whole ad must be watched.</summary>
        public void ShowWatchWholeAdNote() => _note.gameObject.SetActive(true);

        /// <param name="label">"REMOVE ADS  $2.99", or null to hide the button.</param>
        public void SetRemoveAds(string label)
        {
            _removeAds.gameObject.SetActive(label != null);
            if (label != null) UiFactory.SetSingleLine(_removeAdsLabel, label, 56);
        }
    }
}
