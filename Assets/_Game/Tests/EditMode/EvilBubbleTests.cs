using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Evil;
using NUnit.Framework;

namespace Game.Tests
{
    public class EvilBubbleTests
    {
        const float AreaWidth = 9f;
        const float AreaHeight = 12f; // speed 1.0x = 2.4 units/s

        sealed class FixedRandom : IRandom
        {
            readonly float _value;
            public FixedRandom(float value) => _value = value;
            public float NextFloat() => _value;
        }

        // ---- Helpers --------------------------------------------------------------------------------

        /// <summary>
        /// A game whose normal bubbles never expire. Without <paramref name="normals"/> no normal bubble spawns at all (so
        /// none can catch a tap meant for an evil one); with it, one spawns on the first tick and then (with
        /// <paramref name="slowSpawns"/>) practically never again.
        /// </summary>
        static VSTapGame CreateGame(IRandom random = null, Action<GameConfig> configure = null, bool slowSpawns = true, bool normals = false)
        {
            var config = new GameConfig { TargetLifetime = 100000f };
            if (slowSpawns) config.SpawnPace = new[] { new SpawnPaceCheckpoint(1, 0.001f) };
            if (!normals) config.MaxTargets = 0;
            configure?.Invoke(config);
            return new VSTapGame(config, random ?? new SystemRandom(1234), AreaWidth, AreaHeight);
        }

        static IEvilContext Context(VSTapGame game) => game;

        static Target Spawn(VSTapGame game, string id, float x, float y) => Context(game).SpawnEvil(id, x, y);

        static IEnumerable<Target> Of(VSTapGame game, string id) =>
            game.Targets.Where(t => t.IsEvil && t.Evil.Definition.Id == id);

        static IEnumerable<Target> Normals(VSTapGame game) => game.Targets.Where(t => !t.IsEvil);

        static void Tap(VSTapGame game, Target target) => game.TryTap(target.X, target.Y);

        static void Run(VSTapGame game, float seconds, float step = 0.02f)
        {
            for (float t = 0f; t < seconds - 1e-6f; t += step) game.Tick(Math.Min(step, seconds - t));
        }

        /// <summary>Pops the first normal bubble (spawned on the first tick) to bank 10 points.</summary>
        static void BankFirstNormalPop(VSTapGame game)
        {
            game.Tick(0.01f);
            var normal = Normals(game).Single();
            Tap(game, normal);
            Assume.That(game.Score, Is.EqualTo(10));
        }

        // ---- Registry ------------------------------------------------------------------------------

        [Test]
        public void Registry_DefaultTypesAreValid()
        {
            var registry = EvilBubbleRegistry.CreateDefault(new EvilSettings());

            Assert.That(registry.Definitions.Select(d => d.Id), Is.EquivalentTo(new[]
            {
                EvilBubbleDefaults.Imp, EvilBubbleDefaults.Wraith, EvilBubbleDefaults.Hydra, EvilBubbleDefaults.MiniHydra,
                EvilBubbleDefaults.Hellbomb, EvilBubbleDefaults.WatcherEye, EvilBubbleDefaults.Lucifer,
            }));
        }

        static EvilSettings WithType(params BehaviorSpec[] behaviors) => new EvilSettings
        {
            Types = new[]
            {
                new EvilBubbleDefinition { Id = "gremlin", Name = "Gremlin", Size = 0.7f, HitPoints = 2, BaseSpeed = 1f, MaxSpeed = 1f, Behaviors = behaviors },
            },
        };

        // ---- Escape penalty --------------------------------------------------------------------------

        [TestCase(EvilBubbleDefaults.Imp, EscapePenalty.Points)]
        [TestCase(EvilBubbleDefaults.Wraith, EscapePenalty.None)]
        [TestCase(EvilBubbleDefaults.Hydra, EscapePenalty.None)]
        [TestCase(EvilBubbleDefaults.MiniHydra, EscapePenalty.None)]
        [TestCase(EvilBubbleDefaults.Hellbomb, EscapePenalty.Life)]
        [TestCase(EvilBubbleDefaults.WatcherEye, EscapePenalty.Life)]
        [TestCase(EvilBubbleDefaults.Lucifer, EscapePenalty.Life)] // steals points too: the worse penalty wins
        public void EscapePenalty_DefaultTypes(string typeId, EscapePenalty expected)
        {
            var game = CreateGame();
            var bubble = Spawn(game, typeId, AreaWidth / 2f, AreaHeight / 2f);

            Assert.That(bubble.Evil.EscapePenalty, Is.EqualTo(expected));
        }

        [Test]
        public void EscapePenalty_NewTypeFollowsItsBehaviors()
        {
            var game = CreateGame(configure: c =>
            {
                c.Evil.Types = c.Evil.Types.Concat(WithType(new BehaviorSpec("rise"), new BehaviorSpec("stealPoints").With("amount", 5f)).Types).ToArray();
            });
            var bubble = Spawn(game, "gremlin", AreaWidth / 2f, AreaHeight / 2f);

            Assert.That(bubble.Evil.EscapePenalty, Is.EqualTo(EscapePenalty.Points));
        }

        [Test]
        public void Registry_RejectsUnknownBehaviorNamingTypeAndBehavior()
        {
            var error = Assert.Throws<ArgumentException>(() => EvilBubbleRegistry.CreateDefault(WithType(new BehaviorSpec("teleportTwice"))));
            Assert.That(error.Message, Does.Contain("gremlin").And.Contain("teleportTwice"));
        }

        [Test]
        public void Registry_RejectsMissingParameterAndUnknownLinkedType()
        {
            var missing = Assert.Throws<ArgumentException>(() =>
                EvilBubbleRegistry.CreateDefault(WithType(new BehaviorSpec("jitter").With("intervalMax", 1f).With("maxAngle", 30f))));
            Assert.That(missing.Message, Does.Contain("gremlin").And.Contain("intervalMin"));

            var unknownType = Assert.Throws<ArgumentException>(() =>
                EvilBubbleRegistry.CreateDefault(WithType(new BehaviorSpec("split").With("min", 2f).With("max", 3f).With("into", "ghost"))));
            Assert.That(unknownType.Message, Does.Contain("ghost"));
        }

        [Test]
        public void Registry_RejectsBadNumbers()
        {
            var settings = WithType(new BehaviorSpec("rise"));
            settings.Types[0].Size = 0f;
            Assert.Throws<ArgumentOutOfRangeException>(() => EvilBubbleRegistry.CreateDefault(settings));
        }

