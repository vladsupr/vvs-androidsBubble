using System.Collections.Generic;
using System.Globalization;

namespace Game.Core
{
    /// <summary>Persistence abstraction. Unity layer implements it with PlayerPrefs (works on Android and iOS).</summary>
    public interface IKeyValueStore
    {
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        string GetString(string key, string defaultValue);
        void SetString(string key, string value);
        void Save();
    }

    /// <summary>Local top-N leaderboard, highest first.</summary>
    public sealed class HighScoreService
    {
        public const int Capacity = 10;

        const string ListKey = "high_scores";
        const string LegacyBestKey = "best_score"; // single best score from the first version of the sample
        const string ScaleVersionKey = "score_scale_version";

        /// <summary>Version 2: a normal pop is worth 10 points (was 1). Older stored scores are multiplied by 10 once.</summary>
        const int CurrentScaleVersion = 2;
        const int ScaleFactorV1ToV2 = 10;

        readonly IKeyValueStore _store;
        readonly List<int> _scores;

        public HighScoreService(IKeyValueStore store)
        {
            _store = store;
            _scores = Load();
            MigrateScoreScale();
        }

        /// <summary>Scores sorted from highest to lowest, at most <see cref="Capacity"/> entries.</summary>
        public IReadOnlyList<int> Scores => _scores;

        public int Best => _scores.Count > 0 ? _scores[0] : 0;

        /// <returns>1-based rank of the new entry, or 0 if the score did not make the table.</returns>
        public int Submit(int score)
        {
            if (score <= 0) return 0;

            int index = _scores.FindIndex(existing => score > existing);
            if (index < 0) index = _scores.Count;
            if (index >= Capacity) return 0;

            _scores.Insert(index, score);
            if (_scores.Count > Capacity) _scores.RemoveAt(Capacity);
            Persist();
            return index + 1;
        }

        public void Clear()
        {
            _scores.Clear();
            Persist();
        }

        List<int> Load()
        {
            var scores = new List<int>(Capacity + 1);
            string raw = _store.GetString(ListKey, string.Empty);

            if (!string.IsNullOrEmpty(raw))
            {
                foreach (string part in raw.Split(','))
                {
                    if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0)
                        scores.Add(value);
                }
            }
            else
            {
                int legacyBest = _store.GetInt(LegacyBestKey, 0);
                if (legacyBest > 0) scores.Add(legacyBest);
            }

            scores.Sort((a, b) => b.CompareTo(a));
            if (scores.Count > Capacity) scores.RemoveRange(Capacity, scores.Count - Capacity);
            return scores;
        }

        /// <summary>Converts scores saved under older scoring rules, once (guarded by a version key).</summary>
        void MigrateScoreScale()
        {
            int version = _store.GetInt(ScaleVersionKey, 1);
            if (version >= CurrentScaleVersion) return;

            if (_scores.Count > 0)
            {
                for (int i = 0; i < _scores.Count; i++)
                    _scores[i] = _scores[i] > int.MaxValue / ScaleFactorV1ToV2 ? int.MaxValue : _scores[i] * ScaleFactorV1ToV2;
                Persist();
            }

            _store.SetInt(ScaleVersionKey, CurrentScaleVersion);
            _store.Save();
        }

        void Persist()
        {
            var parts = new string[_scores.Count];
            for (int i = 0; i < _scores.Count; i++) parts[i] = _scores[i].ToString(CultureInfo.InvariantCulture);
            _store.SetString(ListKey, string.Join(",", parts));
            _store.Save();
        }
    }
}
