namespace XOPlayable.Core
{
    public static class XOThemeDatabase
    {
        private static XOThemePalette[] _themes;
        private static XOPieceSkin[] _pieceSkins;

        public static XOThemePalette[] Themes
        {
            get
            {
                if (_themes == null)
                    _themes = CreateDefaultThemes();
                return _themes;
            }
        }

        public static XOPieceSkin[] PieceSkins
        {
            get
            {
                if (_pieceSkins == null)
                    _pieceSkins = CreateDefaultPieceSkins();
                return _pieceSkins;
            }
        }

        private static XOPieceSkin[] CreateDefaultPieceSkins()
        {
            return new XOPieceSkin[]
            {
                new XOPieceSkin
                {
                    id = "classic_xo",
                    displayName = "Classic X vs O",
                    subtitle = "Plump 3D Theme-Matched Tokens",
                    coinCost = 0,
                    unlockedByDefault = true
                },
                new XOPieceSkin
                {
                    id = "fire_ice",
                    displayName = "Blaze vs Frost",
                    subtitle = "Fire Flame & Ice Crystal",
                    coinCost = 1500,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "sword_shield",
                    displayName = "Blade vs Aegis",
                    subtitle = "Royal Knights Emblem",
                    coinCost = 2500,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "king_dragon",
                    displayName = "Crown vs Ruby",
                    subtitle = "Imperial Gold & Crimson Gem",
                    coinCost = 3500,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "star_moon",
                    displayName = "Nova vs Lunar",
                    subtitle = "Celestial Star & Crescent Moon",
                    coinCost = 5000,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "noel_holiday",
                    displayName = "Tree vs Gift",
                    subtitle = "Christmas Tree & Ribbon Present",
                    coinCost = 2000,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "lunar_fest",
                    displayName = "Lantern vs Coin",
                    subtitle = "Red Silk Lantern & Gold Coin",
                    coinCost = 2500,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "halloween_pack",
                    displayName = "Pumpkin vs Ghost",
                    subtitle = "Jack-o-Lantern & Friendly Ghost",
                    coinCost = 3000,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "sakura_zen",
                    displayName = "Sakura vs Fan",
                    subtitle = "Cherry Blossom & Imperial Fan",
                    coinCost = 2200,
                    unlockedByDefault = false
                },
                new XOPieceSkin
                {
                    id = "ocean_summer",
                    displayName = "Anchor vs Shell",
                    subtitle = "Golden Anchor & Pearl Seashell",
                    coinCost = 2500,
                    unlockedByDefault = false
                }
            };
        }