        [Test]
        public void Registry_NewTypeFromExistingBehaviorsJustWorks()
        {
            var game = CreateGame(normals: true, configure: c =>
            {
                c.Evil.Types = c.Evil.Types.Concat(WithType(new BehaviorSpec("rise"), new BehaviorSpec("stealPoints").With("amount", 5f)).Types).ToArray();
            });
            BankFirstNormalPop(game);

            var gremlin = Spawn(game, "gremlin", 4f, 1f);
            Tap(game, gremlin);
            Assert.That(gremlin.HitPoints, Is.EqualTo(1), "two taps needed");

            Run(game, 10f); // rises out and steals 5
            Assert.That(Of(game, "gremlin"), Is.Empty);
            Assert.That(game.Score, Is.EqualTo(5));
        }

        // ---- Movement behaviors --------------------------------------------------------------------

        /// <summary>A game with one extra long-lived 'gremlin' type (no normal bubbles), radius 0.63.</summary>
        static VSTapGame GameWithGremlin(IRandom random, float baseSpeed, params BehaviorSpec[] behaviors) =>
            CreateGame(random, c =>
            {
                var gremlin = WithType(behaviors).Types[0];
                gremlin.Lifetime = 1000f;
                gremlin.BaseSpeed = baseSpeed;
                gremlin.MaxSpeed = Math.Max(baseSpeed, 2f);
                c.Evil.Types = c.Evil.Types.Append(gremlin).ToArray();
            });

        [Test]
        public void Drift_BouncesOffTheSidesAndStaysInside()
        {
            var game = GameWithGremlin(new FixedRandom(0f), 1f, new BehaviorSpec("drift")); // heading 0: to the right
            var gremlin = Spawn(game, "gremlin", 4.5f, 6f);

            float minX = gremlin.X, maxX = gremlin.X;
            for (int i = 0; i < 500; i++) // 10 s at 2.4 units/s: several crossings
            {
                game.Tick(0.02f);
                minX = Math.Min(minX, gremlin.X);
                maxX = Math.Max(maxX, gremlin.X);
            }

            Assert.That(game.Targets, Has.Member(gremlin));
            Assert.That(minX, Is.GreaterThanOrEqualTo(gremlin.BaseRadius - 1e-3f));
            Assert.That(maxX, Is.LessThanOrEqualTo(AreaWidth - gremlin.BaseRadius + 1e-3f));
            Assert.That(minX, Is.LessThan(1f), "reached the left side after bouncing");
            Assert.That(maxX, Is.GreaterThan(8f), "reached the right side");
        }

        [Test]
        public void Hover_DriftsAtAFractionOfItsSpeed()
        {
            var game = GameWithGremlin(new FixedRandom(0f), 1f, new BehaviorSpec("hover").With("driftFactor", 0.35f));
            var gremlin = Spawn(game, "gremlin", 4.5f, 6f);

            Run(game, 1f);

            Assert.That(gremlin.X - 4.5f, Is.EqualTo(0.35f * 2.4f).Within(0.02f));
            Assert.That(gremlin.Y, Is.EqualTo(6f).Within(1e-3f));
        }

        [Test]
        public void AvoidPointer_PushesAwayFromTheLastTap()
        {
            var game = GameWithGremlin(new FixedRandom(0.5f), 1f,
                new BehaviorSpec("rise"), new BehaviorSpec("avoidPointer").With("distanceFraction", 0.25f).With("strength", 1.2f));
            var gremlin = Spawn(game, "gremlin", 4.5f, 6f);

            game.Tick(0.1f);
            Assert.That(gremlin.X, Is.EqualTo(4.5f).Within(1e-4f), "no tap yet: straight up");

            Assert.That(game.TryTap(gremlin.X - 1f, gremlin.Y), Is.False, "a miss beside it");
            game.Tick(0.1f);
            Assert.That(gremlin.X, Is.GreaterThan(4.55f), "pushed right, away from the tap");
        }

        [Test]
        public void Dash_WarnsThenDashesAndRagesWhenHurt()
        {
            var game = GameWithGremlin(new FixedRandom(0.5f), 0f, new BehaviorSpec("drift"),
                new BehaviorSpec("dash").With("interval", 2f).With("rageInterval", 1f).With("speed", 3f).With("duration", 0.3f)
                    .With("warning", 0.5f).With("rageBelowHp", 2f).With("rageBaseSpeed", 1.5f));
            var gremlin = Spawn(game, "gremlin", 6f, 6f);
            var cues = new List<EvilCue>();
            game.Event += e => { if (e.Kind == GameEventKind.EvilCue) cues.Add(e.Cue); };

            Run(game, 1.6f);
            Assert.That(gremlin.Evil.DashWarning, Is.True);
            Assert.That(cues, Has.Member(EvilCue.DashWarning));
            Assert.That(gremlin.X, Is.EqualTo(6f).Within(1e-3f), "speed 0 between dashes");

            Run(game, 0.42f); // 2.02 s: dashing left (random 0.5 = angle pi) at 3x
            Assert.That(gremlin.Evil.Dashing, Is.True);
            Assert.That(cues, Has.Member(EvilCue.Dash));
            Run(game, 0.4f);
            Assert.That(gremlin.Evil.Dashing, Is.False);
            Assert.That(6f - gremlin.X, Is.EqualTo(3f * 2.4f * 0.3f).Within(0.1f), "one dash of 0.3 s");

            Tap(game, gremlin); // 2 -> 1 HP: rage
            game.Tick(0.02f);
            Assert.That(gremlin.Evil.Rage, Is.True);
            Assert.That(gremlin.Evil.Speed, Is.EqualTo(1.5f));
        }

        // ---- Spawner -------------------------------------------------------------------------------

        [Test]
        public void Spawner_UnlockLevelsFollowTheTable()
        {
            var settings = new EvilSettings();
            var registry = EvilBubbleRegistry.CreateDefault(settings);
            var spawner = new EvilBubbleSpawner(settings, registry);

            int Unlock(string id) => spawner.EffectiveUnlockLevel(registry.Get(id));
            Assert.That(Unlock(EvilBubbleDefaults.Imp), Is.EqualTo(3));
            Assert.That(Unlock(EvilBubbleDefaults.Wraith), Is.EqualTo(6));
            Assert.That(Unlock(EvilBubbleDefaults.Hydra), Is.EqualTo(9));
            Assert.That(Unlock(EvilBubbleDefaults.Hellbomb), Is.EqualTo(12));
            Assert.That(Unlock(EvilBubbleDefaults.WatcherEye), Is.EqualTo(15));
            Assert.That(Unlock(EvilBubbleDefaults.Lucifer), Is.EqualTo(20));
            Assert.That(Unlock(EvilBubbleDefaults.MiniHydra), Is.EqualTo(int.MaxValue), "only from a Hydra");
            Assert.That(spawner.AnyUnlocked(2), Is.False);
            Assert.That(spawner.AnyUnlocked(3), Is.True);
        }

