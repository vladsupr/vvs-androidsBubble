using System;
using Game.Core;
using Game.Core.Drops;
using Game.Runtime.Audio;
using Game.Runtime.Platform;
using Game.Runtime.Rendering;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Drops
{
    /// <summary>
    /// Shows drops (falling items such as the health drop) by reacting to the game's event stream, like
    /// <see cref="Evil.EvilPresenter"/>: the views follow <see cref="TapPopGame.Drops"/>; a catch gives a gold burst,
    /// a "+1" popup, a chime, a light tap of the haptics and, for a gained life, a heart flying into the HUD row.
    /// </summary>
    public sealed class DropPresenter : IDisposable
    {
        const float PopupScale = 0.8f;
        const int BurstEmbers = 16;

        readonly TapPopGame _game;
        readonly CameraRig _cameraRig;
        readonly Effects _effects;
        readonly ComicPopups _popups;
        readonly HudScreen _hud;
        readonly ProceduralSfx _sfx;
        readonly IHaptics _haptics;
        readonly DropViews _views;
        Vector2 _origin;
        Vector2 _lastCatchScreen;
        bool _hasCatch;

        public DropPresenter(TapPopGame game, Transform parent, CameraRig cameraRig, Effects effects, UiRoot ui,
            ProceduralSfx sfx, IHaptics haptics)
        {
            _game = game;
            _cameraRig = cameraRig;
            _effects = effects;
            _popups = ui.Popups;
            _hud = ui.Hud;
            _sfx = sfx;
            _haptics = haptics;
            _views = new DropViews(parent);

            _game.Event += OnGameEvent;
        }

        public void Dispose() => _game.Event -= OnGameEvent;

        /// <param name="deltaTime">Scaled time, so views freeze while paused.</param>
        public void Update(Vector2 origin, float deltaTime)
        {
            _origin = origin;
            _views.Sync(_game.Drops, origin, _cameraRig.Camera.transform.position, deltaTime);
        }

        /// <summary>Leaving or restarting a run.</summary>
        public void Clear()
        {
            _views.Clear();
            _hasCatch = false;
        }

        /// <summary>Development key H: a health drop right away.</summary>
        public void ForceHealthDrop() => _game.ForceDrop(DropDefaults.Health);

        void OnGameEvent(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.DropCollected:
                    if (e.Drop != null) OnCollected(e.Drop);
                    break;
                case GameEventKind.LifeGained:
                    if (_hasCatch) _hud.FlyHeartToLives(_lastCatchScreen, e.Value);
                    _hasCatch = false;
                    break;
                case GameEventKind.DropMissed:
                    // Quiet on purpose: the view fades out by itself (DropViews), no sound, no haptics.
                    break;
            }
        }

        void OnCollected(Drop drop)
        {
            _views.Collect(drop);

            var world = new Vector3(_origin.x + drop.X, _origin.y + drop.Y, 0f);
            var look = _views.LookFor(drop.Definition);
            Vector2 screen = _cameraRig.Camera.WorldToScreenPoint(world);

            _effects.Embers(world, drop.Radius * 2.2f, look.Body, BurstEmbers);
            _popups.Spawn(screen, "+1", look.Blink, PopupScale);
            _sfx.Chime();
            _haptics.Light();

            _lastCatchScreen = screen;
            _hasCatch = true;
        }
    }
}
