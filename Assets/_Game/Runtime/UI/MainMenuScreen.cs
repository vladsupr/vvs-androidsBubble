using System;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    public sealed class MainMenuScreen : UiScreen
    {
        readonly Text _best;
        readonly Text _freeGames;
        readonly Button _removeAds;
        readonly Text _removeAdsLabel;

        public MainMenuScreen(Transform parent) : base(parent, "Main Menu")
        {
            UiFactory.CreateText(Root, "Title", "VS TAP", 160, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.68f), new Vector2(1f, 0.82f));
            UiFactory.CreateText(Root, "Subtitle", "Tap the circles before they vanish", 44, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.68f), UiTheme.MutedText);
            _best = UiFactory.CreateText(Root, "Best", string.Empty, 52, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.54f), new Vector2(1f, 0.60f), UiTheme.Highlight);
            _freeGames = UiFactory.CreateText(Root, "Free Games", string.Empty, 44, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.485f), new Vector2(0.95f, 0.535f), UiTheme.MutedText);

            UiFactory.CreateButton(Root, "START", new Vector2(0.15f, 0.40f), new Vector2(0.85f, 0.48f),
                UiTheme.PrimaryButton, () => StartClicked?.Invoke());
            UiFactory.CreateButton(Root, "HIGH SCORES", new Vector2(0.15f, 0.29f), new Vector2(0.85f, 0.37f),
                UiTheme.SecondaryButton, () => HighScoresClicked?.Invoke());
            _removeAds = UiFactory.CreateButton(Root, "REMOVE ADS", new Vector2(0.15f, 0.18f), new Vector2(0.85f, 0.26f),
                UiTheme.PurchaseButton, () => RemoveAdsClicked?.Invoke());
            _removeAdsLabel = _removeAds.GetComponentInChildren<Text>();
            _removeAds.gameObject.SetActive(false); // until the store returns the product

            UiFactory.CreateCornerIconButton(Root, "Settings Button", ProceduralSprites.CreateGear(), 120f, 32f,
                () => SettingsClicked?.Invoke());
        }

        public event Action StartClicked;
        public event Action HighScoresClicked;
        public event Action RemoveAdsClicked;
        public event Action SettingsClicked;

        public void Show(int bestScore)
        {
            _best.text = bestScore > 0 ? $"BEST  {ScoreFormat.Format(bestScore)}" : string.Empty;
            ShowRoot();
        }

        /// <param name="freeGamesLine">"1 free game left today", or null once ads are removed.</param>
        /// <param name="removeAdsLabel">"REMOVE ADS  $2.99", or null to hide the button.</param>
        public void SetMonetization(string freeGamesLine, string removeAdsLabel)
        {
            _freeGames.text = freeGamesLine ?? string.Empty;
            _removeAds.gameObject.SetActive(removeAdsLabel != null);
            if (removeAdsLabel != null) UiFactory.SetSingleLine(_removeAdsLabel, removeAdsLabel, 56);
        }
    }
}
