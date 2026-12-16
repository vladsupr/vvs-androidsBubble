using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One praise phrase on the accolade ladder. Rank 0 is the lowest ("Good!").</summary>
    public sealed class AccoladeTier
    {
        public AccoladeTier(int rank, string phrase)
        {
            Rank = rank;
            Phrase = phrase ?? throw new ArgumentNullException(nameof(phrase));
        }

        public int Rank { get; }
        public string Phrase { get; }

        public override string ToString() => $"{Rank}: {Phrase}";
    }

    /// <summary>
    /// A trigger for accolades. Rules watch every <see cref="GameEvent"/> of a run and may award one tier rank per
    /// event. Keep all state inside the rule; <see cref="AccoladeSystem"/> decides what is actually announced.
    /// To add a new kind of trigger, implement this and register it in <see cref="AccoladeSystem.CreateDefault"/>.
    /// </summary>
    public interface IAccoladeRule
    {
        /// <summary>Forget all progress (called when the system is reset).</summary>
        void Reset();

        /// <returns>True and the awarded tier rank when this event earns an accolade.</returns>
        bool Observe(in GameEvent e, out int rank);
    }

    /// <summary>
    /// Awards tier <c>i</c> when the number of targets popped in a row reaches <c>thresholds[i]</c>.
    /// A miss, a new run or game over breaks the streak, so the ladder can be climbed again.
    /// </summary>
    public sealed class StreakAccoladeRule : IAccoladeRule
    {
        readonly int[] _thresholds;

        public StreakAccoladeRule(IReadOnlyList<int> thresholds)
        {
            if (thresholds == null || thresholds.Count == 0)
                throw new ArgumentOutOfRangeException(nameof(thresholds), "At least one threshold is required");

            _thresholds = new int[thresholds.Count];
            for (int i = 0; i < thresholds.Count; i++)
            {
                if (thresholds[i] <= 0)
                    throw new ArgumentOutOfRangeException(nameof(thresholds), $"Threshold {i} must be > 0");
                if (i > 0 && thresholds[i] <= thresholds[i - 1])
                    throw new ArgumentOutOfRangeException(nameof(thresholds), $"Threshold {i} must be greater than the previous one");
                _thresholds[i] = thresholds[i];
            }
        }

        /// <summary>Targets popped in a row in the current streak.</summary>
        public int Streak { get; private set; }

        public void Reset() => Streak = 0;

        public bool Observe(in GameEvent e, out int rank)
        {
            rank = -1;
            switch (e.Kind)
            {
                case GameEventKind.TargetPopped:
                    Streak++;
                    // Exact hit only: each rank is earned once per streak, and nothing past the last threshold.
                    rank = Array.IndexOf(_thresholds, Streak);
                    return rank >= 0;

                case GameEventKind.TargetExpired:
                case GameEventKind.RunStarted:
                case GameEventKind.GameOver:
                    Streak = 0;
                    return false;

                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Feeds every game event to every accolade rule and announces at most one accolade per event (the highest).
    /// Silent between game over and the next run.
    /// </summary>
    public sealed class AccoladeSystem
    {
        readonly IReadOnlyList<AccoladeTier> _tiers;
        readonly IAccoladeRule[] _rules;
        bool _runActive;

        public AccoladeSystem(IReadOnlyList<AccoladeTier> tiers, IEnumerable<IAccoladeRule> rules)
        {
            if (tiers == null || tiers.Count == 0) throw new ArgumentOutOfRangeException(nameof(tiers), "At least one tier is required");
            for (int i = 0; i < tiers.Count; i++)
                if (tiers[i] == null || tiers[i].Rank != i)
                    throw new ArgumentOutOfRangeException(nameof(tiers), $"Tier at index {i} must have rank {i}");

            _tiers = tiers;
            _rules = new List<IAccoladeRule>(rules ?? throw new ArgumentNullException(nameof(rules))).ToArray();
        }

        /// <summary>Raised once per game event at most, with the highest tier any rule awarded for it.</summary>
        public event Action<AccoladeTier> AccoladeEarned;

        public IReadOnlyList<AccoladeTier> Tiers => _tiers;
        public IReadOnlyList<IAccoladeRule> Rules => _rules;

        /// <summary>The registration point for accolade triggers: add new rules here.</summary>
        public static AccoladeSystem CreateDefault(GameConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (config.AccoladeStreakThresholds.Length != config.Accolades.Length)
                throw new ArgumentOutOfRangeException(nameof(config), "One streak threshold is required per accolade tier");

            return new AccoladeSystem(config.Accolades, new IAccoladeRule[]
            {
                new StreakAccoladeRule(config.AccoladeStreakThresholds),
            });
        }

        /// <summary>Subscribe to a game's event stream. Call <see cref="Detach"/> with the same game when done.</summary>
        public void Attach(TapPopGame game) => game.Event += Observe;

        public void Detach(TapPopGame game) => game.Event -= Observe;

        public void Reset()
        {
            _runActive = false;
            foreach (var rule in _rules) rule.Reset();
        }

        /// <summary>Feeds one event to every rule. Public so other event sources (and tests) can drive it.</summary>
        public void Observe(GameEvent e)
        {
            if (e.Kind == GameEventKind.RunStarted) _runActive = true;

            int best = -1;
            foreach (var rule in _rules)
            {
                // Every rule sees every event (even outside a run) so it can keep its own state consistent.
                if (rule.Observe(in e, out int rank) && rank > best && rank < _tiers.Count) best = rank;
            }

            if (e.Kind == GameEventKind.GameOver) _runActive = false;

            if (best >= 0 && _runActive) AccoladeEarned?.Invoke(_tiers[best]);
        }
    }
}
