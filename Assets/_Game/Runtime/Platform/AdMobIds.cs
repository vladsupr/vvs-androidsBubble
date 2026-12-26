namespace Game.Runtime.Platform
{
    /// <summary>
    /// The AdMob app IDs and rewarded ad unit IDs. Until the real ones from the AdMob console are filled in below, they
    /// are Google's documented test IDs, which show test ads and earn nothing. Debug builds (the Editor and development
    /// builds) always use the test ad unit, so testing never produces real ad traffic. Editor/AdMobSettings copies the
    /// app IDs and the iOS tracking text into the plugin's settings, and the build warns while a release build still uses
    /// a test ID.
    /// </summary>
    public static class AdMobIds
    {
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";
        public const string TestAndroidRewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
        public const string TestIosRewardedUnitId = "ca-app-pub-3940256099942544/1712485313";

        // The real IDs: replace the test values before release (Ideas/Release 0.2/ReleasePlan.md).
        public static readonly string AndroidAppId = TestAndroidAppId;
        public static readonly string IosAppId = TestIosAppId;
        public static readonly string AndroidRewardedUnitId = TestAndroidRewardedUnitId;
        public static readonly string IosRewardedUnitId = TestIosRewardedUnitId;

        /// <summary>The text of the iOS tracking permission prompt (NSUserTrackingUsageDescription).</summary>
        public const string TrackingUsageDescription = "This identifier will be used to deliver personalized ads to you.";

        /// <summary>True while the given platform still has a test app ID or ad unit ID.</summary>
        public static bool UsesTestIds(bool ios) => ios
            ? IosAppId == TestIosAppId || IosRewardedUnitId == TestIosRewardedUnitId
            : AndroidAppId == TestAndroidAppId || AndroidRewardedUnitId == TestAndroidRewardedUnitId;

        /// <summary>The rewarded ad unit for this platform: always the test unit in debug builds.</summary>
        public static string RewardedUnitId(bool debugBuild)
        {
#if UNITY_IOS
            return debugBuild ? TestIosRewardedUnitId : IosRewardedUnitId;
#else
            return debugBuild ? TestAndroidRewardedUnitId : AndroidRewardedUnitId;
#endif
        }
    }
}
