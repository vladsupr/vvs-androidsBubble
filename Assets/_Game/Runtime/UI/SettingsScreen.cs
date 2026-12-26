using System;
using Game.Core.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// Sound volume slider, sound on/off and vibration on/off, then RESTORE PURCHASES and PRIVACY OPTIONS (each shown
    /// only when it applies, stacked from the slot below VIBRATION).
    /// </summary>
    public sealed class SettingsScreen : UiScreen
    {
        const float FirstStoreSlotTop = 0.38f;
        const float SlotHeight = 0.08f;
        const float SlotStep = 0.11f;

        readonly Slider _volume;
        readonly Text _volumeValue;
        readonly Button _sound;
        readonly Text _soundLabel;
        readonly Button _vibration;
        readonly Text _vibrationLabel;
        readonly Button _restore;
        readonly Button _privacy;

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

            _restore = UiFactory.CreateButton(Root, MonetizationText.RestorePurchases, Vector2.zero, Vector2.one,
                UiTheme.SecondaryButton, () => RestoreClicked?.Invoke());
            _privacy = UiFactory.CreateButton(Root, MonetizationText.PrivacyOptions, Vector2.zero, Vector2.one,
                UiTheme.SecondaryButton, () => PrivacyClicked?.Invoke());
            SetStoreButtons(false, false);

            UiFactory.CreateButton(Root, "BACK", new Vector2(0.15f, 0.06f), new Vector2(0.85f, 0.14f),
                UiTheme.SecondaryButton, () => BackClicked?.Invoke());
        }

        public event Action<float> VolumeChanged;
        public event Action SoundToggled;
        public event Action VibrationToggled;
        public event Action BackClicked;
        public event Action RestoreClicked;
        public event Action PrivacyClicked;

        /// <summary>Shows only the store buttons that apply, stacked from the slot below VIBRATION.</summary>
        public void SetStoreButtons(bool restorePurchases, bool privacyOptions)
        {
            _restore.gameObject.SetActive(restorePurchases);
            _privacy.gameObject.SetActive(privacyOptions);
            PlaceInSlot(_restore, 0);
            PlaceInSlot(_privacy, restorePurchases ? 1 : 0);
        }

        static void PlaceInSlot(Button button, int slot)
        {
            float top = FirstStoreSlotTop - slot * SlotStep;
            UiFactory.Stretch((RectTransform)button.transform, new Vector2(0.15f, top - SlotHeight), new Vector2(0.85f, top));
        }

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
