namespace Game.Core.Monetization
{
    /// <summary>The player-facing words of the ad gate and the remove-ads purchase, kept here so the tests can check them.</summary>
    public static class MonetizationText
    {
        public const string OfferTitle = "OUT OF FREE GAMES";
        public const string WatchAd = "WATCH AD & PLAY";
        public const string LoadingAd = "LOADING AD...";
        public const string NotNow = "NOT NOW";
        public const string WatchWholeAd = "Watch the whole ad to play.";

        public const string AdsRemoved = "ADS REMOVED.\nTHANK YOU!";
        public const string PurchaseFailed = "PURCHASE FAILED";
        public const string PurchasesRestored = "PURCHASES RESTORED";
        public const string NothingToRestore = "NOTHING TO RESTORE";
        public const string RestoreFailed = "RESTORE FAILED";

        public const string RestorePurchases = "RESTORE PURCHASES";
        public const string PrivacyOptions = "PRIVACY OPTIONS";

        /// <summary>The main menu's line: "2 free games left today", "1 free game left today", "No free games left today".</summary>
        public static string FreeGamesLeft(int left)
        {
            if (left <= 0) return "No free games left today";
            if (left == 1) return "1 free game left today";
            return left + " free games left today";
        }

        /// <summary>The ad offer's explanation: today's free games are used up, and an ad earns one more game.</summary>
        public static string OfferBody(int freeRunsPerDay)
        {
            string used = freeRunsPerDay == 1 ? "Today's free game is used up." : "Today's " + freeRunsPerDay + " free games are used up.";
            return used + "\nWatch a short ad to play one more!";
        }

        /// <summary>"REMOVE ADS  $2.99", or just "REMOVE ADS" when the store gave no price.</summary>
        public static string RemoveAds(string price) =>
            string.IsNullOrWhiteSpace(price) ? "REMOVE ADS" : "REMOVE ADS  " + price.Trim();
    }
}
