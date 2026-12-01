using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Visuals;

namespace XOPlayable.Ads
{
    /// <summary>
    /// Universal Playable & Rewarded Ads Bridge for:
    /// - Google Ads App Campaign Playables (ExitApi.exit)
    /// - YouTube Playables SDK (ytgame.game.firstFrameReady / gameReady / sendScore / onAudioEnabledChange)
    /// - MRAID 2.0 / DAPI / Meta Playable Ads
    /// - In-game simulated Rewarded Video Ad flow for instant playable testing
    /// </summary>
    public class XOPlayableAdsBridge : MonoBehaviour
    {
        public static XOPlayableAdsBridge Instance { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void XOPlayable_InitSDK(string callbackObjectName);

        [DllImport("__Internal")]
        private static extern void XOPlayable_TriggerCTA(string url);

        [DllImport("__Internal")]
        private static extern void XOPlayable_SendScore(int score);

        [DllImport("__Internal")]
        private static extern void XOPlayable_TriggerHaptic(int durationMs);

        [DllImport("__Internal")]
        private static extern float XOPlayable_GetSafeAreaInsetNorm(int edge);

        [DllImport("__Internal")]
        private static extern void XOPlayable_UnlockAudio();
#endif

        [Header("Playable Distribution & CTA Settings")]
        [Tooltip("True for standalone WebGL / YouTube Playables with no external app store listing.")]
        public bool standalonePlayableOnly = true;
        public string googlePlayStoreUrl = "";
        public float simulatedAdDuration = 2.0f;

        [Header("Playable Auto End-Card Settings")]
        [Tooltip("If > 0, automatically highlights the Install CTA after N completed matches.")]
        public int matchesBeforeAutoInstallPrompt = 2;

        public event Action<string, Action, Action> CustomRewardedAdProvider;

        private GameObject _adModalRoot;
        private RectTransform _adChestIconRT;
        private Text _adRewardDescText;
        private Text _adTimerText;
        private Image _adProgressBarFill;
        private Button _adCloseClaimButton;
        private Text _adCloseClaimButtonText;

        private bool _isShowingAd;
        private Action _currentOnRewarded;
        private Action _currentOnSkipped;
        private Coroutine _adCoroutine;

        public bool IsShowingAd => _isShowingAd || _externalAdShowing;
        public RectTransform AdCardRT { get; private set; }

        private bool _externalAdShowing;

        /// <summary>Raised when an ad could not be shown (not ready / no fill). Listener shows a friendly toast.</summary>
        public event Action<string> AdNotice;

        /// <summary>Marks a native full-screen ad (AdMob) as showing so timers, Back button and audio pause correctly.</summary>
        public void SetExternalAdShowing(bool showing)
        {
            _externalAdShowing = showing;
            ApplyHostLifecycleState();
        }

        public int TotalRewardedAdsWatched
        {
            get => PlayerPrefs.GetInt("XO_TotalAdsWatched", 0);
            private set => PlayerPrefs.SetInt("XO_TotalAdsWatched", value);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private const string PlaceholderStoreUrl = "https://play.google.com/store/apps";

        private bool _hasWindowFocus = true;
        private bool _isApplicationPaused;
        private bool _isHostAudioEnabled = true;
        private bool _isHostPaused;
        private bool _isBrowserHidden;
        private bool _wasAudioMuted;

        public event Action OnAudioResumed;

        /// <summary>Returns true when a store-linked ad campaign mistakenly points to the generic Play Store URL or omits its target URL.</summary>
        public bool HasInvalidStoreUrlConfiguration()
        {
            string trimmed = string.IsNullOrWhiteSpace(googlePlayStoreUrl) ? string.Empty : googlePlayStoreUrl.TrimEnd('/');
            if (trimmed == PlaceholderStoreUrl)
                return true;

            return !standalonePlayableOnly && string.IsNullOrEmpty(trimmed);
        }

        private void WarnIfStoreUrlIsPlaceholder()
        {
            string trimmed = string.IsNullOrWhiteSpace(googlePlayStoreUrl) ? string.Empty : googlePlayStoreUrl.TrimEnd('/');
            if (trimmed == PlaceholderStoreUrl)
            {
                Debug.LogWarning("[XO Playable] googlePlayStoreUrl is set to the generic Play Store placeholder. Leave it blank in Standalone Playable mode or set your real store listing URL.");
                return;
            }

            if (!standalonePlayableOnly && string.IsNullOrEmpty(trimmed))
                Debug.LogWarning("[XO Playable] standalonePlayableOnly is false but googlePlayStoreUrl is empty. Set your store listing URL before shipping a Store Ad Demo.");
        }

        private void OnValidate()
        {
            WarnIfStoreUrlIsPlaceholder();
        }

        private void Start()
        {
            WarnIfStoreUrlIsPlaceholder();
            ApplyHostLifecycleState();
#if UNITY_WEBGL && !UNITY_EDITOR
            XOPlayable_InitSDK(gameObject.name);
#endif
        }

        /// <summary>
        /// Mandatory Google Playables & YouTube Playables requirement:
        /// Mute all audio when the browser tab or webview loses focus or is paused.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            _hasWindowFocus = hasFocus;
            ApplyHostLifecycleState();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            _isApplicationPaused = pauseStatus;
            ApplyHostLifecycleState();
        }

        // Called from XOPlayableWebGLBridge.jslib (YouTube Playables ytgame.system.onAudioEnabledChange)
        public void OnExternalAudioStateChanged(int isEnabled)
        {
            _isHostAudioEnabled = (isEnabled != 0);
            ApplyHostLifecycleState();
        }

        // Called from XOPlayableWebGLBridge.jslib (YouTube Playables ytgame.system.onPause / onResume)
        public void OnExternalPauseStateChanged(int isPaused)
        {
            _isHostPaused = (isPaused != 0);
            ApplyHostLifecycleState();
        }

        // Called from XOPlayableWebGLBridge.jslib (DOM visibilitychange / blur / focus / pagehide)
        public void OnBrowserVisibilityChanged(int isHidden)
        {
            _isBrowserHidden = (isHidden != 0);
            ApplyHostLifecycleState();
        }

        // Called from XOPlayableWebGLBridge.jslib after Web AudioContext.resume() resolves
        public void OnAudioContextResumed(string _ = "")
        {
            _hasWindowFocus = true;
            _isBrowserHidden = false;
            _isApplicationPaused = false;
            ApplyHostLifecycleState();
            OnAudioResumed?.Invoke();
        }

        private void ApplyHostLifecycleState()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Do not mute on transient iframe focus loss while the browser tab remains visible.
            bool shouldMute = _isApplicationPaused || !_isHostAudioEnabled || _isHostPaused || _isBrowserHidden;
#else
            bool shouldMute = !_hasWindowFocus || _isApplicationPaused || !_isHostAudioEnabled || _isHostPaused || _isBrowserHidden;
#endif
            AudioListener.pause = shouldMute;
            AudioListener.volume = shouldMute ? 0f : 1f;
            Time.timeScale = (_isHostPaused || _isBrowserHidden) ? 0f : 1f;

            bool unmutedNow = _wasAudioMuted && !shouldMute;
            _wasAudioMuted = shouldMute;
            if (unmutedNow)
            {
                OnAudioResumed?.Invoke();
            }
        }

