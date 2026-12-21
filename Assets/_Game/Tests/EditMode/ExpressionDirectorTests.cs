using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Evil;
using Game.Core.Expressions;
using NUnit.Framework;

namespace Game.Tests
{
    public class ExpressionDirectorTests
    {
        const float Dt = 0.05f;

        /// <summary>A plain game (no evil bubbles at level 1) with up to <paramref name="maxTargets"/> regular bubbles.</summary>
        static VSTapGame Game(float lifetime = 1000f, int maxTargets = 5)
        {
            var config = new GameConfig { TargetLifetime = lifetime, MaxTargets = maxTargets, StartLives = 100000, MaxLives = 100000 };
            config.SpawnPace = new[] { new SpawnPaceCheckpoint(1, 2f) };
            return new VSTapGame(config, new SystemRandom(7), 9f, 12f);
        }

        static ExpressionSettings Fast(params ExpressionEntry[] entries)
        {
            var settings = new ExpressionSettings { GapMin = 0f, GapMax = 0f, MaxAge = 1000f };
            if (entries.Length > 0) settings.Entries = entries;
            return settings;
        }

        [Test]
        public void Defaults_AreRareAndCoverTheEightExpressions()
        {
            var settings = new ExpressionSettings();
            Assert.That(settings.GapMin, Is.GreaterThanOrEqualTo(10f));
            Assert.That(settings.Entries.Select(e => e.Key), Is.EquivalentTo(new[]
            {
                ExpressionKeys.Blink, ExpressionKeys.Wink, ExpressionKeys.Smile, ExpressionKeys.Grin,
                ExpressionKeys.Yawn, ExpressionKeys.Surprised, ExpressionKeys.Tongue, ExpressionKeys.LookAround,
            }));
            Assert.That(settings.Entries.All(e => e.Seconds <= 2f));
            Assert.DoesNotThrow(settings.Validate);
        }

        [Test]
        public void NoTwoExpressionsStartWithinTenSeconds()
        {
            var game = Game(lifetime: 3f); // bubbles keep escaping, so new ones keep popping in
            var director = new ExpressionDirector(new ExpressionSettings(), new SystemRandom(3));
            var starts = new List<float>();
            bool wasActive = false;
            for (float t = 0f; t < 600f; t += Dt)
            {
                game.Tick(Dt);
                director.Update(Dt, game.Targets);
                bool active = director.ActiveTargetId >= 0;
                if (active && !wasActive) starts.Add(t);
                wasActive = active;
            }

            Assert.That(starts.Count, Is.GreaterThan(30), "about one every 14 s");
            Assert.That(starts[0], Is.GreaterThanOrEqualTo(10f - Dt));
            for (int i = 1; i < starts.Count; i++)
                Assert.That(starts[i] - starts[i - 1], Is.GreaterThanOrEqualTo(10f - 1e-3f));
        }

        [Test]
        public void WaitsForABubbleThenStartsAtOnce()
        {
            var game = Game();
            var director = new ExpressionDirector(new ExpressionSettings(), new SystemRandom(3));
            for (float t = 0f; t < 30f; t += Dt) director.Update(Dt, Array.Empty<Target>());
            Assume.That(director.ActiveTargetId, Is.EqualTo(-1));

            for (int i = 0; i < 30 && director.ActiveTargetId < 0; i++)
            {
                game.Tick(Dt);
                director.Update(Dt, game.Targets);
            }

            Assert.That(director.ActiveTargetId, Is.GreaterThanOrEqualTo(0), "starts on the first bubble to pop in");
            var face = game.Targets.First(x => x.Id == director.ActiveTargetId);
            Assert.That(face.Age, Is.LessThanOrEqualTo(new ExpressionSettings().MaxAge));
        }

        [Test]
        public void BubblesAlreadyOnScreenWaitForANewOne()
        {
            var game = Game(maxTargets: 3);
            for (int i = 0; i < 60; i++) game.Tick(Dt); // the screen fills up and stays full
            var director = new ExpressionDirector(new ExpressionSettings { GapMin = 0f, GapMax = 0f }, new SystemRandom(3));
            director.Update(Dt, game.Targets);

            Assert.That(director.ActiveTargetId, Is.EqualTo(-1), "none of them is popping in");
        }

        [Test]
        public void EvilBubblesNeverMakeFaces()
        {
            var game = Game(maxTargets: 0);
            ((IEvilContext)game).SpawnEvil(EvilBubbleDefaults.Imp, 4f, 4f);
            var director = new ExpressionDirector(Fast(), new SystemRandom(3));

            for (float t = 0f; t < 5f; t += Dt)
            {
                game.Tick(Dt);
                director.Update(Dt, game.Targets);
                Assert.That(director.ActiveTargetId, Is.EqualTo(-1));
            }
        }

        [Test]
        public void BubblesAboutToEscapeAreNotPicked()
        {
            var game = Game(lifetime: 2f);
            var director = new ExpressionDirector(Fast(new ExpressionEntry(ExpressionKeys.Blink, 1f, 0.1f)), new SystemRandom(5));
            int starts = 0;
            int last = -1;
            for (float t = 0f; t < 60f; t += Dt)
            {
                game.Tick(Dt);
                director.Update(Dt, game.Targets);
                if (director.ActiveTargetId >= 0 && director.ActiveTargetId != last)
                {
                    var target = game.Targets.First(x => x.Id == director.ActiveTargetId);
                    Assert.That(target.Progress, Is.LessThanOrEqualTo(0.55f + Dt / 2f));
                    Assert.That(target.IsEvil, Is.False);
                    starts++;
                }
                last = director.ActiveTargetId;
            }
            Assert.That(starts, Is.GreaterThan(10));
        }

