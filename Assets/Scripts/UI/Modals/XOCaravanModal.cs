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
    /// Roguelike Relic Caravan Draft modal: buy/sell passive Caro Relics between Tower floors,
    /// inspect full details on tap, drag equipped relics out to sell, or watch a Rewarded Ad to reroll.
    /// </summary>
    public sealed class XOCaravanModal
    {
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action<string, string, Color> _spawnBanner;
        private readonly Action _onEconomyUpdated;
        private readonly Action _onContinueToNextFloor;
        private readonly Action _onDismissed;
        private readonly XORelicInfoPopup _infoPopup;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private Text _caravanStatusText;
        private Text _equippedTitle;
        private Text _titleText;
        private bool _afterFloor;
        private Transform _offersContainer;
        private RectTransform _equippedContainer;
        private RectTransform _sellDropZoneRT;
        private Image _sellDropZoneImg;
        private Text _sellDropZoneText;
        private int _rerollCount;
        private List<CaroRelic> _currentOffers = new List<CaroRelic>();

        public XOCaravanModal(
            Font font,
            XOGameStateStore store,
            Action<string> playSfx,
            Action<string, string, Color> spawnBanner,
            Action onEconomyUpdated,
            Action onContinueToNextFloor,
            XORelicInfoPopup infoPopup = null,
            Action onDismissed = null)
        {
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _spawnBanner = spawnBanner;
            _onEconomyUpdated = onEconomyUpdated;
            _onContinueToNextFloor = onContinueToNextFloor;
            _infoPopup = infoPopup;
            _onDismissed = onDismissed;
        }

        private void DismissModal()
        {
            _playSfx?.Invoke("click");
            RootObj.SetActive(false);
            if (_afterFloor)
            {
                _afterFloor = false;
                _onContinueToNextFloor?.Invoke();
            }
            else
            {
                _onDismissed?.Invoke();
            }
        }

        /// <summary>Builds the Caravan Draft &amp; Merchant modal UI.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("CaravanModal", canvasTransform, out RectTransform rt, DismissModal);
            CardRT = rt;
            rt.sizeDelta = new Vector2(920f, 880f);

            _titleText = XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconRelic, "Relic shop", 29, DismissModal);

            _caravanStatusText = XOUIBuilder.CreateText(rt, _font, "", 20, FontStyle.Bold, TextAnchor.UpperCenter);
            _caravanStatusText.color = XOUIColors.Slate700;
            _caravanStatusText.rectTransform.offsetMin = new Vector2(24f, 0f);
            _caravanStatusText.rectTransform.offsetMax = new Vector2(-24f, -94f);

            // Offers list
            XOUIBuilder.CreateModalScrollView("CaravanOffers", rt, out RectTransform offerRT, out GameObject offersObj);
            offersObj.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 286f);
            offersObj.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -164f);
            _offersContainer = offerRT;
            VerticalLayoutGroup offersLayout = offerRT.GetComponent<VerticalLayoutGroup>();
            if (offersLayout != null) offersLayout.spacing = 12f;

            _equippedTitle = XOUIBuilder.CreateText(rt, _font, "Equipped relics", 20, FontStyle.Bold, TextAnchor.LowerLeft);
            _equippedTitle.color = XOUIColors.Slate700;
            RectTransform etRT = _equippedTitle.rectTransform;
            etRT.anchorMin = new Vector2(0f, 0f);
            etRT.anchorMax = new Vector2(1f, 0f);
            etRT.pivot = new Vector2(0.5f, 0f);
            etRT.offsetMin = new Vector2(34f, 240f);
            etRT.offsetMax = new Vector2(-34f, 272f);

            GameObject eqRow = XOUIBuilder.CreateUIObject("EquippedRelicsRow", rt);
            RectTransform eqRT = eqRow.GetComponent<RectTransform>();
            eqRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            eqRT.anchoredPosition = new Vector2(0f, 104f);
            eqRT.sizeDelta = new Vector2(856f, 128f);

            HorizontalLayoutGroup eqHlg = eqRow.AddComponent<HorizontalLayoutGroup>();
            eqHlg.padding = new RectOffset(0, 0, 0, 0);
            eqHlg.spacing = 14f;
            eqHlg.childControlWidth = true;
            eqHlg.childControlHeight = true;
            eqHlg.childForceExpandWidth = true;
            eqHlg.childForceExpandHeight = true;
            _equippedContainer = eqRT;

            // Sell Drop Zone (shown while dragging an equipped relic)
            GameObject sellZone = XOUIBuilder.CreateUIObject("SellDropZone", rt);
            _sellDropZoneRT = sellZone.GetComponent<RectTransform>();
            _sellDropZoneRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            _sellDropZoneRT.anchoredPosition = new Vector2(0f, 246f);
            _sellDropZoneRT.sizeDelta = new Vector2(856f, 66f);
            _sellDropZoneImg = sellZone.AddComponent<Image>();
            _sellDropZoneImg.sprite = XOProceduralAssets.PillSprite;
            _sellDropZoneImg.type = Image.Type.Sliced;
            _sellDropZoneImg.color = XOUIColors.Amber500;
            _sellDropZoneImg.raycastTarget = false;
            _sellDropZoneText = XOUIBuilder.CreateText(_sellDropZoneRT, _font, "Drag here to sell", 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            _sellDropZoneText.color = Color.white;
            sellZone.SetActive(false);

            // Bottom actions: reroll (rewarded ad) + next floor
            Button rerollBtn = XOUIBuilder.CreateIcon3DButton(rt, _font, XOProceduralAssets.IconVideoAd, "Watch ad: reroll", new Vector2(300f, 64f), XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, 20);
            RectTransform rrRT = rerollBtn.GetComponent<RectTransform>();
            rrRT.SetAnchor(new Vector2(0f, 0f), new Vector2(0f, 0f));
            rrRT.anchoredPosition = new Vector2(32f, 24f);
            rerollBtn.onClick.AddListener(OnRerollClicked);

            Button nextFloorBtn = XOUIBuilder.CreateIcon3DButton(rt, _font, XOProceduralAssets.IconNewGame, "Next floor", new Vector2(500f, 64f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 24);
            RectTransform nfRT = nextFloorBtn.GetComponent<RectTransform>();
            nfRT.SetAnchor(new Vector2(1f, 0f), new Vector2(1f, 0f));
            nfRT.anchoredPosition = new Vector2(-32f, 24f);
            nextFloorBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                RootObj.SetActive(false);
                _afterFloor = false;
                _onContinueToNextFloor?.Invoke();
            });

            RootObj.SetActive(false);
        }

        /// <summary>Opens the shop as the step between two Tower floors. Buying is optional; leaving by either button starts the next floor.</summary>
        public void OpenAfterFloor() => OpenInternal(true);

        public void Open() => OpenInternal(false);

        private void OpenInternal(bool afterFloor)
        {
            _afterFloor = afterFloor;
            _playSfx?.Invoke("click");
            _rerollCount = 0;
            _currentOffers = XORoguelikeRunManager.GetRandomRelicDraft(3, _rerollCount);
            Refresh();
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        public void Refresh()
        {
            if (_caravanStatusText != null)
            {
                string text = $"Coins {_store.Coins} · Hearts {XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives}";
                if (_afterFloor)
                {
                    // Show what is coming so the shopper can buy a counter, as in Balatro's boss-blind preview.
                    TowerFloorBlind next = XORoguelikeRunManager.PeekNextBlind(out BossOmen omen);
                    if (next != null)
                    {
                        int hands = XORoguelikeRunManager.GetMoveLimit(next);
                        string omenPart = omen == BossOmen.None ? "" : $" · {XOBossOmens.Name(omen)}";
                        text += $"\n<color=#B45309>Next: floor {next.floorNumber} · {next.bossName} · {next.blindName}{omenPart} · {hands} hands</color>";
                    }
                }
                _caravanStatusText.text = text;
            }

            ClearChildren(_offersContainer);
            foreach (CaroRelic relic in _currentOffers)
            {
                CreateOfferRow(relic);
            }

            ClearChildren(_equippedContainer);
            int slots = XORoguelikeRunManager.MaxRelicSlots;
            int filled = 0;
            foreach (CaroRelicType rType in XORoguelikeRunManager.EquippedRelics)
            {
                CaroRelic relic = XORoguelikeRunManager.GetRelicData(rType);
                if (relic == null) continue;
                CreateEquippedChip(relic);
                filled++;
            }
            for (int i = filled; i < slots; i++) CreateEmptySlot(i + 1);

            if (_equippedTitle != null)
                _equippedTitle.text = $"Equipped relics {XORoguelikeRunManager.EquippedRelics.Count}/{slots}  <size=15><color=#64748B>tap to inspect · drag out to sell</color></size>";
        }

        private void CreateOfferRow(CaroRelic relic)
        {
            GameObject row = XOUIBuilder.CreateUIObject("RelicOffer_" + relic.id, _offersContainer);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = 136f;
            le.preferredHeight = 136f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.CardPanelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            Button rowInspectBtn = row.AddComponent<Button>();
            rowInspectBtn.transition = Selectable.Transition.None;
            rowInspectBtn.targetGraphic = bg;
            rowInspectBtn.onClick.AddListener(() =>
            {
                bool isOwned = XORoguelikeRunManager.HasRelic(relic.type);
                int inspectPrice = XORoguelikeRunManager.GetRelicPrice(relic);
                _infoPopup?.Show(
                    relic,
                    isOwned ? "Currently equipped" : $"Price: {inspectPrice} coins",
                    isOwned ? XOUIColors.Emerald600 : XOUIColors.Amber600);
            });

            RectTransform rowRT = row.GetComponent<RectTransform>();
            Color rarity = relic.GetRarityColor();

            // Rarity-tinted tile behind the icon (pivot is left-center so x=18..106).
            GameObject tile = XOUIBuilder.CreateUIObject("IconTile", rowRT);
            RectTransform tileRT = tile.GetComponent<RectTransform>();
            tileRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            tileRT.anchoredPosition = new Vector2(18f, 0f);
            tileRT.sizeDelta = new Vector2(88f, 88f);
            Image tileImg = tile.AddComponent<Image>();
            tileImg.sprite = XOProceduralAssets.CardPanelSprite;
            tileImg.type = Image.Type.Sliced;
            tileImg.color = Color.Lerp(rarity, Color.white, 0.72f);
            tileImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(tileRT, relic.GetIcon(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));

            Text title = XOUIBuilder.CreateText(rowRT, _font, relic.name, 23, FontStyle.Bold, TextAnchor.UpperLeft);
            title.rectTransform.offsetMin = new Vector2(124f, 0f);
            title.rectTransform.offsetMax = new Vector2(-208f, -14f);

            string rarityHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(rarity, Color.black, 0.35f));
            Text desc = XOUIBuilder.CreateText(rowRT, _font, $"<color=#{rarityHex}><b>{relic.rarity}</b></color>\n{relic.description}", 16, FontStyle.Normal, TextAnchor.UpperLeft);
            desc.color = XOUIColors.Slate600;
            desc.rectTransform.offsetMin = new Vector2(124f, 12f);
            desc.rectTransform.offsetMax = new Vector2(-208f, -50f);

            bool owned = XORoguelikeRunManager.HasRelic(relic.type);
            bool full = XORoguelikeRunManager.EquippedRelics.Count >= XORoguelikeRunManager.MaxRelicSlots;
            int price = XORoguelikeRunManager.GetRelicPrice(relic);
            bool affordable = _store.Coins >= price;
            bool canBuy = !owned && !full && affordable;

            Button buyBtn;
            if (owned || full)
            {
                buyBtn = XOUIBuilder.Create3DButton(rowRT, _font, owned ? "Equipped" : "Slots full", new Vector2(176f, 60f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColMuted, 18);
            }
            else
            {
                buyBtn = XOUIBuilder.CreateIcon3DButton(rowRT, _font, XOProceduralAssets.IconCoin, price.ToString(), new Vector2(176f, 60f),
                    canBuy ? XOProceduralAssets.ColMint : XOProceduralAssets.ColTileEdge,
                    canBuy ? XOProceduralAssets.ColInk : XOProceduralAssets.ColCoral, 24);
            }
            RectTransform bRT = buyBtn.GetComponent<RectTransform>();
            bRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            bRT.anchoredPosition = new Vector2(-16f, 0f);
            buyBtn.interactable = !owned;

            buyBtn.onClick.AddListener(() => OnBuyRelicClicked(relic));
        }

        private void CreateEmptySlot(int slotNumber)
        {
            GameObject slot = XOUIBuilder.CreateUIObject($"EmptySlot_{slotNumber}", _equippedContainer);
            Image img = slot.AddComponent<Image>();
            img.sprite = XOProceduralAssets.RecessedSlotSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.Lerp(XOUIColors.Slate100, Color.white, 0.5f);
            img.raycastTarget = false;

            Text label = XOUIBuilder.CreateText(slot.GetComponent<RectTransform>(), _font, $"Slot {slotNumber}", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            label.color = new Color(XOProceduralAssets.ColMuted.r, XOProceduralAssets.ColMuted.g, XOProceduralAssets.ColMuted.b, 0.65f);
        }

        private void CreateEquippedChip(CaroRelic relic)
        {
            int refund = relic.cost / 2;
            GameObject slotObj = XOUIBuilder.CreateUIObject("EquippedRelic_" + relic.id, _equippedContainer);
            RectTransform cRT = slotObj.GetComponent<RectTransform>();

            Color rarityCol = relic.GetRarityColor();
            Image bg = slotObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.Button3DSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.Lerp(rarityCol, Color.white, 0.64f);

            GameObject accent = XOUIBuilder.CreateUIObject("RarityBar", cRT);
            RectTransform accRT = accent.GetComponent<RectTransform>();
            accRT.anchorMin = new Vector2(0f, 1f);
            accRT.anchorMax = new Vector2(1f, 1f);
            accRT.pivot = new Vector2(0.5f, 1f);
            accRT.offsetMin = new Vector2(12f, -8f);
            accRT.offsetMax = new Vector2(-12f, -3f);
            Image accImg = accent.AddComponent<Image>();
            accImg.sprite = XOProceduralAssets.PillSprite;
            accImg.type = Image.Type.Sliced;
            accImg.color = rarityCol;
            accImg.raycastTarget = false;

            XOUIBuilder.CreateIconImage(cRT, relic.GetIcon(), new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(46f, 46f));

            Text nTxt = XOUIBuilder.CreateText(cRT, _font, $"{relic.name}\n<size=11><color=#64748B>+{refund}c</color></size>", 14, FontStyle.Bold, TextAnchor.LowerCenter);
            nTxt.color = XOProceduralAssets.ColInk;
            nTxt.resizeTextForBestFit = true;
            nTxt.resizeTextMinSize = 10;
            nTxt.resizeTextMaxSize = 14;
            nTxt.rectTransform.offsetMin = new Vector2(8f, 8f);
            nTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);
            nTxt.rectTransform.anchorMax = new Vector2(1f, 0.42f);

            XORelicDragSlot dragSlot = slotObj.AddComponent<XORelicDragSlot>();
            dragSlot.Configure(
                relic,
                refund,
                CardRT,
                _equippedContainer,
                _sellDropZoneRT,
                _sellDropZoneImg,
                _sellDropZoneText,
                _font,
                InspectEquippedRelic,
                SellEquippedRelic);
        }

        private void InspectEquippedRelic(CaroRelic relic)
        {
            if (relic == null) return;
            int refund = relic.cost / 2;
            _infoPopup?.Show(
                relic,
                $"Equipped ({relic.rarity}) · Drag outside tray or tap Sell for +{refund} coins",
                XOUIColors.Violet800,
                refund,
                () => SellEquippedRelic(relic));
        }

        private void SellEquippedRelic(CaroRelic relic)
        {
            if (relic == null) return;
            if (XORoguelikeRunManager.SellRelic(relic.type, out int refund))
            {
                _store.Coins += refund;
                _playSfx?.Invoke("chest");
                _spawnBanner?.Invoke($"Sold {relic.name}", $"+{refund} coins refunded!", XOUIColors.Amber600);
                _onEconomyUpdated?.Invoke();
                Refresh();
            }
        }

        private void OnBuyRelicClicked(CaroRelic relic)
        {
            if (XORoguelikeRunManager.HasRelic(relic.type)) return;

            if (XORoguelikeRunManager.EquippedRelics.Count >= XORoguelikeRunManager.MaxRelicSlots)
            {
                _playSfx?.Invoke("lose");
                _spawnBanner?.Invoke("Relic slots full!", "Sell an existing relic first to free up a slot.", XOProceduralAssets.ColCoral);
                return;
            }

            int price = XORoguelikeRunManager.GetRelicPrice(relic);
            if (_store.Coins < price)
            {
                _playSfx?.Invoke("lose");
                _spawnBanner?.Invoke("Not enough coins!", $"You need {price} coins for {relic.name}.", XOProceduralAssets.ColCoral);
                return;
            }

            if (XORoguelikeRunManager.EquipRelic(relic.type))
            {
                _store.Coins -= price;
                _playSfx?.Invoke("reward");
                _onEconomyUpdated?.Invoke();
                Refresh();
            }
        }

        private void OnRerollClicked()
        {
            _playSfx?.Invoke("click");
            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                "Reroll Caravan Relic Draft Offerings",
                onRewarded: () =>
                {
                    _rerollCount++;
                    _currentOffers = XORoguelikeRunManager.GetRandomRelicDraft(3, _rerollCount);
                    _playSfx?.Invoke("reward");
                    Refresh();
                });
        }

        private static void ClearChildren(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(container.GetChild(i).gameObject);
            }
        }
    }
}
