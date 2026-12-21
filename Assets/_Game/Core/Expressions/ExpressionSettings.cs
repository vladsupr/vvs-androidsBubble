using System;
using System.Collections.Generic;

namespace Game.Core.Expressions
{
    /// <summary>One expression a regular bubble can make: its key, how often it is picked and how long it lasts.</summary>
    public sealed class ExpressionEntry
    {
        public string Key;
        public float Weight = 1f;
        public float Seconds = 1f;

        public ExpressionEntry(string key, float weight, float seconds)
        {
            Key = key;
            Weight = weight;
            Seconds = seconds;
        }
    }

    /// <summary>
    /// When regular bubbles make faces (see <see cref="ExpressionDirector"/>). Only keys, weights and timings: each
    /// expression's look lives in the presentation, by key. A new expression is an entry here plus its look.
    /// </summary>
    public sealed class ExpressionSettings
    {
        /// <summary>After an expression starts, the next one waits a random time in this range (seconds).</summary>
        public float GapMin = 10f;
        public float GapMax = 18f;

        /// <summary>Only bubbles at most this old (seconds) make faces: the face starts as the bubble pops in.</summary>
        public float MaxAge = 0.15f;

        /// <summary>Only bubbles at most this far through their life (0 to 1) make faces: not panicking before an escape.</summary>
        public float MaxProgress = 0.55f;

        public ExpressionEntry[] Entries =
        {
            new ExpressionEntry(ExpressionKeys.Blink, 3f, 0.45f),
            new ExpressionEntry(ExpressionKeys.Wink, 1.5f, 0.7f),
            new ExpressionEntry(ExpressionKeys.Smile, 3f, 1.6f),
            new ExpressionEntry(ExpressionKeys.Grin, 2f, 1.4f),
            new ExpressionEntry(ExpressionKeys.Yawn, 2f, 2f),
            new ExpressionEntry(ExpressionKeys.Surprised, 1.5f, 1.1f),
            new ExpressionEntry(ExpressionKeys.Tongue, 1.5f, 1.4f),
            new ExpressionEntry(ExpressionKeys.LookAround, 1.5f, 1.6f),
        };

        public void Validate()
        {
            if (!(GapMin >= 0f)) throw new ArgumentOutOfRangeException(nameof(GapMin));
            if (!(GapMax >= GapMin)) throw new ArgumentOutOfRangeException(nameof(GapMax));
            if (!(MaxAge >= 0f)) throw new ArgumentOutOfRangeException(nameof(MaxAge));
            if (!(MaxProgress >= 0f && MaxProgress <= 1f)) throw new ArgumentOutOfRangeException(nameof(MaxProgress));
            if (Entries == null || Entries.Length == 0) throw new ArgumentException("At least one expression is needed.", nameof(Entries));

            var keys = new HashSet<string>();
            float total = 0f;
            foreach (var entry in Entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Key)) throw new ArgumentException("An expression has no key.", nameof(Entries));
                if (!keys.Add(entry.Key)) throw new ArgumentException("Duplicate expression key " + entry.Key, nameof(Entries));
                if (!(entry.Weight >= 0f)) throw new ArgumentOutOfRangeException(nameof(Entries), entry.Key + ": weight must be >= 0");
                if (!(entry.Seconds > 0f)) throw new ArgumentOutOfRangeException(nameof(Entries), entry.Key + ": seconds must be > 0");
                total += entry.Weight;
            }
            if (!(total > 0f)) throw new ArgumentException("At least one expression needs a weight above 0.", nameof(Entries));
        }
    }
}
