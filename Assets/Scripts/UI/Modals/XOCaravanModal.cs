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
        private readonly Action _onOpenRelicLibrary;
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
        private Button _healBtn;
        private Text _healBtnText;
        private Text _rerollBtnText;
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
            Action onDismissed = null,
            Action onOpenRelicLibrary = null)
        {
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _spawnBanner = spawnBanner;
            _onEconomyUpdated = onEconomyUpdated;
            _onContinueToNextFloor = onContinueToNextFloor;
            _infoPopup = infoPopup;
            _onDismissed = onDismissed;
            _onOpenRelicLibrary = onOpenRelicLibrary;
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
            rt.sizeDelta = new Vector2(940f, 920f);

            _titleText = XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconRelic, "Relic shop", 36, DismissModal, XOUIColors.Amber600);

            _caravanStatusText = XOUIBuilder.CreateText(rt, _font, "", 27, FontStyle.Bold, TextAnchor.MiddleCenter);
            _caravanStatusText.color = XOUIColors.Slate700;
            _caravanStatusText.resizeTextForBestFit = true;
            _caravanStatusText.resizeTextMinSize = 18;
            _caravanStatusText.resizeTextMaxSize = 27;
            RectTransform csRT = _caravanStatusText.rectTransform;
            csRT.anchorMin = new Vector2(0f, 1f);
            csRT.anchorMax = new Vector2(1f, 1f);
            csRT.pivot = new Vector2(0.5f, 1f);
            csRT.offsetMin = new Vector2(24f, -198f);
            csRT.offsetMax = new Vector2(-24f, -114f);

            // Offers list
            XOUIBuilder.CreateModalScrollView("CaravanOffers", rt, out RectTransform offerRT, out GameObject offersObj);
            offersObj.GetComponent<RectTransform>().offsetMin = new Vector2(24f, 348f);
            offersObj.GetComponent<RectTransform>().offsetMax = new Vector2(-24f, -206f);
            _offersContainer = offerRT;
            VerticalLayoutGroup offersLayout = offerRT.GetComponent<VerticalLayoutGroup>();
            if (offersLayout != null) offersLayout.spacing = 14f;

            _equippedTitle = XOUIBuilder.CreateText(rt, _font, "Equipped relics", 27, FontStyle.Bold, TextAnchor.LowerLeft);
            _equippedTitle.color = XOUIColors.Slate700;
            _equippedTitle.resizeTextForBestFit = true;
            _equippedTitle.resizeTextMinSize = 19;
            _equippedTitle.resizeTextMaxSize = 27;
            RectTransform etRT = _equippedTitle.rectTransform;
            etRT.anchorMin = new Vector2(0f, 0f);
            etRT.anchorMax = new Vector2(1f, 0f);
            etRT.pivot = new Vector2(0.5f, 0f);
            etRT.offsetMin = new Vector2(30f, 290f);
            etRT.offsetMax = new Vector2(-30f, 338f);

            GameObject eqRow = XOUIBuilder.CreateUIObject("EquippedRelicsRow", rt);
            RectTransform eqRT = eqRow.GetComponent<RectTransform>();
            eqRT.anchorMin = new Vector2(0f, 0f);
            eqRT.anchorMax = new Vector2(1f, 0f);
            eqRT.pivot = new Vector2(0.5f, 0f);
            eqRT.offsetMin = new Vector2(28f, 130f);
            eqRT.offsetMax = new Vector2(-28f, 282f);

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
            _sellDropZoneRT.anchorMin = new Vector2(0f, 0f);
            _sellDropZoneRT.anchorMax = new Vector2(1f, 0f);
            _sellDropZoneRT.pivot = new Vector2(0.5f, 0f);
            _sellDropZoneRT.offsetMin = new Vector2(28f, 286f);
            _sellDropZoneRT.offsetMax = new Vector2(-28f, 344f);
            _sellDropZoneImg = sellZone.AddComponent<Image>();
            _sellDropZoneImg.sprite = XOProceduralAssets.PillSprite;
            _sellDropZoneImg.type = Image.Type.Sliced;
            _sellDropZoneImg.color = XOUIColors.Amber500;
            _sellDropZoneImg.raycastTarget = false;
            _sellDropZoneText = XOUIBuilder.CreateText(_sellDropZoneRT, _font, "Drag here to sell", 28, FontStyle.Bold, TextAnchor.MiddleCenter);
            _sellDropZoneText.color = Color.white;
            sellZone.SetActive(false);

            // Bottom actions in a responsive 2-column row: reroll (rewarded ad) + next floor
            GameObject bottomRow = XOUIBuilder.CreateUIObject("CaravanBottomActions", rt);
            RectTransform brRT = bottomRow.GetComponent<RectTransform>();
            brRT.anchorMin = new Vector2(0f, 0f);
            brRT.anchorMax = new Vector2(1f, 0f);
            brRT.pivot = new Vector2(0.5f, 0f);
            brRT.offsetMin = new Vector2(26f, 22f);
            brRT.offsetMax = new Vector2(-26f, 118f);
            HorizontalLayoutGroup brHlg = bottomRow.AddComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 16f;
            brHlg.childControlWidth = true;
            brHlg.childControlHeight = true;
            brHlg.childForceExpandWidth = true;
            brHlg.childForceExpandHeight = true;

            Button rerollBtn = XOUIBuilder.CreateIcon3DButton(brRT, _font, XOProceduralAssets.IconVideoAd, "Reroll (Ad)", new Vector2(240f, 96f), XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, 27, centerContent: true);
            _rerollBtnText = rerollBtn.GetComponentInChildren<Text>();
            if (_rerollBtnText != null) { _rerollBtnText.resizeTextForBestFit = true; _rerollBtnText.resizeTextMinSize = 18; _rerollBtnText.resizeTextMaxSize = 27; }
            rerollBtn.onClick.AddListener(OnRerollClicked);

            _healBtn = XOUIBuilder.CreateIcon3DButton(brRT, _font, XOProceduralAssets.IconHeart, "Heal +35 (30c)", new Vector2(240f, 96f), XOProceduralAssets.ColCoral, Color.white, 26, centerContent: true);
            _healBtnText = _healBtn.GetComponentInChildren<Text>();
            if (_healBtnText != null) { _healBtnText.resizeTextForBestFit = true; _healBtnText.resizeTextMinSize = 17; _healBtnText.resizeTextMaxSize = 26; }
            _healBtn.onClick.AddListener(OnHealClicked);
            _healBtn.gameObject.SetActive(false);

            Button libBtn = XOUIBuilder.CreateIcon3DButton(brRT, _font, XOProceduralAssets.IconHint, "Library", new Vector2(200f, 96f), XOProceduralAssets.ColSky, Color.white, 27, centerContent: true);
            Text libTxt = libBtn.GetComponentInChildren<Text>();
            if (libTxt != null) { libTxt.resizeTextForBestFit = true; libTxt.resizeTextMinSize = 18; libTxt.resizeTextMaxSize = 27; }
            libBtn.onClick.AddListener(() => _onOpenRelicLibrary?.Invoke());

            Button nextFloorBtn = XOUIBuilder.CreateModernIconButton(brRT, _font, XOProceduralAssets.IconNewGame, "Next floor", new Vector2(260f, 96f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 30);
            XOUIBuilder.AttachButtonIconPulse(nextFloorBtn, 6f);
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
            bool isT2 = XORoguelikeRunManager.IsTower2Mode;
            if (_titleText != null) _titleText.text = "Relic Shop";

            if (_healBtn != null)
            {
                _healBtn.gameObject.SetActive(isT2);
                if (isT2)
                {
                    bool canHeal = XORoguelikeRunManager.PlayerHp < XORoguelikeRunManager.PlayerMaxHp && _store.Coins >= 30;
                    _healBtn.interactable = canHeal;
                    Image hImg = _healBtn.GetComponent<Image>();
                    if (hImg != null) hImg.color = canHeal ? XOProceduralAssets.ColCoral : XOProceduralAssets.ColTileEdge;
                    if (_healBtnText != null)
                        _healBtnText.text = XORoguelikeRunManager.PlayerHp >= XORoguelikeRunManager.PlayerMaxHp ? "HP Full" : "Heal +35 (30c)";
                }
            }
            if (_rerollBtnText != null)
            {
                _rerollBtnText.text = (isT2 && XORoguelikeRunManager.FreeRerollsAvailable > 0)
                    ? $"Free Reroll ({XORoguelikeRunManager.FreeRerollsAvailable})"
                    : "Reroll (Ad)";
            }

            if (_caravanStatusText != null)
            {
                string vitals = isT2
                    ? $"HP {XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp}"
                    : $"Hearts {XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives}";
                string text = $"Coins {_store.Coins} · {vitals}";
                if (_afterFloor)
                {
                    // Show what is coming so the shopper can buy a counter, as in Balatro's boss-blind preview.
                    TowerFloorBlind next = XORoguelikeRunManager.PeekNextBlind(out BossOmen omen);
                    if (next != null)
                    {
                        int hands = XORoguelikeRunManager.GetMoveLimit(next, _store.Coins);
                        string hpPart = isT2 ? $" · {XOTower2Combat.GetBossMaxHp(next.floorNumber)} HP" : "";
                        string gearName = FormatBossEquipment(next.botEquipment);
                        string gearPart = (!isT2 && !string.IsNullOrEmpty(gearName)) ? $" · {gearName}" : "";
                        string omenPart = omen == BossOmen.None ? "" : $" · {XOBossOmens.Name(omen)}";
                        text += $"\n<color=#B45309>Next: floor {next.floorNumber} · {next.bossName}{hpPart}{gearPart}{omenPart} · {hands} hands</color>";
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
            for (int idx = 0; idx < XORoguelikeRunManager.EquippedRelics.Count; idx++)
            {
                CaroRelicType rType = XORoguelikeRunManager.EquippedRelics[idx];
                CaroRelic relic = XORoguelikeRunManager.GetRelicData(rType);
                if (relic == null) continue;
                CreateEquippedChip(relic, idx);
                filled++;
            }
            for (int i = filled; i < slots; i++) CreateEmptySlot(i + 1);

            if (_equippedTitle != null)
            {
                string setNote = BuildEquippedSynergySummary();
                _equippedTitle.text = $"Equipped relics {XORoguelikeRunManager.EquippedRelics.Count}/{slots}{setNote}  <size=20><color=#64748B>tap inspect · drag reorder · drag out sell</color></size>";
            }
        }

        private static string BuildEquippedSynergySummary()
        {
            Func<CaroRelicType, bool> has = t => XORoguelikeRunManager.EquippedRelics.Contains(t);
            foreach (RelicArchetype arch in new[] { RelicArchetype.Attack, RelicArchetype.Defence, RelicArchetype.Economy, RelicArchetype.Terrain })
            {
                if (XORelicArchetypes.HasSet(has, arch))
                    return $"  <size=19><color=#059669>· {XORelicArchetypes.Name(arch)} Set ACTIVE ({XORelicArchetypes.SetBonusText(arch)})</color></size>";
            }
            foreach (RelicArchetype arch in new[] { RelicArchetype.Attack, RelicArchetype.Defence, RelicArchetype.Economy, RelicArchetype.Terrain })
            {
                int count = XORelicArchetypes.Count(has, arch);
                if (count == 2)
                    return $"  <size=19><color=#D97706>· {XORelicArchetypes.Name(arch)} {count}/{XORelicArchetypes.SetSize}</color></size>";
            }
            return "";
        }

        private void CreateOfferRow(CaroRelic relic)
        {
            GameObject row = XOUIBuilder.CreateUIObject("RelicOffer_" + relic.id, _offersContainer);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = 216f;
            le.preferredHeight = 216f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            Button rowInspectBtn = row.AddComponent<Button>();
            rowInspectBtn.transition = Selectable.Transition.None;
            rowInspectBtn.targetGraphic = bg;
            rowInspectBtn.onClick.AddListener(() =>
            {
                bool isOwned = XORoguelikeRunManager.EquippedRelics.Contains(relic.type);
                int inspectPrice = XORoguelikeRunManager.GetRelicPrice(relic);
                _infoPopup?.Show(
                    relic,
                    isOwned ? "Currently equipped" : $"Price: {inspectPrice} coins",
                    isOwned ? XOUIColors.Emerald600 : XOUIColors.Amber600);
            });

            RectTransform rowRT = row.GetComponent<RectTransform>();
            Color rarity = relic.GetRarityColor();

            // Rarity-tinted 3D puzzle pedestal behind the icon (pivot is left-center so x=18..114).
            GameObject tile = XOUIBuilder.CreateUIObject("IconTile", rowRT);
            RectTransform tileRT = tile.GetComponent<RectTransform>();
            tileRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            tileRT.anchoredPosition = new Vector2(20f, 4f);
            tileRT.sizeDelta = new Vector2(118f, 118f);
            Image tileImg = tile.AddComponent<Image>();
            tileImg.sprite = XOProceduralAssets.Button3DSprite;
            tileImg.type = Image.Type.Sliced;
            tileImg.color = Color.Lerp(rarity, Color.white, 0.52f);
            tileImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(tileRT, relic.GetIcon(), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(78f, 78f));

            // Height = 216px. Title band: -14..-78 (64px), Desc band: -86..-200 (114px) -> 8px guaranteed gap!
            Text title = XOUIBuilder.CreateText(rowRT, _font, relic.name, 36, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 25;
            title.resizeTextMaxSize = 36;
            title.rectTransform.offsetMin = new Vector2(156f, 138f);
            title.rectTransform.offsetMax = new Vector2(-262f, -14f);

            bool isT2 = XORoguelikeRunManager.IsTower2Mode;
            string rarityHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(rarity, Color.black, 0.35f));
            RelicArchetype arch = XORelicArchetypes.Of(relic.type);
            string archLabel = arch != RelicArchetype.None ? $" · {XORelicArchetypes.Name(arch)}" : "";
            string shapeTag = (isT2 && XOTower2Combat.IsShapeRelic(relic.type)) ? " · <color=#7C3AED>SHAPE</color>" : "";
            string descBody = XORoguelikeCatalog.GetRelicDescription(relic, isT2);
            Text desc = XOUIBuilder.CreateText(rowRT, _font, $"<color=#{rarityHex}>{relic.rarity}{archLabel}</color>{shapeTag}\n{descBody}", 29, FontStyle.Normal, TextAnchor.UpperLeft);
            desc.color = XOUIColors.Slate700;
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = 21;
            desc.resizeTextMaxSize = 29;
            desc.rectTransform.offsetMin = new Vector2(156f, 16f);
            desc.rectTransform.offsetMax = new Vector2(-262f, -86f);

            bool owned = XORoguelikeRunManager.EquippedRelics.Contains(relic.type);
            bool full = XORoguelikeRunManager.EquippedRelics.Count >= XORoguelikeRunManager.MaxRelicSlots;
            int price = XORoguelikeRunManager.GetRelicPrice(relic);
            bool affordable = _store.Coins >= price;
            bool canBuy = !owned && !full && affordable;

            Button buyBtn;
            if (owned || full)
            {
                buyBtn = XOUIBuilder.Create3DButton(rowRT, _font, owned ? "Equipped" : "Slots full", new Vector2(228f, 88f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColMuted, 28);
            }
            else
            {
                buyBtn = XOUIBuilder.CreateIcon3DButton(rowRT, _font, XOProceduralAssets.IconCoin, price.ToString(), new Vector2(228f, 88f),
                    canBuy ? XOProceduralAssets.ColMint : XOProceduralAssets.ColTileEdge,
                    canBuy ? XOProceduralAssets.ColInk : XOProceduralAssets.ColCoral, 30, centerContent: true);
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
            img.sprite = XOProceduralAssets.ModalTraySprite;
            img.type = Image.Type.Sliced;
            img.color = XOUIBuilder.ModalTrayMist;
            img.raycastTarget = false;

            Text label = XOUIBuilder.CreateText(slot.GetComponent<RectTransform>(), _font, $"Slot {slotNumber}", 25, FontStyle.Bold, TextAnchor.MiddleCenter);
            label.color = new Color(XOProceduralAssets.ColMuted.r, XOProceduralAssets.ColMuted.g, XOProceduralAssets.ColMuted.b, 0.72f);
        }

        private void CreateEquippedChip(CaroRelic relic, int slotIndex)
        {
            int refund = relic.cost / 2;
            GameObject slotObj = XOUIBuilder.CreateUIObject("EquippedRelic_" + relic.id, _equippedContainer);
            RectTransform cRT = slotObj.GetComponent<RectTransform>();

            Color rarityCol = relic.GetRarityColor();
            Image bg = slotObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.Lerp(rarityCol, Color.white, 0.85f);

            // Top-left slot number / combo pill (#1, #1*, x2) - clean pill, no awkward border stripe
            bool overclocked = slotIndex == 0 && XORoguelikeRunManager.EquippedRelics.Contains(CaroRelicType.OverclockCoil);
            bool mirrored = XORoguelikeRunManager.IsMirroredByPrism(relic.type);
            string slotTag = mirrored ? "x2" : (overclocked ? "#1*" : $"#{slotIndex + 1}");
            Color slotBgCol = (mirrored || overclocked) ? XOUIColors.Violet600 : new Color(0.86f, 0.89f, 0.95f, 0.92f);
            Color slotTxtCol = (mirrored || overclocked) ? Color.white : XOUIColors.Slate700;
            CreateSlotCornerPill(cRT, "SlotPill", slotTag, slotBgCol, slotTxtCol, topLeft: true);

            // Top-right sell refund pill (+25c)
            CreateSlotCornerPill(cRT, "RefundPill", $"+{refund}c", XOUIColors.Amber100, XOUIColors.Amber700, topLeft: false);

            // Centered circular Rarity Medallion pedestal cradling the Relic icon
            GameObject medallion = XOUIBuilder.CreateUIObject("IconMedallion", cRT);
            RectTransform mRT = medallion.GetComponent<RectTransform>();
            mRT.SetAnchor(new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f));
            mRT.anchoredPosition = Vector2.zero;
            mRT.sizeDelta = new Vector2(68f, 68f);
            Image mImg = medallion.AddComponent<Image>();
            mImg.sprite = XOProceduralAssets.CircleSprite;
            mImg.color = Color.Lerp(rarityCol, Color.white, 0.24f);
            mImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(mRT, relic.GetIcon(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));

            Text nTxt = XOUIBuilder.CreateText(cRT, _font, relic.name, 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            nTxt.color = XOProceduralAssets.ColInk;
            nTxt.resizeTextForBestFit = true;
            nTxt.resizeTextMinSize = 14;
            nTxt.resizeTextMaxSize = 22;
            nTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            nTxt.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            nTxt.rectTransform.offsetMin = new Vector2(8f, 8f);
            nTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);

            XORelicDragSlot dragSlot = slotObj.AddComponent<XORelicDragSlot>();
            dragSlot.Configure(
                relic,
                slotIndex,
                refund,
                CardRT,
                _equippedContainer,
                _sellDropZoneRT,
                _sellDropZoneImg,
                _sellDropZoneText,
                _font,
                InspectEquippedRelic,
                SellEquippedRelic,
                OnReorderEquippedRelic);
        }

        private void CreateSlotCornerPill(RectTransform parent, string name, string label, Color bgCol, Color txtCol, bool topLeft)
        {
            GameObject pill = XOUIBuilder.CreateUIObject(name, parent);
            RectTransform pRT = pill.GetComponent<RectTransform>();
            Vector2 corner = topLeft ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            pRT.SetAnchor(corner, corner);
            pRT.anchoredPosition = topLeft ? new Vector2(10f, -10f) : new Vector2(-10f, -10f);
            float w = Mathf.Clamp(24f + label.Length * 11f, 40f, 78f);
            pRT.sizeDelta = new Vector2(w, 28f);

            Image pBg = pill.AddComponent<Image>();
            pBg.sprite = XOProceduralAssets.PillSprite;
            pBg.type = Image.Type.Sliced;
            pBg.color = bgCol;
            pBg.raycastTarget = false;

            Text pTxt = XOUIBuilder.CreateText(pRT, _font, label, 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            pTxt.color = txtCol;
            pTxt.resizeTextForBestFit = true;
            pTxt.resizeTextMinSize = 11;
            pTxt.resizeTextMaxSize = 15;
            pTxt.raycastTarget = false;
        }

        private void OnReorderEquippedRelic(int fromIndex, int toIndex)
        {
            if (XORoguelikeRunManager.MoveRelicSlot(fromIndex, toIndex))
            {
                _playSfx?.Invoke("swap");
                Refresh();
            }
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
            if (XORoguelikeRunManager.EquippedRelics.Contains(relic.type)) return;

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

        private void OnHealClicked()
        {
            if (!XORoguelikeRunManager.IsTower2Mode) return;
            if (XORoguelikeRunManager.PlayerHp >= XORoguelikeRunManager.PlayerMaxHp || _store.Coins < 30)
            {
                _playSfx?.Invoke("lose");
                return;
            }
            _store.Coins -= 30;
            XORoguelikeRunManager.HealPlayer(35);
            _playSfx?.Invoke("reward");
            _spawnBanner?.Invoke("CAMPFIRE HEAL!", $"+35 HP restored ({XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp})!", XOProceduralAssets.ColMint);
            _onEconomyUpdated?.Invoke();
            Refresh();
        }

        private void OnRerollClicked()
        {
            _playSfx?.Invoke("click");
            if (XORoguelikeRunManager.IsTower2Mode && XORoguelikeRunManager.FreeRerollsAvailable > 0)
            {
                XORoguelikeRunManager.FreeRerollsAvailable--;
                _rerollCount++;
                _currentOffers = XORoguelikeRunManager.GetRandomRelicDraft(3, _rerollCount);
                _playSfx?.Invoke("reward");
                Refresh();
                if (RootObj != null && RootObj.activeInHierarchy)
                    RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
                return;
            }
            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                "Reroll Caravan Relic Draft Offerings",
                onRewarded: () =>
                {
                    _rerollCount++;
                    _currentOffers = XORoguelikeRunManager.GetRandomRelicDraft(3, _rerollCount);
                    _playSfx?.Invoke("reward");
                    Refresh();
                    if (RootObj != null && RootObj.activeInHierarchy)
                        RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
                });
        }

        private static string FormatBossEquipment(BotEquipmentType equip)
        {
            switch (equip)
            {
                case BotEquipmentType.FrostStaff: return "Frost Staff";
                case BotEquipmentType.FlameBlade: return "Flame Blade";
                case BotEquipmentType.ThornArmor: return "Thorn Armor";
                case BotEquipmentType.MirrorAegis: return "Mirror Aegis";
                case BotEquipmentType.ThunderHammer: return "Thunder Hammer";
                case BotEquipmentType.OmniCrown: return "Omni Crown";
                default: return string.Empty;
            }
        }

        private static void ClearChildren(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform ch = container.GetChild(i);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }
        }
    }
}
