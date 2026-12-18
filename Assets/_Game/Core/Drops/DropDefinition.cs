using System;
using Game.Core.Evil;

namespace Game.Core.Drops
{
    /// <summary>
    /// Everything that makes one drop kind: how it looks, how it falls, when it appears (<see cref="Rule"/>) and what
    /// collecting it does (<see cref="Effect"/>). Plain data, easy to fill from JSON later. See <see cref="DropDefaults"/>
    /// for how to add a kind.
    /// </summary>
    public sealed class DropDefinition
    {
        public string Id;
        public string Name;

        /// <summary>Radius relative to a normal bubble's radius (the health drop is 0.4).</summary>
        public float Size = 0.4f;

        /// <summary>Falling speed in play-area heights per second (0.5 = crosses the play area in 2 s).</summary>
        public float FallSpeed = 0.5f;

        /// <summary>Seconds the top of the play area is marked above the drop's column before it falls.</summary>
        public float WarningSeconds = 1f;

        /// <summary>Asset keys: the presentation looks up art and sounds by these, so they can be swapped later.</summary>
        public string VisualKey;
        public string AudioKey;

        /// <summary>When it appears: a registered rule id plus its parameters (see <see cref="DropRegistry"/>).</summary>
        public BehaviorSpec Rule;

        /// <summary>What collecting it does: a registered effect id plus its parameters.</summary>
        public BehaviorSpec Effect;

        public override string ToString() => Id;
    }

    /// <summary>All tunable numbers of the drop system.</summary>
    public sealed class DropSettings
    {
        /// <summary>Off: no drop ever appears.</summary>
        public bool Enabled = true;

        /// <summary>Seed of the drops' own random stream when the game is not given one (keeps bubble randomness untouched).</summary>
        public int Seed = 20261218;

        /// <summary>A drop is hit within <c>max(radius * HitRadiusFactor, TargetRadius * MinHitRadiusFraction)</c>: small and fast, so a little forgiving.</summary>
        public float HitRadiusFactor = 1.6f;
        public float MinHitRadiusFraction = 0.5f;

        public DropDefinition[] Types = DropDefaults.Create();
    }

    public enum DropState
    {
        /// <summary>The top of the play area is marked above its column; it can't be collected yet.</summary>
        Warning,

        /// <summary>Falling straight down; a tap collects it.</summary>
        Falling,
    }

    /// <summary>A drop on screen (or about to fall). Coordinates are in play-area units, origin at bottom-left.</summary>
    public sealed class Drop
    {
        internal Drop(int id, DropDefinition definition, int kindIndex, float x, float y, float radius, float hitRadius)
        {
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            KindIndex = kindIndex;
            X = x;
            Y = y;
            Radius = radius;
            HitRadius = hitRadius;
        }

        public int Id { get; }
        public DropDefinition Definition { get; }
        internal int KindIndex { get; }
        public float X { get; internal set; }
        public float Y { get; internal set; }

        /// <summary>Drawn radius.</summary>
        public float Radius { get; }

        /// <summary>Radius used for taps (a bit larger than drawn).</summary>
        public float HitRadius { get; }

        public DropState State { get; internal set; }

        /// <summary>Seconds of warning left (while <see cref="DropState.Warning"/>).</summary>
        public float WarningLeft { get; internal set; }

        /// <summary>0 when the warning starts, 1 when the drop starts to fall.</summary>
        public float WarningProgress =>
            Definition.WarningSeconds <= 0f ? 1f : Math.Min(1f, Math.Max(0f, 1f - WarningLeft / Definition.WarningSeconds));

        public bool Contains(float x, float y)
        {
            float dx = x - X, dy = y - Y;
            return dx * dx + dy * dy <= HitRadius * HitRadius;
        }
    }
}