        private static XOThemePalette[] CreateDefaultThemes()
        {
            return new XOThemePalette[]
            {
                new XOThemePalette
                {
                    id = "jelly_pop",
                    displayName = "Jelly Pop",
                    subtitle = "Glossy Candy Toy · Plump & Juicy",
                    coinCost = 0,
                    unlockedByDefault = true,
                    uiStyle = XOUIThemeStyle.JellyPop,
                    backgroundTop = Hex("#FFF6E5"),
                    backgroundBottom = Hex("#D8F1FF"),
                    headerCardColor = Hex("#FFFDF8"),
                    panelSurfaceColor = Hex("#FFFDF8"),
                    panelBorderColor = Hex("#E8D3B9"),
                    boardFrameColor = Hex("#D99B66"),
                    cellNormalColor = Hex("#FFF5E1"),
                    cellAlternateColor = Hex("#FCEBD0"),
                    cellHoverColor = Hex("#E5F5FF"),
                    cellLastMoveColor = Hex("#FFE09E"),
                    cellWinHighlightColor = Hex("#A9F3D0"),
                    xColor = Hex("#38B2FF"),
                    xGlowColor = Hex("#1585D6"),
                    oColor = Hex("#FF5E7E"),
                    oGlowColor = Hex("#D9385A"),
                    primaryTextColor = Hex("#4A2B1D"),
                    secondaryTextColor = Hex("#8C6954"),
                    accentColor = Hex("#4CD97B"),
                    goldAdColor = Hex("#FFC83D")
                },
                new XOThemePalette
                {
                    id = "marshmallow_clay",
                    displayName = "Marshmallow Clay",
                    subtitle = "Soft Squishy 3D Pastel Clay",
                    coinCost = 1500,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.MarshmallowClay,
                    backgroundTop = Hex("#F5ECFA"),
                    backgroundBottom = Hex("#E5E9FA"),
                    headerCardColor = Hex("#FFFDFB"),
                    panelSurfaceColor = Hex("#FFFBF8"),
                    panelBorderColor = Hex("#E4D8E8"),
                    boardFrameColor = Hex("#F3E5DC"),
                    cellNormalColor = Hex("#ECE0D8"),
                    cellAlternateColor = Hex("#E4D5CB"),
                    cellHoverColor = Hex("#E6F2FF"),
                    cellLastMoveColor = Hex("#FBE3C2"),
                    cellWinHighlightColor = Hex("#BDF3DC"),
                    xColor = Hex("#5BA8F7"),
                    xGlowColor = Hex("#3382D6"),
                    oColor = Hex("#F77486"),
                    oGlowColor = Hex("#D64B60"),
                    primaryTextColor = Hex("#3D314F"),
                    secondaryTextColor = Hex("#7A6E8F"),
                    accentColor = Hex("#5ED8A8"),
                    goldAdColor = Hex("#FFD060")
                },
                new XOThemePalette
                {
                    id = "wooden_toybox",
                    displayName = "Wooden Toybox",
                    subtitle = "Cozy Honey Wood & Glazed Ceramic",
                    coinCost = 3000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.WoodenToybox,
                    backgroundTop = Hex("#FFF4DC"),
                    backgroundBottom = Hex("#EFD8B2"),
                    headerCardColor = Hex("#FFF9ED"),
                    panelSurfaceColor = Hex("#FFF8EB"),
                    panelBorderColor = Hex("#D4B084"),
                    boardFrameColor = Hex("#C9894B"),
                    cellNormalColor = Hex("#FFF8E8"),
                    cellAlternateColor = Hex("#F4E3C5"),
                    cellHoverColor = Hex("#E6F3FF"),
                    cellLastMoveColor = Hex("#FFD98A"),
                    cellWinHighlightColor = Hex("#9EEBBE"),
                    xColor = Hex("#2F93DB"),
                    xGlowColor = Hex("#1669A8"),
                    oColor = Hex("#E85454"),
                    oGlowColor = Hex("#BA2E2E"),
                    primaryTextColor = Hex("#452715"),
                    secondaryTextColor = Hex("#876346"),
                    accentColor = Hex("#4EC978"),
                    goldAdColor = Hex("#F7B831")
                },
                new XOThemePalette
                {
                    id = "cartoon_sticker",
                    displayName = "Cartoon Sticker",
                    subtitle = "Bubbly Pop Art & Bold Comic Ink",
                    coinCost = 5000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.CartoonSticker,
                    backgroundTop = Hex("#FFFBEA"),
                    backgroundBottom = Hex("#EBDFFF"),
                    headerCardColor = Hex("#FFFFFF"),
                    panelSurfaceColor = Hex("#FFFFFF"),
                    panelBorderColor = Hex("#C4B0F7"),
                    boardFrameColor = Hex("#B89DF5"),
                    cellNormalColor = Hex("#FFFDF5"),
                    cellAlternateColor = Hex("#F3ECFF"),
                    cellHoverColor = Hex("#DFF4FF"),
                    cellLastMoveColor = Hex("#FFE680"),
                    cellWinHighlightColor = Hex("#96F2C5"),
                    xColor = Hex("#2FAFFF"),
                    xGlowColor = Hex("#117ED4"),
                    oColor = Hex("#FF5473"),
                    oGlowColor = Hex("#D42C4E"),
                    primaryTextColor = Hex("#1B1F3B"),
                    secondaryTextColor = Hex("#5A5F85"),
                    accentColor = Hex("#3FD68A"),
                    goldAdColor = Hex("#FFD23F")
                },
                new XOThemePalette
                {
                    id = "winter_noel",
                    displayName = "Merry Noel",
                    subtitle = "Candy Cane Snow & Festive Evergreen",
                    coinCost = 2000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.JellyPop,
                    backgroundTop = Hex("#F0FDF4"),
                    backgroundBottom = Hex("#DCFCE7"),
                    headerCardColor = Hex("#FAFFFC"),
                    panelSurfaceColor = Hex("#F7FFF9"),
                    panelBorderColor = Hex("#BBF7D0"),
                    boardFrameColor = Hex("#C53030"),
                    cellNormalColor = Hex("#F2FBF6"),
                    cellAlternateColor = Hex("#E2F5EA"),
                    cellHoverColor = Hex("#FEF2F2"),
                    cellLastMoveColor = Hex("#FDE68A"),
                    cellWinHighlightColor = Hex("#86EFAC"),
                    xColor = Hex("#EF4444"),
                    xGlowColor = Hex("#B91C1C"),
                    oColor = Hex("#16A34A"),
                    oGlowColor = Hex("#15803D"),
                    primaryTextColor = Hex("#14532D"),
                    secondaryTextColor = Hex("#3F6212"),
                    accentColor = Hex("#22C55E"),
                    goldAdColor = Hex("#F59E0B")
                },
                new XOThemePalette
                {
                    id = "lunar_new_year",
                    displayName = "Lunar New Year",
                    subtitle = "Lucky Lantern & Golden Tet Blossom",
                    coinCost = 2500,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.WoodenToybox,
                    backgroundTop = Hex("#FFF7ED"),
                    backgroundBottom = Hex("#FFEDD5"),
                    headerCardColor = Hex("#FFFBF5"),
                    panelSurfaceColor = Hex("#FFF9F0"),
                    panelBorderColor = Hex("#FDBA74"),
                    boardFrameColor = Hex("#C83228"),
                    cellNormalColor = Hex("#FFF7E8"),
                    cellAlternateColor = Hex("#FDE6C4"),
                    cellHoverColor = Hex("#FEF3C7"),
                    cellLastMoveColor = Hex("#FCD34D"),
                    cellWinHighlightColor = Hex("#A7F3D0"),
                    xColor = Hex("#F59E0B"),
                    xGlowColor = Hex("#B45309"),
                    oColor = Hex("#E11D48"),
                    oGlowColor = Hex("#9F1239"),
                    primaryTextColor = Hex("#451A03"),
                    secondaryTextColor = Hex("#9A3412"),
                    accentColor = Hex("#F59E0B"),
                    goldAdColor = Hex("#FBBF24")
                },
                new XOThemePalette
                {
                    id = "sakura_garden",
                    displayName = "Sakura Blossom",
                    subtitle = "Spring Petals & Soft Kyoto Clay",
                    coinCost = 2000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.MarshmallowClay,
                    backgroundTop = Hex("#FDF2F8"),
                    backgroundBottom = Hex("#FCE7F3"),
                    headerCardColor = Hex("#FFFBFD"),
                    panelSurfaceColor = Hex("#FFF9FC"),
                    panelBorderColor = Hex("#F9A8D4"),
                    boardFrameColor = Hex("#F48FB1"),
                    cellNormalColor = Hex("#FFF2F7"),
                    cellAlternateColor = Hex("#FCE2EC"),
                    cellHoverColor = Hex("#F5F3FF"),
                    cellLastMoveColor = Hex("#FDE68A"),
                    cellWinHighlightColor = Hex("#A7F3D0"),
                    xColor = Hex("#4F46E5"),
                    xGlowColor = Hex("#312E81"),
                    oColor = Hex("#F43F5E"),
                    oGlowColor = Hex("#BE123C"),
                    primaryTextColor = Hex("#4A1D35"),
                    secondaryTextColor = Hex("#834365"),
                    accentColor = Hex("#EC4899"),
                    goldAdColor = Hex("#FBBF24")
                },
                new XOThemePalette
                {
                    id = "spooky_halloween",
                    displayName = "Spooky Night",
                    subtitle = "Twilight Plum & Glowing Pumpkins",
                    coinCost = 3000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.CartoonSticker,
                    backgroundTop = Hex("#1F1230"),
                    backgroundBottom = Hex("#140B22"),
                    headerCardColor = Hex("#2E1D44"),
                    panelSurfaceColor = Hex("#2E1D44"),
                    panelBorderColor = Hex("#6D28D9"),
                    boardFrameColor = Hex("#5B21B6"),
                    cellNormalColor = Hex("#3B2554"),
                    cellAlternateColor = Hex("#311D47"),
                    cellHoverColor = Hex("#4C2E6E"),
                    cellLastMoveColor = Hex("#7C2D12"),
                    cellWinHighlightColor = Hex("#065F46"),
                    xColor = Hex("#FF7A1A"),
                    xGlowColor = Hex("#C2410C"),
                    oColor = Hex("#5EEAD4"),
                    oGlowColor = Hex("#0F766E"),
                    primaryTextColor = Hex("#FFF7ED"),
                    secondaryTextColor = Hex("#D8B4FE"),
                    accentColor = Hex("#F97316"),
                    goldAdColor = Hex("#FACC15")
                },
                new XOThemePalette
                {
                    id = "ocean_coral",
                    displayName = "Coral Lagoon",
                    subtitle = "Tropical Aqua Pearl & Sunset Coral",
                    coinCost = 2500,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.JellyPop,
                    backgroundTop = Hex("#ECFEFF"),
                    backgroundBottom = Hex("#CFFAFE"),
                    headerCardColor = Hex("#F8FEFF"),
                    panelSurfaceColor = Hex("#F4FDFF"),
                    panelBorderColor = Hex("#67E8F9"),
                    boardFrameColor = Hex("#14B8A6"),
                    cellNormalColor = Hex("#E6FFFA"),
                    cellAlternateColor = Hex("#CCFBF1"),
                    cellHoverColor = Hex("#E0F2FE"),
                    cellLastMoveColor = Hex("#FDE68A"),
                    cellWinHighlightColor = Hex("#6EE7B7"),
                    xColor = Hex("#1D4ED8"),
                    xGlowColor = Hex("#1E3A8A"),
                    oColor = Hex("#FB7185"),
                    oGlowColor = Hex("#E11D48"),
                    primaryTextColor = Hex("#0F3F4C"),
                    secondaryTextColor = Hex("#1D6E7A"),
                    accentColor = Hex("#06B6D4"),
                    goldAdColor = Hex("#FBBF24")
                },
                new XOThemePalette
                {
                    id = "royal_midnight",
                    displayName = "Starlight Palace",
                    subtitle = "Velvet Midnight Gold & Celestial Blue",
                    coinCost = 4000,
                    unlockedByDefault = false,
                    uiStyle = XOUIThemeStyle.MarshmallowClay,
                    backgroundTop = Hex("#131B36"),
                    backgroundBottom = Hex("#0B1024"),
                    headerCardColor = Hex("#1B2548"),
                    panelSurfaceColor = Hex("#1B2548"),
                    panelBorderColor = Hex("#3B4F8A"),
                    boardFrameColor = Hex("#312E81"),
                    cellNormalColor = Hex("#23305A"),
                    cellAlternateColor = Hex("#1C274B"),
                    cellHoverColor = Hex("#2E3F73"),
                    cellLastMoveColor = Hex("#78350F"),
                    cellWinHighlightColor = Hex("#065F46"),
                    xColor = Hex("#FACC15"),
                    xGlowColor = Hex("#B45309"),
                    oColor = Hex("#38BDF8"),
                    oGlowColor = Hex("#0284C7"),
                    primaryTextColor = Hex("#F8FAFC"),
                    secondaryTextColor = Hex("#94A3B8"),
                    accentColor = Hex("#EAB308"),
                    goldAdColor = Hex("#FDE047")
                }
            };
        }

