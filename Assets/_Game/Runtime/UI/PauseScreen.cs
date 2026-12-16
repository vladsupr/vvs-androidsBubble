using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// Pause overlay: a blurred snapshot of the scene under a milky, grainy tint (frosted glass), the word
    /// "PAUSED", a resume icon in the same spot as the HUD's pause icon, and a settings (gear) icon top-right.
    /// Covers the whole screen, while its controls stay inside the safe area (<see cref="Content"/>).
    /// </summary>
    public sealed class PauseScreen : UiScreen
    {
        const float GrainTileSize = 192f; // screen pixels per noise tile

        readonly RawImage _glass;
        readonly RawImage _grain;

        public PauseScreen(Transform canvas) : base(canvas, "Pause")
        {
            _glass = UiFactory.CreateRect(Root, "Blurred Scene", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            _glass.raycastTarget = true; // swallows taps so nothing behind the glass reacts

            var frost = UiFactory.CreateRect(Root, "Frost", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            frost.color = new Color(0.86f, 0.9f, 1f, 0.22f);
            frost.raycastTarget = false;

            _grain = UiFactory.CreateRect(Root, "Grain", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            _grain.texture = ProceduralSprites.CreateNoise();
            _grain.color = new Color(1f, 1f, 1f, 0.06f);
            _grain.raycastTarget = false;

            Content = UiFactory.CreateRect(Root, "Content", Vector2.zero, Vector2.one);

            var title = UiFactory.CreateText(Content, "Title", "PAUSED", 150, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.56f), new Vector2(1f, 0.7f));
            var shadow = title.GetComponent<Shadow>(); // added by UiFactory; make it stronger for the big title
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(4f, -6f);

            UiFactory.CreateButton(Content, "RESUME", new Vector2(0.15f, 0.42f), new Vector2(0.85f, 0.5f),
                UiTheme.PrimaryButton, () => ResumeClicked?.Invoke());
            UiFactory.CreateButton(Content, "MAIN MENU", new Vector2(0.15f, 0.31f), new Vector2(0.85f, 0.39f),
                UiTheme.SecondaryButton, () => MainMenuClicked?.Invoke());

            UiFactory.CreateCornerIconButton(Content, "Resume Icon", ProceduralSprites.CreatePlay(),
                HudScreen.PauseIconSize, HudScreen.PauseIconMargin, () => ResumeClicked?.Invoke(), topLeft: true);
            UiFactory.CreateCornerIconButton(Content, "Settings Icon", ProceduralSprites.CreateGear(),
                HudScreen.PauseIconSize, HudScreen.PauseIconMargin, () => SettingsClicked?.Invoke(), topLeft: false);
        }

        public event Action ResumeClicked;
        public event Action MainMenuClicked;
        public event Action SettingsClicked;

        /// <summary>Safe-area container for the controls; kept in sync by <see cref="UiRoot"/>.</summary>
        public RectTransform Content { get; }

        /// <param name="blurredScene">May be null when the snapshot can't be taken yet (app in background); set it later.</param>
        public void Show(Texture blurredScene)
        {
            SetBlurredScene(blurredScene);
            SetControlsVisible(true);
            _grain.uvRect = new Rect(0f, 0f, Screen.width / GrainTileSize, Screen.height / GrainTileSize);
            ShowRoot();
        }

        /// <summary>Hides the title and buttons but keeps the frosted glass, e.g. while Settings is open on top.</summary>
        public void SetControlsVisible(bool visible) => Content.gameObject.SetActive(visible);

        public void SetBlurredScene(Texture blurredScene)
        {
            _glass.texture = blurredScene;
            // Without a snapshot, fall back to a dark tint over the frozen scene instead of a white flash.
            _glass.color = blurredScene != null ? Color.white : new Color(0f, 0f, 0f, 0.45f);
        }
    }
}
