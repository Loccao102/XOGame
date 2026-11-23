using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Lightweight 3-tab In-Game Guide modal ("How to play"):
    /// Tab 0: Board rules &amp; Special Tiles
    /// Tab 1: Tower of Champions, Boss Equipment &amp; Omens
    /// Tab 2: Relics &amp; 4 Archetype Set Bonuses
    /// </summary>
    public sealed class XOGuideModal
    {
        private struct GuideEntry
        {
            public Sprite icon;
            public Color badgeColor;
            public string title;
            public string body;
        }

        private readonly Font _font;
        private readonly Action<string> _playSfx;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private readonly List<(Button btn, Image img, Text txt, int tab)> _tabButtons = new List<(Button, Image, Text, int)>();
        private RectTransform _contentRT;
        private int _activeTab;

        public XOGuideModal(Font font, Action<string> playSfx)
        {
            _font = font;
            _playSfx = playSfx;
        }

        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("GuideModal", canvasTransform, out RectTransform rt, Hide);
            CardRT = rt;
            rt.sizeDelta = new Vector2(940f, 920f);

            XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconHint, "How to play", 36, Hide, XOUIColors.Sky600);

            // Top 3-tab row
            GameObject tabRow = XOUIBuilder.CreateUIObject("GuideTabsRow", rt);
            RectTransform tabRT = tabRow.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0f, 1f);
            tabRT.anchorMax = new Vector2(1f, 1f);
            tabRT.pivot = new Vector2(0.5f, 1f);
            tabRT.offsetMin = new Vector2(26f, -214f);
            tabRT.offsetMax = new Vector2(-26f, -122f);

            HorizontalLayoutGroup hlg = tabRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            AddTabButton(tabRT, "Board rules", 0);
            AddTabButton(tabRT, "Tower & bosses", 1);
            AddTabButton(tabRT, "Relics & sets", 2);

            XOUIBuilder.CreateModalScrollView("GuideScroll", rt, out _contentRT, out GameObject scrollObj);
            RectTransform scrollRT = scrollObj.GetComponent<RectTransform>();
            scrollRT.offsetMin = new Vector2(26f, 134f);
            scrollRT.offsetMax = new Vector2(-26f, -226f);

            VerticalLayoutGroup vlg = _contentRT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 14f;
                vlg.padding = new RectOffset(4, 4, 4, 12);
            }

            Button closeBtn = XOUIBuilder.Create3DButton(rt, _font, "Got it!", new Vector2(620f, 96f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 36);
            RectTransform cRT = closeBtn.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f);
            cRT.anchorMax = new Vector2(1f, 0f);
            cRT.pivot = new Vector2(0.5f, 0f);
            cRT.offsetMin = new Vector2(140f, 22f);
            cRT.offsetMax = new Vector2(-140f, 118f);
            closeBtn.onClick.AddListener(Hide);

            RootObj.SetActive(false);
        }

        private void AddTabButton(RectTransform parent, string label, int tabIdx)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(290f, 92f), XOProceduralAssets.ColTileEdge, XOProceduralAssets.ColInk, 32);
            Text btnTxt = btn.GetComponentInChildren<Text>();
            if (btnTxt != null)
            {
                btnTxt.resizeTextForBestFit = true;
                btnTxt.resizeTextMinSize = 20;
                btnTxt.resizeTextMaxSize = 32;
            }
            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                SelectTab(tabIdx, replayCascade: true);
            });
            _tabButtons.Add((btn, btn.GetComponent<Image>(), btnTxt, tabIdx));
        }

        public void Open(int defaultTab = 0)
        {
            _playSfx?.Invoke("click");
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
            SelectTab(defaultTab, replayCascade: false);
        }

        public void Hide()
        {
            _playSfx?.Invoke("click");
            if (RootObj != null) RootObj.SetActive(false);
        }

        private void SelectTab(int tabIdx, bool replayCascade = false)
        {
            _activeTab = Mathf.Clamp(tabIdx, 0, 2);
            foreach (var t in _tabButtons)
            {
                bool active = t.tab == _activeTab;
                t.img.color = active ? XOProceduralAssets.ColSky : XOProceduralAssets.ColTileEdge;
                if (t.txt != null) t.txt.color = active ? Color.white : XOProceduralAssets.ColInk;
            }

            RebuildEntries(GetEntriesForTab(_activeTab));
            if (replayCascade && RootObj != null && RootObj.activeInHierarchy)
            {
                RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
            }
        }

        private void RebuildEntries(GuideEntry[] entries)
        {
            if (_contentRT == null) return;
            for (int i = _contentRT.childCount - 1; i >= 0; i--)
            {
                Transform ch = _contentRT.GetChild(i);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }

            foreach (GuideEntry entry in entries)
            {
                GameObject row = XOUIBuilder.CreateUIObject("GuideCard", _contentRT);
                LayoutElement le = row.AddComponent<LayoutElement>();
                le.minHeight = 224f;
                le.preferredHeight = 224f;

                Image bg = row.AddComponent<Image>();
                bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
                bg.raycastTarget = false;

                RectTransform rowRT = row.GetComponent<RectTransform>();

                GameObject tile = XOUIBuilder.CreateUIObject("IconTile", rowRT);
                RectTransform tileRT = tile.GetComponent<RectTransform>();
                tileRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                tileRT.anchoredPosition = new Vector2(20f, 4f);
                tileRT.sizeDelta = new Vector2(110f, 110f);
                Image tileImg = tile.AddComponent<Image>();
                tileImg.sprite = XOProceduralAssets.Button3DSprite;
                tileImg.type = Image.Type.Sliced;
                tileImg.color = Color.Lerp(entry.badgeColor, Color.white, 0.42f);
                tileImg.raycastTarget = false;
                XOUIBuilder.CreateIconImage(tileRT, entry.icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(72f, 72f));

                // Height = 224px. Title: -14..-82 (68px), Body: -90..-208 (118px) -> 8px guaranteed gap!
                Text titleTxt = XOUIBuilder.CreateText(rowRT, _font, entry.title, 35, FontStyle.Bold, TextAnchor.MiddleLeft);
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 24;
                titleTxt.resizeTextMaxSize = 35;
                titleTxt.rectTransform.offsetMin = new Vector2(148f, 142f);
                titleTxt.rectTransform.offsetMax = new Vector2(-22f, -14f);

                Text bodyTxt = XOUIBuilder.CreateText(rowRT, _font, entry.body, 29, FontStyle.Normal, TextAnchor.UpperLeft);
                bodyTxt.color = XOUIColors.Slate800;
                bodyTxt.resizeTextForBestFit = true;
                bodyTxt.resizeTextMinSize = 21;
                bodyTxt.resizeTextMaxSize = 29;
                bodyTxt.rectTransform.offsetMin = new Vector2(148f, 16f);
                bodyTxt.rectTransform.offsetMax = new Vector2(-22f, -90f);
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRT);
            _contentRT.anchoredPosition = Vector2.zero;
        }

        private static GuideEntry[] GetEntriesForTab(int tab)
        {
            if (tab == 0)
            {
                return new[]
                {
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.XPieceSprite,
                        badgeColor = XOUIColors.Sky500,
                        title = "Classic 15×15 & Quick 10×10 (Connect 5)",
                        body = "Place X and O in turns. Connect 5 in a row horizontally, vertically or diagonally to win."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconShield,
                        badgeColor = XOUIColors.Rose600,
                        title = "Strict Caro (Blocked Ends Rule)",
                        body = "An exact 5-in-a-row blocked on BOTH ends by enemy pieces or board edges does NOT win! Leave at least 1 open end."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconLightning,
                        badgeColor = XOUIColors.Amber500,
                        title = "Infinite 3×3 Bolt & Gravity Drop 8×8",
                        body = "Infinite 3×3: max 3 pieces per side - your 4th move vanishes your oldest piece! Gravity 8×8: pieces fall to the bottom row (Connect 4)."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconCrown,
                        badgeColor = XOUIColors.Violet500,
                        title = "Gobblet Stack 4×4 (3 Piece Sizes)",
                        body = "Connect 4 to win. You can place on an empty cell OR gobble a smaller enemy piece to upgrade your piece (Lv.1 -> Lv.2 -> Lv.3)."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconBomb,
                        badgeColor = XOUIColors.Emerald600,
                        title = "Chaos Special Tiles & Tactical Skills",
                        body = "Gold (+20c), Lightning (+1 extra turn), Hidden Mine (blasts neighbors), Warp Portal (clones a twin piece), plus Hint/Undo (and Bomb/Freeze/Swap Powers in Tower)."
                    }
                };
            }

            bool isTower2 = XORoguelikeRunManager.IsTower2Mode;

            if (tab == 1)
            {
                if (isTower2)
                {
                    return new[]
                    {
                        new GuideEntry
                        {
                            icon = XOProceduralAssets.IconCrown,
                            badgeColor = XOUIColors.Violet600,
                            title = "Boss HP & Shape Tower (10 Floors · 100 HP)",
                            body = "Climb 10 Boss floors with 100 carry-over HP and up to 120 Shield. Drop Boss HP to 0 before your Hands or HP run out!"
                        },
                        new GuideEntry
                        {
                            icon = XOProceduralAssets.IconSwords,
                            badgeColor = XOUIColors.Rose600,
                            title = "Caro Finishers & Geometric Shape Combos",
                            body = "Connect 5 to blast the line for 160+ Base DMG! Equip Shape Relics (+, ×, 2×2, ◇) for burst DMG, extra turns, Shield & healing."
                        },
                        new GuideEntry
                        {
                            icon = XOProceduralAssets.IconShield,
                            badgeColor = XOUIColors.Sky500,
                            title = "Last Stand, Boss Core & S/A/B Ranks",
                            body = "Survive lethal damage once per match at 1 HP. Surround Boss Core on 3 sides for 120 DMG + Stun. Zero damage in <=65% hands earns Rank S (+1 Free Reroll)!"
                        },
                        new GuideEntry
                        {
                            icon = XOProceduralAssets.IconFlame,
                            badgeColor = XOUIColors.Amber600,
                            title = "Boss Omens & Campfire Heal",
                            body = "From Floor 3+, bosses may roll Elite (+200 ELO), Relentless, Hasty, Short hands (-6 hands), or Wealthy. Spend 30c in Shop to heal +35 HP!"
                        }
                    };
                }

                return new[]
                {
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconCrown,
                        badgeColor = XOUIColors.Violet600,
                        title = "Tower of Champions (10 Floors · 1 Heart)",
                        body = "Climb 10 Boss floors on 15×15 with 1 Heart. Every floor has a Hand limit - if you run out of hands or draw, the Boss wins the floor!"
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconSwords,
                        badgeColor = XOUIColors.Rose600,
                        title = "Mutating Blinds & Boss Core (F4, F7, F9, F10)",
                        body = "Twin Dragon requires TWO separate 5-in-a-rows. The Void blocks center 3×3. The Arm disables 1 Relic. Surround Boss Core on 3 sides to Stun + 35c!"
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconFreeze,
                        badgeColor = XOUIColors.Sky500,
                        title = "Boss Equipment (Frost Staff, Mirror Aegis, Hammer)",
                        body = "Frost Staff freezes a cell for 2 ticks after the Boss moves. Mirror Aegis blocks Bomb & Swap. Thunder Hammer gives the Boss double moves."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconFlame,
                        badgeColor = XOUIColors.Amber600,
                        title = "Boss Omens (Extra Challenge = Extra Coins)",
                        body = "From Floor 3+, bosses may roll Elite (+200 ELO), Relentless, Hasty, Short hands (-6 hands), or Wealthy - paying +50% to +100% more coins!"
                    }
                };
            }

            if (isTower2)
            {
                return new[]
                {
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconRelic,
                        badgeColor = XOUIColors.Violet500,
                        title = "Relic Shop, Slot Order & Shape Combos",
                        body = "Equip up to 4 Relics. Drag slots in Shop to pair Mirror Prism & Slot #1 Overclock Coil (+0.35x Mult), or drag out to sell for 50% coins."
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconSwords,
                        badgeColor = XOUIColors.Rose600,
                        title = "Attack Set (3 Relics = +4 Hands & Fury Chain)",
                        body = "Boosts Fork Crits by +40 Base DMG & blasts an enemy stone. Stack War Drum, Glass Cannon, Ember Brand & Shape Relics (+ / ×) for huge multipliers!"
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconShield,
                        badgeColor = XOUIColors.Sky500,
                        title = "Defence Set (3 Relics = -100 ELO & +15 Shield)",
                        body = "Parry Counters grant +25 Shield & freeze Boss threats. Combine Bulwark Idol, Bastion Square (2×2), Phoenix Sigil & Red Talisman to stay unbreakable!"
                    },
                    new GuideEntry
                    {
                        icon = XOProceduralAssets.IconCoin,
                        badgeColor = XOUIColors.Amber500,
                        title = "Economy & Terrain Sets (3 Relics Each)",
                        body = "Economy Set: +25% coins & Golden Interest (+1 hand per 200c, max +4). Terrain Set: +2 Gold Tiles & Living Board; pair with Encircle Ring (◇) for heals!"
                    }
                };
            }

            return new[]
            {
                new GuideEntry
                {
                    icon = XOProceduralAssets.IconRelic,
                    badgeColor = XOUIColors.Violet500,
                    title = "Relic Shop, Slot Order & Drag-to-Sell",
                    body = "Equip up to 4 Relics. Tap any Relic to inspect; drag to reorder for Slot #1 & Mirror Prism, or drag outside the tray to sell for 50% coins."
                },
                new GuideEntry
                {
                    icon = XOProceduralAssets.IconSwords,
                    badgeColor = XOUIColors.Rose600,
                    title = "Attack Set (3 Relics = +4 Hands & Fury Chain)",
                    body = "Forks blast 1 adjacent enemy stone. Includes Twin Threat, Counterstrike, Opening Gambit, Glass Cannon, Rune Breaker, Prism Lens, War Drum & Ember Brand."
                },
                new GuideEntry
                {
                    icon = XOProceduralAssets.IconShield,
                    badgeColor = XOUIColors.Sky500,
                    title = "Defence Set (3 Relics = Boss -100 ELO & Counter)",
                    body = "Blocking a Four freezes a Boss threat cell. Includes Guardian Aegis, Phoenix Sigil, Red Talisman, Crimson Ward, Thaw Charm, Overlord Crown & Bulwark Idol."
                },
                new GuideEntry
                {
                    icon = XOProceduralAssets.IconCoin,
                    badgeColor = XOUIColors.Amber500,
                    title = "Economy & Terrain Sets (3 Relics Each)",
                    body = "Economy Set: +25% coins & Golden Interest (+1 hand per 200c, max +4). Terrain Set: +2 Gold Tiles & Living Board (special tiles respawn nearby)."
                }
            };
        }
    }
}
