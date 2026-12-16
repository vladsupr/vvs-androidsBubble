using System;
using Game.Core;
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Game.Runtime.Accolades
{
    /// <summary>
    /// Shows accolade phrases with their per-tier effect on a canvas that sits BEHIND the bubbles (between the play
    /// plane and the clouds). Opaque bubbles are drawn first and occlude it through the depth test, so a phrase can
    /// never hide a bubble, and the canvas has no raycaster, so it never blocks a tap.
    /// Driven with scaled time: it freezes while the game is paused.
    /// </summary>
    public sealed class AccoladePresenter
    {
        /// <summary>Camera distance of the layer: behind the play plane (~22) and in front of the nearest clouds (~28).</summary>
        const float LayerDistance = 25f;

        const int MaxRings = 4;
        const int MaxConfetti = 80;
        const int MaxSparkles = 30;
        const float FadeOutFraction = 0.2f;
        const float ShakeDuration = 0.4f;

        sealed class Piece
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Spin;
            public float Phase;
            public float Size;
            public Color Color;
        }

        readonly AccoladeStyle[] _styles;
        readonly Action<float, float> _shake;
        readonly Canvas _canvas;

        readonly RectTransform _textRect;
        readonly Text _text;
        readonly TextFx _textFx;
        readonly Outline _outline;
        readonly CanvasGroup _textGroup;

        readonly Image _flash;
        readonly RectTransform _rays;
        readonly Image _raysImage;
        readonly Piece[] _rings = new Piece[MaxRings];
        readonly Piece[] _confetti = new Piece[MaxConfetti];
        readonly Piece[] _sparkles = new Piece[MaxSparkles];

        AccoladeStyle _style;
        float _age;
        bool _active;
        bool _shaken;
        int _confettiCount;
        int _sparkleCount;

        /// <param name="shake">Camera shake (strength, duration), used by the top tiers.</param>
        public AccoladePresenter(Transform parent, Camera camera, Action<float, float> shake)
        {
            _styles = AccoladeStyle.CreateLadder();
            _shake = shake;

            var go = new GameObject("Accolade Layer", typeof(Canvas), typeof(CanvasScaler)); // no GraphicRaycaster
            go.transform.SetParent(parent, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = camera;
            _canvas.planeDistance = LayerDistance;
            _canvas.sortingOrder = -50; // after the sky canvas (-100); depth keeps it behind bubbles
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)go.transform;

            // Back to front: flash, rays, rings, sparkles, confetti, text.
            _flash = CreateImage(root, "Flash", null);
            UiFactory.Stretch(_flash.rectTransform, Vector2.zero, Vector2.one);

            var center = UiFactory.CreateRect(root, "Center", new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f));

            _raysImage = CreateImage(center, "Rays", ProceduralSprites.CreateRays());
            _rays = _raysImage.rectTransform;
            _rays.sizeDelta = new Vector2(1500f, 1500f);

            var ring = ProceduralSprites.CreateRing();
            for (int i = 0; i < MaxRings; i++) _rings[i] = CreatePiece(center, "Ring", ring);

            var sparkle = ProceduralSprites.CreateSparkle();
            for (int i = 0; i < MaxSparkles; i++) _sparkles[i] = CreatePiece(center, "Sparkle", sparkle);

            var dot = ProceduralSprites.CreateCircle();
            for (int i = 0; i < MaxConfetti; i++) _confetti[i] = CreatePiece(center, "Confetti", i % 2 == 0 ? dot : null);

            _textRect = UiFactory.CreateRect(center, "Phrase", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _textRect.sizeDelta = new Vector2(980f, 300f);
            _textGroup = _textRect.gameObject.AddComponent<CanvasGroup>();
            _text = _textRect.gameObject.AddComponent<Text>();
            _text.font = UiFactory.GetFont();
            _text.alignment = TextAnchor.MiddleCenter;
            _text.fontStyle = FontStyle.Bold;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _text.resizeTextForBestFit = true;
            _text.resizeTextMinSize = 50;
            _text.raycastTarget = false;
            _textFx = _textRect.gameObject.AddComponent<TextFx>();    // before Outline: see TextFx
            _outline = _textRect.gameObject.AddComponent<Outline>();
            _outline.effectDistance = new Vector2(5f, -5f);

            Clear();
        }

        /// <summary>Plays the effect for <paramref name="tier"/>, replacing whatever is showing.</summary>
        public void Show(AccoladeTier tier)
        {
            _style = _styles[Mathf.Clamp(tier.Rank, 0, _styles.Length - 1)];
            _age = 0f;
            _active = true;
            _shaken = _style.Shake <= 0f;
            _canvas.enabled = true;

            _text.text = tier.Phrase;
            _text.resizeTextMaxSize = _style.MaxFontSize;
            _text.fontSize = _style.MaxFontSize;
            _text.color = Color.white;
            _textFx.Top = _style.Top;
            _textFx.Bottom = _style.Bottom;
            _textFx.Rainbow = _style.Rainbow;
            _textFx.Wave = _style.LetterWave;
            _textFx.Time = 0f;
            _outline.effectColor = _style.Outline;
            _text.SetVerticesDirty();

            _flash.color = Color.clear;
            _raysImage.enabled = _style.Rays;

            for (int i = 0; i < MaxRings; i++)
            {
                _rings[i].Image.enabled = i < _style.Rings;
                _rings[i].Phase = i * 0.12f; // stagger
                _rings[i].Color = _style.RingColor;
            }

            _confettiCount = Mathf.Min(_style.Confetti, MaxConfetti);
            for (int i = 0; i < MaxConfetti; i++)
            {
                var p = _confetti[i];
                bool on = i < _confettiCount;
                p.Image.enabled = on;
                if (!on) continue;
                float angle = Random.Range(15f, 165f) * Mathf.Deg2Rad; // mostly upward
                float speed = Random.Range(700f, 1500f);
                p.Position = Vector2.zero;
                p.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.Rotation = Random.Range(0f, 360f);
                p.Spin = Random.Range(-540f, 540f);
                p.Size = Random.Range(18f, 34f);
                p.Color = Color.HSVToRGB(Random.value, 0.7f, 1f);
            }

            _sparkleCount = Mathf.Min(_style.Sparkles, MaxSparkles);
            for (int i = 0; i < MaxSparkles; i++)
            {
                var p = _sparkles[i];
                bool on = i < _sparkleCount;
                p.Image.enabled = on;
                if (!on) continue;
                p.Position = new Vector2(Random.Range(-480f, 480f), Random.Range(-260f, 260f));
                p.Phase = Random.Range(0f, Mathf.PI * 2f);
                p.Spin = Random.Range(3f, 7f);   // twinkle speed
                p.Size = Random.Range(30f, 80f);
                p.Color = Color.Lerp(Color.white, _style.Top, 0.4f);
            }

            Apply();
        }

        /// <summary>Advance with scaled time, so everything freezes while the game is paused.</summary>
        public void Update(float deltaTime)
        {
            if (!_active || deltaTime <= 0f) return;

            _age += deltaTime;
            if (_age >= _style.Duration)
            {
                Clear();
                return;
            }

            for (int i = 0; i < _confettiCount; i++)
            {
                var p = _confetti[i];
                p.Velocity.y -= 1800f * deltaTime;   // gravity
                p.Velocity *= 1f - 0.9f * deltaTime; // air drag
                p.Position += p.Velocity * deltaTime;
                p.Rotation += p.Spin * deltaTime;
            }

            if (!_shaken && _age >= ShakeDelay())
            {
                _shaken = true;
                _shake?.Invoke(_style.Shake, ShakeDuration);
            }

            Apply();
        }

        public void Clear()
        {
            _active = false;
            _canvas.enabled = false;
        }

        // ---- Per-frame layout ----------------------------------------------------------------------------

        void Apply()
        {
            float t = _age / _style.Duration;
            float fade = t < 1f - FadeOutFraction ? 1f : Mathf.Clamp01((1f - t) / FadeOutFraction);

            ApplyText(t, fade);

            // Brief flash behind the bubbles.
            if (_style.SkyFlash > 0f)
            {
                var c = _style.SkyFlashColor;
                c.a = _style.SkyFlash * Mathf.Clamp01(1f - _age / 0.4f);
                _flash.color = c;
            }

            if (_style.Rays)
            {
                float grow = EaseOutBack(Mathf.Clamp01(_age / 0.3f));
                _rays.localScale = Vector3.one * grow;
                _rays.localRotation = Quaternion.Euler(0f, 0f, -_age * 35f);
                var c = _style.RayColor;
                c.a = 0.45f * fade;
                _raysImage.color = c;
            }

            for (int i = 0; i < _style.Rings && i < MaxRings; i++)
            {
                var p = _rings[i];
                float local = Mathf.Clamp01((_age - p.Phase) / 0.7f);
                float size = Mathf.Lerp(200f, 1600f, 1f - (1f - local) * (1f - local));
                p.Rect.sizeDelta = new Vector2(size, size);
                var c = p.Color;
                c.a = local <= 0f || local >= 1f ? 0f : 0.75f * (1f - local);
                p.Image.color = c;
            }

            for (int i = 0; i < _sparkleCount; i++)
            {
                var p = _sparkles[i];
                float twinkle = Mathf.Sin(p.Phase + _age * p.Spin);
                float scale = Mathf.Clamp01(_age / 0.2f) * (0.6f + 0.4f * twinkle * twinkle);
                p.Rect.anchoredPosition = p.Position;
                p.Rect.sizeDelta = new Vector2(p.Size * scale, p.Size * scale);
                var c = p.Color;
                c.a = fade * (0.4f + 0.6f * twinkle * twinkle);
                p.Image.color = c;
            }

            for (int i = 0; i < _confettiCount; i++)
            {
                var p = _confetti[i];
                p.Rect.anchoredPosition = p.Position;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                p.Rect.sizeDelta = new Vector2(p.Size, p.Size * 0.6f);
                var c = p.Color;
                c.a = fade;
                p.Image.color = c;
            }
        }

        void ApplyText(float t, float fade)
        {
            float a = _age;
            Vector2 position = Vector2.zero;
            float scale = 1f;
            float rotation = 0f;
            float alpha = fade;

            switch (_style.Animation)
            {
                case TextAnimation.FadeUp:
                    alpha *= Mathf.Clamp01(a / 0.15f);
                    position.y = 60f * t;
                    scale = Mathf.Lerp(0.9f, 1f, Mathf.Clamp01(a / 0.3f));
                    break;

                case TextAnimation.PunchIn:
                    scale = EaseOutBack(Mathf.Clamp01(a / 0.3f));
                    break;

                case TextAnimation.SlideIn:
                {
                    float enter = 1f - Mathf.Pow(1f - Mathf.Clamp01(a / 0.25f), 3f);
                    float exit = t < 1f - FadeOutFraction ? 0f : (t - (1f - FadeOutFraction)) / FadeOutFraction;
                    position.x = Mathf.Lerp(-1300f, 0f, enter) + 1300f * exit * exit;
                    rotation = (1f - enter) * 8f;
                    break;
                }

                case TextAnimation.SpinIn:
                {
                    float p = Mathf.Clamp01(a / 0.4f);
                    scale = EaseOutBack(p);
                    rotation = (1f - p) * (1f - p) * 360f;
                    break;
                }

                case TextAnimation.ZoomSlam:
                {
                    float p = Mathf.Clamp01(a / 0.18f);
                    scale = Mathf.Lerp(3.2f, 1f, p * p);
                    alpha *= p;
                    float settle = Mathf.Clamp01((a - 0.18f) / 0.25f);
                    if (p >= 1f) scale = 1f + 0.08f * Mathf.Sin(settle * Mathf.PI) * (1f - settle);
                    break;
                }

                case TextAnimation.Wobble:
                    scale = EaseOutBack(Mathf.Clamp01(a / 0.3f));
                    rotation = Mathf.Sin(a * 9f) * 9f * Mathf.Clamp01(1.2f - t);
                    break;

                case TextAnimation.Shake:
                {
                    scale = EaseOutBack(Mathf.Clamp01(a / 0.25f));
                    float energy = 14f * (1f - t);
                    position.x = Mathf.Sin(a * 61f) * energy;
                    position.y = Mathf.Cos(a * 47f) * energy;
                    break;
                }
            }

            _textRect.anchoredPosition = position;
            _textRect.localScale = Vector3.one * scale;
            _textRect.localRotation = Quaternion.Euler(0f, 0f, rotation);
            _textGroup.alpha = alpha;

            if (_style.Rainbow || _style.LetterWave)
            {
                _textFx.Time = a;
                _text.SetVerticesDirty();
            }
        }

        float ShakeDelay() => _style.Animation == TextAnimation.ZoomSlam ? 0.18f : 0.1f; // on impact

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        static Image CreateImage(Transform parent, string name, Sprite sprite)
        {
            var rect = UiFactory.CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static Piece CreatePiece(Transform parent, string name, Sprite sprite)
        {
            var image = CreateImage(parent, name, sprite);
            image.enabled = false;
            return new Piece { Rect = image.rectTransform, Image = image };
        }
    }
}
