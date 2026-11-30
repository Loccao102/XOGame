using System;
using System.Collections.Generic;
using UnityEngine;
using XOPlayable.Core;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Public facade for UI sprites, theme-skinned 3D surfaces, custom PNG icon overrides (<c>Resources/XOUI/</c>),
    /// and synthesized procedural audio.
    /// </summary>
    public static class XOProceduralAssets
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> _themedSurfaceCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> _themedPieceCache = new Dictionary<string, Sprite>();

        public static XOUIThemeStyle ActiveStyle { get; private set; } = XOUIThemeStyle.JellyPop;
        public static Color ActiveXColor { get; private set; } = XOTexturePrimitives.Hex("#38B2FF");
        public static Color ActiveXEdgeColor { get; private set; } = XOTexturePrimitives.Hex("#1585D6");
        public static Color ActiveOColor { get; private set; } = XOTexturePrimitives.Hex("#FF5E7E");
        public static Color ActiveOEdgeColor { get; private set; } = XOTexturePrimitives.Hex("#D9385A");

        // =====================================================================
        // SHARED ACCENT PALETTE
        // =====================================================================
        public static readonly Color ColInk       = XOTexturePrimitives.ColInk;
        public static readonly Color ColMuted     = XOTexturePrimitives.ColMuted;
        public static readonly Color ColMint      = XOTexturePrimitives.ColMint;
        public static readonly Color ColMintEdge  = XOTexturePrimitives.ColMintEdge;
        public static readonly Color ColSky       = XOTexturePrimitives.ColSky;
        public static readonly Color ColSkyEdge   = XOTexturePrimitives.ColSkyEdge;
        public static readonly Color ColLilac     = XOTexturePrimitives.ColLilac;
        public static readonly Color ColLilacEdge = XOTexturePrimitives.ColLilacEdge;
        public static readonly Color ColPeach     = XOTexturePrimitives.ColPeach;
        public static readonly Color ColPeachEdge = XOTexturePrimitives.ColPeachEdge;
        public static readonly Color ColSun       = XOTexturePrimitives.ColSun;
        public static readonly Color ColSunEdge   = XOTexturePrimitives.ColSunEdge;
        public static readonly Color ColCoral     = XOTexturePrimitives.ColCoral;
        public static readonly Color ColCoralEdge = XOTexturePrimitives.ColCoralEdge;
        public static readonly Color ColTileEdge  = XOTexturePrimitives.ColTileEdge;
        public static readonly Color ColCardBg    = XOTexturePrimitives.ColCardBg;

        /// <summary>
        /// Sets the active tactile surface &amp; X/O piece theme style. Cached per theme for zero-allocation live switching.
        /// </summary>
        public static void SetActiveThemeStyle(XOUIThemeStyle style, Color xColor, Color xEdgeColor, Color oColor, Color oEdgeColor)
        {
            ActiveStyle = style;
            ActiveXColor = xColor;
            ActiveXEdgeColor = xEdgeColor;
            ActiveOColor = oColor;
            ActiveOEdgeColor = oEdgeColor;
        }

        // =====================================================================
        // THEME-SKINNED ROUND & PLUMP 3D UI SURFACES & BOARD TILES
        // =====================================================================
        public static Sprite RoundedRectSprite  => GetOrBuild("ui_rounded_rect", () => XOTexturePrimitives.CreateRoundedRectSprite(64, 64, 22f, 22));
        public static Sprite SoftCellSprite     => GetThemedSurfaceSprite(ActiveStyle, "ui_soft_cell");
        public static Sprite PillSprite         => GetOrBuild("ui_pill", () => XOTexturePrimitives.CreateRoundedRectSprite(64, 64, 28f, 28));
        public static Sprite CircleSprite       => GetOrBuild("ui_circle", () => XOTexturePrimitives.CreateCircleSprite(64));
        public static Sprite HintTargetSprite   => GetOrBuild("ui_hint_target", () => XOTexturePrimitives.CreateHintTargetSprite(128));
        public static Sprite CardPanelSprite      => GetThemedSurfaceSprite(ActiveStyle, "ui_card_panel");
        public static Sprite RecessedSlotSprite   => GetThemedSurfaceSprite(ActiveStyle, "ui_recessed_slot");
        public static Sprite Button3DSprite       => GetThemedSurfaceSprite(ActiveStyle, "ui_btn_3d");
        public static Sprite Pill3DSprite         => GetThemedSurfaceSprite(ActiveStyle, "ui_pill_3d");
        public static Sprite ModalShadowSprite    => GetOrBuild("ui_modal_shadow", () => XOTexturePrimitives.CreateModalShadowSprite(128));
        public static Sprite ModalCardSprite      => GetThemedSurfaceSprite(ActiveStyle, "ui_modal_card");
        public static Sprite ModalHeaderCapSprite => GetThemedSurfaceSprite(ActiveStyle, "ui_modal_header_cap");
        public static Sprite ModalSoftCardSprite  => GetThemedSurfaceSprite(ActiveStyle, "ui_modal_soft_card");
        public static Sprite ModalTraySprite      => GetThemedSurfaceSprite(ActiveStyle, "ui_modal_tray");
        /// <summary>White strip that is opaque at the top and fully transparent at the bottom; tint it to blend a top colour into whatever sits behind it.</summary>
        public static Sprite GridTileSprite     => GetOrBuild("ui_grid_tile", () => XOTexturePrimitives.CreateGridTileSprite(80));
        public static Sprite VerticalFadeSprite => GetOrBuild("ui_vertical_fade", () => XOTexturePrimitives.CreateVerticalFadeSprite(128));
        public static Sprite WheelDiscSprite    => GetOrBuild("ui_wheel_disc", () => XOWheelSprites.CreateWheelDiscSprite(512));
        public static Sprite WheelRimSprite     => GetOrBuild("ui_wheel_rim", () => XOWheelSprites.CreateWheelRimSprite(512));
        public static Sprite WheelHubSprite     => GetOrBuild("ui_wheel_hub", () => XOWheelSprites.CreateWheelHubSprite(160));
        public static Sprite WheelPointerSprite => GetOrBuild("ui_wheel_pointer", () => XOWheelSprites.CreateWheelPointerSprite(96, 112));

        public static Sprite GetThemedSurfaceSprite(XOUIThemeStyle style, string surfaceKey)
        {
            string cacheKey = $"{(int)style}_{surfaceKey}";
            if (_themedSurfaceCache.TryGetValue(cacheKey, out Sprite s) && s != null)
                return s;

            s = surfaceKey switch
            {
                "ui_btn_3d"           => XOTexturePrimitives.CreateTactile3DButtonSprite(128, 128, 36f, 38, style),
                "ui_pill_3d"          => XOTexturePrimitives.CreateTactile3DButtonSprite(128, 80, 36f, 36, style),
                "ui_card_panel"       => XOTexturePrimitives.CreateBeveledCardSprite(128, 128, 34f, 36, style),
                "ui_recessed_slot"    => XOTexturePrimitives.CreateRecessedSlotSprite(96, 96, 24f, 26, style),
                "ui_soft_cell"        => XOTexturePrimitives.CreateBeveledCellSprite(96, style),
                "ui_modal_card"       => XOTexturePrimitives.CreateModalCardSprite(128, style),
                "ui_modal_header_cap" => XOTexturePrimitives.CreateModalHeaderCapSprite(128, style),
                "ui_modal_soft_card"  => XOTexturePrimitives.CreateModalSoftCardSprite(96, style),
                "ui_modal_tray"       => XOTexturePrimitives.CreateModalTraySprite(96, style),
                _                     => XOTexturePrimitives.CreateTactile3DButtonSprite(128, 128, 36f, 38, style)
            };
            s.name = surfaceKey;
            _themedSurfaceCache[cacheKey] = s;
            return s;
        }

        public static Sprite GetThemedPieceSprite(XOUIThemeStyle style, bool isX, Color baseColor, Color edgeColor)
        {
            Color32 c1 = baseColor;
            Color32 c2 = edgeColor;
            string pieceKey = isX ? "piece_x_neon" : "piece_o_neon";
            string cacheKey = $"{(int)style}_{pieceKey}_{c1.r:X2}{c1.g:X2}{c1.b:X2}_{c2.r:X2}{c2.g:X2}{c2.b:X2}";
            if (_themedPieceCache.TryGetValue(cacheKey, out Sprite s) && s != null)
                return s;

            s = isX
                ? XOPieceSprites.CreateXPieceSprite(128, style, baseColor, edgeColor)
                : XOPieceSprites.CreateOPieceSprite(128, style, baseColor, edgeColor);
            s.name = pieceKey;
            _themedPieceCache[cacheKey] = s;
            return s;
        }

        // =====================================================================
        // ILLUSTRATED 3D STICKER ICONS (Resources/XOUI PNGs WITH PROCEDURAL FALLBACK)
        // =====================================================================
        public static Sprite XPieceSprite    => GetThemedPieceSprite(ActiveStyle, true, ActiveXColor, ActiveXEdgeColor);
        public static Sprite OPieceSprite    => GetThemedPieceSprite(ActiveStyle, false, ActiveOColor, ActiveOEdgeColor);
        public static Sprite IconCoin        => GetOrBuild("icon_coin", () => XOHudIcons.CreateCoinIcon(128));
        public static Sprite IconChest       => GetOrBuild("icon_chest", () => XOHudIcons.CreateChestIcon(128));
        public static Sprite IconHint        => GetOrBuild("icon_hint", () => XOActionIcons.CreateHintBulbIcon(128));
        public static Sprite IconUndo        => GetOrBuild("icon_undo", () => XOActionIcons.CreateUndoArrowIcon(128));
        public static Sprite IconBomb        => GetOrBuild("icon_bomb", () => XOActionIcons.CreateBombIcon(128));
        public static Sprite IconFreeze      => GetOrBuild("icon_freeze", () => XOActionIcons.CreateFreezeSnowflakeIcon(128));
        public static Sprite IconSkinShop    => GetOrBuild("icon_skin", () => XOHudIcons.CreatePaletteShopIcon(128));
        public static Sprite IconVideoAd     => GetOrBuild("icon_video_ad", () => XORewardIcons.CreateVideoAdClapperIcon(128));
        public static Sprite IconTrophy      => GetOrBuild("icon_trophy", () => XORewardIcons.CreateTrophyIcon(128));
        public static Sprite IconCrown       => GetOrBuild("icon_crown", () => XORewardIcons.CreateCrownIcon(128));
        public static Sprite IconFlame       => GetOrBuild("icon_flame", () => XOHudIcons.CreateFlameIcon(128));
        public static Sprite IconSwords      => GetOrBuild("icon_swords", () => XORewardIcons.CreateCrossedSwordsIcon(128));
        public static Sprite IconShield      => GetOrBuild("icon_shield", () => XORewardIcons.CreateShieldIcon(128));
        public static Sprite IconSoundOn     => GetOrBuild("icon_sound_on", () => XOHudIcons.CreateSoundIcon(128, false));
        public static Sprite IconSoundOff    => GetOrBuild("icon_sound_off", () => XOHudIcons.CreateSoundIcon(128, true));
        public static Sprite IconNewGame     => GetOrBuild("icon_new_game", () => XOHudIcons.CreatePlayStarIcon(128));
        public static Sprite IconSwap        => GetOrBuild("icon_swap", () => XOActionIcons.CreateSwapArrowsIcon(128));
        public static Sprite IconLightning   => GetOrBuild("icon_lightning", () => XOActionIcons.CreateLightningBoltIcon(128));
        public static Sprite IconRock        => GetOrBuild("icon_rock", () => XOActionIcons.CreateRockObstacleIcon(128));
        public static Sprite IconLeaderboard => GetOrBuild("icon_leaderboard", () => XOHudIcons.CreateLeaderboardPodiumIcon(128));
        public static Sprite IconLuckyWheel  => GetOrBuild("icon_lucky_wheel", () => XOHudIcons.CreateLuckyWheelIcon(128));
        public static Sprite IconHome        => GetOrBuild("icon_home", () => XOActionIcons.CreateHomeIcon(128));
        public static Sprite IconHeart       => GetOrBuild("icon_heart", () => XOActionIcons.CreateHeartIcon(128));
        public static Sprite IconRelic       => GetOrBuild("icon_relic", () => XORewardIcons.CreateRelicJokerIcon(128));
        public static Sprite IconSettings    => GetOrBuild("icon_settings", () => XOHudIcons.CreateSettingsGearIcon(128));
        public static Sprite IconGoldStar    => GetOrBuild("piece_gold_star", () => XOHudIcons.CreatePlayStarIcon(128));
        public static Sprite LogoMyG         => LoadOptionalSprite("logo_myg");
        public static Sprite LogoMyGIcon     => LoadOptionalSprite("logo_myg_icon");

        public static Sprite GetPieceSkinSprite(string skinId, bool isX)
        {
            return skinId switch
            {
                "fire_ice"       => isX ? IconFlame : IconFreeze,
                "sword_shield"   => isX ? IconSwords : IconShield,
                "king_dragon"    => isX ? IconCrown : GetOrBuild("piece_ruby_gem", () => XOPieceSprites.CreateRubyGemIcon(128)),
                "star_moon"      => isX ? IconGoldStar : GetOrBuild("piece_crescent_moon", () => XOPieceSprites.CreateCrescentMoonIcon(128)),
                "noel_holiday"   => isX
                    ? GetOrBuild("piece_noel_tree", () => XOPieceSprites.CreateNoelTreeIcon(128))
                    : GetOrBuild("piece_noel_gift", () => XOPieceSprites.CreateNoelGiftIcon(128)),
                "lunar_fest"     => isX
                    ? GetOrBuild("piece_lunar_lantern", () => XOPieceSprites.CreateLunarLanternIcon(128))
                    : GetOrBuild("piece_lunar_coin", () => XOPieceSprites.CreateLunarCoinIcon(128)),
                "halloween_pack" => isX
                    ? GetOrBuild("piece_spooky_pumpkin", () => XOPieceSprites.CreateSpookyPumpkinIcon(128))
                    : GetOrBuild("piece_spooky_ghost", () => XOPieceSprites.CreateSpookyGhostIcon(128)),
                "sakura_zen"     => isX
                    ? GetOrBuild("piece_sakura_blossom", () => XOPieceSprites.CreateSakuraBlossomIcon(128))
                    : GetOrBuild("piece_sakura_fan", () => XOPieceSprites.CreateSakuraFanIcon(128)),
                "ocean_summer"   => isX
                    ? GetOrBuild("piece_ocean_anchor", () => XOPieceSprites.CreateOceanAnchorIcon(128))
                    : GetOrBuild("piece_ocean_shell", () => XOPieceSprites.CreateOceanShellIcon(128)),
                _                => isX ? XPieceSprite : OPieceSprite
            };
        }

        public static Color Hex(string hex) => XOTexturePrimitives.Hex(hex);
        public static Color WithAlpha(Color c, float a) => XOTexturePrimitives.WithAlpha(c, a);
        public static AudioClip GetSound(string key) => XOProceduralAudio.GetSound(key);
        public static AudioClip GetAmbientBgmLoop() => XOProceduralAudio.GetAmbientBgmLoop();

        private static Sprite GetOrBuild(string key, Func<Sprite> builder)
        {
            if (_spriteCache.TryGetValue(key, out Sprite s) && s != null)
                return s;

            Sprite resSprite = Resources.Load<Sprite>("XOUI/" + key);
            if (resSprite != null)
            {
                resSprite.name = key;
                _spriteCache[key] = resSprite;
                return resSprite;
            }

            s = builder();
            s.name = key;
            _spriteCache[key] = s;
            return s;
        }

        private static Sprite LoadOptionalSprite(string key)
        {
            if (_spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite loaded = Resources.Load<Sprite>("XOUI/" + key);
            if (loaded != null)
            {
                loaded.name = key;
                _spriteCache[key] = loaded;
            }
            return loaded;
        }
    }
}
