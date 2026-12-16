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

        // Targets never expire, so long ticks only advance play time.
        static GameConfig LongLivedTargets() => new GameConfig { TargetLifetime = 100000f };

        [TestCase(0f, 0.5f)]      // start: one target every 2 s
        [TestCase(150f, 1.25f)]   // halfway to 5 minutes: linear in rate
        [TestCase(300f, 2f)]      // 5 minutes
        [TestCase(450f, 2.5f)]    // halfway to 10 minutes
        [TestCase(600f, 3f)]      // 10 minutes
        [TestCase(1200f, 3f)]     // capped: never faster after 10 minutes
        public void SpawnPace_FollowsDefaultCheckpoints(float playSeconds, float expectedPerSecond)
        {
            var game = CreateGame(LongLivedTargets());
            if (playSeconds > 0f) game.Tick(playSeconds);

            Assert.That(game.ElapsedTime, Is.EqualTo(playSeconds).Within(1e-3));
            Assert.That(game.CurrentSpawnRate, Is.EqualTo(expectedPerSecond).Within(1e-4));
            Assert.That(game.CurrentSpawnInterval, Is.EqualTo(1f / expectedPerSecond).Within(1e-4));
        }

        [Test]
        public void SpawnPace_RestartGoesBackToTheSlowestPace()
        {
            var game = CreateGame(LongLivedTargets());
            game.Tick(420f);
            Assume.That(game.CurrentSpawnRate, Is.GreaterThan(2f));

            game.Restart();

            Assert.That(game.CurrentSpawnRate, Is.EqualTo(0.5f).Within(1e-4));
        }

        [Test]
        public void SpawnPace_FirstTargetIsImmediateAndTheNextFollowsTheInterval()
        {
            var game = CreateGame(LongLivedTargets());

            game.Tick(0.01f);
            Assert.That(game.Targets.Count, Is.EqualTo(1), "first target appears on the first tick");

            game.Tick(1.9f);
            Assert.That(game.Targets.Count, Is.EqualTo(1), "next target waits ~2 s at the starting pace");

            game.Tick(0.2f);
            Assert.That(game.Targets.Count, Is.EqualTo(2));
        }

        [Test]
        public void SpawnPace_InvalidCheckpointsAreRejected()
        {
            GameConfig With(params SpawnPaceCheckpoint[] pace) => new GameConfig { SpawnPace = pace };

            Assert.Throws<System.ArgumentOutOfRangeException>(() => CreateGame(With()));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CreateGame(new GameConfig { SpawnPace = null }));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CreateGame(With(new SpawnPaceCheckpoint(0f, 0f))));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(With(new SpawnPaceCheckpoint(0f, 1f), new SpawnPaceCheckpoint(0f, 2f))));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(With(new SpawnPaceCheckpoint(10f, 1f), new SpawnPaceCheckpoint(5f, 2f))));
        }

        [Test]
        public void SpawnPace_SingleCheckpointIsAConstantPace()
        {
            var game = CreateGame(new GameConfig { SpawnPace = new[] { new SpawnPaceCheckpoint(0f, 4f) }, TargetLifetime = 100000f });
            game.Tick(1000f);

            Assert.That(game.CurrentSpawnRate, Is.EqualTo(4f).Within(1e-4));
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
