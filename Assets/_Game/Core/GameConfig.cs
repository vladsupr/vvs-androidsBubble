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

        /// <summary>Praise phrases in rising order of excitement; the index is the tier's rank.</summary>
        public AccoladeTier[] Accolades =
        {
            new AccoladeTier(0, "Good!"),
            new AccoladeTier(1, "Great!"),
            new AccoladeTier(2, "Excellent!"),
            new AccoladeTier(3, "Awesome!"),
            new AccoladeTier(4, "Super Combo!"),
            new AccoladeTier(5, "Fantastic!"),
            new AccoladeTier(6, "Incredible!"),
            new AccoladeTier(7, "Unstoppable!"),
            new AccoladeTier(8, "Legendary!"),
            new AccoladeTier(9, "GODLIKE!"),
            new AccoladeTier(10, "Mind-Blowing!"),
            new AccoladeTier(11, "Mega Smash!"),
            new AccoladeTier(12, "Ultra Streak!"),
            new AccoladeTier(13, "Out of This World!"),
            new AccoladeTier(14, "Beyond Epic!"),
            new AccoladeTier(15, "LEGENDARY!!!"),
        };

        /// <summary>
        /// Pops in a row needed for each accolade (same order as <see cref="Accolades"/>). Tuned to the spawn pace and
        /// typical 5–7 minute sessions: early tiers within the first minute, the top one only after ~5 flawless minutes.
        /// </summary>
        public int[] AccoladeStreakThresholds = { 5, 10, 15, 20, 30, 40, 50, 65, 80, 100, 130, 165, 200, 250, 320, 400 };

        /// <summary>Seconds a target lives before it expires and costs a life.</summary>
        public float TargetLifetime = 2.0f;

        /// <summary>Target radius in play-area units (world units in the Unity layer).</summary>
        public float TargetRadius = 0.9f;

        /// <summary>Radius multiplier reached at the end of a target's life (it shrinks toward this).</summary>
        public float MinRadiusFactor = 0.35f;
    }
}
