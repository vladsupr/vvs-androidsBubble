using Game.Runtime.Evil;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>Owns the canvas, the safe-area container and every screen.</summary>
    public sealed class UiRoot
    {
        readonly RectTransform _safeArea;
        readonly RectTransform _overlaySafeArea;

        public UiRoot(Transform parent)
        {
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas(parent, "UI");

            // First child = drawn first: spawn flashes sit above the 3D scene but below the HUD and all screens.
            SpawnFlashes = new SpawnFlashes(UiFactory.CreateRect(canvas.transform, "Spawn Flashes", Vector2.zero, Vector2.one));

            // The red "life lost" glow covers the whole screen, edges included, below the HUD.
            EdgeFlash = new EdgeFlash(UiFactory.CreateRect(canvas.transform, "Edge Flash", Vector2.zero, Vector2.one));

            _safeArea = UiFactory.CreateRect(canvas.transform, "Safe Area", Vector2.zero, Vector2.one);

            Hud = new HudScreen(_safeArea);
            MainMenu = new MainMenuScreen(_safeArea);
            HighScores = new HighScoresScreen(_safeArea);
            GameOver = new GameOverScreen(_safeArea);

            // Evil intros, warnings and flashes: above the HUD, below the popups.
            EvilBanner = new EvilIntroBanner(UiFactory.CreateRect(canvas.transform, "Evil Overlays", Vector2.zero, Vector2.one));

            // Popups draw on top of every screen...
            Popups = new ComicPopups(UiFactory.CreateRect(canvas.transform, "Popups", Vector2.zero, Vector2.one));

            // ...except the full-screen pause glass, which covers everything.
            Pause = new PauseScreen(canvas.transform);

            // Settings can open from the pause screen, so it sits above the glass (in its own safe-area container).
            _overlaySafeArea = UiFactory.CreateRect(canvas.transform, "Overlay Safe Area", Vector2.zero, Vector2.one);
            Settings = new SettingsScreen(_overlaySafeArea);

            // The ad offer dims the main menu or the game-over screen it was opened from.
            AdOffer = new AdOfferScreen(canvas.transform);

            // Purchase and restore messages, above everything (Settings and the ad offer included).
            Messages = new ComicPopups(UiFactory.CreateRect(canvas.transform, "Messages", Vector2.zero, Vector2.one));
        }

        public ComicPopups Popups { get; }
        public SpawnFlashes SpawnFlashes { get; }
        public EdgeFlash EdgeFlash { get; }
        public EvilIntroBanner EvilBanner { get; }

        public HudScreen Hud { get; }
        public MainMenuScreen MainMenu { get; }
        public HighScoresScreen HighScores { get; }
        public GameOverScreen GameOver { get; }
        public SettingsScreen Settings { get; }
        public PauseScreen Pause { get; }
        public AdOfferScreen AdOffer { get; }

        /// <summary>Messages that outlive screen changes (cleared by nothing but time).</summary>
        public ComicPopups Messages { get; }

        public void HideAll()
        {
            Hud.Hide();
            MainMenu.Hide();
            HighScores.Hide();
            GameOver.Hide();
            Settings.Hide();
            Pause.Hide();
            AdOffer.Hide();
        }

        /// <summary>Keeps all UI clear of notches, rounded corners and the home indicator.</summary>
        public void ApplySafeArea(Rect safe, Vector2Int screenSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0) return;
            var min = new Vector2(safe.xMin / screenSize.x, safe.yMin / screenSize.y);
            var max = new Vector2(safe.xMax / screenSize.x, safe.yMax / screenSize.y);
            UiFactory.Stretch(_safeArea, min, max);
            UiFactory.Stretch(Pause.Content, min, max);
            UiFactory.Stretch(_overlaySafeArea, min, max);
            UiFactory.Stretch(AdOffer.Content, min, max);
        }
    }
}
