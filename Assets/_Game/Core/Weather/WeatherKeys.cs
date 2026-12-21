namespace Game.Core.Weather
{
    /// <summary>
    /// The built-in weathers, by key. A boss names its weather with one of these
    /// (<see cref="Game.Core.Evil.EvilBubbleDefinition.WeatherKey"/>), and the presentation looks up each weather's
    /// look by key, falling back to <see cref="Storm"/> for an unknown one.
    /// </summary>
    public static class WeatherKeys
    {
        /// <summary>Calm: a clear blue sky, the sun showing, a few small clouds.</summary>
        public const string Sunny = "weather.sunny";

        /// <summary>Calm: partly cloudy.</summary>
        public const string Fair = "weather.fair";

        /// <summary>Calm: many clouds, the sun faint.</summary>
        public const string Cloudy = "weather.cloudy";

        /// <summary>Boss: heavy, dark storm clouds racing across a slate-grey sky (the default boss weather).</summary>
        public const string Storm = "weather.storm";

        /// <summary>Boss: storm clouds with slanted rain, lightning and thunder.</summary>
        public const string Thunderstorm = "weather.thunderstorm";

        /// <summary>Boss: hellfire. A dark crimson sky, an erupting volcano, flames and rising embers.</summary>
        public const string Inferno = "weather.inferno";
    }
}
