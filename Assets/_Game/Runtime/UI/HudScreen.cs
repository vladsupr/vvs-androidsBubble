using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>In-game stats band at the top of the safe area (pause button in its left corner) and the level band at the bottom.</summary>
    public sealed class HudScreen : UiScreen
    {
        /// <summary>Fraction of the safe area height reserved for this band (kept free of targets).</summary>
        public const float ReservedHeight = 0.1f;

        /// <summary>Fraction of the safe area height reserved at the bottom for the level (kept free of targets).</summary>
        public const float LevelBandHeight = 0.07f;

        /// <summary>Pause / resume icon size and corner margin, in reference pixels (shared with the pause overlay).</summary>
        public const float PauseIconSize = 104f;
        public const float PauseIconMargin = 44f;

        readonly Text _score;
        readonly LivesHearts _lives;
        readonly LevelDisplay _level;
        readonly Text _best;
        int _shownScore = -1, _shownBest = -1;

        public HudScreen(Transform parent) : base(parent, "HUD")
        {
            const float bottom = 1f - ReservedHeight;
            _score = UiFactory.CreateText(Root, "Score", string.Empty, 64, TextAnchor.MiddleLeft,
                new Vector2(0.17f, bottom), new Vector2(0.4f, 1f));
            _lives = new LivesHearts(UiFactory.CreateRect(Root, "Lives", new Vector2(0.4f, bottom), new Vector2(0.6f, 1f)));
            _level = new LevelDisplay(UiFactory.CreateRect(Root, "Level", new Vector2(0.2f, 0f), new Vector2(0.8f, LevelBandHeight)));
            _best = UiFactory.CreateText(Root, "Best", string.Empty, 44, TextAnchor.MiddleRight,
                new Vector2(0.6f, bottom), new Vector2(0.95f, 1f));

            UiFactory.CreateCornerIconButton(Root, "Pause Button", ProceduralSprites.CreatePause(), PauseIconSize,
                PauseIconMargin, () => PauseClicked?.Invoke(), topLeft: true);
        }

        public event Action PauseClicked;

        public void Show() => ShowRoot();

        public void SetStats(int score, int level, int lives, int best)
        {
            // Only rebuild strings when values change (avoids per-frame GC on mobile).
            if (score != _shownScore) { _shownScore = score; _score.text = score.ToString(); }
            _lives.Set(lives); // no-op unless the count changed
            _level.Set(level);  // no-op unless the level changed
            if (best != _shownBest) { _shownBest = best; _best.text = "BEST " + best; }
        }

        /// <summary>Animates the hearts (sway, breaking) and the level number (breaking, punch-in). Pass scaled delta time so they freeze while paused.</summary>
        public void Animate(float dt)
        {
            _lives.Update(dt);
            _level.Update(dt);
        }
    }
}
