using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.Audio
{
    /// <summary>
    /// Cartoon sound effects synthesized at startup (pitch sweeps), so the sample needs no audio files, plus the
    /// weather's thunder, volcano rumble and rain loop (filtered noise). Replace with real AudioClips whenever you like.
    /// Every source follows <c>AudioListener.volume</c> (volume and mute) and <c>AudioListener.pause</c>.
    /// </summary>
    public sealed class ProceduralSfx : IDisposable
    {
        const int SampleRate = 44100;

        /// <summary>The spawn tick sits far below the other sounds: background texture, not an event.</summary>
        const float TickVolume = 0.12f;

        /// <summary>The rain loop's volume in a downpour: a soft bed under the game's sounds.</summary>
        const float RainVolume = 0.35f;

        readonly AudioSource _source;
        readonly AudioSource _tickSource; // separate, so retuning one never warbles sounds still playing on the other
        readonly AudioClip _pop;
        readonly AudioClip _sad;
        readonly AudioClip _gameOver;
        readonly AudioClip _tick;
        readonly AudioClip _chime;
        readonly AudioSource _weatherSource; // thunder and rumbles, at a fixed pitch
        readonly AudioSource _rainSource;    // the rain loop
        readonly AudioClip _thunderNear;
        readonly AudioClip _thunderFar;
        readonly AudioClip _rumble;
        readonly AudioClip _rain;
        bool _raining;

        public ProceduralSfx(GameObject host)
        {
            _source = CreateSource(host);
            _tickSource = CreateSource(host);

            _pop = CreateSweep("Pop", 0.11f, 1100f, 250f, 0.5f, vibrato: 0f, noise: 0.35f, seed: 1);
            _sad = CreateSweep("Sad", 0.4f, 320f, 110f, 0.45f, vibrato: 0.08f, noise: 0f, seed: 2);
            _gameOver = CreateSweep("GameOver", 0.9f, 280f, 55f, 0.5f, vibrato: 0.1f, noise: 0.05f, seed: 3);
            _tick = CreateSweep("Tick", 0.025f, 3200f, 2600f, 0.5f, vibrato: 0f, noise: 0.2f, seed: 4);
            _chime = CreateChime();

            _weatherSource = CreateSource(host);
            _rainSource = CreateSource(host);
            _thunderNear = CreateThunder("Thunder (near)", near: true, seed: 5);
            _thunderFar = CreateThunder("Thunder (far)", near: false, seed: 6);
            _rumble = CreateRumble();
            _rain = CreateRainLoop();
            _rainSource.clip = _rain;
            _rainSource.loop = true;
        }

        public void Pop() => Play(_pop, UnityEngine.Random.Range(0.85f, 1.35f));
        public void Sad() => Play(_sad, UnityEngine.Random.Range(0.9f, 1.1f));
        public void GameOver() => Play(_gameOver, 1f);

        /// <summary>Bright rising sparkle when a drop is caught.</summary>
        public void Chime() => Play(_chime, UnityEngine.Random.Range(0.98f, 1.04f));

        /// <summary>Very quiet click when a target appears.</summary>
        public void Tick()
        {
            _tickSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            _tickSource.PlayOneShot(_tick, TickVolume);
        }

        /// <summary>Thunder after a lightning strike: a sharp crack and a loud roll when <paramref name="near"/>, else a muffled distant roll.</summary>
        public void Thunder(bool near) => _weatherSource.PlayOneShot(near ? _thunderNear : _thunderFar, near ? 1f : 0.8f);

        /// <summary>A deep boom for a volcano eruption.</summary>
        public void Rumble() => _weatherSource.PlayOneShot(_rumble, 0.9f);

        /// <summary>
        /// Sets the rain loop to <paramref name="amount"/> (0 = silent and stopped, 1 = a downpour). Call it every frame
        /// with the rain on screen, so the sound fades in and out with it.
        /// </summary>
        public void SetRain(float amount)
        {
            float volume = RainVolume * Mathf.Clamp01(amount);
            if (volume < 0.002f)
            {
                if (!_raining) return;
                _raining = false;
                _rainSource.Stop();
                return;
            }

            _rainSource.volume = volume;
            if (_raining) return;
            _raining = true;
            _rainSource.Play();
        }

        public void Dispose()
        {
            Object.Destroy(_pop);
            Object.Destroy(_sad);
            Object.Destroy(_gameOver);
            Object.Destroy(_tick);
            Object.Destroy(_chime);
            Object.Destroy(_thunderNear);
            Object.Destroy(_thunderFar);
            Object.Destroy(_rumble);
            Object.Destroy(_rain);
        }

        static AudioSource CreateSource(GameObject host)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        void Play(AudioClip clip, float pitch)
        {
            _source.pitch = pitch;
            _source.PlayOneShot(clip);
        }

        /// <summary>Four bell-like notes rising in an arpeggio (E6, G#6, B6, then E7 ringing on), each with a soft octave overtone.</summary>
        static AudioClip CreateChime()
        {
            const float duration = 0.7f;
            const float volume = 0.32f;
            float[] notes = { 1318.5f, 1661.2f, 1975.5f, 2637f };
            const float step = 0.055f; // seconds between note onsets

            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * step * SampleRate);
                float decay = n == notes.Length - 1 ? 5f : 9f; // the last note rings on
                for (int i = start; i < count; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    float attack = Mathf.Min(1f, t / 0.003f);
                    float envelope = attack * Mathf.Exp(-decay * t);
                    double phase = 2.0 * Math.PI * notes[n] * t;
                    data[i] += (float)(Math.Sin(phase) + 0.3 * Math.Sin(2.0 * phase)) * envelope * volume * 0.5f;
                }
            }

            // Gentle fade at the very end so the clip never clicks off.
            int tail = Mathf.RoundToInt(0.05f * SampleRate);
            for (int i = 0; i < tail; i++) data[count - 1 - i] *= i / (float)tail;

            var clip = AudioClip.Create("Chime", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Thunder: rolls of low-passed noise that swell and die away, flickering slowly; a near strike adds a bright
        /// crack at the start and keeps more of the high end. Kept above 150 Hz enough to be heard on phone speakers.
        /// </summary>
        static AudioClip CreateThunder(string name, bool near, int seed)
        {
            const float duration = 3.2f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var random = new System.Random(seed);

            const int rolls = 4;
            var rollStart = new float[rolls];
            var rollLength = new float[rolls];
            var rollLevel = new float[rolls];
            for (int r = 0; r < rolls; r++)
            {
                rollStart[r] = r == 0 ? 0f : 0.15f + (float)random.NextDouble() * 1.5f;
                rollLength[r] = 0.5f + (float)random.NextDouble() * 0.9f;
                rollLevel[r] = r == 0 ? 1f : 0.45f + (float)random.NextDouble() * 0.45f;
            }

            float roar = OnePole(near ? 700f : 380f);
            float flutter = OnePole(9f);
            float crackBand = OnePole(2500f);
            float low1 = 0f, low2 = 0f, slow = 0f, crackLow = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low1 += roar * (white - low1);
                low2 += roar * (low1 - low2);                  // two poles: a deep, soft roar
                slow += flutter * (white - slow);              // a slow random flicker in the loudness

                float envelope = 0f;
                for (int r = 0; r < rolls; r++)
                {
                    float rt = t - rollStart[r];
                    if (rt < 0f) continue;
                    envelope += rollLevel[r] * Mathf.Min(1f, rt / 0.08f) * Mathf.Exp(-rt / rollLength[r]);
                }

                float sample = (low2 * 0.7f + low1 * 0.3f) * envelope * (1f + slow * 6f);
                if (near)
                {
                    crackLow += crackBand * (white - crackLow);
                    sample += crackLow * Mathf.Exp(-t / 0.05f) * 0.6f; // the crack
                }
                data[i] = sample;
            }

            FadeOut(data, 0.4f);
            Normalize(data, near ? 0.9f : 0.7f);
            return CreateClip(name, data);
        }

        /// <summary>A volcano's deep boom: a falling low tone and rumbling noise, saturated so its overtones reach phone speakers.</summary>
        static AudioClip CreateRumble()
        {
            const float duration = 1.8f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var random = new System.Random(8);
            float rumbleBand = OnePole(420f);
            float low = 0f;
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float hz = Mathf.Lerp(72f, 36f, Mathf.Min(1f, t / 1.2f));
                phase += 2.0 * Math.PI * hz / SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += rumbleBand * (white - low);

                float attack = Mathf.Min(1f, t / 0.03f);
                float boom = (float)Math.Sin(phase) * Mathf.Exp(-t / 0.6f);
                float rumble = low * 3f * Mathf.Exp(-t / 0.5f);
                data[i] = (float)Math.Tanh((boom + rumble) * 2.2f * attack);
            }

            FadeOut(data, 0.3f);
            Normalize(data, 0.85f);
            return CreateClip("Rumble", data);
        }

        /// <summary>
        /// A seamless rain loop: a band of soft hiss, a low wash and sparse droplet ticks. Its ends are crossfaded
        /// (equal power), so it loops without a click or a gap.
        /// </summary>
        static AudioClip CreateRainLoop()
        {
            const float loopSeconds = 3f;
            const float crossfadeSeconds = 0.5f;
            int loop = Mathf.CeilToInt(loopSeconds * SampleRate);
            int crossfade = Mathf.CeilToInt(crossfadeSeconds * SampleRate);
            var raw = new float[loop + crossfade];
            var random = new System.Random(21);

            float hissTop = OnePole(3800f), hissBottom = OnePole(450f), washBand = OnePole(260f);
            float dropDecay = Mathf.Exp(-1f / (0.006f * SampleRate));
            float top = 0f, bottom = 0f, wash = 0f, drop = 0f, dropHz = 0f;
            double dropPhase = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                top += hissTop * (white - top);
                bottom += hissBottom * (top - bottom);
                wash += washBand * (white - wash);

                if (random.NextDouble() < 60.0 / SampleRate)
                {
                    drop = 0.3f + (float)random.NextDouble() * 0.7f;
                    dropHz = 1800f + (float)random.NextDouble() * 2600f;
                }
                drop *= dropDecay;
                dropPhase += 2.0 * Math.PI * dropHz / SampleRate;

                raw[i] = (top - bottom) * 1.2f + wash * 1.6f + (float)Math.Sin(dropPhase) * drop * 0.1f;
            }

            var data = new float[loop];
            for (int i = 0; i < loop; i++)
            {
                if (i >= crossfade)
                {
                    data[i] = raw[i];
                    continue;
                }
                float w = i / (float)crossfade; // the loop's end runs on into its start
                data[i] = raw[i] * Mathf.Sqrt(w) + raw[i + loop] * Mathf.Sqrt(1f - w);
            }

            Normalize(data, 0.7f);
            return CreateClip("Rain", data);
        }

        /// <summary>Coefficient of a one-pole low-pass filter at <paramref name="hz"/>.</summary>
        static float OnePole(float hz) => 1f - Mathf.Exp(-2f * Mathf.PI * hz / SampleRate);

        static void FadeOut(float[] data, float seconds)
        {
            int tail = Mathf.Min(data.Length, Mathf.RoundToInt(seconds * SampleRate));
            for (int i = 0; i < tail; i++) data[data.Length - 1 - i] *= i / (float)tail;
        }

        static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            if (max <= 0f) return;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        static AudioClip CreateClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateSweep(string name, float duration, float startHz, float endHz, float volume,
            float vibrato, float noise, int seed)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var random = new System.Random(seed);
            double phase = 0;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float hz = Mathf.Lerp(startHz, endHz, 1f - (1f - t) * (1f - t));
                hz *= 1f + vibrato * Mathf.Sin(2f * Mathf.PI * 14f * i / SampleRate);
                phase += 2.0 * Math.PI * hz / SampleRate;

                float attack = Mathf.Min(1f, i / (0.004f * SampleRate));
                float envelope = attack * (1f - t) * (1f - t);
                float crackle = noise * ((float)random.NextDouble() * 2f - 1f) * Mathf.Pow(1f - t, 4f);
                data[i] = ((float)Math.Sin(phase) + crackle) * envelope * volume;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
