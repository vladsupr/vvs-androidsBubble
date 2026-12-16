using System;

namespace Game.Core
{
    /// <summary>Randomness abstraction so game rules are deterministic in tests and replays.</summary>
    public interface IRandom
    {
        /// <summary>Returns a value in [0, 1).</summary>
        float NextFloat();
    }

    public sealed class SystemRandom : IRandom
    {
        readonly System.Random _random;

        public SystemRandom(int seed) => _random = new System.Random(seed);

        public float NextFloat() => (float)_random.NextDouble();
    }
}
