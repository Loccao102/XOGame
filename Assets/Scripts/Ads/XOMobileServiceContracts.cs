using System;

namespace XOPlayable.Ads
{
    /// <summary>Platform-neutral tactile impact feedback contract populated by XOPlayable.Mobile on Android/iOS.</summary>
    public interface IXOHapticsProvider
    {
        void TriggerImpact(int durationMs);
    }

    /// <summary>Banner &amp; interstitial ad contract implemented by mobile ad mediation in XOPlayable.Mobile.</summary>
    public interface IXOBannerAndInterstitialProvider
    {
        void ShowBanner();
        void HideBanner();
        float GetBannerBottomInsetNormalized();
        void TryShowInterstitial(string placement, Action onClosed);
    }

    /// <summary>Rewarded video contract implemented by Google AdMob in XOPlayable.Mobile.</summary>
    public interface IXORewardedProvider
    {
        bool IsReady { get; }
        /// <summary>Shows a rewarded ad. Returns false (and starts loading) when no ad is ready.</summary>
        bool TryShow(Action onRewarded, Action onSkipped);
    }

    /// <summary>In-app purchase contract implemented by Unity IAP in XOPlayable.Mobile.</summary>
    public interface IXOIapProvider
    {
        bool IsRemoveAdsOwned { get; }
        string GetLocalizedPrice(string productId, string fallback);
        void Purchase(string productId, Action<bool> onComplete);
        void RestorePurchases(Action<bool> onComplete);
    }

    /// <summary>Lightweight telemetry contract implemented by Firebase Analytics in XOPlayable.Mobile.</summary>
    public interface IXOAnalyticsProvider
    {
        void LogEvent(string eventName, string paramKey = null, string paramVal = null);
    }

    /// <summary>Consent &amp; privacy options contract (Google UMP / iOS ATT) implemented in XOPlayable.Mobile.</summary>
    public interface IXOPrivacyProvider
    {
        bool CanRequestAds { get; }
        void ShowPrivacyOptions(Action onComplete);
    }

    /// <summary>
    /// Static service locator isolating mobile SDK implementations from WebGL builds so WebGL payload stays under 5 MB.
    /// </summary>
    public static class XOMobileServices
    {
        public static IXOHapticsProvider Haptics { get; set; }
        public static IXOBannerAndInterstitialProvider BannerAndInterstitial { get; set; }
        public static IXORewardedProvider Rewarded { get; set; }
        /// <summary>True when the player owns Remove Ads (banner and interstitial are suppressed, rewarded stays).</summary>
        public static bool AdsRemoved { get; set; }
        public static IXOIapProvider Iap { get; set; }
        public static IXOAnalyticsProvider Analytics { get; set; }
        public static IXOPrivacyProvider Privacy { get; set; }
    }
}
