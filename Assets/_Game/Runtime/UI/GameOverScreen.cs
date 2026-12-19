using System;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    public sealed class GameOverScreen : UiScreen
    {
        readonly Text _score;
        readonly Text _rank;

        public GameOverScreen(Transform parent) : base(parent, "Game Over")
        {
            UiFactory.CreateText(Root, "Title", "GAME OVER", 110, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.68f), new Vector2(1f, 0.78f));
            _score = UiFactory.CreateText(Root, "Score", string.Empty, 150, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.57f), new Vector2(1f, 0.68f));
            _rank = UiFactory.CreateText(Root, "Rank", string.Empty, 52, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.51f), new Vector2(1f, 0.57f), UiTheme.Highlight);

            UiFactory.CreateButton(Root, "PLAY AGAIN", new Vector2(0.15f, 0.37f), new Vector2(0.85f, 0.45f),
                UiTheme.PrimaryButton, () => PlayAgainClicked?.Invoke());
            UiFactory.CreateButton(Root, "MAIN MENU", new Vector2(0.15f, 0.26f), new Vector2(0.85f, 0.34f),
                UiTheme.SecondaryButton, () => MainMenuClicked?.Invoke());
        }

        public event Action PlayAgainClicked;
        public event Action MainMenuClicked;

        /// <param name="rank">1-based leaderboard rank, or 0 if the score didn't make the table.</param>
        public void Show(int score, int rank)
        {
            _score.text = ScoreFormat.Format(score);
            _rank.text = rank == 1 ? "NEW BEST!" : rank > 1 ? $"#{rank} on the leaderboard" : string.Empty;
            ShowRoot();
        }
    }
}
