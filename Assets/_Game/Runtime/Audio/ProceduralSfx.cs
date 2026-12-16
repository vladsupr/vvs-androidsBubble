using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.Audio
{
    /// <summary>
    /// Cartoon sound effects synthesized at startup (pitch sweeps), so the sample needs no audio files.
    /// Replace with real AudioClips whenever you like.
    /// </summary>
    public sealed class ProceduralSfx : IDisposable
    {
        const int SampleRate = 44100;

        /// <summary>The spawn tick sits far below the other sounds: background texture, not an event.</summary>
        const float TickVolume = 0.12f;

        readonly AudioSource _source;
        readonly AudioSource _tickSource; // separate, so retuning one never warbles sounds still playing on the other
        readonly AudioClip _pop;
        readonly AudioClip _sad;
        readonly AudioClip _gameOver;
        readonly AudioClip _tick;

        public ProceduralSfx(GameObject host)
        {
            _source = CreateSource(host);
            _tickSource = CreateSource(host);

            _pop = CreateSweep("Pop", 0.11f, 1100f, 250f, 0.5f, vibrato: 0f, noise: 0.35f, seed: 1);
            _sad = CreateSweep("Sad", 0.4f, 320f, 110f, 0.45f, vibrato: 0.08f, noise: 0f, seed: 2);
            _gameOver = CreateSweep("GameOver", 0.9f, 280f, 55f, 0.5f, vibrato: 0.1f, noise: 0.05f, seed: 3);
            _tick = CreateSweep("Tick", 0.025f, 3200f, 2600f, 0.5f, vibrato: 0f, noise: 0.2f, seed: 4);
        }

        public void Pop() => Play(_pop, UnityEngine.Random.Range(0.85f, 1.35f));
        public void Sad() => Play(_sad, UnityEngine.Random.Range(0.9f, 1.1f));
        public void GameOver() => Play(_gameOver, 1f);

        /// <summary>Very quiet click when a target appears.</summary>
        public void Tick()
        {
            _tickSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            _tickSource.PlayOneShot(_tick, TickVolume);
        }

        public void Dispose()
        {
            Object.Destroy(_pop);
            Object.Destroy(_sad);
            Object.Destroy(_gameOver);
            Object.Destroy(_tick);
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