        /// <summary>Ensures WebGL AudioContext and AudioListener are active and unpaused upon direct user interaction.</summary>
        public void UnlockAudioFromUserGesture()
        {
            if (!_hasWindowFocus || _isBrowserHidden || _isApplicationPaused)
            {
                _hasWindowFocus = true;
                _isBrowserHidden = false;
                _isApplicationPaused = false;
                ApplyHostLifecycleState();
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            XOPlayable_UnlockAudio();
#endif
        }

        public void ReportPlayableScore(int score)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            XOPlayable_SendScore(score);
#else
            Debug.Log($"[Playable SDK] Reported high score to host container: {score}");
#endif
        }

        /// <summary>
        /// Returns normalized safe-area insets (left, right, top, bottom) clamped to [0, 0.15].
        /// Combines WebGL CSS env(safe-area-inset-*) with Unity Screen.safeArea for notches/home bars.
        /// </summary>
        public Vector4 GetSafeAreaInsetsNormalized()
        {
            float left = 0f;
            float right = 0f;
            float top = 0f;
            float bottom = 0f;

            int sw = Screen.width;
            int sh = Screen.height;
            if (sw > 0 && sh > 0)
            {
                Rect sa = Screen.safeArea;
                left = Mathf.Max(0f, sa.x / sw);
                right = Mathf.Max(0f, (sw - (sa.x + sa.width)) / sw);
                bottom = Mathf.Max(0f, sa.y / sh);
                top = Mathf.Max(0f, (sh - (sa.y + sa.height)) / sh);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            left = Mathf.Max(left, XOPlayable_GetSafeAreaInsetNorm(0));
            right = Mathf.Max(right, XOPlayable_GetSafeAreaInsetNorm(1));
            top = Mathf.Max(top, XOPlayable_GetSafeAreaInsetNorm(2));
            bottom = Mathf.Max(bottom, XOPlayable_GetSafeAreaInsetNorm(3));
#endif

            float bannerBottom = XOMobileServices.BannerAndInterstitial != null
                ? XOMobileServices.BannerAndInterstitial.GetBannerBottomInsetNormalized()
                : 0f;
            bottom += Mathf.Clamp(bannerBottom, 0f, 0.12f);

            return new Vector4(
                Mathf.Clamp(left, 0f, 0.15f),
                Mathf.Clamp(right, 0f, 0.15f),
                Mathf.Clamp(top, 0f, 0.15f),
                Mathf.Clamp(bottom, 0f, 0.22f));
        }

        public void TriggerHaptic(int durationMs = 20)
        {
            if (XOMobileServices.Haptics != null)
            {
                XOMobileServices.Haptics.TriggerImpact(durationMs);
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            XOPlayable_TriggerHaptic(durationMs);
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (durationMs >= 35)
                Handheld.Vibrate();
#endif
        }

        public void BuildAdOverlayUI(Transform parentCanvas, Font uiFont)
        {
            if (_adModalRoot != null) return;

            _adModalRoot = new GameObject("RewardedAdOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            _adModalRoot.transform.SetParent(parentCanvas, false);

            RectTransform rootRT = _adModalRoot.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            Image bgImg = _adModalRoot.GetComponent<Image>();
            bgImg.color = new Color(0.05f, 0.08f, 0.16f, 0.74f);

            // Modern Floating-Crest Rewarded Ad Dialog matching all other modals
            Color amberBanner = XOProceduralAssets.Hex("#F59E0B");
            GameObject card = new GameObject("AdCard", typeof(RectTransform));
            card.transform.SetParent(_adModalRoot.transform, false);
            RectTransform cardRT = card.GetComponent<RectTransform>();
            AdCardRT = cardRT;
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.sizeDelta = new Vector2(880f, 580f);

            // 1. Soft ambient drop shadow behind the floating card
            GameObject shadowObj = new GameObject("ModalShadow", typeof(RectTransform), typeof(Image));
            shadowObj.transform.SetParent(card.transform, false);
            RectTransform shRT = shadowObj.GetComponent<RectTransform>();
            shRT.anchorMin = Vector2.zero;
            shRT.anchorMax = Vector2.one;
            shRT.offsetMin = new Vector2(-28f, -36f);
            shRT.offsetMax = new Vector2(28f, 18f);
            Image shImg = shadowObj.GetComponent<Image>();
            shImg.sprite = XOProceduralAssets.ModalShadowSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = Color.white;
            shImg.raycastTarget = false;

            // 2. Silky elevated warm-ivory surface
            GameObject surfaceObj = new GameObject("ModalSurface", typeof(RectTransform), typeof(Image));
            surfaceObj.transform.SetParent(card.transform, false);
            RectTransform surfRT = surfaceObj.GetComponent<RectTransform>();
            surfRT.anchorMin = Vector2.zero;
            surfRT.anchorMax = Vector2.one;
            surfRT.offsetMin = Vector2.zero;
            surfRT.offsetMax = Vector2.zero;
            Image surfImg = surfaceObj.GetComponent<Image>();
            surfImg.sprite = XOProceduralAssets.ModalCardSprite;
            surfImg.type = Image.Type.Sliced;
            surfImg.color = new Color(1.0f, 0.996f, 0.988f, 1.0f);

            // 3. Flush edge-to-edge curved amber top cap
            GameObject plate = new GameObject("HeaderPlate", typeof(RectTransform), typeof(Image));
            plate.transform.SetParent(card.transform, false);
            RectTransform plateRT = plate.GetComponent<RectTransform>();
            plateRT.anchorMin = new Vector2(0f, 1f);
            plateRT.anchorMax = new Vector2(1f, 1f);
            plateRT.pivot = new Vector2(0.5f, 1f);
            plateRT.offsetMin = new Vector2(0f, -142f);
            plateRT.offsetMax = new Vector2(0f, 0f);
            Image plateImg = plate.GetComponent<Image>();
            plateImg.sprite = XOProceduralAssets.ModalHeaderCapSprite;
            plateImg.type = Image.Type.Sliced;
            plateImg.color = amberBanner;
            plateImg.raycastTarget = false;

            // 4. Floating 3D Chest Crest straddling the top edge (animated by XOModalTracker & countdown)
            GameObject crestRoot = new GameObject("HeroCrestBadge", typeof(RectTransform));
            crestRoot.transform.SetParent(card.transform, false);
            RectTransform crestRT = crestRoot.GetComponent<RectTransform>();
            crestRT.anchorMin = new Vector2(0.5f, 1f);
            crestRT.anchorMax = new Vector2(0.5f, 1f);
            crestRT.pivot = new Vector2(0.5f, 0.5f);
            crestRT.anchoredPosition = new Vector2(0f, 2f);
            crestRT.sizeDelta = new Vector2(128f, 128f);

            GameObject crestShadow = new GameObject("CrestShadow", typeof(RectTransform), typeof(Image));
            crestShadow.transform.SetParent(crestRoot.transform, false);
            RectTransform csRT = crestShadow.GetComponent<RectTransform>();
            csRT.anchorMin = Vector2.zero;
            csRT.anchorMax = Vector2.one;
            csRT.offsetMin = new Vector2(-8f, -14f);
            csRT.offsetMax = new Vector2(8f, 4f);
            Image csImg = crestShadow.GetComponent<Image>();
            csImg.sprite = XOProceduralAssets.CircleSprite;
            csImg.color = new Color(0.06f, 0.10f, 0.22f, 0.24f);
            csImg.raycastTarget = false;

            GameObject outerRing = new GameObject("CrestRing", typeof(RectTransform), typeof(Image));
            outerRing.transform.SetParent(crestRoot.transform, false);
            RectTransform orRT = outerRing.GetComponent<RectTransform>();
            orRT.anchorMin = Vector2.zero;
            orRT.anchorMax = Vector2.one;
            orRT.offsetMin = Vector2.zero;
            orRT.offsetMax = Vector2.zero;
            Image orImg = outerRing.GetComponent<Image>();
            orImg.sprite = XOProceduralAssets.CircleSprite;
            orImg.color = Color.white;
            orImg.raycastTarget = false;

            GameObject innerDisc = new GameObject("CrestDisc", typeof(RectTransform), typeof(Image));
            innerDisc.transform.SetParent(crestRoot.transform, false);
            RectTransform idRT = innerDisc.GetComponent<RectTransform>();
            idRT.anchorMin = Vector2.zero;
            idRT.anchorMax = Vector2.one;
            idRT.offsetMin = new Vector2(10f, 10f);
            idRT.offsetMax = new Vector2(-10f, -10f);
            Image idImg = innerDisc.GetComponent<Image>();
            idImg.sprite = XOProceduralAssets.CircleSprite;
            idImg.color = XOProceduralAssets.Hex("#FEF3C7");
            idImg.raycastTarget = false;

            GameObject chestIconObj = new GameObject("RewardChestIcon", typeof(RectTransform), typeof(Image));
            chestIconObj.transform.SetParent(crestRoot.transform, false);
            _adChestIconRT = chestIconObj.GetComponent<RectTransform>();
            _adChestIconRT.anchorMin = new Vector2(0.5f, 0.5f);
            _adChestIconRT.anchorMax = new Vector2(0.5f, 0.5f);
            _adChestIconRT.anchoredPosition = new Vector2(0f, 2f);
            _adChestIconRT.sizeDelta = new Vector2(74f, 74f);
            Image chestImg = chestIconObj.GetComponent<Image>();
            chestImg.sprite = XOProceduralAssets.IconChest;
            chestImg.preserveAspect = true;
            chestImg.raycastTarget = false;

            string badgeLabel = standalonePlayableOnly ? "Bonus Reward" : "Rewarded Video";
            Text badgeTxt = CreateText(plate.transform, badgeLabel, uiFont, 40, FontStyle.Bold, Color.white);
            badgeTxt.resizeTextForBestFit = true;
            badgeTxt.resizeTextMinSize = 25;
            badgeTxt.resizeTextMaxSize = 40;
            badgeTxt.rectTransform.offsetMin = new Vector2(84f, 12f);
            badgeTxt.rectTransform.offsetMax = new Vector2(-84f, -66f);
            Shadow titleShadow = badgeTxt.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.25f, 0.12f, 0.02f, 0.36f);
            titleShadow.effectDistance = new Vector2(0f, -2.5f);

            // Airy Reward Description directly on warm ivory
            _adRewardDescText = CreateText(card.transform, "Reward: +2 Undo Moves", uiFont, 32, FontStyle.Bold, XOProceduralAssets.ColInk);
            _adRewardDescText.resizeTextForBestFit = true;
            _adRewardDescText.resizeTextMinSize = 22;
            _adRewardDescText.resizeTextMaxSize = 32;
            RectTransform descRT = _adRewardDescText.GetComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0f, 1f);
            descRT.anchorMax = new Vector2(1f, 1f);
            descRT.pivot = new Vector2(0.5f, 1f);
            descRT.offsetMin = new Vector2(40f, -274f);
            descRT.offsetMax = new Vector2(-40f, -166f);

            // Sleek modern Progress Bar
            GameObject barBg = new GameObject("ProgressBarBG", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(card.transform, false);
            RectTransform barBgRT = barBg.GetComponent<RectTransform>();
            barBgRT.anchorMin = new Vector2(0f, 1f);
            barBgRT.anchorMax = new Vector2(1f, 1f);
            barBgRT.pivot = new Vector2(0.5f, 1f);
            barBgRT.offsetMin = new Vector2(52f, -330f);
            barBgRT.offsetMax = new Vector2(-52f, -292f);
            Image barBgImg = barBg.GetComponent<Image>();
            barBgImg.sprite = XOProceduralAssets.ModalTraySprite;
            barBgImg.type = Image.Type.Sliced;
            barBgImg.color = XOProceduralAssets.Hex("#E8EEF7");
            barBgImg.raycastTarget = false;

            GameObject barFill = new GameObject("ProgressBarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform barFillRT = barFill.GetComponent<RectTransform>();
            barFillRT.anchorMin = new Vector2(0f, 0f);
            barFillRT.anchorMax = new Vector2(1f, 1f);
            barFillRT.offsetMin = new Vector2(4f, 4f);
            barFillRT.offsetMax = new Vector2(-4f, -4f);
            _adProgressBarFill = barFill.GetComponent<Image>();
            _adProgressBarFill.sprite = XOProceduralAssets.PillSprite;
            _adProgressBarFill.type = Image.Type.Filled;
            _adProgressBarFill.fillMethod = Image.FillMethod.Horizontal;
            _adProgressBarFill.fillAmount = 0f;
            _adProgressBarFill.color = XOProceduralAssets.Hex("#22C55E");
            _adProgressBarFill.raycastTarget = false;

            _adTimerText = CreateText(card.transform, "Unlocking reward... 2.0s", uiFont, 26, FontStyle.Bold, XOProceduralAssets.Hex("#475569"));
            RectTransform timerRT = _adTimerText.GetComponent<RectTransform>();
            timerRT.anchorMin = new Vector2(0f, 1f);
            timerRT.anchorMax = new Vector2(1f, 1f);
            timerRT.pivot = new Vector2(0.5f, 1f);
            timerRT.offsetMin = new Vector2(40f, -384f);
            timerRT.offsetMax = new Vector2(-40f, -342f);

            // Full-width 3D Claim Reward Button
            GameObject claimBtnObj = new GameObject("ClaimRewardBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            claimBtnObj.transform.SetParent(card.transform, false);
            RectTransform claimRT = claimBtnObj.GetComponent<RectTransform>();
            claimRT.anchorMin = new Vector2(0f, 0f);
            claimRT.anchorMax = new Vector2(1f, 0f);
            claimRT.pivot = new Vector2(0.5f, 0f);
            claimRT.offsetMin = new Vector2(32f, 28f);
            claimRT.offsetMax = new Vector2(-32f, 122f);

            Image claimImg = claimBtnObj.GetComponent<Image>();
            claimImg.sprite = XOProceduralAssets.Button3DSprite;
            claimImg.type = Image.Type.Sliced;
            claimImg.color = XOProceduralAssets.ColMint;

            _adCloseClaimButton = claimBtnObj.GetComponent<Button>();
            _adCloseClaimButton.targetGraphic = claimImg;
            _adCloseClaimButton.onClick.AddListener(OnClaimRewardClicked);
            _adCloseClaimButtonText = CreateText(claimBtnObj.transform, "Claim Reward", uiFont, 33, FontStyle.Bold, XOProceduralAssets.ColInk);
            _adCloseClaimButtonText.resizeTextForBestFit = true;
            _adCloseClaimButtonText.resizeTextMinSize = 23;
            _adCloseClaimButtonText.resizeTextMaxSize = 33;

            // Frosted translucent circular Close / Skip button (matches XOUIBuilder.CreateModalCloseCircle)
            GameObject skipBtnObj = new GameObject("SkipAdBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skipBtnObj.transform.SetParent(card.transform, false);
            RectTransform skipRT = skipBtnObj.GetComponent<RectTransform>();
            skipRT.anchorMin = new Vector2(1f, 1f);
            skipRT.anchorMax = new Vector2(1f, 1f);
            skipRT.anchoredPosition = new Vector2(-46f, -48f);
            skipRT.sizeDelta = new Vector2(64f, 64f);
            Image skipImg = skipBtnObj.GetComponent<Image>();
            skipImg.sprite = XOProceduralAssets.CircleSprite;
            skipImg.color = new Color(1f, 1f, 1f, 0.24f);

            Button skipBtn = skipBtnObj.GetComponent<Button>();
            skipBtn.targetGraphic = skipImg;
            skipBtn.onClick.AddListener(OnSkipAdClicked);
            Text skipTxt = CreateText(skipBtnObj.transform, "×", uiFont, 42, FontStyle.Bold, Color.white);
            skipTxt.rectTransform.offsetMin = new Vector2(0f, 2f);
            Shadow skipShadow = skipTxt.gameObject.AddComponent<Shadow>();
            skipShadow.effectColor = new Color(0.25f, 0.12f, 0.02f, 0.32f);
            skipShadow.effectDistance = new Vector2(0f, -2f);

            _adModalRoot.SetActive(false);
        }

        public void ShowRewardedAd(string rewardTitle, Action onRewarded, Action onSkipped = null)
        {
            if (IsShowingAd) return;

            if (XOMobileServices.Rewarded != null)
            {
                bool started = XOMobileServices.Rewarded.TryShow(() =>
                {
                    TotalRewardedAdsWatched++;
                    onRewarded?.Invoke();
                }, onSkipped);
                if (!started)
                {
                    AdNotice?.Invoke("Ad is not ready yet. Please try again in a moment.");
                    onSkipped?.Invoke();
                }
                return;
            }

            if (CustomRewardedAdProvider != null)
            {
                CustomRewardedAdProvider.Invoke(rewardTitle, () =>
                {
                    TotalRewardedAdsWatched++;
                    onRewarded?.Invoke();
                }, onSkipped);
                return;
            }

            if (_adModalRoot == null)
            {
                TotalRewardedAdsWatched++;
                onRewarded?.Invoke();
                return;
            }

            _isShowingAd = true;
            _currentOnRewarded = onRewarded;
            _currentOnSkipped = onSkipped;

            _adRewardDescText.text = rewardTitle;
            _adModalRoot.transform.SetAsLastSibling();
            _adModalRoot.SetActive(true);

            if (_adCoroutine != null) StopCoroutine(_adCoroutine);
            _adCoroutine = StartCoroutine(SimulateRewardedVideoRoutine());
        }

        private IEnumerator SimulateRewardedVideoRoutine()
        {
            _adCloseClaimButton.interactable = false;
            _adCloseClaimButton.GetComponent<Image>().color = XOProceduralAssets.ColTileEdge;
            _adCloseClaimButtonText.color = XOProceduralAssets.ColMuted;
            _adCloseClaimButtonText.text = "Unlocking Reward...";

            float elapsed = 0f;
            while (elapsed < simulatedAdDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / simulatedAdDuration);
                _adProgressBarFill.fillAmount = progress;

                if (_adChestIconRT != null)
                {
                    float wiggle = Mathf.Sin(elapsed * 14f) * (5f + 6f * progress);
                    float pulse = 1f + Mathf.Abs(Mathf.Sin(elapsed * 7f)) * (0.06f + 0.08f * progress);
                    _adChestIconRT.localRotation = Quaternion.Euler(0f, 0f, wiggle);
                    _adChestIconRT.localScale = new Vector3(pulse, pulse, 1f);
                }

                float remain = Mathf.Max(0f, simulatedAdDuration - elapsed);
                _adTimerText.text = $"Reward unlocks in {remain:0.0}s...";
                yield return null;
            }

            if (_adChestIconRT != null)
            {
                _adChestIconRT.localRotation = Quaternion.identity;
                _adChestIconRT.localScale = new Vector3(1.18f, 1.18f, 1f);
            }
            _adProgressBarFill.fillAmount = 1f;
            _adTimerText.text = "Reward unlocked!";
            _adCloseClaimButton.interactable = true;
            _adCloseClaimButton.GetComponent<Image>().color = XOProceduralAssets.ColMint;
            _adCloseClaimButtonText.color = XOProceduralAssets.ColInk;
            _adCloseClaimButtonText.text = "Claim Reward";

            yield return new WaitForSecondsRealtime(0.30f);
            if (_adChestIconRT != null) _adChestIconRT.localScale = Vector3.one;
            if (_isShowingAd)
            {
                OnClaimRewardClicked();
            }
        }

        private void OnClaimRewardClicked()
        {
            if (!_isShowingAd) return;
            _isShowingAd = false;

            if (_adCoroutine != null) StopCoroutine(_adCoroutine);
            _adModalRoot.SetActive(false);

            TotalRewardedAdsWatched++;
            Action cb = _currentOnRewarded;
            _currentOnRewarded = null;
            _currentOnSkipped = null;
            cb?.Invoke();
        }

        private void OnSkipAdClicked()
        {
            if (!_isShowingAd) return;
            _isShowingAd = false;

            if (_adCoroutine != null) StopCoroutine(_adCoroutine);
            _adModalRoot.SetActive(false);

            Action skipCb = _currentOnSkipped;
            _currentOnRewarded = null;
            _currentOnSkipped = null;
            skipCb?.Invoke();
        }

        public void TriggerInstallCTA()
        {
            string url = string.IsNullOrWhiteSpace(googlePlayStoreUrl) ? string.Empty : googlePlayStoreUrl.Trim();
            Debug.Log("[Playable CTA] Triggering Exit / CTA: " + (string.IsNullOrEmpty(url) ? "(host container / standalone playable)" : url));
#if UNITY_WEBGL && !UNITY_EDITOR
            XOPlayable_TriggerCTA(url);
#else
            if (!string.IsNullOrEmpty(url) && !standalonePlayableOnly)
                Application.OpenURL(url);
#endif
        }

        private static Text CreateText(Transform parent, string content, Font font, int size, FontStyle style, Color color)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style == FontStyle.Bold ? FontStyle.Normal : (style == FontStyle.BoldAndItalic ? FontStyle.Italic : style);
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }
    }
}
