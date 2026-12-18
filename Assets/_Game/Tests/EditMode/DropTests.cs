using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Drops;
using Game.Core.Evil;
using NUnit.Framework;

namespace Game.Tests
{
    public class DropTests
    {
        const float AreaWidth = 9f;
        const float AreaHeight = 12f; // health drop: radius 0.36, falls 6 units/s, crosses the area in 2 s

        sealed class FixedRandom : IRandom
        {
            readonly float _value;
            public FixedRandom(float value) => _value = value;
            public float NextFloat() => _value;
        }

        /// <summary>
        /// A game without evil bubbles whose normal bubbles never expire. Without <paramref name="bubbles"/> no bubble spawns
        /// at all. The drop random defaults to 0.5: every threshold is exactly 1 (a drop exactly every mean seconds) and
        /// every drop falls in the middle column.
        /// </summary>
        static TapPopGame CreateGame(int lives = 3, IRandom dropRandom = null, bool bubbles = false, Action<GameConfig> configure = null)
        {
            var config = new GameConfig { StartLives = lives, TargetLifetime = 100000f };
            config.Evil.Enabled = false;
            if (!bubbles) config.MaxTargets = 0;
            configure?.Invoke(config);
            return new TapPopGame(config, new FixedRandom(0.5f), AreaWidth, AreaHeight, dropRandom ?? new FixedRandom(0.5f));
        }

        static IDropContext Context(TapPopGame game) => game;

        static void Run(TapPopGame game, float seconds, float step = 0.02f)
        {
            for (float t = 0f; t < seconds - 1e-6f; t += step) game.Tick(Math.Min(step, seconds - t));
        }

        static List<GameEvent> Record(TapPopGame game)
        {
            var events = new List<GameEvent>();
            game.Event += events.Add;
            return events;
        }

        // ---- Lives can be gained -------------------------------------------------------------------

        [Test]
        public void GainLife_AddsUpToTheMaximumOnly()
        {
            var game = CreateGame(lives: 4);
            var events = Record(game);

            Context(game).GainLife(1);
            Assert.That(game.Lives, Is.EqualTo(5));
            Assert.That(events.Count(e => e.Kind == GameEventKind.LifeGained && e.Value == 5), Is.EqualTo(1));

            Context(game).GainLife(1);
            Assert.That(game.Lives, Is.EqualTo(5), "the maximum is 5");
            Assert.That(events.Count(e => e.Kind == GameEventKind.LifeGained), Is.EqualTo(1), "nothing published at the maximum");
        }

        [Test]
        public void Restart_GoesBackToTheStartingLives()
        {
            var game = CreateGame(lives: 3);
            Context(game).GainLife(2);
            Assume.That(game.Lives, Is.EqualTo(5));

            game.Restart();

            Assert.That(game.Lives, Is.EqualTo(3));
        }

        // ---- Registry ------------------------------------------------------------------------------

        [Test]
        public void Registry_DefaultsAreValidAndHaveTheHealthDrop()
        {
            var registry = DropRegistry.CreateDefault(new DropSettings());
            var health = registry.Get(DropDefaults.Health);

            Assert.That(health.Size, Is.EqualTo(0.4f));
            Assert.That(health.WarningSeconds, Is.EqualTo(1f));
            Assert.That(registry.CreateRule(health), Is.InstanceOf<LivesPacedRule>());
            Assert.That(registry.CreateEffect(health), Is.InstanceOf<GainLifeEffect>());
        }

        static DropSettings WithKind(Action<DropDefinition> change)
        {
            var settings = new DropSettings();
            change(settings.Types[0]);
            return settings;
        }

        [Test]
        public void Registry_RejectsUnknownRuleMissingNumberAndZeroFallSpeed()
        {
            var unknown = Assert.Throws<ArgumentException>(() =>
                DropRegistry.CreateDefault(WithKind(d => d.Rule = new BehaviorSpec("everyFullMoon"))));
            Assert.That(unknown.Message, Does.Contain("health").And.Contain("everyFullMoon"));

            var missing = Assert.Throws<ArgumentException>(() =>
                DropRegistry.CreateDefault(WithKind(d => d.Rule = new BehaviorSpec("livesPaced").With("meanAt1", 30f))));
            Assert.That(missing.Message, Does.Contain("health").And.Contain("jitter"));

            Assert.Throws<ArgumentOutOfRangeException>(() => DropRegistry.CreateDefault(WithKind(d => d.FallSpeed = 0f)));
        }

        // ---- Flow ----------------------------------------------------------------------------------

