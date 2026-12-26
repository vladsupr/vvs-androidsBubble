using System;

namespace Game.Core.Monetization
{
    /// <summary>
    /// The numbers of the daily ad gate (see <see cref="AdGate"/>). The gate is app flow around runs, not a rule of a run,
    /// so it is not part of <see cref="GameConfig"/>.
    /// </summary>
    public sealed class AdGateSettings
    {
        /// <summary>Runs that start without an ad on each local calendar day.</summary>
        public int FreeRunsPerDay = 2;

        public void Validate()
        {
            if (FreeRunsPerDay < 0) throw new ArgumentOutOfRangeException(nameof(FreeRunsPerDay));
        }
    }
}
