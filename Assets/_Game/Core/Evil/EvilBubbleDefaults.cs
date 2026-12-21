using Game.Core.Weather;

namespace Game.Core.Evil
{
    /// <summary>
    /// The built-in evil bubble types, as data. Numbers are relative to a normal bubble (size 1, one tap) and to the
    /// speed unit (1.0x crosses the play area's height in 5 s).
    ///
    /// <para><b>How to add an evil bubble type</b></para>
    /// <list type="number">
    /// <item>Add a definition to <see cref="Create"/> (or to <c>GameConfig.Evil.Types</c> at runtime): id, name, hint,
    /// size, HP, speeds, points, unlock level, spawn weight, lifetime, zone, asset keys and a list of behaviors.
    /// Set <c>IsBoss</c> for a boss-bubble (fought alone after a "BOSS" warning); a boss must have <c>loseLife</c>.</item>
    /// <item>Compose its behavior from the registered ids (see <see cref="EvilBubbleRegistry.CreateDefault"/>):
    /// movement (rise, drift, hover, jitter, sine, wobble, avoidPointer, dash, stopAtTop), on-hit (crack, teleport,
    /// fireRing, summonAtHp), on-pop (split, areaExplosion, slowMotion), on-escape (stealPoints, stealScorePercent,
    /// loseLife), timed (phase, possess, teleportEvery) and on-player-miss (speedUpOnMiss). Each takes named parameters.</item>
    /// <item>Only if it needs a brand-new trick: write one class deriving from <see cref="EvilBehavior"/> that implements
    /// the hook interface(s) it needs, and register it by id in <see cref="EvilBubbleRegistry.CreateDefault"/>. An escape
    /// behavior that costs the player something also implements <see cref="IEscapePenaltySource"/>.</item>
    /// <item>No wiring for the escape look: the escape behaviors set the type's <see cref="EscapePenalty"/>. A type that
    /// costs a life sends a heart flying to the lives row, one that costs only points wears a coin badge, and one that
    /// costs nothing vanishes with a "poof".</item>
    /// <item>Optional art and sounds: the presentation looks them up by <c>VisualKey</c> / <c>AudioKey</c>; unknown keys
    /// fall back to a generic evil look and placeholder sounds.</item>
    /// <item>A boss names its weather by <c>WeatherKey</c> (see <see cref="Game.Core.Weather.WeatherKeys"/>): the sky turns
    /// to it during the boss sequence. A boss without one brings heavy storm clouds.</item>
    /// </list>
    /// Example: a hypothetical "Gremlin" made only from existing behaviors: a small, quick zig-zagging riser that takes
    /// two taps, phases in and out, and steals 20 points if it gets away.
    /// <code>
    /// new EvilBubbleDefinition
    /// {
    ///     Id = "gremlin", Name = "Gremlin", Hint = "Two taps, and only when it's solid!",
    ///     Size = 0.7f, HitPoints = 2, BaseSpeed = 1.4f, MaxSpeed = 1.4f, Points = 45,
    ///     UnlockLevel = 18, SpawnWeight = 5f, Lifetime = 7f, VisualKey = "evil.gremlin", AudioKey = "evil.gremlin",
    ///     Behaviors = new[]
    ///     {
    ///         new BehaviorSpec("rise"),
    ///         new BehaviorSpec("jitter").With("intervalMin", 0.5f).With("intervalMax", 0.9f).With("maxAngle", 40f),
    ///         new BehaviorSpec("crack"),
    ///         new BehaviorSpec("phase").With("visible", 1.2f).With("hidden", 0.6f),
    ///         new BehaviorSpec("stealPoints").With("amount", 20f),
    ///     },
    /// }
    /// </code>
    /// </summary>
    public static class EvilBubbleDefaults
    {
        public const string Imp = "imp";
        public const string Wraith = "wraith";
        public const string Hydra = "hydra";
        public const string MiniHydra = "miniHydra";
        public const string Hellbomb = "hellbomb";
        public const string WatcherEye = "watcherEye";
        public const string Lucifer = "lucifer";

