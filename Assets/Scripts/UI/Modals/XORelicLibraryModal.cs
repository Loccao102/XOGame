using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// In-Game Relic Library (Codex): browsable encyclopedia of the active Tower mode's Relic pool,
    /// filterable by Archetype (All / Attack / Defence / Economy / Terrain) with live 3/3 Set Bonus banner
    /// and tap-to-inspect details via <see cref="XORelicInfoPopup"/>.
    /// </summary>
    public sealed class XORelicLibraryModal
    {
        private readonly Font _font;
        private readonly Action<string> _playSfx;
        private readonly XORelicInfoPopup _infoPopup;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private RelicArchetype _selectedFilter = RelicArchetype.None; // None = All
        private Text _headerTitleText;
        private Transform _listContainer;
        private ScrollRect _scroll;
        private Image _setBannerBg;
        private Text _setBannerText;

        private Button _tabAll;
        private Button _tabAttack;
        private Button _tabDefence;
        private Button _tabEconomy;
        private Button _tabTerrain;

        public XORelicLibraryModal(Font font, Action<string> playSfx, XORelicInfoPopup infoPopup)
        {
            _font = font;
            _playSfx = playSfx;
            _infoPopup = infoPopup;
        }

        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("RelicLibraryModal", canvasTransform, out RectTransform rt, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); });
            CardRT = rt;
            rt.sizeDelta = new Vector2(1000f, 1780f);

            int initialCount = CountVisibleRelics(XORoguelikeRunManager.IsTower2Mode);
            _headerTitleText = XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconRelic, $"Relic Library ({initialCount})", 34, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); }, XOUIColors.Violet600);

            // 5 Archetype Filter Tabs
            GameObject tabRow = XOUIBuilder.CreateUIObject("RelicLibraryTabs", rt);
            RectTransform trRT = tabRow.GetComponent<RectTransform>();
            trRT.anchorMin = new Vector2(0f, 1f);
            trRT.anchorMax = new Vector2(1f, 1f);
            trRT.pivot = new Vector2(0.5f, 1f);
            trRT.offsetMin = new Vector2(22f, -196f);
            trRT.offsetMax = new Vector2(-22f, -118f);

            HorizontalLayoutGroup hlg = tabRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _tabAll     = BuildTabButton(trRT, "All",     RelicArchetype.None);
            _tabAttack  = BuildTabButton(trRT, "Attack",  RelicArchetype.Attack);
            _tabDefence = BuildTabButton(trRT, "Defence", RelicArchetype.Defence);
            _tabEconomy = BuildTabButton(trRT, "Economy", RelicArchetype.Economy);
            _tabTerrain = BuildTabButton(trRT, "Terrain", RelicArchetype.Terrain);

            // Archetype 3/3 Set Bonus Banner
            GameObject banner = XOUIBuilder.CreateUIObject("SetBonusBanner", rt);
            RectTransform bRT = banner.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f);
            bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.offsetMin = new Vector2(24f, -296f);
            bRT.offsetMax = new Vector2(-24f, -206f);
            _setBannerBg = banner.AddComponent<Image>();
            _setBannerBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            _setBannerBg.type = Image.Type.Sliced;
            _setBannerBg.color = XOUIColors.Violet100;
            _setBannerBg.raycastTarget = false;

            _setBannerText = XOUIBuilder.CreateText(bRT, _font, "", 25, FontStyle.Bold, TextAnchor.MiddleCenter);
            _setBannerText.color = XOUIColors.Violet800;
            _setBannerText.resizeTextForBestFit = true;
            _setBannerText.resizeTextMinSize = 18;
            _setBannerText.resizeTextMaxSize = 25;
            _setBannerText.rectTransform.offsetMin = new Vector2(18f, 6f);
            _setBannerText.rectTransform.offsetMax = new Vector2(-18f, -6f);

            // Scrollable Relic Cards
            XOUIBuilder.CreateModalScrollView("RelicLibraryScroll", rt, out RectTransform listRT, out GameObject scrollObj);
            RectTransform sRT = scrollObj.GetComponent<RectTransform>();
            sRT.offsetMin = new Vector2(22f, 24f);
            sRT.offsetMax = new Vector2(-22f, -306f);
            VerticalLayoutGroup vlg = listRT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 14f;
                vlg.padding = new RectOffset(6, 6, 6, 14);
            }
            _listContainer = listRT;
            _scroll = scrollObj.GetComponent<ScrollRect>();

            RootObj.SetActive(false);
        }

        public void Open(RelicArchetype initialFilter = RelicArchetype.None)
        {
            _playSfx?.Invoke("click");
            _selectedFilter = initialFilter;
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
            Refresh();
        }

        public void Refresh()
        {
            bool isTower2 = XORoguelikeRunManager.IsTower2Mode;
            int visibleCount = CountVisibleRelics(isTower2);
            if (_headerTitleText != null)
                _headerTitleText.text = $"Relic Library ({visibleCount})";

            StyleTab(_tabAll,     _selectedFilter == RelicArchetype.None,    XOUIColors.Violet600);
            StyleTab(_tabAttack,  _selectedFilter == RelicArchetype.Attack,  XOProceduralAssets.ColCoral);
            StyleTab(_tabDefence, _selectedFilter == RelicArchetype.Defence, XOProceduralAssets.ColSky);
            StyleTab(_tabEconomy, _selectedFilter == RelicArchetype.Economy, XOProceduralAssets.ColSun);
            StyleTab(_tabTerrain, _selectedFilter == RelicArchetype.Terrain, XOProceduralAssets.ColMint);

            UpdateSetBonusBanner(visibleCount);

            if (_listContainer == null) return;
            for (int i = _listContainer.childCount - 1; i >= 0; i--)
            {
                Transform ch = _listContainer.GetChild(i);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }

            foreach (CaroRelic relic in XORoguelikeCatalog.RelicDatabase.Values)
            {
                if (!isTower2 && XOTower2Combat.IsShapeRelic(relic.type))
                    continue;
                if (_selectedFilter != RelicArchetype.None && XORelicArchetypes.Of(relic.type) != _selectedFilter)
                    continue;
                CreateRelicCard(relic, isTower2);
            }

            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        private void UpdateSetBonusBanner(int visibleCount)
        {
            if (_setBannerText == null || _setBannerBg == null) return;
            Func<CaroRelicType, bool> has = t => XORoguelikeRunManager.EquippedRelics.Contains(t);

            if (_selectedFilter == RelicArchetype.None)
            {
                _setBannerBg.color = XOUIColors.Violet100;
                _setBannerText.color = XOUIColors.Violet800;
                _setBannerText.text = $"{visibleCount} Relics · Equipped: {XORoguelikeRunManager.EquippedRelics.Count}/{XORoguelikeRunManager.MaxRelicSlots}\nEquip 3 of the same Archetype for a Set Bonus · Drag Relics in Shop for Slot #1 & Mirror Prism!";
                return;
            }

            Color archCol = XORelicVisuals.GetArchetypeColor(_selectedFilter);
            int ownedCount = XORelicArchetypes.Count(has, _selectedFilter);
            bool active = ownedCount >= XORelicArchetypes.SetSize;
            _setBannerBg.color = Color.Lerp(archCol, Color.white, active ? 0.72f : 0.86f);
            _setBannerText.color = XOProceduralAssets.ColInk;
            string statusTag = active ? "SET ACTIVE!" : $"{ownedCount}/{XORelicArchetypes.SetSize} Equipped";
            _setBannerText.text = $"{XORelicArchetypes.Name(_selectedFilter)} 3/3 Set Bonus ({statusTag})\n{XORelicArchetypes.SetBonusText(_selectedFilter)}";
        }

        private void CreateRelicCard(CaroRelic relic, bool isTower2)
        {
            bool owned = XORoguelikeRunManager.EquippedRelics.Contains(relic.type);
            bool isShape = isTower2 && XOTower2Combat.IsShapeRelic(relic.type);
            Color rarityCol = relic.GetRarityColor();
            RelicArchetype arch = XORelicArchetypes.Of(relic.type);

            GameObject row = XOUIBuilder.CreateUIObject("LibRelic_" + relic.id, _listContainer);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = 178f;
            le.preferredHeight = 178f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = owned ? XOUIColors.Emerald50 : (isShape ? new Color(0.97f, 0.95f, 1.00f, 1f) : Color.white);

            Button btn = row.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bg;
            CaroRelic captured = relic;
            btn.onClick.AddListener(() =>
            {
                string shapeSuffix = isShape ? " · Shape Combo" : "";
                _infoPopup?.Show(
                    captured,
                    owned ? $"Currently equipped in active Tower run{shapeSuffix}" : $"Shop price: {captured.cost} coins · {XORelicArchetypes.Name(arch)}{shapeSuffix}",
                    owned ? XOUIColors.Emerald600 : XOUIColors.Violet600);
            });

            RectTransform rowRT = row.GetComponent<RectTransform>();

            // Rarity icon pedestal
            GameObject tile = XOUIBuilder.CreateUIObject("IconTile", rowRT);
            RectTransform tRT = tile.GetComponent<RectTransform>();
            tRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            tRT.anchoredPosition = new Vector2(18f, 2f);
            tRT.sizeDelta = new Vector2(108f, 108f);
            Image tileImg = tile.AddComponent<Image>();
            tileImg.sprite = XOProceduralAssets.Button3DSprite;
            tileImg.type = Image.Type.Sliced;
            tileImg.color = Color.Lerp(rarityCol, Color.white, 0.52f);
            tileImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(tRT, relic.GetIcon(), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(72f, 72f));

            // Strictly separated non-overlapping bands: Title (y -12..-68), Desc (y -76..-164)
            string rarityHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(rarityCol, Color.black, 0.35f));
            string shapeMeta = isShape ? " · <color=#7C3AED>Shape</color>" : "";
            Text title = XOUIBuilder.CreateText(rowRT, _font, $"{relic.name}  <size=22><color=#{rarityHex}>{relic.rarity} · {XORelicArchetypes.Name(arch)}</color>{shapeMeta}</size>", 32, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.color = XOProceduralAssets.ColInk;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 21;
            title.resizeTextMaxSize = 32;
            title.rectTransform.offsetMin = new Vector2(142f, 110f);
            title.rectTransform.offsetMax = new Vector2(-180f, -12f);

            string descBody = XORoguelikeCatalog.GetRelicDescription(relic, isTower2);
            Text desc = XOUIBuilder.CreateText(rowRT, _font, descBody, 26, FontStyle.Normal, TextAnchor.UpperLeft);
            desc.color = XOUIColors.Slate700;
            desc.lineSpacing = 1.12f;
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = 19;
            desc.resizeTextMaxSize = 26;
            desc.rectTransform.offsetMin = new Vector2(142f, 14f);
            desc.rectTransform.offsetMax = new Vector2(-180f, -76f);

            // Right status / price badge (+ crisp "SHAPE" pill for Shape Relics)
            if (isShape)
            {
                XOUIBuilder.CreatePillBadge(rowRT, _font, "SHAPE", XOUIColors.Violet600, Color.white, anchoredPos: new Vector2(-18f, 34f), size: new Vector2(148f, 44f));
                if (owned)
                    XOUIBuilder.CreatePillBadge(rowRT, _font, "Equipped", XOUIColors.Emerald100, XOUIColors.Emerald800, anchoredPos: new Vector2(-18f, -26f), size: new Vector2(148f, 52f));
                else
                    XOUIBuilder.CreatePillBadge(rowRT, _font, $"{relic.cost}c", XOUIColors.Amber100, XOUIColors.Amber700, anchoredPos: new Vector2(-18f, -26f), size: new Vector2(126f, 52f));
            }
            else if (owned)
            {
                XOUIBuilder.CreatePillBadge(rowRT, _font, "Equipped", XOUIColors.Emerald100, XOUIColors.Emerald800, anchoredPos: new Vector2(-18f, 0f), size: new Vector2(148f, 60f));
            }
            else
            {
                XOUIBuilder.CreatePillBadge(rowRT, _font, $"{relic.cost}c", XOUIColors.Amber100, XOUIColors.Amber700, anchoredPos: new Vector2(-18f, 0f), size: new Vector2(126f, 58f));
            }
        }

        private static int CountVisibleRelics(bool isTower2)
        {
            if (isTower2) return XORoguelikeCatalog.RelicDatabase.Count;
            int count = 0;
            foreach (CaroRelicType key in XORoguelikeCatalog.RelicDatabase.Keys)
            {
                if (!XOTower2Combat.IsShapeRelic(key)) count++;
            }
            return count;
        }

        private Button BuildTabButton(RectTransform parent, string label, RelicArchetype filter)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(180f, 74f), XOUIColors.Slate100, XOProceduralAssets.ColInk, 26);
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 26; }
            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                _selectedFilter = filter;
                Refresh();
            });
            return btn;
        }

        private static void StyleTab(Button btn, bool active, Color activeColor)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            Text txt = btn.GetComponentInChildren<Text>();
            if (img != null) img.color = active ? activeColor : XOUIColors.Slate100;
            if (txt != null)
            {
                bool lightBg = !active || activeColor == XOProceduralAssets.ColSun || activeColor == XOProceduralAssets.ColMint;
                txt.color = active ? (lightBg ? XOProceduralAssets.ColInk : Color.white) : XOUIColors.Slate700;
            }
        }
    }
}
