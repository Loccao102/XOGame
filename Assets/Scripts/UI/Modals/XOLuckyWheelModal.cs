using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Royal Toybox Daily Rewards &amp; Spinning Lucky Wheel modal:
    /// - Top: Compact, crisp 7-Day Login Streak rail (D1..D6 + Golden Crown D7) &amp; Claim pill
    /// - Center: True rotating 6-slice circular 3D Golden-Bulb Prize Wheel with wobbling ruby pointer &amp; SPIN hub
    /// - Bottom: Prize callout pill + giant emerald Spin CTA button
    /// Fully anchor-driven so it scales cleanly on every mobile &amp; desktop screen without empty space or clipping.
    /// </summary>
    public sealed class XOLuckyWheelModal
    {
        private struct WheelPrizeSlot
        {
            public string title;
            public string shortWheelLabel;
            public string subtitle;
            public Sprite icon;
            public int coins;
            public string itemType;
            public int itemCount;
        }

        private readonly MonoBehaviour _coroutineHost;
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action _onEconomyUpdated;
        private readonly Func<bool> _isHapticsEnabled;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private Button _claimLoginBtn;
        private Text _claimLoginBtnText;
        private XOPulseAnim _claimLoginPulse;
        private readonly List<(Image bg, Text dayTxt, Text rewardTxt)> _loginDayCards = new List<(Image, Text, Text)>();

        private RectTransform _wheelDiscRT;
        private RectTransform _wheelPointerRT;
        private Image _wheelRimImg;
        private Button _wheelHubBtn;
        private readonly List<RectTransform> _slicePrizeRTs = new List<RectTransform>();
        private Text _wheelStatusText;
        private Image _wheelStatusBg;
        private Button _wheelSpinActionBtn;
        private Text _wheelSpinActionBtnText;
        private XOPulseAnim _wheelSpinPulse;
        private float _currentWheelAngle;
        private bool _isWheelSpinning;

        public XOLuckyWheelModal(
            MonoBehaviour coroutineHost,
            Font font,
            XOGameStateStore store,
            Action<string> playSfx,
            Action onEconomyUpdated,
            Func<bool> isHapticsEnabled)
        {
            _coroutineHost = coroutineHost;
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _onEconomyUpdated = onEconomyUpdated;
            _isHapticsEnabled = isHapticsEnabled;
        }

        private static WheelPrizeSlot[] GetWheelPrizes()
        {
            return new[]
            {
                new WheelPrizeSlot { title = "+15 Coins",        shortWheelLabel = "+15",  subtitle = "Coin Pouch",     icon = XOProceduralAssets.IconCoin,  coins = 15,  itemType = "",        itemCount = 0 },
                new WheelPrizeSlot { title = "+1 Hint",          shortWheelLabel = "+1",   subtitle = "Tactical Radar", icon = XOProceduralAssets.IconHint,  coins = 5,   itemType = "Hint",    itemCount = 1 },
                new WheelPrizeSlot { title = "+1 Bomb",          shortWheelLabel = "+1",   subtitle = "Board Blaster",  icon = XOProceduralAssets.IconBomb,  coins = 5,   itemType = "Bomb",    itemCount = 1 },
                new WheelPrizeSlot { title = "+30 Coins",        shortWheelLabel = "+30",  subtitle = "Rich Chest",     icon = XOProceduralAssets.IconChest, coins = 30,  itemType = "",        itemCount = 0 },
                new WheelPrizeSlot { title = "Swap & Freeze",    shortWheelLabel = "Combo",subtitle = "Power Duo",      icon = XOProceduralAssets.IconSwap,  coins = 10,  itemType = "Combo",   itemCount = 1 },
                new WheelPrizeSlot { title = "Jackpot +100!",    shortWheelLabel = "+100", subtitle = "+100c & All",    icon = XOProceduralAssets.IconCrown, coins = 100, itemType = "Jackpot", itemCount = 1 }
            };
        }

        private void CloseModal()
        {
            if (_isWheelSpinning) return;
            _playSfx?.Invoke("click");
            if (RootObj != null) RootObj.SetActive(false);
        }

        /// <summary>Builds the Royal Toybox Daily Streak + Circular Spinning Prize Wheel modal.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("LuckyWheelModal", canvasTransform, out RectTransform rt, CloseModal);
            CardRT = rt;
            rt.sizeDelta = new Vector2(940f, 1180f);

            XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconLuckyWheel, "Daily Rewards & Spin", 36, CloseModal, XOUIColors.Violet600);

            BuildLoginStreakSection(rt);
            BuildCircularWheelSection(rt);

            RootObj.SetActive(false);
        }

        private void BuildLoginStreakSection(RectTransform rt)
        {
            // Recessed creamy top tray holding BIG mobile-readable 7-day check-in chips + full-width Claim button.
            GameObject streakBox = XOUIBuilder.CreateUIObject("LoginStreakBox", rt);
            RectTransform boxRT = streakBox.GetComponent<RectTransform>();
            boxRT.anchorMin = new Vector2(0f, 1f);
            boxRT.anchorMax = new Vector2(1f, 1f);
            boxRT.pivot = new Vector2(0.5f, 1f);
            boxRT.offsetMin = new Vector2(24f, -356f);
            boxRT.offsetMax = new Vector2(-24f, -114f);

            Image boxBg = streakBox.AddComponent<Image>();
            boxBg.sprite = XOProceduralAssets.ModalTraySprite;
            boxBg.type = Image.Type.Sliced;
            boxBg.color = new Color(0.953f, 0.942f, 0.992f, 1f);
            boxBg.raycastTarget = false;

            Text streakHeader = XOUIBuilder.CreateText(boxRT, _font, "7-Day Login Streak", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            streakHeader.color = XOUIColors.Violet800;
            streakHeader.rectTransform.offsetMin = new Vector2(12f, 198f);
            streakHeader.rectTransform.offsetMax = new Vector2(-12f, -6f);

            GameObject rowObj = XOUIBuilder.CreateUIObject("LoginDaysRow", boxRT);
            RectTransform rowRT = rowObj.GetComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0f, 1f);
            rowRT.anchorMax = new Vector2(1f, 1f);
            rowRT.pivot = new Vector2(0.5f, 1f);
            rowRT.offsetMin = new Vector2(12f, -162f);
            rowRT.offsetMax = new Vector2(-12f, -46f);

            HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _loginDayCards.Clear();
            var schedule = XOProgressionSystem.DailyLoginRewards;
            for (int i = 0; i < schedule.Length; i++)
            {
                var d = schedule[i];
                GameObject dayCard = XOUIBuilder.CreateUIObject($"LoginDay_{d.day}", rowRT);
                Image cardBg = dayCard.AddComponent<Image>();
                cardBg.sprite = XOProceduralAssets.Button3DSprite;
                cardBg.type = Image.Type.Sliced;

                Button cardBtn = dayCard.AddComponent<Button>();
                cardBtn.targetGraphic = cardBg;
                cardBtn.onClick.AddListener(OnClaimLoginClicked);

                RectTransform dRT = dayCard.GetComponent<RectTransform>();
                Text dayTxt = XOUIBuilder.CreateText(dRT, _font, $"D{d.day}", 26, FontStyle.Bold, TextAnchor.MiddleCenter);
                dayTxt.resizeTextForBestFit = true;
                dayTxt.resizeTextMinSize = 16;
                dayTxt.resizeTextMaxSize = 26;
                dayTxt.rectTransform.offsetMin = new Vector2(4f, 84f);
                dayTxt.rectTransform.offsetMax = new Vector2(-4f, -4f);

                Sprite ico = (d.day == 7) ? XOProceduralAssets.IconCrown
                    : (d.bombs > 0) ? XOProceduralAssets.IconBomb
                    : (d.undos > 0) ? XOProceduralAssets.IconUndo
                    : (d.hints > 0) ? XOProceduralAssets.IconHint
                    : XOProceduralAssets.IconCoin;
                XOUIBuilder.CreateIconImage(dRT, ico, new Vector2(0.5f, 0.51f), Vector2.zero, new Vector2(38f, 38f));

                Text rwdTxt = XOUIBuilder.CreateText(dRT, _font, d.shortLabel, 23, FontStyle.Bold, TextAnchor.MiddleCenter);
                rwdTxt.resizeTextForBestFit = true;
                rwdTxt.resizeTextMinSize = 15;
                rwdTxt.resizeTextMaxSize = 23;
                rwdTxt.rectTransform.offsetMin = new Vector2(3f, 6f);
                rwdTxt.rectTransform.offsetMax = new Vector2(-3f, -82f);

                _loginDayCards.Add((cardBg, dayTxt, rwdTxt));
            }

            _claimLoginBtn = XOUIBuilder.CreateModernIconButton(boxRT, _font, XOProceduralAssets.IconChest, "Claim Day 1 Gift", new Vector2(920f, 66f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 30);
            _claimLoginBtnText = _claimLoginBtn.GetComponentInChildren<Text>();
            _claimLoginPulse = XOUIBuilder.AttachButtonIconPulse(_claimLoginBtn, 6f);
            RectTransform cRT = _claimLoginBtn.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f);
            cRT.anchorMax = new Vector2(1f, 0f);
            cRT.pivot = new Vector2(0.5f, 0f);
            cRT.offsetMin = new Vector2(12f, 10f);
            cRT.offsetMax = new Vector2(-12f, 76f);
            _claimLoginBtn.onClick.AddListener(OnClaimLoginClicked);
        }

        private void BuildCircularWheelSection(RectTransform rt)
        {
            // HUGE center stage for the circular golden prize wheel!
            GameObject stageObj = XOUIBuilder.CreateUIObject("WheelStage", rt);
            RectTransform stageRT = stageObj.GetComponent<RectTransform>();
            stageRT.anchorMin = Vector2.zero;
            stageRT.anchorMax = Vector2.one;
            stageRT.offsetMin = new Vector2(28f, 206f);
            stageRT.offsetMax = new Vector2(-28f, -366f);

            // Soft circular lavender aura behind the golden wheel
            GameObject wheelSquare = XOUIBuilder.CreateUIObject("WheelPivot", stageRT);
            RectTransform wheelRT = wheelSquare.GetComponent<RectTransform>();
            AspectRatioFitter fitter = wheelSquare.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;

            // Subtle drop shadow underneath wheel
            GameObject shadowObj = XOUIBuilder.CreateUIObject("WheelShadow", wheelRT);
            RectTransform shRT = shadowObj.GetComponent<RectTransform>();
            shRT.anchorMin = new Vector2(0.05f, 0.01f);
            shRT.anchorMax = new Vector2(0.95f, 0.91f);
            shRT.offsetMin = Vector2.zero;
            shRT.offsetMax = Vector2.zero;
            Image shImg = shadowObj.AddComponent<Image>();
            shImg.sprite = XOProceduralAssets.CircleSprite;
            shImg.color = new Color(0.14f, 0.10f, 0.28f, 0.22f);
            shImg.raycastTarget = false;

            // Rotating 6-slice prize disc
            GameObject discObj = XOUIBuilder.CreateUIObject("WheelDisc", wheelRT);
            _wheelDiscRT = discObj.GetComponent<RectTransform>();
            _wheelDiscRT.anchorMin = new Vector2(0.03f, 0.03f);
            _wheelDiscRT.anchorMax = new Vector2(0.97f, 0.97f);
            _wheelDiscRT.offsetMin = Vector2.zero;
            _wheelDiscRT.offsetMax = Vector2.zero;
            Image discImg = discObj.AddComponent<Image>();
            discImg.sprite = XOProceduralAssets.WheelDiscSprite;
            discImg.preserveAspect = true;
            discImg.raycastTarget = false;

            // Place the 6 prize sticker icons + bold labels radially inside the rotating disc using normalized anchors
            _slicePrizeRTs.Clear();
            WheelPrizeSlot[] prizes = GetWheelPrizes();
            for (int i = 0; i < prizes.Length; i++)
            {
                WheelPrizeSlot p = prizes[i];
                // Slice i is centered at angle i*60 deg clockwise from 12 o'clock.
                float cwRad = (i * 60f) * Mathf.Deg2Rad;
                float rNorm = 0.285f;
                float cx = 0.5f + Mathf.Sin(cwRad) * rNorm;
                float cy = 0.5f + Mathf.Cos(cwRad) * rNorm;

                GameObject slotHolder = XOUIBuilder.CreateUIObject($"WheelSlice_{i}", _wheelDiscRT);
                RectTransform slotRT = slotHolder.GetComponent<RectTransform>();
                slotRT.anchorMin = new Vector2(cx - 0.125f, cy - 0.125f);
                slotRT.anchorMax = new Vector2(cx + 0.125f, cy + 0.125f);
                slotRT.offsetMin = Vector2.zero;
                slotRT.offsetMax = Vector2.zero;
                // Rotate outward so each prize faces the outer rim naturally like a real carnival wheel!
                slotRT.localRotation = Quaternion.Euler(0f, 0f, -i * 60f);
                _slicePrizeRTs.Add(slotRT);

                // Prize 3D sticker icon (upper portion of slice)
                GameObject icoObj = XOUIBuilder.CreateUIObject("SliceIcon", slotRT);
                RectTransform icoRT = icoObj.GetComponent<RectTransform>();
                icoRT.anchorMin = new Vector2(0.14f, 0.34f);
                icoRT.anchorMax = new Vector2(0.86f, 1.00f);
                icoRT.offsetMin = Vector2.zero;
                icoRT.offsetMax = Vector2.zero;
                Image icoImg = icoObj.AddComponent<Image>();
                icoImg.sprite = p.icon;
                icoImg.preserveAspect = true;
                icoImg.raycastTarget = false;

                // Bold outlined prize value label (lower portion of slice, toward hub)
                Text lbl = XOUIBuilder.CreateText(slotRT, _font, p.shortWheelLabel, 38, FontStyle.Bold, TextAnchor.MiddleCenter);
                lbl.color = Color.white;
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 15;
                lbl.resizeTextMaxSize = 40;
                lbl.rectTransform.anchorMin = new Vector2(0f, 0.00f);
                lbl.rectTransform.anchorMax = new Vector2(1f, 0.36f);
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = Vector2.zero;
                Shadow lblOut = lbl.gameObject.AddComponent<Shadow>();
                lblOut.effectColor = new Color(0.14f, 0.10f, 0.22f, 0.55f);
                lblOut.effectDistance = new Vector2(0f, -2f);
            }

            // Static sculpted golden bezel studded with 18 warm fairy bulbs
            GameObject rimObj = XOUIBuilder.CreateUIObject("WheelRim", wheelRT);
            RectTransform rimRT = rimObj.GetComponent<RectTransform>();
            rimRT.anchorMin = new Vector2(0.02f, 0.02f);
            rimRT.anchorMax = new Vector2(0.98f, 0.98f);
            rimRT.offsetMin = Vector2.zero;
            rimRT.offsetMax = Vector2.zero;
            _wheelRimImg = rimObj.AddComponent<Image>();
            _wheelRimImg.sprite = XOProceduralAssets.WheelRimSprite;
            _wheelRimImg.preserveAspect = true;
            _wheelRimImg.raycastTarget = false;

            // Center glossy golden SPIN hub button (tap hub OR bottom CTA to spin!)
            GameObject hubObj = XOUIBuilder.CreateUIObject("WheelHub", wheelRT);
            RectTransform hubRT = hubObj.GetComponent<RectTransform>();
            hubRT.anchorMin = new Vector2(0.37f, 0.37f);
            hubRT.anchorMax = new Vector2(0.63f, 0.63f);
            hubRT.offsetMin = Vector2.zero;
            hubRT.offsetMax = Vector2.zero;
            Image hubImg = hubObj.AddComponent<Image>();
            hubImg.sprite = XOProceduralAssets.WheelHubSprite;
            hubImg.preserveAspect = true;
            _wheelHubBtn = hubObj.AddComponent<Button>();
            _wheelHubBtn.targetGraphic = hubImg;
            hubObj.AddComponent<XOButtonFeedback>();
            _wheelHubBtn.onClick.AddListener(OnSpinClicked);

            Text hubTxt = XOUIBuilder.CreateText(hubRT, _font, "SPIN", 42, FontStyle.Bold, TextAnchor.MiddleCenter);
            hubTxt.color = Color.white;
            hubTxt.resizeTextForBestFit = true;
            hubTxt.resizeTextMinSize = 24;
            hubTxt.resizeTextMaxSize = 44;
            Shadow hubOut = hubTxt.gameObject.AddComponent<Shadow>();
            hubOut.effectColor = new Color(0.42f, 0.22f, 0.02f, 0.55f);
            hubOut.effectDistance = new Vector2(0f, -2f);

            // Top 12 o'clock ruby-coral 3D pointer arrow (wobbles on every spoke tick during spin!)
            GameObject ptrObj = XOUIBuilder.CreateUIObject("WheelPointer", wheelRT);
            _wheelPointerRT = ptrObj.GetComponent<RectTransform>();
            _wheelPointerRT.anchorMin = new Vector2(0.43f, 0.85f);
            _wheelPointerRT.anchorMax = new Vector2(0.57f, 1.00f);
            _wheelPointerRT.pivot = new Vector2(0.5f, 0.82f);
            _wheelPointerRT.offsetMin = Vector2.zero;
            _wheelPointerRT.offsetMax = Vector2.zero;
            Image ptrImg = ptrObj.AddComponent<Image>();
            ptrImg.sprite = XOProceduralAssets.WheelPointerSprite;
            ptrImg.preserveAspect = true;
            ptrImg.raycastTarget = false;

            // Floating status / win announcement pill directly under the wheel
            GameObject statusPill = XOUIBuilder.CreateUIObject("WheelStatusPill", rt);
            RectTransform stRT = statusPill.GetComponent<RectTransform>();
            stRT.anchorMin = new Vector2(0f, 0f);
            stRT.anchorMax = new Vector2(1f, 0f);
            stRT.pivot = new Vector2(0.5f, 0f);
            stRT.offsetMin = new Vector2(36f, 140f);
            stRT.offsetMax = new Vector2(-36f, 204f);
            _wheelStatusBg = statusPill.AddComponent<Image>();
            _wheelStatusBg.sprite = XOProceduralAssets.PillSprite;
            _wheelStatusBg.type = Image.Type.Sliced;
            _wheelStatusBg.color = XOUIColors.Amber100;
            _wheelStatusBg.raycastTarget = false;

            _wheelStatusText = XOUIBuilder.CreateText(stRT, _font, "Free Daily Spin Ready!", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            _wheelStatusText.color = XOUIColors.Amber700;
            _wheelStatusText.resizeTextForBestFit = true;
            _wheelStatusText.resizeTextMinSize = 21;
            _wheelStatusText.resizeTextMaxSize = 30;
            _wheelStatusText.rectTransform.offsetMin = new Vector2(18f, 4f);
            _wheelStatusText.rectTransform.offsetMax = new Vector2(-18f, -4f);

            // Giant bottom glossy emerald Spin CTA button
            _wheelSpinActionBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconLuckyWheel, "Spin Now (Free)", new Vector2(948f, 102f), XOUIColors.Green500, Color.white, 36);
            _wheelSpinActionBtnText = _wheelSpinActionBtn.GetComponentInChildren<Text>();
            Shadow spinSh = _wheelSpinActionBtnText.gameObject.AddComponent<Shadow>();
            spinSh.effectColor = new Color(0.06f, 0.24f, 0.14f, 0.40f);
            spinSh.effectDistance = new Vector2(0f, -2f);
            _wheelSpinPulse = XOUIBuilder.AttachButtonIconPulse(_wheelSpinActionBtn, 10f);
            RectTransform spinRT = _wheelSpinActionBtn.GetComponent<RectTransform>();
            spinRT.anchorMin = new Vector2(0f, 0f);
            spinRT.anchorMax = new Vector2(1f, 0f);
            spinRT.pivot = new Vector2(0.5f, 0f);
            spinRT.offsetMin = new Vector2(26f, 22f);
            spinRT.offsetMax = new Vector2(-26f, 130f);
            _wheelSpinActionBtn.onClick.AddListener(OnSpinClicked);
        }

        public void Open()
        {
            _playSfx?.Invoke("click");
            Refresh();
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        public void Refresh()
        {
            RefreshLoginStreakUI();

            if (_wheelSpinActionBtn == null || _wheelSpinActionBtnText == null) return;
            for (int i = 0; i < _slicePrizeRTs.Count; i++)
            {
                if (_slicePrizeRTs[i] != null) _slicePrizeRTs[i].localScale = Vector3.one;
            }
            if (_wheelPointerRT != null) _wheelPointerRT.localRotation = Quaternion.identity;

            if (_store.FreeSpinAvailable)
            {
                _wheelSpinActionBtnText.text = "Spin Now (Free)";
                _wheelSpinActionBtn.GetComponent<Image>().color = XOUIColors.Green500;
                if (!_isWheelSpinning && _wheelStatusText != null)
                {
                    _wheelStatusText.text = "Free Daily Spin Ready · Tap Wheel or Button!";
                    _wheelStatusText.color = XOUIColors.Emerald800;
                    if (_wheelStatusBg != null) _wheelStatusBg.color = XOUIColors.Emerald100;
                }
            }
            else
            {
                _wheelSpinActionBtnText.text = "Bonus Spin (Watch Ad)";
                _wheelSpinActionBtn.GetComponent<Image>().color = XOUIColors.Amber500;
                if (!_isWheelSpinning && _wheelStatusText != null && !_wheelStatusText.text.StartsWith("YOU WON"))
                {
                    _wheelStatusText.text = "Spin again via Rewarded Ad for up to +100c!";
                    _wheelStatusText.color = XOUIColors.Amber700;
                    if (_wheelStatusBg != null) _wheelStatusBg.color = XOUIColors.Amber100;
                }
            }
        }

        private void RefreshLoginStreakUI()
        {
            bool canClaim = XOProgressionSystem.CanClaimDailyLoginGift();
            int activeIdx = XOProgressionSystem.GetActiveLoginDayIndex();
            var schedule = XOProgressionSystem.DailyLoginRewards;

            for (int i = 0; i < _loginDayCards.Count && i < schedule.Length; i++)
            {
                var card = _loginDayCards[i];
                bool isPast = i < activeIdx || (i == activeIdx && !canClaim);
                bool isToday = i == activeIdx && canClaim;

                if (isToday)
                {
                    card.bg.color = XOProceduralAssets.ColSun;
                    card.dayTxt.color = XOProceduralAssets.ColInk;
                    card.rewardTxt.color = XOProceduralAssets.ColInk;
                    card.rewardTxt.text = schedule[i].shortLabel;
                }
                else if (isPast)
                {
                    card.bg.color = XOUIColors.Emerald100;
                    card.dayTxt.color = XOUIColors.Emerald800;
                    card.rewardTxt.color = XOUIColors.Emerald700;
                    card.rewardTxt.text = "Done";
                }
                else
                {
                    card.bg.color = (schedule[i].day == 7) ? XOUIColors.Amber100 : Color.white;
                    card.dayTxt.color = (schedule[i].day == 7) ? XOUIColors.Amber700 : XOProceduralAssets.ColMuted;
                    card.rewardTxt.color = XOProceduralAssets.ColInk;
                    card.rewardTxt.text = schedule[i].shortLabel;
                }
            }

            var activeReward = schedule[activeIdx];
            if (_claimLoginBtn != null && _claimLoginBtnText != null)
            {
                _claimLoginBtn.interactable = canClaim;
                if (_claimLoginPulse != null) _claimLoginPulse.enabled = canClaim;
                _claimLoginBtn.GetComponent<Image>().color = canClaim ? XOProceduralAssets.ColMint : XOProceduralAssets.ColTileEdge;
                _claimLoginBtnText.color = canClaim ? XOProceduralAssets.ColInk : XOProceduralAssets.ColMuted;
                _claimLoginBtnText.text = canClaim
                    ? $"Claim Day {activeReward.day} ({activeReward.detailText})"
                    : $"Day {activeReward.day} Claimed · Come back tomorrow!";
            }
            if (_wheelSpinPulse != null) _wheelSpinPulse.enabled = !_isWheelSpinning;
        }

        private void OnClaimLoginClicked()
        {
            if (_isWheelSpinning) return;
            if (!XOProgressionSystem.TryClaimDailyLoginGift(out var rwd)) return;

            _store.Coins += rwd.coins;
            _store.HintStock += rwd.hints;
            _store.UndoStock += rwd.undos;
            _store.BombStock += rwd.bombs;
            _store.FreezeStock += rwd.freezes;
            _store.SwapStock += rwd.swaps;

            _playSfx?.Invoke(rwd.day == 7 ? "jackpot" : "reward");
            if (_isHapticsEnabled?.Invoke() == true) XOPlayableAdsBridge.Instance?.TriggerHaptic(35);

            Refresh();
            _onEconomyUpdated?.Invoke();
        }

        private void OnSpinClicked()
        {
            if (_isWheelSpinning) return;

            if (_store.FreeSpinAvailable)
            {
                _store.FreeSpinAvailable = false;
                _coroutineHost.StartCoroutine(SpinRoutine());
            }
            else
            {
                _playSfx?.Invoke("click");
                XOPlayableAdsBridge.Instance.ShowRewardedAd(
                    "Bonus Lucky Wheel Spin (Win up to +100 Coins & Tactical Skills!)",
                    onRewarded: () => _coroutineHost.StartCoroutine(SpinRoutine()));
            }
        }

        private IEnumerator SpinRoutine()
        {
            _isWheelSpinning = true;
            if (_wheelSpinPulse != null) _wheelSpinPulse.enabled = false;
            if (_wheelSpinActionBtn != null) _wheelSpinActionBtn.interactable = false;
            if (_wheelHubBtn != null) _wheelHubBtn.interactable = false;

            if (_wheelStatusText != null) _wheelStatusText.text = "Spinning the Lucky Prize Wheel...";
            if (_wheelStatusBg != null) _wheelStatusBg.color = XOUIColors.Violet100;
            if (_wheelStatusText != null) _wheelStatusText.color = XOUIColors.Violet800;

            // Wait one frame after resuming from a native Rewarded Ad Activity so Android's
            // huge resume-frame unscaledDeltaTime never skips the spin animation.
            yield return null;

            WheelPrizeSlot[] prizes = GetWheelPrizes();
            int prizeCount = prizes.Length;
            int winningIdx = UnityEngine.Random.Range(0, prizeCount);

            // Slice i sits at clockwise angle i*60 deg from 12 o'clock; rotating the disc COUNTER-CLOCKWISE (+Z)
            // by i*60 deg brings Slice i straight under the 12 o'clock ruby pointer!
            float sliceAngle = 360f / prizeCount;
            float targetMod = winningIdx * sliceAngle + UnityEngine.Random.Range(-15f, 15f);
            float startAngle = _currentWheelAngle;
            float currentMod = ((startAngle % 360f) + 360f) % 360f;
            float deltaToTarget = targetMod - currentMod;
            if (deltaToTarget < 0f) deltaToTarget += 360f;
            float totalDelta = 360f * 5f + deltaToTarget; // 5 juicy full spins + exact winning slice!
            float endAngle = startAngle + totalDelta;

            const float duration = 3.9f;
            float elapsed = 0f;
            int lastTickBucket = Mathf.FloorToInt((startAngle + sliceAngle * 0.5f) / sliceAngle);
            float pointerKick = 0f;

            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                // Smooth quartic ease-out (fast joyful spin -> dramatic slow suspenseful finish!)
                float inv = 1f - t;
                float eased = 1f - inv * inv * inv * inv;

                float angle = Mathf.Lerp(startAngle, endAngle, eased);
                _currentWheelAngle = angle;
                if (_wheelDiscRT != null)
                    _wheelDiscRT.localRotation = Quaternion.Euler(0f, 0f, angle);

                int bucket = Mathf.FloorToInt((angle + sliceAngle * 0.5f) / sliceAngle);
                if (bucket != lastTickBucket)
                {
                    lastTickBucket = bucket;
                    pointerKick = 1f;
                    _playSfx?.Invoke("spin_tick");
                    if (_isHapticsEnabled?.Invoke() == true) XOPlayableAdsBridge.Instance?.TriggerHaptic(8);
                }

                // Springy physical clapper bounce on the ruby pointer arrow
                if (_wheelPointerRT != null)
                {
                    pointerKick = Mathf.Max(0f, pointerKick - dt * 7.5f);
                    float clackAngle = -Mathf.Sin(pointerKick * Mathf.PI) * 24f;
                    _wheelPointerRT.localRotation = Quaternion.Euler(0f, 0f, clackAngle);
                }

                // Subtle festive sparkle pulse on the golden bulb rim while spinning
                if (_wheelRimImg != null)
                {
                    float shimmer = 0.94f + 0.06f * Mathf.Sin(elapsed * 22f);
                    _wheelRimImg.color = new Color(1f, shimmer, shimmer * 0.95f, 1f);
                }

                yield return null;
            }

            _currentWheelAngle = endAngle % 360f;
            if (_wheelDiscRT != null) _wheelDiscRT.localRotation = Quaternion.Euler(0f, 0f, _currentWheelAngle);
            if (_wheelPointerRT != null) _wheelPointerRT.localRotation = Quaternion.identity;
            if (_wheelRimImg != null) _wheelRimImg.color = Color.white;

            // Celebratory pop on the winning slice's 3D sticker!
            if (winningIdx < _slicePrizeRTs.Count && _slicePrizeRTs[winningIdx] != null)
            {
                RectTransform winSlice = _slicePrizeRTs[winningIdx];
                float popT = 0f;
                while (popT < 0.34f)
                {
                    popT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    float s = 1f + Mathf.Sin(Mathf.Clamp01(popT / 0.34f) * Mathf.PI) * 0.32f;
                    winSlice.localScale = Vector3.one * s;
                    yield return null;
                }
                winSlice.localScale = new Vector3(1.12f, 1.12f, 1f);
            }

            WheelPrizeSlot won = prizes[winningIdx];
            _playSfx?.Invoke(won.itemType == "Jackpot" ? "jackpot" : "chest");
            if (_isHapticsEnabled?.Invoke() == true) XOPlayableAdsBridge.Instance?.TriggerHaptic(45);

            _store.Coins += won.coins;
            if (won.itemType == "Hint") _store.HintStock += won.itemCount;
            else if (won.itemType == "Bomb") _store.BombStock += won.itemCount;
            else if (won.itemType == "Combo") { _store.SwapStock += 1; _store.FreezeStock += 1; }
            else if (won.itemType == "Jackpot")
            {
                _store.HintStock += 1;
                _store.UndoStock += 1;
                _store.BombStock += 1;
                _store.FreezeStock += 1;
                _store.SwapStock += 1;
            }

            if (_wheelStatusText != null)
            {
                _wheelStatusText.text = $"YOU WON: {won.title} ({won.subtitle})!";
                _wheelStatusText.color = XOUIColors.Emerald800;
            }
            if (_wheelStatusBg != null) _wheelStatusBg.color = XOUIColors.Emerald100;

            if (_wheelSpinActionBtn != null) _wheelSpinActionBtn.interactable = true;
            if (_wheelHubBtn != null) _wheelHubBtn.interactable = true;
            _isWheelSpinning = false;
            Refresh();
            _onEconomyUpdated?.Invoke();
        }
    }
}
