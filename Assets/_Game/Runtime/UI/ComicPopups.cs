using System.Collections.Generic;
using Game.Runtime.Accolades;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>Comic-book words ("BONK!", "SPLAT!") that punch in, float up and fade.</summary>
    public sealed class ComicPopups
    {
        const float Duration = 0.75f;
        const int BaseFontSize = 96;
        const float BaseRise = 140f;
        const float BaseOutline = 5f;

        sealed class Popup
        {
            public RectTransform Rect;
            public Text Text;
            public Outline Outline;
            public TextFx Fx;
            public Vector2 Start;
            public float Age;
            public float Duration;
            public float Tilt;
            public Color Color;
            public float Scale;
        }

        readonly RectTransform _layer;
        readonly List<Popup> _live = new List<Popup>();
        readonly Stack<Popup> _free = new Stack<Popup>();

        public ComicPopups(RectTransform layer) => _layer = layer;

        /// <param name="scale">Size relative to the full-size word (1 = "MISS!"; pop words use a smaller scale).</param>
        /// <param name="duration">Seconds on screen (default 0.75).</param>
        /// <param name="fiery">Flame gradient, yellow at the top to red at the bottom, instead of a flat colour.</param>
        public void Spawn(Vector2 screenPosition, string word, Color color, float scale = 1f, float duration = Duration, bool fiery = false)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screenPosition, null, out var local))
                return;

            var p = Rent();
            p.Start = local;
            p.Age = 0f;
            p.Duration = Mathf.Max(0.1f, duration);
            p.Tilt = duration > Duration ? Random.Range(-6f, 6f) : Random.Range(-18f, 18f);
            p.Color = fiery ? Color.white : Color.Lerp(color, Color.white, 0.25f);
            p.Fx.Top = fiery ? new Color(1f, 0.95f, 0.35f) : Color.white;
            p.Fx.Bottom = fiery ? new Color(1f, 0.15f, 0.02f) : Color.white;
            p.Text.text = word;
            p.Scale = scale;
            p.Text.fontSize = Mathf.RoundToInt(BaseFontSize * scale);
            p.Outline.effectDistance = new Vector2(BaseOutline, -BaseOutline) * Mathf.Max(0.5f, scale);
            p.Text.SetVerticesDirty();
            Apply(p, 0f);
            _live.Add(p);
        }

        /// <summary>Removes every popup at once (leaving a run).</summary>
        public void Clear()
        {
            foreach (var p in _live)
            {
                p.Rect.gameObject.SetActive(false);
                _free.Push(p);
            }
            _live.Clear();
        }

        public void Update(float deltaTime)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += deltaTime;
                float t = p.Age / p.Duration;
                if (t >= 1f)
                {
                    p.Rect.gameObject.SetActive(false);
                    _free.Push(p);
                    _live.RemoveAt(i);
                    continue;
                }
                Apply(p, t);
            }
        }

        static void Apply(Popup p, float t)
        {
            // Timings in seconds for the punch-in, so long popups punch as fast as short ones.
            float seconds = t * p.Duration;
            float punchIn = 0.18f * Duration, settle = 0.2f * Duration;
            float punch = seconds < punchIn
                ? Mathf.Lerp(0.2f, 1.3f, seconds / punchIn)
                : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((seconds - punchIn) / settle));
            float fadeStart = p.Duration - 0.35f * Duration;
            float alpha = seconds < fadeStart ? 1f : 1f - (seconds - fadeStart) / (0.35f * Duration);

            // Long popups (banner-like phrases) rise only as far as normal ones.
            float rise = BaseRise * p.Scale * (p.Duration > Duration ? t * Duration / p.Duration : t);
            p.Rect.anchoredPosition = p.Start + new Vector2(0f, rise);
            p.Rect.localScale = Vector3.one * punch;
            p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Tilt * (1f - 0.5f * t));

            var c = p.Color;
            c.a = alpha;
            p.Text.color = c;
            p.Outline.effectColor = new Color(0f, 0f, 0f, alpha);
        }

        Popup Rent()
        {
            if (_free.Count > 0)
            {
                var pooled = _free.Pop();
                pooled.Rect.gameObject.SetActive(true);
                return pooled;
            }

            var center = new Vector2(0.5f, 0.5f);
            var text = UiFactory.CreateText(_layer, "Popup", string.Empty, BaseFontSize, TextAnchor.MiddleCenter, center, center);
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var rect = text.rectTransform;
            rect.sizeDelta = new Vector2(600f, 200f);

            // TextFx before Outline, so the outline copies the coloured glyphs (white = no change).
            var fx = text.gameObject.AddComponent<TextFx>();
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(5f, -5f);

            return new Popup { Rect = rect, Text = text, Outline = outline, Fx = fx };
        }
    }
}
