using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Monetization;
using NUnit.Framework;

namespace Game.Tests
{
    public class AdGateTests
    {
        sealed class MemoryStore : IKeyValueStore
        {
            readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            readonly Dictionary<string, string> _strings = new Dictionary<string, string>();
            public int SaveCount;
            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public string GetString(string key, string defaultValue) => _strings.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetString(string key, string value) => _strings[key] = value;
            public void Save() => SaveCount++;
        }

        static readonly DateTime Today = new DateTime(2026, 12, 22, 10, 0, 0);

        static AdGate NewGate(MemoryStore store, int freeRunsPerDay = 2) =>
            new AdGate(new AdGateSettings { FreeRunsPerDay = freeRunsPerDay }, store);

        [Test]
        public void TwoFreeRunsADay_ThenAnAd()
        {
            var gate = NewGate(new MemoryStore());

            Assert.That(gate.FreeRunsLeft(Today), Is.EqualTo(2));
            Assert.That(gate.NeedsAd(Today), Is.False);

            gate.RecordRunStarted(Today);
            Assert.That(gate.FreeRunsLeft(Today), Is.EqualTo(1));
            Assert.That(gate.NeedsAd(Today), Is.False);

            gate.RecordRunStarted(Today.AddHours(1));
            Assert.That(gate.FreeRunsLeft(Today), Is.Zero);
            Assert.That(gate.NeedsAd(Today.AddHours(2)), Is.True);

            gate.RecordRunStarted(Today.AddHours(3)); // a run earned with an ad counts too
            Assert.That(gate.FreeRunsLeft(Today), Is.Zero, "never below zero");
            Assert.That(gate.NeedsAd(Today.AddHours(4)), Is.True);
        }

        [Test]
        public void NextDay_ResetsTheCount()
        {
            var gate = NewGate(new MemoryStore());
            gate.RecordRunStarted(Today);
            gate.RecordRunStarted(Today);
            Assert.That(gate.NeedsAd(Today), Is.True);

            var justAfterMidnight = Today.Date.AddDays(1).AddMinutes(1);
            Assert.That(gate.NeedsAd(justAfterMidnight), Is.False);
            Assert.That(gate.FreeRunsLeft(justAfterMidnight), Is.EqualTo(2));

            gate.RecordRunStarted(justAfterMidnight);
            Assert.That(gate.FreeRunsLeft(justAfterMidnight), Is.EqualTo(1));
        }

        [Test]
        public void NewYear_ResetsTheCount()
        {
            var gate = NewGate(new MemoryStore());
            var newYearsEve = new DateTime(2026, 12, 31, 23, 50, 0);
            gate.RecordRunStarted(newYearsEve);
            gate.RecordRunStarted(newYearsEve);

            Assert.That(gate.NeedsAd(newYearsEve), Is.True);
            Assert.That(gate.NeedsAd(new DateTime(2027, 1, 1, 0, 5, 0)), Is.False);
        }

        [Test]
        public void ClockSetBack_KeepsTheCount()
        {
            var gate = NewGate(new MemoryStore());
            gate.RecordRunStarted(Today);
            gate.RecordRunStarted(Today);

            var yesterday = Today.AddDays(-1);
            Assert.That(gate.NeedsAd(yesterday), Is.True);
            Assert.That(gate.FreeRunsLeft(yesterday), Is.Zero);

            // A run started with the clock set back counts on the day of the last run, not on the earlier date.
            gate.RecordRunStarted(yesterday);
            Assert.That(gate.NeedsAd(Today), Is.True);
            Assert.That(gate.NeedsAd(Today.AddDays(1)), Is.False, "a later date than the last run still resets");
        }

        [Test]
        public void Count_SurvivesANewInstance()
        {
            var store = new MemoryStore();
            var gate = NewGate(store);
            gate.RecordRunStarted(Today);
            gate.RecordRunStarted(Today);

            var reopened = NewGate(store);
            Assert.That(reopened.NeedsAd(Today), Is.True);
            Assert.That(reopened.FreeRunsLeft(Today), Is.Zero);
            Assert.That(reopened.NeedsAd(Today.AddDays(1)), Is.False);
        }

