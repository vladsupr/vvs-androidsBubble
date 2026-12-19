namespace Game.Core
{
    /// <summary>How scores are written on screen, the same on every screen.</summary>
    public static class ScoreFormat
    {
        /// <summary>The largest score written out in full (5 digits).</summary>
        public const int MaxFullScore = 99999;

        /// <summary>
        /// Up to 5 digits in full; anything longer in thousands with one decimal ("123.4K", "1000.1K").
        /// Rounds down, so the display never shows more than was scored.
        /// </summary>
        public static string Format(int score) =>
            score <= MaxFullScore ? score.ToString() : $"{score / 1000}.{score % 1000 / 100}K";
    }
}
