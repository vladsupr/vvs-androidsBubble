using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Evil;
using Game.Core.Weather;
using NUnit.Framework;

namespace Game.Tests
{
    public class WeatherDirectorTests
    {
        /// <summary>Returns the given values in turn, then keeps returning the last one.</summary>
        sealed class SequenceRandom : IRandom
        {
            readonly float[] _values;
            int _next;
            public SequenceRandom(params float[] values) => _values = values;
            public float NextFloat() => _values[Math.Min(_next++, _values.Length - 1)];
        }

        // ---- Helpers --------------------------------------------------------------------------------

        /// <summary>A director whose random draws are <paramref name="random"/> (0 = the first calm weather, the shortest hold).</summary>
        static WeatherDirector Create(params float[] random) =>
            new WeatherDirector(new WeatherSettings(), new SequenceRandom(random.Length == 0 ? new[] { 0f } : random));

        /// <summary>A director attached to a fresh game, so it knows the game's bosses.</summary>
        static WeatherDirector CreateAttached(out VSTapGame game, Action<GameConfig> configure = null, params float[] random)
        {
            var config = new GameConfig();
            configure?.Invoke(config);
            game = new VSTapGame(config, new SystemRandom(1234), 9f, 12f);
            var director = Create(random);
            director.Attach(game);
            return director;
        }

        static GameEvent Event(GameEventKind kind, string tag = null, int value = 0) =>
            new GameEvent(kind, 0f, value: value, tag: tag);

        static void Run(WeatherDirector director, float seconds, float step = 0.05f)
        {
            for (float t = 0f; t < seconds - 1e-6f; t += step) director.Update(Math.Min(step, seconds - t));
        }

        /// <summary>Queues a boss, lets its weather gather, starts the warning and lets it break: the fight is on.</summary>
        static void StartFight(WeatherDirector director, string bossId)
        {
            director.Observe(Event(GameEventKind.BossQueued, bossId));
            Run(director, 3f);
            director.Observe(Event(GameEventKind.BossIncoming, bossId));
            Run(director, 2.1f);
            Assume.That(director.BossStrength, Is.EqualTo(1f));
        }

        // ---- Calm cycle -----------------------------------------------------------------------------

        [Test]
        public void Calm_StartsHoldingACalmWeather_WithNoBossWeather()
        {
            var director = Create(0f);
            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmBlend, Is.EqualTo(1f));
            Assert.That(director.BossWeather, Is.Null);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
            Assert.That(director.StormActive, Is.False);
            Assert.That(director.BossInProgress, Is.False);
        }

