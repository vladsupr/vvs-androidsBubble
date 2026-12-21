using System;
using Game.Core.Evil;

namespace Game.Core.Weather
{
    /// <summary>
    /// Decides which weather the sky shows. Without a boss, the sky moves slowly between the calm weathers of
    /// <see cref="WeatherSettings.CalmWeathers"/>. Each boss brings its own weather
    /// (<see cref="EvilBubbleDefinition.WeatherKey"/>), following the boss sequence: it gathers while the screen clears
    /// (<see cref="GameEventKind.BossQueued"/>), breaks at the boss warning (<see cref="GameEventKind.BossIncoming"/>) and
    /// clears after the fight (<see cref="GameEventKind.BossEnded"/>), to sunny weather after a popped boss and cloudy
    /// weather after an escape. Game over clears it too, and a new run (or the main menu) clears it fast.
    /// <para>
    /// Listens to <see cref="VSTapGame.Event"/> like <see cref="AccoladeSystem"/>; the presentation reads the state every
    /// frame and only draws. Draws from its own random stream, so it never changes the gameplay sequence.
    /// </para>
    /// </summary>
    public sealed class WeatherDirector
    {
        readonly WeatherSettings _settings;
        readonly IRandom _random;
        EvilBubbleRegistry _types;
        float _holdLeft;
        float _strengthTarget;
        float _strengthSpeed;

        public WeatherDirector(WeatherSettings settings, IRandom random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            settings.Validate();
            CalmFrom = CalmTo = settings.CalmWeathers[Pick(settings.CalmWeathers.Length)];
            CalmBlend = 1f;
            _holdLeft = NextHold();
        }

        /// <summary>The calm weather being left. Equal to <see cref="CalmTo"/> while a calm weather holds.</summary>
        public string CalmFrom { get; private set; }

        /// <summary>The calm weather arriving (or holding).</summary>
        public string CalmTo { get; private set; }

        /// <summary>Progress of the change from <see cref="CalmFrom"/> to <see cref="CalmTo"/>: 0 to 1, linear; 1 while holding.</summary>
        public float CalmBlend { get; private set; }

        /// <summary>The boss's weather key, kept while it is still clearing; null when no boss weather is showing.</summary>
        public string BossWeather { get; private set; }

        /// <summary>How much <see cref="BossWeather"/> covers the calm weather: 0 to 1, linear.</summary>
        public float BossStrength { get; private set; }

        /// <summary>
        /// The boss's weather is at work: rain, lightning and eruptions run. True from the boss warning until the fight
        /// ends (or the run ends).
        /// </summary>
        public bool StormActive { get; private set; }

        /// <summary>A boss sequence is in progress (from the pick to the end of the fight). The calm cycle waits meanwhile.</summary>
        public bool BossInProgress { get; private set; }

        /// <summary>Subscribe to a game's event stream (and look up its bosses' weather). Call <see cref="Detach"/> when done.</summary>
        public void Attach(VSTapGame game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            _types = game.EvilTypes;
            game.Event += Observe;
        }

        public void Detach(VSTapGame game) => game.Event -= Observe;

        /// <summary>Reacts to one gameplay event (public so tests can drive it directly).</summary>
        public void Observe(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.BossQueued:
                    BossInProgress = true;
                    StormActive = false;
                    BossWeather = WeatherOf(e.Tag);
                    MoveStrength(Math.Max(BossStrength, _settings.GatherStrength), _settings.GatherSeconds);
                    break;
                case GameEventKind.BossIncoming: // also for a forced boss that skipped the queue
                    BossInProgress = true;
                    StormActive = true;
                    BossWeather = WeatherOf(e.Tag);
                    MoveStrength(1f, _settings.BreakSeconds);
                    break;
                case GameEventKind.BossEnded:
                    // The boss's weather covers the sky fully here, so the calm weather underneath can jump unseen.
                    HoldCalm(e.Value != 0 ? _settings.CalmAfterPoppedBoss : _settings.CalmAfterEscapedBoss);
                    Clear(_settings.ClearSeconds);
                    break;
                case GameEventKind.GameOver:
                    Clear(_settings.ClearSeconds);
                    break;
                case GameEventKind.RunStarted:
                    Clear(_settings.FastClearSeconds);
                    break;
            }
        }

        /// <summary>Advances the weather by <paramref name="deltaTime"/> seconds (scaled time, so it freezes while paused).</summary>
        public void Update(float deltaTime)
        {
            if (!(deltaTime > 0f)) return;

            if (BossStrength != _strengthTarget)
                BossStrength = MoveTowards(BossStrength, _strengthTarget, _strengthSpeed * deltaTime);
            if (!BossInProgress && BossStrength <= 0f) BossWeather = null;
            if (BossInProgress) return; // the calm weather waits under the boss's weather

            if (CalmBlend < 1f)
            {
                CalmBlend = Math.Min(1f, CalmBlend + deltaTime / _settings.CalmChangeSeconds);
                if (CalmBlend >= 1f) HoldCalm(CalmTo);
                return;
            }

            _holdLeft -= deltaTime;
            if (_holdLeft <= 0f) StartCalmChange();
        }

        /// <summary>
        /// Development helper: the calm weather that is holding starts changing to the next one now (over the normal
        /// change time). Ignored during a change and during a boss sequence.
        /// </summary>
        public void SkipCalm()
        {
            if (BossInProgress || CalmBlend < 1f) return;
            StartCalmChange();
        }

        void HoldCalm(string key)
        {
            CalmFrom = CalmTo = key;
            CalmBlend = 1f;
            _holdLeft = NextHold();
        }

        void StartCalmChange()
        {
            CalmFrom = CalmTo;
            CalmTo = PickOtherCalm(CalmFrom);
            CalmBlend = 0f;
        }

        void Clear(float seconds)
        {
            BossInProgress = false;
            StormActive = false;
            MoveStrength(0f, seconds);
        }

        void MoveStrength(float target, float seconds)
        {
            _strengthTarget = target;
            float distance = Math.Abs(target - BossStrength);
            if (seconds <= 0f || distance <= 0f)
            {
                BossStrength = target;
                _strengthSpeed = 0f;
            }
            else _strengthSpeed = distance / seconds;
        }

        string WeatherOf(string bossId)
        {
            if (_types != null && bossId != null && _types.TryGet(bossId, out var boss) && !string.IsNullOrEmpty(boss.WeatherKey))
                return boss.WeatherKey;
            return _settings.DefaultBossWeather;
        }

        string PickOtherCalm(string current)
        {
            var calm = _settings.CalmWeathers;
            int others = 0;
            for (int i = 0; i < calm.Length; i++)
                if (calm[i] != current) others++;
            int pick = Pick(others);
            for (int i = 0; i < calm.Length; i++)
            {
                if (calm[i] == current) continue;
                if (pick-- == 0) return calm[i];
            }
            return current; // unreachable: validated to hold at least two different keys
        }

        float NextHold() => _settings.CalmHoldMin + _random.NextFloat() * (_settings.CalmHoldMax - _settings.CalmHoldMin);

        int Pick(int count) => Math.Min(count - 1, (int)(_random.NextFloat() * count));

        static float MoveTowards(float current, float target, float maxDelta) =>
            Math.Abs(target - current) <= maxDelta ? target : current + Math.Sign(target - current) * maxDelta;
    }
}
