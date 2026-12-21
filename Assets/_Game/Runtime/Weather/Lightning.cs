using System;
using Game.Runtime.Audio;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// Lightning for the thunderstorm. A strike flashes the sky (<see cref="Flash"/>) in one or two short pulses, a third
    /// of the strikes show a jagged bolt far away in the sky, and thunder follows after a short delay. Safe by design:
    /// strikes are at least <see cref="MinGap"/> seconds apart, and both pulses of a strike end within half a second.
    /// </summary>
    public sealed class Lightning : IDisposable
    {
        const float FirstStrikeMin = 0.3f;     // after the storm breaks
        const float FirstStrikeMax = 0.8f;
        const float IntervalMin = 3.5f;
        const float IntervalMax = 7f;
        const float MinGap = 3f;               // hard limit between two strikes
        const float PulseSeconds = 0.14f;
        const float PulseRise = 0.02f;
        const float SecondPulseMin = 0.18f;    // the second pulse starts here, so it ends before 0.5 s
        const float SecondPulseMax = 0.3f;
        const float StrikeSeconds = 0.5f;
        const float BoltChance = 1f / 3f;
        const int BoltVariants = 3;
        const float BoltDepth = 20f;
        const int BoltSortingOrder = -72;      // over the clouds, under the rain

        static readonly Color BoltColor = new Color(0.86f, 0.9f, 1f);

        readonly ProceduralSfx _sfx;
        readonly Sprite[] _bolts = new Sprite[BoltVariants];
        readonly SpriteRenderer _bolt;
        float _nextStrike = -1f; // < 0: not scheduled
        float _sinceStrike = MinGap;
        float _strikeAge = -1f;  // < 0: no strike under way
        float _peak1;
        float _peak2;
        float _secondPulse = -1f;
        float _thunderIn;
        bool _thunderPending;
        bool _thunderNear;

        public Lightning(Transform parent, ProceduralSfx sfx)
        {
            _sfx = sfx;
            for (int i = 0; i < BoltVariants; i++) _bolts[i] = WeatherSprites.CreateBolt(101 + i * 17);
            _bolt = WeatherSprites.CreateRenderer(parent, "Lightning Bolt", _bolts[0], BoltSortingOrder);
            _bolt.enabled = false;
        }

        /// <summary>How much the sky lights up right now: 0 to 1.</summary>
        public float Flash { get; private set; }

        /// <param name="striking">Strikes are due (the thunderstorm is at work). Strikes under way always finish.</param>
        public void Update(bool striking, SkyView view, float deltaTime)
        {
            if (!(deltaTime > 0f)) return; // paused: everything holds still

            _sinceStrike += deltaTime;
            if (striking)
            {
                if (_nextStrike < 0f) _nextStrike = Random.Range(FirstStrikeMin, FirstStrikeMax);
                _nextStrike -= deltaTime;
                if (_nextStrike <= 0f && _sinceStrike >= MinGap)
                {
                    Strike(view);
                    _nextStrike = Random.Range(IntervalMin, IntervalMax);
                }
            }
            else _nextStrike = -1f;

            if (_strikeAge >= 0f)
            {
                _strikeAge += deltaTime;
                float flash = _peak1 * Pulse(_strikeAge);
                if (_secondPulse >= 0f) flash = Mathf.Max(flash, _peak2 * Pulse(_strikeAge - _secondPulse));
                Flash = flash;
                if (_bolt.enabled) _bolt.color = new Color(BoltColor.r, BoltColor.g, BoltColor.b, Mathf.Clamp01(flash * 1.3f));
                if (_strikeAge >= StrikeSeconds)
                {
                    _strikeAge = -1f;
                    Flash = 0f;
                    _bolt.enabled = false;
                }
            }

            if (_thunderPending)
            {
                _thunderIn -= deltaTime;
                if (_thunderIn <= 0f)
                {
                    _thunderPending = false;
                    _sfx.Thunder(_thunderNear);
                }
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < _bolts.Length; i++) WeatherSprites.Destroy(_bolts[i]);
        }

        void Strike(SkyView view)
        {
            _sinceStrike = 0f;
            _strikeAge = 0f;
            _peak1 = Random.Range(0.75f, 1f);
            _peak2 = Random.Range(0.45f, 0.75f);
            _secondPulse = Random.value < 0.5f ? Random.Range(SecondPulseMin, SecondPulseMax) : -1f;

            bool bolt = Random.value < BoltChance;
            if (bolt) ShowBolt(view);

            // Thunder: sooner and sharper after a visible bolt (closer), later and softer otherwise.
            _thunderPending = true;
            _thunderNear = bolt;
            _thunderIn = bolt ? Random.Range(0.3f, 0.6f) : Random.Range(0.6f, 1.2f);
        }

        void ShowBolt(SkyView view)
        {
            var sprite = _bolts[Random.Range(0, _bolts.Length)];
            float halfHeight = view.HalfHeight(BoltDepth), halfWidth = view.HalfWidth(BoltDepth);
            float length = halfHeight * 2f * Random.Range(0.38f, 0.5f);
            float scale = length / sprite.bounds.size.y;

            _bolt.sprite = sprite;
            _bolt.flipX = Random.value < 0.5f;
            _bolt.transform.localScale = new Vector3(scale, scale, 1f);
            _bolt.transform.localPosition = new Vector3(Random.Range(-0.55f, 0.55f) * halfWidth, halfHeight * 1.02f, BoltDepth);
            _bolt.color = new Color(BoltColor.r, BoltColor.g, BoltColor.b, 0f);
            _bolt.enabled = true;
        }

        /// <summary>One flash pulse: a near-instant rise, then a quick fade. 0 outside the pulse.</summary>
        static float Pulse(float age)
        {
            if (age < 0f || age > PulseSeconds) return 0f;
            if (age < PulseRise) return age / PulseRise;
            float t = (age - PulseRise) / (PulseSeconds - PulseRise);
            return (1f - t) * (1f - t);
        }
    }
}
