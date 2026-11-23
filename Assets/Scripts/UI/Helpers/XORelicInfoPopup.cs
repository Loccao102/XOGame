using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Modern Floating-Crest detail dialog for any Caro Relic: rarity-colored hero cap,
    /// floating 3D relic medallion, centered rarity/archetype pill, airy effect text,
    /// highlighted Set Bonus card, and balanced Sell / Close actions.
    /// </summary>
    public sealed class XORelicInfoPopup
    {
        private readonly Font _font;
        private readonly Action<string> _playSfx;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private Image _headerCapImg;
        private Image _crestDiscImg;
        private Image _iconImg;
        private Text _nameText;
        private RectTransform _rarityPillRT;
        private Image _rarityPillImg;
        private Text _rarityText;
        private GameObject _shapeDiagramObj;
        private readonly Image[] _shapeCellBgs = new Image[9];
        private readonly Image[] _shapeCellIcons = new Image[9];
        private Text _shapeTitleText;
        private Text _shapeLegendText;
        private Text _descText;
        private GameObject _setBonusCardObj;
        private Text _setBonusText;
        private Text _statusText;
        private Button _sellBtn;
        private Image _sellBtnIconImg;
        private Text _sellBtnText;
        private Button _closeActionBtn;
        private Text _closeActionBtnText;
        private Action _onSellCallback;
        private Action<RectTransform, Vector2, Vector2> _onResizeModalCard;

        public XORelicInfoPopup(Font font, Action<string> playSfx)
        {
            _font = font;
            _playSfx = playSfx;
        }

        public void SetModalResizeCallback(Action<RectTransform, Vector2, Vector2> onResizeModalCard)
            => _onResizeModalCard = onResizeModalCard;

        /// <summary>Builds the reusable Relic Info overlay near the top of the UI hierarchy.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("RelicInfoPopup", canvasTransform, out RectTransform rt, Hide);
            CardRT = rt;
            rt.sizeDelta = new Vector2(880f, 650f);

            _nameText = XOUIBuilder.CreateHeroDialogHeader(
                rt, _font, XOProceduralAssets.IconRelic, "Relic", XOUIColors.Violet600,
                out _headerCapImg, out _crestDiscImg, out _iconImg,
                onClose: () => { _playSfx?.Invoke("click"); Hide(); });

            // Centered Rarity + Archetype pill directly below header
            GameObject rarityObj = XOUIBuilder.CreateUIObject("RarityPill", rt);
            _rarityPillRT = rarityObj.GetComponent<RectTransform>();
            _rarityPillRT.anchorMin = new Vector2(0.5f, 1f);
            _rarityPillRT.anchorMax = new Vector2(0.5f, 1f);
            _rarityPillRT.pivot = new Vector2(0.5f, 1f);
            _rarityPillRT.anchoredPosition = new Vector2(0f, -158f);
            _rarityPillRT.sizeDelta = new Vector2(400f, 50f);
            _rarityPillImg = rarityObj.AddComponent<Image>();
            _rarityPillImg.sprite = XOProceduralAssets.PillSprite;
            _rarityPillImg.type = Image.Type.Sliced;
            _rarityPillImg.raycastTarget = false;

            _rarityText = XOUIBuilder.CreateText(_rarityPillRT, _font, "Common", 27, FontStyle.Bold, TextAnchor.MiddleCenter);
            _rarityText.resizeTextForBestFit = true;
            _rarityText.resizeTextMinSize = 19;
            _rarityText.resizeTextMaxSize = 27;
            _rarityText.rectTransform.offsetMin = new Vector2(14f, 4f);
            _rarityText.rectTransform.offsetMax = new Vector2(-14f, -4f);

            // Mini 3x3 Shape Diagram card (shown ONLY for the 4 Tower 2.0 Shape Relics)
            BuildShapeDiagramCard(rt);

            // Airy effect description directly on clean warm ivory
            _descText = XOUIBuilder.CreateText(rt, _font, "", 33, FontStyle.Bold, TextAnchor.MiddleCenter);
            _descText.color = XOProceduralAssets.ColInk;
            _descText.lineSpacing = 1.24f;
            _descText.resizeTextForBestFit = true;
            _descText.resizeTextMinSize = 22;
            _descText.resizeTextMaxSize = 33;
            _descText.rectTransform.offsetMin = new Vector2(40f, 276f);
            _descText.rectTransform.offsetMax = new Vector2(-40f, -218f);

            // Soft-tinted Set Bonus card (auto-hidden when relic has no archetype set)
            _setBonusCardObj = XOUIBuilder.CreateUIObject("SetBonusCard", rt);
            RectTransform sbRT = _setBonusCardObj.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0f, 0f);
            sbRT.anchorMax = new Vector2(1f, 0f);
            sbRT.pivot = new Vector2(0.5f, 0f);
            sbRT.offsetMin = new Vector2(32f, 174f);
            sbRT.offsetMax = new Vector2(-32f, 266f);
            Image sbBg = _setBonusCardObj.AddComponent<Image>();
            sbBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            sbBg.type = Image.Type.Sliced;
            sbBg.color = XOUIColors.Slate50;
            sbBg.raycastTarget = false;

            _setBonusText = XOUIBuilder.CreateText(sbRT, _font, "", 27, FontStyle.Normal, TextAnchor.MiddleCenter);
            _setBonusText.color = XOUIColors.Slate700;
            _setBonusText.resizeTextForBestFit = true;
            _setBonusText.resizeTextMinSize = 20;
            _setBonusText.resizeTextMaxSize = 27;
            _setBonusText.rectTransform.offsetMin = new Vector2(20f, 10f);
            _setBonusText.rectTransform.offsetMax = new Vector2(-20f, -10f);

            // Status strip right above action buttons
            _statusText = XOUIBuilder.CreateText(rt, _font, "", 27, FontStyle.Bold, TextAnchor.MiddleCenter);
            _statusText.resizeTextForBestFit = true;
            _statusText.resizeTextMinSize = 20;
            _statusText.resizeTextMaxSize = 27;
            RectTransform stRT = _statusText.rectTransform;
            stRT.anchorMin = new Vector2(0f, 0f);
            stRT.anchorMax = new Vector2(1f, 0f);
            stRT.pivot = new Vector2(0.5f, 0f);
            stRT.offsetMin = new Vector2(32f, 122f);
            stRT.offsetMax = new Vector2(-32f, 166f);

            // Bottom action bar: Sell (centered icon CTA) + Close (refined Ghost pill)
            _sellBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconCoin, "Sell", new Vector2(400f, 84f), XOProceduralAssets.ColCoral, Color.white, 30);
            _sellBtnText = _sellBtn.GetComponentInChildren<Text>();
            Transform sellIco = _sellBtn.transform.Find("ContentRow/BtnIcon");
            if (sellIco == null) sellIco = _sellBtn.transform.Find("BtnIcon");
            if (sellIco != null) _sellBtnIconImg = sellIco.GetComponent<Image>();
            RectTransform sRT = _sellBtn.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0f);
            sRT.anchorMax = new Vector2(0.5f, 0f);
            sRT.pivot = new Vector2(0.5f, 0f);
            sRT.offsetMin = new Vector2(32f, 26f);
            sRT.offsetMax = new Vector2(-10f, 110f);
            _sellBtn.onClick.AddListener(() =>
            {
                Action cb = _onSellCallback;
                Hide();
                cb?.Invoke();
            });

            _closeActionBtn = XOUIBuilder.CreateModernGhostButton(rt, _font, "Close", new Vector2(400f, 84f), 30);
            _closeActionBtnText = _closeActionBtn.GetComponentInChildren<Text>();
            _closeActionBtn.onClick.AddListener(() => { _playSfx?.Invoke("click"); Hide(); });

            RootObj.SetActive(false);
        }

        /// <summary>Opens the info card for a relic with optional status note and Sell button callback.</summary>
        public void Show(CaroRelic relic, string statusNote = null, Color? statusColor = null, int sellRefundCoins = 0, Action onSell = null)
        {
            if (RootObj == null || relic == null) return;
            _playSfx?.Invoke("click");

            Color rarityCol = relic.GetRarityColor();
            if (_headerCapImg != null) _headerCapImg.color = Color.Lerp(rarityCol, XOProceduralAssets.ColInk, 0.08f);
            if (_crestDiscImg != null) _crestDiscImg.color = Color.Lerp(rarityCol, Color.white, 0.80f);
            if (_iconImg != null) _iconImg.sprite = relic.GetIcon();
            if (_nameText != null) _nameText.text = relic.name;

            _rarityPillImg.color = Color.Lerp(rarityCol, Color.white, 0.72f);
            RelicArchetype arch = XORelicArchetypes.Of(relic.type);
            _rarityText.text = arch != RelicArchetype.None
                ? $"{relic.rarity} · {XORelicArchetypes.Name(arch)}"
                : relic.rarity.ToString();
            _rarityText.color = Color.Lerp(rarityCol, XOProceduralAssets.ColInk, 0.55f);

            bool isTower2 = XORoguelikeRunManager.IsTower2Mode;
            _descText.text = XORoguelikeCatalog.GetRelicDescription(relic, isTower2);

            bool isShape = isTower2 && XOTower2Combat.IsShapeRelic(relic.type);
            if (_rarityPillRT != null) _rarityPillRT.sizeDelta = new Vector2(400f, 50f);
            Vector2 landSize = new Vector2(800f, isShape ? 760f : 680f);
            Vector2 portSize = new Vector2(900f, isShape ? 780f : 700f);
            if (_onResizeModalCard != null) _onResizeModalCard.Invoke(CardRT, landSize, portSize);
            else if (CardRT != null) CardRT.sizeDelta = portSize;
            if (_shapeDiagramObj != null)
            {
                _shapeDiagramObj.SetActive(isShape);
                if (isShape) UpdateShapeDiagram(relic.type);
            }

            string setBonus = XORelicArchetypes.SetBonusText(arch);
            bool hasSet = !string.IsNullOrEmpty(setBonus);
            if (_setBonusCardObj != null) _setBonusCardObj.SetActive(hasSet);
            if (hasSet && _setBonusText != null)
            {
                _setBonusText.text = $"<color=#0F172A>{XORelicArchetypes.Name(arch)} Set ({XORelicArchetypes.SetSize}):</color> {setBonus}";
            }
            _descText.rectTransform.offsetMin = new Vector2(40f, hasSet ? 276f : 178f);
            _descText.rectTransform.offsetMax = new Vector2(-40f, isShape ? -374f : -218f);

            bool hasStatus = !string.IsNullOrEmpty(statusNote);
            _statusText.gameObject.SetActive(hasStatus);
            if (hasStatus)
            {
                _statusText.text = statusNote;
                _statusText.color = statusColor ?? XOProceduralAssets.ColMuted;
            }

            _onSellCallback = onSell;
            bool canSell = onSell != null && sellRefundCoins > 0;
            _sellBtn.gameObject.SetActive(canSell);
            if (_sellBtnIconImg != null) _sellBtnIconImg.sprite = XOProceduralAssets.IconCoin;
            if (_closeActionBtnText != null) _closeActionBtnText.text = "Close";
            RectTransform closeRT = _closeActionBtn.GetComponent<RectTransform>();
            if (canSell)
            {
                if (_sellBtnText != null) _sellBtnText.text = $"Sell (+{sellRefundCoins}c)";
                closeRT.anchorMin = new Vector2(0.5f, 0f);
                closeRT.anchorMax = new Vector2(1f, 0f);
                closeRT.pivot = new Vector2(0.5f, 0f);
                closeRT.offsetMin = new Vector2(10f, 26f);
                closeRT.offsetMax = new Vector2(-32f, 110f);
            }
            else
            {
                closeRT.anchorMin = new Vector2(0f, 0f);
                closeRT.anchorMax = new Vector2(1f, 0f);
                closeRT.pivot = new Vector2(0.5f, 0f);
                closeRT.offsetMin = new Vector2(32f, 26f);
                closeRT.offsetMax = new Vector2(-32f, 110f);
            }

            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        /// <summary>
        /// Opens the floating-crest Dossier popup for a Tower Boss when the player taps the Boss portrait or any trait pill.
        /// </summary>
        public void ShowBoss(
            TowerFloorBlind baseBlind,
            TowerFloorBlind effective,
            BossOmen omen,
            int moveLimit,
            int coinReward,
            bool isT2,
            string gearName)
        {
            if (RootObj == null || effective == null) return;
            _playSfx?.Invoke("click");

            TowerFloorBlind ruleSource = baseBlind != null ? baseBlind : effective;
            Color accent = effective.mapAccentColor.ToUnityColor();

            if (_headerCapImg != null) _headerCapImg.color = Color.Lerp(accent, XOProceduralAssets.ColInk, 0.10f);
            if (_crestDiscImg != null) _crestDiscImg.color = Color.Lerp(accent, Color.white, 0.80f);
            if (_iconImg != null) _iconImg.sprite = XOBossVisuals.GetBossSprite(effective.floorNumber);
            if (_nameText != null) _nameText.text = effective.bossName;

            if (_rarityPillImg != null) _rarityPillImg.color = Color.Lerp(accent, Color.white, 0.74f);
            if (_rarityText != null)
            {
                _rarityText.text = $"Floor {effective.floorNumber} · {effective.bossTitle} · ELO {effective.bossElo}";
                _rarityText.color = XOProceduralAssets.ColInk;
            }

            if (_shapeDiagramObj != null) _shapeDiagramObj.SetActive(false);

            if (_rarityPillRT != null) _rarityPillRT.sizeDelta = new Vector2(560f, 52f);
            Vector2 landSize = new Vector2(820f, 700f);
            Vector2 portSize = new Vector2(920f, 740f);
            if (_onResizeModalCard != null) _onResizeModalCard.Invoke(CardRT, landSize, portSize);
            else if (CardRT != null) CardRT.sizeDelta = portSize;

            if (_descText != null)
            {
                _descText.text = $"<color=#0F172A>{ruleSource.blindName} ({effective.boardSize}×{effective.boardSize})</color>\n{ruleSource.blindDescription}";
                _descText.rectTransform.offsetMin = new Vector2(40f, 276f);
                _descText.rectTransform.offsetMax = new Vector2(-40f, -218f);
            }

            System.Text.StringBuilder traits = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(gearName))
            {
                traits.Append($"<color=#0F172A>{gearName}:</color> {XOBossVisuals.GetEquipmentDescription(effective.botEquipment)}");
            }
            bool hasBossCore = effective.floorNumber == 4 || effective.floorNumber == 7 || effective.floorNumber == 9 || effective.floorNumber == 10;
            if (hasBossCore)
            {
                if (traits.Length > 0) traits.Append("\n");
                traits.Append("<color=#6D28D9>Boss Core:</color> Surround the glowing Core on 3 sides to Stun Boss & silence Gear!");
            }
            if (omen != BossOmen.None)
            {
                if (traits.Length > 0) traits.Append("\n");
                traits.Append($"<color=#B45309>Omen ({XOBossOmens.Name(omen)}):</color> {XOBossOmens.Describe(omen)}");
            }
            if (isT2)
            {
                if (traits.Length > 0) traits.Append("\n");
                traits.Append($"<color=#047857>Boss HP:</color> {XOTower2Combat.GetBossMaxHp(effective.floorNumber)} HP");
            }
            if (traits.Length == 0)
            {
                traits.Append("<color=#0F172A>Starter Arena:</color> No extra Boss gear or Omen. Claim Gold & Lightning tiles early!");
            }

            if (_setBonusCardObj != null) _setBonusCardObj.SetActive(true);
            if (_setBonusText != null) _setBonusText.text = traits.ToString();

            if (_statusText != null)
            {
                _statusText.gameObject.SetActive(true);
                _statusText.text = $"{moveLimit} Hands  ·  Reward: +{coinReward} Coins  ·  {effective.mapName}";
                _statusText.color = XOUIColors.Emerald700;
            }

            _onSellCallback = null;
            if (_sellBtn != null) _sellBtn.gameObject.SetActive(false);
            if (_closeActionBtnText != null) _closeActionBtnText.text = "Close";
            if (_closeActionBtn != null)
            {
                RectTransform closeRT = _closeActionBtn.GetComponent<RectTransform>();
                closeRT.anchorMin = new Vector2(0f, 0f);
                closeRT.anchorMax = new Vector2(1f, 0f);
                closeRT.pivot = new Vector2(0.5f, 0f);
                closeRT.offsetMin = new Vector2(32f, 26f);
                closeRT.offsetMax = new Vector2(-32f, 110f);
            }

            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        /// <summary>
        /// Opens a confirmation dialog before resetting an active Tower Run when the player taps "New Run".
        /// </summary>
        public void ShowNewRunConfirm(int currentFloor, int equippedRelics, Action onConfirm)
        {
            if (RootObj == null) return;
            _playSfx?.Invoke("click");

            Color accent = XOProceduralAssets.ColLilac;
            if (_headerCapImg != null) _headerCapImg.color = Color.Lerp(accent, XOProceduralAssets.ColInk, 0.08f);
            if (_crestDiscImg != null) _crestDiscImg.color = Color.Lerp(accent, Color.white, 0.80f);
            if (_iconImg != null) _iconImg.sprite = XOProceduralAssets.IconNewGame;
            if (_nameText != null) _nameText.text = "Start New Run?";

            if (_rarityPillRT != null) _rarityPillRT.sizeDelta = new Vector2(540f, 52f);
            if (_rarityPillImg != null) _rarityPillImg.color = Color.Lerp(accent, Color.white, 0.74f);
            if (_rarityText != null)
            {
                _rarityText.text = $"Current Run: Floor {currentFloor}/{XORoguelikeCatalog.FloorCount}  ·  {equippedRelics}/4 Relics";
                _rarityText.color = XOProceduralAssets.ColInk;
            }

            if (_shapeDiagramObj != null) _shapeDiagramObj.SetActive(false);

            Vector2 landSize = new Vector2(820f, 700f);
            Vector2 portSize = new Vector2(920f, 740f);
            if (_onResizeModalCard != null) _onResizeModalCard.Invoke(CardRT, landSize, portSize);
            else if (CardRT != null) CardRT.sizeDelta = portSize;

            if (_descText != null)
            {
                _descText.text = "Reset your current Tower climb back to Floor 1 with a fresh random seed?";
                _descText.rectTransform.offsetMin = new Vector2(40f, 276f);
                _descText.rectTransform.offsetMax = new Vector2(-40f, -218f);
            }

            if (_setBonusCardObj != null) _setBonusCardObj.SetActive(true);
            if (_setBonusText != null)
            {
                _setBonusText.text = "<color=#E11D48>Warning:</color> Your current Floor progress and equipped Relics in this run will be reset.";
            }

            if (_statusText != null)
            {
                _statusText.gameObject.SetActive(true);
                _statusText.text = "Your Coins, Rank, Board Themes & Piece Skins are kept safe!";
                _statusText.color = XOUIColors.Emerald700;
            }

            _onSellCallback = onConfirm;
            if (_sellBtn != null)
            {
                _sellBtn.gameObject.SetActive(true);
                if (_sellBtnIconImg != null) _sellBtnIconImg.sprite = XOProceduralAssets.IconNewGame;
                if (_sellBtnText != null) _sellBtnText.text = "New Run";
            }
            if (_closeActionBtn != null)
            {
                if (_closeActionBtnText != null) _closeActionBtnText.text = "Cancel";
                RectTransform closeRT = _closeActionBtn.GetComponent<RectTransform>();
                closeRT.anchorMin = new Vector2(0.5f, 0f);
                closeRT.anchorMax = new Vector2(1f, 0f);
                closeRT.pivot = new Vector2(0.5f, 0f);
                closeRT.offsetMin = new Vector2(10f, 26f);
                closeRT.offsetMax = new Vector2(-32f, 110f);
            }

            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        public void Hide()
        {
            _onSellCallback = null;
            if (RootObj != null) RootObj.SetActive(false);
        }

        private void BuildShapeDiagramCard(RectTransform parent)
        {
            _shapeDiagramObj = XOUIBuilder.CreateUIObject("ShapeDiagramCard", parent);
            RectTransform dRT = _shapeDiagramObj.GetComponent<RectTransform>();
            dRT.anchorMin = new Vector2(0.5f, 1f);
            dRT.anchorMax = new Vector2(0.5f, 1f);
            dRT.pivot = new Vector2(0.5f, 1f);
            dRT.anchoredPosition = new Vector2(0f, -216f);
            dRT.sizeDelta = new Vector2(560f, 146f);

            Image cardBg = _shapeDiagramObj.AddComponent<Image>();
            cardBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = XOUIColors.Slate50;
            cardBg.raycastTarget = false;

            // Left recessed 3x3 mini board tray
            GameObject trayObj = XOUIBuilder.CreateUIObject("ShapeGridTray", dRT);
            RectTransform trayRT = trayObj.GetComponent<RectTransform>();
            trayRT.anchorMin = new Vector2(0f, 0.5f);
            trayRT.anchorMax = new Vector2(0f, 0.5f);
            trayRT.pivot = new Vector2(0f, 0.5f);
            trayRT.anchoredPosition = new Vector2(18f, 0f);
            trayRT.sizeDelta = new Vector2(124f, 124f);

            Image trayBg = trayObj.AddComponent<Image>();
            trayBg.sprite = XOProceduralAssets.ModalTraySprite;
            trayBg.type = Image.Type.Sliced;
            trayBg.color = XOUIColors.Slate100;
            trayBg.raycastTarget = false;

            GridLayoutGroup grid = trayObj.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.spacing = new Vector2(4f, 4f);
            grid.cellSize = new Vector2(34.5f, 34.5f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 9; i++)
            {
                GameObject cellObj = XOUIBuilder.CreateUIObject("ShapeCell_" + i, trayRT);
                Image cellBg = cellObj.AddComponent<Image>();
                cellBg.sprite = XOProceduralAssets.SoftCellSprite;
                cellBg.type = Image.Type.Sliced;
                cellBg.raycastTarget = false;
                _shapeCellBgs[i] = cellBg;

                GameObject iconObj = XOUIBuilder.CreateUIObject("PieceIcon", cellObj.transform);
                RectTransform iRT = iconObj.GetComponent<RectTransform>();
                iRT.anchorMin = new Vector2(0.14f, 0.14f);
                iRT.anchorMax = new Vector2(0.86f, 0.86f);
                iRT.offsetMin = Vector2.zero;
                iRT.offsetMax = Vector2.zero;
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.enabled = false;
                _shapeCellIcons[i] = iconImg;
            }

            // Right geometry title + legend
            _shapeTitleText = XOUIBuilder.CreateText(dRT, _font, "SHAPE PATTERN", 24, FontStyle.Bold, TextAnchor.LowerLeft);
            _shapeTitleText.color = XOProceduralAssets.ColInk;
            _shapeTitleText.resizeTextForBestFit = true;
            _shapeTitleText.resizeTextMinSize = 18;
            _shapeTitleText.resizeTextMaxSize = 24;
            _shapeTitleText.rectTransform.offsetMin = new Vector2(162f, 76f);
            _shapeTitleText.rectTransform.offsetMax = new Vector2(-20f, -18f);

            _shapeLegendText = XOUIBuilder.CreateText(dRT, _font, "", 21, FontStyle.Normal, TextAnchor.UpperLeft);
            _shapeLegendText.color = XOUIColors.Slate700;
            _shapeLegendText.lineSpacing = 1.2f;
            _shapeLegendText.resizeTextForBestFit = true;
            _shapeLegendText.resizeTextMinSize = 16;
            _shapeLegendText.resizeTextMaxSize = 21;
            _shapeLegendText.rectTransform.offsetMin = new Vector2(162f, 16f);
            _shapeLegendText.rectTransform.offsetMax = new Vector2(-20f, -76f);

            _shapeDiagramObj.SetActive(false);
        }

        private void UpdateShapeDiagram(CaroRelicType type)
        {
            // 0 = empty (soft ivory), 1 = player X (sky blue), 2 = enemy Boss O (coral)
            int[] pattern;
            string title;
            string legend;

            switch (type)
            {
                case CaroRelicType.CrossSigil:
                    pattern = new[] { 0, 1, 0,  1, 1, 1,  0, 1, 0 };
                    title = "PATTERN: + CROSS (5 STONES)";
                    legend = "Form a 5-stone plus with X.\nDeals burst DMG & grants +1 Turn (capped).";
                    break;
                case CaroRelicType.XBladeCrest:
                    pattern = new[] { 1, 0, 1,  0, 1, 0,  1, 0, 1 };
                    title = "PATTERN: × BLADE (5 STONES)";
                    legend = "Form a 5-stone diagonal X.\nDeals CRIT DMG & shatters 1 Boss O.";
                    break;
                case CaroRelicType.BastionSquare:
                    pattern = new[] { 1, 1, 0,  1, 1, 0,  0, 0, 0 };
                    title = "PATTERN: 2×2 SQUARE (4 STONES)";
                    legend = "Form a solid 2×2 block of X.\nGains Shield & clears the block.";
                    break;
                case CaroRelicType.EncircleRing:
                    pattern = new[] { 0, 1, 0,  1, 2, 1,  0, 1, 0 };
                    title = "PATTERN: ◇ ENCIRCLE (GO RING)";
                    legend = "Surround 1 Boss O on all 4 sides.\nDevours O, deals DMG & heals HP.";
                    break;
                default:
                    pattern = new[] { 0, 0, 0,  0, 0, 0,  0, 0, 0 };
                    title = "SHAPE PATTERN";
                    legend = "";
                    break;
            }

            if (_shapeTitleText != null) _shapeTitleText.text = title;
            if (_shapeLegendText != null) _shapeLegendText.text = legend;

            Color emptyCol = new Color(0.97f, 0.96f, 0.93f, 1f);
            Color xCellCol = XOUIColors.Sky200;
            Color oCellCol = XOUIColors.Rose200;

            for (int i = 0; i < 9; i++)
            {
                int v = pattern[i];
                if (_shapeCellBgs[i] != null)
                    _shapeCellBgs[i].color = v == 1 ? xCellCol : (v == 2 ? oCellCol : emptyCol);

                if (_shapeCellIcons[i] != null)
                {
                    _shapeCellIcons[i].enabled = v != 0;
                    if (v == 1)
                    {
                        _shapeCellIcons[i].sprite = XOProceduralAssets.XPieceSprite;
                        _shapeCellIcons[i].color = Color.white;
                    }
                    else if (v == 2)
                    {
                        _shapeCellIcons[i].sprite = XOProceduralAssets.OPieceSprite;
                        _shapeCellIcons[i].color = Color.white;
                    }
                }
            }
        }
    }
}