        /// <summary>A fresh copy of the default types (callers may tweak it).</summary>
        public static EvilBubbleDefinition[] Create() => new[]
        {
            new EvilBubbleDefinition
            {
                Id = Imp, Name = "Imp", Hint = "Quick and twitchy. Let it escape and it steals 50 points!",
                Size = 0.6f, HitPoints = 1, BaseSpeed = 1.8f, MaxSpeed = 1.8f, Points = 30,
                UnlockLevel = 3, SpawnWeight = 15f, Lifetime = 8f, Zone = SpawnZone.Bottom,
                VisualKey = "evil.imp", AudioKey = "evil.imp",
                Behaviors = new[]
                {
                    new BehaviorSpec("rise"),
                    new BehaviorSpec("jitter").With("intervalMin", 0.3f).With("intervalMax", 0.6f).With("maxAngle", 60f),
                    new BehaviorSpec("stealPoints").With("amount", 50f),
                },
            },
            new EvilBubbleDefinition
            {
                Id = Wraith, Name = "Wraith", Hint = "Fades out now and then. Taps pass right through it!",
                Size = 1f, HitPoints = 1, BaseSpeed = 0.8f, MaxSpeed = 0.8f, Points = 50,
                UnlockLevel = 6, SpawnWeight = 10f, Lifetime = 9f, Zone = SpawnZone.Bottom,
                VisualKey = "evil.wraith", AudioKey = "evil.wraith",
                Behaviors = new[]
                {
                    new BehaviorSpec("rise"),
                    new BehaviorSpec("sine").With("amplitudeFraction", 0.15f).With("period", 2f),
                    new BehaviorSpec("phase").With("visible", 1.5f).With("hidden", 1f),
                },
            },
            new EvilBubbleDefinition
            {
                Id = Hydra, Name = "Hydra", Hint = "Takes two hits, then splits into angry little heads!",
                Size = 1.3f, HitPoints = 2, BaseSpeed = 0.7f, MaxSpeed = 0.7f, Points = 20,
                UnlockLevel = 9, SpawnWeight = 8f, Lifetime = 10f, Zone = SpawnZone.Bottom,
                VisualKey = "evil.hydra", AudioKey = "evil.hydra",
                Behaviors = new[]
                {
                    new BehaviorSpec("rise"),
                    new BehaviorSpec("wobble").With("amplitudeFraction", 0.03f).With("period", 1.6f),
                    new BehaviorSpec("crack"),
                    new BehaviorSpec("split").With("min", 2f).With("max", 3f).With("into", MiniHydra),
                },
            },
            new EvilBubbleDefinition
            {
                Id = MiniHydra, Name = "Mini-Hydra", Hint = "A Hydra head. Pop it before it scurries off!",
                Size = 0.5f, HitPoints = 1, BaseSpeed = 1.5f, MaxSpeed = 1.5f, Points = 15,
                UnlockLevel = 0, SpawnWeight = 0f, Lifetime = 4f, Zone = SpawnZone.Anywhere, // only from a Hydra
                VisualKey = "evil.miniHydra", AudioKey = "evil.hydra",
                Behaviors = new[]
                {
                    new BehaviorSpec("drift").With("bounceTop", 0f),
                },
            },
            new EvilBubbleDefinition
            {
                Id = Hellbomb, Name = "Hellbomb", Hint = "Three taps within 6 seconds, or it blows up on you!",
                Size = 1.1f, HitPoints = 3, BaseSpeed = 1.2f, MaxSpeed = 1.2f, Points = 40,
                UnlockLevel = 12, SpawnWeight = 6f, Lifetime = 6f, Zone = SpawnZone.Bottom, MaxOnScreen = 1, IsBoss = true,
                VisualKey = "evil.hellbomb", AudioKey = "evil.hellbomb", WeatherKey = WeatherKeys.Storm,
                Behaviors = new[]
                {
                    new BehaviorSpec("rise"),
                    new BehaviorSpec("stopAtTop"),
                    new BehaviorSpec("crack"),
                    new BehaviorSpec("areaExplosion").With("radiusFactor", 1.5f).With("awardPoints", 1f),
                    new BehaviorSpec("loseLife").With("count", 1f).With("shake", 1f),
                },
            },
            new EvilBubbleDefinition
            {
                Id = WatcherEye, Name = "Watcher Eye", Hint = "Four hits. It teleports when struck, every miss makes it faster, and it takes a life if it gets away!",
                Size = 0.9f, HitPoints = 4, BaseSpeed = 1.45f, MaxSpeed = 2.4f, Points = 100,
                UnlockLevel = 15, SpawnWeight = 4f, Lifetime = 14f, Zone = SpawnZone.Anywhere, MaxOnScreen = 1, IsBoss = true,
                VisualKey = "evil.watcherEye", AudioKey = "evil.watcherEye", WeatherKey = WeatherKeys.Thunderstorm,
                PopText = "LEGENDARY!",
                Behaviors = new[]
                {
                    new BehaviorSpec("drift").With("bounceTop", 1f),
                    new BehaviorSpec("teleport").With("minDistanceFraction", 0.3f).With("flash", 0.3f).With("invincible", 2f),
                    new BehaviorSpec("speedUpOnMiss").With("step", 0.2f),
                    new BehaviorSpec("loseLife").With("count", 1f).With("shake", 1f),
                },
            },
            new EvilBubbleDefinition
            {
                Id = Lucifer, Name = "Lucifer", Hint = "Eight hits. Fast, it teleports, burns bubbles, summons Imps and steals a life if it escapes!",
                Size = 1.6f, HitPoints = 8, BaseSpeed = 1.5f, MaxSpeed = 3.2f, Points = 666,
                UnlockLevel = 20, SpawnWeight = 2f, Lifetime = 18f, Zone = SpawnZone.Middle, MaxOnScreen = 1, IsBoss = true,
                ExclusiveWith = new[] { Hellbomb, WatcherEye }, ImmuneToAreaEffects = true,
                VisualKey = "evil.lucifer", AudioKey = "evil.lucifer", WeatherKey = WeatherKeys.Inferno, PopText = "GODLIKE!",
                Behaviors = new[]
                {
                    new BehaviorSpec("hover").With("driftFactor", 0.35f),
                    new BehaviorSpec("avoidPointer").With("distanceFraction", 0.25f).With("strength", 1.2f),
                    new BehaviorSpec("dash").With("interval", 2f).With("rageInterval", 1.2f).With("speed", 3.2f)
                        .With("duration", 0.4f).With("warning", 0.3f).With("rageBelowHp", 3f).With("rageBaseSpeed", 2.2f),
                    new BehaviorSpec("fireRing").With("radiusFactor", 2f).With("normalOnly", 1f).With("awardPoints", 0f),
                    new BehaviorSpec("summonAtHp").With("hp1", 4f).With("hp2", 2f).With("count", 2f).With("into", Imp),
                    new BehaviorSpec("teleportEvery").With("intervalMin", 3f).With("intervalMax", 5f)
                        .With("minDistanceFraction", 0.25f).With("flash", 0.35f).With("invincible", 0.3f),
                    new BehaviorSpec("possess").With("interval", 5f).With("into", Imp),
                    new BehaviorSpec("stealScorePercent").With("percent", 10f),
                    new BehaviorSpec("loseLife").With("count", 1f).With("shake", 1f),
                    new BehaviorSpec("slowMotion").With("duration", 3f).With("scale", 0.3f),
                },
            },
        };
    }
}