        [Test]
        public void Spawner_IntroducesAtMostOneNewTypeEveryThreeLevels()
        {
            var settings = new EvilSettings();
            settings.Types[1].UnlockLevel = 4; // Wraith right after the Imp
            var registry = EvilBubbleRegistry.CreateDefault(settings);
            var spawner = new EvilBubbleSpawner(settings, registry);

            Assert.That(spawner.EffectiveUnlockLevel(registry.Get(EvilBubbleDefaults.Wraith)), Is.EqualTo(6));
        }

        [Test]
        public void Spawner_ShareAndWeightsAtHighLevel()
        {
            var settings = new EvilSettings();
            var registry = EvilBubbleRegistry.CreateDefault(settings);
            var spawner = new EvilBubbleSpawner(settings, registry);
            var random = new SystemRandom(42);
            var counts = new Dictionary<string, int>();
            const int spawns = 40000;

            for (int i = 0; i < spawns; i++)
            {
                var d = spawner.Choose(25, Array.Empty<Target>(), Array.Empty<EvilBubbleDefinition>(), random);
                if (d == null) continue;
                counts.TryGetValue(d.Id, out int n);
                counts[d.Id] = n + 1;
            }

            int evil = counts.Values.Sum();
            Assert.That(evil / (float)spawns, Is.EqualTo(0.27f).Within(0.015f));

            float totalWeight = 15f + 10f + 8f + 6f + 4f + 2f;
            foreach (var d in registry.Definitions.Where(d => d.SpawnWeight > 0f))
                Assert.That(counts[d.Id] / (float)evil, Is.EqualTo(d.SpawnWeight / totalWeight).Within(0.02f), d.Id);
        }

        [Test]
        public void Spawner_RespectsOnScreenLimitsAndLuciferExclusivity()
        {
            var game = CreateGame();
            var spawner = game.EvilSpawner;
            var random = new SystemRandom(3);
            Spawn(game, EvilBubbleDefaults.Hellbomb, 4f, 2f);

            var chosen = new HashSet<string>();
            for (int i = 0; i < 20000; i++)
                chosen.Add(spawner.Choose(30, game.Targets, Array.Empty<EvilBubbleDefinition>(), random)?.Id ?? "normal");

            Assert.That(chosen, Has.No.Member(EvilBubbleDefaults.Hellbomb));
            Assert.That(chosen, Has.No.Member(EvilBubbleDefaults.Lucifer));
            Assert.That(chosen, Does.Contain(EvilBubbleDefaults.WatcherEye));

            var announcedLucifer = new[] { game.EvilTypes.Get(EvilBubbleDefaults.Lucifer) };
            chosen.Clear();
            for (int i = 0; i < 20000; i++)
                chosen.Add(spawner.Choose(30, Array.Empty<Target>(), announcedLucifer, random)?.Id ?? "normal");

            Assert.That(chosen, Has.No.Member(EvilBubbleDefaults.Lucifer));
            Assert.That(chosen, Has.No.Member(EvilBubbleDefaults.Hellbomb));
            Assert.That(chosen, Has.No.Member(EvilBubbleDefaults.WatcherEye));
            Assert.That(chosen, Does.Contain(EvilBubbleDefaults.Imp));
        }

        /// <summary>Plays a run popping every bubble the moment it appears; returns the spawn positions and kinds.</summary>
        static List<string> PlayAndRecord(Action<GameConfig> configure, int untilLevel)
        {
            var config = new GameConfig();
            configure(config);
            var game = new VSTapGame(config, new SystemRandom(7), AreaWidth, AreaHeight);
            var log = new List<string>();
            game.TargetSpawned += t => log.Add($"{(t.IsEvil ? t.Evil.Definition.Id : "normal")}@{t.X:0.000},{t.Y:0.000}");

            for (int i = 0; i < 200000 && game.Level < untilLevel && !game.IsGameOver; i++)
            {
                game.Tick(0.05f);
                foreach (var t in game.Targets.ToArray()) if (!t.IsEvil) game.TryTap(t.X, t.Y);
            }
            return log;
        }

        [Test]
        public void Disabled_SpawnsExactlyLikeThePlainGame()
        {
            var disabled = PlayAndRecord(c => c.Evil.Enabled = false, 25);
            var noTypes = PlayAndRecord(c => c.Evil.Types = Array.Empty<EvilBubbleDefinition>(), 25);

            Assert.That(disabled.Count, Is.GreaterThan(500));
            Assert.That(disabled, Has.All.StartsWith("normal"), "only normal bubbles");
            Assert.That(disabled, Is.EqualTo(noTypes), "same spawns, places and random sequence");
        }

        [Test]
        public void Enabled_IsUnchangedBeforeTheFirstUnlock()
        {
            var disabled = PlayAndRecord(c => c.Evil.Enabled = false, 3);
            var enabled = PlayAndRecord(c => { }, 3);

            Assert.That(enabled, Is.EqualTo(disabled));
        }

        [Test]
        public void Enabled_SpawnsImpsFromLevelThree()
        {
            var log = PlayAndRecord(c => { }, 5);

            Assert.That(log.Any(e => e.StartsWith(EvilBubbleDefaults.Imp)), Is.True);
            Assert.That(log.Where(e => !e.StartsWith("normal")).All(e => e.StartsWith(EvilBubbleDefaults.Imp)), Is.True);
        }

        // ---- Hits, misses, scoring -----------------------------------------------------------------

        [Test]
        public void NormalPopScoresTenAndEvilPopScoresItsPointsAndCountsAsAPop()
        {
            var game = CreateGame(normals: true);
            BankFirstNormalPop(game);

            var imp = Spawn(game, EvilBubbleDefaults.Imp, 4f, 2f);
            Assert.That(game.TryTap(imp.X, imp.Y), Is.True);

            Assert.That(game.Score, Is.EqualTo(40));
            Assert.That(game.PopsThisRun, Is.EqualTo(2));
        }

        [Test]
        public void HitRemovesOneHpWithoutPoints()
        {
            var game = CreateGame();
            var events = new List<GameEvent>();
            game.Event += events.Add;
            var eye = Spawn(game, EvilBubbleDefaults.WatcherEye, 4f, 6f);

            Tap(game, eye);

            Assert.That(eye.HitPoints, Is.EqualTo(3));
            Assert.That(game.Score, Is.Zero);
            Assert.That(events.Any(e => e.Kind == GameEventKind.TargetHit && e.Target == eye && e.Value == 3), Is.True);
        }

