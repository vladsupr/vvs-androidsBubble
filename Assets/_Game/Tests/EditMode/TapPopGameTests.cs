using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class TapPopGameTests
    {
        sealed class FixedRandom : IRandom
        {
            readonly float _value;
            public FixedRandom(float value) => _value = value;
            public float NextFloat() => _value;
        }

        sealed class MemoryStore : IKeyValueStore
        {
            readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            readonly Dictionary<string, string> _strings = new Dictionary<string, string>();
            public int SaveCount;
            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public string GetString(string key, string defaultValue) => _strings.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetString(string key, string value) => _strings[key] = value;
            public void Save() => SaveCount++;
        }

        // FixedRandom(0.5) in a 10x10 area => every target spawns at the centre (5, 5).
        static TapPopGame CreateGame(GameConfig config = null) =>
            new TapPopGame(config ?? new GameConfig(), new FixedRandom(0.5f), 10f, 10f);

        [Test]
        public void FirstTick_SpawnsTargetInsidePlayArea()
        {
            var game = CreateGame();
            game.Tick(0.01f);

            Assert.That(game.Targets.Count, Is.EqualTo(1));
            Assert.That(game.Targets[0].X, Is.EqualTo(5f).Within(1e-4));
            Assert.That(game.Targets[0].Y, Is.EqualTo(5f).Within(1e-4));
        }

        [Test]
        public void TapOnTarget_PopsItAndScores()
        {
            var game = CreateGame();
            Target popped = null;
            game.TargetPopped += t => popped = t;
            game.Tick(0.01f);

            Assert.That(game.TryTap(5f, 5f), Is.True);
            Assert.That(game.Score, Is.EqualTo(1));
            Assert.That(game.Targets, Is.Empty);
            Assert.That(popped, Is.Not.Null);
        }

        [Test]
        public void TapOutsideTarget_DoesNothing()
        {
            var game = CreateGame();
            game.Tick(0.01f);

            Assert.That(game.TryTap(0f, 0f), Is.False);
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.Targets.Count, Is.EqualTo(1));
        }

        [Test]
        public void ExpiredTarget_CostsALife()
        {
            var config = new GameConfig { StartLives = 3, TargetLifetime = 1f };
            var game = CreateGame(config);
            game.Tick(0.01f);
            game.Tick(1f);

            Assert.That(game.Lives, Is.EqualTo(2));
            Assert.That(game.IsGameOver, Is.False);
        }

        [Test]
        public void LosingLastLife_EndsGameAndClearsTargets()
        {
            var config = new GameConfig { StartLives = 1, TargetLifetime = 1f };
            var game = CreateGame(config);
            int gameOverCount = 0;
            game.GameOver += () => gameOverCount++;

            game.Tick(0.01f);
            game.Tick(1f);

            Assert.That(game.IsGameOver, Is.True);
            Assert.That(game.Targets, Is.Empty);
            Assert.That(gameOverCount, Is.EqualTo(1));
            Assert.That(game.TryTap(5f, 5f), Is.False);
        }

        [Test]
        public void Target_ShrinksOverItsLifetime()
        {
            var config = new GameConfig { TargetLifetime = 2f, TargetRadius = 1f, MinRadiusFactor = 0.5f };
            var game = CreateGame(config);
            game.Tick(0.01f);
            var target = game.Targets[0];
            float startRadius = target.CurrentRadius;

            game.Tick(1f); // age = 1s, half of lifetime

            Assert.That(target.CurrentRadius, Is.LessThan(startRadius));
            Assert.That(target.CurrentRadius, Is.EqualTo(0.75f).Within(1e-3));
        }

        [Test]
        public void SpawnInterval_SpeedsUpAndIsClamped()
        {
            var config = new GameConfig
            {
                InitialSpawnInterval = 1f,
                MinSpawnInterval = 0.35f,
                SpawnIntervalDecayPerSecond = 0.01f,
                TargetLifetime = 100000f,
            };
            var game = CreateGame(config);
            Assert.That(game.CurrentSpawnInterval, Is.EqualTo(1f).Within(1e-4));

            game.Tick(10f);
            Assert.That(game.CurrentSpawnInterval, Is.EqualTo(0.9f).Within(1e-4));

            game.Tick(1000f);
            Assert.That(game.CurrentSpawnInterval, Is.EqualTo(0.35f).Within(1e-4));
        }

        [Test]
        public void MaxTargets_IsRespected()
        {
            var config = new GameConfig { MaxTargets = 3, TargetLifetime = 100000f };
            var game = CreateGame(config);
            for (int i = 0; i < 50; i++) game.Tick(1f);

            Assert.That(game.Targets.Count, Is.EqualTo(3));
        }

        [Test]
        public void Restart_ResetsState()
        {
            var config = new GameConfig { StartLives = 1, TargetLifetime = 1f };
            var game = CreateGame(config);
            game.Tick(0.01f);
            game.Tick(1f);
            Assume.That(game.IsGameOver, Is.True);

            game.Restart();

            Assert.That(game.IsGameOver, Is.False);
            Assert.That(game.Lives, Is.EqualTo(1));
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.ElapsedTime, Is.Zero);
        }

        [Test]
        public void HighScores_AreSortedAndReturnRank()
        {
            var highScores = new HighScoreService(new MemoryStore());

            Assert.That(highScores.Submit(5), Is.EqualTo(1));
            Assert.That(highScores.Submit(9), Is.EqualTo(1));
            Assert.That(highScores.Submit(7), Is.EqualTo(2));
            Assert.That(highScores.Submit(5), Is.EqualTo(4)); // ties go below existing equal scores

            Assert.That(highScores.Scores, Is.EqualTo(new[] { 9, 7, 5, 5 }));
            Assert.That(highScores.Best, Is.EqualTo(9));
        }

        [Test]
        public void HighScores_IgnoreZeroAndRespectCapacity()
        {
            var highScores = new HighScoreService(new MemoryStore());
            Assert.That(highScores.Submit(0), Is.Zero);

            for (int i = 1; i <= HighScoreService.Capacity; i++) highScores.Submit(i * 10);

            Assert.That(highScores.Submit(5), Is.Zero, "lower than every entry in a full table");
            Assert.That(highScores.Submit(1000), Is.EqualTo(1));
            Assert.That(highScores.Scores.Count, Is.EqualTo(HighScoreService.Capacity));
            Assert.That(highScores.Scores[HighScoreService.Capacity - 1], Is.EqualTo(20));
        }

        [Test]
        public void HighScores_PersistAcrossInstances()
        {
            var store = new MemoryStore();
            var first = new HighScoreService(store);
            first.Submit(3);
            first.Submit(8);

            var second = new HighScoreService(store);

            Assert.That(second.Scores, Is.EqualTo(new[] { 8, 3 }));
            Assert.That(store.SaveCount, Is.EqualTo(2));
        }

        [Test]
        public void HighScores_MigrateLegacyBestAndSkipCorruptEntries()
        {
            var legacy = new MemoryStore();
            legacy.SetInt("best_score", 42);
            Assert.That(new HighScoreService(legacy).Scores, Is.EqualTo(new[] { 42 }));

            var corrupt = new MemoryStore();
            corrupt.SetString("high_scores", "7,abc,,-3,12");
            Assert.That(new HighScoreService(corrupt).Scores, Is.EqualTo(new[] { 12, 7 }));
        }
    }
}
