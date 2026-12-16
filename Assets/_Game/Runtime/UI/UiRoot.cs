using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>Owns the canvas, the safe-area container and every screen.</summary>
    public sealed class UiRoot
    {
        readonly RectTransform _safeArea;

        public UiRoot(Transform parent)
        {
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas(parent, "UI");

            // First child = drawn first: spawn flashes sit above the 3D scene but below the HUD and all screens.
            SpawnFlashes = new SpawnFlashes(UiFactory.CreateRect(canvas.transform, "Spawn Flashes", Vector2.zero, Vector2.one));

            _safeArea = UiFactory.CreateRect(canvas.transform, "Safe Area", Vector2.zero, Vector2.one);

            Hud = new HudScreen(_safeArea);
            MainMenu = new MainMenuScreen(_safeArea);
            HighScores = new HighScoresScreen(_safeArea);
            GameOver = new GameOverScreen(_safeArea);
            Settings = new SettingsScreen(_safeArea);

            // Popups draw on top of every screen...
            Popups = new ComicPopups(UiFactory.CreateRect(canvas.transform, "Popups", Vector2.zero, Vector2.one));

            // ...except the full-screen pause glass, which covers everything.
            Pause = new PauseScreen(canvas.transform);
        }

        public ComicPopups Popups { get; }
        public SpawnFlashes SpawnFlashes { get; }

        public HudScreen Hud { get; }
        public MainMenuScreen MainMenu { get; }
        public HighScoresScreen HighScores { get; }
        public GameOverScreen GameOver { get; }
        public SettingsScreen Settings { get; }
        public PauseScreen Pause { get; }

        public void HideAll()
        {
            Hud.Hide();
            MainMenu.Hide();
            HighScores.Hide();
            GameOver.Hide();
            Settings.Hide();
            Pause.Hide();
        }

        /// <summary>Keeps all UI clear of notches, rounded corners and the home indicator.</summary>
        public void ApplySafeArea(Rect safe, Vector2Int screenSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0) return;
            var min = new Vector2(safe.xMin / screenSize.x, safe.yMin / screenSize.y);
            var max = new Vector2(safe.xMax / screenSize.x, safe.yMax / screenSize.y);
            UiFactory.Stretch(_safeArea, min, max);
            UiFactory.Stretch(Pause.Content, min, max);
        }
    }
}
