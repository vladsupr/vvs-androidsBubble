using System.Collections.Generic;
using Game.Core.Weather;
using UnityEngine;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// The look of one weather: plain colours and numbers that the sky, the clouds and the weather effects read every
    /// frame. Weathers blend by lerping every field (<see cref="Lerp"/>), so any two presets fade into each other.
    /// </summary>
    public sealed class WeatherPreset
    {
        /// <summary>Sky colours at the top and the bottom of the screen.</summary>
        public Color SkyTop;
        public Color SkyBottom;

        /// <summary>Cloud colour before the haze of distance: white for calm clouds, dark for storm clouds.</summary>
        public Color CloudColor = Color.white;

        /// <summary>How far clouds fade into the sky colour with distance, relative to calm clouds (1). Lower = more contrast.</summary>
        public float Haze = 1f;

        /// <summary>Cloud opacity, relative to calm clouds (1).</summary>
        public float CloudOpacity = 1f;

        /// <summary>Share of the clouds in the sky: 0 = clear, 1 = every cloud.</summary>
        public float Coverage;

        /// <summary>Cloud size, relative to calm clouds (1).</summary>
        public float CloudScale = 1f;

        /// <summary>Cloud drift speed, relative to calm clouds (1).</summary>
        public float Wind = 1f;

        /// <summary>The soft sun glow: 0 = hidden, 1 = a sunny day.</summary>
        public float Sun;

        /// <summary>Opacity of the overcast ceiling along the top (0 = none), and its colour.</summary>
        public float Ceiling;
        public Color CeilingColor = Color.grey;

        /// <summary>Rain amount (0 to 1) while the boss's weather is at work.</summary>
        public float Rain;

        /// <summary>Lightning strikes (above 0.5) while the boss's weather is at work.</summary>
        public float Lightning;

        /// <summary>
        /// Hellfire: the volcano on the horizon shows with this strength. Above 0.5, while the boss's weather is at work,
        /// the volcano erupts, flames flicker along the bottom and embers rise.
        /// </summary>
        public float Inferno;

        /// <summary>Writes the blend of <paramref name="a"/> and <paramref name="b"/> into <paramref name="result"/>, without allocating.</summary>
        public static void Lerp(WeatherPreset a, WeatherPreset b, float t, WeatherPreset result)
        {
            t = Mathf.Clamp01(t);
            result.SkyTop = Color.LerpUnclamped(a.SkyTop, b.SkyTop, t);
            result.SkyBottom = Color.LerpUnclamped(a.SkyBottom, b.SkyBottom, t);
            result.CloudColor = Color.LerpUnclamped(a.CloudColor, b.CloudColor, t);
            result.Haze = Mathf.LerpUnclamped(a.Haze, b.Haze, t);
            result.CloudOpacity = Mathf.LerpUnclamped(a.CloudOpacity, b.CloudOpacity, t);
            result.Coverage = Mathf.LerpUnclamped(a.Coverage, b.Coverage, t);
            result.CloudScale = Mathf.LerpUnclamped(a.CloudScale, b.CloudScale, t);
            result.Wind = Mathf.LerpUnclamped(a.Wind, b.Wind, t);
            result.Sun = Mathf.LerpUnclamped(a.Sun, b.Sun, t);
            result.Ceiling = Mathf.LerpUnclamped(a.Ceiling, b.Ceiling, t);
            result.CeilingColor = Color.LerpUnclamped(a.CeilingColor, b.CeilingColor, t);
            result.Rain = Mathf.LerpUnclamped(a.Rain, b.Rain, t);
            result.Lightning = Mathf.LerpUnclamped(a.Lightning, b.Lightning, t);
            result.Inferno = Mathf.LerpUnclamped(a.Inferno, b.Inferno, t);
        }
    }

    /// <summary>
    /// The built-in looks, by weather key (<see cref="WeatherKeys"/>). Calm weathers stay soft and low in contrast; the
    /// boss weathers keep the middle of the sky dark but unsaturated, so every bubble stays easy to see. A new weather is
    /// a key plus a preset here.
    /// </summary>
    public static class WeatherPresets
    {
        public static Dictionary<string, WeatherPreset> CreateDefault() => new Dictionary<string, WeatherPreset>
        {
            [WeatherKeys.Sunny] = new WeatherPreset
            {
                SkyTop = new Color(0.46f, 0.68f, 0.94f), SkyBottom = new Color(0.73f, 0.86f, 0.97f),
                Coverage = 0.3f, CloudScale = 0.85f, CloudOpacity = 0.9f, Sun = 1f,
            },
            [WeatherKeys.Fair] = new WeatherPreset
            {
                SkyTop = Rendering.Backdrop.SkyTop, SkyBottom = Rendering.Backdrop.SkyBottom,
                Coverage = 0.5f, Sun = 0.55f,
            },
            [WeatherKeys.Cloudy] = new WeatherPreset
            {
                SkyTop = new Color(0.59f, 0.68f, 0.8f), SkyBottom = new Color(0.77f, 0.82f, 0.88f),
                CloudColor = new Color(0.95f, 0.96f, 0.98f), CloudOpacity = 1.15f, Coverage = 1f, CloudScale = 1.2f,
                Wind = 1.25f, Sun = 0.12f, Ceiling = 0.35f, CeilingColor = new Color(0.87f, 0.89f, 0.93f),
            },
            [WeatherKeys.Storm] = new WeatherPreset
            {
                SkyTop = new Color(0.25f, 0.28f, 0.34f), SkyBottom = new Color(0.45f, 0.49f, 0.55f),
                CloudColor = new Color(0.13f, 0.14f, 0.18f), Haze = 0.55f, CloudOpacity = 1.45f, Coverage = 1f,
                CloudScale = 1.4f, Wind = 3.5f, Ceiling = 0.92f, CeilingColor = new Color(0.21f, 0.23f, 0.28f),
            },
            [WeatherKeys.Thunderstorm] = new WeatherPreset
            {
                SkyTop = new Color(0.21f, 0.24f, 0.3f), SkyBottom = new Color(0.39f, 0.43f, 0.5f),
                CloudColor = new Color(0.11f, 0.12f, 0.16f), Haze = 0.55f, CloudOpacity = 1.45f, Coverage = 1f,
                CloudScale = 1.4f, Wind = 3f, Ceiling = 0.95f, CeilingColor = new Color(0.18f, 0.2f, 0.25f),
                Rain = 1f, Lightning = 1f,
            },
            [WeatherKeys.Inferno] = new WeatherPreset
            {
                SkyTop = new Color(0.07f, 0.02f, 0.03f), SkyBottom = new Color(0.44f, 0.11f, 0.04f),
                CloudColor = new Color(0.19f, 0.06f, 0.05f), Haze = 0.6f, CloudOpacity = 1.2f, Coverage = 0.6f,
                CloudScale = 1.3f, Wind = 1.5f, Ceiling = 0.8f, CeilingColor = new Color(0.14f, 0.04f, 0.04f),
                Inferno = 1f,
            },
        };
    }
}
