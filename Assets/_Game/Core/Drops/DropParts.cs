using System;
using Game.Core.Evil;

namespace Game.Core.Drops
{
    /// <summary>What drop rules and effects may read and do. Implemented by <see cref="TapPopGame"/>.</summary>
    public interface IDropContext
    {
        int Lives { get; }
        int MaxLives { get; }

        /// <summary>The drops' own random stream (separate from the bubbles').</summary>
        IRandom Random { get; }

        /// <summary>Adds lives up to <see cref="MaxLives"/>; publishes <see cref="GameEventKind.LifeGained"/> for each life actually gained.</summary>
        void GainLife(int count);
    }

    /// <summary>
    /// Decides when a drop kind appears. One instance per kind, reset each run and updated with play time. When it says
    /// "due" while a drop of its kind is still on screen, the game holds the new one until that one is gone.
    /// </summary>
    public interface IDropRule
    {
        /// <summary>A new run starts.</summary>
        void Reset(IDropContext context);

        /// <summary>True when a drop of this kind is due now.</summary>
        bool Update(IDropContext context, float deltaTime);
    }

    /// <summary>What collecting a drop does.</summary>
    public interface IDropEffect
    {
        void Apply(IDropContext context, Drop drop);
    }

    /// <summary>
    /// <c>livesPaced</c>: appears at random moments whose average spacing depends on the current lives: <c>meanAt1</c>,
    /// <c>meanAt2</c>... seconds (a missing entry, or reaching the maximum lives, means "not at that count"). Each drop
    /// is due when a progress meter (seconds / mean) reaches a random threshold in <c>1 ± jitter</c>, so a change of
    /// lives changes the pace at once while keeping the progress made.
    /// </summary>
    public sealed class LivesPacedRule : IDropRule
    {
        const int MaxEntries = 9;
        readonly float[] _means = new float[MaxEntries + 1]; // index = lives
        readonly float _jitter;
        float _progress, _threshold;

        public LivesPacedRule(BehaviorSpec spec)
        {
            _jitter = spec.Number("jitter");
            if (_jitter < 0f || _jitter >= 1f) throw new ArgumentException("livesPaced: jitter must be in [0, 1)");

            bool any = false;
            for (int lives = 1; lives <= MaxEntries; lives++)
            {
                float mean = spec.Number("meanAt" + lives, 0f);
                if (mean < 0f) throw new ArgumentException($"livesPaced: meanAt{lives} must be >= 0");
                _means[lives] = mean;
                any |= mean > 0f;
            }
            if (!any) throw new ArgumentException("livesPaced: needs at least one meanAtN > 0");
        }

        /// <summary>Average seconds between drops at <paramref name="lives"/>, or 0 when it never appears then.</summary>
        public float MeanAt(int lives) => lives >= 1 && lives <= MaxEntries ? _means[lives] : 0f;

        public void Reset(IDropContext context)
        {
            _progress = 0f;
            _threshold = NextThreshold(context);
        }

        public bool Update(IDropContext context, float deltaTime)
        {
            if (context.Lives >= context.MaxLives) return false;
            float mean = MeanAt(context.Lives);
            if (mean <= 0f) return false;

            _progress += deltaTime / mean;
            if (_progress < _threshold) return false;

            _progress = 0f;
            _threshold = NextThreshold(context);
            return true;
        }

        float NextThreshold(IDropContext context) => 1f - _jitter + 2f * _jitter * context.Random.NextFloat();
    }

    /// <summary><c>gainLife</c>: gives <c>count</c> lives (up to the maximum).</summary>
    public sealed class GainLifeEffect : IDropEffect
    {
        readonly int _count;

        public GainLifeEffect(BehaviorSpec spec)
        {
            _count = (int)spec.Number("count", 1f);
            if (_count < 1) throw new ArgumentException("gainLife: count must be >= 1");
        }

        public void Apply(IDropContext context, Drop drop) => context.GainLife(_count);
    }
}