        [Test]
        public void TapsPassThroughAPhasedWraith()
        {
            var game = CreateGame();
            var wraith = Spawn(game, EvilBubbleDefaults.Wraith, 4f, 1f);
            Run(game, 1.6f);
            Assume.That(wraith.Evil.Phased, Is.True);

            bool hit = game.TryTap(wraith.X, wraith.Y);

            Assert.That(hit, Is.False);
            Assert.That(wraith.HitPoints, Is.EqualTo(1));
            Assert.That(game.Targets, Does.Contain(wraith));
        }

        [Test]
        public void InvincibleBubbleAbsorbsTapsWithoutAMiss()
        {
            var game = CreateGame();
            var eye = Spawn(game, EvilBubbleDefaults.WatcherEye, 4f, 6f);
            Tap(game, eye);
            Run(game, 0.4f); // teleport flash over, still invincible
            Assume.That(eye.Evil.IsInvincible, Is.True);
            var kinds = new List<GameEventKind>();
            game.Event += e => kinds.Add(e.Kind);

            Assert.That(game.TryTap(eye.X, eye.Y), Is.False);
            Assert.That(eye.HitPoints, Is.EqualTo(3));
            Assert.That(kinds, Has.No.Member(GameEventKind.TapMissed));
        }

        [Test]
        public void ScoreNeverDropsBelowZero()
        {
            var game = CreateGame(normals: true);
            BankFirstNormalPop(game); // 10 points
            Spawn(game, EvilBubbleDefaults.Imp, 4f, 1f);

            Run(game, 9f);

            Assert.That(game.Score, Is.Zero);
        }

        [Test]
        public void EscapeWithoutPenaltyCostsNothingAndKeepsTheStreak()
        {
            var game = CreateGame(normals: true);
            var streak = new StreakAccoladeRule(new[] { 100 });
            game.Event += e => streak.Observe(e, out _);
            BankFirstNormalPop(game);
            Spawn(game, EvilBubbleDefaults.Wraith, 4f, 1f);

            Run(game, 10f);

            Assert.That(Of(game, EvilBubbleDefaults.Wraith), Is.Empty);
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Score, Is.EqualTo(10));
            Assert.That(streak.Streak, Is.EqualTo(1));
        }

        // ---- The six types -------------------------------------------------------------------------

        [Test]
        public void Imp_ZigZagsUpAndStealsFiftyOnEscape()
        {
            var game = CreateGame();
            var events = new List<GameEvent>();
            game.Event += events.Add;
            for (int i = 0; i < 7; i++) Tap(game, Spawn(game, EvilBubbleDefaults.Imp, 4f, 6f)); // bank 210
            Assume.That(game.Score, Is.EqualTo(210));

            var imp = Spawn(game, EvilBubbleDefaults.Imp, 4f, 1f);
            Run(game, 1f);
            float headingDegrees = imp.Evil.Heading * 180f / (float)Math.PI;
            Assert.That(headingDegrees, Is.InRange(30f, 150f), "within ±60° of straight up");
            Assert.That(events.Count(e => e.Cue == EvilCue.DirectionChange && e.Target == imp), Is.GreaterThanOrEqualTo(1));

            Run(game, 8f);
            Assert.That(game.Score, Is.EqualTo(160));
            Assert.That(events.Any(e => e.Kind == GameEventKind.ScoreChanged && e.Value == -50), Is.True);
        }

        [Test]
        public void Wraith_SwaysAndPhasesOnAFixedCycle()
        {
            var game = CreateGame();
            var wraith = Spawn(game, EvilBubbleDefaults.Wraith, 4.5f, 1f);

            float minX = wraith.X, maxX = wraith.X;
            void Watch(float seconds)
            {
                for (float t = 0f; t < seconds - 1e-6f; t += 0.02f)
                {
                    game.Tick(0.02f);
                    minX = Math.Min(minX, wraith.X);
                    maxX = Math.Max(maxX, wraith.X);
                }
            }

            Watch(1.4f);
            Assert.That(wraith.Evil.Phased, Is.False);
            Watch(0.2f);  // 1.6 s
            Assert.That(wraith.Evil.Phased, Is.True);
            Watch(1.0f);  // 2.6 s: visible again
            Assert.That(wraith.Evil.Phased, Is.False);
            Assert.That(maxX - minX, Is.GreaterThan(1.5f), "sways sideways (amplitude 15% of 9 = 1.35 each way)");
        }

        [Test]
        public void Hydra_CracksThenSplitsIntoMiniHydrasThatDoNotSplit()
        {
            var game = CreateGame();
            var hydra = Spawn(game, EvilBubbleDefaults.Hydra, 4.5f, 6f);

            Tap(game, hydra);
            Assert.That(hydra.Evil.Cracked, Is.True);
            Tap(game, hydra);

            Assert.That(game.Score, Is.EqualTo(20));
            var minis = Of(game, EvilBubbleDefaults.MiniHydra).ToList();
            Assert.That(minis.Count, Is.InRange(2, 3));
            Assert.That(minis.All(m => Math.Abs(m.BaseRadius - 0.9f * 0.5f) < 1e-4f && m.HitPoints == 1), Is.True);

            Tap(game, minis[0]);
            Assert.That(game.Score, Is.EqualTo(35));
            Assert.That(Of(game, EvilBubbleDefaults.MiniHydra).Count(), Is.EqualTo(minis.Count - 1), "minis do not split");
        }

        [Test]
        public void Hellbomb_PoppedInTimeBlastsItsNeighboursForPoints()
        {
            var game = CreateGame(new FixedRandom(0.5f), slowSpawns: false, normals: true); // normals at the centre (4.5, 6)
            game.Tick(0.01f);
            Run(game, 2.1f); // second normal at the same spot
            Assume.That(Normals(game).Count(), Is.EqualTo(2));

            var bomb = Spawn(game, EvilBubbleDefaults.Hellbomb, 4.5f, 7.8f); // edge gap ~0.9 < 1.5 x radius
            Tap(game, bomb);
            Tap(game, bomb);
            Assert.That(bomb.Evil.Cracked, Is.True);
            Assert.That(bomb.HitPoints, Is.EqualTo(1), "three taps needed");
            Assert.That(Normals(game).Count(), Is.EqualTo(2), "no blast before it pops");
            Tap(game, bomb);

            Assert.That(game.Score, Is.EqualTo(40 + 10 + 10));
            Assert.That(game.PopsThisRun, Is.EqualTo(3));
        }

