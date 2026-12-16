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
            if (config.MinSpawnInterval <= 0f)
                throw new ArgumentOutOfRangeException(nameof(config), "MinSpawnInterval must be > 0");
            SetPlayArea(width, height);
            Restart();
        }

        public event Action<Target> TargetSpawned;
        public event Action<Target> TargetPopped;
        public event Action<Target> TargetExpired;
        public event Action GameOver;

        public GameConfig Config { get; }
        public IReadOnlyList<Target> Targets => _targets;
        public float Width { get; private set; }
        public float Height { get; private set; }
        public int Score { get; private set; }
        public int Lives { get; private set; }
        public bool IsGameOver { get; private set; }
        public float ElapsedTime { get; private set; }

        public float CurrentSpawnInterval =>
            Math.Max(Config.MinSpawnInterval,
                Config.InitialSpawnInterval - Config.SpawnIntervalDecayPerSecond * ElapsedTime);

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
            _spawnTimer = 0f; // first target appears on the first tick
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
        }

        float RandomRange(float min, float max) =>
            max <= min ? (min + max) * 0.5f : min + (max - min) * _random.NextFloat();

        void EndGame()
        {
            IsGameOver = true;
            _targets.Clear();
            GameOver?.Invoke();
        }
    }
}
