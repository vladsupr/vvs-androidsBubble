using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Expressions;
using Game.Core.Monetization;
using Game.Core.Weather;
using Game.Runtime.Accolades;
using Game.Runtime.Audio;
using Game.Runtime.Drops;
using Game.Runtime.Evil;
using Game.Runtime.Expressions;
using Game.Runtime.Platform;
using Game.Runtime.Rendering;
using Game.Runtime.UI;
using Game.Runtime.Weather;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Game.Runtime
{
    /// <summary>
    /// Thin Unity adapter: owns the screen flow (menu, high scores, playing, game over), feeds time and
    /// input into <see cref="VSTapGame"/> and renders its state in 3D. Identical on Android and iOS;
    /// anything platform-specific lives behind interfaces in Platform/.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameController : MonoBehaviour
    {
        enum Phase { MainMenu, HighScores, Settings, Playing, Paused, GameOver, AdOffer }

        /// <summary>Minimum time between preview sounds while dragging the volume slider.</summary>
        const float VolumePreviewInterval = 0.12f;

        /// <summary>Blocks game-over buttons briefly so a frantic tap at the moment of death doesn't hit one.</summary>
        const float GameOverInputDelay = 0.6f;

        /// <summary>A lost-life heart starts no higher than this screen fraction (below the HUD), even for escapes above the play area.</summary>
        const float LostHeartMaxScreenY = 0.85f;

        /// <summary>Empty space kept free of targets, as fractions of the safe-area height.</summary>
        const float PlayAreaTopGap = 0.04f;       // between the HUD band (score, pause, best) and the targets
        const float PlayAreaBottomGap = 0.04f;    // between the level band at the bottom and the targets

        /// <summary>Purchase and restore messages: size relative to "MISS!", and seconds on screen.</summary>
        const float MessageScale = 0.8f;
        const float MessageDuration = 2.2f;

        [SerializeField] int targetFrameRate = 60;
        [SerializeField, FormerlySerializedAs("cameraOrthographicSize"), Tooltip("Half the visible height of the play plane, in world units")]
        float halfVisibleHeight = 8f;
        [SerializeField, Tooltip("0 = new random seed every run")] int randomSeed;

        readonly List<Vector2> _presses = new List<Vector2>();
        readonly List<TargetVisual> _visuals = new List<TargetVisual>();

        VSTapGame _game;
        HighScoreService _highScores;
        SettingsService _settings;
        IHaptics _haptics;
        CameraRig _cameraRig;
        RenderAssets _renderAssets;
        TargetViews _views;
        Effects _effects;
        WeatherDirector _weatherDirector;
        WeatherPresenter _weather;
        ExpressionDirector _expressions;
        ExpressionArt _expressionArt;
        ProceduralSfx _sfx;
        AccoladeSystem _accolades;
        AccoladePresenter _accoladePresenter;
        AccoladeAudio _accoladeAudio;
        EvilPresenter _evil;
        DropPresenter _drops;
        int _previewRank;
        FrostedGlass _glass;
        UiRoot _ui;
        AdGateSettings _adGateSettings;
        AdGate _adGate;
        IAds _ads;
        IPurchases _purchases;

        Phase _phase;
        Phase _offerReturnPhase; // the screen the ad offer was opened from
        bool _adShowing;         // WATCH AD was tapped: waiting for the ad's outcome
        bool _restoring;
        bool _glassCapturePending;
        bool _settingsOverPause; // Settings was opened from the pause screen: BACK returns there
        float _gameOverTime;
        int _lastRank;
        float _lastVolumePreviewTime;
        Vector2 _areaOrigin;
        Vector2 _areaSize;
        Rect _appliedSafeArea;
        Vector2Int _appliedScreenSize;

        void Awake()
        {
            // Mobile defaults to 30 fps; ask for 60.
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            LockPortrait();

            _cameraRig = new CameraRig(GetOrCreateCamera(), halfVisibleHeight, Backdrop.SkyBottom);
            SetupLighting();

            var store = new PlayerPrefsStore();
            _settings = new SettingsService(store);
            _settings.Changed += ApplySettings;
            _haptics = new SettingsAwareHaptics(HapticsFactory.Create(), () => _settings.VibrationEnabled);
            _sfx = new ProceduralSfx(gameObject);
            _highScores = new HighScoreService(store);

            int seed = randomSeed != 0 ? randomSeed : Environment.TickCount;
            // Drops draw from their own stream, so they never change the bubble sequence (time-seeded like it).
            _game = new VSTapGame(new GameConfig(), new SystemRandom(seed), 1f, 1f, new SystemRandom(unchecked(seed * 31 + 17)));
            _game.TargetSpawned += OnTargetSpawned;
            _game.TargetPopped += OnTargetPopped;
            _game.TargetExpired += OnTargetExpired;
            _game.GameOver += OnGameOver;
            _game.Event += OnGameEvent;

            // Praise phrases: rules listen to the game's event stream; the presenter draws behind the bubbles.
            _accolades = AccoladeSystem.CreateDefault(_game.Config);
            _accolades.AccoladeEarned += OnAccoladeEarned;
            _accolades.Attach(_game);
            _accoladePresenter = new AccoladePresenter(transform, _cameraRig.Camera, _cameraRig.Shake);
            _accoladeAudio = new AccoladeAudio(gameObject, _accolades.Tiers.Count);

            // The sky's weather: decided in Core from the game's events (its own random stream), drawn behind everything.
            _weatherDirector = new WeatherDirector(_game.Config.Weather, new SystemRandom(unchecked(seed * 7919 + 13)));
            _weatherDirector.Attach(_game);

            _renderAssets = new RenderAssets();
            _weather = new WeatherPresenter(_weatherDirector, transform, _cameraRig.Camera, _sfx);
            // Now and then a regular bubble makes a face (blink, smile, yawn...): purely cosmetic, its own random stream.
            _expressions = new ExpressionDirector(_game.Config.Expressions, new SystemRandom(unchecked(seed * 104729 + 7)));
            _expressionArt = new ExpressionArt();
            _views = new TargetViews(transform, _renderAssets, _cameraRig.Camera, _expressions, BubbleExpressions.CreateDefault(_expressionArt));
            _effects = new Effects(transform, _renderAssets);
            _glass = new FrostedGlass();

            _ui = new UiRoot(transform);
            _evil = new EvilPresenter(_game, transform, _renderAssets, _cameraRig, _effects, _ui, _haptics, store, gameObject);
            _drops = new DropPresenter(_game, transform, _cameraRig, _effects, _ui, _sfx, _haptics);
            _ui.Hud.PauseClicked += PauseRun;
            _ui.Pause.ResumeClicked += ResumeRun;
            _ui.Pause.MainMenuClicked += ShowMainMenu;
            _ui.MainMenu.StartClicked += RequestRun;
            _ui.MainMenu.HighScoresClicked += ShowHighScores;
            _ui.MainMenu.RemoveAdsClicked += BuyRemoveAds;
            _ui.MainMenu.SettingsClicked += ShowSettings;
            _ui.HighScores.BackClicked += ShowMainMenu;
            _ui.GameOver.PlayAgainClicked += RequestRun;
            _ui.GameOver.MainMenuClicked += ShowMainMenu;
            _ui.Settings.VolumeChanged += OnVolumeChanged;
            _ui.Settings.SoundToggled += OnSoundToggled;
            _ui.Settings.VibrationToggled += OnVibrationToggled;
            _ui.Settings.RestoreClicked += RestorePurchases;
            _ui.Settings.PrivacyClicked += ShowPrivacyOptions;
            _ui.Settings.BackClicked += CloseSettings;
            _ui.Pause.SettingsClicked += ShowSettingsOverPause;
            _ui.AdOffer.WatchAdClicked += WatchAd;
            _ui.AdOffer.RemoveAdsClicked += BuyRemoveAds;
            _ui.AdOffer.NotNowClicked += CloseAdOffer;

            // Free runs per day, rewarded ads and the remove-ads purchase (all behind Platform/ interfaces).
            _adGateSettings = new AdGateSettings();
            _adGate = new AdGate(_adGateSettings, store);
            _ads = AdsFactory.Create();
            _ads.Changed += RefreshMonetization;
            _purchases = PurchasesFactory.Create();
            _purchases.Changed += RefreshMonetization;
            _purchases.RemoveAdsOwned += OnRemoveAdsOwned;
            _purchases.PurchaseFailed += OnPurchaseFailed;

            ApplySettings();
            RefreshLayoutIfNeeded();
            ShowMainMenu();

            // Players who removed ads are never asked for consent and never load an ad.
            if (!_adGate.AdsRemoved) _ads.Initialize();
            _purchases.Initialize(); // also finds an earlier purchase (reinstall, another device)
        }

        // Switching to another app, the home screen, a phone call or the notification shade.
        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                // Mobile OSes may kill a backgrounded app without further callbacks: persist now.
                _settings?.Save();
                AutoPause();
            }
            else
            {
                RecaptureGlassIfPaused();
                if (_phase == Phase.MainMenu) RefreshMonetization(); // a new day may have started meanwhile
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) AutoPause();
            else RecaptureGlassIfPaused();
        }

        void OnApplicationQuit() => _settings?.Save();

        void OnDestroy()
        {
            if (_game != null)
            {
                _game.TargetSpawned -= OnTargetSpawned;
                _game.TargetPopped -= OnTargetPopped;
                _game.TargetExpired -= OnTargetExpired;
                _game.GameOver -= OnGameOver;
                _game.Event -= OnGameEvent;
                _accolades?.Detach(_game);
                _weatherDirector?.Detach(_game);
            }
            if (_accolades != null) _accolades.AccoladeEarned -= OnAccoladeEarned;
            if (_settings != null) _settings.Changed -= ApplySettings;
            if (_ads != null) _ads.Changed -= RefreshMonetization;
            if (_purchases != null)
            {
                _purchases.Changed -= RefreshMonetization;
                _purchases.RemoveAdsOwned -= OnRemoveAdsOwned;
                _purchases.PurchaseFailed -= OnPurchaseFailed;
            }
            _evil?.Dispose();
            _drops?.Dispose();
            _weather?.Dispose();
            _expressionArt?.Dispose();
            SetFrozen(false); // never leave the editor or a reloaded scene with time stopped
            _renderAssets?.Dispose();
            _sfx?.Dispose();
            _glass?.Dispose();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            RefreshLayoutIfNeeded();

            if (PointerInput.BackPressedThisFrame()) HandleBack();
            if (PointerInput.DebugNextWeatherPressedThisFrame()) _weatherDirector.SkipCalm(); // on every screen

            switch (_phase)
            {
                case Phase.Playing:
                    PointerInput.CollectPresses(_presses);
                    for (int i = 0; i < _presses.Count && _phase == Phase.Playing; i++) Tap(_presses[i]);
                    _game.Tick(dt);
                    if (PointerInput.DebugNextAccoladePressedThisFrame()) PreviewNextAccolade();
                    int evilKey = PointerInput.DebugEvilKeyPressedThisFrame();
                    if (evilKey >= 0) _evil.ForceSpawn(evilKey);
                    if (PointerInput.DebugHealthDropPressedThisFrame()) _drops.ForceHealthDrop();
                    break;

                case Phase.GameOver:
                    if (!_ui.GameOver.Interactable && Time.unscaledTime - _gameOverTime >= GameOverInputDelay)
                        _ui.GameOver.Interactable = true;
                    break;
            }

            _expressions.Update(dt, _game.Targets); // scaled: freezes while paused
            _views.Sync(_game.Targets, _areaOrigin, Time.time);
            _evil.Update(_areaOrigin, Time.time, dt);
            _drops.Update(_areaOrigin, dt);
            _effects.Update(dt);
            _weather.Update(Time.time, dt); // scaled: the weather freezes while paused
            _cameraRig.Update(dt);
            _ads.Update(Time.unscaledDeltaTime);
            _ui.Popups.Update(Time.unscaledDeltaTime);
            _ui.Messages.Update(Time.unscaledDeltaTime);
            _ui.SpawnFlashes.Update(dt); // scaled: freezes while paused
            _accoladePresenter.Update(dt); // scaled: freezes while paused
            _ui.Hud.SetStats(_game.Score, _game.Level, _game.Lives, _highScores.Best);
            _ui.Hud.Animate(dt); // scaled: freezes while paused
            _ui.EdgeFlash.Update(dt); // scaled: freezes while paused
        }

        // After every Update (so the scene is final for this frame) and outside rendering.
        void LateUpdate()
        {
            if (!_glassCapturePending || (_phase != Phase.Paused && !_settingsOverPause)) return;
            _glassCapturePending = false;
            _ui.Pause.SetBlurredScene(_glass.Capture(_cameraRig.Camera));
        }

        // ---- Screen flow -------------------------------------------------------------------------

        void ShowMainMenu()
        {
            _settings.Save(); // no-op unless something changed (e.g. coming back from Settings)
            SetFrozen(false);
            _phase = Phase.MainMenu;
            _game.Restart(); // clears any leftover targets
            _expressions.Stop();
            _ui.SpawnFlashes.Clear(); // e.g. frozen mid-fade when quitting from the pause screen
            _ui.Popups.Clear();
            _accoladePresenter.Clear();
            _evil.Clear();
            _drops.Clear();
            _ui.HideAll();
            _ui.MainMenu.Show(_highScores.Best);
            RefreshMonetization();
        }

        void ShowHighScores()
        {
            _phase = Phase.HighScores;
            _ui.HideAll();
            _ui.HighScores.Show(_highScores.Scores, _lastRank);
        }

        void ShowSettings()
        {
            _phase = Phase.Settings;
            _settingsOverPause = false;
            _ui.HideAll();
            _ui.Settings.Show(_settings.Volume, _settings.SoundMuted, _settings.VibrationEnabled);
            RefreshMonetization();
        }

        /// <summary>Settings on top of the frosted glass; the run stays frozen underneath.</summary>
        void ShowSettingsOverPause()
        {
            if (_phase != Phase.Paused) return;

            _phase = Phase.Settings;
            _settingsOverPause = true;
            _ui.Pause.SetControlsVisible(false);
            AudioListener.pause = false; // so the volume preview is heard; time stays stopped
            _ui.Settings.Show(_settings.Volume, _settings.SoundMuted, _settings.VibrationEnabled);
            RefreshMonetization();
        }

        /// <summary>BACK on Settings: to the pause screen if it was opened from there, otherwise to the main menu.</summary>
        void CloseSettings()
        {
            if (!_settingsOverPause)
            {
                ShowMainMenu();
                return;
            }

            _settings.Save(); // no-op unless something changed
            _settingsOverPause = false;
            _phase = Phase.Paused;
            _ui.Settings.Hide();
            AudioListener.pause = true;
            _ui.Pause.SetControlsVisible(true);
        }

        /// <summary>START and PLAY AGAIN: a run, or the ad offer once the day's free runs are used up and an ad can be shown.</summary>
        void RequestRun()
        {
            if (_phase != Phase.MainMenu && _phase != Phase.GameOver) return;

            // No ad that is ready or loading (offline, no consent, ads removed...) means the run starts anyway.
            if (_adGate.NeedsAd(DateTime.Now) && _ads.RewardedState != RewardedState.Unavailable)
                OpenAdOffer();
            else
                StartRun();
        }

        void StartRun()
        {
            _adGate.RecordRunStarted(DateTime.Now); // counted as it starts, free or earned, even if left early
            _settingsOverPause = false;
            SetFrozen(false);
            _phase = Phase.Playing;
            _game.Restart();
            _expressions.Stop();
            _accoladePresenter.Clear();
            _evil.Clear();
            _drops.Clear();
            _views.LookAt(new Vector3(_areaOrigin.x + _areaSize.x * 0.5f, _areaOrigin.y + _areaSize.y * 0.5f, 0f));
            _ui.HideAll();
            _ui.Hud.ResetLives(_game.Lives);
            _ui.EdgeFlash.Clear();
            _ui.Hud.Show();
        }

        void PauseRun()
        {
            if (_phase != Phase.Playing) return;

            _phase = Phase.Paused;
            SetFrozen(true);
            _cameraRig.ResetShake(); // keep the snapshot steady
            _ui.Pause.Show(null);
            _glassCapturePending = true; // taken in LateUpdate, once this frame's scene is final
        }

        void ResumeRun()
        {
            if (_phase != Phase.Paused) return;

            _phase = Phase.Playing;
            _glassCapturePending = false;
            SetFrozen(false);
            _ui.Pause.Hide();
        }

        /// <summary>The player left the app mid-run: pause so they don't come back to a lost game.</summary>
        void AutoPause()
        {
            if (_phase == Phase.Playing) PauseRun();
        }

        /// <summary>Render textures can lose their contents while the app is in the background.</summary>
        void RecaptureGlassIfPaused()
        {
            if (_phase == Phase.Paused || _settingsOverPause) _glassCapturePending = true;
        }

        /// <summary>Always portrait, whatever the build settings or device rotation lock say.</summary>
        static void LockPortrait()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        /// <summary>Stops animations, effects and sounds while paused; the game logic isn't ticked either.</summary>
        static void SetFrozen(bool frozen)
        {
            Time.timeScale = frozen ? 0f : 1f;
            AudioListener.pause = frozen;
        }

        /// <summary>Android back button / Escape key.</summary>
        void HandleBack()
        {
            switch (_phase)
            {
                case Phase.MainMenu:
                    QuitApp();
                    break;
                case Phase.Playing:
                    PauseRun();
                    break;
                case Phase.Paused:
                    ResumeRun();
                    break;
                case Phase.Settings:
                    CloseSettings();
                    break;
                case Phase.AdOffer:
                    CloseAdOffer(); // NOT NOW; ignored while an ad is on screen
                    break;
                case Phase.HighScores:
                case Phase.GameOver:
                    ShowMainMenu();
                    break;
            }
        }

        static void QuitApp()
        {
            // Android expects back-on-root to exit. iOS apps must never quit themselves (App Store guideline).
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.Quit();
#endif
        }

        // ---- Settings ----------------------------------------------------------------------------

        void ApplySettings()
        {
            // Master volume for every AudioSource in the game, current and future.
            AudioListener.volume = _settings.EffectiveVolume;

            if (_phase == Phase.Settings)
                _ui.Settings.Refresh(_settings.Volume, _settings.SoundMuted, _settings.VibrationEnabled);
        }

        void OnVolumeChanged(float volume)
        {
            _settings.SetVolume(volume);

            // Audible feedback while dragging, throttled so it doesn't machine-gun.
            if (Time.unscaledTime - _lastVolumePreviewTime >= VolumePreviewInterval)
            {
                _lastVolumePreviewTime = Time.unscaledTime;
                _sfx.Pop();
            }
        }

        void OnSoundToggled()
        {
            _settings.SetSoundMuted(!_settings.SoundMuted);
            if (!_settings.SoundMuted) _sfx.Pop();
        }

        void OnVibrationToggled()
        {
            _settings.SetVibrationEnabled(!_settings.VibrationEnabled);
            _haptics.Light(); // only felt when it was just turned on
        }

        // ---- Ads and the remove-ads purchase -------------------------------------------------------

        void OpenAdOffer()
        {
            _offerReturnPhase = _phase;
            _phase = Phase.AdOffer;
            _adShowing = false;
            _ui.AdOffer.Show(_adGateSettings.FreeRunsPerDay, RemoveAdsLabel());
            RefreshMonetization(); // hides the main menu's own REMOVE ADS behind the offer
        }

        /// <summary>NOT NOW (or back): to the screen the offer was opened from, with no run started.</summary>
        void CloseAdOffer()
        {
            if (_phase != Phase.AdOffer || _adShowing) return;
            _ui.AdOffer.Hide();
            _phase = _offerReturnPhase;
            RefreshMonetization();
        }

        void WatchAd()
        {
            if (_phase != Phase.AdOffer || _adShowing) return;
            _adShowing = true;
            _ui.AdOffer.SetWaiting(true); // "LOADING AD..." and no input until the outcome
            AudioListener.pause = true;   // the game's own sounds stay quiet under the ad
            _ads.ShowRewarded(OnRewardedOutcome);
        }

        void OnRewardedOutcome(RewardedOutcome outcome)
        {
            _adShowing = false;
            AudioListener.pause = false;
            if (_phase != Phase.AdOffer) return;

            if (outcome == RewardedOutcome.Dismissed)
            {
                // Closed before the reward: no run, and the offer says the whole ad must be watched.
                _ui.AdOffer.SetWaiting(false);
                _ui.AdOffer.ShowWatchWholeAdNote();
                return;
            }
            StartRun(); // earned, or no ad could be shown: the player plays either way
        }

        void BuyRemoveAds()
        {
            if (_adGate.AdsRemoved || _adShowing) return;
            _purchases.BuyRemoveAds();
        }

        /// <param name="purchasedNow">A purchase that just completed (thank the player), not one found from earlier.</param>
        void OnRemoveAdsOwned(bool purchasedNow)
        {
            bool wasRemoved = _adGate.AdsRemoved;
            _adGate.RemoveAds();
            _ads.Disable();
            if (wasRemoved) return;

            if (purchasedNow) ShowMessage(MonetizationText.AdsRemoved, UiTheme.Highlight);
            if (_phase == Phase.AdOffer && !_adShowing) StartRun(); // bought from the offer: play at once
            else RefreshMonetization();
        }

        void OnPurchaseFailed(bool cancelled)
        {
            if (!cancelled) ShowMessage(MonetizationText.PurchaseFailed, UiTheme.Warning);
        }

        void RestorePurchases()
        {
            if (_restoring || _adGate.AdsRemoved) return;
            _restoring = true;
            _purchases.Restore(OnRestored);
        }

        void OnRestored(RestoreOutcome outcome)
        {
            _restoring = false;
            switch (outcome)
            {
                case RestoreOutcome.Restored:
                    ShowMessage(MonetizationText.PurchasesRestored, UiTheme.Highlight);
                    break;
                case RestoreOutcome.NothingToRestore:
                    ShowMessage(MonetizationText.NothingToRestore, UiTheme.Text);
                    break;
                default:
                    ShowMessage(MonetizationText.RestoreFailed, UiTheme.Warning);
                    break;
            }
            RefreshMonetization();
        }

        void ShowPrivacyOptions() => _ads.ShowPrivacyOptions(RefreshMonetization);

        /// <summary>The free-games line, the REMOVE ADS buttons and the store buttons in Settings, from the current state.</summary>
        void RefreshMonetization()
        {
            bool adsOn = !_adGate.AdsRemoved;
            string removeAds = RemoveAdsLabel();
            // Behind the offer, the menu's REMOVE ADS would only peek out under the panel, which has its own.
            _ui.MainMenu.SetMonetization(adsOn ? MonetizationText.FreeGamesLeft(_adGate.FreeRunsLeft(DateTime.Now)) : null,
                _phase == Phase.AdOffer ? null : removeAds);
            _ui.AdOffer.SetRemoveAds(removeAds);
            _ui.Settings.SetStoreButtons(adsOn && _purchases.StoreAvailable, adsOn && _ads.PrivacyOptionsRequired);
        }

        /// <summary>"REMOVE ADS  $2.99" while ads are on and the store has the product; otherwise null (no button).</summary>
        string RemoveAdsLabel() =>
            !_adGate.AdsRemoved && _purchases.RemoveAdsAvailable ? MonetizationText.RemoveAds(_purchases.RemoveAdsPrice) : null;

        void ShowMessage(string text, Color color) =>
            _ui.Messages.Spawn(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), text, color, MessageScale, MessageDuration);

        // ---- Gameplay ----------------------------------------------------------------------------

        void Tap(Vector2 screenPosition)
        {
            if (!_cameraRig.TryScreenToPlane(screenPosition, out var world)) return;
            _views.LookAt(world); // every creature stares at your finger
            _evil.LookAt(world);
            _game.TryTap(world.x - _areaOrigin.x, world.y - _areaOrigin.y);
        }

        void OnAccoladeEarned(AccoladeTier tier)
        {
            _accoladePresenter.Show(tier);
            _accoladeAudio.Play(tier.Rank);
        }

        /// <summary>Development helper (A key): shows the next tier, cycling through the whole ladder.</summary>
        void PreviewNextAccolade()
        {
            var tiers = _accolades.Tiers;
            OnAccoladeEarned(tiers[_previewRank % tiers.Count]);
            _previewRank++;
        }

        /// <summary>Subtle cue for every new target: a barely audible tick and a faint glow where it appears.</summary>
        void OnTargetSpawned(Target target)
        {
            Vector3 world = ToWorld(target);
            Camera cam = _cameraRig.Camera;
            Vector2 centre = cam.WorldToScreenPoint(world);
            Vector2 edge = cam.WorldToScreenPoint(world + Vector3.right * target.BaseRadius);

            Color color = target.IsEvil ? _evil.ColorFor(target) : TargetViews.ColorFor(target.Id);
            _ui.SpawnFlashes.Spawn(centre, Vector2.Distance(centre, edge), color);
            _sfx.Tick();
        }

        void OnTargetPopped(Target target)
        {
            if (target.IsEvil) return; // EvilPresenter shows points, effects and sounds for those
            // No text on normal pops: streak accolades are the praise text.
            Vector3 world = ToWorld(target);
            Color color = TargetViews.ColorFor(target.Id);

            _effects.Shatter(world, target.CurrentRadius, color);
            _cameraRig.Shake(0.15f, 0.18f);
            _sfx.Pop();
            _haptics.Light();
        }

        void OnTargetExpired(Target target)
        {
            Vector3 world = ToWorld(target);

            _effects.Deflate(world, target.CurrentRadius, TargetViews.ColorFor(target.Id));
            _cameraRig.Shake(0.08f, 0.12f);
            _ui.Popups.Spawn(_cameraRig.Camera.WorldToScreenPoint(world), "MISS!", new Color(1f, 0.35f, 0.35f));
            _sfx.Sad();
            _haptics.Heavy();
            ShowLifeLost(target, _game.Lives);
        }

        void OnGameEvent(GameEvent e)
        {
            // Normal bubbles report their lost life through TargetExpired (above); evil ones publish LifeLost.
            if (e.Kind == GameEventKind.LifeLost) ShowLifeLost(e.Target, e.Value);
        }

        /// <summary>
        /// A life was lost because of <paramref name="source"/>: a red heart flies from it to the heart of that life and
        /// the screen edges flash red. Nothing flies for the last life: the game-over feedback takes over.
        /// </summary>
        void ShowLifeLost(Target source, int livesLeft)
        {
            if (livesLeft <= 0) return;
            Vector2 screen = source != null
                ? (Vector2)_cameraRig.Camera.WorldToScreenPoint(ToWorld(source))
                : new Vector2(Screen.width * 0.5f, Screen.height * LostHeartMaxScreenY);
            screen.y = Mathf.Min(screen.y, Screen.height * LostHeartMaxScreenY); // escapes happen above the play area
            _ui.Hud.FlyLostHeart(screen, livesLeft);
            _ui.EdgeFlash.Play();
        }

        void OnGameOver()
        {
            _phase = Phase.GameOver;
            _gameOverTime = Time.unscaledTime;
            _lastRank = _highScores.Submit(_game.Score);

            // Everything left on screen explodes at once.
            _views.CollectActive(_visuals);
            _evil.AppendActive(_visuals);
            foreach (var v in _visuals) _effects.Shatter(v.Position, v.Radius, v.Color);
            _cameraRig.Shake(0.35f, 0.45f);
            _sfx.GameOver();

            _ui.GameOver.Show(_game.Score, _lastRank);
            _ui.GameOver.Interactable = false; // unlocked after GameOverInputDelay
        }

        Vector3 ToWorld(Target target) => new Vector3(_areaOrigin.x + target.X, _areaOrigin.y + target.Y, 0f);

        // ---- Camera, lighting & layout -----------------------------------------------------------

        static Camera GetOrCreateCamera()
        {
            var cam = Camera.main;
            if (cam != null) return cam;

            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.AddComponent<AudioListener>();
            return go.AddComponent<Camera>();
        }

        static void SetupLighting()
        {
            var light = FindAnyObjectByType<Light>();
            if (light == null || light.type != LightType.Directional)
            {
                light = new GameObject("Directional Light").AddComponent<Light>();
                light.type = LightType.Directional;
            }

            light.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.shadows = LightShadows.None; // keep it cheap on mobile

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.52f);
        }

        /// <summary>Keeps gameplay inside the safe area (notches, rounded corners, punch-hole cameras).</summary>
        void RefreshLayoutIfNeeded()
        {
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            Rect safe = Screen.safeArea;
            if (screenSize == _appliedScreenSize && safe == _appliedSafeArea) return;

            _cameraRig.ResetShake();
            if (!_cameraRig.TryScreenToPlane(new Vector2(safe.xMin, safe.yMin), out var min) ||
                !_cameraRig.TryScreenToPlane(new Vector2(safe.xMax, safe.yMax), out var max))
                return;

            _appliedScreenSize = screenSize;
            _appliedSafeArea = safe;

            // Targets look bigger than their hit radius (pop-in overshoot, wobble, perspective), so keep a gap
            // below the HUD band and above the level band at the bottom (which also clears the gesture bar).
            float safeHeight = max.y - min.y;
            float bottom = min.y + safeHeight * (HudScreen.LevelBandHeight + PlayAreaBottomGap);
            float top = max.y - safeHeight * (HudScreen.ReservedHeight + PlayAreaTopGap);

            float width = max.x - min.x;
            float height = top - bottom;

            _areaOrigin = new Vector2(min.x, bottom);
            _areaSize = new Vector2(Mathf.Max(0.01f, width), Mathf.Max(0.01f, height));
            _game.SetPlayArea(_areaSize.x, _areaSize.y);
            _ui.ApplySafeArea(safe, screenSize);
        }
    }
}
