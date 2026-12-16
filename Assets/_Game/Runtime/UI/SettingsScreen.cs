using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>Sound volume slider, sound on/off and vibration on/off.</summary>
    public sealed class SettingsScreen : UiScreen
    {
        readonly Slider _volume;
        readonly Text _volumeValue;
        readonly Button _sound;
        readonly Text _soundLabel;
        readonly Button _vibration;
        readonly Text _vibrationLabel;

        public SettingsScreen(Transform parent) : base(parent, "Settings")
        {
            UiFactory.CreateText(Root, "Title", "SETTINGS", 96, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.85f), new Vector2(1f, 0.95f));

            // Volume row: label | slider | value
            UiFactory.CreateText(Root, "Volume Label", "Volume", 52, TextAnchor.MiddleLeft,
                new Vector2(0.1f, 0.64f), new Vector2(0.38f, 0.72f));
            _volume = UiFactory.CreateSlider(Root, new Vector2(0.36f, 0.645f), new Vector2(0.76f, 0.715f),
                UiTheme.PrimaryButton, value => VolumeChanged?.Invoke(value));
            _volumeValue = UiFactory.CreateText(Root, "Volume Value", string.Empty, 44, TextAnchor.MiddleRight,
                new Vector2(0.74f, 0.64f), new Vector2(0.92f, 0.72f), UiTheme.MutedText);

            _sound = UiFactory.CreateButton(Root, "SOUND", new Vector2(0.15f, 0.52f), new Vector2(0.85f, 0.60f),
                UiTheme.PrimaryButton, () => SoundToggled?.Invoke());
            _soundLabel = _sound.GetComponentInChildren<Text>();

            _vibration = UiFactory.CreateButton(Root, "VIBRATION", new Vector2(0.15f, 0.41f), new Vector2(0.85f, 0.49f),
                UiTheme.PrimaryButton, () => VibrationToggled?.Invoke());
            _vibrationLabel = _vibration.GetComponentInChildren<Text>();

            UiFactory.CreateButton(Root, "BACK", new Vector2(0.15f, 0.06f), new Vector2(0.85f, 0.14f),
                UiTheme.SecondaryButton, () => BackClicked?.Invoke());
        }

        public event Action<float> VolumeChanged;
        public event Action SoundToggled;
        public event Action VibrationToggled;
        public event Action BackClicked;

        public void Show(float volume, bool soundMuted, bool vibrationEnabled)
        {
            Refresh(volume, soundMuted, vibrationEnabled);
            ShowRoot();
        }

        public void Refresh(float volume, bool soundMuted, bool vibrationEnabled)
        {
            _volume.SetValueWithoutNotify(volume);
            _volume.interactable = !soundMuted;
            _volumeValue.text = soundMuted ? "muted" : $"{Mathf.RoundToInt(volume * 100f)}%";

            _soundLabel.text = soundMuted ? "SOUND: OFF" : "SOUND: ON";
            UiFactory.SetButtonColor(_sound, soundMuted ? UiTheme.SecondaryButton : UiTheme.PrimaryButton);

            _vibrationLabel.text = vibrationEnabled ? "VIBRATION: ON" : "VIBRATION: OFF";
            UiFactory.SetButtonColor(_vibration, vibrationEnabled ? UiTheme.PrimaryButton : UiTheme.SecondaryButton);
        }
    }
}
