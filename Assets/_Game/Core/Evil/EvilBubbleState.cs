using System;
using System.Collections.Generic;

namespace Game.Core.Evil
{
    /// <summary>
    /// The evil part of a <see cref="Target"/>: its type, live state and behavior instances (grouped by hook so the
    /// game calls only what each bubble needs). Read by the presentation; changed by the game and behaviors.
    /// </summary>
    public sealed class EvilBubbleState
    {
        internal EvilBubbleState(EvilBubbleDefinition definition, IReadOnlyList<EvilBehavior> behaviors)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Speed = definition.BaseSpeed;
            Behaviors = behaviors;

            var movement = new List<IMovementBehavior>();
            var onHit = new List<IOnHitBehavior>();
            var onPop = new List<IOnPopBehavior>();
            var onEscape = new List<IOnEscapeBehavior>();
            var timed = new List<ITimedBehavior>();
            var onMiss = new List<IOnPlayerMissBehavior>();
            foreach (var behavior in behaviors)
            {
                if (behavior is IMovementBehavior m) movement.Add(m);
                if (behavior is IOnHitBehavior h) onHit.Add(h);
                if (behavior is IOnPopBehavior p) onPop.Add(p);
                if (behavior is IOnEscapeBehavior e) onEscape.Add(e);
                if (behavior is ITimedBehavior t) timed.Add(t);
                if (behavior is IOnPlayerMissBehavior x) onMiss.Add(x);
                if (behavior is IEscapePenaltySource s && s.Penalty > EscapePenalty) EscapePenalty = s.Penalty;
            }

            Movement = movement.ToArray();
            OnHit = onHit.ToArray();
            OnPop = onPop.ToArray();
            OnEscape = onEscape.ToArray();
            Timed = timed.ToArray();
            OnPlayerMiss = onMiss.ToArray();
        }

        public EvilBubbleDefinition Definition { get; }
        public IReadOnlyList<EvilBehavior> Behaviors { get; }

        /// <summary>The worst thing its escape costs the player (from its escape behaviors); drives the escape look.</summary>
        public EscapePenalty EscapePenalty { get; }

        /// <summary>Current speed multiplier (changes with rage, misses...).</summary>
        public float Speed { get; internal set; }

        /// <summary>Direction of travel in radians (0 = right, π/2 = up).</summary>
        public float Heading { get; internal set; } = (float)(Math.PI / 2);

        public TopEdgeRule TopEdge { get; internal set; } = TopEdgeRule.Escape;

        /// <summary>Phased out: shown faint, taps pass through.</summary>
        public bool Phased { get; internal set; }

        /// <summary>Seconds left of invincibility (taps on it are absorbed).</summary>
        public float InvincibleTime { get; internal set; }

        public bool IsInvincible => InvincibleTime > 0f;

        /// <summary>Hidden mid-teleport (between the flash and reappearing).</summary>
        public bool Teleporting { get; internal set; }

        public bool DashWarning { get; internal set; }
        public bool Dashing { get; internal set; }
        public bool Rage { get; internal set; }

        /// <summary>Has been hit at least once and shows cracks.</summary>
        public bool Cracked { get; internal set; }

        internal IMovementBehavior[] Movement { get; }
        internal IOnHitBehavior[] OnHit { get; }
        internal IOnPopBehavior[] OnPop { get; }
        internal IOnEscapeBehavior[] OnEscape { get; }
        internal ITimedBehavior[] Timed { get; }
        internal IOnPlayerMissBehavior[] OnPlayerMiss { get; }
    }
}