        [Test]
        public void RemovedAds_NeverNeedAnAd_AndAreRemembered()
        {
            var store = new MemoryStore();
            var gate = NewGate(store);
            Assert.That(gate.AdsRemoved, Is.False);

            gate.RemoveAds();
            for (int i = 0; i < 5; i++)
            {
                Assert.That(gate.NeedsAd(Today), Is.False);
                gate.RecordRunStarted(Today);
            }
            Assert.That(gate.AdsRemoved, Is.True);

            var reopened = NewGate(store);
            Assert.That(reopened.AdsRemoved, Is.True);
            Assert.That(reopened.NeedsAd(Today), Is.False);
        }

        [Test]
        public void EachChange_IsSavedAtOnce()
        {
            var store = new MemoryStore();
            var gate = NewGate(store);
            Assert.That(store.SaveCount, Is.Zero, "reading saves nothing");

            gate.NeedsAd(Today);
            gate.FreeRunsLeft(Today);
            Assert.That(store.SaveCount, Is.Zero);

            gate.RecordRunStarted(Today);
            Assert.That(store.SaveCount, Is.EqualTo(1));

            gate.RemoveAds();
            Assert.That(store.SaveCount, Is.EqualTo(2));

            gate.RemoveAds();
            Assert.That(store.SaveCount, Is.EqualTo(2), "removing ads twice changes nothing");
        }

        [Test]
        public void StoredValues_UseTheDocumentedKeys()
        {
            var store = new MemoryStore();
            var gate = NewGate(store);
            gate.RecordRunStarted(Today);
            gate.RemoveAds();

            Assert.That(store.GetInt(AdGate.DayKey, 0), Is.EqualTo(20261222));
            Assert.That(store.GetInt(AdGate.RunsKey, 0), Is.EqualTo(1));
            Assert.That(store.GetInt(AdGate.AdsRemovedKey, 0), Is.EqualTo(1));
        }

        [Test]
        public void ZeroFreeRuns_AlwaysNeedAnAd()
        {
            var gate = NewGate(new MemoryStore(), freeRunsPerDay: 0);
            Assert.That(gate.NeedsAd(Today), Is.True);
            Assert.That(gate.FreeRunsLeft(Today), Is.Zero);
        }

        [Test]
        public void Text_FreeGamesLeft_MatchesTheSpec()
        {
            Assert.That(MonetizationText.FreeGamesLeft(2), Is.EqualTo("2 free games left today"));
            Assert.That(MonetizationText.FreeGamesLeft(1), Is.EqualTo("1 free game left today"));
            Assert.That(MonetizationText.FreeGamesLeft(0), Is.EqualTo("No free games left today"));
            Assert.That(MonetizationText.FreeGamesLeft(-3), Is.EqualTo("No free games left today"));
        }

        [Test]
        public void Text_RemoveAdsShowsThePrice()
        {
            Assert.That(MonetizationText.RemoveAds("$2.99"), Is.EqualTo("REMOVE ADS  $2.99"));
            Assert.That(MonetizationText.RemoveAds(" 2,99 € "), Is.EqualTo("REMOVE ADS  2,99 €"));
            Assert.That(MonetizationText.RemoveAds(null), Is.EqualTo("REMOVE ADS"));
            Assert.That(MonetizationText.RemoveAds(""), Is.EqualTo("REMOVE ADS"));
        }

        [Test]
        public void Text_OfferBodySaysTheFreeGamesAreUsedUp()
        {
            Assert.That(MonetizationText.OfferBody(2), Does.StartWith("Today's 2 free games are used up."));
            Assert.That(MonetizationText.OfferBody(1), Does.StartWith("Today's free game is used up."));
            Assert.That(MonetizationText.OfferBody(2), Does.Contain("ad to play one more"));
        }

        [Test]
        public void Settings_Validate()
        {
            Assert.DoesNotThrow(() => new AdGateSettings().Validate());
            Assert.That(new AdGateSettings().FreeRunsPerDay, Is.EqualTo(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AdGateSettings { FreeRunsPerDay = -1 }.Validate());
            Assert.Throws<ArgumentOutOfRangeException>(() => NewGate(new MemoryStore(), freeRunsPerDay: -1));
            Assert.Throws<ArgumentNullException>(() => new AdGate(null, new MemoryStore()));
            Assert.Throws<ArgumentNullException>(() => new AdGate(new AdGateSettings(), null));
        }
    }
}
