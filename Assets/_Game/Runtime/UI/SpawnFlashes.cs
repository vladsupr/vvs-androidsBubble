using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// Faint glow that blooms and fades where a new target appears. Pooled uGUI images on a layer drawn above
    /// the 3D scene but below the HUD and every screen, so a flash never covers the score or buttons.
    /// Advanced with scaled time, so flashes freeze while the game is paused.
    /// </summary>
    public sealed class SpawnFlashes
    {
        const float Duration = 0.4f;
        const float StartScale = 1.1f; // flash diameter relative to the target's diameter
        const float EndScale = 1.6f;
        const float PeakAlpha = 0.25f;
        const float WhiteTint = 0.6f;  // how far the target colour is lightened toward white

        sealed class Flash
        {
            public RectTransform Rect;
            public Image Image;
            public float Age;
            public float Diameter;
            public Color Color;
        }

        readonly RectTransform _layer;
        readonly Sprite _glow;
        readonly List<Flash> _live = new List<Flash>();
        readonly Stack<Flash> _free = new Stack<Flash>();

        public SpawnFlashes(RectTransform layer)
        {
            _layer = layer;
            _glow = ProceduralSprites.CreateGlow();
        }

        /// <param name="screenPosition">Centre of the new target, in screen pixels.</param>
        /// <param name="screenRadius">The target's radius on screen, in pixels.</param>
        public void Spawn(Vector2 screenPosition, float screenRadius, Color color)
        {
            // Overlay canvas: no camera. Convert pixels into canvas units via two points.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screenPosition, null, out var centre) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screenPosition + new Vector2(screenRadius, 0f), null, out var edge))
                return;

            var flash = Rent();
            flash.Age = 0f;
            flash.Diameter = Mathf.Abs(edge.x - centre.x) * 2f;
            flash.Color = Color.Lerp(color, Color.white, WhiteTint);
            flash.Rect.anchoredPosition = centre;
            Apply(flash, 0f);
            _live.Add(flash);
        }

        public void Update(float deltaTime)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var flash = _live[i];
                flash.Age += deltaTime;
                float t = flash.Age / Duration;
                if (t >= 1f)
                {
                    flash.Rect.gameObject.SetActive(false);
                    _live.RemoveAt(i);
                    _free.Push(flash);
                    continue;
                }

                Apply(flash, t);
            }
        }

        /// <summary>Removes every flash at once (e.g. when leaving a run).</summary>
        public void Clear()
        {
            foreach (var flash in _live)
            {
                flash.Rect.gameObject.SetActive(false);
                _free.Push(flash);
            }
            _live.Clear();
        }

        static void Apply(Flash flash, float t)
        {
            float easeOut = 1f - (1f - t) * (1f - t);
            float size = flash.Diameter * Mathf.Lerp(StartScale, EndScale, easeOut);
            flash.Rect.sizeDelta = new Vector2(size, size);

            var color = flash.Color;
            color.a = PeakAlpha * (1f - easeOut);
            flash.Image.color = color;
        }

        Flash Rent()
        {
            if (_free.Count > 0)
            {
                var pooled = _free.Pop();
                pooled.Rect.gameObject.SetActive(true);
                return pooled;
            }

            var rect = UiFactory.CreateRect(_layer, "Flash", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _glow;
            image.raycastTarget = false;
            return new Flash { Rect = rect, Image = image };
        }
    }
}
