using System;
using Game.Core;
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

        /// <summary>Full sizes of the top band's text. They fit 5 digits or "999.9K" on 21:9 phones; longer text shrinks.</summary>
        const int ScoreFontSize = 48;
        const int BestFontSize = 40;

        /// <summary>
        /// A heart flies between the play area and the row of hearts: gold from a caught heart drop (a life gained),
        /// red from where a life was lost (the row's heart breaks when it arrives).
        /// </summary>
        const float FlyTime = 0.5f;
        const float FlySize = 60f;
        const float FlyArc = 160f; // reference pixels the flight bulges sideways
        static readonly Color GainFlyColor = new Color(1f, 0.82f, 0.25f);
        static readonly Color LossFlyColor = new Color(1f, 0.2f, 0.25f);

        readonly Text _score;
        readonly LivesHearts _lives;
        readonly LevelDisplay _level;
        readonly Text _best;
        readonly Image _flyer;
        RectTransform _flyTarget;
        Vector2 _flyStart;
        float _flyAge = FlyTime;
        bool _flyIsLoss;
        int _shownScore = -1, _shownBest = -1;

        public HudScreen(Transform parent) : base(parent, "HUD")
        {
            const float bottom = 1f - ReservedHeight;
            _score = UiFactory.CreateText(Root, "Score", string.Empty, ScoreFontSize, TextAnchor.MiddleLeft,
                new Vector2(0.17f, bottom), new Vector2(0.34f, 1f));
            // Wide enough for 5 hearts at full size on a 1080-wide screen; the row shrinks to fit anything narrower.
            _lives = new LivesHearts(UiFactory.CreateRect(Root, "Lives", new Vector2(0.34f, bottom), new Vector2(0.66f, 1f)));
            _level = new LevelDisplay(UiFactory.CreateRect(Root, "Level", new Vector2(0.2f, 0f), new Vector2(0.8f, LevelBandHeight)));
            _best = UiFactory.CreateText(Root, "Best", string.Empty, BestFontSize, TextAnchor.MiddleRight,
                new Vector2(0.66f, bottom), new Vector2(0.95f, 1f));

            var flyRect = UiFactory.CreateRect(Root, "Flying Heart", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            flyRect.sizeDelta = new Vector2(FlySize, FlySize);
            _flyer = flyRect.gameObject.AddComponent<Image>();
            _flyer.sprite = ProceduralSprites.CreateHeart();
            _flyer.color = GainFlyColor;
            _flyer.raycastTarget = false;
            _flyer.enabled = false;

            UiFactory.CreateCornerIconButton(Root, "Pause Button", ProceduralSprites.CreatePause(), PauseIconSize,
                PauseIconMargin, () => PauseClicked?.Invoke(), topLeft: true);
        }

        public event Action PauseClicked;

        public void Show() => ShowRoot();

        /// <summary>A new run: the row shows <paramref name="lives"/> whole hearts at once, with no gain animation.</summary>
        public void ResetLives(int lives)
        {
            _flyAge = FlyTime;
            _flyer.enabled = false;
            _lives.Reset(lives);
        }

        /// <summary>
        /// A life was gained by catching something at <paramref name="screenPoint"/>: a gold heart flies from there
        /// into the row, and the new heart pops in when it arrives.
        /// </summary>
        public void FlyHeartToLives(Vector2 screenPoint, int lives)
        {
            EndFlight();
            StartFlight(_lives.Gain(lives, FlyTime), screenPoint, false);
        }

        /// <summary>
        /// A life was lost at <paramref name="screenPoint"/>: a red heart flies from there to the heart of that life,
        /// which breaks when the flying heart arrives. <paramref name="lives"/> is the count left.
        /// </summary>
        public void FlyLostHeart(Vector2 screenPoint, int lives)
        {
            EndFlight();
            var target = _lives.Lose(lives, FlyTime);
            if (!StartFlight(target, screenPoint, true)) _lives.BreakPending();
        }

        bool StartFlight(RectTransform target, Vector2 screenPoint, bool isLoss)
        {
            _flyTarget = target;
            if (_flyTarget == null ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screenPoint, null, out _flyStart))
                return false;

            _flyIsLoss = isLoss;
            _flyer.color = isLoss ? LossFlyColor : GainFlyColor;
            _flyAge = 0f;
            _flyer.enabled = true;
            PlaceFlyer(0f);
            return true;
        }

        /// <summary>A new flight replaces the one in progress: a heart waiting for the old flight breaks now.</summary>
        void EndFlight()
        {
            if (_flyAge < FlyTime && _flyIsLoss) _lives.BreakPending();
            _flyAge = FlyTime;
            _flyer.enabled = false;
        }

        public void SetStats(int score, int level, int lives, int best)
        {
            // Only rebuild strings when values change (avoids per-frame GC on mobile).
            if (score != _shownScore) { _shownScore = score; UiFactory.SetSingleLine(_score, ScoreFormat.Format(score), ScoreFontSize); }
            _lives.Set(lives); // no-op unless the count changed
            _level.Set(level);  // no-op unless the level changed
            if (best != _shownBest) { _shownBest = best; UiFactory.SetSingleLine(_best, "BEST " + ScoreFormat.Format(best), BestFontSize); }
        }

        /// <summary>Animates the hearts (sway, breaking) and the level number (breaking, punch-in). Pass scaled delta time so they freeze while paused.</summary>
        public void Animate(float dt)
        {
            _lives.Update(dt);
            _level.Update(dt);

            if (_flyAge < FlyTime)
            {
                _flyAge += dt;
                if (_flyAge >= FlyTime) _flyer.enabled = false;
                else PlaceFlyer(_flyAge / FlyTime);
            }
        }

        void PlaceFlyer(float t)
        {
            // The target heart may still be sliding into place, so aim at where it is now.
            Vector2 end = Root.InverseTransformPoint(_flyTarget.position);
            float ease = t * t * (3f - 2f * t);
            Vector2 straight = Vector2.LerpUnclamped(_flyStart, end, ease);
            Vector2 across = end - _flyStart;
            Vector2 side = across.sqrMagnitude > 1f ? new Vector2(-across.y, across.x).normalized : Vector2.zero;
            if (side.x > 0f) side = -side; // always bulge to the left, so every flight has the same shape
            var rect = _flyer.rectTransform;
            rect.anchoredPosition = straight + side * (FlyArc * Mathf.Sin(t * Mathf.PI));
            rect.localScale = Vector3.one * Mathf.Lerp(1.4f, _flyTarget.localScale.x, ease);
            rect.localRotation = Quaternion.Euler(0f, 0f, 25f * Mathf.Sin(t * Mathf.PI * 2f));
        }
    }
}
