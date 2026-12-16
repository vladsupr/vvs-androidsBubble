namespace Game.Core
{
    /// <summary>The spawn pace (targets per second) reached at a given amount of play time.</summary>
    public readonly struct SpawnPaceCheckpoint
    {
        public SpawnPaceCheckpoint(float timeSeconds, float perSecond)
        {
            TimeSeconds = timeSeconds;
            PerSecond = perSecond;
        }

        /// <summary>Seconds of active play since the run started.</summary>
        public float TimeSeconds { get; }

        /// <summary>Targets spawned per second at that time (must be &gt; 0).</summary>
        public float PerSecond { get; }
    }

    /// <summary>Tunable game rules. Plain data: easy to load from JSON / remote config later.</summary>
    public sealed class GameConfig
    {
        public int StartLives = 3;
        public int PointsPerPop = 1;
        public int MaxTargets = 8;

        /// <summary>
        /// Spawn pace over play time, ordered by strictly increasing time. The pace changes linearly between
        /// checkpoints, starts at the first one and holds the last one forever (the cap).
        /// </summary>
        public SpawnPaceCheckpoint[] SpawnPace =
        {
            new SpawnPaceCheckpoint(0f, 0.5f),   // gentle start: one target every 2 s
            new SpawnPaceCheckpoint(300f, 2f),   // 5 minutes
            new SpawnPaceCheckpoint(600f, 3f),   // 10 minutes and later
        };

        /// <summary>Seconds a target lives before it expires and costs a life.</summary>
        public float TargetLifetime = 2.0f;

        /// <summary>Target radius in play-area units (world units in the Unity layer).</summary>
        public float TargetRadius = 0.9f;

        /// <summary>Radius multiplier reached at the end of a target's life (it shrinks toward this).</summary>
        public float MinRadiusFactor = 0.35f;
    }
}
