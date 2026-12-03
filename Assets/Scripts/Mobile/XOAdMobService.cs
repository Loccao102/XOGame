#if XO_ADMOB && (UNITY_ANDROID || UNITY_IOS)
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using XOPlayable.Ads;

namespace XOPlayable.Mobile
{
    /// <summary>
    /// Google AdMob integration for Android and iOS: UMP consent, anchored adaptive banner,
    /// post-match interstitial (paced) and rewarded video. Lives in XOPlayable.Mobile so WebGL never contains it.
    /// Uses Google's public test units while XOAdMobConfig.UseTestAds is true.
    /// </summary>
    public sealed class XOAdMobService : MonoBehaviour, IXOBannerAndInterstitialProvider, IXORewardedProvider, IXOPrivacyProvider
    {
        private const float RetrySeconds = 25f;

        private static XOAdMobService _instance;

        private bool _consentFlowStarted;
        private bool _sdkInitStarted;
        private bool _sdkReady;

        private BannerView _banner;
        private bool _bannerWanted;
        private bool _bannerLoaded;
        private float _bannerHeightPx;
        private float _bannerRetryAt = -1f;

        private InterstitialAd _interstitial;
        private bool _interstitialLoading;
        private float _interstitialRetryAt = -1f;
        private int _matchesSinceStart;
        private int _matchesSinceLastInterstitial;
        private float _lastInterstitialTime;
        private Action _interstitialOnClosed;

        private RewardedAd _rewarded;
        private bool _rewardedLoading;
        private float _rewardedRetryAt = -1f;
        private bool _rewardEarned;
        private Action _rewardedOnRewarded;
        private Action _rewardedOnSkipped;

        public static void Create()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("XOAdMobService");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<XOAdMobService>();
            XOMobileServices.BannerAndInterstitial = _instance;
            XOMobileServices.Rewarded = _instance;
            XOMobileServices.Privacy = _instance;
        }

        private void Awake()
        {
            MobileAdsEventExecutor.Initialize();
        }

        private void Start()
        {
            _lastInterstitialTime = Time.realtimeSinceStartup;
            StartConsentFlow();
        }

        private void Update()
        {
            if (!_sdkReady) return;
            float now = Time.unscaledTime;

            if (XOAdMobConfig.EnableBannerAds && _bannerRetryAt > 0f && now >= _bannerRetryAt)
            {
                _bannerRetryAt = -1f;
                DestroyBanner();
                if (_bannerWanted) CreateBanner();
            }
            if (_interstitialRetryAt > 0f && now >= _interstitialRetryAt)
            {
                _interstitialRetryAt = -1f;
                LoadInterstitial();
            }
            if (_rewardedRetryAt > 0f && now >= _rewardedRetryAt)
            {
                _rewardedRetryAt = -1f;
                LoadRewarded();
            }
        }

        // ------------------------------------------------------------------ Consent (UMP) + SDK init

