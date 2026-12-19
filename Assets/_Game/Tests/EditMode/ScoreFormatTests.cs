using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ScoreFormatTests
    {
        [TestCase(0, "0")]
        [TestCase(12340, "12340")]
        [TestCase(99999, "99999")]
        [TestCase(100000, "100.0K")]
        [TestCase(123456, "123.4K")]
        [TestCase(199999, "199.9K")]
        [TestCase(1000100, "1000.1K")]
        [TestCase(int.MaxValue, "2147483.6K")]
        public void ScoresOverFiveDigits_AreShownInThousands(int score, string expected) =>
            Assert.AreEqual(expected, ScoreFormat.Format(score));
    }
}
