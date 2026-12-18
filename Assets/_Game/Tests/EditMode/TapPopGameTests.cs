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
            Assert.That(game.Score, Is.EqualTo(10), "a normal pop is worth 10 points");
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
        /// <summary>
        /// Long runs that tap the centre: drops are off, because a falling drop is hit-tested before bubbles and would
        /// take one of the counted taps.
        /// </summary>
        static GameConfig LongLivedTargets()
        {
            var config = new GameConfig { TargetLifetime = 100000f };
            config.Drops.Enabled = false;
            return config;
        }

        /// <summary>Pops <paramref name="count"/> bubbles, waiting for each to spawn (all spawn at the centre).</summary>
        static void PopBubbles(TapPopGame game, int count)
        {
            for (int i = 0; i < count; i++)
            {
                while (game.Targets.Count == 0) game.Tick(0.5f);
                Assert.That(game.TryTap(5f, 5f), Is.True);
            }
        }

        static TapPopGame GameAtLevel(int level)
        {
            var game = CreateGame(LongLivedTargets());
            PopBubbles(game, game.PopsForLevel(level));
            Assume.That(game.Level, Is.EqualTo(level));
            return game;
        }

        [TestCase(1, 0.5f)]    // start: one target every 2 s
        [TestCase(8, 1.25f)]   // halfway to level 15: linear in rate
        [TestCase(15, 2f)]     // about 5 minutes for a typical player
        [TestCase(28, 3f)]     // about 10 minutes
        [TestCase(40, 3f)]     // capped: never faster after level 28
        public void SpawnPace_FollowsDefaultLevelCheckpoints(int level, float expectedPerSecond)
        {
            var game = GameAtLevel(level);

            Assert.That(game.CurrentSpawnRate, Is.EqualTo(expectedPerSecond).Within(1e-4));
            Assert.That(game.CurrentSpawnInterval, Is.EqualTo(1f / expectedPerSecond).Within(1e-4));
        }

        [Test]
        public void SpawnPace_PlayTimeAloneDoesNotSpeedUp()
        {
            var game = CreateGame(LongLivedTargets());
            game.Tick(300f);

            Assert.That(game.Level, Is.EqualTo(1));
            Assert.That(game.CurrentSpawnRate, Is.EqualTo(0.5f).Within(1e-4));
        }

        [Test]
        public void SpawnPace_RestartGoesBackToTheSlowestPace()
        {
            var game = GameAtLevel(20);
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
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CreateGame(With(new SpawnPaceCheckpoint(1, 0f))));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(With(new SpawnPaceCheckpoint(1, 1f), new SpawnPaceCheckpoint(1, 2f))));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(With(new SpawnPaceCheckpoint(10, 1f), new SpawnPaceCheckpoint(5, 2f))));
        }

        [Test]
        public void SpawnPace_SingleCheckpointIsAConstantPace()
        {
            var game = CreateGame(new GameConfig { SpawnPace = new[] { new SpawnPaceCheckpoint(1, 4f) }, TargetLifetime = 100000f });
            PopBubbles(game, 100);

            Assert.That(game.CurrentSpawnRate, Is.EqualTo(4f).Within(1e-4));
        }

        [TestCase(1, 0)]
        [TestCase(2, 9)]
        [TestCase(3, 20)]
        [TestCase(15, 308)]
        [TestCase(28, 945)]
        public void Levels_PopsNeededFollowTheGrowingSteps(int level, int totalPops)
        {
            Assert.That(CreateGame().PopsForLevel(level), Is.EqualTo(totalPops));
        }

        [Test]
        public void Levels_StartAtOneAndTheNinthPopReachesTwo()
        {
            var game = CreateGame(LongLivedTargets());
            Assert.That(game.Level, Is.EqualTo(1));

            PopBubbles(game, 8);
            Assert.That(game.Level, Is.EqualTo(1));

            PopBubbles(game, 1);
            Assert.That(game.Level, Is.EqualTo(2));
        }

        [Test]
        public void Levels_TwentiethPopReachesThree()
        {
            var game = CreateGame(LongLivedTargets());
            PopBubbles(game, 19);
            Assert.That(game.Level, Is.EqualTo(2));

            PopBubbles(game, 1);
            Assert.That(game.Level, Is.EqualTo(3));
        }

        [Test]
        public void Levels_MissesAndEmptyTapsDoNotCount()
        {
            var game = CreateGame(new GameConfig { StartLives = 1000, TargetLifetime = 1f });
            for (int i = 0; i < 60; i++) game.Tick(0.5f); // every target expires
            Assume.That(game.Lives, Is.LessThan(1000));
            for (int i = 0; i < 20; i++) game.TryTap(0f, 0f);

            Assert.That(game.Level, Is.EqualTo(1));
            Assert.That(game.PopsThisRun, Is.EqualTo(0));
        }

        [Test]
        public void Levels_HaveNoCeiling()
        {
            var game = GameAtLevel(40);
            PopBubbles(game, game.PopsForLevel(41) - game.PopsThisRun);

            Assert.That(game.Level, Is.EqualTo(41));
        }

        [Test]
        public void Levels_RestartGoesBackToLevelOne()
        {
            var game = GameAtLevel(12);

            game.Restart();

            Assert.That(game.Level, Is.EqualTo(1));
            Assert.That(game.PopsThisRun, Is.EqualTo(0));
            PopBubbles(game, 8);
            Assert.That(game.Level, Is.EqualTo(1), "a new run needs 9 pops again");
            PopBubbles(game, 1);
            Assert.That(game.Level, Is.EqualTo(2));
        }

        [Test]
        public void Levels_LevelUpIsRaisedAndPublishedAfterThePop()
        {
            var game = CreateGame(LongLivedTargets());
            var levels = new List<int>();
            var kinds = new List<GameEventKind>();
            game.LevelUp += levels.Add;
            game.Event += e => kinds.Add(e.Kind);

            PopBubbles(game, 9);

            Assert.That(levels, Is.EqualTo(new[] { 2 }));
            Assert.That(kinds.FindAll(k => k == GameEventKind.LevelUp).Count, Is.EqualTo(1));
            Assert.That(kinds[kinds.Count - 1], Is.EqualTo(GameEventKind.LevelUp));
            Assert.That(kinds[kinds.Count - 2], Is.EqualTo(GameEventKind.TargetPopped));
        }

        [Test]
        public void Levels_InvalidStepsAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(new GameConfig { LevelStepBase = 0, LevelStepGrowth = 0 }));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                CreateGame(new GameConfig { LevelStepBase = 10, LevelStepGrowth = -1 }));
        }

        [Test]
        public void Levels_TypicalFiveMinuteRunReachesAboutLevelFifteen()
        {
            // A typical player: pops 6 of every 7 bubbles as soon as they appear and lets the 7th expire.
            var game = CreateGame(new GameConfig { StartLives = 1000000 });
            const float dt = 0.05f;
            for (int i = 0; i < (int)(300f / dt); i++)
            {
                game.Tick(dt);
                var targets = game.Targets;
                if (targets.Count > 0 && targets[targets.Count - 1].Id % 7 != 0) game.TryTap(5f, 5f);
            }

            Assert.That(game.IsGameOver, Is.False);
            Assert.That(game.Level, Is.InRange(13, 17));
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
            Assert.That(store.SaveCount, Is.EqualTo(3), "one-time score-scale migration + two submits");
        }

        [Test]
        public void HighScores_MigrateLegacyBestAndSkipCorruptEntries()
        {
            var legacy = new MemoryStore();
            legacy.SetInt("best_score", 42);
            Assert.That(new HighScoreService(legacy).Scores, Is.EqualTo(new[] { 420 }), "legacy 1-point scores are scaled x10");

            var corrupt = new MemoryStore();
            corrupt.SetString("high_scores", "7,abc,,-3,12");
            Assert.That(new HighScoreService(corrupt).Scores, Is.EqualTo(new[] { 120, 70 }));
        }
    }
}
