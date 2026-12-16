namespace Game.Core
{
    /// <summary>Tunable game rules. Plain data: easy to load from JSON / remote config later.</summary>
    public sealed class GameConfig
    {
        public int StartLives = 3;
        public int PointsPerPop = 1;
        public int MaxTargets = 8;

        /// <summary>Seconds between spawns at the start of a run.</summary>
        public float InitialSpawnInterval = 1.0f;

        /// <summary>Lower bound for the spawn interval (must be &gt; 0).</summary>
        public float MinSpawnInterval = 0.35f;

        /// <summary>How much the spawn interval shrinks per second of play.</summary>
        public float SpawnIntervalDecayPerSecond = 0.01f;

        /// <summary>Seconds a target lives before it expires and costs a life.</summary>
        public float TargetLifetime = 2.0f;

        /// <summary>Target radius in play-area units (world units in the Unity layer).</summary>
        public float TargetRadius = 0.9f;

        /// <summary>Radius multiplier reached at the end of a target's life (it shrinks toward this).</summary>
        public float MinRadiusFactor = 0.35f;
    }
}
