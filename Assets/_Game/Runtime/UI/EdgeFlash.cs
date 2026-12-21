using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// A red glow around the edges of the whole screen, used when a life is lost. One image, created once; it fades in
    /// quickly and out slowly. Driven with scaled time, so it freezes while paused.
    /// </summary>
    public sealed class EdgeFlash
    {
        const float Duration = 0.45f;
        const float RiseFraction = 0.15f;     // share of the duration spent fading in
        const float GlowWidthMultiplier = 0.18f; // pixelsPerUnitMultiplier: smaller = wider glow on every side
        static readonly Color GlowColor = new Color(1f, 0.08f, 0.1f, 0.85f);

        readonly Image _image;
        float _age = Duration;

        public EdgeFlash(RectTransform layer)
        {
            _image = layer.gameObject.AddComponent<Image>();
            _image.sprite = ProceduralSprites.CreateEdgeGlow();
            _image.type = Image.Type.Sliced;
            _image.fillCenter = true;
            _image.pixelsPerUnitMultiplier = GlowWidthMultiplier;
            _image.raycastTarget = false;
            _image.enabled = false;
        }

        public void Play()
        {
            _age = 0f;
            _image.enabled = true;
            Apply();
        }

        public void Clear()
        {
            _age = Duration;
            _image.enabled = false;
        }

        public void Update(float dt)
        {
            if (_age >= Duration) return;
            _age += dt;
            if (_age >= Duration) _image.enabled = false;
            else Apply();
        }

        void Apply()
        {
            float t = _age / Duration;
            float strength = t < RiseFraction ? t / RiseFraction : 1f - Mathf.SmoothStep(0f, 1f, (t - RiseFraction) / (1f - RiseFraction));
            var color = GlowColor;
            color.a *= strength;
            _image.color = color;
        }
    }
}
