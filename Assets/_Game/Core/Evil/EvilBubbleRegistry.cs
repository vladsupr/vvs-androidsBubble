using System;
using System.Collections.Generic;

namespace Game.Core.Evil
{
    /// <summary>
    /// All evil types and behavior factories, by id. Adding an evil bubble = one definition (and, only if it needs a new
    /// trick, one behavior class registered here). Validates everything up front so a bad config fails at start-up.
    /// </summary>
    public sealed class EvilBubbleRegistry
    {
        readonly Dictionary<string, EvilBubbleDefinition> _definitions = new Dictionary<string, EvilBubbleDefinition>();
        readonly List<EvilBubbleDefinition> _ordered = new List<EvilBubbleDefinition>();
        readonly Dictionary<string, Func<BehaviorSpec, EvilBehavior>> _behaviors = new Dictionary<string, Func<BehaviorSpec, EvilBehavior>>();

        /// <summary>Escape behavior every boss must have: letting a boss get away always costs a life.</summary>
        public const string LoseLifeBehavior = "loseLife";

        public IReadOnlyList<EvilBubbleDefinition> Definitions => _ordered;

        /// <summary>Built-in behaviors plus the configured types, validated.</summary>
        public static EvilBubbleRegistry CreateDefault(EvilSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!(settings.BossWarningSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(settings.BossWarningSeconds));
            if (!(settings.BossCooldownSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(settings.BossCooldownSeconds));
            var registry = new EvilBubbleRegistry();

            // Movement
            registry.RegisterBehavior("rise", spec => new RiseMovement(spec));
            registry.RegisterBehavior("drift", spec => new DriftMovement(spec));
            registry.RegisterBehavior("hover", spec => new HoverMovement(spec));
            registry.RegisterBehavior("jitter", spec => new JitterMovement(spec));
            registry.RegisterBehavior("sine", spec => new SineMovement(spec));
            registry.RegisterBehavior("wobble", spec => new SineMovement(spec));
            registry.RegisterBehavior("avoidPointer", spec => new AvoidPointerMovement(spec));
            registry.RegisterBehavior("dash", spec => new DashMovement(spec));
            registry.RegisterBehavior("stopAtTop", spec => new StopAtTopMovement(spec));
            // Hit
            registry.RegisterBehavior("crack", spec => new CrackOnHit(spec));
            registry.RegisterBehavior("teleport", spec => new TeleportOnHit(spec));
            registry.RegisterBehavior("fireRing", spec => new FireRingOnHit(spec));
            registry.RegisterBehavior("summonAtHp", spec => new SummonAtHpOnHit(spec));
            // Pop
            registry.RegisterBehavior("split", spec => new SplitOnPop(spec));
            registry.RegisterBehavior("areaExplosion", spec => new AreaExplosionOnPop(spec));
            registry.RegisterBehavior("slowMotion", spec => new SlowMotionOnPop(spec));
            // Escape
            registry.RegisterBehavior("stealPoints", spec => new StealPointsOnEscape(spec));
            registry.RegisterBehavior("stealScorePercent", spec => new StealScorePercentOnEscape(spec));
            registry.RegisterBehavior(LoseLifeBehavior, spec => new LoseLifeOnEscape(spec));
            // Timed
            registry.RegisterBehavior("phase", spec => new PhaseTimed(spec));
            registry.RegisterBehavior("possess", spec => new PossessTimed(spec));
            registry.RegisterBehavior("teleportEvery", spec => new TeleportTimed(spec));
            // Player miss
            registry.RegisterBehavior("speedUpOnMiss", spec => new SpeedUpOnMiss(spec));

            foreach (var definition in settings.Types ?? Array.Empty<EvilBubbleDefinition>())
                registry.RegisterDefinition(definition);

            registry.Validate();
            return registry;
        }

        public void RegisterBehavior(string id, Func<BehaviorSpec, EvilBehavior> factory)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Behavior id is required", nameof(id));
            _behaviors[id] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void RegisterDefinition(EvilBubbleDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrEmpty(definition.Id)) throw new ArgumentException("Evil type id is required");
            if (_definitions.ContainsKey(definition.Id)) throw new ArgumentException($"Evil type '{definition.Id}' is registered twice");
            _definitions.Add(definition.Id, definition);
            _ordered.Add(definition);
        }

        public bool TryGet(string id, out EvilBubbleDefinition definition) =>
            _definitions.TryGetValue(id ?? string.Empty, out definition);

        public EvilBubbleDefinition Get(string id) =>
            TryGet(id, out var definition) ? definition : throw new ArgumentException($"Unknown evil type '{id}'");

        /// <summary>Fresh behavior instances for one bubble of this type.</summary>
        public EvilBehavior[] CreateBehaviors(EvilBubbleDefinition definition)
        {
            var behaviors = new EvilBehavior[definition.Behaviors.Length];
            for (int i = 0; i < behaviors.Length; i++)
            {
                var spec = definition.Behaviors[i];
                if (!_behaviors.TryGetValue(spec.Id, out var factory))
                    throw new ArgumentException($"Evil type '{definition.Id}': unknown behavior '{spec.Id}'");
                behaviors[i] = factory(spec);
            }
            return behaviors;
        }

        /// <summary>Checks every type: sane numbers, known behaviors with complete parameters, and known linked types.</summary>
        public void Validate()
        {
            foreach (var d in _ordered)
            {
                string where = $"Evil type '{d.Id}'";
                if (!(d.Size > 0f)) throw new ArgumentOutOfRangeException(nameof(d.Size), $"{where}: size must be > 0");
                if (d.HitPoints < 1) throw new ArgumentOutOfRangeException(nameof(d.HitPoints), $"{where}: HP must be >= 1");
                if (!(d.BaseSpeed >= 0f) || d.MaxSpeed < d.BaseSpeed)
                    throw new ArgumentOutOfRangeException(nameof(d.BaseSpeed), $"{where}: need 0 <= base speed <= max speed");
                if (!(d.Lifetime > 0f)) throw new ArgumentOutOfRangeException(nameof(d.Lifetime), $"{where}: lifetime must be > 0");
                if (d.SpawnWeight < 0f) throw new ArgumentOutOfRangeException(nameof(d.SpawnWeight), $"{where}: spawn weight must be >= 0");
                if (d.Behaviors == null) throw new ArgumentException($"{where}: behaviors are required");

                if (d.IsBoss && Array.FindIndex(d.Behaviors, b => b != null && b.Id == LoseLifeBehavior) < 0)
                    throw new ArgumentException($"{where}: a boss must have the '{LoseLifeBehavior}' escape behavior");

                foreach (string other in d.ExclusiveWith ?? Array.Empty<string>())
                    if (!_definitions.ContainsKey(other)) throw new ArgumentException($"{where}: exclusive with unknown type '{other}'");

                foreach (var spec in d.Behaviors)
                {
                    if (spec == null) throw new ArgumentException($"{where}: null behavior");
                    if (!_behaviors.TryGetValue(spec.Id, out var factory))
                        throw new ArgumentException($"{where}: unknown behavior '{spec.Id}'");

                    try { factory(spec); } // constructors read (and check) their parameters
                    catch (ArgumentException e) { throw new ArgumentException($"{where}: {e.Message}", e); }

                    foreach (var text in spec.Texts)
                        if (text.Key == "into" && !_definitions.ContainsKey(text.Value))
                            throw new ArgumentException($"{where}: behavior '{spec.Id}' refers to unknown type '{text.Value}'");
                }
            }
        }
    }
}