        [Test]
        public void Hellbomb_StopsAtTheTopAndBlowsUpOnThePlayer()
        {
            var game = CreateGame();
            var events = new List<GameEvent>();
            game.Event += events.Add;
            var bomb = Spawn(game, EvilBubbleDefaults.Hellbomb, 4.5f, 9f);

            Run(game, 5.9f);
            Assert.That(game.Targets, Does.Contain(bomb), "waits at the top for its 6 s countdown");
            Assert.That(bomb.Y, Is.EqualTo(AreaHeight - bomb.CurrentRadius).Within(1e-3f));

            Run(game, 0.2f);
            Assert.That(game.Targets, Has.No.Member(bomb));
            Assert.That(game.Lives, Is.EqualTo(2));
            Assert.That(events.Any(e => e.Cue == EvilCue.PlayerBlast), Is.True);
            Assert.That(events.Any(e => e.Kind == GameEventKind.LifeLost && e.Value == 2), Is.True);
        }

        [Test]
        public void WatcherEye_TeleportsFarAndIsInvincibleForTwoSeconds()
        {
            var game = CreateGame();
            var eye = Spawn(game, EvilBubbleDefaults.WatcherEye, 2f, 2f);

            Tap(game, eye);
            Assert.That(eye.Evil.Teleporting, Is.True);
            Run(game, 0.32f);

            Assert.That(eye.Evil.Teleporting, Is.False);
            float moved = (float)Math.Sqrt((eye.X - 2f) * (eye.X - 2f) + (eye.Y - 2f) * (eye.Y - 2f));
            Assert.That(moved, Is.GreaterThanOrEqualTo(0.3f * AreaHeight - 0.2f));
            Assert.That(eye.Evil.IsInvincible, Is.True);

            Run(game, 2.05f);
            Assert.That(eye.Evil.IsInvincible, Is.False);
        }

        [Test]
        public void WatcherEye_SpeedsUpOnMissedTapsUpToTwoPointFour()
        {
            var game = CreateGame();
            var eye = Spawn(game, EvilBubbleDefaults.WatcherEye, 1f, 1f);
            Assume.That(eye.Evil.Speed, Is.EqualTo(1.45f).Within(1e-4f));

            game.TryTap(8.5f, 11.5f); // empty corner
            Assert.That(eye.Evil.Speed, Is.EqualTo(1.65f).Within(1e-4f));

            for (int i = 0; i < 10; i++) game.TryTap(8.5f, 11.5f);
            Assert.That(eye.Evil.Speed, Is.EqualTo(2.4f).Within(1e-4f));
        }

        [Test]
        public void WatcherEye_EscapeCostsALife()
        {
            var game = CreateGame();
            Spawn(game, EvilBubbleDefaults.WatcherEye, 4.5f, 6f);

            Run(game, 13.9f);
            Assert.That(Of(game, EvilBubbleDefaults.WatcherEye).Count(), Is.EqualTo(1));
            Run(game, 0.2f);

            Assert.That(Of(game, EvilBubbleDefaults.WatcherEye), Is.Empty);
            Assert.That(game.Lives, Is.EqualTo(2));
        }

