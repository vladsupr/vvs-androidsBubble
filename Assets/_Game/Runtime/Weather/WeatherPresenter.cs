using System;
using System.Collections.Generic;
using Game.Core.Weather;
using Game.Runtime.Audio;
using Game.Runtime.Rendering;
using UnityEngine;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// Draws the weather that <see cref="WeatherDirector"/> decides. Each frame it blends the calm weathers and the
    /// boss's weather into one <see cref="WeatherPreset"/>, shows it on the <see cref="Backdrop"/>, runs the
    /// <see cref="WeatherEffects"/> and sets the rain sound. Looks are found by weather key; an unknown calm key gets the
    /// partly cloudy look and an unknown boss key the storm. Only reads the director: all decisions stay in Core.
    /// </summary>
    public sealed class WeatherPresenter : IDisposable
    {
        const float ActivateSeconds = 0.8f;   // rain, lightning and fire fade in when the storm breaks...
        const float DeactivateSeconds = 1.2f; // ...and out when the fight ends

        readonly WeatherDirector _director;
        readonly ProceduralSfx _sfx;
        readonly Backdrop _backdrop;
        readonly WeatherEffects _effects;
        readonly Dictionary<string, WeatherPreset> _presets;
        readonly WeatherPreset _calmFallback;
        readonly WeatherPreset _bossFallback;
        readonly WeatherPreset _calm = new WeatherPreset();
        readonly WeatherPreset _shown = new WeatherPreset();
        float _active;

        public WeatherPresenter(WeatherDirector director, Transform parent, Camera camera, ProceduralSfx sfx)
        {
            _director = director ?? throw new ArgumentNullException(nameof(director));
            _sfx = sfx;
            _presets = WeatherPresets.CreateDefault();
            _calmFallback = _presets[WeatherKeys.Fair];
            _bossFallback = _presets[WeatherKeys.Storm];
            _backdrop = new Backdrop(parent, camera);
            _effects = new WeatherEffects(parent, camera, sfx);
        }

        /// <summary>Advances and draws the weather. Scaled time: everything freezes, and the rain goes quiet, while paused.</summary>
        public void Update(float time, float deltaTime)
        {
            _director.Update(deltaTime);

            var from = Find(_director.CalmFrom, _calmFallback);
            var to = Find(_director.CalmTo, _calmFallback);
            WeatherPreset.Lerp(from, to, Smooth(_director.CalmBlend), _calm);

            var boss = _director.BossWeather == null ? _calm : Find(_director.BossWeather, _bossFallback);
            WeatherPreset.Lerp(_calm, boss, Smooth(_director.BossStrength), _shown);

            bool storm = _director.StormActive;
            _active = Mathf.MoveTowards(_active, storm ? 1f : 0f, deltaTime / (storm ? ActivateSeconds : DeactivateSeconds));

            _effects.Update(_shown, storm, _active, time, deltaTime);
            _backdrop.Apply(_shown, _effects.Flash);
            _backdrop.Update(time, deltaTime);

            // No time passing means paused (also under Settings opened from the pause screen, where sounds are heard).
            _sfx.SetRain(deltaTime > 0f ? _effects.RainAmount : 0f);
        }

        public void Dispose()
        {
            _backdrop.Dispose();
            _effects.Dispose();
        }

        WeatherPreset Find(string key, WeatherPreset fallback) =>
            key != null && _presets.TryGetValue(key, out var preset) ? preset : fallback;

        static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
