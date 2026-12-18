using System;
using System.Collections.Generic;
using Game.Core.Evil;

namespace Game.Core.Drops
{
    /// <summary>
    /// All drop kinds plus the rule and effect factories, by id. Adding a drop = one definition (and, only if it needs a
    /// new kind of timing or effect, one class registered here). Validates everything up front so a bad config fails at
    /// start-up.
    /// </summary>
    public sealed class DropRegistry
    {
        readonly List<DropDefinition> _definitions = new List<DropDefinition>();
        readonly Dictionary<string, Func<BehaviorSpec, IDropRule>> _rules = new Dictionary<string, Func<BehaviorSpec, IDropRule>>();
        readonly Dictionary<string, Func<BehaviorSpec, IDropEffect>> _effects = new Dictionary<string, Func<BehaviorSpec, IDropEffect>>();

        public IReadOnlyList<DropDefinition> Definitions => _definitions;

        /// <summary>Built-in rules and effects plus the configured kinds, validated.</summary>
        public static DropRegistry CreateDefault(DropSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!(settings.HitRadiusFactor >= 1f)) throw new ArgumentOutOfRangeException(nameof(settings.HitRadiusFactor), "must be >= 1");
            if (!(settings.MinHitRadiusFraction >= 0f)) throw new ArgumentOutOfRangeException(nameof(settings.MinHitRadiusFraction), "must be >= 0");

            var registry = new DropRegistry();
            registry.RegisterRule("livesPaced", spec => new LivesPacedRule(spec));
            registry.RegisterEffect("gainLife", spec => new GainLifeEffect(spec));

            foreach (var definition in settings.Types ?? Array.Empty<DropDefinition>())
                registry.RegisterDefinition(definition);

            registry.Validate();
            return registry;
        }

        public void RegisterRule(string id, Func<BehaviorSpec, IDropRule> factory)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Rule id is required", nameof(id));
            _rules[id] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void RegisterEffect(string id, Func<BehaviorSpec, IDropEffect> factory)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Effect id is required", nameof(id));
            _effects[id] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void RegisterDefinition(DropDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrEmpty(definition.Id)) throw new ArgumentException("Drop kind id is required");
            if (TryGet(definition.Id, out _)) throw new ArgumentException($"Drop kind '{definition.Id}' is registered twice");
            _definitions.Add(definition);
        }

        public bool TryGet(string id, out DropDefinition definition)
        {
            foreach (var d in _definitions)
            {
                if (d.Id != id) continue;
                definition = d;
                return true;
            }
            definition = null;
            return false;
        }

        public DropDefinition Get(string id) =>
            TryGet(id, out var definition) ? definition : throw new ArgumentException($"Unknown drop kind '{id}'");

        public int IndexOf(DropDefinition definition) => _definitions.IndexOf(definition);

        public IDropRule CreateRule(DropDefinition d) => Create(d, d.Rule, _rules, "rule");

        public IDropEffect CreateEffect(DropDefinition d) => Create(d, d.Effect, _effects, "effect");

        /// <summary>Checks every kind: sane numbers, known rule and effect with complete parameters.</summary>
        public void Validate()
        {
            foreach (var d in _definitions)
            {
                string where = $"Drop kind '{d.Id}'";
                if (!(d.Size > 0f)) throw new ArgumentOutOfRangeException(nameof(d.Size), $"{where}: size must be > 0");
                if (!(d.FallSpeed > 0f)) throw new ArgumentOutOfRangeException(nameof(d.FallSpeed), $"{where}: fall speed must be > 0");
                if (!(d.WarningSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(d.WarningSeconds), $"{where}: warning must be >= 0");
                CreateRule(d);
                CreateEffect(d);
            }
        }

        static T Create<T>(DropDefinition d, BehaviorSpec spec, Dictionary<string, Func<BehaviorSpec, T>> factories, string part)
        {
            string where = $"Drop kind '{d.Id}'";
            if (spec == null) throw new ArgumentException($"{where}: a {part} is required");
            if (!factories.TryGetValue(spec.Id, out var factory)) throw new ArgumentException($"{where}: unknown {part} '{spec.Id}'");
            try { return factory(spec); }
            catch (ArgumentException e) { throw new ArgumentException($"{where}: {e.Message}", e); }
        }
    }
}
