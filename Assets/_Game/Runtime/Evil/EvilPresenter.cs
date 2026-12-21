using System.Collections.Generic;
using Game.Core;
using Game.Core.Evil;
using Game.Runtime.Platform;
using Game.Runtime.Rendering;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Evil
{
    /// <summary>
    /// Everything the player sees and hears of the evil bubbles, driven only by <see cref="VSTapGame.Event"/>:
    /// views, popups, intros and warnings (including the "BOSS" warning), effects, shakes, sounds and the darker sky
    /// while Lucifer is around.
    /// The game rules never call into it.
    /// </summary>
    public sealed class EvilPresenter
    {
        /// <summary>Shown while a (non-boss) evil type is announced. Bosses get the "BOSS" warning instead.</summary>
        const string DefaultWarning = "Something wicked this way comes…";
        const float PointsScale = 1.4f;       // "+30" is bigger than the 0.6 pop words
        const float PopTextScale = 1.5f;      // "LEGENDARY!", "GODLIKE!"
        const float StealScale = 1.2f;
        const float SkyDarkness = 0.7f;

        static readonly Color StealColor = new Color(1f, 0.2f, 0.2f);
        static readonly Color IceColor = new Color(0.65f, 0.9f, 1f);
        static readonly Color WarningFlash = new Color(0.7f, 0f, 0f, 0.35f);

        /// <summary>Debug keys 1-6.</summary>
        static readonly string[] DebugTypes =
        {
            EvilBubbleDefaults.Imp, EvilBubbleDefaults.Wraith, EvilBubbleDefaults.Hydra,
            EvilBubbleDefaults.Hellbomb, EvilBubbleDefaults.WatcherEye, EvilBubbleDefaults.Lucifer,
        };

        readonly VSTapGame _game;
        readonly Camera _camera;
        readonly CameraRig _cameraRig;
        readonly Effects _effects;
        readonly Backdrop _backdrop;
        readonly ComicPopups _popups;
        readonly EvilIntroBanner _banner;
        readonly IHaptics _haptics;
        readonly EvilIntroLog _introLog;
        readonly EvilArt _art;
        readonly EvilAudio _audio;
        readonly EvilBubbleViews _views;
        Vector2 _origin;

        public EvilPresenter(VSTapGame game, Transform parent, RenderAssets assets, CameraRig cameraRig, Effects effects,
            Backdrop backdrop, UiRoot ui, IHaptics haptics, IKeyValueStore store, GameObject audioHost)
        {
            _game = game;
            _cameraRig = cameraRig;
            _camera = cameraRig.Camera;
            _effects = effects;
            _backdrop = backdrop;
            _popups = ui.Popups;
            _banner = ui.EvilBanner;
            _haptics = haptics;
            _introLog = new EvilIntroLog(store);
            _art = new EvilArt();
            _audio = new EvilAudio(audioHost);
            _views = new EvilBubbleViews(parent, assets, _art);

            _game.Event += OnGameEvent;
        }

        public void Dispose()
        {
            _game.Event -= OnGameEvent;
            _art.Dispose();
            _audio.Dispose();
        }

        /// <summary>Colour for an evil bubble's spawn flash and shards.</summary>
        public Color ColorFor(Target target) => _views.StyleFor(target).Aura;

        public void LookAt(Vector3 world) => _views.LookAt(world);

        public void AppendActive(List<TargetVisual> results) => _views.AppendActive(results);

        public void Update(Vector2 origin, float time, float deltaTime)
        {
            _origin = origin;
            _views.Sync(_game.Targets, origin, time, deltaTime);
            _backdrop.SetDarkness(_views.SkyDarkened ? SkyDarkness : 0f);
            _banner.Update(deltaTime);
        }

        /// <summary>Leaving or restarting a run: drop overlays (the views follow the empty target list).</summary>
        public void Clear()
        {
            _banner.Clear();
            _backdrop.SetDarkness(0f);
        }

        /// <summary>Development keys 1-6: Imp, Wraith, Hydra, Hellbomb, Watcher Eye, Lucifer.</summary>
        public void ForceSpawn(int debugKey)
        {
            if (debugKey < 0 || debugKey >= DebugTypes.Length) return;
            _game.ForceSpawnEvil(DebugTypes[debugKey]);
        }

        // ---- Events -------------------------------------------------------------------------------

        void OnGameEvent(GameEvent e)
        {
            var target = e.Target;
            switch (e.Kind)
            {
                case GameEventKind.TargetSpawned:
                    if (target != null && target.IsEvil) OnSpawned(target);
                    break;
                case GameEventKind.TargetPopped:
                    if (target != null && target.IsEvil) OnPopped(target, e.Value);
                    break;
                case GameEventKind.TargetHit:
                    if (target != null && target.IsEvil) OnHit(target);
                    break;
                case GameEventKind.EvilEscaped:
                    OnEscaped(target);
                    break;
                case GameEventKind.TargetDestroyed:
                    OnDestroyed(target);
                    break;
                case GameEventKind.ScoreChanged:
                    if (e.Value < 0) OnScoreStolen(target, -e.Value);
                    break;
                case GameEventKind.LifeLost:
                    // The flying heart and the red edge glow come from GameController, the same for every lost life.
                    _cameraRig.Shake(0.3f, 0.4f);
                    _haptics.Heavy();
                    break;
                case GameEventKind.EvilAnnounced:
                    OnAnnounced(e.Tag);
                    break;
                case GameEventKind.BossIncoming:
                    OnBossIncoming(e.Tag);
                    break;
                case GameEventKind.EvilCue:
                    OnCue(e.Cue, target);
                    break;
            }
        }

        void OnSpawned(Target target)
        {
            var definition = target.Evil.Definition;
            if (_introLog.TryMarkShown(definition.Id))
                _banner.ShowIntro(definition.Name, definition.Hint, ColorFor(target));

            if (_views.StyleFor(target).Infernal) _audio.Play(definition.AudioKey, EvilSound.Laugh, 0.8f);
            else _audio.Play(definition.AudioKey, EvilSound.Spawn, 1f, 0.6f);
        }

        void OnPopped(Target target, int points)
        {
            var definition = target.Evil.Definition;
            var style = _views.StyleFor(target);
            Vector3 world = ToWorld(target);
            Vector2 screen = _camera.WorldToScreenPoint(world);

            _effects.Shatter(world, target.CurrentRadius, style.Aura);
            _effects.Embers(world, target.CurrentRadius, style.Aura, style.Infernal ? 30 : 8);
            _cameraRig.Shake(style.Infernal ? 0.4f : 0.2f, style.Infernal ? 0.5f : 0.22f);

            if (points > 0) _popups.Spawn(screen, "+" + points, style.Popup, PointsScale, 1.1f, style.Infernal);
            if (!string.IsNullOrEmpty(definition.PopText))
                _popups.Spawn(screen + new Vector2(0f, Screen.height * 0.07f), definition.PopText, style.Popup, PopTextScale, 1.6f, style.Infernal);

            _audio.Play(definition.AudioKey, style.Infernal ? EvilSound.Scream : EvilSound.Hit, style.Infernal ? 1f : 1.3f);
            if (style.Infernal) _haptics.Heavy();
            else _haptics.Light();
        }

        void OnHit(Target target)
        {
            var style = _views.StyleFor(target);
            Vector3 world = ToWorld(target);
            _effects.Embers(world, target.CurrentRadius, style.Aura, 6);
            _cameraRig.Shake(0.08f, 0.12f);
            _audio.Play(target.Evil.Definition.AudioKey, style.Infernal ? EvilSound.Growl : EvilSound.Hit);
            _haptics.Light();
        }

        void OnEscaped(Target target)
        {
            if (target == null || !target.IsEvil) return;
            var style = _views.StyleFor(target);

            if (target.Evil.EscapePenalty == EscapePenalty.None)
            {
                // Costs nothing: a calm poof in place, inside the play area, with no laugh, shake or vibration.
                Vector3 world = ToWorld(target);
                world.y = Mathf.Min(world.y, _origin.y + _game.Height - target.CurrentRadius);
                _effects.Poof(world, target.CurrentRadius, style.Body);
                _audio.Play(target.Evil.Definition.AudioKey, EvilSound.Poof, 1f, 0.8f);
                return;
            }

            _effects.FlyOff(ToWorld(target), target.CurrentRadius, style.Body);
            bool giggles = target.Evil.Definition.Id == EvilBubbleDefaults.Imp;
            _audio.Play(target.Evil.Definition.AudioKey, giggles ? EvilSound.Giggle : EvilSound.Laugh, style.Infernal ? 0.8f : 1.25f);
        }

        void OnDestroyed(Target target)
        {
            if (target == null) return;
            // Burned by a fire ring, possessed, or caught in a blast without points: a puff of embers.
            Color color = target.IsEvil ? _views.StyleFor(target).Aura : TargetViews.ColorFor(target.Id);
            Vector3 world = ToWorld(target);
            _effects.Shatter(world, target.CurrentRadius * 0.8f, Color.Lerp(color, new Color(0.15f, 0.05f, 0.05f), 0.5f));
            _effects.Embers(world, target.CurrentRadius, new Color(1f, 0.45f, 0.1f), 6);
        }

        void OnScoreStolen(Target source, int amount)
        {
            Vector2 screen = source != null
                ? (Vector2)_camera.WorldToScreenPoint(ToWorld(source))
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.85f);
            screen.y = Mathf.Min(screen.y, Screen.height * 0.85f); // escapes happen at the top edge, under the HUD
            _popups.Spawn(screen, "-" + amount, StealColor, StealScale, 1.1f);
            _audio.Play(source != null && source.IsEvil ? source.Evil.Definition.AudioKey : null, EvilSound.Steal);
        }

        void OnAnnounced(string typeId)
        {
            if (typeId == null || !_game.EvilTypes.TryGet(typeId, out var definition)) return;
            _banner.ShowWarning(DefaultWarning, definition.AnnounceSeconds);
            _banner.Flash(WarningFlash, 0.6f);
            _cameraRig.Shake(0.12f, definition.AnnounceSeconds);
            _audio.Play(definition.AudioKey, EvilSound.Laugh, 0.7f);
        }

        void OnBossIncoming(string typeId)
        {
            if (typeId == null || !_game.EvilTypes.TryGet(typeId, out var definition)) return;
            float seconds = _game.Config.Evil.BossWarningSeconds;
            _banner.ShowBoss(definition.Name, _art.Get(definition.VisualKey).Aura, seconds);
            _banner.Flash(WarningFlash, 0.6f);
            _cameraRig.Shake(0.12f, seconds);
            _audio.Play(definition.AudioKey, EvilSound.Laugh, 0.7f);
            _haptics.Heavy();
        }

        void OnCue(EvilCue cue, Target target)
        {
            if (cue == EvilCue.SlowMotionStart)
            {
                _popups.Spawn(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), "Hell Freezes Over", IceColor, 1f, 3f);
                return;
            }
            if (target == null) return;

            string audioKey = target.IsEvil ? target.Evil.Definition.AudioKey : null;
            Vector3 world = ToWorld(target);
            float radius = target.CurrentRadius;
            Color aura = target.IsEvil ? _views.StyleFor(target).Aura : TargetViews.ColorFor(target.Id);

            switch (cue)
            {
                case EvilCue.DirectionChange:
                    _audio.Play(audioKey, EvilSound.Giggle, 1f, 0.5f);
                    break;
                case EvilCue.PhaseOut:
                    _audio.Play(audioKey, EvilSound.Whisper, 1f, 0.7f);
                    break;
                case EvilCue.TeleportOut:
                case EvilCue.TeleportIn:
                    _effects.Embers(world, radius, aura, 10);
                    if (cue == EvilCue.TeleportOut) _audio.Play(audioKey, EvilSound.Teleport);
                    break;
                case EvilCue.Crack:
                    _audio.Play(audioKey, EvilSound.Hit, 0.7f);
                    break;
                case EvilCue.FireRing:
                    _effects.FireRing(world, radius * BehaviorNumber(target, "fireRing", "radiusFactor", 2f), new Color(1f, 0.45f, 0.05f));
                    _cameraRig.Shake(0.15f, 0.2f);
                    break;
                case EvilCue.Explosion:
                    _effects.FireRing(world, radius * BehaviorNumber(target, "areaExplosion", "radiusFactor", 1.5f), new Color(1f, 0.5f, 0.1f));
                    _effects.Embers(world, radius, new Color(1f, 0.6f, 0.1f), 16);
                    _cameraRig.Shake(0.3f, 0.35f);
                    _audio.Play(audioKey, EvilSound.Explosion);
                    _haptics.Heavy();
                    break;
                case EvilCue.PlayerBlast:
                    _effects.Embers(world, radius * 1.5f, new Color(1f, 0.4f, 0.05f), 24);
                    _cameraRig.Shake(0.5f, 0.5f); // no full-screen flash: the lost life's red edge glow says it
                    _audio.Play(audioKey, EvilSound.Explosion, 0.8f);
                    break;
                case EvilCue.Summon:
                case EvilCue.Possess:
                    _effects.Embers(world, radius, new Color(0.6f, 0.1f, 0.8f), 12);
                    _audio.Play(audioKey, EvilSound.Laugh, 1.1f, 0.6f);
                    break;
                case EvilCue.Split:
                    _audio.Play(audioKey, EvilSound.Split);
                    break;
                case EvilCue.Dash:
                    _audio.Play(audioKey, EvilSound.Dash);
                    break;
            }
        }

        /// <summary>A number from the target's behavior list (e.g. the fire ring's radius), so effects match the rules.</summary>
        static float BehaviorNumber(Target target, string behaviorId, string parameter, float fallback)
        {
            if (!target.IsEvil) return fallback;
            foreach (var spec in target.Evil.Definition.Behaviors)
                if (spec.Id == behaviorId) return spec.Number(parameter, fallback);
            return fallback;
        }

        Vector3 ToWorld(Target target) => new Vector3(_origin.x + target.X, _origin.y + target.Y, 0f);
    }
}
