using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Option B ("Boss Trading Card") Roguelike Tower Hub (1000x1480 Portrait / 1060x1240 Landscape):
    /// 1. Top Header + compact Floor/Vitals strip + 10-Boss Avatar Progress Rail
    ///    (active glowing boss portrait, conquered checkmarks, upcoming boss silhouettes, Floor 10 golden crown).
    /// 2. Collectible Boss Trading Card centered with tier-colored outer frame (Mint/Sky/Violet/Gold),
    ///    faceted Sapphire ELO gem (top-left), Golden Floor medallion (top-right), bespoke storybook biome art window,
    ///    large Boss Portrait sticker, parchment Scroll Name Ribbon, 5-dot Rule Box, and fixed-height stat pills.
    ///    Tapping the card opens the full Boss Dossier popup (XORelicInfoPopup.ShowBoss).
    /// 3. 4 Fanned Collectible Relic Mini-Cards (dashed empty cards -> rarity-framed equipped cards, drag-reorderable).
    /// 4. Chunky 3D FIGHT CTA + Shop / Relics / New Run (with confirmation dialog).
    /// </summary>
    public sealed class XOTowerModal
    {
        private const int SlotCount = 4;

        private static readonly float[] RelicFanAngles = { 5.0f, 1.6f, -1.6f, -5.0f };
        private static readonly float[] RelicFanYOffsets = { -8f, 4f, 4f, -8f };

        private readonly Font _font;
        private readonly Action<string> _playSfx;
        private readonly Action<int> _onStartFloorMatch;
        private readonly Action _onOpenCaravan;
        private readonly Action _onOpenRelicLibrary;
        private readonly XORelicInfoPopup _infoPopup;
        private readonly XOGameStateStore _store;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private Text _headerTitleText;
        private Text _floorStatusText;
        private Image _vitalsIconImg;
        private Text _vitalsText;

        private sealed class RailNodeView
        {
            public int floorNumber;
            public RectTransform glowRT;
            public Image glowImg;
            public RectTransform discRT;
            public Image discImg;
            public Image innerDiscImg;
            public Image avatarImg;
            public Image crownIcon;
            public Image checkBadgeImg;
            public Image coreGemImg;
        }
        private readonly List<RailNodeView> _railNodes = new List<RailNodeView>(10);

        // Collectible Boss Trading Card
        private Image _cardFrameImg;
        private Image _artBackdropImg;
        private Image _bossPortraitImg;
        private Text _eloValueText;
        private Text _floorBadgeText;
        private Text _bossNameText;
        private Text _shortRuleText;
        private RectTransform _traitPillsRowRT;
        private HorizontalLayoutGroup _traitPillsHLG;

        // Cached active floor inspection payload for tap-to-inspect Boss Dossier
        private TowerFloorBlind _cachedBaseBlind;
        private TowerFloorBlind _cachedEffectiveBlind;
        private BossOmen _cachedOmen;
        private int _cachedMoveLimit;
        private int _cachedCoinReward;
        private bool _cachedIsT2;
        private string _cachedGearName = "";

        // Fanned Relic Mini-Cards Section
        private Text _relicsHeaderText;
        private Text _relicHintText;
        private RectTransform _relicTrayRT;
        private RectTransform[] _relicSlotRTs;
        private string _transientNotice = "";

        // Bottom CTAs
        private Button _fightBtn;
        private Image _fightBtnImg;
        private Text _fightBtnText;

        private int _selectedFloor = 1;

        public XOTowerModal(
            Font font,
            Action<string> playSfx,
            Action<int> onStartFloorMatch,
            Action onOpenCaravan,
            Action onOpenRelicLibrary = null,
            XORelicInfoPopup infoPopup = null,
            XOGameStateStore store = null)
        {
            _font = font;
            _playSfx = playSfx;
            _onStartFloorMatch = onStartFloorMatch;
            _onOpenCaravan = onOpenCaravan;
            _onOpenRelicLibrary = onOpenRelicLibrary;
            _infoPopup = infoPopup;
            _store = store;
        }

        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("TowerModal", canvasTransform, out RectTransform card, () => RootObj.SetActive(false));
            CardRT = card;
            CardRT.sizeDelta = new Vector2(1000f, 1480f);

            // 1. Modal Header (0 .. -98)
            _headerTitleText = XOUIBuilder.CreateModalHeader(
                CardRT, _font, XOProceduralAssets.IconCrown, "Tower of Champions", 42,
                () =>
                {
                    _playSfx?.Invoke("click");
                    RootObj.SetActive(false);
                },
                XOProceduralAssets.ColLilac);

            // 2. Compact Floor & Vitals Status Strip (-102 .. -134)
            BuildTopStatusLine(CardRT);

            // 3. 10-Boss Avatar Progress Rail (-136 .. -232)
            BuildBossAvatarRail(CardRT);

            // 4. Middle Body (offsetMin y=194, offsetMax y=-234):
            //    - Collectible Boss Trading Card (~66%)
            //    - "tap to inspect" pill (~4%)
            //    - 4 Fanned Collectible Relic Mini-Cards (~29%)
            RectTransform middleBodyRT = CreateRect("MiddleBody", CardRT);
            FillParent(middleBodyRT, 24f, 194f, 24f, 234f);
            BuildBossTradingCard(middleBodyRT);
            BuildFannedRelicsSection(middleBodyRT);

            // 5. Primary FIGHT CTA (bottom 100 .. 188) & Secondary Row (bottom 16 .. 90)
            BuildBottomButtons(CardRT);

            RootObj.SetActive(false);
        }

        private void BuildTopStatusLine(RectTransform parent)
        {
            RectTransform lineRT = CreateRect("TopStatusLine", parent);
            lineRT.anchorMin = new Vector2(0f, 1f);
            lineRT.anchorMax = new Vector2(1f, 1f);
            lineRT.pivot = new Vector2(0.5f, 1f);
            lineRT.offsetMin = new Vector2(0f, -134f);
            lineRT.offsetMax = new Vector2(0f, -102f);

            RectTransform leftRT = CreateRect("FloorStatusBox", lineRT);
            leftRT.anchorMin = new Vector2(0f, 0f);
            leftRT.anchorMax = new Vector2(0.58f, 1f);
            leftRT.offsetMin = new Vector2(30f, 0f);
            leftRT.offsetMax = Vector2.zero;
            _floorStatusText = XOUIBuilder.CreateText(leftRT, _font, "Floor 1 / 10", 26, FontStyle.Normal, TextAnchor.MiddleLeft);
            FillParent(_floorStatusText);
            MakeBestFit(_floorStatusText, 18, 26);
            _floorStatusText.color = XOUIColors.Slate700;

            RectTransform rightRT = CreateRect("VitalsBox", lineRT);
            rightRT.anchorMin = new Vector2(0.58f, 0f);
            rightRT.anchorMax = new Vector2(1f, 1f);
            rightRT.offsetMin = Vector2.zero;
            rightRT.offsetMax = new Vector2(-30f, 0f);

            _vitalsIconImg = XOUIBuilder.CreateIconImage(rightRT, XOProceduralAssets.IconHeart, new Vector2(1f, 0.5f), new Vector2(-15f, 0f), new Vector2(28f, 28f));
            _vitalsText = XOUIBuilder.CreateText(rightRT, _font, "1/1", 26, FontStyle.Normal, TextAnchor.MiddleRight);
            FillParent(_vitalsText, 0f, 0f, 38f, 0f);
            MakeBestFit(_vitalsText, 18, 26);
            _vitalsText.color = XOUIColors.Rose600;
        }

        private void BuildBossAvatarRail(RectTransform parent)
        {
            RectTransform railRT = CreateRect("BossAvatarRail", parent);
            railRT.anchorMin = new Vector2(0f, 1f);
            railRT.anchorMax = new Vector2(1f, 1f);
            railRT.pivot = new Vector2(0.5f, 1f);
            railRT.offsetMin = new Vector2(0f, -232f);
            railRT.offsetMax = new Vector2(0f, -136f);

            RectTransform trackRT = CreateRect("TrackLine", railRT);
            trackRT.anchorMin = new Vector2(0.06f, 0.5f);
            trackRT.anchorMax = new Vector2(0.94f, 0.5f);
            trackRT.offsetMin = new Vector2(0f, -4f);
            trackRT.offsetMax = new Vector2(0f, 4f);
            Image trackImg = trackRT.gameObject.AddComponent<Image>();
            trackImg.sprite = XOProceduralAssets.PillSprite;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = XOUIColors.Slate200;

            RectTransform nodesRowRT = CreateRect("AvatarNodesRow", railRT);
            FillParent(nodesRowRT, 22f, 0f, 22f, 0f);
            HorizontalLayoutGroup row = nodesRowRT.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 4f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            row.childAlignment = TextAnchor.MiddleCenter;

            _railNodes.Clear();
            for (int f = 1; f <= XORoguelikeCatalog.FloorCount; f++)
            {
                int floorNum = f;
                RectTransform slotRT = CreateRect($"AvatarNode_{floorNum}", nodesRowRT);
                Image hitBg = slotRT.gameObject.AddComponent<Image>();
                hitBg.color = new Color(1f, 1f, 1f, 0.001f);
                Button nodeBtn = slotRT.gameObject.AddComponent<Button>();
                nodeBtn.targetGraphic = hitBg;
                AttachButtonFeedback(nodeBtn);
                nodeBtn.onClick.AddListener(() =>
                {
                    _playSfx?.Invoke("click");
                    _selectedFloor = floorNum;
                    Refresh();
                });

                // Soft luminous halo behind active node
                RectTransform glowRT = CreateRect("ActiveGlow", slotRT);
                glowRT.anchorMin = new Vector2(0.5f, 0.5f);
                glowRT.anchorMax = new Vector2(0.5f, 0.5f);
                glowRT.sizeDelta = new Vector2(96f, 96f);
                Image glowImg = glowRT.gameObject.AddComponent<Image>();
                glowImg.sprite = XOTowerCardAssets.AvatarRingGlowSprite;
                glowImg.color = XOProceduralAssets.ColMint;
                glowImg.raycastTarget = false;
                glowRT.gameObject.SetActive(false);

                // Outer ring disc
                RectTransform discRT = CreateRect("Disc", slotRT);
                discRT.anchorMin = new Vector2(0.5f, 0.5f);
                discRT.anchorMax = new Vector2(0.5f, 0.5f);
                discRT.sizeDelta = new Vector2(56f, 56f);
                Image discImg = discRT.gameObject.AddComponent<Image>();
                discImg.sprite = XOProceduralAssets.CircleSprite;
                discImg.color = XOUIColors.Slate200;
                discImg.raycastTarget = false;

                // Inner white/tinted avatar well
                RectTransform innerRT = CreateRect("InnerDisc", discRT);
                FillParent(innerRT, 6f, 6f, 6f, 6f);
                Image innerImg = innerRT.gameObject.AddComponent<Image>();
                innerImg.sprite = XOProceduralAssets.CircleSprite;
                innerImg.color = XOUIColors.Slate100;
                innerImg.raycastTarget = false;

                // Boss mini portrait (shown in full color when active/scouted/cleared, silhouette when locked)
                GameObject avaObj = XOUIBuilder.CreateUIObject("BossMiniAvatar", innerRT);
                RectTransform avaRT = avaObj.GetComponent<RectTransform>();
                FillParent(avaRT, 4f, 4f, 4f, 4f);
                Image avatarImg = avaObj.AddComponent<Image>();
                avatarImg.sprite = XOBossVisuals.GetBossSprite(floorNum);
                avatarImg.preserveAspect = true;
                avatarImg.raycastTarget = false;

                // Floor 10 golden crown icon
                Image crownImg = null;
                if (floorNum == XORoguelikeCatalog.FloorCount)
                {
                    GameObject crObj = XOUIBuilder.CreateUIObject("SummitCrown", innerRT);
                    RectTransform crRT = crObj.GetComponent<RectTransform>();
                    FillParent(crRT, 6f, 6f, 6f, 6f);
                    crownImg = crObj.AddComponent<Image>();
                    crownImg.sprite = XOProceduralAssets.IconCrown;
                    crownImg.preserveAspect = true;
                    crownImg.raycastTarget = false;
                }

                // Emerald checkmark badge for conquered floors
                RectTransform chkRT = CreateRect("CheckBadge", discRT);
                chkRT.anchorMin = new Vector2(1f, 0f);
                chkRT.anchorMax = new Vector2(1f, 0f);
                chkRT.pivot = new Vector2(0.75f, 0.25f);
                chkRT.sizeDelta = new Vector2(24f, 24f);
                Image checkImg = chkRT.gameObject.AddComponent<Image>();
                checkImg.sprite = XOTowerCardAssets.CheckmarkBadgeSprite;
                checkImg.preserveAspect = true;
                checkImg.raycastTarget = false;
                chkRT.gameObject.SetActive(false);

                // Boss Core purple gem indicator for floors 4, 7, 9
                Image coreGem = null;
                if (floorNum == 4 || floorNum == 7 || floorNum == 9)
                {
                    RectTransform gemRT = CreateRect("CoreGem", discRT);
                    gemRT.anchorMin = new Vector2(1f, 1f);
                    gemRT.anchorMax = new Vector2(1f, 1f);
                    gemRT.pivot = new Vector2(0.72f, 0.72f);
                    gemRT.sizeDelta = new Vector2(15f, 15f);
                    coreGem = gemRT.gameObject.AddComponent<Image>();
                    coreGem.sprite = XOProceduralAssets.CircleSprite;
                    coreGem.color = XOUIColors.Purple600;
                    coreGem.raycastTarget = false;
                }

                _railNodes.Add(new RailNodeView
                {
                    floorNumber = floorNum,
                    glowRT = glowRT,
                    glowImg = glowImg,
                    discRT = discRT,
                    discImg = discImg,
                    innerDiscImg = innerImg,
                    avatarImg = avatarImg,
                    crownIcon = crownImg,
                    checkBadgeImg = checkImg,
                    coreGemImg = coreGem
                });
            }
        }

        private void BuildBossTradingCard(RectTransform middleBodyRT)
        {
            // Upper 66% of MiddleBody holds the tilted Collectible Boss Trading Card
            RectTransform stageRT = CreateRect("TradingCardStage", middleBodyRT);
            stageRT.anchorMin = new Vector2(0f, 0.34f);
            stageRT.anchorMax = new Vector2(1f, 1f);
            stageRT.offsetMin = Vector2.zero;
            stageRT.offsetMax = Vector2.zero;

            // Centered collectible card with juicy -1.4 degree tilt (664px wide, safely inside 952px+ MiddleBody)
            RectTransform cardRT = CreateRect("TradingCardRoot", stageRT);
            cardRT.anchorMin = new Vector2(0.5f, 0.03f);
            cardRT.anchorMax = new Vector2(0.5f, 0.96f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.sizeDelta = new Vector2(664f, 0f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.localEulerAngles = new Vector3(0f, 0f, -1.4f);

            // Soft elevation shadow behind the trading card
            RectTransform shadowRT = CreateRect("TradingCardShadow", cardRT);
            FillParent(shadowRT, -20f, -26f, -20f, -10f);
            Image shadowImg = shadowRT.gameObject.AddComponent<Image>();
            shadowImg.sprite = XOProceduralAssets.ModalShadowSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(1f, 1f, 1f, 0.78f);
            shadowImg.raycastTarget = false;

            // Thick tier-colored outer frame (Mint / Sky / Violet / Gold)
            _cardFrameImg = cardRT.gameObject.AddComponent<Image>();
            _cardFrameImg.sprite = XOTowerCardAssets.TradingCardFrameSprite;
            _cardFrameImg.type = Image.Type.Sliced;
            _cardFrameImg.color = XOTowerCardAssets.GetTierBorderColor(1);

            Button cardBtn = cardRT.gameObject.AddComponent<Button>();
            cardBtn.targetGraphic = _cardFrameImg;
            AttachButtonFeedback(cardBtn);
            cardBtn.onClick.AddListener(InspectSelectedBoss);

            // Inner warm cream parchment card face
            RectTransform innerFaceRT = CreateRect("CardInnerFace", cardRT);
            FillParent(innerFaceRT, 18f, 18f, 18f, 18f);
            Image innerFaceImg = innerFaceRT.gameObject.AddComponent<Image>();
            innerFaceImg.sprite = XOProceduralAssets.RoundedRectSprite;
            innerFaceImg.type = Image.Type.Sliced;
            innerFaceImg.color = new Color(1.0f, 0.992f, 0.965f, 1f);
            innerFaceImg.raycastTarget = false;

            // 1. Illustrated Storybook Biome Art Window (top 55% of inner card face: 0.43 .. 0.98)
            RectTransform artWinRT = CreateRect("BiomeArtWindow", innerFaceRT);
            artWinRT.anchorMin = new Vector2(0f, 0.43f);
            artWinRT.anchorMax = new Vector2(1f, 0.98f);
            artWinRT.offsetMin = new Vector2(12f, 0f);
            artWinRT.offsetMax = new Vector2(-12f, -10f);

            _artBackdropImg = artWinRT.gameObject.AddComponent<Image>();
            _artBackdropImg.sprite = XOTowerCardAssets.GetBiomeBackdropSprite(XOProceduralAssets.ColMint, 1);
            _artBackdropImg.color = Color.white;
            _artBackdropImg.raycastTarget = false;

            // Giant centered Boss Portrait Sticker inside Art Window
            GameObject bossObj = XOUIBuilder.CreateUIObject("BossPortraitSticker", artWinRT);
            RectTransform bossRT = bossObj.GetComponent<RectTransform>();
            bossRT.anchorMin = new Vector2(0.16f, 0.14f);
            bossRT.anchorMax = new Vector2(0.84f, 0.96f);
            bossRT.offsetMin = Vector2.zero;
            bossRT.offsetMax = Vector2.zero;
            _bossPortraitImg = bossObj.AddComponent<Image>();
            _bossPortraitImg.sprite = XOBossVisuals.GetBossSprite(1);
            _bossPortraitImg.preserveAspect = true;
            _bossPortraitImg.raycastTarget = false;
            Shadow portraitShadow = bossObj.AddComponent<Shadow>();
            portraitShadow.effectColor = new Color(0.06f, 0.12f, 0.20f, 0.28f);
            portraitShadow.effectDistance = new Vector2(0f, -6f);
            XOPulseAnim bossPulse = bossObj.AddComponent<XOPulseAnim>();
            bossPulse.scaleAmount = 0.042f;
            bossPulse.tiltDegrees = 2.4f;
            bossPulse.speed = 2.3f;

            // 2. Parchment Scroll Name Ribbon straddling bottom of Art Window (0.34 .. 0.49)
            RectTransform ribbonRT = CreateRect("NameRibbon", innerFaceRT);
            ribbonRT.anchorMin = new Vector2(0f, 0.34f);
            ribbonRT.anchorMax = new Vector2(1f, 0.49f);
            ribbonRT.offsetMin = new Vector2(-22f, 0f);
            ribbonRT.offsetMax = new Vector2(22f, 0f);
            Image ribbonImg = ribbonRT.gameObject.AddComponent<Image>();
            ribbonImg.sprite = XOTowerCardAssets.RibbonBannerSprite;
            ribbonImg.type = Image.Type.Sliced;
            ribbonImg.color = Color.white;
            ribbonImg.raycastTarget = false;

            _bossNameText = XOUIBuilder.CreateText(ribbonRT, _font, "Apprentice Nova", 40, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(_bossNameText, 64f, 8f, 64f, 4f);
            MakeBestFit(_bossNameText, 24, 40);
            _bossNameText.color = XOProceduralAssets.ColInk;

            // 3. Warm Sand Rule Box with 5-Dot Gomoku Icon (0.175 .. 0.325)
            RectTransform ruleBoxRT = CreateRect("RuleBox", innerFaceRT);
            ruleBoxRT.anchorMin = new Vector2(0f, 0.175f);
            ruleBoxRT.anchorMax = new Vector2(1f, 0.325f);
            ruleBoxRT.offsetMin = new Vector2(14f, 0f);
            ruleBoxRT.offsetMax = new Vector2(-14f, 0f);
            Image ruleBoxImg = ruleBoxRT.gameObject.AddComponent<Image>();
            ruleBoxImg.sprite = XOProceduralAssets.RoundedRectSprite;
            ruleBoxImg.type = Image.Type.Sliced;
            ruleBoxImg.color = new Color(0.955f, 0.928f, 0.870f, 1f);
            ruleBoxImg.raycastTarget = false;

            XOUIBuilder.CreateIconImage(ruleBoxRT, XOTowerCardAssets.FiveDotRuleIconSprite, new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(54f, 38f));

            RectTransform ruleTxtBoxRT = CreateRect("RuleTextBox", ruleBoxRT);
            FillParent(ruleTxtBoxRT, 78f, 4f, 14f, 4f);
            _shortRuleText = XOUIBuilder.CreateText(ruleTxtBoxRT, _font, "Connect 5 to win", 27, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(_shortRuleText);
            MakeBestFit(_shortRuleText, 18, 27);
            _shortRuleText.color = new Color(0.36f, 0.26f, 0.14f, 1f);

            // 4. Bottom Fixed-Height Stat Pills Row inside Card (0.025 .. 0.155)
            _traitPillsRowRT = CreateRect("TraitPillsRow", innerFaceRT);
            _traitPillsRowRT.anchorMin = new Vector2(0f, 0.025f);
            _traitPillsRowRT.anchorMax = new Vector2(1f, 0.155f);
            _traitPillsRowRT.offsetMin = new Vector2(10f, 0f);
            _traitPillsRowRT.offsetMax = new Vector2(-10f, 0f);

            _traitPillsHLG = _traitPillsRowRT.gameObject.AddComponent<HorizontalLayoutGroup>();
            _traitPillsHLG.spacing = 10f;
            _traitPillsHLG.childAlignment = TextAnchor.MiddleCenter;
            _traitPillsHLG.childControlWidth = true;
            _traitPillsHLG.childControlHeight = true;
            _traitPillsHLG.childForceExpandWidth = false;
            _traitPillsHLG.childForceExpandHeight = false;

            // 5. Top-Left Faceted Sapphire ELO Gem Badge straddling corner
            RectTransform eloGemRT = CreateRect("EloGemBadge", cardRT);
            eloGemRT.anchorMin = new Vector2(0f, 1f);
            eloGemRT.anchorMax = new Vector2(0f, 1f);
            eloGemRT.pivot = new Vector2(0.5f, 0.5f);
            eloGemRT.anchoredPosition = new Vector2(52f, -44f);
            eloGemRT.sizeDelta = new Vector2(116f, 116f);
            Image eloGemImg = eloGemRT.gameObject.AddComponent<Image>();
            eloGemImg.sprite = XOTowerCardAssets.EloGemBadgeSprite;
            eloGemImg.preserveAspect = true;
            eloGemImg.raycastTarget = false;

            RectTransform eloLblBox = CreateRect("EloLabelBox", eloGemRT);
            eloLblBox.anchorMin = new Vector2(0.14f, 0.56f);
            eloLblBox.anchorMax = new Vector2(0.86f, 0.84f);
            eloLblBox.offsetMin = Vector2.zero;
            eloLblBox.offsetMax = Vector2.zero;
            Text eloLbl = XOUIBuilder.CreateText(eloLblBox, _font, "ELO", 19, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(eloLbl);
            MakeBestFit(eloLbl, 13, 19);
            eloLbl.color = new Color(0.92f, 0.98f, 1f, 0.95f);

            RectTransform eloValBox = CreateRect("EloValueBox", eloGemRT);
            eloValBox.anchorMin = new Vector2(0.10f, 0.18f);
            eloValBox.anchorMax = new Vector2(0.90f, 0.58f);
            eloValBox.offsetMin = Vector2.zero;
            eloValBox.offsetMax = Vector2.zero;
            _eloValueText = XOUIBuilder.CreateText(eloValBox, _font, "650", 31, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(_eloValueText);
            MakeBestFit(_eloValueText, 18, 31);
            _eloValueText.color = Color.white;
            Shadow eloSh = _eloValueText.gameObject.AddComponent<Shadow>();
            eloSh.effectColor = new Color(0.05f, 0.14f, 0.36f, 0.55f);
            eloSh.effectDistance = new Vector2(0f, -2f);

            // 6. Top-Right Golden Floor Medallion straddling corner
            RectTransform medalRT = CreateRect("FloorMedallion", cardRT);
            medalRT.anchorMin = new Vector2(1f, 1f);
            medalRT.anchorMax = new Vector2(1f, 1f);
            medalRT.pivot = new Vector2(0.5f, 0.5f);
            medalRT.anchoredPosition = new Vector2(-46f, -40f);
            medalRT.sizeDelta = new Vector2(102f, 102f);
            Image medalImg = medalRT.gameObject.AddComponent<Image>();
            medalImg.sprite = XOTowerCardAssets.FloorMedallionSprite;
            medalImg.preserveAspect = true;
            medalImg.raycastTarget = false;

            _floorBadgeText = XOUIBuilder.CreateText(medalRT, _font, "1", 42, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(_floorBadgeText, 14f, 12f, 14f, 12f);
            MakeBestFit(_floorBadgeText, 24, 42);
            _floorBadgeText.color = new Color(0.47f, 0.21f, 0.04f, 1f);

            // 7. Subtle "tap to inspect" Pill right beneath the Trading Card
            RectTransform tapPillRT = CreateRect("TapInspectPill", middleBodyRT);
            tapPillRT.anchorMin = new Vector2(0.5f, 0.295f);
            tapPillRT.anchorMax = new Vector2(0.5f, 0.335f);
            tapPillRT.pivot = new Vector2(0.5f, 0.5f);
            tapPillRT.sizeDelta = new Vector2(226f, 0f);
            tapPillRT.anchoredPosition = Vector2.zero;
            Image tapBg = tapPillRT.gameObject.AddComponent<Image>();
            tapBg.sprite = XOProceduralAssets.PillSprite;
            tapBg.type = Image.Type.Sliced;
            tapBg.color = new Color(0.92f, 0.90f, 0.85f, 1f);

            Button tapBtn = tapPillRT.gameObject.AddComponent<Button>();
            tapBtn.targetGraphic = tapBg;
            tapBtn.onClick.AddListener(InspectSelectedBoss);

            Text tapTxt = XOUIBuilder.CreateText(tapPillRT, _font, "tap to inspect", 21, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(tapTxt, 12f, 2f, 12f, 2f);
            MakeBestFit(tapTxt, 15, 21);
            tapTxt.color = XOUIColors.Slate600;
        }

        private void BuildFannedRelicsSection(RectTransform middleBodyRT)
        {
            // Bottom 29% of MiddleBody: Relics Header + 4 Fanned Collectible Relic Mini-Cards
            RectTransform relicsSectionRT = CreateRect("RelicsFanSection", middleBodyRT);
            relicsSectionRT.anchorMin = new Vector2(0f, 0f);
            relicsSectionRT.anchorMax = new Vector2(1f, 0.285f);
            relicsSectionRT.offsetMin = Vector2.zero;
            relicsSectionRT.offsetMax = Vector2.zero;

            // Compact Header Bar (top 20%: 0.80 .. 1.00)
            RectTransform headerRT = CreateRect("RelicsHeader", relicsSectionRT);
            headerRT.anchorMin = new Vector2(0f, 0.80f);
            headerRT.anchorMax = new Vector2(1f, 1f);
            headerRT.offsetMin = Vector2.zero;
            headerRT.offsetMax = Vector2.zero;

            RectTransform titleBoxRT = CreateRect("RelicsTitleBox", headerRT);
            titleBoxRT.anchorMin = new Vector2(0f, 0f);
            titleBoxRT.anchorMax = new Vector2(0.45f, 1f);
            titleBoxRT.offsetMin = new Vector2(12f, 0f);
            titleBoxRT.offsetMax = Vector2.zero;
            _relicsHeaderText = XOUIBuilder.CreateText(titleBoxRT, _font, "Relics  0/4", 27, FontStyle.Normal, TextAnchor.MiddleLeft);
            FillParent(_relicsHeaderText);
            MakeBestFit(_relicsHeaderText, 19, 27);
            _relicsHeaderText.color = XOProceduralAssets.ColInk;

            RectTransform hintBoxRT = CreateRect("RelicHintBox", headerRT);
            hintBoxRT.anchorMin = new Vector2(0.45f, 0f);
            hintBoxRT.anchorMax = new Vector2(1f, 1f);
            hintBoxRT.offsetMin = Vector2.zero;
            hintBoxRT.offsetMax = new Vector2(-12f, 0f);
            _relicHintText = XOUIBuilder.CreateText(hintBoxRT, _font, "Tap + for Relic Shop", 22, FontStyle.Normal, TextAnchor.MiddleRight);
            FillParent(_relicHintText);
            MakeBestFit(_relicHintText, 16, 22);
            _relicHintText.color = XOUIColors.Slate600;

            // 4 Fanned Collectible Relic Cards (bottom 78%: 0.00 .. 0.78)
            _relicTrayRT = CreateRect("DirectRelicsRow", relicsSectionRT);
            _relicTrayRT.anchorMin = new Vector2(0f, 0f);
            _relicTrayRT.anchorMax = new Vector2(1f, 0.78f);
            _relicTrayRT.offsetMin = new Vector2(36f, 6f);
            _relicTrayRT.offsetMax = new Vector2(-36f, -4f);

            HorizontalLayoutGroup trayHLG = _relicTrayRT.gameObject.AddComponent<HorizontalLayoutGroup>();
            trayHLG.spacing = 24f;
            trayHLG.childControlWidth = true;
            trayHLG.childControlHeight = true;
            trayHLG.childForceExpandWidth = true;
            trayHLG.childForceExpandHeight = true;

            _relicSlotRTs = new RectTransform[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                _relicSlotRTs[i] = CreateRect($"RelicSlot_{i}", _relicTrayRT);
            }
        }

        private void BuildBottomButtons(RectTransform parent)
        {
            // Primary FIGHT CTA (100 .. 188 from bottom, 88px tall, 38pt)
            _fightBtn = XOUIBuilder.CreateIcon3DButton(
                parent, _font, XOProceduralAssets.IconNewGame, "FIGHT FLOOR 1",
                new Vector2(952f, 88f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 38, true);
            RectTransform fRT = _fightBtn.GetComponent<RectTransform>();
            fRT.anchorMin = new Vector2(0f, 0f);
            fRT.anchorMax = new Vector2(1f, 0f);
            fRT.pivot = new Vector2(0.5f, 0f);
            fRT.offsetMin = new Vector2(24f, 100f);
            fRT.offsetMax = new Vector2(-24f, 188f);

            _fightBtnImg = _fightBtn.GetComponent<Image>();
            _fightBtnText = _fightBtn.GetComponentInChildren<Text>();
            MakeBestFit(_fightBtnText, 26, 38);
            XOUIBuilder.AttachButtonIconPulse(_fightBtn, 6f);
            _fightBtn.onClick.AddListener(OnPrimaryCtaClicked);

            // Secondary Row: Shop · Relics · New Run (16 .. 90 from bottom, 74px tall, 29pt)
            RectTransform secBarRT = CreateRect("SecondaryButtonsRow", parent);
            secBarRT.anchorMin = new Vector2(0f, 0f);
            secBarRT.anchorMax = new Vector2(1f, 0f);
            secBarRT.pivot = new Vector2(0.5f, 0f);
            secBarRT.offsetMin = new Vector2(24f, 16f);
            secBarRT.offsetMax = new Vector2(-24f, 90f);

            HorizontalLayoutGroup hlg = secBarRT.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button shopBtn = XOUIBuilder.CreateModernIconButton(
                secBarRT, _font, XOProceduralAssets.IconRelic, "Shop",
                new Vector2(304f, 74f), XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, 29, softSurface: false);
            MakeBestFit(shopBtn.GetComponentInChildren<Text>(), 20, 29);
            XOUIBuilder.AttachButtonIconPulse(shopBtn, 5f);
            shopBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                RootObj.SetActive(false);
                _onOpenCaravan?.Invoke();
            });

            Button relicsBtn = XOUIBuilder.CreateModernIconButton(
                secBarRT, _font, XOProceduralAssets.IconHint, "Relics",
                new Vector2(304f, 74f), XOProceduralAssets.ColSky, Color.white, 29, softSurface: false);
            MakeBestFit(relicsBtn.GetComponentInChildren<Text>(), 20, 29);
            XOUIBuilder.AttachButtonIconPulse(relicsBtn, 5f);
            relicsBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                _onOpenRelicLibrary?.Invoke();
            });

            Button newRunBtn = XOUIBuilder.CreateModernIconButton(
                secBarRT, _font, XOProceduralAssets.IconNewGame, "New Run",
                new Vector2(304f, 74f), XOProceduralAssets.ColLilac, Color.white, 29, softSurface: false);
            MakeBestFit(newRunBtn.GetComponentInChildren<Text>(), 20, 29);
            XOUIBuilder.AttachButtonIconPulse(newRunBtn, 5f);
            newRunBtn.onClick.AddListener(OnNewRunClicked);
        }

        private void OnNewRunClicked()
        {
            if (_infoPopup != null)
            {
                int currentFloor = Mathf.Clamp(XORoguelikeRunManager.CurrentFloor, 1, XORoguelikeCatalog.FloorCount);
                int equippedCount = XORoguelikeRunManager.EquippedRelics != null ? XORoguelikeRunManager.EquippedRelics.Count : 0;
                _infoPopup.ShowNewRunConfirm(
                    currentFloor,
                    equippedCount,
                    onConfirm: () =>
                    {
                        _playSfx?.Invoke("click");
                        _transientNotice = "New Run started!";
                        XORoguelikeRunManager.StartNewRun();
                        _selectedFloor = XORoguelikeRunManager.CurrentFloor;
                        Refresh();
                    });
                return;
            }

            _playSfx?.Invoke("click");
            _transientNotice = "";
            XORoguelikeRunManager.StartNewRun();
            _selectedFloor = XORoguelikeRunManager.CurrentFloor;
            Refresh();
        }

        public void Open()
        {
            if (RootObj == null)
            {
                return;
            }

            if (!XORoguelikeRunManager.IsRunActive)
            {
                XORoguelikeRunManager.StartNewRun();
            }

            _transientNotice = "";
            _selectedFloor = Mathf.Clamp(XORoguelikeRunManager.CurrentFloor, 1, XORoguelikeCatalog.FloorCount);
            Refresh();
            RootObj.SetActive(true);
        }

        public void Refresh()
        {
            if (RootObj == null)
            {
                return;
            }

            if (!XORoguelikeRunManager.IsRunActive)
            {
                XORoguelikeRunManager.StartNewRun();
            }

            bool isT2 = XORoguelikeRunManager.IsTower2Mode;
            int currentFloor = Mathf.Clamp(XORoguelikeRunManager.CurrentFloor, 1, XORoguelikeCatalog.FloorCount);
            _selectedFloor = Mathf.Clamp(_selectedFloor, 1, XORoguelikeCatalog.FloorCount);

            if (_headerTitleText != null)
            {
                _headerTitleText.text = isT2 ? "Tower 2.0: Boss HP" : "Tower of Champions";
            }

            // 1. Compact status strip
            _floorStatusText.text = _selectedFloor == currentFloor
                ? $"Floor {_selectedFloor} / {XORoguelikeCatalog.FloorCount}"
                : $"Floor {_selectedFloor} / {XORoguelikeCatalog.FloorCount}  (Scout)";

            if (isT2)
            {
                _vitalsIconImg.sprite = XOProceduralAssets.IconShield;
                _vitalsText.text = $"{XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp}";
                _vitalsText.color = XOUIColors.Emerald700;
            }
            else
            {
                _vitalsIconImg.sprite = XOProceduralAssets.IconHeart;
                _vitalsText.text = $"{XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives}";
                _vitalsText.color = XOUIColors.Rose600;
            }

            // 2. 10-Boss Avatar Progress Rail
            RefreshBossAvatarRail(currentFloor);

            // 3. Collectible Boss Trading Card
            int coins = _store != null ? _store.Coins : XOStorage.GetInt("XO_Coins", 150);
            TowerFloorBlind[] floors = XORoguelikeRunManager.FloorBlinds;
            int floorIdx = Mathf.Clamp(_selectedFloor - 1, 0, floors.Length - 1);
            TowerFloorBlind baseBlind = floors[floorIdx];
            BossOmen omen = XOBossOmens.Roll(XORoguelikeRunManager.CurrentRunSeed, _selectedFloor, baseBlind);
            TowerFloorBlind afterOmen = XOBossOmens.Apply(baseBlind, omen);
            TowerFloorBlind effective = XORelicArchetypes.ModifyBlind(afterOmen, XORoguelikeRunManager.HasRelic);

            RefreshBossTradingCard(currentFloor, baseBlind, afterOmen, effective, omen, coins, isT2);

            // 4. 4 Fanned Relic Mini-Cards
            RefreshRelicsSection();

            LayoutRebuilder.ForceRebuildLayoutImmediate(CardRT);
        }

        private void RefreshBossAvatarRail(int currentFloor)
        {
            for (int i = 0; i < _railNodes.Count; i++)
            {
                RailNodeView node = _railNodes[i];
                int f = node.floorNumber;
                bool isDone = f < currentFloor;
                bool isCurrent = f == currentFloor;
                bool isSelected = f == _selectedFloor;
                bool isBossCore = f == 4 || f == 7 || f == 9;
                bool isSummit = f == XORoguelikeCatalog.FloorCount;

                float discDim = isCurrent ? 80f : (isSelected ? 72f : (isSummit ? 72f : 56f));
                node.discRT.sizeDelta = new Vector2(discDim, discDim);

                bool showGlow = isCurrent || isSelected;
                node.glowRT.gameObject.SetActive(showGlow);
                if (showGlow)
                {
                    node.glowRT.sizeDelta = new Vector2(discDim + 22f, discDim + 22f);
                    node.glowImg.color = isCurrent ? XOProceduralAssets.ColMint : XOProceduralAssets.ColSky;
                }

                if (isCurrent)
                {
                    node.discImg.color = XOProceduralAssets.ColMint;
                    node.innerDiscImg.color = Color.white;
                }
                else if (isSelected)
                {
                    node.discImg.color = XOProceduralAssets.ColSky;
                    node.innerDiscImg.color = Color.white;
                }
                else if (isDone)
                {
                    node.discImg.color = XOUIColors.Emerald600;
                    node.innerDiscImg.color = Color.white;
                }
                else if (isSummit)
                {
                    node.discImg.color = XOUIColors.Amber400;
                    node.innerDiscImg.color = XOUIColors.Amber100;
                }
                else if (isBossCore)
                {
                    node.discImg.color = XOUIColors.Violet200;
                    node.innerDiscImg.color = XOUIColors.Violet100;
                }
                else
                {
                    node.discImg.color = XOUIColors.Slate200;
                    node.innerDiscImg.color = XOUIColors.Slate100;
                }

                // Floor 10 shows golden crown unless currently focused/active
                bool showCrownOnly = isSummit && !isCurrent && !isSelected && !isDone;
                if (node.crownIcon != null)
                {
                    node.crownIcon.gameObject.SetActive(showCrownOnly);
                }
                node.avatarImg.gameObject.SetActive(!showCrownOnly);
                if (!showCrownOnly)
                {
                    // Full color for current, scouted, or defeated bosses; dark silhouette for future bosses
                    node.avatarImg.color = (isCurrent || isSelected || isDone)
                        ? Color.white
                        : new Color(0.32f, 0.36f, 0.44f, 0.58f);
                }

                if (node.checkBadgeImg != null)
                {
                    node.checkBadgeImg.gameObject.SetActive(isDone);
                }

                if (node.coreGemImg != null)
                {
                    node.coreGemImg.gameObject.SetActive(!isDone);
                    node.coreGemImg.color = XOUIColors.Purple600;
                }
            }
        }

        private void RefreshBossTradingCard(
            int currentFloor,
            TowerFloorBlind baseBlind,
            TowerFloorBlind afterOmen,
            TowerFloorBlind effective,
            BossOmen omen,
            int coins,
            bool isT2)
        {
            Color accent = effective.mapAccentColor.ToUnityColor();

            _cardFrameImg.color = XOTowerCardAssets.GetTierBorderColor(effective.floorNumber);
            _artBackdropImg.sprite = XOTowerCardAssets.GetBiomeBackdropSprite(accent, effective.floorNumber);
            _artBackdropImg.color = Color.white;

            _bossPortraitImg.sprite = XOBossVisuals.GetBossSprite(effective.floorNumber);
            _bossPortraitImg.color = Color.white;

            _floorBadgeText.text = $"{effective.floorNumber}";

            if (effective.bossElo < afterOmen.bossElo)
            {
                _eloValueText.color = XOUIColors.Emerald100;
                _eloValueText.text = $"{effective.bossElo}";
            }
            else if (effective.bossElo > afterOmen.bossElo)
            {
                _eloValueText.color = XOUIColors.Yellow200;
                _eloValueText.text = $"{effective.bossElo}";
            }
            else
            {
                _eloValueText.color = Color.white;
                _eloValueText.text = $"{effective.bossElo}";
            }

            _bossNameText.text = effective.bossName;
            _shortRuleText.text = XOBossVisuals.GetShortFloorRule(effective.floorNumber);

            int moveLimit = XORoguelikeRunManager.GetMoveLimit(effective, coins);
            bool hasScroll = XORoguelikeRunManager.HasRelic(CaroRelicType.FortuneScroll);
            int reward = XORoguelikeRunManager.ActiveRun.PreviewFloorReward(effective, hasScroll);
            string gear = FormatBossEquipment(effective.botEquipment);

            _cachedBaseBlind = baseBlind;
            _cachedEffectiveBlind = effective;
            _cachedOmen = omen;
            _cachedMoveLimit = moveLimit;
            _cachedCoinReward = reward;
            _cachedIsT2 = isT2;
            _cachedGearName = gear;

            RebuildTraitPills(effective, omen, moveLimit, reward, hasScroll, gear, isT2);

            bool isInspectingCurrent = _selectedFloor == currentFloor;
            if (isInspectingCurrent)
            {
                _fightBtnImg.color = XOProceduralAssets.ColMint;
                _fightBtnText.color = XOProceduralAssets.ColInk;
                _fightBtnText.text = $"FIGHT FLOOR {currentFloor}";
            }
            else
            {
                _fightBtnImg.color = XOProceduralAssets.ColSky;
                _fightBtnText.color = Color.white;
                _fightBtnText.text = $"Back to Floor {currentFloor}";
            }
        }

        private void RebuildTraitPills(
            TowerFloorBlind effective,
            BossOmen omen,
            int moveLimit,
            int reward,
            bool hasScroll,
            string gear,
            bool isT2)
        {
            ClearChildren(_traitPillsRowRT);

            List<(Sprite icon, string label, Color bgCol, Color txtCol)> pills =
                new List<(Sprite, string, Color, Color)>(5);

            int baseLimit = effective.maxPlayerMoves > 0 ? effective.maxPlayerMoves : XORoguelikeCatalog.DefaultMoveLimit;
            bool hasHandsDelta = moveLimit != baseLimit;
            string handsLabel = hasHandsDelta
                ? $"{moveLimit} ({(moveLimit > baseLimit ? "+" : "")}{moveLimit - baseLimit})"
                : $"{moveLimit}";
            pills.Add((
                XOProceduralAssets.IconSwords,
                handsLabel,
                moveLimit > baseLimit ? XOUIColors.Emerald100 : (moveLimit < baseLimit ? XOUIColors.Rose100 : XOUIColors.Sky100),
                moveLimit > baseLimit ? XOUIColors.Emerald800 : (moveLimit < baseLimit ? XOUIColors.Rose600 : XOProceduralAssets.ColInk)));

            string coinLabel = hasScroll ? $"+{reward} 3x" : $"+{reward}";
            pills.Add((
                XOProceduralAssets.IconCoin,
                coinLabel,
                XOUIColors.Amber100,
                XOUIColors.Amber700));

            if (!string.IsNullOrEmpty(gear))
            {
                pills.Add((
                    XOBossVisuals.GetEquipmentIcon(effective.botEquipment),
                    ShortGearLabel(effective.botEquipment),
                    XOUIColors.Slate100,
                    XOUIColors.Slate800));
            }

            bool hasBossCore = effective.floorNumber == 4 || effective.floorNumber == 7 || effective.floorNumber == 9 || effective.floorNumber == 10;
            if (hasBossCore)
            {
                pills.Add((
                    XOProceduralAssets.IconRelic,
                    "Core",
                    XOUIColors.Violet100,
                    XOUIColors.Violet800));
            }

            if (omen != BossOmen.None)
            {
                pills.Add((
                    XOProceduralAssets.IconLightning,
                    XOBossOmens.Name(omen),
                    XOUIColors.Amber100,
                    XOUIColors.Red900));
            }
            else if (isT2)
            {
                pills.Add((
                    XOProceduralAssets.IconShield,
                    $"{XOTower2Combat.GetBossMaxHp(_selectedFloor)} HP",
                    XOUIColors.Emerald100,
                    XOUIColors.Emerald800));
            }

            int count = pills.Count;
            // Card inner width is ~608px; size pills cleanly so all fit on 1 row with zero overflow
            float pillWidth = count <= 2 ? 236f : (count == 3 ? 190f : (count == 4 ? 142f : 114f));
            if (_traitPillsHLG != null)
            {
                _traitPillsHLG.spacing = count >= 5 ? 6f : 10f;
            }

            for (int i = 0; i < count; i++)
            {
                var p = pills[i];
                CreateTraitPill(p.icon, p.label, p.bgCol, p.txtCol, pillWidth);
            }
        }

        private void CreateTraitPill(Sprite icon, string label, Color bgCol, Color txtCol, float width)
        {
            RectTransform chipRT = CreateRect("TraitPill", _traitPillsRowRT);
            LayoutElement le = chipRT.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
            le.minHeight = 52f;
            le.preferredHeight = 52f;
            le.flexibleHeight = 0f;

            Image bg = chipRT.gameObject.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.PillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;

            Button pillBtn = chipRT.gameObject.AddComponent<Button>();
            pillBtn.targetGraphic = bg;
            AttachButtonFeedback(pillBtn);
            pillBtn.onClick.AddListener(InspectSelectedBoss);

            XOUIBuilder.CreateIconImage(chipRT, icon, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(30f, 30f));

            RectTransform txtBoxRT = CreateRect("PillLabelBox", chipRT);
            FillParent(txtBoxRT, 40f, 4f, 8f, 4f);
            Text txt = XOUIBuilder.CreateText(txtBoxRT, _font, label, 26, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(txt);
            MakeBestFit(txt, 15, 26);
            txt.color = txtCol;
        }

        private void InspectSelectedBoss()
        {
            if (_cachedEffectiveBlind == null)
            {
                return;
            }

            if (_infoPopup != null)
            {
                _infoPopup.ShowBoss(
                    _cachedBaseBlind,
                    _cachedEffectiveBlind,
                    _cachedOmen,
                    _cachedMoveLimit,
                    _cachedCoinReward,
                    _cachedIsT2,
                    _cachedGearName);
            }
        }

        private void RefreshRelicsSection()
        {
            List<CaroRelicType> equipped = XORoguelikeRunManager.EquippedRelics;
            _relicsHeaderText.text = $"Relics  {equipped.Count}/{SlotCount}";

            if (!string.IsNullOrEmpty(_transientNotice))
            {
                _relicHintText.text = _transientNotice;
                _relicHintText.color = XOUIColors.Sky600;
            }
            else
            {
                RelicArchetype activeSet = FindActiveSet();
                if (activeSet != RelicArchetype.None)
                {
                    _relicHintText.text = $"{XORelicArchetypes.Name(activeSet)} 3/3";
                    _relicHintText.color = XOUIColors.Emerald700;
                }
                else
                {
                    _relicHintText.text = "Tap + for Relic Shop";
                    _relicHintText.color = XOUIColors.Slate600;
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                RectTransform slotRT = _relicSlotRTs[i];
                ClearChildren(slotRT);

                XORelicDragSlot existingDrag = slotRT.GetComponent<XORelicDragSlot>();
                Button existingBtn = slotRT.GetComponent<Button>();

                // Clear image on outer unrotated hit slot so only the fanned inner visual card draws
                Image slotBg = GetOrAddImage(slotRT);
                slotBg.sprite = null;
                slotBg.color = new Color(1f, 1f, 1f, 0.001f);

                if (i >= equipped.Count)
                {
                    if (existingDrag != null)
                    {
                        existingDrag.enabled = false;
                    }
                    BuildEmptyFannedRelicCard(slotRT, i, equipped, existingBtn);
                }
                else
                {
                    if (existingBtn != null)
                    {
                        existingBtn.onClick.RemoveAllListeners();
                        existingBtn.enabled = false;
                    }

                    CaroRelic relic = XORoguelikeRunManager.GetRelicData(equipped[i]);
                    if (relic == null)
                    {
                        BuildEmptyFannedRelicCard(slotRT, i, equipped, existingBtn);
                        continue;
                    }

                    BuildOccupiedFannedRelicCard(slotRT, relic, i);
                    if (existingDrag == null)
                    {
                        existingDrag = slotRT.gameObject.AddComponent<XORelicDragSlot>();
                    }
                    existingDrag.enabled = true;
                    existingDrag.Configure(
                        relic,
                        i,
                        refundCoins: 0,
                        dragParent: CardRT,
                        equippedTray: _relicTrayRT,
                        sellDropZone: null,
                        sellZoneImg: null,
                        sellZoneText: null,
                        font: _font,
                        onInspect: InspectRelic,
                        onSell: null,
                        onReorder: OnReorderRelic);
                }
            }
        }

        private RectTransform CreateFannedCardShell(RectTransform slotRT, int index)
        {
            RectTransform visualRT = CreateRect("FannedRelicCard", slotRT);
            FillParent(visualRT, 6f, 8f, 6f, 8f);
            float angle = index < RelicFanAngles.Length ? RelicFanAngles[index] : 0f;
            float yOff = index < RelicFanYOffsets.Length ? RelicFanYOffsets[index] : 0f;
            visualRT.localEulerAngles = new Vector3(0f, 0f, angle);
            visualRT.anchoredPosition = new Vector2(0f, yOff);
            return visualRT;
        }

        private void BuildEmptyFannedRelicCard(RectTransform slotRT, int index, List<CaroRelicType> equipped, Button existingBtn)
        {
            RectTransform cardRT = CreateFannedCardShell(slotRT, index);
            Image cardImg = cardRT.gameObject.AddComponent<Image>();
            cardImg.sprite = XOTowerCardAssets.DashedRelicCardSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = false;

            Button btn = existingBtn;
            if (btn == null)
            {
                btn = slotRT.gameObject.AddComponent<Button>();
            }
            btn.enabled = true;
            btn.targetGraphic = cardImg;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                RootObj.SetActive(false);
                _onOpenCaravan?.Invoke();
            });
            AttachButtonFeedback(btn);

            bool isOverclockTarget = index == 0 && XORoguelikeRunManager.HasRelic(CaroRelicType.OverclockCoil);
            bool isMirrorTarget = index > 0 && index - 1 < equipped.Count && equipped[index - 1] == CaroRelicType.MirrorPrism;
            string symbol = isMirrorTarget ? "Mirror" : (isOverclockTarget ? "2x" : "+");
            int fontSize = (symbol == "+") ? 54 : 28;

            RectTransform symRT = CreateRect("EmptySymbolBox", cardRT);
            FillParent(symRT, 10f, 10f, 10f, 10f);
            Text symTxt = XOUIBuilder.CreateText(symRT, _font, symbol, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(symTxt);
            MakeBestFit(symTxt, 20, fontSize);
            symTxt.color = (symbol == "+") ? new Color(0.68f, 0.56f, 0.40f, 0.90f) : XOUIColors.Sky600;
        }

        private void BuildOccupiedFannedRelicCard(RectTransform slotRT, CaroRelic relic, int index)
        {
            Color rarityCol = relic.GetRarityColor();
            RectTransform cardRT = CreateFannedCardShell(slotRT, index);

            // Rarity-colored collectible mini-card frame
            Image frameImg = cardRT.gameObject.AddComponent<Image>();
            frameImg.sprite = XOTowerCardAssets.TradingCardFrameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = rarityCol;
            frameImg.raycastTarget = false;

            RectTransform faceRT = CreateRect("RelicCardFace", cardRT);
            FillParent(faceRT, 9f, 9f, 9f, 9f);
            Image faceImg = faceRT.gameObject.AddComponent<Image>();
            faceImg.sprite = XOProceduralAssets.RoundedRectSprite;
            faceImg.type = Image.Type.Sliced;
            faceImg.color = Color.Lerp(new Color(1f, 0.992f, 0.965f, 1f), rarityCol, 0.14f);
            faceImg.raycastTarget = false;

            bool isOverclock = index == 0 && XORoguelikeRunManager.HasRelic(CaroRelicType.OverclockCoil);
            RectTransform idxRT = CreateRect("SlotBadge", faceRT);
            idxRT.anchorMin = new Vector2(0f, 1f);
            idxRT.anchorMax = new Vector2(0f, 1f);
            idxRT.pivot = new Vector2(0f, 1f);
            idxRT.anchoredPosition = new Vector2(6f, -6f);
            idxRT.sizeDelta = new Vector2(44f, 26f);
            Image idxImg = idxRT.gameObject.AddComponent<Image>();
            idxImg.sprite = XOProceduralAssets.PillSprite;
            idxImg.type = Image.Type.Sliced;
            idxImg.color = isOverclock ? XOUIColors.Violet500 : XOProceduralAssets.WithAlpha(Color.white, 0.92f);
            idxImg.raycastTarget = false;
            Text idxTxt = XOUIBuilder.CreateText(idxRT, _font, isOverclock ? "2x" : $"#{index + 1}", 18, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(idxTxt);
            MakeBestFit(idxTxt, 13, 18);
            idxTxt.color = isOverclock ? Color.white : XOUIColors.Slate800;

            if (XORoguelikeRunManager.IsMirroredByPrism(relic.type))
            {
                RectTransform mirRT = CreateRect("MirrorBadge", faceRT);
                mirRT.anchorMin = new Vector2(1f, 1f);
                mirRT.anchorMax = new Vector2(1f, 1f);
                mirRT.pivot = new Vector2(1f, 1f);
                mirRT.anchoredPosition = new Vector2(-6f, -6f);
                mirRT.sizeDelta = new Vector2(66f, 26f);
                Image mirImg = mirRT.gameObject.AddComponent<Image>();
                mirImg.sprite = XOProceduralAssets.PillSprite;
                mirImg.type = Image.Type.Sliced;
                mirImg.color = XOUIColors.Sky100;
                mirImg.raycastTarget = false;
                Text mirTxt = XOUIBuilder.CreateText(mirRT, _font, "Mirror", 16, FontStyle.Normal, TextAnchor.MiddleCenter);
                FillParent(mirTxt);
                MakeBestFit(mirTxt, 12, 16);
                mirTxt.color = XOUIColors.Sky600;
            }

            XOUIBuilder.CreateIconImage(faceRT, relic.GetIcon(), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(68f, 68f));

            RectTransform nameRT = CreateRect("RelicNameBand", faceRT);
            nameRT.anchorMin = new Vector2(0f, 0.05f);
            nameRT.anchorMax = new Vector2(1f, 0.34f);
            nameRT.offsetMin = new Vector2(6f, 0f);
            nameRT.offsetMax = new Vector2(-6f, 0f);
            Text nameTxt = XOUIBuilder.CreateText(nameRT, _font, relic.name, 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            FillParent(nameTxt);
            MakeBestFit(nameTxt, 14, 22);
            nameTxt.color = XOProceduralAssets.ColInk;
        }

        private void OnPrimaryCtaClicked()
        {
            _playSfx?.Invoke("click");
            int currentFloor = Mathf.Clamp(XORoguelikeRunManager.CurrentFloor, 1, XORoguelikeCatalog.FloorCount);
            if (_selectedFloor != currentFloor)
            {
                _selectedFloor = currentFloor;
                Refresh();
                return;
            }

            RootObj.SetActive(false);
            _onStartFloorMatch?.Invoke(currentFloor);
        }

        private void InspectRelic(CaroRelic relic)
        {
            if (relic == null)
            {
                return;
            }

            _playSfx?.Invoke("click");
            if (_infoPopup != null)
            {
                string status = "Equipped in Tower Run";
                Color statusCol = XOProceduralAssets.ColMint;
                if (XORoguelikeRunManager.IsMirroredByPrism(relic.type))
                {
                    status = "Mirrored by Prism - active";
                    statusCol = XOProceduralAssets.ColLilac;
                }
                _infoPopup.Show(relic, status, statusCol);
            }
            else
            {
                _transientNotice = relic.name;
                RefreshRelicsSection();
            }
        }

        private void OnReorderRelic(int fromSlot, int toSlot)
        {
            if (XORoguelikeRunManager.MoveRelicSlot(fromSlot, toSlot))
            {
                _playSfx?.Invoke("place");
                _transientNotice = $"Slot #{toSlot + 1}";
                Refresh();
            }
        }

        private static RelicArchetype FindActiveSet()
        {
            RelicArchetype[] all =
            {
                RelicArchetype.Attack,
                RelicArchetype.Defence,
                RelicArchetype.Economy,
                RelicArchetype.Terrain
            };
            for (int i = 0; i < all.Length; i++)
            {
                if (XORelicArchetypes.HasSet(XORoguelikeRunManager.HasRelic, all[i]))
                {
                    return all[i];
                }
            }
            return RelicArchetype.None;
        }

        private static string FormatBossEquipment(BotEquipmentType equip)
        {
            switch (equip)
            {
                case BotEquipmentType.MirrorAegis: return "Mirror Aegis";
                case BotEquipmentType.FrostStaff: return "Frost Staff";
                case BotEquipmentType.ThunderHammer: return "Thunder Hammer";
                case BotEquipmentType.ThornArmor: return "Thorn Armor";
                case BotEquipmentType.FlameBlade: return "Flame Blade";
                case BotEquipmentType.OmniCrown: return "Omni Crown";
                default: return string.Empty;
            }
        }

        private static string ShortGearLabel(BotEquipmentType equip)
        {
            switch (equip)
            {
                case BotEquipmentType.MirrorAegis: return "Aegis";
                case BotEquipmentType.FrostStaff: return "Frost";
                case BotEquipmentType.ThunderHammer: return "Thunder";
                case BotEquipmentType.ThornArmor: return "Thorns";
                case BotEquipmentType.FlameBlade: return "Flame";
                case BotEquipmentType.OmniCrown: return "Crown";
                default: return string.Empty;
            }
        }

        private static void ClearChildren(RectTransform rt)
        {
            if (rt == null)
            {
                return;
            }
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                SafeDestroy(rt.GetChild(i).gameObject);
            }
        }

        private static void MakeBestFit(Text txt, int minSize, int maxSize)
        {
            if (txt == null)
            {
                return;
            }
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = XOUIBuilder.CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = go.AddComponent<RectTransform>();
            }
            return rt;
        }

        private static void FillParent(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void FillParent(Text txt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            FillParent(txt.rectTransform, left, bottom, right, top);
        }

        private static void AttachButtonFeedback(Button btn)
        {
            if (btn != null && btn.GetComponent<XOButtonFeedback>() == null)
            {
                btn.gameObject.AddComponent<XOButtonFeedback>();
            }
        }

        private static Image GetOrAddImage(RectTransform rt)
        {
            Image img = rt.GetComponent<Image>();
            if (img == null)
            {
                img = rt.gameObject.AddComponent<Image>();
            }
            return img;
        }

        private static void SafeDestroy(GameObject go)
        {
            if (go == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(go);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
