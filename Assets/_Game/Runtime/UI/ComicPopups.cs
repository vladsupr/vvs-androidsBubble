using System.Collections.Generic;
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
            public Vector2 Start;
            public float Age;
            public float Tilt;
            public Color Color;
            public float Scale;
        }

        readonly RectTransform _layer;
        readonly List<Popup> _live = new List<Popup>();
        readonly Stack<Popup> _free = new Stack<Popup>();

        public ComicPopups(RectTransform layer) => _layer = layer;

        /// <param name="scale">Size relative to the full-size word (1 = "MISS!"; pop words use a smaller scale).</param>
        public void Spawn(Vector2 screenPosition, string word, Color color, float scale = 1f)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screenPosition, null, out var local))
                return;

            var p = Rent();
            p.Start = local;
            p.Age = 0f;
            p.Tilt = Random.Range(-18f, 18f);
            p.Color = Color.Lerp(color, Color.white, 0.25f);
            p.Text.text = word;
            p.Scale = scale;
            p.Text.fontSize = Mathf.RoundToInt(BaseFontSize * scale);
            p.Outline.effectDistance = new Vector2(BaseOutline, -BaseOutline) * Mathf.Max(0.5f, scale);
            Apply(p, 0f);
            _live.Add(p);
        }

        public void Update(float deltaTime)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += deltaTime;
                float t = p.Age / Duration;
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
            float punch = t < 0.18f
                ? Mathf.Lerp(0.2f, 1.3f, t / 0.18f)
                : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.18f) / 0.2f));
            float alpha = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;

            p.Rect.anchoredPosition = p.Start + new Vector2(0f, BaseRise * p.Scale * t);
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

            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(5f, -5f);

            return new Popup { Rect = rect, Text = text, Outline = outline };
        }
    }
}