        [Test]
        public void Drop_IsWarnedForOneSecondThenFallsFromTheTopAndIsMissedWithoutPenalty()
        {
            var game = CreateGame();
            var events = Record(game);

            game.ForceDrop(DropDefaults.Health);
            var drop = game.Drops.Single();
            Assert.That(events.Last().Kind, Is.EqualTo(GameEventKind.DropIncoming));
            Assert.That(events.Last().Drop, Is.SameAs(drop));
            Assert.That(drop.State, Is.EqualTo(DropState.Warning));
            Assert.That(drop.X, Is.EqualTo(AreaWidth * 0.5f).Within(1e-4f));
            Assert.That(drop.Y, Is.EqualTo(AreaHeight - drop.Radius).Within(1e-4f), "at the top");
            Assert.That(drop.Radius, Is.EqualTo(0.4f * game.Config.TargetRadius).Within(1e-4f), "well under a bubble");

            Run(game, 0.98f);
            Assert.That(drop.State, Is.EqualTo(DropState.Warning));
            Assert.That(drop.Y, Is.EqualTo(AreaHeight - drop.Radius).Within(1e-4f), "does not move while warned");

            Run(game, 0.04f);
            Assert.That(drop.State, Is.EqualTo(DropState.Falling));
            Assert.That(events.Count(e => e.Kind == GameEventKind.DropSpawned), Is.EqualTo(1));

            Run(game, 1.9f);
            Assert.That(game.Drops, Has.Member(drop), "about 2 s to cross the area");
            Run(game, 0.2f);

            Assert.That(game.Drops, Is.Empty);
            Assert.That(events.Count(e => e.Kind == GameEventKind.DropMissed && e.Drop == drop), Is.EqualTo(1));
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Score, Is.Zero);
        }

        [Test]
        public void Drop_NeverAppearsAtFiveLives()
        {
            var game = CreateGame(lives: 5, dropRandom: new SystemRandom(3));
            var events = Record(game);

            Run(game, 1000f, 0.25f);

            Assert.That(events.Any(e => e.Kind == GameEventKind.DropIncoming), Is.False);
        }

        [Test]
        public void Drop_NeverAppearsWhenDisabled()
        {
            var game = CreateGame(lives: 1, configure: c => c.Drops.Enabled = false);
            var events = Record(game);

            Run(game, 300f, 0.25f);

            Assert.That(events.Any(e => e.Kind == GameEventKind.DropIncoming), Is.False);
        }

        [Test]
        public void Drop_FallsSlowerInSlowMotionAndGameOverClearsIt()
        {
            var game = CreateGame();
            game.ForceDrop(DropDefaults.Health);
            Run(game, 1.02f);
            var drop = game.Drops.Single();
            float top = drop.Y;

            ((IEvilContext)game).SetTargetTimeScale(0.3f, 100f);
            Run(game, 1f);
            Assert.That(top - drop.Y, Is.EqualTo(0.3f * 6f).Within(0.05f), "30% of 6 units/s");

            for (int i = 0; i < 3; i++) ((IEvilContext)game).LoseLife(null);
            Assume.That(game.IsGameOver, Is.True);
            Assert.That(game.Drops, Is.Empty);

            game.Restart();
            Assert.That(game.Drops, Is.Empty);
        }

        // ---- Collecting ----------------------------------------------------------------------------