        private void StartConsentFlow()
        {
            if (_consentFlowStarted) return;
            _consentFlowStarted = true;

            try
            {
                var parameters = new ConsentRequestParameters();
                ConsentInformation.Update(parameters, updateError =>
                {
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (updateError != null)
                            Debug.LogWarning("[XO AdMob] UMP update: " + updateError.Message);

                        try
                        {
                            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                            {
                                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                                {
                                    if (formError != null)
                                        Debug.LogWarning("[XO AdMob] UMP form: " + formError.Message);
                                    TryInitializeSdk(allowTestFallback: true);
                                });
                            });
                        }
                        catch (Exception formEx)
                        {
                            Debug.LogWarning("[XO AdMob] UMP form exception: " + formEx.Message);
                            TryInitializeSdk(allowTestFallback: true);
                        }
                    });
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[XO AdMob] Consent flow failed, falling back: " + ex.Message);
                TryInitializeSdk(allowTestFallback: true);
            }

            // Returning users (or test builds) can initialize immediately if consent is already granted.
            if (SafeCanRequestAds()) TryInitializeSdk(allowTestFallback: false);
        }

        private static bool SafeCanRequestAds()
        {
            try { return ConsentInformation.CanRequestAds(); }
            catch { return false; }
        }

        private void TryInitializeSdk(bool allowTestFallback)
        {
            if (_sdkInitStarted) return;
            if (!SafeCanRequestAds() && !(allowTestFallback && XOAdMobConfig.UseTestAds)) return;
            _sdkInitStarted = true;

            MobileAds.Initialize(_ =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _sdkReady = true;
                    LoadInterstitial();
                    LoadRewarded();
                    if (XOAdMobConfig.EnableBannerAds && _bannerWanted) CreateBanner();
                    Debug.Log("[XO AdMob] SDK ready (testAds=" + XOAdMobConfig.UseTestAds + ", banner=" + XOAdMobConfig.EnableBannerAds + ")");
                });
            });
        }

        // ------------------------------------------------------------------ Banner

        public void ShowBanner()
        {
            if (!XOAdMobConfig.EnableBannerAds)
            {
                HideBanner();
                return;
            }
            _bannerWanted = true;
            if (!_sdkReady || XOMobileServices.AdsRemoved) return;
            if (_banner == null) CreateBanner();
            else _banner.Show();
        }

        public void HideBanner()
        {
            _bannerWanted = false;
            if (_banner != null) _banner.Hide();
        }

        public float GetBannerBottomInsetNormalized()
        {
            if (!XOAdMobConfig.EnableBannerAds || !_bannerWanted || !_bannerLoaded || _banner == null || XOMobileServices.AdsRemoved) return 0f;
            int h = Screen.height;
            return h > 0 ? Mathf.Clamp01(_bannerHeightPx / h) : 0f;
        }

        private void CreateBanner()
        {
            if (!XOAdMobConfig.EnableBannerAds || _banner != null || XOMobileServices.AdsRemoved) return;

            AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _banner = new BannerView(XOAdMobConfig.BannerUnitId, size, AdPosition.Bottom);
            _bannerLoaded = false;
            _bannerHeightPx = 0f;

            _banner.OnBannerAdLoaded += () =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _bannerLoaded = true;
                    _bannerHeightPx = _banner != null ? _banner.GetHeightInPixels() : 0f;
                    if (!_bannerWanted && _banner != null) _banner.Hide();
                });
            };
            _banner.OnBannerAdLoadFailed += error =>
            {
                string msg = error != null ? error.GetMessage() : "unknown";
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _bannerLoaded = false;
                    _bannerHeightPx = 0f;
                    _bannerRetryAt = Time.unscaledTime + RetrySeconds;
                    Debug.LogWarning("[XO AdMob] Banner failed: " + msg);
                });
            };

            _banner.LoadAd(new AdRequest());
            if (!_bannerWanted) _banner.Hide();
        }

        private void DestroyBanner()
        {
            if (_banner != null)
            {
                _banner.Destroy();
                _banner = null;
            }
            _bannerLoaded = false;
            _bannerHeightPx = 0f;
        }

        // ------------------------------------------------------------------ Interstitial

        public void TryShowInterstitial(string placement, Action onClosed)
        {
            _matchesSinceStart++;
            _matchesSinceLastInterstitial++;

            bool pacingOk = _matchesSinceStart >= XOAdMobConfig.InterstitialFirstAfterMatches
                && _matchesSinceLastInterstitial >= XOAdMobConfig.InterstitialEveryMatches
                && Time.realtimeSinceStartup - _lastInterstitialTime >= XOAdMobConfig.InterstitialMinSeconds;

            if (!pacingOk || XOMobileServices.AdsRemoved || !_sdkReady)
            {
                onClosed?.Invoke();
                return;
            }

            if (_interstitial == null || !_interstitial.CanShowAd())
            {
                LoadInterstitial();
                onClosed?.Invoke();
                return;
            }

            _interstitialOnClosed = onClosed;
            _matchesSinceLastInterstitial = 0;
            _lastInterstitialTime = Time.realtimeSinceStartup;
            XOPlayableAdsBridge.Instance?.SetExternalAdShowing(true);
            _interstitial.Show();
        }

        private void LoadInterstitial()
        {
            if (!_sdkReady || _interstitialLoading) return;
            _interstitialLoading = true;

            if (_interstitial != null)
            {
                _interstitial.Destroy();
                _interstitial = null;
            }

            InterstitialAd.Load(XOAdMobConfig.InterstitialUnitId, new AdRequest(), (ad, error) =>
            {
                string msg = error != null ? error.GetMessage() : "null ad";
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _interstitialLoading = false;
                    if (error != null || ad == null)
                    {
                        _interstitialRetryAt = Time.unscaledTime + RetrySeconds;
                        Debug.LogWarning("[XO AdMob] Interstitial load failed: " + msg);
                        return;
                    }

                    _interstitial = ad;
                    ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(FinishInterstitial);
                    ad.OnAdFullScreenContentFailed += _ => MobileAdsEventExecutor.ExecuteInUpdate(FinishInterstitial);
                });
            });
        }

        private void FinishInterstitial()
        {
            XOPlayableAdsBridge.Instance?.SetExternalAdShowing(false);
            Action cb = _interstitialOnClosed;
            _interstitialOnClosed = null;
            LoadInterstitial();
            cb?.Invoke();
        }

        // ------------------------------------------------------------------ Rewarded

        public bool IsReady => _sdkReady && _rewarded != null && _rewarded.CanShowAd();

        public bool TryShow(Action onRewarded, Action onSkipped)
        {
            if (!IsReady)
            {
                LoadRewarded();
                return false;
            }

            _rewardEarned = false;
            _rewardedOnRewarded = onRewarded;
            _rewardedOnSkipped = onSkipped;
            XOPlayableAdsBridge.Instance?.SetExternalAdShowing(true);
            _rewarded.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => _rewardEarned = true));
            return true;
        }

        private void LoadRewarded()
        {
            if (!_sdkReady || _rewardedLoading) return;
            _rewardedLoading = true;

            if (_rewarded != null)
            {
                _rewarded.Destroy();
                _rewarded = null;
            }

            RewardedAd.Load(XOAdMobConfig.RewardedUnitId, new AdRequest(), (ad, error) =>
            {
                string msg = error != null ? error.GetMessage() : "null ad";
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _rewardedLoading = false;
                    if (error != null || ad == null)
                    {
                        _rewardedRetryAt = Time.unscaledTime + RetrySeconds;
                        Debug.LogWarning("[XO AdMob] Rewarded load failed: " + msg);
                        return;
                    }

                    _rewarded = ad;
                    ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(FinishRewarded);
                    ad.OnAdFullScreenContentFailed += _ => MobileAdsEventExecutor.ExecuteInUpdate(FinishRewarded);
                });
            });
        }

        private void FinishRewarded()
        {
            XOPlayableAdsBridge.Instance?.SetExternalAdShowing(false);
            Action onRewarded = _rewardedOnRewarded;
            Action onSkipped = _rewardedOnSkipped;
            bool earned = _rewardEarned;
            _rewardedOnRewarded = null;
            _rewardedOnSkipped = null;
            _rewardEarned = false;
            LoadRewarded();

            if (earned) StartCoroutine(InvokeAfterResumeFrame(onRewarded));
            else StartCoroutine(InvokeAfterResumeFrame(onSkipped));
        }

        private System.Collections.IEnumerator InvokeAfterResumeFrame(Action cb)
        {
            if (cb == null) yield break;
            yield return null;
            cb.Invoke();
        }

        // ------------------------------------------------------------------ Privacy options (UMP)

        public bool CanRequestAds => SafeCanRequestAds();

        public void ShowPrivacyOptions(Action onComplete)
        {
            try
            {
                ConsentForm.ShowPrivacyOptionsForm(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => onComplete?.Invoke()));
            }
            catch
            {
                onComplete?.Invoke();
            }
        }
    }
}
#endif
