using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Game.Runtime.Evil
{
    public enum EvilSound
    {
        Spawn, Giggle, Whisper, Laugh, Growl, Scream, Explosion, Teleport, Split, Hit, Steal, Dash, Poof,
    }

    /// <summary>
    /// Evil bubble sounds, looked up by the definition's <c>AudioKey</c>: a clip at
    /// <c>Resources/Audio/Evil/&lt;AudioKey&gt;/&lt;sound&gt;</c> (e.g. <c>Audio/Evil/evil.lucifer/laugh</c>) plays when it exists;
    /// otherwise a placeholder synthesized at startup does. Own AudioSources, so master volume, mute and pause apply.
    /// </summary>
    public sealed class EvilAudio : IDisposable
    {
        const string PathFormat = "Audio/Evil/{0}/{1}";
        const int SampleRate = 44100;
        const int Voices = 4;
        const float GiggleInterval = 0.45f; // the Imp changes direction often: don't giggle on every turn

        static readonly int SoundCount = Enum.GetValues(typeof(EvilSound)).Length;

        readonly AudioSource[] _sources = new AudioSource[Voices];
        readonly AudioClip[] _placeholders;
        readonly Dictionary<string, AudioClip[]> _clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, bool[]> _looked = new Dictionary<string, bool[]>();
        int _nextVoice;
        float _lastGiggle = -10f;

        public EvilAudio(GameObject host)
        {
            for (int i = 0; i < Voices; i++)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _sources[i] = source;
            }

            _placeholders = new AudioClip[SoundCount];
            _placeholders[(int)EvilSound.Spawn] = Synth("Evil Spawn", 0.45f, 0.35f, (t, u, n) => Saw(Chirp(t, 150f, 85f, 0.45f)) * 0.5f + Sine(Chirp(t, 75f, 60f, 0.45f)) * Vibrato(t, 6f, 0.4f));
            _placeholders[(int)EvilSound.Giggle] = Synth("Evil Giggle", 0.36f, 0.3f, (t, u, n) => Pulses(t, 0.09f, 0.6f) * Sine(Chirp(t % 0.09f, 1700f, 1250f, 0.09f)));
            _placeholders[(int)EvilSound.Whisper] = Synth("Evil Whisper", 0.7f, 0.35f, (t, u, n) => n * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 7f)) * Mathf.Sin(u * Mathf.PI));
            _placeholders[(int)EvilSound.Laugh] = Synth("Evil Laugh", 0.95f, 0.55f, (t, u, n) => Pulses(t, 0.22f, 0.7f) * (Saw(Chirp(t, 130f, 85f, 0.95f)) * 0.7f + n * 0.25f));
            _placeholders[(int)EvilSound.Growl] = Synth("Evil Growl", 0.55f, 0.5f, (t, u, n) => (Saw(70f * t) * 0.7f + n * 0.4f) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 24f)));
            _placeholders[(int)EvilSound.Scream] = Synth("Evil Scream", 1f, 0.4f, (t, u, n) => Square(Chirp(t, 950f, 420f, 1f) * (1f + 0.04f * Mathf.Sin(t * 2f * Mathf.PI * 9f))) * 0.6f + n * 0.25f);
            _placeholders[(int)EvilSound.Explosion] = Synth("Evil Explosion", 0.9f, 0.7f, ExplosionSample());
            _placeholders[(int)EvilSound.Teleport] = Synth("Evil Teleport", 0.35f, 0.35f, (t, u, n) => Sine(Chirp(t, 300f, 1900f, 0.35f)) * Vibrato(t, 30f, 0.5f));
            _placeholders[(int)EvilSound.Split] = Synth("Evil Split", 0.3f, 0.45f, (t, u, n) => Pulses(t, 0.13f, 0.6f) * (Sine(Chirp(t % 0.13f, 900f, 260f, 0.13f)) + n * 0.3f));
            _placeholders[(int)EvilSound.Hit] = Synth("Evil Hit", 0.14f, 0.55f, (t, u, n) => Sine(Chirp(t, 240f, 110f, 0.14f)) + n * 0.35f);
            _placeholders[(int)EvilSound.Steal] = Synth("Evil Steal", 0.4f, 0.4f, (t, u, n) => Square(Chirp(t, 700f, 180f, 0.4f)) * 0.5f);
            _placeholders[(int)EvilSound.Poof] = Synth("Evil Poof", 0.22f, 0.3f, PoofSample());
            _placeholders[(int)EvilSound.Dash] = Synth("Evil Dash", 0.3f, 0.4f, (t, u, n) => n * Mathf.Sin(u * Mathf.PI) + Sine(Chirp(t, 200f, 600f, 0.3f)) * 0.3f);
        }

        public void Play(string audioKey, EvilSound sound, float pitch = 1f, float volume = 1f)
        {
            if (sound == EvilSound.Giggle)
            {
                if (Time.time - _lastGiggle < GiggleInterval) return;
                _lastGiggle = Time.time;
            }

            var clip = ClipFor(audioKey ?? string.Empty, sound);
            if (clip == null) return;

            var source = _sources[_nextVoice];
            _nextVoice = (_nextVoice + 1) % Voices;
            source.pitch = pitch * Random.Range(0.95f, 1.05f);
            source.PlayOneShot(clip, volume);
        }

        public void Dispose()
        {
            foreach (var clip in _placeholders) Object.Destroy(clip);
        }

        AudioClip ClipFor(string audioKey, EvilSound sound)
        {
            if (!_clips.TryGetValue(audioKey, out var clips))
            {
                clips = new AudioClip[SoundCount];
                _clips.Add(audioKey, clips);
                _looked.Add(audioKey, new bool[SoundCount]);
            }

            int index = (int)sound;
            var looked = _looked[audioKey];
            if (!looked[index])
            {
                looked[index] = true;
                if (audioKey.Length > 0)
                    clips[index] = Resources.Load<AudioClip>(string.Format(PathFormat, audioKey, sound.ToString().ToLowerInvariant()));
            }

            return clips[index] != null ? clips[index] : _placeholders[index];
        }

        // ---- Placeholder synthesis ----------------------------------------------------------------

        /// <param name="sample">(seconds, 0..1 progress, white noise -1..1) → sample before the fade-in/out envelope.</param>
        static AudioClip Synth(string name, float duration, float volume, Func<float, float, float, float> sample)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var random = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                float noise = (float)random.NextDouble() * 2f - 1f;
                float attack = Mathf.Min(1f, i / (0.005f * SampleRate));
                float release = Mathf.Min(1f, (count - i) / (0.04f * SampleRate));
                data[i] = Mathf.Clamp(sample(t, u, noise), -1f, 1f) * attack * release * volume;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static Func<float, float, float, float> ExplosionSample()
        {
            float low = 0f;
            return (t, u, n) =>
            {
                low += (n - low) * 0.08f; // one-pole low-pass: a rumble, not a hiss
                float decay = Mathf.Pow(1f - u, 2.5f);
                return (low * 3f + Sine(Chirp(t, 90f, 35f, 0.9f)) * 0.6f) * decay;
            };
        }

        /// <summary>A soft, airy "pff": low-passed noise with a quick swell and a smooth tail, no pitch.</summary>
        static Func<float, float, float, float> PoofSample()
        {
            float low = 0f;
            return (t, u, n) =>
            {
                low += (n - low) * 0.18f;
                float swell = u < 0.15f ? u / 0.15f : Mathf.Pow(1f - (u - 0.15f) / 0.85f, 2f);
                return low * 2.2f * swell;
            };
        }

        /// <summary>Phase in cycles of a linear sweep from <paramref name="from"/> to <paramref name="to"/> Hz.</summary>
        static float Chirp(float t, float from, float to, float duration) => from * t + (to - from) * t * t / (2f * duration);

        static float Sine(float cycles) => Mathf.Sin(cycles * 2f * Mathf.PI);
        static float Saw(float cycles) => 2f * (cycles - Mathf.Floor(cycles + 0.5f));
        static float Square(float cycles) => Sine(cycles) >= 0f ? 1f : -1f;
        static float Vibrato(float t, float hz, float depth) => 1f - depth + depth * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * hz));

        /// <summary>Repeating syllables: on for <paramref name="duty"/> of each <paramref name="period"/>, with soft edges.</summary>
        static float Pulses(float t, float period, float duty)
        {
            float phase = (t % period) / (period * duty);
            return phase >= 1f ? 0f : Mathf.Sin(phase * Mathf.PI);
        }
    }
}