        [Test]
        public void Tap_CollectsADropInFrontOfABubbleWithoutPopOrMissAndKeepsTheStreak()
        {
            var game = CreateGame(lives: 2, bubbles: true); // bubbles at the centre (4.5, 6), never expiring
            var streak = new StreakAccoladeRule(new[] { 100 });
            game.Event += e => streak.Observe(e, out _);
            game.Tick(0.01f);
            Run(game, 2.02f); // a second bubble at the same spot
            Assume.That(game.Targets.Count, Is.EqualTo(2));
            var bubble = game.Targets.Last();
            Assert.That(game.TryTap(bubble.X, bubble.Y), Is.True); // streak 1, one bubble left at the centre

            game.ForceDrop(DropDefaults.Health);
            Run(game, 1.9f); // warned 1 s, then fell about 0.9 s: y is about 6.3, over the bubble
            var drop = game.Drops.Single();
            Assume.That(game.Targets.Any(t => t.Contains(drop.X, drop.Y)), Is.True, "a bubble is behind the drop");
            int bubbles = game.Targets.Count;
            var events = Record(game);

            Assert.That(game.TryTap(drop.X, drop.Y), Is.True);

            Assert.That(game.Drops, Is.Empty);
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Targets.Count, Is.EqualTo(bubbles), "the bubble behind is not popped");
            Assert.That(events.Select(e => e.Kind), Is.EqualTo(new[] { GameEventKind.DropCollected, GameEventKind.LifeGained }));
            Assert.That(events[0].Drop, Is.SameAs(drop));
            Assert.That(streak.Streak, Is.EqualTo(1));
            Assert.That(game.Score, Is.EqualTo(10), "a drop scores nothing by itself");
        }

        [Test]
        public void Tap_OnAWarningDoesNothingToIt()
        {
            var game = CreateGame(lives: 2);
            game.ForceDrop(DropDefaults.Health);
            game.Tick(0.1f);
            var drop = game.Drops.Single();

            game.TryTap(drop.X, drop.Y);

            Assert.That(game.Drops, Has.Member(drop));
            Assert.That(drop.State, Is.EqualTo(DropState.Warning));
            Assert.That(game.Lives, Is.EqualTo(2));
        }

        [Test]
        public void Tap_HitAreaIsALittleLargerThanTheDrop()
        {
            var game = CreateGame(lives: 2);
            game.ForceDrop(DropDefaults.Health);
            Run(game, 1.02f);
            var drop = game.Drops.Single();

            Assert.That(drop.HitRadius, Is.GreaterThan(drop.Radius));
            Assert.That(game.TryTap(drop.X + drop.Radius * 1.4f, drop.Y), Is.True);
            Assert.That(game.Lives, Is.EqualTo(3));
        }

        // ---- Pacing --------------------------------------------------------------------------------

        [TestCase(1, 30f)]
        [TestCase(2, 60f)]
        [TestCase(3, 90f)]
        [TestCase(4, 150f)]
        public void Pacing_AverageSpacingFollowsTheLives(int lives, float mean)
        {
            var game = CreateGame(lives: lives, dropRandom: new SystemRandom(lives * 31));
            int drops = 0;
            game.Event += e => { if (e.Kind == GameEventKind.DropIncoming) drops++; };
            float seconds = mean * 300f;

            Run(game, seconds, 0.25f); // drops are left to fall, so lives stay the same

            Assert.That(game.Lives, Is.EqualTo(lives));
            Assert.That(seconds / drops, Is.EqualTo(mean).Within(mean * 0.1f));
        }

        [Test]
        public void Pacing_TheFirstDropAtThreeLivesComesAfterNinetySecondsOnAverage()
        {
            var game = CreateGame(lives: 3); // threshold exactly 1
            var events = Record(game);

            Run(game, 89.5f, 0.25f);
            Assert.That(events.Any(e => e.Kind == GameEventKind.DropIncoming), Is.False);
            Run(game, 1f, 0.25f);
            Assert.That(events.Count(e => e.Kind == GameEventKind.DropIncoming), Is.EqualTo(1));
        }

        sealed class FakeContext : IDropContext
        {
            public int Lives { get; set; }
            public int MaxLives => 5;
            public IRandom Random { get; } = new FixedRandom(0.5f);
            public void GainLife(int count) { }
        }

        [Test]
        public void Pacing_AChangeOfLivesKeepsTheProgressMade()
        {
            var rule = new LivesPacedRule(new DropSettings().Types[0].Rule);
            var context = new FakeContext { Lives = 1 }; // threshold exactly 1
            rule.Reset(context);

            Assert.That(rule.Update(context, 15f), Is.False); // halfway at 30 s per drop

            context.Lives = 2; // 60 s per drop: the other half takes 30 s
            Assert.That(rule.Update(context, 29.9f), Is.False);
            Assert.That(rule.Update(context, 0.2f), Is.True);
        }

        [Test]
        public void Pacing_HoldsADueDropUntilThePreviousOneIsGone()
        {
            // A drop due every 30 s exactly, but each one warned for 40 s: the second must wait for the first.
            var game = CreateGame(lives: 1, configure: c => c.Drops.Types[0].WarningSeconds = 40f);
            var events = Record(game);
            game.ForceDrop(DropDefaults.Health);
            var first = game.Drops.Single();

            Run(game, 35f, 0.25f); // the rule came due at 30 s
            Assert.That(game.Drops, Is.EquivalentTo(new[] { first }), "at most one at a time");

            Run(game, 7.5f, 0.25f); // the first fell (40 s warning + 2 s) and was missed
            var second = game.Drops.Single();
            Assert.That(second, Is.Not.SameAs(first), "the held drop starts as soon as the first is gone");
            Assert.That(events.Count(e => e.Kind == GameEventKind.DropIncoming), Is.EqualTo(2));
        }
    }
}
