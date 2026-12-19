using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    public sealed class HighScoresScreen : UiScreen
    {
        const float ListTop = 0.82f;
        const float ListBottom = 0.20f;

        readonly Text[] _ranks = new Text[HighScoreService.Capacity];
        readonly Text[] _scores = new Text[HighScoreService.Capacity];
        readonly Text _empty;

        public HighScoresScreen(Transform parent) : base(parent, "High Scores")
        {
            UiFactory.CreateText(Root, "Title", "HIGH SCORES", 96, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.85f), new Vector2(1f, 0.95f));

            float rowHeight = (ListTop - ListBottom) / HighScoreService.Capacity;
            for (int i = 0; i < HighScoreService.Capacity; i++)
            {
                float top = ListTop - i * rowHeight;
                float bottom = top - rowHeight;
                _ranks[i] = UiFactory.CreateText(Root, $"Rank {i + 1}", $"{i + 1}.", 56, TextAnchor.MiddleLeft,
                    new Vector2(0.2f, bottom), new Vector2(0.5f, top));
                _scores[i] = UiFactory.CreateText(Root, $"Score {i + 1}", string.Empty, 56, TextAnchor.MiddleRight,
                    new Vector2(0.5f, bottom), new Vector2(0.8f, top));
            }

            _empty = UiFactory.CreateText(Root, "Empty", "No scores yet.\nGo pop some circles!", 52,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.4f), new Vector2(1f, 0.6f), UiTheme.MutedText);

            UiFactory.CreateButton(Root, "BACK", new Vector2(0.15f, 0.06f), new Vector2(0.85f, 0.14f),
                UiTheme.SecondaryButton, () => BackClicked?.Invoke());
        }

        public event Action BackClicked;

        /// <param name="highlightRank">1-based rank to highlight (the latest run), or 0 for none.</param>
        public void Show(IReadOnlyList<int> scores, int highlightRank)
        {
            bool hasScores = scores.Count > 0;
            _empty.enabled = !hasScores;

            for (int i = 0; i < HighScoreService.Capacity; i++)
            {
                bool hasEntry = i < scores.Count;
                Color color = i + 1 == highlightRank ? UiTheme.Highlight : hasEntry ? UiTheme.Text : UiTheme.MutedText;

                _ranks[i].enabled = hasScores;
                _scores[i].enabled = hasScores;
                _scores[i].text = hasEntry ? ScoreFormat.Format(scores[i]) : "-";
                _ranks[i].color = color;
                _scores[i].color = color;
            }

            ShowRoot();
        }
    }
}
