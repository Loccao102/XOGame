namespace XOPlayable.Ads
{
    /// <summary>
    /// Central AdMob configuration. Keep <see cref="UseTestAds"/> = true for development / QA builds.
    /// Fill the Production* fields with the real AdMob IDs, then flip UseTestAds to false only for the store release build.
    /// Test IDs below are Google's official public sample IDs (safe to tap, always show "Test Ad").
    /// </summary>
    public static class XOAdMobConfig
    {
        /// <summary>true = Google sample ad units (dev/QA). false = production units (store release).</summary>
        public const bool UseTestAds = true;

        // ---------------------------------------------------------------- App IDs (written to the AdMob plugin settings by the build editor)
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";

        public const string ProductionAndroidAppId = "";
        public const string ProductionIosAppId = "";

        // ---------------------------------------------------------------- Test ad units
        public const string TestAndroidBanner = "ca-app-pub-3940256099942544/9214589741";        // Adaptive banner
        public const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";

        public const string TestIosBanner = "ca-app-pub-3940256099942544/2435281174";
        public const string TestIosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        public const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";

        // ---------------------------------------------------------------- Production ad units (fill after AdMob console setup)
        public const string ProductionAndroidBanner = "";
        public const string ProductionAndroidInterstitial = "";
        public const string ProductionAndroidRewarded = "";

        public const string ProductionIosBanner = "";
        public const string ProductionIosInterstitial = "";
        public const string ProductionIosRewarded = "";

        // ---------------------------------------------------------------- Interstitial pacing
        /// <summary>Completed Classic matches before the first interstitial may appear.</summary>
        public const int InterstitialFirstAfterMatches = 2;
        /// <summary>Minimum completed Classic matches between two interstitials.</summary>
        public const int InterstitialEveryMatches = 2;
        /// <summary>Minimum seconds between two interstitials.</summary>
        public const float InterstitialMinSeconds = 90f;

        public static string AndroidAppId => UseTestAds || string.IsNullOrEmpty(ProductionAndroidAppId) ? TestAndroidAppId : ProductionAndroidAppId;
        public static string IosAppId => UseTestAds || string.IsNullOrEmpty(ProductionIosAppId) ? TestIosAppId : ProductionIosAppId;

        /// <summary>True when all 4 Android production AdMob IDs are filled and do not use Google's sample App ID.</summary>
        public static bool IsAndroidProductionReady =>
            !string.IsNullOrWhiteSpace(ProductionAndroidAppId) &&
            !string.IsNullOrWhiteSpace(ProductionAndroidBanner) &&
            !string.IsNullOrWhiteSpace(ProductionAndroidInterstitial) &&
            !string.IsNullOrWhiteSpace(ProductionAndroidRewarded) &&
            !ProductionAndroidAppId.Contains("3940256099942544");

        public static string BannerUnitId
        {
            get
            {
#if UNITY_IOS
                return Pick(ProductionIosBanner, TestIosBanner);
#else
                return Pick(ProductionAndroidBanner, TestAndroidBanner);
#endif
            }
        }

        public static string InterstitialUnitId
        {
            get
            {
#if UNITY_IOS
                return Pick(ProductionIosInterstitial, TestIosInterstitial);
#else
                return Pick(ProductionAndroidInterstitial, TestAndroidInterstitial);
#endif
            }
        }

        public static string RewardedUnitId
        {
            get
            {
#if UNITY_IOS
                return Pick(ProductionIosRewarded, TestIosRewarded);
#else
                return Pick(ProductionAndroidRewarded, TestAndroidRewarded);
#endif
            }
        }

        private static string Pick(string production, string test)
            => UseTestAds || string.IsNullOrEmpty(production) ? test : production;
    }
}
