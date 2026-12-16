using System;

namespace Game.Core
{
    /// <summary>
    /// Player preferences (sound volume, mute, vibration). Setters apply immediately and raise
    /// <see cref="Changed"/>; call <see cref="Save"/> to flush to disk (e.g. when leaving the settings
    /// screen or when the app is paused), so dragging a slider doesn't hit storage every frame.
    /// </summary>
    public sealed class SettingsService
    {
        const string VolumeKey = "settings_volume_pct";
        const string MutedKey = "settings_sound_muted";
        const string VibrationKey = "settings_vibration";

        public const float DefaultVolume = 0.8f;

        readonly IKeyValueStore _store;
        bool _dirty;

        public SettingsService(IKeyValueStore store)
        {
            _store = store;
            Volume = Clamp01(_store.GetInt(VolumeKey, (int)Math.Round(DefaultVolume * 100)) / 100f);
            SoundMuted = _store.GetInt(MutedKey, 0) != 0;
            VibrationEnabled = _store.GetInt(VibrationKey, 1) != 0;
        }

        public event Action Changed;

        /// <summary>Master volume in [0, 1], stored with 1% precision.</summary>
        public float Volume { get; private set; }
        public bool SoundMuted { get; private set; }
        public bool VibrationEnabled { get; private set; }

        /// <summary>Volume to actually play at (0 when muted).</summary>
        public float EffectiveVolume => SoundMuted ? 0f : Volume;

        public void SetVolume(float volume)
        {
            int percent = (int)Math.Round(Clamp01(volume) * 100);
            if (percent == (int)Math.Round(Volume * 100)) return;

            Volume = percent / 100f;
            _store.SetInt(VolumeKey, percent);
            MarkChanged();
        }

        public void SetSoundMuted(bool muted)
        {
            if (muted == SoundMuted) return;
            SoundMuted = muted;
            _store.SetInt(MutedKey, muted ? 1 : 0);
            MarkChanged();
        }

        public void SetVibrationEnabled(bool enabled)
        {
            if (enabled == VibrationEnabled) return;
            VibrationEnabled = enabled;
            _store.SetInt(VibrationKey, enabled ? 1 : 0);
            MarkChanged();
        }

        public void Save()
        {
            if (!_dirty) return;
            _store.Save();
            _dirty = false;
        }

        void MarkChanged()
        {
            _dirty = true;
            Changed?.Invoke();
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
