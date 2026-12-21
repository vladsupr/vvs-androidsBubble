using System;
using Game.Runtime.Audio;
using UnityEngine;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// The boss weathers' moving parts: <see cref="Rain"/>, <see cref="Lightning"/> and the <see cref="Inferno"/>. All
    /// pooled and created once, all behind the play plane and drawn before the accolades and the bubbles, so they never
    /// cover a bubble or block a tap. Driven with scaled time, so they freeze while the game is paused.
    /// </summary>
    public sealed class WeatherEffects : IDisposable
    {
        readonly Camera _camera;
        readonly Rain _rain;
        readonly Lightning _lightning;
        readonly Inferno _inferno;

        public WeatherEffects(Transform parent, Camera camera, ProceduralSfx sfx)
        {
            _camera = camera;
            var root = new GameObject("Weather").transform;
            root.SetParent(parent, false);
            _rain = new Rain(root, camera);
            _lightning = new Lightning(root, sfx);
            _inferno = new Inferno(root, camera, sfx);
        }

        /// <summary>How much lightning lights up the sky right now: 0 to 1.</summary>
        public float Flash => _lightning.Flash;

        /// <summary>How hard it rains right now: 0 to 1.</summary>
        public float RainAmount { get; private set; }

        /// <param name="weather">The weather on show (a blend of presets).</param>
        /// <param name="stormActive">The boss's weather is at work: lightning strikes and the volcano erupts.</param>
        /// <param name="active">0 to 1: fades rain, flames and embers in when the storm breaks and out when it ends.</param>
        public void Update(WeatherPreset weather, bool stormActive, float active, float time, float deltaTime)
        {
            var view = new SkyView(_camera);

            RainAmount = Mathf.Clamp01(weather.Rain) * active;
            _rain.Update(RainAmount, view, deltaTime);

            _lightning.Update(stormActive && weather.Lightning > 0.5f, view, deltaTime);

            float inferno = Mathf.Clamp01(weather.Inferno);
            _inferno.Update(inferno, inferno * active, stormActive && inferno > 0.5f, view, time, deltaTime);
        }

        public void Dispose()
        {
            _rain.Dispose();
            _lightning.Dispose();
            _inferno.Dispose();
        }
    }
}
