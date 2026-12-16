using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// The level in the bottom band: a "LEVEL" caption followed by a big number, centred as a group. On level-up the old number pulses, cracks in
    /// two (two clipped copies of the text), and the halves tumble apart with a few shards and fade, while the new
    /// number punches in. Same motion as the breaking hearts. Scaled time, so it freezes while paused; strings are
    /// only built when the level changes.
    /// </summary>
    public sealed class LevelDisplay
    {
        const int NumberFontSize = 68;
        const int CaptionFontSize = 40;
        const float CaptionGap = 16f;   // between "LEVEL" and the number
        const float CrackTime = 0.14f;  // pulse and flash before the number splits
        const float FallTime = 0.8f;    // halves tumble and fade
        const float PunchTime = 0.35f;  // new number scales in
        const float Gravity = 900f;
        const int ShardCount = 6;
        const float ShardSize = 12f;

        static readonly Color NumberColor = UiTheme.Highlight;
        static readonly Color FlashColor = Color.white;

        readonly Text _caption, _number, _left, _right;
        readonly Image[] _shards = new Image[ShardCount];
        readonly Vector2[] _shardVelocity = new Vector2[ShardCount];
        int _shown = -1;
        float _breakAge = -1f; // >= 0 while the old number breaks
        float _punchAge = -1f; // >= 0 while the new number punches in
        string _pending;       // new number text, shown once the old one cracks
        Vector2 _numberHome;   // where the current number sits (depends on its width)
        Vector2 _halvesHome;   // where the breaking old number sat

        public LevelDisplay(RectTransform container)
        {
            _caption = CreateLabel(container, "Caption", "LEVEL", CaptionFontSize, Color.white, TextAnchor.MiddleRight, null);
            _caption.rectTransform.pivot = new Vector2(1f, 0.5f);
            _left = CreateLabel(container, "Old Left Half", string.Empty, NumberFontSize, NumberColor, TextAnchor.MiddleCenter, true);
            _right = CreateLabel(container, "Old Right Half", string.Empty, NumberFontSize, NumberColor, TextAnchor.MiddleCenter, false);
            _number = CreateLabel(container, "Number", string.Empty, NumberFontSize, NumberColor, TextAnchor.MiddleCenter, null);

            var dot = ProceduralSprites.CreateCircle(32);
            for (int i = 0; i < ShardCount; i++)
            {
                var rect = UiFactory.CreateRect(container, "Shard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                rect.sizeDelta = new Vector2(ShardSize, ShardSize);
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = dot;
                image.color = NumberColor;
                image.raycastTarget = false;
                _shards[i] = image;
            }

            SetPiecesVisible(false);
        }

        /// <summary>Shows <paramref name="level"/>. Going up breaks the old number; anything else (a new run) shows it at once.</summary>
        public void Set(int level)
        {
            if (level == _shown) return;

            if (_shown > 0 && level > _shown)
            {
                string old = _shown.ToString();
                _left.text = old;
                _right.text = old;
                _number.text = old; // the old number pulses first, then is replaced
                Layout();
                _halvesHome = _numberHome;
                _breakAge = 0f;
                _punchAge = -1f;
                SetPiecesVisible(false);
                _pending = level.ToString();
            }
            else
            {
                _breakAge = -1f;
                _punchAge = -1f;
                SetPiecesVisible(false);
                _number.text = level.ToString();
                Layout();
                ResetNumber();
                _pending = null;
            }

            _shown = level;
        }

        public void Update(float dt)
        {
            if (_breakAge >= 0f) AnimateBreak(dt);
            if (_punchAge >= 0f) AnimatePunch(dt);
        }

        void AnimateBreak(float dt)
        {
            _breakAge += dt;
            float age = _breakAge;
            var number = _number.rectTransform;

            // 1. Pulse, flash and tremble.
            if (age < CrackTime)
            {
                float k = age / CrackTime;
                number.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
                number.anchoredPosition = _numberHome + new Vector2(Mathf.Sin(age * 140f) * 4f, 0f);
                _number.color = Color.Lerp(NumberColor, FlashColor, k);
                return;
            }

            // 2. Crack: the halves take over, the new number starts punching in.
            if (_pending != null)
            {
                SetPiecesVisible(true);
                for (int i = 0; i < ShardCount; i++)
                    _shardVelocity[i] = Random.insideUnitCircle.normalized * Random.Range(120f, 260f) + new Vector2(0f, 120f);
                _number.text = _pending;
                _pending = null;
                Layout();
                ResetNumber();
                _punchAge = 0f;
            }

            // 3. The halves fall apart, spinning outwards, and fade.
            float t = age - CrackTime;
            if (t >= FallTime)
            {
                _breakAge = -1f;
                SetPiecesVisible(false);
                return;
            }

            float fall = 140f * t - 0.5f * Gravity * t * t;
            float spread = 6f + 110f * t;
            float spin = 170f * t;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (t - FallTime * 0.35f) / (FallTime * 0.65f));
            var color = new Color(NumberColor.r, NumberColor.g, NumberColor.b, fade);
            Place(_left.rectTransform, _halvesHome + new Vector2(-spread, fall), spin);
            Place(_right.rectTransform, _halvesHome + new Vector2(spread, fall), -spin);
            _left.color = color;
            _right.color = color;

            float shardFade = Mathf.Clamp01(1f - t / (FallTime * 0.6f));
            var shardColor = new Color(NumberColor.r, NumberColor.g, NumberColor.b, shardFade);
            for (int i = 0; i < ShardCount; i++)
            {
                var v = _shardVelocity[i];
                Place(_shards[i].rectTransform, _halvesHome + new Vector2(v.x * t, v.y * t - 0.5f * Gravity * t * t), 0f);
                _shards[i].rectTransform.localScale = Vector3.one * (0.4f + 0.6f * shardFade);
                _shards[i].color = shardColor;
            }
        }

        void AnimatePunch(float dt)
        {
            _punchAge += dt;
            float k = Mathf.Clamp01(_punchAge / PunchTime);
            // 1.7 -> 1 with a slight overshoot below 1 before settling (ease-out-back on the shrink).
            const float s = 1.70158f;
            float u = k - 1f;
            float back = 1f + (s + 1f) * u * u * u + s * u * u; // 0 -> 1, overshooting past 1
            _number.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.7f, 1f, back);
            _number.color = new Color(NumberColor.r, NumberColor.g, NumberColor.b, Mathf.Clamp01(k * 3f));
            if (k >= 1f)
            {
                _punchAge = -1f;
                ResetNumber();
            }
        }

        void ResetNumber()
        {
            var rect = _number.rectTransform;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = _numberHome;
            _number.color = NumberColor;
        }

        void SetPiecesVisible(bool visible)
        {
            _left.enabled = visible;
            _right.enabled = visible;
            for (int i = 0; i < ShardCount; i++) _shards[i].enabled = visible;
            if (!visible) return;

            Place(_left.rectTransform, _halvesHome, 0f);
            Place(_right.rectTransform, _halvesHome, 0f);
            _left.color = NumberColor;
            _right.color = NumberColor;
        }

        static void Place(RectTransform rect, Vector2 position, float angle)
        {
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>
        /// Centres "LEVEL" + gap + number as one group. The number keeps its own centred rect (so the crack line runs
        /// through its middle) and moves as its width changes. Runs only when the number changes.
        /// </summary>
        void Layout()
        {
            float captionWidth = _caption.preferredWidth;
            float numberWidth = _number.preferredWidth;
            float left = -(captionWidth + CaptionGap + numberWidth) * 0.5f;
            _caption.rectTransform.anchoredPosition = new Vector2(left + captionWidth, 0f);
            _numberHome = new Vector2(left + captionWidth + CaptionGap + numberWidth * 0.5f, 0f);
        }

        /// <summary>Bold label with an outline; <paramref name="keepLeft"/> null = whole, otherwise clipped to that half.</summary>
        static Text CreateLabel(RectTransform parent, string name, string value, int fontSize, Color color,
            TextAnchor alignment, bool? keepLeft)
        {
            var rect = UiFactory.CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rect.sizeDelta = new Vector2(240f, 100f);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = UiFactory.GetFont();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;

            // The clip must run before the outline, which turns glyph quads into triangle lists.
            if (keepLeft.HasValue)
            {
                var clip = rect.gameObject.AddComponent<TextClip>();
                clip.KeepLeft = keepLeft.Value;
                clip.Cut = 0f; // the text is centred on its rect, so x = 0 splits it down the middle
            }

            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.08f, 0.02f, 0.75f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }
    }
}
