using System.Text.RegularExpressions;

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
        public const bool UseTestAds = false;

        /// <summary>false = bottom Adaptive Banner is completely disabled (Interstitial &amp; Rewarded remain active).</summary>
        public const bool EnableBannerAds = false;

        // ---------------------------------------------------------------- App IDs (written to the AdMob plugin settings by the build editor)
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";

        public const string ProductionAndroidAppId = "ca-app-pub-7317744469269874~3892315291";
        public const string ProductionIosAppId = "ca-app-pub-7317744469269874~6909024167";

        // ---------------------------------------------------------------- Test ad units
        public const string TestAndroidBanner = "ca-app-pub-3940256099942544/9214589741";        // Adaptive banner
        public const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";

        public const string TestIosBanner = "ca-app-pub-3940256099942544/2435281174";
        public const string TestIosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        public const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";

        // ---------------------------------------------------------------- Production ad units (fill after AdMob console setup)
        public const string ProductionAndroidBanner = "ca-app-pub-7317744469269874/7967291670";
        public const string ProductionAndroidInterstitial = "ca-app-pub-7317744469269874/6979971079";
        public const string ProductionAndroidRewarded = "ca-app-pub-7317744469269874/3571596145";

        public const string ProductionIosBanner = "ca-app-pub-7317744469269874/2969779156";
        public const string ProductionIosInterstitial = "ca-app-pub-7317744469269874/4600931737";
        public const string ProductionIosRewarded = "ca-app-pub-7317744469269874/8181084092";

        // ---------------------------------------------------------------- Interstitial pacing
        /// <summary>Completed Classic matches before the first interstitial may appear.</summary>
        public const int InterstitialFirstAfterMatches = 2;
        /// <summary>Minimum completed Classic matches between two interstitials.</summary>
        public const int InterstitialEveryMatches = 2;
        /// <summary>Minimum seconds between two interstitials.</summary>
        public const float InterstitialMinSeconds = 90f;

        private const string GoogleTestPublisherId = "3940256099942544";
        private static readonly Regex AppIdPattern = new Regex(@"^ca-app-pub-(\d{16})~(\d{10})$", RegexOptions.Compiled);
        private static readonly Regex AdUnitIdPattern = new Regex(@"^ca-app-pub-(\d{16})/(\d{10})$", RegexOptions.Compiled);

        public static string AndroidAppId => UseTestAds ? TestAndroidAppId : ProductionAndroidAppId;
        public static string IosAppId => UseTestAds ? TestIosAppId : ProductionIosAppId;

        /// <summary>True only when all four production IDs are valid and belong to the same non-test publisher.</summary>
        public static bool IsAndroidProductionReady => AreValidProductionIds(
            ProductionAndroidAppId, ProductionAndroidBanner, ProductionAndroidInterstitial, ProductionAndroidRewarded);

        public static bool IsIosProductionReady => AreValidProductionIds(
            ProductionIosAppId, ProductionIosBanner, ProductionIosInterstitial, ProductionIosRewarded);

        public static bool AreValidProductionIds(string appId, string bannerId, string interstitialId, string rewardedId)
        {
            Match appMatch = AppIdPattern.Match(appId ?? string.Empty);
            if (!appMatch.Success) return false;

            string publisherId = appMatch.Groups[1].Value;
            if (publisherId == GoogleTestPublisherId) return false;

            return IsProductionAdUnit(bannerId, publisherId)
                && IsProductionAdUnit(interstitialId, publisherId)
                && IsProductionAdUnit(rewardedId, publisherId);
        }

        private static bool IsProductionAdUnit(string adUnitId, string expectedPublisherId)
        {
            Match match = AdUnitIdPattern.Match(adUnitId ?? string.Empty);
            return match.Success
                && match.Groups[1].Value == expectedPublisherId
                && match.Groups[1].Value != GoogleTestPublisherId;
        }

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
            => UseTestAds ? test : production;
    }
}
