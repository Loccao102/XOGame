using UnityEngine;
using XOPlayable.Core;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// Presentation lookups for relics. They live here, not on <see cref="CaroRelic"/>, so the rules in
    /// <c>Core</c> never reference sprites or procedural art.
    /// </summary>
    public static class XORelicVisuals
    {
        public static Color GetRarityColor(this CaroRelic relic)
        {
            return relic.rarity switch
            {
                CaroRelicRarity.Common => XOProceduralAssets.ColMuted,
                CaroRelicRarity.Uncommon => XOProceduralAssets.ColSky,
                CaroRelicRarity.Rare => XOProceduralAssets.ColLilac,
                CaroRelicRarity.Legendary => XOProceduralAssets.ColSun,
                _ => Color.white
            };
        }

        public static Color GetArchetypeColor(RelicArchetype arch)
        {
            return arch switch
            {
                RelicArchetype.Attack  => XOProceduralAssets.ColCoral,
                RelicArchetype.Defence => XOProceduralAssets.ColSky,
                RelicArchetype.Economy => XOProceduralAssets.ColSun,
                RelicArchetype.Terrain => XOProceduralAssets.ColMint,
                _ => XOProceduralAssets.ColLilac
            };
        }

        public static Sprite GetIcon(this CaroRelic relic)
        {
            return relic.type switch
            {
                CaroRelicType.DiagonalPrism   => XOProceduralAssets.IconRelic,
                CaroRelicType.TwinThreat      => XOProceduralAssets.IconSwords,
                CaroRelicType.KnightStep      => XOProceduralAssets.IconTrophy,
                CaroRelicType.GuardianAegis   => XOProceduralAssets.IconShield,
                CaroRelicType.AlchemistStone  => XOProceduralAssets.IconCoin,
                CaroRelicType.MinePlanter     => XOProceduralAssets.IconBomb,
                CaroRelicType.ChronoPocket    => XOProceduralAssets.IconUndo,
                CaroRelicType.BountyHunter    => XOProceduralAssets.IconChest,
                CaroRelicType.ShatterHammer   => XOProceduralAssets.IconRock,
                CaroRelicType.Telescope       => XOProceduralAssets.IconHint,
                CaroRelicType.VampireFang     => XOProceduralAssets.IconHeart,
                CaroRelicType.CrownOfOmni     => XOProceduralAssets.IconCrown,
                CaroRelicType.ThawCharm       => XOProceduralAssets.IconFreeze,
                CaroRelicType.Counterstrike   => XOProceduralAssets.IconLightning,
                CaroRelicType.Hourglass       => XOProceduralAssets.IconUndo,
                CaroRelicType.RedTalisman     => XOProceduralAssets.IconHeart,
                CaroRelicType.CrimsonWard     => XOProceduralAssets.IconShield,
                CaroRelicType.SecondWind      => XOProceduralAssets.IconHint,
                CaroRelicType.FortuneScroll   => XOProceduralAssets.IconCoin,
                CaroRelicType.OpeningGambit   => XOProceduralAssets.IconSwords,
                CaroRelicType.GlassCannon     => XOProceduralAssets.IconBomb,
                CaroRelicType.CursedCoin      => XOProceduralAssets.IconFlame,
                CaroRelicType.FateDice        => XOProceduralAssets.IconLuckyWheel,
                CaroRelicType.Haggler         => XOProceduralAssets.IconChest,
                CaroRelicType.SiegeRam        => XOProceduralAssets.IconRock,
                CaroRelicType.WarDrum         => XOProceduralAssets.IconSwords,
                CaroRelicType.EmberBrand      => XOProceduralAssets.IconFlame,
                CaroRelicType.BulwarkIdol     => XOProceduralAssets.IconShield,
                CaroRelicType.MerchantCrown   => XOProceduralAssets.IconCoin,
                CaroRelicType.CartographerEye => XOProceduralAssets.IconHint,
                // 6 Breakthrough Relics (Slot Order, Rule-Bender, High-Risk Pact)
                CaroRelicType.MirrorPrism     => XOProceduralAssets.IconRelic,
                CaroRelicType.OverclockCoil   => XOProceduralAssets.IconLightning,
                CaroRelicType.DominoGauntlet  => XOProceduralAssets.IconSwap,
                CaroRelicType.TorusRing       => XOProceduralAssets.IconSwap,
                CaroRelicType.PhantomBridge   => XOProceduralAssets.IconCrown,
                CaroRelicType.BloodPact       => XOProceduralAssets.IconFlame,
                // 4 Shape-Capture Relics (Tower 2.0)
                CaroRelicType.CrossSigil      => XOProceduralAssets.IconLightning,
                CaroRelicType.XBladeCrest     => XOProceduralAssets.IconSwords,
                CaroRelicType.BastionSquare   => XOProceduralAssets.IconShield,
                CaroRelicType.EncircleRing    => XOProceduralAssets.IconHeart,
                _ => XOProceduralAssets.IconRelic
            };
        }
    }
}