        public static bool IsThemeUnlocked(string id)
        {
            foreach (var t in Themes)
            {
                if (t.id == id && t.unlockedByDefault) return true;
            }
            return XOStorage.GetInt("XO_Theme_Unlocked_" + id, 0) == 1;
        }

        public static void UnlockTheme(string id)
        {
            XOStorage.SetInt("XO_Theme_Unlocked_" + id, 1);
            XOStorage.Save();
        }

        public static int GetSelectedThemeIndex()
        {
            int idx = XOStorage.GetInt("XO_Selected_Theme", 0);
            if (idx < 0 || idx >= Themes.Length) idx = 0;
            if (!IsThemeUnlocked(Themes[idx].id)) idx = 0;
            return idx;
        }

        public static void SetSelectedThemeIndex(int index)
        {
            if (index >= 0 && index < Themes.Length)
            {
                XOStorage.SetInt("XO_Selected_Theme", index);
                XOStorage.Save();
            }
        }

        public static bool IsPieceSkinUnlocked(string id)
        {
            foreach (var s in PieceSkins)
            {
                if (s.id == id && s.unlockedByDefault) return true;
            }
            return XOStorage.GetInt("XO_PieceSkin_Unlocked_" + id, 0) == 1;
        }

        public static void UnlockPieceSkin(string id)
        {
            XOStorage.SetInt("XO_PieceSkin_Unlocked_" + id, 1);
            XOStorage.Save();
        }

        public static int GetSelectedPieceSkinIndex()
        {
            int idx = XOStorage.GetInt("XO_Selected_PieceSkin", 0);
            if (idx < 0 || idx >= PieceSkins.Length) idx = 0;
            if (!IsPieceSkinUnlocked(PieceSkins[idx].id)) idx = 0;
            return idx;
        }

        public static void SetSelectedPieceSkinIndex(int index)
        {
            if (index >= 0 && index < PieceSkins.Length)
            {
                XOStorage.SetInt("XO_Selected_PieceSkin", index);
                XOStorage.Save();
            }
        }

        public static XOColor Hex(string hex) => XOColor.FromHex(hex);
    }
}

