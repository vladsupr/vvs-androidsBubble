using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class SettingsServiceTests
    {
        sealed class MemoryStore : IKeyValueStore
        {
            readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            readonly Dictionary<string, string> _strings = new Dictionary<string, string>();
            public int SaveCount;
            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public string GetString(string key, string defaultValue) => _strings.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetString(string key, string value) => _strings[key] = value;
            public void Save() => SaveCount++;
        }

        [Test]
        public void Defaults_SoundOnAtDefaultVolume_VibrationOn()
        {
            var settings = new SettingsService(new MemoryStore());

            Assert.That(settings.Volume, Is.EqualTo(SettingsService.DefaultVolume).Within(1e-4));
            Assert.That(settings.SoundMuted, Is.False);
            Assert.That(settings.VibrationEnabled, Is.True);
            Assert.That(settings.EffectiveVolume, Is.EqualTo(SettingsService.DefaultVolume).Within(1e-4));
        }

        [Test]
        public void Mute_ZeroesEffectiveVolumeButKeepsVolume()
        {
            var settings = new SettingsService(new MemoryStore());
            settings.SetVolume(0.5f);
            settings.SetSoundMuted(true);

            Assert.That(settings.EffectiveVolume, Is.Zero);
            Assert.That(settings.Volume, Is.EqualTo(0.5f).Within(1e-4));
        }

        [Test]
        public void Volume_IsClampedAndRoundedToPercent()
        {
            var settings = new SettingsService(new MemoryStore());

            settings.SetVolume(1.7f);
            Assert.That(settings.Volume, Is.EqualTo(1f).Within(1e-4));

            settings.SetVolume(-3f);
            Assert.That(settings.Volume, Is.Zero);

            settings.SetVolume(0.333f);
            Assert.That(settings.Volume, Is.EqualTo(0.33f).Within(1e-4));
        }

        [Test]
        public void Changed_FiresOnlyOnRealChanges()
        {
            var settings = new SettingsService(new MemoryStore());
            int changes = 0;
            settings.Changed += () => changes++;

            settings.SetVibrationEnabled(true);   // already on
            settings.SetSoundMuted(false);        // already unmuted
            settings.SetVolume(settings.Volume);  // same value
            Assert.That(changes, Is.Zero);

            settings.SetVibrationEnabled(false);
            settings.SetSoundMuted(true);
            settings.SetVolume(0.2f);
            Assert.That(changes, Is.EqualTo(3));
        }

        [Test]
        public void Save_FlushesOnlyWhenDirty_AndValuesSurviveReload()
        {
            var store = new MemoryStore();
            var settings = new SettingsService(store);

            settings.Save();
            Assert.That(store.SaveCount, Is.Zero, "nothing changed yet");

            settings.SetVolume(0.25f);
            settings.SetSoundMuted(true);
            settings.SetVibrationEnabled(false);
            settings.Save();
            settings.Save();
            Assert.That(store.SaveCount, Is.EqualTo(1));

            var reloaded = new SettingsService(store);
            Assert.That(reloaded.Volume, Is.EqualTo(0.25f).Within(1e-4));
            Assert.That(reloaded.SoundMuted, Is.True);
            Assert.That(reloaded.VibrationEnabled, Is.False);
        }
    }
}
