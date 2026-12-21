using System;
using Game.Runtime.Audio;
using Game.Runtime.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// Hellfire: a volcano on the horizon with glowing lava, eruptions (a crater flare, a glowing column and a fountain of
    /// lava sparks, an ash plume lit from below and a deep rumble), flames flickering along the bottom over a soft orange
    /// glow, and embers rising. Everything is pooled and sits
    /// behind the play plane; the brightest fire stays in the bottom of the screen, away from the middle where Lucifer
    /// fights.
    /// </summary>
    public sealed class Inferno : IDisposable
    {
        const float VolcanoDepth = 26f;
        const float VolcanoWidth = 2.3f;       // in visible half-widths: wider than the screen
        const float VolcanoOffset = 0.12f;     // crater right of centre, in visible half-widths
        const float CraterGlowSize = 3.5f;
        const float ColumnWidth = 2.2f;
        const float ColumnHeight = 9f;

        const float FirstEruption = 0.4f;      // after the storm breaks
        const float EruptionIntervalMin = 4.5f;
        const float EruptionIntervalMax = 7f;
        const float EruptionGlowSeconds = 1.6f;

        const int SparkPool = 48;
        const int SparksPerEruption = 36;
        const float SparkGravity = 13f;

        const int AshPool = 14;
        const int AshPerEruption = 8;

        const int FlameCount = 12;
        const float FlameDepth = 8f;
        const float FlameHeight = 0.3f;        // in visible half-heights
        const float FlameWidth = 0.85f;        // relative to the height
        const float FireGlowAlpha = 0.5f;

        const int EmberCount = 40;
        const float EmberNear = 4f;
        const float EmberFar = 12f;

        // Back to front: volcano, lava, crater glow (behind the clouds), then ash, the eruption column and sparks (in
        // front of them), then the fire glow, flames and embers; all before the accolades (-50) and the bubbles.
        const int VolcanoOrder = -86;
        const int LavaOrder = -85;
        const int CraterOrder = -84;
        const int AshOrder = -74;
        const int ColumnOrder = -73;
        const int SparkOrder = -72;
        const int FireGlowOrder = -69;
        const int FlameOrder = -68;
        const int EmberOrder = -67;

        static readonly Color CraterColor = new Color(1f, 0.5f, 0.15f);
        static readonly Color ColumnColor = new Color(1f, 0.62f, 0.22f);
        static readonly Color SparkHot = new Color(1f, 0.92f, 0.6f);
        static readonly Color SparkCool = new Color(0.9f, 0.25f, 0.05f);
        static readonly Color AshLit = new Color(0.55f, 0.22f, 0.1f);   // lit from below by the lava as it leaves the crater
        static readonly Color AshColor = new Color(0.3f, 0.24f, 0.23f);
        static readonly Color FireGlowColor = new Color(1f, 0.35f, 0.08f);
        static readonly Color EmberHot = new Color(1f, 0.75f, 0.3f);
        static readonly Color EmberCool = new Color(1f, 0.3f, 0.08f);

        sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Transform Transform;
            public Vector3 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Size;
            public float Phase;
            public bool Alive;
        }

        readonly ProceduralSfx _sfx;
        readonly Sprite _volcanoSprite;
        readonly Sprite _lavaSprite;
        readonly Sprite _flameSprite;
        readonly Sprite _glowSprite;
        readonly Vector2 _craterLocal;
        readonly SpriteRenderer _volcano;
        readonly SpriteRenderer _lava;
        readonly SpriteRenderer _craterGlow;
        readonly SpriteRenderer _column;
        readonly SpriteRenderer _fireGlow;
        readonly Particle[] _sparks = new Particle[SparkPool];
        readonly Particle[] _ash = new Particle[AshPool];
        readonly Particle[] _flames = new Particle[FlameCount];
        readonly Particle[] _embers = new Particle[EmberCount];
        Vector3 _crater;
        float _layoutAspect;
        float _nextEruption = -1f;
        float _eruptionGlow;
        bool _sceneryVisible = true;
        bool _fireVisible = true;

        public Inferno(Transform parent, Camera camera, ProceduralSfx sfx)
        {
            _sfx = sfx;
            var root = new GameObject("Inferno").transform;
            root.SetParent(parent, false);

            const int volcanoSeed = 5;
            _volcanoSprite = WeatherSprites.CreateVolcano(volcanoSeed, out _craterLocal);
            _lavaSprite = WeatherSprites.CreateLava(volcanoSeed);
            _flameSprite = WeatherSprites.CreateFlame();
            _glowSprite = ProceduralSprites.CreateGlow(64);

            _volcano = WeatherSprites.CreateRenderer(root, "Volcano", _volcanoSprite, VolcanoOrder);
            _lava = WeatherSprites.CreateRenderer(root, "Lava", _lavaSprite, LavaOrder);
            _craterGlow = WeatherSprites.CreateRenderer(root, "Crater Glow", _glowSprite, CraterOrder);
            _column = WeatherSprites.CreateRenderer(root, "Eruption Column", _glowSprite, ColumnOrder);
            _fireGlow = WeatherSprites.CreateRenderer(root, "Fire Glow", _glowSprite, FireGlowOrder);

            for (int i = 0; i < SparkPool; i++) _sparks[i] = CreateParticle(root, "Lava Spark", _glowSprite, SparkOrder);
            for (int i = 0; i < AshPool; i++) _ash[i] = CreateParticle(root, "Ash", _glowSprite, AshOrder);
            for (int i = 0; i < FlameCount; i++)
            {
                _flames[i] = CreateParticle(root, "Flame", _flameSprite, FlameOrder);
                _flames[i].Phase = Random.Range(0f, 100f);
                _flames[i].Size = Random.Range(0.6f, 1.15f);
                _flames[i].Velocity.x = Random.Range(-0.3f, 0.3f); // a fixed sideways jitter of its spot
                _flames[i].Renderer.flipX = Random.value < 0.5f;
            }

            var view = new SkyView(camera);
            for (int i = 0; i < EmberCount; i++)
            {
                var ember = CreateParticle(root, "Ember", _glowSprite, EmberOrder);
                ember.Position.z = Mathf.Lerp(EmberNear, EmberFar, (i + Random.value) / EmberCount);
                RespawnEmber(ember, view, Random.Range(-1f, 1f) * view.HalfHeight(ember.Position.z));
                ember.Age = Random.Range(0f, ember.Life);
                _embers[i] = ember;
            }

            Layout(view);
            SetSceneryVisible(false);
            SetFireVisible(false);
        }

        /// <param name="scenery">The volcano on the horizon: 0 = hidden, 1 = fully there.</param>
        /// <param name="fire">The flames along the bottom and the rising embers: 0 = none, 1 = full.</param>
        /// <param name="erupting">Eruptions are due (the hellfire is at work). Eruptions under way always finish.</param>
        public void Update(float scenery, float fire, bool erupting, SkyView view, float time, float deltaTime)
        {
            if (!Mathf.Approximately(view.Aspect, _layoutAspect)) Layout(view);

            if (erupting)
            {
                if (_nextEruption < 0f) _nextEruption = FirstEruption;
                _nextEruption -= deltaTime;
                if (_nextEruption <= 0f)
                {
                    Erupt();
                    _nextEruption = Random.Range(EruptionIntervalMin, EruptionIntervalMax);
                }
            }
            else _nextEruption = -1f;
            _eruptionGlow = Mathf.Max(0f, _eruptionGlow - deltaTime / EruptionGlowSeconds);

            bool sceneryVisible = scenery > 0.004f;
            if (sceneryVisible != _sceneryVisible) SetSceneryVisible(sceneryVisible);
            if (sceneryVisible) UpdateScenery(scenery, time, deltaTime);

            bool fireVisible = fire > 0.004f;
            if (fireVisible != _fireVisible) SetFireVisible(fireVisible);
            if (fireVisible) UpdateFire(fire, view, time, deltaTime);
        }

        public void Dispose()
        {
            WeatherSprites.Destroy(_volcanoSprite);
            WeatherSprites.Destroy(_lavaSprite);
            WeatherSprites.Destroy(_flameSprite);
            WeatherSprites.Destroy(_glowSprite);
        }

        void Erupt()
        {
            _eruptionGlow = 1f;
            _sfx.Rumble();

            int sparks = SparksPerEruption;
            for (int i = 0; i < _sparks.Length && sparks > 0; i++)
            {
                var spark = _sparks[i];
                if (spark.Alive) continue;
                sparks--;
                spark.Alive = true;
                spark.Age = 0f;
                spark.Life = Random.Range(1.6f, 2.5f);
                spark.Size = Random.Range(1.1f, 2f);
                spark.Position = _crater + new Vector3(Random.Range(-0.4f, 0.4f), 0f, -0.05f);
                spark.Velocity = new Vector2(Random.Range(-4f, 4f), Random.Range(10f, 17f));
                spark.Renderer.enabled = _sceneryVisible;
            }

            int ash = AshPerEruption;
            for (int i = 0; i < _ash.Length && ash > 0; i++)
            {
                var puff = _ash[i];
                if (puff.Alive) continue;
                ash--;
                puff.Alive = true;
                puff.Age = 0f;
                puff.Life = Random.Range(4f, 5.5f);
                puff.Size = Random.Range(2.5f, 3.5f);
                puff.Position = _crater + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.8f), -0.1f);
                puff.Velocity = new Vector2(0.6f + Random.Range(-0.4f, 0.4f), Random.Range(2.5f, 4f));
                puff.Renderer.enabled = _sceneryVisible;
            }
        }

        void UpdateScenery(float scenery, float time, float deltaTime)
        {
            _volcano.color = new Color(1f, 1f, 1f, scenery);

            float lava = Mathf.Clamp01(0.55f + 0.15f * Mathf.Sin(time * 1.7f) + 0.35f * _eruptionGlow);
            _lava.color = new Color(1f, 1f, 1f, scenery * lava);

            float crater = 0.32f + 0.06f * Mathf.Sin(time * 5.3f) + 0.05f * Mathf.Sin(time * 8.9f) + 0.6f * _eruptionGlow;
            _craterGlow.color = new Color(CraterColor.r, CraterColor.g, CraterColor.b, scenery * Mathf.Clamp01(crater));
            float size = CraterGlowSize * (1f + 1.2f * _eruptionGlow);
            _craterGlow.transform.localScale = new Vector3(size, size * 0.7f, 1f);

            // The glowing column over the crater, strongest at the start of an eruption.
            float column = _eruptionGlow * _eruptionGlow;
            bool columnVisible = column > 0.004f;
            if (_column.enabled != columnVisible) _column.enabled = columnVisible;
            if (columnVisible)
            {
                _column.color = new Color(ColumnColor.r, ColumnColor.g, ColumnColor.b, scenery * 0.85f * column);
                float height = ColumnHeight * (0.6f + 0.4f * (1f - _eruptionGlow));
                _column.transform.localScale = new Vector3(ColumnWidth, height, 1f);
                _column.transform.localPosition = _crater + new Vector3(0f, height * 0.38f, -0.03f);
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                if (!spark.Alive) continue;
                spark.Age += deltaTime;
                if (spark.Age >= spark.Life)
                {
                    Kill(spark);
                    continue;
                }
                spark.Velocity.y -= SparkGravity * deltaTime;
                spark.Position += (Vector3)(spark.Velocity * deltaTime);
                float t = spark.Age / spark.Life;
                Color color = Color.Lerp(SparkHot, SparkCool, t);
                color.a = scenery * (1f - t * t);
                float s = spark.Size * (1f - 0.4f * t);
                spark.Renderer.color = color;
                spark.Transform.localScale = new Vector3(s, s, 1f);
                spark.Transform.localPosition = spark.Position;
            }

            for (int i = 0; i < _ash.Length; i++)
            {
                var puff = _ash[i];
                if (!puff.Alive) continue;
                puff.Age += deltaTime;
                if (puff.Age >= puff.Life)
                {
                    Kill(puff);
                    continue;
                }
                puff.Position += (Vector3)(puff.Velocity * deltaTime);
                puff.Velocity.y *= 1f - 0.25f * deltaTime; // the plume slows as it rises
                float t = puff.Age / puff.Life;
                Color color = Color.Lerp(AshLit, AshColor, Mathf.Clamp01(t / 0.4f));
                color.a = scenery * 0.6f * Mathf.Clamp01(puff.Age / 0.3f) * Mathf.Pow(1f - t, 1.4f);
                float s = puff.Size * (1f + 1.5f * t);
                puff.Renderer.color = color;
                puff.Transform.localScale = new Vector3(s, s, 1f);
                puff.Transform.localPosition = puff.Position;
            }
        }

        void UpdateFire(float fire, SkyView view, float time, float deltaTime)
        {
            _fireGlow.color = new Color(FireGlowColor.r, FireGlowColor.g, FireGlowColor.b,
                fire * FireGlowAlpha * (0.9f + 0.1f * Mathf.Sin(time * 3.1f)));

            float flameHeight = view.HalfHeight(FlameDepth) * FlameHeight;
            for (int i = 0; i < _flames.Length; i++)
            {
                var flame = _flames[i];
                float flicker = 0.55f * Mathf.Sin(time * 7.3f + flame.Phase) + 0.3f * Mathf.Sin(time * 13.1f + flame.Phase * 1.7f)
                    + 0.15f * Mathf.Sin(time * 23.7f + flame.Phase * 0.6f);
                float height = flameHeight * flame.Size * (1f + 0.15f * flicker);
                float width = height * FlameWidth * (1f - 0.06f * flicker);
                flame.Transform.localScale = new Vector3(width, height * 0.5f, 1f); // the sprite is twice as tall as wide
                flame.Renderer.color = new Color(1f, 1f, 1f, fire * Mathf.Clamp01(0.8f + 0.2f * flicker));
            }

            for (int i = 0; i < _embers.Length; i++)
            {
                var ember = _embers[i];
                ember.Age += deltaTime;
                float halfHeight = view.HalfHeight(ember.Position.z);
                if (ember.Age >= ember.Life || ember.Position.y > halfHeight + 0.5f)
                    RespawnEmber(ember, view, -halfHeight - Random.Range(0.2f, 1.5f));

                ember.Position.y += ember.Velocity.y * deltaTime;
                float sway = Mathf.Sin(time * ember.Velocity.x + ember.Phase) * 0.6f;
                float t = ember.Age / ember.Life;
                Color color = Color.Lerp(EmberHot, EmberCool, t);
                color.a = fire * 0.9f * Mathf.Clamp01(ember.Age / 0.5f) * Mathf.Clamp01((ember.Life - ember.Age) / 0.8f);
                ember.Renderer.color = color;
                ember.Transform.localPosition = new Vector3(ember.Position.x + sway, ember.Position.y, ember.Position.z);
            }
        }

        void Layout(SkyView view)
        {
            _layoutAspect = view.Aspect;

            float halfHeight = view.HalfHeight(VolcanoDepth), halfWidth = view.HalfWidth(VolcanoDepth);
            float width = halfWidth * VolcanoWidth;
            var foot = new Vector3(halfWidth * VolcanoOffset, -halfHeight * 1.02f, VolcanoDepth);
            var scale = new Vector3(width, width, 1f);
            _volcano.transform.localPosition = foot;
            _volcano.transform.localScale = scale;
            _lava.transform.localPosition = foot + new Vector3(0f, 0f, -0.01f);
            _lava.transform.localScale = scale;
            _crater = foot + new Vector3(_craterLocal.x * width, _craterLocal.y * width, -0.02f);
            _craterGlow.transform.localPosition = _crater;

            float flameHalfHeight = view.HalfHeight(FlameDepth), flameHalfWidth = view.HalfWidth(FlameDepth);
            float spacing = flameHalfWidth * 2f / _flames.Length;
            for (int i = 0; i < _flames.Length; i++)
            {
                float x = Mathf.Lerp(-flameHalfWidth, flameHalfWidth, (i + 0.5f) / _flames.Length) + _flames[i].Velocity.x * spacing;
                _flames[i].Transform.localPosition = new Vector3(x, -flameHalfHeight - 0.3f, FlameDepth + (i % 3) * 0.01f);
            }
            _fireGlow.transform.localPosition = new Vector3(0f, -flameHalfHeight, FlameDepth + 0.05f);
            _fireGlow.transform.localScale = new Vector3(flameHalfWidth * 2.6f, flameHalfHeight * FlameHeight * 1.8f, 1f);
        }

        void RespawnEmber(Particle ember, SkyView view, float y)
        {
            float halfWidth = view.HalfWidth(ember.Position.z);
            ember.Position = new Vector3(Random.Range(-halfWidth, halfWidth), y, ember.Position.z);
            ember.Velocity = new Vector2(Random.Range(0.6f, 1.4f), Random.Range(0.9f, 2.2f)); // x: sway frequency
            ember.Phase = Random.Range(0f, 6.28f);
            ember.Age = 0f;
            ember.Life = Random.Range(3.5f, 6f);
            float size = Random.Range(0.07f, 0.16f);
            ember.Transform.localScale = new Vector3(size, size, 1f);
        }

        void SetSceneryVisible(bool visible)
        {
            _sceneryVisible = visible;
            _volcano.enabled = visible;
            _lava.enabled = visible;
            _craterGlow.enabled = visible;
            _column.enabled = visible && _eruptionGlow > 0f;
            for (int i = 0; i < _sparks.Length; i++) _sparks[i].Renderer.enabled = visible && _sparks[i].Alive;
            for (int i = 0; i < _ash.Length; i++) _ash[i].Renderer.enabled = visible && _ash[i].Alive;
        }

        void SetFireVisible(bool visible)
        {
            _fireVisible = visible;
            _fireGlow.enabled = visible;
            for (int i = 0; i < _flames.Length; i++) _flames[i].Renderer.enabled = visible;
            for (int i = 0; i < _embers.Length; i++) _embers[i].Renderer.enabled = visible;
        }

        static void Kill(Particle particle)
        {
            particle.Alive = false;
            particle.Renderer.enabled = false;
        }

        static Particle CreateParticle(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            var renderer = WeatherSprites.CreateRenderer(parent, name, sprite, sortingOrder);
            renderer.enabled = false;
            return new Particle { Renderer = renderer, Transform = renderer.transform };
        }
    }
}
