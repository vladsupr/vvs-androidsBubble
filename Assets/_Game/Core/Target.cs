using System;
using Game.Core.Evil;

namespace Game.Core
{
    /// <summary>
    /// A tappable bubble. Coordinates are in play-area units, origin at bottom-left. Normal bubbles stay put and shrink
    /// until they expire; evil bubbles (<see cref="Evil"/> set) move, keep their size and may take several hits.
    /// </summary>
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
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float BaseRadius { get; }
        public float Lifetime { get; }
        public float MinRadiusFactor { get; }
        public float Age { get; internal set; }

        /// <summary>Taps still needed to pop it (1 for normal bubbles).</summary>
        public int HitPoints { get; internal set; } = 1;

        /// <summary>The evil part (type, behaviors, live state), or null for a normal bubble.</summary>
        public EvilBubbleState Evil { get; internal set; }

        public bool IsEvil => Evil != null;

        /// <summary>
        /// What letting it escape costs: a life for every normal bubble, the type's penalty for evil ones. Overlapping
        /// bubbles are tapped and drawn by this rank (life on top, then points, then nothing).
        /// </summary>
        public EscapePenalty EscapePenalty => IsEvil ? Evil.EscapePenalty : EscapePenalty.Life;

        /// <summary>Already popped, destroyed or escaped this tick; dropped from <see cref="VSTapGame.Targets"/> before the tick ends.</summary>
        public bool IsRemoved { get; internal set; }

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
