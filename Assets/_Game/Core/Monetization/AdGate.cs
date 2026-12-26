using System;

namespace Game.Core.Monetization
{
    /// <summary>
    /// Decides whether the next run needs an ad. The first <see cref="AdGateSettings.FreeRunsPerDay"/> runs of each local
    /// calendar day are free, and a player who removed ads never needs one. A run counts when it starts, free or earned.
    /// The local time is passed in, so tests control the clock. A date earlier than the day of the last counted run (the
    /// clock set back) counts as that day, so it never gives back free runs. Every change is saved at once.
    /// </summary>
    public sealed class AdGate
    {
        public const string DayKey = "adgate_day";
        public const string RunsKey = "adgate_runs";
        public const string AdsRemovedKey = "ads_removed";

        readonly AdGateSettings _settings;
        readonly IKeyValueStore _store;
        int _day;    // yyyymmdd of the last counted run, 0 before the first
        int _runs;   // runs started on _day
        bool _adsRemoved;

        public AdGate(AdGateSettings settings, IKeyValueStore store)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _settings.Validate();

            _day = Math.Max(0, store.GetInt(DayKey, 0));
            _runs = Math.Max(0, store.GetInt(RunsKey, 0));
            _adsRemoved = store.GetInt(AdsRemovedKey, 0) != 0;
        }

        public bool AdsRemoved => _adsRemoved;

        /// <summary>Free runs still left on the day of <paramref name="localNow"/> (0 once they are used up).</summary>
        public int FreeRunsLeft(DateTime localNow) => Math.Max(0, _settings.FreeRunsPerDay - RunsOn(localNow));

        /// <summary>True when a run starting now must be earned with an ad.</summary>
        public bool NeedsAd(DateTime localNow) => !_adsRemoved && FreeRunsLeft(localNow) == 0;

        /// <summary>Counts a run that starts now and saves the count.</summary>
        public void RecordRunStarted(DateTime localNow)
        {
            int today = DayNumber(localNow);
            if (today > _day)
            {
                _day = today;
                _runs = 0;
            }
            if (_runs < int.MaxValue) _runs++;

            _store.SetInt(DayKey, _day);
            _store.SetInt(RunsKey, _runs);
            _store.Save();
        }

        /// <summary>Removes ads for good and saves it. Nothing ever brings them back.</summary>
        public void RemoveAds()
        {
            if (_adsRemoved) return;
            _adsRemoved = true;
            _store.SetInt(AdsRemovedKey, 1);
            _store.Save();
        }

        int RunsOn(DateTime localNow) => DayNumber(localNow) > _day ? 0 : _runs;

        static int DayNumber(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;
    }
}