        [Test]
        public void ExpressionEndsAfterItsDuration()
        {
            var game = Game();
            for (int i = 0; i < 10; i++) game.Tick(Dt);
            var director = new ExpressionDirector(Fast(new ExpressionEntry(ExpressionKeys.Smile, 1f, 1.6f)), new SystemRandom(5));
            director.Update(Dt, game.Targets);
            int id = director.ActiveTargetId;
            Assume.That(id, Is.GreaterThanOrEqualTo(0));

            for (int i = 0; i < 16; i++) director.Update(Dt, game.Targets); // 0.8 s
            Assert.That(director.TryGet(id, out string key, out float progress), Is.True);
            Assert.That(key, Is.EqualTo(ExpressionKeys.Smile));
            Assert.That(progress, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(director.TryGet(id + 1000, out _, out _), Is.False);

            director.Stop();
            var settings = new ExpressionSettings { GapMin = 100f, GapMax = 100f, MaxAge = 1000f, Entries = new[] { new ExpressionEntry(ExpressionKeys.Smile, 1f, 1.6f) } };
            var slow = new ExpressionDirector(settings, new SystemRandom(1));
            for (float t = 0f; t < 100f + Dt; t += Dt) slow.Update(Dt, game.Targets);
            Assume.That(slow.ActiveKey, Is.EqualTo(ExpressionKeys.Smile));
            for (float t = 0f; t < 1.65f; t += Dt) slow.Update(Dt, game.Targets);
            Assert.That(slow.ActiveKey, Is.Null);
        }

        [Test]
        public void PoppingTheBubbleEndsItButKeepsTheWait()
        {
            var game = Game();
            for (int i = 0; i < 20; i++) game.Tick(Dt);
            var settings = new ExpressionSettings { GapMin = 10f, GapMax = 10f, MaxAge = 1000f };
            var director = new ExpressionDirector(settings, new SystemRandom(2));
            float t = 0f;
            while (director.ActiveTargetId < 0) { director.Update(Dt, game.Targets); t += Dt; }
            float started = t;
            var target = game.Targets.First(x => x.Id == director.ActiveTargetId);

            game.TryTap(target.X, target.Y);
            director.Update(Dt, game.Targets);
            t += Dt;
            Assert.That(director.ActiveTargetId, Is.EqualTo(-1));

            while (t < started + 10f - 2 * Dt)
            {
                director.Update(Dt, game.Targets);
                t += Dt;
                Assert.That(director.ActiveTargetId, Is.EqualTo(-1), "the next one waits 10 s from the last start");
            }
        }

        [Test]
        public void PauseFreezesTheExpression()
        {
            var game = Game();
            for (int i = 0; i < 10; i++) game.Tick(Dt);
            var director = new ExpressionDirector(Fast(new ExpressionEntry(ExpressionKeys.Yawn, 1f, 2f)), new SystemRandom(5));
            director.Update(Dt, game.Targets);
            for (int i = 0; i < 10; i++) director.Update(Dt, game.Targets);
            director.TryGet(director.ActiveTargetId, out _, out float before);

            for (int i = 0; i < 100; i++) director.Update(0f, game.Targets);

            director.TryGet(director.ActiveTargetId, out _, out float after);
            Assert.That(after, Is.EqualTo(before));
        }

        [Test]
        public void ZeroWeightExpressionsAreNeverPicked()
        {
            var game = Game();
            var director = new ExpressionDirector(Fast(
                new ExpressionEntry(ExpressionKeys.Blink, 0f, 0.1f),
                new ExpressionEntry(ExpressionKeys.Smile, 1f, 0.1f)), new SystemRandom(9));
            var keys = new HashSet<string>();
            for (float t = 0f; t < 30f; t += Dt)
            {
                game.Tick(Dt);
                director.Update(Dt, game.Targets);
                if (director.ActiveKey != null) keys.Add(director.ActiveKey);
            }
            Assert.That(keys, Is.EquivalentTo(new[] { ExpressionKeys.Smile }));
        }

        [Test]
        public void InvalidSettingsAreRejected()
        {
            void Rejects(Action<ExpressionSettings> change)
            {
                var settings = new ExpressionSettings();
                change(settings);
                Assert.That(() => new ExpressionDirector(settings, new SystemRandom(1)), Throws.InstanceOf<ArgumentException>());
            }

            Rejects(s => s.GapMin = -1f);
            Rejects(s => s.GapMax = 5f);
            Rejects(s => s.MaxProgress = 1.5f);
            Rejects(s => s.Entries = new ExpressionEntry[0]);
            Rejects(s => s.Entries = new[] { new ExpressionEntry("", 1f, 1f) });
            Rejects(s => s.Entries = new[] { new ExpressionEntry("a", 1f, 1f), new ExpressionEntry("a", 1f, 1f) });
            Rejects(s => s.Entries = new[] { new ExpressionEntry("a", 1f, 0f) });
            Rejects(s => s.Entries = new[] { new ExpressionEntry("a", 0f, 1f) });
            Rejects(s => s.Entries = new[] { new ExpressionEntry("a", -1f, 1f) });
        }
    }
}
