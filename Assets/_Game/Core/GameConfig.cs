using Game.Core.Drops;
using Game.Core.Evil;
using Game.Core.Expressions;
using Game.Core.Weather;

namespace Game.Core
{
    /// <summary>The spawn pace (targets per second) reached at a given level.</summary>
    public readonly struct SpawnPaceCheckpoint
    {
        public SpawnPaceCheckpoint(int level, float perSecond)
        {
            Level = level;
            PerSecond = perSecond;
        }

        /// <summary>Level of the run (1 = start).</summary>
        public int Level { get; }

        /// <summary>Targets spawned per second at that level (must be &gt; 0).</summary>
        public float PerSecond { get; }
    }

    /// <summary>Tunable game rules. Plain data: easy to load from JSON / remote config later.</summary>
    public sealed class GameConfig
    {
        public int StartLives = 3;

        /// <summary>Lives can be gained (health drops) up to this many; a run still starts with <see cref="StartLives"/>.</summary>
        public int MaxLives = 5;

        /// <summary>Points for a normal pop (evil bubbles have their own, from 15 to 666).</summary>
        public int PointsPerPop = 10;
        public int MaxTargets = 8;

        /// <summary>Evil bubbles: types, share of spawns and pacing. Set <c>Evil.Enabled = false</c> for the plain game.</summary>
        public EvilSettings Evil = new EvilSettings();

        /// <summary>Drops (health and, later, other kinds) that fall from the top and are collected by tapping.</summary>
        public DropSettings Drops = new DropSettings();

        /// <summary>Timings of the sky's weather: the calm cycle and each boss's weather (see <see cref="WeatherDirector"/>).</summary>
        public WeatherSettings Weather = new WeatherSettings();

        /// <summary>When regular bubbles make faces (blink, smile, yawn...): rare and purely cosmetic.</summary>
        public ExpressionSettings Expressions = new ExpressionSettings();

        /// <summary>
        /// Pops needed to go from level n to n + 1 are <c>LevelStepBase + LevelStepGrowth * n</c> (9, 11, 13, ...).
        /// With <see cref="SpawnPace"/>, a player popping ~85% of bubbles is at about level 12 after 5 minutes,
        /// level 29 (2 bubbles/s) at about 15 and level 55 (full speed) at about 33. There is no maximum level.
        /// </summary>
        public int LevelStepBase = 7;
        public int LevelStepGrowth = 2;

        /// <summary>
        /// Spawn pace by level, ordered by strictly increasing level. The pace changes linearly between
        /// checkpoints, starts at the first one and holds the last one forever (the cap).
        /// </summary>
        public SpawnPaceCheckpoint[] SpawnPace =
        {
            new SpawnPaceCheckpoint(1, 0.5f),   // gentle start: one target every 2 s
            new SpawnPaceCheckpoint(29, 2f),    // about 15 minutes for a typical player
            new SpawnPaceCheckpoint(55, 3f),    // about 33 minutes; never faster after this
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
        /// Pops in a row needed for each accolade (same order as <see cref="Accolades"/>). Tuned to the spawn pace (by level) and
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
