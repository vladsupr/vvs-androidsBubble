using System;

namespace Game.Core.Weather
{
    /// <summary>
    /// Which weathers the sky uses and how fast it changes (see <see cref="WeatherDirector"/>). Only keys and timings:
    /// each weather's look lives in the presentation, by key.
    /// </summary>
    public sealed class WeatherSettings
    {
        /// <summary>The calm weathers the sky moves between when no boss is around (at least two different keys).</summary>
        public string[] CalmWeathers = { WeatherKeys.Sunny, WeatherKeys.Fair, WeatherKeys.Cloudy };

        /// <summary>The calm weather the sky clears to after a popped boss.</summary>
        public string CalmAfterPoppedBoss = WeatherKeys.Sunny;

        /// <summary>The calm weather the sky clears to after a boss got away.</summary>
        public string CalmAfterEscapedBoss = WeatherKeys.Cloudy;

        /// <summary>The weather of a boss whose definition names none.</summary>
        public string DefaultBossWeather = WeatherKeys.Storm;

        /// <summary>Each calm weather lasts a random time in this range (seconds) before it starts to change.</summary>
        public float CalmHoldMin = 40f;
        public float CalmHoldMax = 80f;

        /// <summary>Seconds a change from one calm weather to the next takes.</summary>
        public float CalmChangeSeconds = 20f;

        /// <summary>While the screen clears for a boss, its weather gathers to this strength (0 to 1) over <see cref="GatherSeconds"/>.</summary>
        public float GatherStrength = 0.6f;
        public float GatherSeconds = 4f;

        /// <summary>Seconds from the boss warning to the boss's weather at full strength.</summary>
        public float BreakSeconds = 2f;

        /// <summary>Seconds the sky takes to clear after a boss fight or a game over.</summary>
        public float ClearSeconds = 8f;

        /// <summary>Seconds the sky takes to clear when a new run starts or the main menu opens.</summary>
        public float FastClearSeconds = 1f;

        /// <summary>Throws if a value is out of range, so a bad config fails at startup.</summary>
        public void Validate()
        {
            if (CalmWeathers == null || CalmWeathers.Length < 2)
                throw new ArgumentException("WeatherSettings: needs at least two calm weathers", nameof(CalmWeathers));
            for (int i = 0; i < CalmWeathers.Length; i++)
            {
                if (string.IsNullOrEmpty(CalmWeathers[i]))
                    throw new ArgumentException("WeatherSettings: a calm weather key is empty", nameof(CalmWeathers));
                for (int j = 0; j < i; j++)
                    if (CalmWeathers[j] == CalmWeathers[i])
                        throw new ArgumentException($"WeatherSettings: calm weather '{CalmWeathers[i]}' is listed twice", nameof(CalmWeathers));
            }
            if (string.IsNullOrEmpty(CalmAfterPoppedBoss)) throw new ArgumentException("WeatherSettings: key is required", nameof(CalmAfterPoppedBoss));
            if (string.IsNullOrEmpty(CalmAfterEscapedBoss)) throw new ArgumentException("WeatherSettings: key is required", nameof(CalmAfterEscapedBoss));
            if (string.IsNullOrEmpty(DefaultBossWeather)) throw new ArgumentException("WeatherSettings: key is required", nameof(DefaultBossWeather));
            if (!(CalmHoldMin >= 0f)) throw new ArgumentOutOfRangeException(nameof(CalmHoldMin), "must be >= 0");
            if (!(CalmHoldMax >= CalmHoldMin)) throw new ArgumentOutOfRangeException(nameof(CalmHoldMax), "must be >= CalmHoldMin");
            if (!(CalmChangeSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(CalmChangeSeconds), "must be > 0");
            if (!(GatherStrength >= 0f && GatherStrength <= 1f)) throw new ArgumentOutOfRangeException(nameof(GatherStrength), "must be in [0, 1]");
            if (!(GatherSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(GatherSeconds), "must be >= 0");
            if (!(BreakSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(BreakSeconds), "must be >= 0");
            if (!(ClearSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(ClearSeconds), "must be >= 0");
            if (!(FastClearSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(FastClearSeconds), "must be >= 0");
        }
    }
}
