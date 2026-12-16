using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>In-game stats band at the top of the safe area, with the pause button in its left corner.</summary>
    public sealed class HudScreen : UiScreen
    {
        /// <summary>Fraction of the safe area height reserved for this band (kept free of targets).</summary>
        public const float ReservedHeight = 0.1f;

        /// <summary>Pause / resume icon size and corner margin, in reference pixels (shared with the pause overlay).</summary>
        public const float PauseIconSize = 104f;
        public const float PauseIconMargin = 44f;

        readonly Text _score;
        readonly Text _lives;
        readonly Text _best;
        int _shownScore = -1, _shownLives = -1, _shownBest = -1;

        public HudScreen(Transform parent) : base(parent, "HUD")
        {
            const float bottom = 1f - ReservedHeight;
            _score = UiFactory.CreateText(Root, "Score", string.Empty, 64, TextAnchor.MiddleLeft,
                new Vector2(0.17f, bottom), new Vector2(0.4f, 1f));
            _lives = UiFactory.CreateText(Root, "Lives", string.Empty, 48, TextAnchor.MiddleCenter,
                new Vector2(0.4f, bottom), new Vector2(0.6f, 1f));
            _best = UiFactory.CreateText(Root, "Best", string.Empty, 44, TextAnchor.MiddleRight,
                new Vector2(0.6f, bottom), new Vector2(0.95f, 1f));

            UiFactory.CreateCornerIconButton(Root, "Pause Button", ProceduralSprites.CreatePause(), PauseIconSize,
                PauseIconMargin, () => PauseClicked?.Invoke(), topLeft: true);
        }

        public event Action PauseClicked;

        public void Show() => ShowRoot();

        public void SetStats(int score, int lives, int best)
        {
            // Only rebuild strings when values change (avoids per-frame GC on mobile).
            if (score != _shownScore) { _shownScore = score; _score.text = score.ToString(); }
            if (lives != _shownLives) { _shownLives = lives; _lives.text = new string('●', Mathf.Max(0, lives)); }
            if (best != _shownBest) { _shownBest = best; _best.text = "BEST " + best; }
        }
    }
}
