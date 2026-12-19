using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.UI
{
    public sealed class MainMenuScreen : UiScreen
    {
        readonly UnityEngine.UI.Text _best;

        public MainMenuScreen(Transform parent) : base(parent, "Main Menu")
        {
            UiFactory.CreateText(Root, "Title", "VS TAP", 160, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.68f), new Vector2(1f, 0.82f));
            UiFactory.CreateText(Root, "Subtitle", "Tap the circles before they vanish", 44, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.68f), UiTheme.MutedText);
            _best = UiFactory.CreateText(Root, "Best", string.Empty, 52, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.54f), new Vector2(1f, 0.60f), UiTheme.Highlight);

            UiFactory.CreateButton(Root, "START", new Vector2(0.15f, 0.40f), new Vector2(0.85f, 0.48f),
                UiTheme.PrimaryButton, () => StartClicked?.Invoke());
            UiFactory.CreateButton(Root, "HIGH SCORES", new Vector2(0.15f, 0.29f), new Vector2(0.85f, 0.37f),
                UiTheme.SecondaryButton, () => HighScoresClicked?.Invoke());

            UiFactory.CreateCornerIconButton(Root, "Settings Button", ProceduralSprites.CreateGear(), 120f, 32f,
                () => SettingsClicked?.Invoke());
        }

        public event Action StartClicked;
        public event Action HighScoresClicked;
        public event Action SettingsClicked;

        public void Show(int bestScore)
        {
            _best.text = bestScore > 0 ? $"BEST  {ScoreFormat.Format(bestScore)}" : string.Empty;
            ShowRoot();
        }
    }
}