        [Test]
        public void Calm_HoldsForTheShortestHold_ThenChangesOverTwentySeconds()
        {
            var director = Create(0f); // every draw 0: the first calm (sunny) and a 40 s hold

            Run(director, 39.5f);
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Sunny), "still holding");
            Assert.That(director.CalmBlend, Is.EqualTo(1f));

            Run(director, 1f);
            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Fair), "changing");
            Assert.That(director.CalmBlend, Is.LessThan(0.1f));

            Run(director, 10f);
            Assert.That(director.CalmBlend, Is.EqualTo(0.5f).Within(0.05f), "halfway after 10 s");

            Run(director, 10.5f);
            Assert.That(director.CalmBlend, Is.EqualTo(1f));
            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Fair), "arrived");
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Fair));
        }

        [Test]
        public void Calm_HoldsAtMostTheLongestHold()
        {
            var director = Create(0f, 0.9999f); // sunny, then the longest hold (80 s)

            Run(director, 79.5f);
            Assert.That(director.CalmBlend, Is.EqualTo(1f), "still holding");

            Run(director, 1f);
            Assert.That(director.CalmBlend, Is.LessThan(1f), "changing");
        }

        [Test]
        public void Calm_NeverTheSameTwiceInARow_AndUsesEveryCalmWeather()
        {
            var director = new WeatherDirector(new WeatherSettings(), new SystemRandom(7));
            var seen = new HashSet<string>();
            int changes = 0;
            bool wasChanging = false;
            for (int second = 0; second < 3600; second++)
            {
                director.Update(1f);
                bool changing = director.CalmBlend < 1f;
                if (changing && !wasChanging)
                {
                    changes++;
                    Assert.That(director.CalmTo, Is.Not.EqualTo(director.CalmFrom));
                    seen.Add(director.CalmTo);
                }
                wasChanging = changing;
            }

            Assert.That(changes, Is.InRange(30, 60), "a change every 60-100 s over an hour");
            Assert.That(seen, Is.EquivalentTo(new[] { WeatherKeys.Sunny, WeatherKeys.Fair, WeatherKeys.Cloudy }));
        }

        [Test]
        public void SkipCalm_StartsTheChangeNow_OnlyWhileHolding()
        {
            var director = Create(0f);

            director.SkipCalm();
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Fair));
            Assert.That(director.CalmBlend, Is.EqualTo(0f));

            Run(director, 5f);
            director.SkipCalm(); // already changing: ignored
            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Fair));
            Assert.That(director.CalmBlend, Is.EqualTo(0.25f).Within(0.01f));
        }

        [Test]
        public void SkipCalm_IsIgnoredDuringABoss()
        {
            var director = CreateAttached(out _);
            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.Hellbomb));

            director.SkipCalm();

            Assert.That(director.CalmBlend, Is.EqualTo(1f));
            Assert.That(director.CalmTo, Is.EqualTo(director.CalmFrom));
        }

        [Test]
        public void Update_WithNoTime_ChangesNothing()
        {
            var director = Create(0f);
            director.SkipCalm();
            director.Update(0f);
            Assert.That(director.CalmBlend, Is.EqualTo(0f), "paused: frozen");
        }

        // ---- Boss sequence --------------------------------------------------------------------------

        [Test]
        public void BossQueued_GathersTheBossWeather_WithoutActiveStorm()
        {
            var director = CreateAttached(out _);

            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.Lucifer));
            Assert.That(director.BossInProgress, Is.True);
            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Inferno));
            Assert.That(director.StormActive, Is.False);

            Run(director, 2f);
            Assert.That(director.BossStrength, Is.EqualTo(0.3f).Within(0.01f), "halfway to 0.6 after 2 s");

            Run(director, 2.1f);
            Assert.That(director.BossStrength, Is.EqualTo(0.6f).Within(1e-4f), "gathered within 4 s");
            Assert.That(director.StormActive, Is.False, "no rain, lightning or eruptions yet");
        }

        [Test]
        public void BossQueued_FreezesTheCalmCycle()
        {
            var director = CreateAttached(out _, null, 0f);
            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.Hellbomb));

            Run(director, 200f, 0.5f);

            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmBlend, Is.EqualTo(1f));
            Assert.That(director.BossStrength, Is.EqualTo(0.6f).Within(1e-4f));
        }

        [Test]
        public void BossIncoming_BreaksToFullStrengthWithinTwoSeconds_AndStartsTheStorm()
        {
            var director = CreateAttached(out _);
            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.WatcherEye));
            Run(director, 5f);

            director.Observe(Event(GameEventKind.BossIncoming, EvilBubbleDefaults.WatcherEye));
            Assert.That(director.StormActive, Is.True);
            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Thunderstorm));

            Run(director, 1f);
            Assert.That(director.BossStrength, Is.EqualTo(0.8f).Within(0.01f));
            Run(director, 1.05f);
            Assert.That(director.BossStrength, Is.EqualTo(1f));
        }

        [Test]
        public void ForcedBoss_WithNoQueue_GathersAndBreaksDuringTheWarning()
        {
            var director = CreateAttached(out var game);

            game.ForceSpawnEvil(EvilBubbleDefaults.WatcherEye); // a boss's warning starts at once

            Assert.That(director.BossInProgress, Is.True);
            Assert.That(director.StormActive, Is.True);
            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Thunderstorm));
            Run(director, game.Config.Evil.BossWarningSeconds + 0.05f);
            Assert.That(director.BossStrength, Is.EqualTo(1f), "full strength before the warning ends");
        }

        [Test]
        public void BossPopped_ClearsToSunnyWithinEightSeconds()
        {
            var director = CreateAttached(out _, null, 0.5f); // starts partly cloudy
            Assume.That(director.CalmTo, Is.EqualTo(WeatherKeys.Fair));
            StartFight(director, EvilBubbleDefaults.Hellbomb);

            director.Observe(Event(GameEventKind.BossEnded, EvilBubbleDefaults.Hellbomb, value: 1));

            Assert.That(director.StormActive, Is.False);
            Assert.That(director.BossInProgress, Is.False);
            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny), "the sun comes out underneath");
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmBlend, Is.EqualTo(1f));
            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Storm), "still clearing");

            Run(director, 4f);
            Assert.That(director.BossStrength, Is.EqualTo(0.5f).Within(0.01f));
            Run(director, 4.1f);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
            Assert.That(director.BossWeather, Is.Null, "cleared");
        }

        [Test]
        public void BossEscaped_ClearsToCloudy()
        {
            var director = CreateAttached(out _, null, 0f); // starts sunny
            StartFight(director, EvilBubbleDefaults.WatcherEye);

            director.Observe(Event(GameEventKind.BossEnded, EvilBubbleDefaults.WatcherEye, value: 0));

            Assert.That(director.StormActive, Is.False, "the rain and lightning stop");
            Assert.That(director.CalmTo, Is.EqualTo(WeatherKeys.Cloudy));
            Run(director, 8.1f);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
        }

        [Test]
        public void CalmCycle_ResumesAfterTheBoss()
        {
            var director = CreateAttached(out _, null, 0f);
            StartFight(director, EvilBubbleDefaults.Hellbomb);
            director.Observe(Event(GameEventKind.BossEnded, EvilBubbleDefaults.Hellbomb, value: 1));

            Run(director, 41f); // a fresh 40 s hold of sunny weather, then the next change

            Assert.That(director.CalmFrom, Is.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmTo, Is.Not.EqualTo(WeatherKeys.Sunny));
            Assert.That(director.CalmBlend, Is.LessThan(1f));
        }

        [Test]
        public void GameOver_ClearsWithinEightSeconds()
        {
            var director = CreateAttached(out _);
            StartFight(director, EvilBubbleDefaults.WatcherEye);

            director.Observe(Event(GameEventKind.GameOver));

            Assert.That(director.StormActive, Is.False);
            Assert.That(director.BossInProgress, Is.False);
            Run(director, 7f);
            Assert.That(director.BossStrength, Is.GreaterThan(0f), "clears slowly behind the game-over screen");
            Run(director, 1.1f);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
            Assert.That(director.BossWeather, Is.Null);
        }

        [Test]
        public void RunStarted_ClearsWithinOneSecond()
        {
            var director = CreateAttached(out var game);
            StartFight(director, EvilBubbleDefaults.Lucifer);
            director.Observe(Event(GameEventKind.GameOver));
            Run(director, 2f); // the player taps "play again" 2 s after the game over
            Assume.That(director.BossStrength, Is.GreaterThan(0.5f));

            game.Restart();

            Assert.That(director.StormActive, Is.False);
            Run(director, 1.05f);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
            Assert.That(director.BossWeather, Is.Null);
        }

        // ---- Weather keys ---------------------------------------------------------------------------

        [Test]
        public void DefaultBosses_NameTheirWeather()
        {
            var types = EvilBubbleDefaults.Create().ToDictionary(d => d.Id);
            Assert.That(types[EvilBubbleDefaults.Hellbomb].WeatherKey, Is.EqualTo(WeatherKeys.Storm));
            Assert.That(types[EvilBubbleDefaults.WatcherEye].WeatherKey, Is.EqualTo(WeatherKeys.Thunderstorm));
            Assert.That(types[EvilBubbleDefaults.Lucifer].WeatherKey, Is.EqualTo(WeatherKeys.Inferno));
            Assert.That(types.Values.Where(d => !d.IsBoss).All(d => d.WeatherKey == null), Is.True, "only bosses change the weather");
        }

        [Test]
        public void BossWithoutWeatherKey_BringsTheDefaultStorm()
        {
            var director = CreateAttached(out _, config =>
                config.Evil.Types.Single(d => d.Id == EvilBubbleDefaults.WatcherEye).WeatherKey = null);

            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.WatcherEye));

            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Storm));
        }

        [Test]
        public void UnknownBossId_BringsTheDefaultStorm()
        {
            var director = Create();
            director.Observe(Event(GameEventKind.BossIncoming, "notABoss"));
            Assert.That(director.BossWeather, Is.EqualTo(WeatherKeys.Storm));
        }

        [Test]
        public void BossWithACustomKey_PassesItOn()
        {
            var director = CreateAttached(out _, config =>
                config.Evil.Types.Single(d => d.Id == EvilBubbleDefaults.Hellbomb).WeatherKey = "weather.custom");

            director.Observe(Event(GameEventKind.BossQueued, EvilBubbleDefaults.Hellbomb));

            Assert.That(director.BossWeather, Is.EqualTo("weather.custom"), "the presentation falls back for keys it doesn't know");
        }

        [Test]
        public void EvilTypesThatAreNotBosses_DoNotChangeTheWeather()
        {
            var director = CreateAttached(out var game);

            game.ForceSpawnEvil(EvilBubbleDefaults.Imp);
            game.ForceSpawnEvil(EvilBubbleDefaults.Hydra);
            Run(director, 1f);

            Assert.That(director.BossInProgress, Is.False);
            Assert.That(director.BossWeather, Is.Null);
            Assert.That(director.BossStrength, Is.EqualTo(0f));
        }

        [Test]
        public void Detach_StopsListening()
        {
            var director = CreateAttached(out var game);
            director.Detach(game);

            game.ForceSpawnEvil(EvilBubbleDefaults.Lucifer);

            Assert.That(director.BossInProgress, Is.False);
        }

        [Test]
        public void Director_NeverChangesTheGameplaySequence()
        {
            float[] Spawns(bool withWeather)
            {
                var game = new VSTapGame(new GameConfig(), new SystemRandom(99), 9f, 12f);
                var director = new WeatherDirector(new WeatherSettings(), new SystemRandom(5));
                if (withWeather) director.Attach(game);
                var xs = new List<float>();
                game.TargetSpawned += t => xs.Add(t.X);
                for (int i = 0; i < 600; i++)
                {
                    game.Tick(0.05f);
                    director.Update(0.05f);
                }
                return xs.ToArray();
            }

            Assert.That(Spawns(true), Is.EqualTo(Spawns(false)));
        }

        // ---- Settings -------------------------------------------------------------------------------

        [Test]
        public void Settings_Defaults()
        {
            var settings = new WeatherSettings();
            Assert.That(settings.CalmWeathers, Is.EqualTo(new[] { WeatherKeys.Sunny, WeatherKeys.Fair, WeatherKeys.Cloudy }));
            Assert.That(settings.CalmHoldMin, Is.EqualTo(40f));
            Assert.That(settings.CalmHoldMax, Is.EqualTo(80f));
            Assert.That(settings.CalmChangeSeconds, Is.EqualTo(20f));
            Assert.That(settings.GatherStrength, Is.EqualTo(0.6f));
            Assert.That(settings.GatherSeconds, Is.EqualTo(4f));
            Assert.That(settings.BreakSeconds, Is.EqualTo(2f));
            Assert.That(settings.ClearSeconds, Is.EqualTo(8f));
            Assert.That(settings.FastClearSeconds, Is.EqualTo(1f));
            Assert.That(settings.DefaultBossWeather, Is.EqualTo(WeatherKeys.Storm));
            Assert.That(new GameConfig().Weather, Is.Not.Null);
        }

        [Test]
        public void Settings_BadValuesFailAtStartup()
        {
            Assert.Throws<ArgumentException>(() => Build(new WeatherSettings { CalmWeathers = new[] { WeatherKeys.Sunny } }));
            Assert.Throws<ArgumentException>(() => Build(new WeatherSettings { CalmWeathers = new[] { WeatherKeys.Sunny, WeatherKeys.Sunny } }));
            Assert.Throws<ArgumentException>(() => Build(new WeatherSettings { DefaultBossWeather = "" }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(new WeatherSettings { CalmHoldMax = 10f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(new WeatherSettings { CalmChangeSeconds = 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(new WeatherSettings { GatherStrength = 1.5f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build(new WeatherSettings { ClearSeconds = -1f }));

            static void Build(WeatherSettings settings) => new WeatherDirector(settings, new SequenceRandom(0f));
        }
    }
}
