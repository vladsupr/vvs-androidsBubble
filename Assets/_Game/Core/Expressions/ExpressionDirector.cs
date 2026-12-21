using System;
using System.Collections.Generic;

namespace Game.Core.Expressions
{
    /// <summary>
    /// Decides when a regular bubble makes a face, and which: at most one at a time, and after each start the next waits
    /// <see cref="ExpressionSettings.GapMin"/>–<see cref="ExpressionSettings.GapMax"/> seconds. The bubble is a random
    /// regular one that has fully appeared and isn't about to escape; the expression is picked by weight. Purely
    /// cosmetic: nothing here touches the game. The presentation asks <see cref="TryGet"/> for each bubble it draws.
    /// </summary>
    public sealed class ExpressionDirector
    {
        readonly ExpressionSettings _settings;
        readonly IRandom _random;
        float _gapLeft;
        int _targetId = -1;
        ExpressionEntry _entry;
        float _elapsed;

        public ExpressionDirector(ExpressionSettings settings, IRandom random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _settings.Validate();
            _gapLeft = NextGap();
        }

        /// <summary>Id of the bubble making a face, or -1.</summary>
        public int ActiveTargetId => _targetId;

        /// <summary>Key of the running expression, or null.</summary>
        public string ActiveKey => _entry?.Key;

        /// <summary>Seconds until another expression may start (it can be below 0 while waiting for a bubble).</summary>
        public float GapLeft => _gapLeft;

        /// <summary>The expression <paramref name="targetId"/> is making, with its progress from 0 to 1.</summary>
        public bool TryGet(int targetId, out string key, out float progress)
        {
            if (_entry == null || targetId != _targetId)
            {
                key = null;
                progress = 0f;
                return false;
            }

            key = _entry.Key;
            progress = Math.Min(1f, _elapsed / _entry.Seconds);
            return true;
        }

        public void Update(float deltaTime, IReadOnlyList<Target> targets)
        {
            if (!(deltaTime > 0f)) return; // paused

            _gapLeft -= deltaTime;
            if (_entry != null)
            {
                _elapsed += deltaTime;
                if (_elapsed >= _entry.Seconds || !IsOnScreen(targets, _targetId)) Stop();
            }

            if (_entry == null && _gapLeft <= 0f) TryStart(targets);
        }

        /// <summary>Ends the running expression (a new run or the menu); the wait for the next one is kept.</summary>
        public void Stop()
        {
            _entry = null;
            _targetId = -1;
            _elapsed = 0f;
        }

        void TryStart(IReadOnlyList<Target> targets)
        {
            int eligible = 0;
            for (int i = 0; i < targets.Count; i++)
                if (IsEligible(targets[i])) eligible++;
            if (eligible == 0) return; // try again next frame

            int pick = Math.Min(eligible - 1, (int)(_random.NextFloat() * eligible));
            for (int i = 0; i < targets.Count; i++)
            {
                if (!IsEligible(targets[i])) continue;
                if (pick-- > 0) continue;
                _targetId = targets[i].Id;
                break;
            }

            _entry = PickEntry();
            _elapsed = 0f;
            _gapLeft = NextGap();
        }

        bool IsEligible(Target target) =>
            !target.IsRemoved && !target.IsEvil && target.Age <= _settings.MaxAge && target.Progress <= _settings.MaxProgress;

        static bool IsOnScreen(IReadOnlyList<Target> targets, int id)
        {
            for (int i = 0; i < targets.Count; i++)
                if (targets[i].Id == id && !targets[i].IsRemoved) return true;
            return false;
        }

        ExpressionEntry PickEntry()
        {
            var entries = _settings.Entries;
            float total = 0f;
            foreach (var entry in entries) total += entry.Weight;

            float pick = _random.NextFloat() * total;
            foreach (var entry in entries)
            {
                if (entry.Weight <= 0f) continue;
                pick -= entry.Weight;
                if (pick < 0f) return entry;
            }

            for (int i = entries.Length - 1; i >= 0; i--)
                if (entries[i].Weight > 0f) return entries[i];
            return entries[entries.Length - 1];
        }

        float NextGap() => _settings.GapMin + (_settings.GapMax - _settings.GapMin) * _random.NextFloat();
    }
}
