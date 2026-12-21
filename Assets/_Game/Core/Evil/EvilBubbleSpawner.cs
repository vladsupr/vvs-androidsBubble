using System;
using System.Collections.Generic;

namespace Game.Core.Evil
{
    /// <summary>
    /// Decides whether a regular spawn is evil and which type: unlock levels (at most one new type every few levels),
    /// the global evil share, weighted choice, per-type on-screen limits and exclusivity. Draws no random number at all
    /// while evil bubbles are disabled or none is unlocked, so the plain game's random sequence is untouched.
    /// </summary>
    public sealed class EvilBubbleSpawner
    {
        readonly EvilSettings _settings;
        readonly Dictionary<EvilBubbleDefinition, int> _effectiveUnlock = new Dictionary<EvilBubbleDefinition, int>();
        readonly List<EvilBubbleDefinition> _natural = new List<EvilBubbleDefinition>();
        readonly List<EvilBubbleDefinition> _eligible = new List<EvilBubbleDefinition>();
        readonly int _firstUnlock = int.MaxValue;

        public EvilBubbleSpawner(EvilSettings settings, EvilBubbleRegistry registry)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (settings.Share < 0f || settings.Share > 1f) throw new ArgumentOutOfRangeException(nameof(settings.Share));

            foreach (var d in registry.Definitions)
                if (d.UnlockLevel > 0 && d.SpawnWeight > 0f) _natural.Add(d);

            // At most one new type every LevelsBetweenNewTypes levels, in unlock order.
            var byUnlock = new List<EvilBubbleDefinition>(_natural);
            byUnlock.Sort((a, b) => a.UnlockLevel != b.UnlockLevel ? a.UnlockLevel.CompareTo(b.UnlockLevel) : string.CompareOrdinal(a.Id, b.Id));
            int previous = int.MinValue / 2;
            foreach (var d in byUnlock)
            {
                int level = Math.Max(d.UnlockLevel, previous + Math.Max(0, settings.LevelsBetweenNewTypes));
                _effectiveUnlock[d] = level;
                previous = level;
                _firstUnlock = Math.Min(_firstUnlock, level);
            }
        }

        /// <summary>Level from which a type spawns naturally, after the new-type pacing (int.MaxValue = never).</summary>
        public int EffectiveUnlockLevel(EvilBubbleDefinition definition) =>
            _effectiveUnlock.TryGetValue(definition, out int level) ? level : int.MaxValue;

        public bool AnyUnlocked(int level) => _settings.Enabled && level >= _firstUnlock;

        /// <summary>
        /// The evil type for this regular spawn, or null for a normal bubble. <paramref name="announced"/> lists types
        /// waiting to appear; they count as on screen for limits and exclusivity. With <paramref name="bossesAllowed"/>
        /// false (a boss sequence or its cooldown is running), boss types are left out; the random draws stay the same.
        /// </summary>
        public EvilBubbleDefinition Choose(int level, IReadOnlyList<Target> onScreen, IReadOnlyList<EvilBubbleDefinition> announced,
            IRandom random, bool bossesAllowed = true)
        {
            if (!AnyUnlocked(level)) return null; // no random draw: plain game unchanged
            if (random.NextFloat() >= _settings.Share) return null;

            _eligible.Clear();
            float total = 0f;
            foreach (var d in _natural)
            {
                if (EffectiveUnlockLevel(d) > level || (d.IsBoss && !bossesAllowed) || !CanAppear(d, onScreen, announced)) continue;
                _eligible.Add(d);
                total += d.SpawnWeight;
            }

            if (_eligible.Count == 0) return null;

            float pick = random.NextFloat() * total;
            foreach (var d in _eligible)
            {
                pick -= d.SpawnWeight;
                if (pick < 0f) return d;
            }
            return _eligible[_eligible.Count - 1];
        }

        /// <summary>
        /// Boss variety, applied when <see cref="Choose"/> picked a boss: an unlocked boss that hasn't appeared in this run
        /// (<paramref name="met"/>) comes first, the most recently unlocked first; otherwise the same boss never comes twice
        /// in a row (<paramref name="lastBossId"/>) when another one can appear, re-picked by weight. Only bosses that can
        /// appear right now are considered. Draws a random number only to re-pick a repeat.
        /// </summary>
        public EvilBubbleDefinition VaryBoss(EvilBubbleDefinition picked, int level, ICollection<string> met, string lastBossId,
            IReadOnlyList<Target> onScreen, IReadOnlyList<EvilBubbleDefinition> announced, IRandom random)
        {
            if (picked == null || !picked.IsBoss) return picked;

            EvilBubbleDefinition newest = null;
            _eligible.Clear();
            float total = 0f;
            foreach (var d in _natural)
            {
                if (!d.IsBoss || EffectiveUnlockLevel(d) > level || !CanAppear(d, onScreen, announced)) continue;
                if (!met.Contains(d.Id))
                {
                    if (newest == null || EffectiveUnlockLevel(d) > EffectiveUnlockLevel(newest)) newest = d;
                }
                else if (d.Id != lastBossId)
                {
                    _eligible.Add(d);
                    total += d.SpawnWeight;
                }
            }

            if (newest != null) return newest;
            if (picked.Id != lastBossId || _eligible.Count == 0) return picked;

            float pick = random.NextFloat() * total;
            foreach (var d in _eligible)
            {
                pick -= d.SpawnWeight;
                if (pick < 0f) return d;
            }
            return _eligible[_eligible.Count - 1];
        }

        /// <summary>On-screen limit and exclusivity (both directions) against what is on screen or announced.</summary>
        public static bool CanAppear(EvilBubbleDefinition d, IReadOnlyList<Target> onScreen, IReadOnlyList<EvilBubbleDefinition> announced)
        {
            int same = 0;
            for (int i = 0; i < onScreen.Count; i++)
            {
                var t = onScreen[i];
                if (t.IsRemoved || !t.IsEvil) continue;
                var other = t.Evil.Definition;
                if (other == d) same++;
                if (Excludes(d, other)) return false;
            }

            for (int i = 0; i < announced.Count; i++)
            {
                if (announced[i] == d) same++;
                if (Excludes(d, announced[i])) return false;
            }

            return d.MaxOnScreen <= 0 || same < d.MaxOnScreen;
        }

        static bool Excludes(EvilBubbleDefinition a, EvilBubbleDefinition b) =>
            a != b && (Array.IndexOf(a.ExclusiveWith, b.Id) >= 0 || Array.IndexOf(b.ExclusiveWith, a.Id) >= 0);
    }
}
