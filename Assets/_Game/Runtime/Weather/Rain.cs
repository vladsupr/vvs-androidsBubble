using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// Slanted rain behind the play plane: a fixed pool of thin streaks at different depths, falling and wrapping
    /// around. It leans with the clouds' wind (to the right). Hidden entirely when there is no rain.
    /// </summary>
    public sealed class Rain : IDisposable
    {
        const int Count = 90;
        const float Near = 3f;            // depth range behind the play plane
        const float Far = 12f;
        const float Speed = 21f;          // world units per second
        const float Slant = 0.24f;        // sideways drift per unit of fall
        const float Width = 0.045f;
        const float Length = 0.95f;
        const float Alpha = 0.42f;
        const int SortingOrder = -70;     // over the clouds, under the accolades (-50) and the bubbles

        static readonly Color StreakColor = new Color(0.8f, 0.86f, 0.96f);

        sealed class Streak
        {
            public SpriteRenderer Renderer;
            public Transform Transform;
            public Vector3 Position;
            public float Speed;
            public float Alpha;
        }

        readonly Sprite _sprite;
        readonly Streak[] _streaks = new Streak[Count];
        bool _visible = true;

        public Rain(Transform parent, Camera camera)
        {
            _sprite = WeatherSprites.CreateRainStreak();
            var root = new GameObject("Rain").transform;
            root.SetParent(parent, false);

            var view = new SkyView(camera);
            var tilt = Quaternion.Euler(0f, 0f, Mathf.Atan(Slant) * Mathf.Rad2Deg);
            float spriteHeight = _sprite.bounds.size.y;
            for (int i = 0; i < Count; i++)
            {
                var renderer = WeatherSprites.CreateRenderer(root, "Streak", _sprite, SortingOrder);
                float z = Mathf.Lerp(Near, Far, (i + Random.value) / Count);
                float length = Length * Random.Range(0.8f, 1.2f);
                renderer.transform.localRotation = tilt;
                renderer.transform.localScale = new Vector3(Width, length / spriteHeight, 1f);
                float halfHeight = view.HalfHeight(z), halfWidth = view.HalfWidth(z);
                _streaks[i] = new Streak
                {
                    Renderer = renderer,
                    Transform = renderer.transform,
                    Position = new Vector3(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight), z),
                    Speed = Speed * Random.Range(0.85f, 1.15f),
                    Alpha = Random.Range(0.55f, 1f),
                };
            }
            SetVisible(false);
        }

        /// <param name="amount">0 = no rain (hidden), 1 = a downpour.</param>
        public void Update(float amount, SkyView view, float deltaTime)
        {
            bool visible = amount > 0.004f;
            if (visible != _visible) SetVisible(visible);
            if (!visible) return;

            for (int i = 0; i < _streaks.Length; i++)
            {
                var streak = _streaks[i];
                Vector3 p = streak.Position;
                p.y -= streak.Speed * deltaTime;
                p.x += streak.Speed * Slant * deltaTime;

                float halfHeight = view.HalfHeight(p.z);
                if (p.y < -halfHeight - Length)
                {
                    // Back to the top, shifted left by the drift of one fall so the slant covers the whole width.
                    float halfWidth = view.HalfWidth(p.z);
                    p.y = halfHeight + Length + Random.Range(0f, 2f);
                    p.x = Random.Range(-halfWidth - 2f * halfHeight * Slant, halfWidth);
                }

                streak.Position = p;
                streak.Transform.localPosition = p;
                streak.Renderer.color = new Color(StreakColor.r, StreakColor.g, StreakColor.b, Alpha * amount * streak.Alpha);
            }
        }

        public void Dispose() => WeatherSprites.Destroy(_sprite);

        void SetVisible(bool visible)
        {
            _visible = visible;
            for (int i = 0; i < _streaks.Length; i++) _streaks[i].Renderer.enabled = visible;
        }
    }
}