        [Test]
        public void ForcedBoss_WarnsAtOnceAndAppearsTwoSecondsLater()
        {
            var game = CreateGame(normals: true);
            game.Tick(0.01f); // a normal bubble on screen: a forced boss does not wait for it
            var events = new List<GameEvent>();
            game.Event += events.Add;

            game.ForceSpawnEvil(EvilBubbleDefaults.Lucifer);
            Assert.That(events.Any(e => e.Kind == GameEventKind.BossIncoming && e.Tag == EvilBubbleDefaults.Lucifer), Is.True);
            Assert.That(events.Any(e => e.Kind == GameEventKind.EvilAnnounced), Is.False, "the boss warning replaces the announcement");
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Warning));

            game.ForceSpawnEvil(EvilBubbleDefaults.WatcherEye); // ignored while a sequence runs
            Run(game, 1.9f);
            Assert.That(Of(game, EvilBubbleDefaults.Lucifer), Is.Empty);

            Run(game, 0.2f);
            Assert.That(Of(game, EvilBubbleDefaults.Lucifer).Count(), Is.EqualTo(1));
            Assert.That(Of(game, EvilBubbleDefaults.WatcherEye), Is.Empty);
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Fight));
            Assert.That(game.BossTarget, Is.SameAs(Of(game, EvilBubbleDefaults.Lucifer).Single()));
        }

        [Test]
        public void Lucifer_FireRingSummonsAndRage()
        {
            var game = CreateGame(new FixedRandom(0.5f), slowSpawns: false, normals: true);
            game.Tick(0.01f); // a normal bubble at the centre (4.5, 6)
            var lucifer = Spawn(game, EvilBubbleDefaults.Lucifer, 4.5f, 8.6f); // edge gap 1.7 < 2 x 1.44
            var events = new List<GameEvent>();
            game.Event += events.Add;

            Tap(game, lucifer); // 7 HP: ring burns the normal bubble, no points
            Assert.That(Normals(game), Is.Empty);
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.PopsThisRun, Is.Zero);
            Assert.That(events.Any(e => e.Kind == GameEventKind.TargetDestroyed), Is.True);

            Tap(game, lucifer); // 6 HP
            Tap(game, lucifer); // 5 HP
            Assert.That(Of(game, EvilBubbleDefaults.Imp), Is.Empty);
            Tap(game, lucifer); // 4 HP: summon 2 Imps
            Assert.That(Of(game, EvilBubbleDefaults.Imp).Count(), Is.EqualTo(2));

            Tap(game, lucifer); // 3 HP
            Tap(game, lucifer); // 2 HP: two more Imps
            Assert.That(Of(game, EvilBubbleDefaults.Imp).Count(), Is.EqualTo(4));

            game.Tick(0.01f);
            Assert.That(lucifer.Evil.Rage, Is.True);
            Assert.That(lucifer.Evil.Speed, Is.GreaterThanOrEqualTo(2.2f));
        }

        [Test]
        public void Lucifer_TeleportsElsewhereEveryFewSecondsAndAbsorbsTapsMeanwhile()
        {
            var game = CreateGame();
            var lucifer = Spawn(game, EvilBubbleDefaults.Lucifer, 4.5f, 6f);
            Assume.That(lucifer.Evil.Speed, Is.EqualTo(1.5f).Within(1e-4f));
            float outX = 0f, outY = 0f, inX = 0f, inY = 0f, outTime = -1f;
            int ins = 0;
            var kinds = new List<GameEventKind>();
            game.Event += e =>
            {
                kinds.Add(e.Kind);
                if (e.Target != lucifer) return;
                if (e.Cue == EvilCue.TeleportOut && outTime < 0f) { outX = lucifer.X; outY = lucifer.Y; outTime = e.Time; }
                if (e.Cue == EvilCue.TeleportIn && ins++ == 0) { inX = lucifer.X; inY = lucifer.Y; }
            };

            for (int i = 0; i < 250 && outTime < 0f; i++) game.Tick(0.02f); // within 5 s
            Assert.That(outTime, Is.InRange(3f, 5.05f), "first teleport after 3-5 s");
            Assert.That(lucifer.Evil.Teleporting, Is.True);

            Assert.That(game.TryTap(lucifer.X, lucifer.Y), Is.False, "absorbed while it flashes");
            Assert.That(lucifer.HitPoints, Is.EqualTo(8));
            Assert.That(kinds, Has.No.Member(GameEventKind.TapMissed));

            Run(game, 0.4f);
            Assert.That(ins, Is.EqualTo(1));
            Assert.That(lucifer.Evil.Teleporting, Is.False);
            float moved = (float)Math.Sqrt((inX - outX) * (inX - outX) + (inY - outY) * (inY - outY));
            Assert.That(moved, Is.GreaterThanOrEqualTo(0.25f * AreaHeight), "a different part of the screen");
        }

        [Test]
        public void Lucifer_PossessesANormalBubbleEveryFiveSeconds()
        {
            var game = CreateGame(normals: true);
            game.Tick(0.01f); // one long-lived normal bubble
            var normal = Normals(game).Single();
            Spawn(game, EvilBubbleDefaults.Lucifer, 4.5f, 6f);

            Run(game, 5.05f);

            Assert.That(game.Targets, Has.No.Member(normal));
            Assert.That(Of(game, EvilBubbleDefaults.Imp).Count(), Is.EqualTo(1));
        }

        [Test]
        public void Lucifer_EscapeCostsALifeAndTenPercent()
        {
            var game = CreateGame(normals: true);
            BankFirstNormalPop(game);
            for (int i = 0; i < 3; i++)
            {
                var bomb = Spawn(game, EvilBubbleDefaults.Hellbomb, 4.5f, 3f);
                for (int hit = 0; hit < 3; hit++) Tap(game, bomb); // 3 x 40
            }
            Assume.That(game.Score, Is.EqualTo(130));

            Spawn(game, EvilBubbleDefaults.Lucifer, 4.5f, 6f);
            Run(game, 17.9f);
            Assert.That(Of(game, EvilBubbleDefaults.Lucifer).Count(), Is.EqualTo(1), "18 s lifetime");
            Run(game, 0.15f);

            Assert.That(Of(game, EvilBubbleDefaults.Lucifer), Is.Empty);
            Assert.That(game.Score, Is.EqualTo(117), "130 - 10% (13)");
            Assert.That(game.Lives, Is.EqualTo(2));
        }

        [Test]
        public void Lucifer_PopGivesSixSixSixAndSlowMotion()
        {
            var game = CreateGame();
            var lucifer = Spawn(game, EvilBubbleDefaults.Lucifer, 4.5f, 6f);

            for (int i = 0; i < 7; i++) Tap(game, lucifer);
            Assert.That(game.Targets, Has.Member(lucifer), "eight taps needed");
            Tap(game, lucifer);

            Assert.That(game.Targets, Has.No.Member(lucifer));
            Assert.That(game.Score, Is.EqualTo(666));
            Assert.That(game.TargetTimeScale, Is.EqualTo(0.3f).Within(1e-4f));

            var imp = Of(game, EvilBubbleDefaults.Imp).First(); // summoned on the way
            float ageBefore = imp.Age;
            game.Tick(1f);
            Assert.That(imp.Age - ageBefore, Is.EqualTo(0.3f).Within(1e-3f), "bubbles age at 30%");

            Run(game, 2.1f);
            Assert.That(game.TargetTimeScale, Is.EqualTo(1f));
        }
        // ---- Boss-bubbles --------------------------------------------------------------------------

        [Test]
        public void Boss_DefaultBossesAreHellbombWatcherEyeAndLucifer()
        {
            var registry = EvilBubbleRegistry.CreateDefault(new EvilSettings());

            Assert.That(registry.Definitions.Where(d => d.IsBoss).Select(d => d.Id), Is.EquivalentTo(new[]
            {
                EvilBubbleDefaults.Hellbomb, EvilBubbleDefaults.WatcherEye, EvilBubbleDefaults.Lucifer,
            }));
        }

        [Test]
        public void Registry_RejectsABossThatCannotCostALife()
        {
            var settings = WithType(new BehaviorSpec("rise"), new BehaviorSpec("stealPoints").With("amount", 5f));
            settings.Types[0].IsBoss = true;

            var error = Assert.Throws<ArgumentException>(() => EvilBubbleRegistry.CreateDefault(settings));
            Assert.That(error.Message, Does.Contain("gremlin").And.Contain("loseLife"));
        }

        [Test]
        public void Spawner_LeavesBossesOutWhenNotAllowed()
        {
            var settings = new EvilSettings();
            var registry = EvilBubbleRegistry.CreateDefault(settings);
            var spawner = new EvilBubbleSpawner(settings, registry);
            var random = new SystemRandom(5);
            var chosen = new HashSet<string>();

            for (int i = 0; i < 2000; i++)
                chosen.Add(spawner.Choose(30, Array.Empty<Target>(), Array.Empty<EvilBubbleDefinition>(), random, bossesAllowed: false)?.Id ?? "normal");

            Assert.That(chosen.Where(id => id != "normal").Any(id => registry.Get(id).IsBoss), Is.False);
            Assert.That(chosen, Does.Contain(EvilBubbleDefaults.Imp));
        }

        /// <summary>
        /// A game where every regular spawn picks <paramref name="bossId"/> (unlocked from level 1) whenever bosses are
        /// allowed, and a normal bubble otherwise; 5 spawns per second, normal bubbles never expire.
        /// </summary>
        static VSTapGame BossGame(string bossId = EvilBubbleDefaults.Hellbomb) => CreateGame(slowSpawns: false, normals: true, configure: c =>
        {
            c.SpawnPace = new[] { new SpawnPaceCheckpoint(1, 5f) };
            c.Evil.Share = 1f;
            foreach (var d in c.Evil.Types)
            {
                d.SpawnWeight = d.Id == bossId ? 1f : 0f;
                if (d.Id == bossId) d.UnlockLevel = 1;
            }
        });

        [Test]
        public void Boss_WaitsForAnEmptyScreenThenWarnsThenIsFoughtAlone()
        {
            var game = BossGame();
            var events = new List<GameEvent>();
            game.Event += events.Add;
            var wraith = Spawn(game, EvilBubbleDefaults.Wraith, 4.5f, 1f); // still on screen when the boss is picked

            game.Tick(0.01f); // the first regular spawn picks the boss
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Clearing));
            Assert.That(game.PendingBoss.Id, Is.EqualTo(EvilBubbleDefaults.Hellbomb));
            Assert.That(events.Any(e => e.Kind == GameEventKind.BossQueued && e.Tag == EvilBubbleDefaults.Hellbomb), Is.True);

            Run(game, 1f); // 5 spawns per second, yet nothing new appears
            Assert.That(game.Targets, Is.EquivalentTo(new[] { wraith }));
            Assert.That(events.Any(e => e.Kind == GameEventKind.BossIncoming), Is.False, "waits for the wraith");

            Tap(game, wraith); // the screen is empty
            game.Tick(0.01f);
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Warning));
            Assert.That(events.Any(e => e.Kind == GameEventKind.BossIncoming && e.Tag == EvilBubbleDefaults.Hellbomb), Is.True);

            Run(game, 1.9f);
            Assert.That(game.Targets, Is.Empty, "nothing spawns during the warning");
            Run(game, 0.15f);
            var bomb = Of(game, EvilBubbleDefaults.Hellbomb).Single();
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Fight));
            Assert.That(game.BossTarget, Is.SameAs(bomb));

            Run(game, 1f);
            Assert.That(game.Targets, Is.EquivalentTo(new[] { bomb }), "fought alone");

            for (int i = 0; i < 3; i++) Tap(game, bomb);
            Assert.That(game.Targets, Is.Empty);
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.None));
            Assert.That(events.Count(e => e.Kind == GameEventKind.BossEnded && e.Value == 1 && e.Tag == EvilBubbleDefaults.Hellbomb), Is.EqualTo(1));

            Run(game, 0.15f);
            Assert.That(game.Targets, Is.Empty, "the next spawn waits one interval (0.2 s)");
            Run(game, 0.1f);
            Assert.That(Normals(game).Count(), Is.EqualTo(1), "regular spawning resumed; the cooldown keeps bosses out");
        }

        [Test]
        public void Boss_EscapeEndsTheFightAndCostsALife()
        {
            var game = CreateGame();
            var events = new List<GameEvent>();
            game.Event += events.Add;

            game.ForceSpawnEvil(EvilBubbleDefaults.WatcherEye);
            Run(game, 2.05f);
            Assume.That(game.BossPhase, Is.EqualTo(BossPhase.Fight));

            Run(game, 14.1f);

            Assert.That(Of(game, EvilBubbleDefaults.WatcherEye), Is.Empty);
            Assert.That(game.Lives, Is.EqualTo(2));
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.None));
            Assert.That(events.Any(e => e.Kind == GameEventKind.BossEnded && e.Value == 0), Is.True);
            Assert.That(game.BossCooldownLeft, Is.GreaterThan(0f));
        }

        [Test]
        public void Boss_SummonsStillAppearDuringTheFight()
        {
            var game = BossGame(EvilBubbleDefaults.Lucifer);
            game.ForceSpawnEvil(EvilBubbleDefaults.Lucifer);
            Run(game, 2.05f);
            var lucifer = game.BossTarget;
            Assume.That(lucifer, Is.Not.Null);

            for (int i = 0; i < 4; i++) Tap(game, lucifer); // 8 -> 4 HP: two Imps
            Assert.That(Of(game, EvilBubbleDefaults.Imp).Count(), Is.EqualTo(2));

            Run(game, 0.5f); // 5 spawns per second, but none during the fight
            Assert.That(Normals(game), Is.Empty);
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.Fight));
        }

        [Test]
        public void Boss_CooldownKeepsBossesOutForThirtySeconds()
        {
            var game = BossGame();
            var queuedAt = new List<float>();
            game.Event += e => { if (e.Kind == GameEventKind.BossQueued) queuedAt.Add(e.Time); };

            game.ForceSpawnEvil(EvilBubbleDefaults.Hellbomb);
            Run(game, 2.05f);
            var bomb = game.BossTarget;
            for (int i = 0; i < 3; i++) Tap(game, bomb);
            float endedAt = game.ElapsedTime;
            Assume.That(game.BossCooldownLeft, Is.EqualTo(30f));

            // Keep popping the normal bubbles that spawn meanwhile, so a boss could appear at any time.
            for (int i = 0; i < 31 * 20 && queuedAt.Count == 0; i++)
            {
                game.Tick(0.05f);
                foreach (var t in game.Targets.ToArray()) if (!t.IsEvil) Tap(game, t);
            }

            Assert.That(queuedAt.Count, Is.EqualTo(1), "a boss is picked again once the cooldown is over");
            Assert.That(queuedAt[0] - endedAt, Is.InRange(29.95f, 30.3f));
        }

        [Test]
        public void Boss_SequenceResetsOnGameOverAndRestart()
        {
            var game = BossGame();
            Spawn(game, EvilBubbleDefaults.Wraith, 4.5f, 1f);
            game.Tick(0.01f);
            Assume.That(game.BossPhase, Is.EqualTo(BossPhase.Clearing));

            for (int i = 0; i < 3; i++) Context(game).LoseLife(null);
            Assert.That(game.IsGameOver, Is.True);
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.None));
            Assert.That(game.PendingBoss, Is.Null);

            game.Restart();
            Assert.That(game.BossPhase, Is.EqualTo(BossPhase.None));
            Assert.That(game.BossCooldownLeft, Is.Zero);
        }

        // ---- Intro log -----------------------------------------------------------------------------

        sealed class MemoryStore : IKeyValueStore
        {
            public readonly Dictionary<string, int> Ints = new Dictionary<string, int>();
            public int GetInt(string key, int defaultValue) => Ints.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetInt(string key, int value) => Ints[key] = value;
            public string GetString(string key, string defaultValue) => defaultValue;
            public void SetString(string key, string value) { }
            public void Save() { }
        }

        [Test]
        public void IntroLog_ShowsEachTypeOncePerDevice()
        {
            var store = new MemoryStore();
            var log = new EvilIntroLog(store);

            Assert.That(log.TryMarkShown(EvilBubbleDefaults.Imp), Is.True, "first Imp ever");
            Assert.That(log.TryMarkShown(EvilBubbleDefaults.Imp), Is.False);
            Assert.That(log.TryMarkShown(EvilBubbleDefaults.Wraith), Is.True, "each type has its own intro");
            Assert.That(store.Ints["evil_intro_imp"], Is.EqualTo(1));

            var later = new EvilIntroLog(store); // next app start
            Assert.That(later.TryMarkShown(EvilBubbleDefaults.Imp), Is.False);
            Assert.That(later.WasShown(EvilBubbleDefaults.Hydra), Is.False);
        }

        // ---- Boss variety --------------------------------------------------------------------------

        static EvilBubbleSpawner DefaultSpawner() =>
            new EvilBubbleSpawner(new EvilSettings(), EvilBubbleRegistry.CreateDefault(new EvilSettings()));

        static EvilBubbleDefinition Vary(EvilBubbleSpawner spawner, string picked, int level, string[] met, string last,
            IRandom random = null)
        {
            var registry = EvilBubbleRegistry.CreateDefault(new EvilSettings());
            return spawner.VaryBoss(registry.Get(picked), level, new HashSet<string>(met), last, Array.Empty<Target>(),
                Array.Empty<EvilBubbleDefinition>(), random ?? new SystemRandom(3));
        }

        [Test]
        public void BossVariety_NewlyUnlockedBossIsMetFirst()
        {
            var boss = Vary(DefaultSpawner(), EvilBubbleDefaults.Hellbomb, 15, new[] { EvilBubbleDefaults.Hellbomb }, EvilBubbleDefaults.Hellbomb);
            Assert.That(boss.Id, Is.EqualTo(EvilBubbleDefaults.WatcherEye));
        }

        [Test]
        public void BossVariety_UnmetBossesComeNewestFirst()
        {
            var spawner = DefaultSpawner();
            Assert.That(Vary(spawner, EvilBubbleDefaults.Hellbomb, 20, new string[0], null).Id, Is.EqualTo(EvilBubbleDefaults.Lucifer));
            Assert.That(Vary(spawner, EvilBubbleDefaults.Hellbomb, 20, new[] { EvilBubbleDefaults.Lucifer }, EvilBubbleDefaults.Lucifer).Id,
                Is.EqualTo(EvilBubbleDefaults.WatcherEye));
            Assert.That(Vary(spawner, EvilBubbleDefaults.Hellbomb, 20, new[] { EvilBubbleDefaults.Lucifer, EvilBubbleDefaults.WatcherEye },
                EvilBubbleDefaults.WatcherEye).Id, Is.EqualTo(EvilBubbleDefaults.Hellbomb));
        }

        [Test]
        public void BossVariety_LockedBossesAreNotMetEarly()
        {
            var boss = Vary(DefaultSpawner(), EvilBubbleDefaults.Hellbomb, 14, new string[0], null);
            Assert.That(boss.Id, Is.EqualTo(EvilBubbleDefaults.Hellbomb), "the Watcher Eye unlocks at 15");
        }

        [Test]
        public void BossVariety_NoBossTwiceInARow()
        {
            var spawner = DefaultSpawner();
            var all = new[] { EvilBubbleDefaults.Hellbomb, EvilBubbleDefaults.WatcherEye, EvilBubbleDefaults.Lucifer };
            var random = new SystemRandom(11);
            var seen = new HashSet<string>();
            for (int i = 0; i < 200; i++)
                seen.Add(Vary(spawner, EvilBubbleDefaults.Hellbomb, 25, all, EvilBubbleDefaults.Hellbomb, random).Id);

            Assert.That(seen, Is.EquivalentTo(new[] { EvilBubbleDefaults.WatcherEye, EvilBubbleDefaults.Lucifer }));
            Assert.That(Vary(spawner, EvilBubbleDefaults.Lucifer, 25, all, EvilBubbleDefaults.Hellbomb).Id, Is.EqualTo(EvilBubbleDefaults.Lucifer),
                "a pick that isn't a repeat stays");
        }

        [Test]
        public void BossVariety_OnlyBossRepeats()
        {
            var boss = Vary(DefaultSpawner(), EvilBubbleDefaults.Hellbomb, 12, new[] { EvilBubbleDefaults.Hellbomb }, EvilBubbleDefaults.Hellbomb);
            Assert.That(boss.Id, Is.EqualTo(EvilBubbleDefaults.Hellbomb));
        }

        [Test]
        public void BossVariety_RegularTypesPassThrough()
        {
            var boss = Vary(DefaultSpawner(), EvilBubbleDefaults.Imp, 25, new string[0], null);
            Assert.That(boss.Id, Is.EqualTo(EvilBubbleDefaults.Imp));
        }

        [Test]
        public void BossVariety_ForcedAndQueuedBossesCountAsMetUntilANewRun()
        {
            var game = CreateGame();
            game.ForceSpawnEvil(EvilBubbleDefaults.WatcherEye);
            Assert.That(game.BossesMet, Is.EquivalentTo(new[] { EvilBubbleDefaults.WatcherEye }));

            game.Restart();
            Assert.That(game.BossesMet, Is.Empty);

            var bossGame = BossGame();
            Run(bossGame, 0.5f);
            Assume.That(bossGame.BossPhase, Is.Not.EqualTo(BossPhase.None));
            Assert.That(bossGame.BossesMet, Is.EquivalentTo(new[] { EvilBubbleDefaults.Hellbomb }));
        }

        // ---- Tap priority by escape cost -------------------------------------------------------------

        [TestCase(EvilBubbleDefaults.Imp)]    // steals points
        [TestCase(EvilBubbleDefaults.Wraith)] // harmless
        public void TapHitsTheNormalBubbleUnderANewerCheaperEvilOne(string evilId)
        {
            var game = CreateGame(normals: true);
            game.Tick(0.01f);
            var normal = Normals(game).Single();
            var evil = Spawn(game, evilId, normal.X, normal.Y);
            Assume.That(evil.Evil.Phased, Is.False);
            Assert.That(normal.EscapePenalty, Is.EqualTo(EscapePenalty.Life));

            Assert.That(game.TryTap(normal.X, normal.Y), Is.True);

            Assert.That(game.Targets, Has.No.Member(normal), "the life-costing bubble is hit");
            Assert.That(game.Targets, Does.Contain(evil));
        }

        [Test]
        public void TapHitsALifeCostingEvilBubbleUnderAPointThief()
        {
            var game = CreateGame();
            var bomb = Spawn(game, EvilBubbleDefaults.Hellbomb, 4f, 4f);
            var imp = Spawn(game, EvilBubbleDefaults.Imp, 4f, 4f);

            game.TryTap(4f, 4f);

            Assert.That(bomb.HitPoints, Is.EqualTo(2));
            Assert.That(game.Targets, Does.Contain(imp));
        }

        [Test]
        public void EqualCostsStillHitTheNewest()
        {
            var game = CreateGame();
            var older = Spawn(game, EvilBubbleDefaults.Imp, 4f, 4f);
            var newer = Spawn(game, EvilBubbleDefaults.Imp, 4f, 4f);

            game.TryTap(4f, 4f);

            Assert.That(game.Targets, Does.Contain(older));
            Assert.That(game.Targets, Has.No.Member(newer));
        }
    }
}
