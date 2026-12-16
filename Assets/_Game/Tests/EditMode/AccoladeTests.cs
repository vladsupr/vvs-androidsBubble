using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class AccoladeTests
    {
        sealed class FixedRandom : IRandom
        {
            public float NextFloat() => 0.5f;
        }

        /// <summary>Test rule: records every event and awards a fixed rank on every Nth pop.</summary>
        sealed class EveryNthPopRule : IAccoladeRule
        {
            readonly int _n;
            readonly int _rank;
            int _pops;

            public EveryNthPopRule(int n, int rank)
            {
                _n = n;
                _rank = rank;
            }

            public readonly List<GameEventKind> Seen = new List<GameEventKind>();

            public void Reset() => _pops = 0;

            public bool Observe(in GameEvent e, out int rank)
            {
                Seen.Add(e.Kind);
                rank = _rank;
                return e.Kind == GameEventKind.TargetPopped && ++_pops % _n == 0;
            }
        }

        static readonly int[] DefaultThresholds = { 5, 10, 15, 20, 30, 40, 50, 65, 80, 100, 130, 165, 200, 250, 320, 400 };

        static GameEvent Ev(GameEventKind kind) => new GameEvent(kind, 0f);

        static AccoladeSystem CreateDefaultSystem(List<string> earned)
        {
            var system = AccoladeSystem.CreateDefault(new GameConfig());
            system.AccoladeEarned += tier => earned.Add(tier.Phrase);
            system.Observe(Ev(GameEventKind.RunStarted));
            return system;
        }

        static void Pop(AccoladeSystem system, int times)
        {
            for (int i = 0; i < times; i++) system.Observe(Ev(GameEventKind.TargetPopped));
        }

        // ---- Game event stream ----------------------------------------------------------------------

        [Test]
        public void EventStream_PublishesEachHappeningInOrder()
        {
            var config = new GameConfig { StartLives = 1, TargetLifetime = 1f };
            var game = new TapPopGame(config, new FixedRandom(), 10f, 10f);
            var kinds = new List<GameEventKind>();
            game.Event += e => kinds.Add(e.Kind);

            game.Restart();
            game.Tick(0.01f);       // spawn at the centre (5, 5)
            game.TryTap(5f, 5f);    // pop
            game.TryTap(0f, 0f);    // empty tap: a missed tap
            game.Tick(2.5f);        // second spawn...
            game.Tick(1.1f);        // ...expires: last life lost

            Assert.That(kinds, Is.EqualTo(new[]
            {
                GameEventKind.RunStarted,
                GameEventKind.TargetSpawned,
                GameEventKind.TargetPopped,
                GameEventKind.TapMissed,
                GameEventKind.TargetSpawned,
                GameEventKind.TargetExpired,
                GameEventKind.GameOver,
            }));
        }

        [Test]
        public void EventStream_CarriesTargetAndPlayTime()
        {
            var game = new TapPopGame(new GameConfig(), new FixedRandom(), 10f, 10f);
            GameEvent last = default;
            game.Event += e => last = e;

            game.Tick(0.25f);

            Assert.That(last.Kind, Is.EqualTo(GameEventKind.TargetSpawned));
            Assert.That(last.Target, Is.SameAs(game.Targets[0]));
            Assert.That(last.Time, Is.EqualTo(0.25f).Within(1e-5));
        }

        // ---- Ladder ---------------------------------------------------------------------------------

        [Test]
        public void Ladder_HasSixteenTiersInSpecOrder()
        {
            var tiers = new GameConfig().Accolades;
            string[] expected =
            {
                "Good!", "Great!", "Excellent!", "Awesome!", "Super Combo!", "Fantastic!", "Incredible!", "Unstoppable!",
                "Legendary!", "GODLIKE!", "Mind-Blowing!", "Mega Smash!", "Ultra Streak!", "Out of This World!",
                "Beyond Epic!", "LEGENDARY!!!",
            };

            Assert.That(tiers.Length, Is.EqualTo(16));
            for (int i = 0; i < tiers.Length; i++)
            {
                Assert.That(tiers[i].Rank, Is.EqualTo(i));
                Assert.That(tiers[i].Phrase, Is.EqualTo(expected[i]));
            }
            Assert.That(tiers[8], Is.Not.SameAs(tiers[15]), "Legendary! and LEGENDARY!!! are separate tiers");
        }

        [Test]
        public void Ladder_DefaultThresholdsMatchSpec()
        {
            Assert.That(new GameConfig().AccoladeStreakThresholds, Is.EqualTo(DefaultThresholds));
        }

        // ---- Streak rule ----------------------------------------------------------------------------

        [Test]
        public void Streak_EarnsEveryTierExactlyAtItsThreshold()
        {
            var earned = new List<string>();
            var system = CreateDefaultSystem(earned);
            var phrases = new GameConfig().Accolades;

            int popped = 0;
            for (int tier = 0; tier < DefaultThresholds.Length; tier++)
            {
                Pop(system, DefaultThresholds[tier] - 1 - popped);
                Assert.That(earned.Count, Is.EqualTo(tier), $"nothing before streak {DefaultThresholds[tier]}");

                Pop(system, 1);
                popped = DefaultThresholds[tier];
                Assert.That(earned[tier], Is.EqualTo(phrases[tier].Phrase), $"tier earned at streak {popped}");
            }
        }

        [Test]
        public void Streak_NothingBetweenThresholdsOrPastTheTop()
        {
            var earned = new List<string>();
            var system = CreateDefaultSystem(earned);

            Pop(system, 20);
            earned.Clear();
            Pop(system, 9); // 21..29
            Assert.That(earned, Is.Empty);

            Pop(system, 400 - 29);
            earned.Clear();
            Pop(system, 200); // 401..600
            Assert.That(earned, Is.Empty);
        }

        [Test]
        public void Streak_MissResetsAndTheLadderStartsAgain()
        {
            var earned = new List<string>();
            var system = CreateDefaultSystem(earned);

            Pop(system, 12);
            Assert.That(earned, Is.EqualTo(new[] { "Good!", "Great!" }));

            system.Observe(Ev(GameEventKind.TargetExpired));
            earned.Clear();
            Pop(system, 5);

            Assert.That(earned, Is.EqualTo(new[] { "Good!" }));
        }

        [Test]
        public void Streak_IgnoresSpawnsAndEmptyTaps()
        {
            var rule = new StreakAccoladeRule(DefaultThresholds);
            for (int i = 0; i < 7; i++) rule.Observe(Ev(GameEventKind.TargetPopped), out _);
            rule.Observe(Ev(GameEventKind.TargetSpawned), out _); // an empty tap publishes nothing at all

            Assert.That(rule.Streak, Is.EqualTo(7));
        }

        [Test]
        public void Streak_ResetsOnNewRunAndGameOver()
        {
            var rule = new StreakAccoladeRule(DefaultThresholds);
            for (int i = 0; i < 7; i++) rule.Observe(Ev(GameEventKind.TargetPopped), out _);
            rule.Observe(Ev(GameEventKind.GameOver), out _);
            Assert.That(rule.Streak, Is.Zero);

            for (int i = 0; i < 3; i++) rule.Observe(Ev(GameEventKind.TargetPopped), out _);
            rule.Observe(Ev(GameEventKind.RunStarted), out _);
            Assert.That(rule.Streak, Is.Zero);
        }

        [Test]
        public void Streak_InvalidThresholdsAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StreakAccoladeRule(new int[0]));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StreakAccoladeRule(null));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StreakAccoladeRule(new[] { 0, 5 }));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StreakAccoladeRule(new[] { 5, 5 }));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StreakAccoladeRule(new[] { 10, 5 }));
        }

        // ---- Accolade system ------------------------------------------------------------------------

        [Test]
        public void System_EveryRuleSeesEveryEventIncludingNewKinds()
        {
            var tiers = new GameConfig().Accolades;
            var a = new EveryNthPopRule(3, 1);
            var b = new EveryNthPopRule(100, 2);
            var system = new AccoladeSystem(tiers, new IAccoladeRule[] { a, b });

            var futureKind = (GameEventKind)999; // a kind added later reaches rules without any wiring
            system.Observe(Ev(GameEventKind.RunStarted));
            system.Observe(Ev(GameEventKind.TargetSpawned));
            system.Observe(Ev(futureKind));

            var expected = new[] { GameEventKind.RunStarted, GameEventKind.TargetSpawned, futureKind };
            Assert.That(a.Seen, Is.EqualTo(expected));
            Assert.That(b.Seen, Is.EqualTo(expected));
        }

        [Test]
        public void System_TwoRulesCanBothAward()
        {
            var tiers = new GameConfig().Accolades;
            var earned = new List<string>();
            var system = new AccoladeSystem(tiers, new IAccoladeRule[]
            {
                new StreakAccoladeRule(DefaultThresholds),
                new EveryNthPopRule(3, 1), // "Great!" on every 3rd pop
            });
            system.AccoladeEarned += t => earned.Add(t.Phrase);

            system.Observe(Ev(GameEventKind.RunStarted));
            Pop(system, 5);

            Assert.That(earned, Is.EqualTo(new[] { "Great!", "Good!" }));
        }

        [Test]
        public void System_AnnouncesOnlyTheHighestPerEvent()
        {
            var tiers = new GameConfig().Accolades;
            var earned = new List<string>();
            var system = new AccoladeSystem(tiers, new IAccoladeRule[]
            {
                new EveryNthPopRule(1, 0), // "Good!"
                new EveryNthPopRule(1, 5), // "Fantastic!"
            });
            system.AccoladeEarned += t => earned.Add(t.Phrase);

            system.Observe(Ev(GameEventKind.RunStarted));
            Pop(system, 1);

            Assert.That(earned, Is.EqualTo(new[] { "Fantastic!" }));
        }

        [Test]
        public void System_SilentAfterGameOverUntilNextRun()
        {
            var tiers = new GameConfig().Accolades;
            var earned = new List<string>();
            var system = new AccoladeSystem(tiers, new IAccoladeRule[] { new EveryNthPopRule(1, 0) });
            system.AccoladeEarned += t => earned.Add(t.Phrase);

            Pop(system, 1);
            Assert.That(earned, Is.Empty, "no run started yet");

            system.Observe(Ev(GameEventKind.RunStarted));
            system.Observe(Ev(GameEventKind.GameOver));
            Pop(system, 1);
            Assert.That(earned, Is.Empty, "after game over");

            system.Observe(Ev(GameEventKind.RunStarted));
            Pop(system, 1);
            Assert.That(earned, Is.EqualTo(new[] { "Good!" }));
        }

        [Test]
        public void System_AttachedToAGameEarnsGoodAfterFivePops()
        {
            var game = new TapPopGame(new GameConfig { TargetLifetime = 100000f }, new FixedRandom(), 10f, 10f);
            var system = AccoladeSystem.CreateDefault(game.Config);
            var earned = new List<string>();
            system.AccoladeEarned += t => earned.Add(t.Phrase);
            system.Attach(game);

            game.Restart();
            for (int i = 0; i < 5; i++)
            {
                game.Tick(2.1f);        // one spawn at the centre
                game.TryTap(5f, 5f);    // pop it
            }
            system.Detach(game);

            Assert.That(earned, Is.EqualTo(new[] { "Good!" }));
        }

        [Test]
        public void System_RejectsMismatchedConfig()
        {
            var config = new GameConfig { AccoladeStreakThresholds = new[] { 5, 10 } };
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AccoladeSystem.CreateDefault(config));
        }
    }
}
