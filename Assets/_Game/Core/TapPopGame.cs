using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// The whole game's rules in plain C#. No UnityEngine dependency, so it behaves identically
    /// on Android, iOS, the Editor and in unit tests. The Unity layer only feeds it time and taps
    /// and draws <see cref="Targets"/>.
    /// </summary>
    public sealed class TapPopGame
    {
        readonly List<Target> _targets = new List<Target>();
        readonly IRandom _random;
        float _spawnTimer;
        int _nextId = 1;

        public TapPopGame(GameConfig config, IRandom random, float width, float height)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            ValidateSpawnPace(config.SpawnPace);
            if (config.LevelStepGrowth < 0 || config.LevelStepBase + config.LevelStepGrowth < 1)
                throw new ArgumentOutOfRangeException(nameof(GameConfig.LevelStepBase), "Every level must need at least one pop");
            SetPlayArea(width, height);
            Restart();
        }

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetPopped;
        public event Action<Target> TargetExpired;
        public event Action GameOver;

        /// <summary>Raised with the new level each time popped bubbles raise it.</summary>
        public event Action<int> LevelUp;

        /// <summary>
        /// Every gameplay happening in one stream, raised right after the matching specific event above.
        /// New kinds of happening must be published here too, so general listeners (accolade rules) see them.
        /// </summary>
        public event Action<GameEvent> Event;

        public GameConfig Config { get; }
        public IReadOnlyList<Target> Targets => _targets;
        public float Width { get; private set; }
        public float Height { get; private set; }
        public int Score { get; private set; }
        public int Lives { get; private set; }
        public bool IsGameOver { get; private set; }
        public float ElapsedTime { get; private set; }

        /// <summary>Current level, starting at 1 and raised only by popped bubbles. No maximum.</summary>
        public int Level { get; private set; }

        /// <summary>Bubbles popped in this run (counts towards the next level).</summary>
        public int PopsThisRun { get; private set; }

        /// <summary>Total pops in a run needed to reach <paramref name="level"/> (0 for level 1).</summary>
        public int PopsForLevel(int level)
        {
            int steps = Math.Max(0, level - 1);
            // Sum of (base + growth * n) for n = 1 .. steps.
            return Config.LevelStepBase * steps + Config.LevelStepGrowth * steps * (steps + 1) / 2;
        }

        /// <summary>
        /// Targets per second at the current <see cref="Level"/>: linear between the surrounding
        /// <see cref="GameConfig.SpawnPace"/> checkpoints, the first pace before the first one, the last pace after the last one.
        /// </summary>
        public float CurrentSpawnRate
        {
            get
            {
                var pace = Config.SpawnPace;
                if (Level <= pace[0].Level) return pace[0].PerSecond;

                for (int i = 1; i < pace.Length; i++)
                {
                    if (Level > pace[i].Level) continue;
                    var from = pace[i - 1];
                    var to = pace[i];
                    float t = (Level - from.Level) / (float)(to.Level - from.Level);
                    return from.PerSecond + (to.PerSecond - from.PerSecond) * t;
                }

                return pace[pace.Length - 1].PerSecond;
            }
        }

        /// <summary>Seconds until the next spawn at the current pace.</summary>
        public float CurrentSpawnInterval => 1f / CurrentSpawnRate;

        static void ValidateSpawnPace(SpawnPaceCheckpoint[] pace)
        {
            if (pace == null || pace.Length == 0)
                throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), "At least one checkpoint is required");

            for (int i = 0; i < pace.Length; i++)
            {
                if (!(pace[i].PerSecond > 0f)) // also rejects NaN
                    throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), $"Checkpoint {i}: PerSecond must be > 0");
                if (i > 0 && pace[i].Level <= pace[i - 1].Level)
                    throw new ArgumentOutOfRangeException(nameof(GameConfig.SpawnPace), $"Checkpoint {i}: levels must strictly increase");
            }
        }

        public void SetPlayArea(float width, float height)
        {
            if (width <= 0f) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0f) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
        }

        public void Restart()
        {
            _targets.Clear();
            Score = 0;
            Lives = Config.StartLives;
            IsGameOver = false;
            ElapsedTime = 0f;
            Level = 1;
            PopsThisRun = 0;
            _spawnTimer = 0f; // first target appears on the first tick
            Publish(GameEventKind.RunStarted);
        }

        public void Tick(float deltaTime)
        {
            if (IsGameOver || deltaTime <= 0f) return;

            ElapsedTime += deltaTime;

            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                var target = _targets[i];
                target.Age += deltaTime;
                if (target.Age < target.Lifetime) continue;

                _targets.RemoveAt(i);
                Lives--;
                TargetExpired?.Invoke(target);
                Publish(GameEventKind.TargetExpired, target);
                if (Lives <= 0)
                {
                    EndGame();
                    return;
                }
            }

            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = CurrentSpawnInterval;
                if (_targets.Count < Config.MaxTargets) Spawn();
            }
        }

        /// <summary>Tap at play-area coordinates. Returns true if a target was popped.</summary>
        public bool TryTap(float x, float y)
        {
            if (IsGameOver) return false;

            // Newest targets are drawn on top, so test them first.
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                var target = _targets[i];
                if (!target.Contains(x, y)) continue;

                _targets.RemoveAt(i);
                Score += Config.PointsPerPop;
                TargetPopped?.Invoke(target);
                Publish(GameEventKind.TargetPopped, target);
                PopsThisRun++;
                while (PopsThisRun >= PopsForLevel(Level + 1))
                {
                    Level++;
                    LevelUp?.Invoke(Level);
                    Publish(GameEventKind.LevelUp);
                }
                return true;
            }

            return false;
        }

        void Spawn()
        {
            float r = Config.TargetRadius;
            var target = new Target(
                _nextId++,
                RandomRange(r, Width - r),
                RandomRange(r, Height - r),
                r,
                Config.TargetLifetime,
                Config.MinRadiusFactor);

            _targets.Add(target);
            TargetSpawned?.Invoke(target);
            Publish(GameEventKind.TargetSpawned, target);
        }

        float RandomRange(float min, float max) =>
            max <= min ? (min + max) * 0.5f : min + (max - min) * _random.NextFloat();

        void EndGame()
        {
            IsGameOver = true;
            _targets.Clear();
            GameOver?.Invoke();
            Publish(GameEventKind.GameOver);
        }

        void Publish(GameEventKind kind, Target target = null) => Event?.Invoke(new GameEvent(kind, ElapsedTime, target));
    }
}
