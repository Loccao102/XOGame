using System.Collections.Generic;
using UnityEngine;
using XOPlayable.Core;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Presentation lookup and caching for the 10 Tower Boss portrait emblems (<c>Resources/XOUI/boss_f01_nova</c> .. <c>boss_f10_rex</c>)
    /// with deterministic procedural icon fallbacks and concise floor mechanic signature tags.
    /// </summary>
    public static class XOBossVisuals
    {
        private static readonly Dictionary<int, Sprite> _bossSpriteCache = new Dictionary<int, Sprite>(10);

        private static readonly string[] BossResourceKeys =
        {
            "boss_f01_nova",
            "boss_f02_jax",
            "boss_f03_freya",
            "boss_f04_boris",
            "boss_f05_ignis",
            "boss_f06_vane",
            "boss_f07_raiden",
            "boss_f08_kage",
            "boss_f09_sylvan",
            "boss_f10_rex"
        };

        /// <summary>
        /// Returns the resource key (<c>boss_f01_nova</c> .. <c>boss_f10_rex</c>) for a 1-based Tower floor number.
        /// </summary>
        public static string GetBossResourceKey(int floorNumber)
        {
            int idx = Mathf.Clamp(floorNumber, 1, BossResourceKeys.Length) - 1;
            return BossResourceKeys[idx];
        }

        /// <summary>
        /// Loads and caches the bespoke 128x128 3D sticker boss portrait from <c>Resources/XOUI/boss_fXX_*</c>,
        /// falling back cleanly to <see cref="XOProceduralAssets"/> icons in headless tests.
        /// </summary>
        public static Sprite GetBossSprite(int floorNumber)
        {
            int clamped = Mathf.Clamp(floorNumber, 1, BossResourceKeys.Length);
            if (_bossSpriteCache.TryGetValue(clamped, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string key = BossResourceKeys[clamped - 1];
            Sprite loaded = Resources.Load<Sprite>("XOUI/" + key);
            if (loaded != null)
            {
                loaded.name = key;
                _bossSpriteCache[clamped] = loaded;
                return loaded;
            }

            Sprite fallback = GetProceduralFallback(clamped);
            if (fallback != null)
            {
                _bossSpriteCache[clamped] = fallback;
            }
            return fallback;
        }

        /// <summary>
        /// Concise 1-2 word mechanic signature badge for the Tower Boss Card identity pill.
        /// </summary>
        public static string GetBossSignatureTag(TowerFloorBlind blind)
        {
            if (blind == null)
            {
                return "Classic";
            }
            return GetBossSignatureTag(blind.floorNumber);
        }

        /// <summary>
        /// Concise 1-2 word mechanic signature badge for a 1-based Tower floor number.
        /// </summary>
        public static string GetBossSignatureTag(int floorNumber)
        {
            switch (Mathf.Clamp(floorNumber, 1, 10))
            {
                case 1: return "Classic";
                case 2: return "Mines & Warp";
                case 3: return "25-Move Rush";
                case 4: return "Void + Core";
                case 5: return "Relic Seal";
                case 6: return "Gravity";
                case 7: return "Gobblet + Core";
                case 8: return "Twin 5";
                case 9: return "Fog + Core";
                case 10: return "Final Boss";
                default: return "Classic";
            }
        }

        /// <summary>
        /// Ultra-concise 3-5 word mechanic summary shown directly beneath the Boss Name.
        /// </summary>
        public static string GetShortFloorRule(int floorNumber)
        {
            switch (Mathf.Clamp(floorNumber, 1, 10))
            {
                case 1: return "Connect 5 to win";
                case 2: return "Hidden Mines & Warp Portals";
                case 3: return "Win in 25 moves · Ice Freeze";
                case 4: return "3x3 Dead Zone · Surround Core";
                case 5: return "1 Relic Sealed · Open-5 Win";
                case 6: return "Gravity Drop · Connect 5";
                case 7: return "Stack Pieces · Surround Core";
                case 8: return "Build TWO 5-in-a-rows";
                case 9: return "Blizzard Fog · Surround Core";
                case 10: return "2x5 Lines · Collapsing Board";
                default: return "Connect 5 to win";
            }
        }

        /// <summary>
        /// Equipment icon sprite for Boss Gear chips on the Tower Hero Card.
        /// </summary>
        public static Sprite GetEquipmentIcon(BotEquipmentType equip)
        {
            switch (equip)
            {
                case BotEquipmentType.MirrorAegis: return XOProceduralAssets.IconShield;
                case BotEquipmentType.FrostStaff: return XOProceduralAssets.IconFreeze;
                case BotEquipmentType.ThunderHammer: return XOProceduralAssets.IconLightning;
                case BotEquipmentType.ThornArmor: return XOProceduralAssets.IconRock;
                case BotEquipmentType.FlameBlade: return XOProceduralAssets.IconFlame;
                case BotEquipmentType.OmniCrown: return XOProceduralAssets.IconCrown;
                default: return XOProceduralAssets.IconSwords;
            }
        }

        /// <summary>
        /// Concise tactical explanation of each Boss Equipment ability for the Boss Dossier popup.
        /// </summary>
        public static string GetEquipmentDescription(BotEquipmentType equip)
        {
            switch (equip)
            {
                case BotEquipmentType.MirrorAegis:
                    return "Immune to your Bomb and Swap tactical skills.";
                case BotEquipmentType.FrostStaff:
                    return "Freezes your threatening open square for 3 turns.";
                case BotEquipmentType.ThunderHammer:
                    return "Unleashes a double move periodically during the match.";
                case BotEquipmentType.ThornArmor:
                    return "Locks an adjacent threat line with a rock obstacle.";
                case BotEquipmentType.FlameBlade:
                    return "Tactically bombs 1 of your threatening pieces.";
                case BotEquipmentType.OmniCrown:
                    return "Supreme Boss relic: Cryo Freeze + periodic Double Move.";
                default:
                    return "Standard tactical AI with no extra boss equipment.";
            }
        }

        private static Sprite GetProceduralFallback(int floorNumber)
        {
            switch (floorNumber)
            {
                case 1: return XOProceduralAssets.IconSwords;
                case 2: return XOProceduralAssets.IconBomb;
                case 3: return XOProceduralAssets.IconFreeze;
                case 4: return XOProceduralAssets.IconShield;
                case 5: return XOProceduralAssets.IconFlame;
                case 6: return XOProceduralAssets.IconRock;
                case 7: return XOProceduralAssets.IconLightning;
                case 8: return XOProceduralAssets.IconSwords;
                case 9: return XOProceduralAssets.IconFreeze;
                case 10: return XOProceduralAssets.IconCrown;
                default: return XOProceduralAssets.IconSwords;
            }
        }
    }
}
