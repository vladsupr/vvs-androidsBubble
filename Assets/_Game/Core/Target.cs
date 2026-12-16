using System;

namespace Game.Core
{
    /// <summary>A tappable circle. Coordinates are in play-area units, origin at bottom-left.</summary>
    public sealed class Target
    {
        public Target(int id, float x, float y, float baseRadius, float lifetime, float minRadiusFactor)
        {
            Id = id;
            X = x;
            Y = y;
            BaseRadius = baseRadius;
            Lifetime = lifetime;
            MinRadiusFactor = minRadiusFactor;
        }

        public int Id { get; }
        public float X { get; }
        public float Y { get; }
        public float BaseRadius { get; }
        public float Lifetime { get; }
        public float MinRadiusFactor { get; }
        public float Age { get; internal set; }

        /// <summary>0 when spawned, 1 when about to expire.</summary>
        public float Progress => Lifetime <= 0f ? 1f : Math.Min(1f, Math.Max(0f, Age / Lifetime));

        /// <summary>Radius used for both hit-testing and rendering, so logic and visuals always agree.</summary>
        public float CurrentRadius => BaseRadius * (1f - (1f - MinRadiusFactor) * Progress);

        public bool Contains(float x, float y)
        {
            float dx = x - X;
            float dy = y - Y;
            float r = CurrentRadius;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
