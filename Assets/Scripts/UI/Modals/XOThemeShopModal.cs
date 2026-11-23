using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// 3-Tab Cosmetics &amp; Skills Shop modal: Board Themes, X/O Piece Skins, and Tactical Skill Consumables.
    /// </summary>
    public sealed class XOThemeShopModal
    {
        private sealed class ShopCardRefs
        {
            public int index;
            public Image cardBg;
            public Text statusText;
            public Button selectOrCoinBtn;
            public Text selectOrCoinBtnText;
            public Button watchAdUnlockBtn;
        }

        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action<string, string, Color> _spawnBanner;
        private readonly Action _onCosmeticsChanged;
        private readonly Action _onEconomyChanged;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private int _activeShopTab;
        private Button _tabThemesBtn;
        private Button _tabPiecesBtn;
        private Button _tabSkillsBtn;
        private GameObject _themesScrollObj;
        private GameObject _piecesScrollObj;
        private GameObject _skillsScrollObj;

        private readonly List<ShopCardRefs> _themeCards = new List<ShopCardRefs>();
        private readonly List<ShopCardRefs> _pieceSkinCards = new List<ShopCardRefs>();
        private readonly List<Action> _skillStockRefreshers = new List<Action>();

        public XOThemeShopModal(
            Font font,
            XOGameStateStore store,
            Action<string> playSfx,
            Action<string, string, Color> spawnBanner,
            Action onCosmeticsChanged,
            Action onEconomyChanged)
        {
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _spawnBanner = spawnBanner;
            _onCosmeticsChanged = onCosmeticsChanged;
            _onEconomyChanged = onEconomyChanged;
        }

        /// <summary>Builds the 3-tab Skin &amp; Theme Shop modal UI.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("ThemeShopModal", canvasTransform, out RectTransform cardRT, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); });
            CardRT = cardRT;
            cardRT.sizeDelta = new Vector2(940f, 940f);

            XOUIBuilder.CreateModalHeader(cardRT, _font, XOProceduralAssets.IconSkinShop, "Shop", 36, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); }, XOUIColors.Sky500);

            GameObject tabRow = XOUIBuilder.CreateUIObject("ShopTabsRow", cardRT);
            RectTransform tabRT = tabRow.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0f, 1f);
            tabRT.anchorMax = new Vector2(1f, 1f);
            tabRT.pivot = new Vector2(0.5f, 1f);
            tabRT.offsetMin = new Vector2(26f, -216f);
            tabRT.offsetMax = new Vector2(-26f, -122f);

            HorizontalLayoutGroup tabLayout = tabRow.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 14f;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;

            _tabThemesBtn = XOUIBuilder.CreateIcon3DButton(tabRT, _font, XOProceduralAssets.IconSkinShop, "Themes", new Vector2(290f, 94f), XOProceduralAssets.ColSky, Color.white, 33);
            _tabThemesBtn.onClick.AddListener(() => SwitchTab(0));

            _tabPiecesBtn = XOUIBuilder.CreateIcon3DButton(tabRT, _font, XOProceduralAssets.IconCrown, "Skins", new Vector2(290f, 94f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColInk, 33);
            _tabPiecesBtn.onClick.AddListener(() => SwitchTab(1));

            _tabSkillsBtn = XOUIBuilder.CreateIcon3DButton(tabRT, _font, XOProceduralAssets.IconBomb, "Skills", new Vector2(290f, 94f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColInk, 33);
            _tabSkillsBtn.onClick.AddListener(() => SwitchTab(2));

            XOUIBuilder.CreateModalScrollView("ThemesScroll", cardRT, out RectTransform tListRT, out _themesScrollObj);
            RectTransform themesScrollRT = _themesScrollObj.GetComponent<RectTransform>();
            themesScrollRT.offsetMin = new Vector2(24f, 24f);
            themesScrollRT.offsetMax = new Vector2(-24f, -230f);
            _themeCards.Clear();
            var themes = XOThemeDatabase.Themes;
            for (int i = 0; i < themes.Length; i++)
            {
                int idx = i;
                XOThemePalette t = themes[i];
                Sprite themedX = XOProceduralAssets.GetThemedPieceSprite(t.uiStyle, true, t.xColor.ToUnityColor(), t.xGlowColor.ToUnityColor());
                Sprite themedO = XOProceduralAssets.GetThemedPieceSprite(t.uiStyle, false, t.oColor.ToUnityColor(), t.oGlowColor.ToUnityColor());
                Sprite themedSwatch = XOProceduralAssets.GetThemedSurfaceSprite(t.uiStyle, "ui_btn_3d");
                Sprite themedCell = XOProceduralAssets.GetThemedSurfaceSprite(t.uiStyle, "ui_soft_cell");
                _themeCards.Add(CreateShopItemRow(
                    tListRT,
                    themedX,
                    themedO,
                    t.boardFrameColor.ToUnityColor(),
                    t.cellNormalColor.ToUnityColor(),
                    Color.white,
                    Color.white,
                    t.displayName,
                    t.subtitle,
                    () => OnThemePrimaryClicked(idx),
                    () => OnThemeAdClicked(idx),
                    idx,
                    swatchSprite: themedSwatch,
                    innerTileSprite: themedCell,
                    lockPreviewSprites: true));
            }

            XOUIBuilder.CreateModalScrollView("SkinsScroll", cardRT, out RectTransform pListRT, out _piecesScrollObj);
            RectTransform piecesScrollRT = _piecesScrollObj.GetComponent<RectTransform>();
            piecesScrollRT.offsetMin = new Vector2(24f, 24f);
            piecesScrollRT.offsetMax = new Vector2(-24f, -230f);
            _pieceSkinCards.Clear();
            var pieceSkins = XOThemeDatabase.PieceSkins;
            for (int i = 0; i < pieceSkins.Length; i++)
            {
                int idx = i;
                XOPieceSkin ps = pieceSkins[i];
                Sprite sx = XOProceduralAssets.GetPieceSkinSprite(ps.id, true);
                Sprite so = XOProceduralAssets.GetPieceSkinSprite(ps.id, false);

                _pieceSkinCards.Add(CreateShopItemRow(
                    pListRT, sx, so,
                    XOUIColors.Slate800,
                    null,
                    Color.white, Color.white,
                    ps.displayName,
                    ps.subtitle,
                    () => OnPieceSkinPrimaryClicked(idx),
                    () => OnPieceSkinAdClicked(idx),
                    idx));
            }

            XOUIBuilder.CreateModalScrollView("SkillsScroll", cardRT, out RectTransform sListRT, out _skillsScrollObj);
            RectTransform skillsScrollRT = _skillsScrollObj.GetComponent<RectTransform>();
            skillsScrollRT.offsetMin = new Vector2(24f, 24f);
            skillsScrollRT.offsetMax = new Vector2(-24f, -230f);
            _skillStockRefreshers.Clear();
            CreateSkillBuyRow(sListRT, XOProceduralAssets.IconHint,   XOProceduralAssets.ColSun,   "AI Hint (+1)",     "Spot the optimal Gomoku winning or blocking square", 20, () => _store.HintStock,   () => { _store.HintStock++; });
            CreateSkillBuyRow(sListRT, XOProceduralAssets.IconUndo,   XOProceduralAssets.ColSky,   "Undo Move (+1)",   "Revert your last move immediately",                  20, () => _store.UndoStock,   () => { _store.UndoStock++; });
            CreateSkillBuyRow(sListRT, XOProceduralAssets.IconFreeze, XOUIColors.Cyan400,          "Freeze Tile (+1)", "Lock any empty square for 3 turns",                  30, () => _store.FreezeStock, () => { _store.FreezeStock++; });
            CreateSkillBuyRow(sListRT, XOProceduralAssets.IconBomb,   XOProceduralAssets.ColCoral, "Bomb Piece (+1)",  "Destroy 1 opponent piece on the board",              35, () => _store.BombStock,   () => { _store.BombStock++; });
            CreateSkillBuyRow(sListRT, XOProceduralAssets.IconSwap,   XOProceduralAssets.ColLilac, "Swap Piece (+1)",  "Convert 1 opponent piece into your piece",           40, () => _store.SwapStock,   () => { _store.SwapStock++; });

            _piecesScrollObj.SetActive(false);
            _skillsScrollObj.SetActive(false);
            RootObj.SetActive(false);
        }

        public void Open()
        {
            _playSfx?.Invoke("click");
            SwitchTab(_activeShopTab, playClickSfx: false);
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        private void SwitchTab(int tabIdx, bool playClickSfx = true)
        {
            if (playClickSfx) _playSfx?.Invoke("click");
            _activeShopTab = tabIdx;
            if (_themesScrollObj != null) _themesScrollObj.SetActive(tabIdx == 0);
            if (_piecesScrollObj != null) _piecesScrollObj.SetActive(tabIdx == 1);
            if (_skillsScrollObj != null) _skillsScrollObj.SetActive(tabIdx == 2);

            ApplyTabStyle(_tabThemesBtn, tabIdx == 0);
            ApplyTabStyle(_tabPiecesBtn, tabIdx == 1);
            ApplyTabStyle(_tabSkillsBtn, tabIdx == 2);
            Refresh();

            if (playClickSfx && RootObj != null && RootObj.activeInHierarchy)
            {
                RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
            }
        }

        private static void ApplyTabStyle(Button btn, bool active)
        {
            if (btn == null) return;
            btn.GetComponent<Image>().color = active ? XOProceduralAssets.ColSky : XOProceduralAssets.ColTileEdge;
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null) t.color = active ? Color.white : XOProceduralAssets.ColInk;
        }

        public void Refresh()
        {
            int selectedThemeIdx = XOThemeDatabase.GetSelectedThemeIndex();
            var themes = XOThemeDatabase.Themes;
            foreach (ShopCardRefs card in _themeCards)
            {
                XOThemePalette t = themes[card.index];
                UpdateShopCardVisual(card, XOThemeDatabase.IsThemeUnlocked(t.id), card.index == selectedThemeIdx, t.coinCost);
            }

            int selectedPieceIdx = XOThemeDatabase.GetSelectedPieceSkinIndex();
            var skins = XOThemeDatabase.PieceSkins;
            foreach (ShopCardRefs card in _pieceSkinCards)
            {
                XOPieceSkin ps = skins[card.index];
                UpdateShopCardVisual(card, XOThemeDatabase.IsPieceSkinUnlocked(ps.id), card.index == selectedPieceIdx, ps.coinCost);
            }

            for (int i = 0; i < _skillStockRefreshers.Count; i++)
            {
                _skillStockRefreshers[i]?.Invoke();
            }
        }

        private ShopCardRefs CreateShopItemRow(
            RectTransform parent,
            Sprite leftIcon,
            Sprite rightIcon,
            Color swatchBg,
            Color? innerTileColor,
            Color leftTint,
            Color rightTint,
            string title,
            string subtitle,
            UnityEngine.Events.UnityAction onPrimary,
            UnityEngine.Events.UnityAction onAdUnlock,
            int index,
            Sprite swatchSprite = null,
            Sprite innerTileSprite = null,
            bool lockPreviewSprites = false)
        {
            GameObject itemObj = XOUIBuilder.CreateUIObject("ShopItem_" + title, parent);
            LayoutElement le = itemObj.AddComponent<LayoutElement>();
            le.minHeight = 216f;
            le.preferredHeight = 216f;

            Image itemBg = itemObj.AddComponent<Image>();
            itemBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            itemBg.type = Image.Type.Sliced;
            itemBg.color = Color.white;

            RectTransform itemRT = itemObj.GetComponent<RectTransform>();
            GameObject previewBox = XOUIBuilder.CreateUIObject(lockPreviewSprites ? "ShopThemePreviewSwatch" : "PreviewSwatch", itemRT);
            RectTransform prevRT = previewBox.GetComponent<RectTransform>();
            prevRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            prevRT.anchoredPosition = new Vector2(20f, 4f);
            prevRT.sizeDelta = new Vector2(182f, 138f);
            Image prevImg = previewBox.AddComponent<Image>();
            prevImg.sprite = swatchSprite != null ? swatchSprite : XOProceduralAssets.Button3DSprite;
            prevImg.type = Image.Type.Sliced;
            prevImg.color = swatchBg;

            RectTransform iconParent = prevRT;
            if (innerTileColor.HasValue)
            {
                GameObject tileBox = XOUIBuilder.CreateUIObject(lockPreviewSprites ? "ShopThemePreviewTile" : "PreviewInnerTile", prevRT);
                RectTransform tileRT = tileBox.GetComponent<RectTransform>();
                tileRT.offsetMin = new Vector2(12f, 16f);
                tileRT.offsetMax = new Vector2(-12f, -12f);
                Image tileImg = tileBox.AddComponent<Image>();
                tileImg.sprite = innerTileSprite != null ? innerTileSprite : XOProceduralAssets.SoftCellSprite;
                tileImg.type = Image.Type.Sliced;
                tileImg.color = innerTileColor.Value;
                tileImg.raycastTarget = false;
                iconParent = tileRT;
            }

            Image ico1 = XOUIBuilder.CreateIconImage(iconParent, leftIcon, new Vector2(0.5f, 0.5f), new Vector2(-38f, 1f), new Vector2(68f, 68f));
            if (lockPreviewSprites) ico1.gameObject.name = "ShopThemePreviewX";
            ico1.color = leftTint;
            Image ico2 = XOUIBuilder.CreateIconImage(iconParent, rightIcon, new Vector2(0.5f, 0.5f), new Vector2(38f, 1f), new Vector2(68f, 68f));
            if (lockPreviewSprites) ico2.gameObject.name = "ShopThemePreviewO";
            ico2.color = rightTint;

            // Height = 216px. Strictly non-overlapping 3-band layout:
            // Name: -14..-76 (62px), Sub: -82..-150 (68px), Status: -156..-202 (46px) -> 6px gaps!
            Text nameTxt = XOUIBuilder.CreateText(itemRT, _font, title, 38, FontStyle.Bold, TextAnchor.MiddleLeft);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 26;
            nameTxt.resizeTextMaxSize = 38;
            nameTxt.rectTransform.offsetMin = new Vector2(220f, 140f);
            nameTxt.rectTransform.offsetMax = new Vector2(-292f, -14f);

            Text subTxt = XOUIBuilder.CreateText(itemRT, _font, subtitle, 29, FontStyle.Normal, TextAnchor.MiddleLeft);
            subTxt.color = XOUIColors.Slate700;
            subTxt.resizeTextForBestFit = true;
            subTxt.resizeTextMinSize = 21;
            subTxt.resizeTextMaxSize = 29;
            subTxt.rectTransform.offsetMin = new Vector2(220f, 66f);
            subTxt.rectTransform.offsetMax = new Vector2(-292f, -82f);

            Text statusTxt = XOUIBuilder.CreateText(itemRT, _font, "", 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            statusTxt.resizeTextForBestFit = true;
            statusTxt.resizeTextMinSize = 20;
            statusTxt.resizeTextMaxSize = 28;
            statusTxt.rectTransform.offsetMin = new Vector2(220f, 14f);
            statusTxt.rectTransform.offsetMax = new Vector2(-292f, -156f);

            Button primaryBtn = XOUIBuilder.Create3DButton(itemRT, _font, "Equip", new Vector2(262f, 76f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 30);
            RectTransform btn1RT = primaryBtn.GetComponent<RectTransform>();
            btn1RT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            btn1RT.anchoredPosition = new Vector2(-18f, 44f);
            primaryBtn.onClick.AddListener(onPrimary);

            Button adUnlockBtn = XOUIBuilder.CreateIcon3DButton(itemRT, _font, XOProceduralAssets.IconVideoAd, "Free via Ad", new Vector2(262f, 74f), XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, 27, centerContent: true);
            RectTransform btn2RT = adUnlockBtn.GetComponent<RectTransform>();
            btn2RT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            btn2RT.anchoredPosition = new Vector2(-18f, -42f);
            adUnlockBtn.onClick.AddListener(onAdUnlock);

            return new ShopCardRefs
            {
                index = index,
                cardBg = itemBg,
                statusText = statusTxt,
                selectOrCoinBtn = primaryBtn,
                selectOrCoinBtnText = primaryBtn.GetComponentInChildren<Text>(),
                watchAdUnlockBtn = adUnlockBtn
            };
        }

        private void CreateSkillBuyRow(RectTransform parent, Sprite icon, Color badgeColor, string title, string subtitle, int cost, Func<int> getStock, Action onBuy)
        {
            GameObject itemObj = XOUIBuilder.CreateUIObject("SkillBuy_" + title, parent);
            LayoutElement le = itemObj.AddComponent<LayoutElement>();
            le.minHeight = 194f;
            le.preferredHeight = 194f;

            Image bg = itemObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            RectTransform itemRT = itemObj.GetComponent<RectTransform>();
            GameObject iconBox = XOUIBuilder.CreateUIObject("IconBox", itemRT);
            RectTransform ibRT = iconBox.GetComponent<RectTransform>();
            ibRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            ibRT.anchoredPosition = new Vector2(20f, 4f);
            ibRT.sizeDelta = new Vector2(110f, 110f);

            Image ibBg = iconBox.AddComponent<Image>();
            ibBg.sprite = XOProceduralAssets.Button3DSprite;
            ibBg.type = Image.Type.Sliced;
            ibBg.color = badgeColor;
            XOUIBuilder.CreateIconImage(ibRT, icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(72f, 72f));

            // Height = 194px. Strictly non-overlapping 3-band layout:
            // Name: -14..-68 (54px), Sub: -74..-134 (60px), Stock: -140..-180 (40px) -> 6px gaps!
            Text nameTxt = XOUIBuilder.CreateText(itemRT, _font, title, 36, FontStyle.Bold, TextAnchor.MiddleLeft);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 25;
            nameTxt.resizeTextMaxSize = 36;
            nameTxt.rectTransform.offsetMin = new Vector2(148f, 126f);
            nameTxt.rectTransform.offsetMax = new Vector2(-276f, -14f);

            Text subTxt = XOUIBuilder.CreateText(itemRT, _font, subtitle, 29, FontStyle.Normal, TextAnchor.MiddleLeft);
            subTxt.color = XOUIColors.Slate700;
            subTxt.resizeTextForBestFit = true;
            subTxt.resizeTextMinSize = 21;
            subTxt.resizeTextMaxSize = 29;
            subTxt.rectTransform.offsetMin = new Vector2(148f, 60f);
            subTxt.rectTransform.offsetMax = new Vector2(-276f, -74f);

            Text stockTxt = XOUIBuilder.CreateText(itemRT, _font, $"Owned: {getStock()}", 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            stockTxt.color = XOUIColors.Sky600;
            stockTxt.resizeTextForBestFit = true;
            stockTxt.resizeTextMinSize = 20;
            stockTxt.resizeTextMaxSize = 28;
            stockTxt.rectTransform.offsetMin = new Vector2(148f, 14f);
            stockTxt.rectTransform.offsetMax = new Vector2(-276f, -140f);
            _skillStockRefreshers.Add(() => stockTxt.text = $"Owned: {getStock()}");

            Button buyBtn = XOUIBuilder.CreateIcon3DButton(itemRT, _font, XOProceduralAssets.IconCoin, $"Buy ({cost}c)", new Vector2(248f, 84f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 29, centerContent: true);
            RectTransform bRT = buyBtn.GetComponent<RectTransform>();
            bRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            bRT.anchoredPosition = new Vector2(-16f, 0f);
            buyBtn.onClick.AddListener(() =>
            {
                if (_store.Coins >= cost)
                {
                    _store.Coins -= cost;
                    onBuy();
                    stockTxt.text = $"Owned: {getStock()}";
                    _onEconomyChanged?.Invoke();
                    _playSfx?.Invoke("reward");
                }
                else
                {
                    _playSfx?.Invoke("lose");
                    _spawnBanner?.Invoke("Not enough coins!", $"You need {cost} coins to buy {title}.", XOProceduralAssets.ColCoral);
                }
            });
        }

        private void UpdateShopCardVisual(ShopCardRefs card, bool unlocked, bool isSelected, int cost)
        {
            card.cardBg.color = isSelected ? XOUIColors.Emerald50 : Color.white;
            Text txt = card.selectOrCoinBtn.GetComponentInChildren<Text>();

            if (unlocked)
            {
                card.statusText.text = isSelected ? "Equipped" : "Unlocked";
                card.statusText.color = isSelected ? XOUIColors.Emerald600 : XOUIColors.Sky600;
                card.selectOrCoinBtnText.text = isSelected ? "Equipped" : "Equip";
                card.selectOrCoinBtn.GetComponent<Image>().color = isSelected ? XOProceduralAssets.ColMint : XOProceduralAssets.ColSky;
                if (txt != null) txt.color = isSelected ? XOProceduralAssets.ColInk : Color.white;
                card.watchAdUnlockBtn.gameObject.SetActive(false);
                card.selectOrCoinBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-16f, 0f);
            }
            else
            {
                card.statusText.text = $"Locked · {cost} coins";
                card.statusText.color = XOUIColors.Amber600;
                card.selectOrCoinBtnText.text = $"BUY ({cost}c)";
                bool canAfford = _store.Coins >= cost;
                card.selectOrCoinBtn.GetComponent<Image>().color = canAfford ? XOProceduralAssets.ColMint : XOProceduralAssets.ColTileEdge;
                if (txt != null) txt.color = canAfford ? XOProceduralAssets.ColInk : XOProceduralAssets.ColMuted;
                card.watchAdUnlockBtn.gameObject.SetActive(true);
                card.selectOrCoinBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-18f, 44f);
            }
        }

        private void OnThemePrimaryClicked(int idx)
        {
            XOThemePalette t = XOThemeDatabase.Themes[idx];
            if (XOThemeDatabase.IsThemeUnlocked(t.id))
            {
                _playSfx?.Invoke("click");
                ApplyThemeSelection(idx);
            }
            else if (_store.Coins >= t.coinCost)
            {
                _store.Coins -= t.coinCost;
                XOThemeDatabase.UnlockTheme(t.id);
                _playSfx?.Invoke("reward");
                ApplyThemeSelection(idx);
            }
            else
            {
                OnThemeAdClicked(idx);
            }
        }

        private void OnThemeAdClicked(int idx)
        {
            XOThemePalette t = XOThemeDatabase.Themes[idx];
            _playSfx?.Invoke("click");
            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                $"Unlock '{t.displayName}' Board Theme Permanently",
                onRewarded: () =>
                {
                    XOThemeDatabase.UnlockTheme(t.id);
                    _playSfx?.Invoke("reward");
                    ApplyThemeSelection(idx);
                });
        }

        private void ApplyThemeSelection(int idx)
        {
            XOThemeDatabase.SetSelectedThemeIndex(idx);
            _store.ReloadCosmetics();
            _onCosmeticsChanged?.Invoke();
            Refresh();
        }

        private void OnPieceSkinPrimaryClicked(int idx)
        {
            XOPieceSkin ps = XOThemeDatabase.PieceSkins[idx];
            if (XOThemeDatabase.IsPieceSkinUnlocked(ps.id))
            {
                _playSfx?.Invoke("click");
                ApplyPieceSkinSelection(idx);
            }
            else if (_store.Coins >= ps.coinCost)
            {
                _store.Coins -= ps.coinCost;
                XOThemeDatabase.UnlockPieceSkin(ps.id);
                _playSfx?.Invoke("reward");
                ApplyPieceSkinSelection(idx);
            }
            else
            {
                OnPieceSkinAdClicked(idx);
            }
        }

        private void OnPieceSkinAdClicked(int idx)
        {
            XOPieceSkin ps = XOThemeDatabase.PieceSkins[idx];
            _playSfx?.Invoke("click");
            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                $"Unlock '{ps.displayName}' Piece Skin Permanently",
                onRewarded: () =>
                {
                    XOThemeDatabase.UnlockPieceSkin(ps.id);
                    _playSfx?.Invoke("reward");
                    ApplyPieceSkinSelection(idx);
                });
        }

        private void ApplyPieceSkinSelection(int idx)
        {
            XOThemeDatabase.SetSelectedPieceSkinIndex(idx);
            _store.ReloadCosmetics();
            _onCosmeticsChanged?.Invoke();
            Refresh();
        }
    }
}

