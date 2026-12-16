using UnityEngine;

namespace Game.Runtime.Audio
{
    /// <summary>
    /// Plays the accolade sound for a tier rank from <c>Resources/Audio/Accolades/accolade-NN</c> (NN = rank + 1).
    /// Own AudioSource, so it follows master volume, mute and pause like every other game sound.
    /// Clips load on first use; a missing clip logs one warning and the accolade simply stays silent.
    /// </summary>
    public sealed class AccoladeAudio
    {
        const string PathFormat = "Audio/Accolades/accolade-{0:00}";
        const float Volume = 0.9f;

        readonly AudioSource _source;
        readonly AudioClip[] _clips;
        readonly bool[] _looked;

        public AccoladeAudio(GameObject host, int tierCount)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _clips = new AudioClip[tierCount];
            _looked = new bool[tierCount];
        }

        public void Play(int rank)
        {
            if (rank < 0 || rank >= _clips.Length) return;

            if (!_looked[rank])
            {
                _looked[rank] = true;
                _clips[rank] = Resources.Load<AudioClip>(string.Format(PathFormat, rank + 1));
                if (_clips[rank] == null)
                    Debug.LogWarning($"[Game] Missing accolade sound Resources/{string.Format(PathFormat, rank + 1)}");
            }

            var clip = _clips[rank];
            if (clip == null) return;

            _source.Stop(); // a newer accolade replaces the previous one, sound included
            _source.PlayOneShot(clip, Volume);
        }
    }
}
