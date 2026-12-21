using System;
using System.Collections.Generic;

namespace Game.Core.Evil
{
    /// <summary>Where a new evil bubble may appear, as a band of the play area's height.</summary>
    public enum SpawnZone
    {
        /// <summary>Lower 25% of the play area (risers).</summary>
        Bottom,

        /// <summary>Middle band (30–70% of the height): hoverers such as Lucifer.</summary>
        Middle,

        /// <summary>Anywhere, like a normal bubble.</summary>
        Anywhere,
    }

    /// <summary>
    /// One behavior of an evil type: a registered behavior id plus its parameters, so the same behavior can be reused
    /// with different numbers. Plain data, easy to fill from JSON later.
    /// </summary>
    public sealed class BehaviorSpec
    {
        readonly Dictionary<string, float> _numbers = new Dictionary<string, float>();
        readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        public BehaviorSpec(string id)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Behavior id is required", nameof(id));
            Id = id;
        }

        public string Id { get; }
        public IReadOnlyDictionary<string, float> Numbers => _numbers;
        public IReadOnlyDictionary<string, string> Texts => _texts;

        public BehaviorSpec With(string name, float value)
        {
            _numbers[name] = value;
            return this;
        }

        public BehaviorSpec With(string name, string value)
        {
            _texts[name] = value;
            return this;
        }

        /// <summary>A required number; throws a clear error when the definition forgot it.</summary>
        public float Number(string name)
        {
            if (_numbers.TryGetValue(name, out float value)) return value;
            throw new ArgumentException($"Behavior '{Id}' is missing the number parameter '{name}'");
        }

        public float Number(string name, float fallback) => _numbers.TryGetValue(name, out float value) ? value : fallback;

        /// <summary>A required text parameter (such as the id of a type to summon).</summary>
        public string Text(string name)
        {
            if (_texts.TryGetValue(name, out string value) && !string.IsNullOrEmpty(value)) return value;
            throw new ArgumentException($"Behavior '{Id}' is missing the text parameter '{name}'");
        }

        public string Text(string name, string fallback) => _texts.TryGetValue(name, out string value) ? value : fallback;
    }

    /// <summary>
    /// Everything that makes one evil bubble type. Sizes and speeds are relative to a normal bubble (size 1) and to
    /// <see cref="EvilSettings.SpeedUnitFraction"/> (speed 1). See <see cref="EvilBubbleDefaults"/> for how to add one.
    /// </summary>
    public sealed class EvilBubbleDefinition
    {
        public string Id;
        public string Name;

        /// <summary>One-line tip shown the first time the type appears.</summary>
        public string Hint;

        public float Size = 1f;
        public int HitPoints = 1;
        public float BaseSpeed = 1f;
        public float MaxSpeed = 1f;
        public int Points;

        /// <summary>Level from which it spawns naturally; 0 = never (only created by abilities or debug).</summary>
        public int UnlockLevel;

        /// <summary>Relative chance among the eligible evil types; 0 = never spawns naturally.</summary>
        public float SpawnWeight;

        /// <summary>Seconds before it escapes on its own (its countdown, for the Hellbomb).</summary>
        public float Lifetime = 8f;

        public SpawnZone Zone = SpawnZone.Bottom;

        /// <summary>At most this many on screen at once (0 = no limit). Abilities ignore the limit.</summary>
        public int MaxOnScreen;

        /// <summary>Types that must not be on screen (or announced) at the same time as this one, in either direction.</summary>
        public string[] ExclusiveWith = Array.Empty<string>();

        /// <summary>Seconds of warning before it appears (0 = appears at once).</summary>
        public float AnnounceSeconds;

        /// <summary>
        /// A boss-bubble: when a regular spawn picks it, spawning stops until the screen is empty, a boss warning plays
        /// (<see cref="EvilSettings.BossWarningSeconds"/>) and it is fought alone. Ignores <see cref="AnnounceSeconds"/>.
        /// A boss must have a <c>loseLife</c> escape behavior: letting a boss get away always costs a life.
        /// </summary>
        public bool IsBoss;

        /// <summary>Not popped or destroyed by other bubbles' area effects (explosions, rings).</summary>
        public bool ImmuneToAreaEffects;

        /// <summary>Asset keys: the presentation looks up art and sounds by these, so they can be swapped later.</summary>
        public string VisualKey;
        public string AudioKey;

        /// <summary>
        /// A boss's weather, by key (see <see cref="Game.Core.Weather.WeatherKeys"/>): the sky turns to it during the
        /// boss sequence. Null or an unknown key brings heavy storm clouds
        /// (<see cref="Game.Core.Weather.WeatherSettings.DefaultBossWeather"/>). Types that are not bosses never change the weather.
        /// </summary>
        public string WeatherKey;

        /// <summary>Extra text shown when popped (such as "LEGENDARY!"), or null.</summary>
        public string PopText;

        public BehaviorSpec[] Behaviors = Array.Empty<BehaviorSpec>();

        public override string ToString() => Id;
    }

    /// <summary>All tunable numbers of the evil bubble subsystem.</summary>
    public sealed class EvilSettings
    {
        /// <summary>Off: no evil bubble ever spawns and the random sequence is exactly the plain game's.</summary>
        public bool Enabled = true;

        /// <summary>Chance that a regular spawn is evil once a type is available (intended 0.25–0.30).</summary>
        public float Share = 0.27f;

        /// <summary>Speed 1.0x as a fraction of the play area's height per second (0.2 = crosses it in 5 s).</summary>
        public float SpeedUnitFraction = 0.2f;

        /// <summary>At most one new type is introduced every this many levels.</summary>
        public int LevelsBetweenNewTypes = 3;

        /// <summary>Upper edge of <see cref="SpawnZone.Bottom"/>, as a fraction of the height.</summary>
        public float BottomZoneTop = 0.25f;

        /// <summary>The <see cref="SpawnZone.Middle"/> band, as fractions of the height.</summary>
        public float MiddleZoneBottom = 0.3f;
        public float MiddleZoneTop = 0.7f;

        /// <summary>Seconds the "BOSS" warning shows, once the screen is empty, before the boss appears.</summary>
        public float BossWarningSeconds = 2f;

        /// <summary>Seconds of play after a boss fight ends during which no boss can be picked.</summary>
        public float BossCooldownSeconds = 30f;

        public EvilBubbleDefinition[] Types = EvilBubbleDefaults.Create();
    }
}
