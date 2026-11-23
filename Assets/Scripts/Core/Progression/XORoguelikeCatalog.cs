using System.Collections.Generic;

namespace XOPlayable.Core
{
    public static class XORoguelikeCatalog
    {
        public static readonly Dictionary<CaroRelicType, CaroRelic> RelicDatabase = new Dictionary<CaroRelicType, CaroRelic>
        {
            {
                CaroRelicType.DiagonalPrism,
                new CaroRelic
                {
                    type = CaroRelicType.DiagonalPrism,
                    id = "relic_diag_prism",
                    name = "Prism Lens",
                    description = "Open-ended 4-in-a-row on a diagonal counts as an instant win in Tower floors!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 45
                }
            },
            {
                CaroRelicType.TwinThreat,
                new CaroRelic
                {
                    type = CaroRelicType.TwinThreat,
                    id = "relic_twin_threat",
                    name = "Twin Threat",
                    description = "Creating an Open-3 instantly grants +1 extra turn! (Once per match)",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 40
                }
            },
            {
                CaroRelicType.KnightStep,
                new CaroRelic
                {
                    type = CaroRelicType.KnightStep,
                    id = "relic_knight_step",
                    name = "Dragon Edge",
                    description = "Each stone placed a knight's move from one of yours earns +10 Coins!",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.GuardianAegis,
                new CaroRelic
                {
                    type = CaroRelicType.GuardianAegis,
                    id = "relic_guardian_aegis",
                    name = "Guardian Aegis",
                    description = "When Boss threatens a winning 5, automatically freezes that threat cell for 2 turns!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 55
                }
            },
            {
                CaroRelicType.AlchemistStone,
                new CaroRelic
                {
                    type = CaroRelicType.AlchemistStone,
                    id = "relic_alchemist_stone",
                    name = "Alchemist Core",
                    description = "Every 4 pieces you place automatically generates +10 bonus Coins!",
                    rarity = CaroRelicRarity.Common,
                    cost = 30
                }
            },
            {
                CaroRelicType.MinePlanter,
                new CaroRelic
                {
                    type = CaroRelicType.MinePlanter,
                    id = "relic_mine_planter",
                    name = "Mine Planter",
                    description = "Plants 2 hidden landmines each match. Any Boss piece stepping on them explodes!",
                    rarity = CaroRelicRarity.Common,
                    cost = 30
                }
            },
            {
                CaroRelicType.ChronoPocket,
                new CaroRelic
                {
                    type = CaroRelicType.ChronoPocket,
                    id = "relic_chrono_pocket",
                    name = "Chrono Pocket",
                    description = "Grants +2 free Undos at the start of every tower floor!",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.BountyHunter,
                new CaroRelic
                {
                    type = CaroRelicType.BountyHunter,
                    id = "relic_bounty_hunter",
                    name = "Oracle Compass",
                    description = "Special tiles award double Coins & highlights optimal candidate moves!",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.ShatterHammer,
                new CaroRelic
                {
                    type = CaroRelicType.ShatterHammer,
                    id = "relic_shatter_hammer",
                    name = "Rune Breaker",
                    description = "Once per match, placing a piece adjacent to an enemy piece shatters & destroys it!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 50
                }
            },
            {
                CaroRelicType.Telescope,
                new CaroRelic
                {
                    type = CaroRelicType.Telescope,
                    id = "relic_telescope",
                    name = "Hawk Telescope",
                    description = "Reveals all hidden mines across the board from move 1!",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 35
                }
            },
            {
                CaroRelicType.VampireFang,
                new CaroRelic
                {
                    type = CaroRelicType.VampireFang,
                    id = "relic_phoenix_sigil",
                    name = "Phoenix Sigil",
                    description = "Lethal Save: If Boss is about to win, sacred flames incinerate their piece and saves your run!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 70
                }
            },
            {
                CaroRelicType.CrownOfOmni,
                new CaroRelic
                {
                    type = CaroRelicType.CrownOfOmni,
                    id = "relic_crown_omni",
                    name = "Overlord Crown",
                    description = "Bosses play ~2 tiers weaker (-400 Elo) and you earn +30 bonus Coins per win!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 80
                }
            },
            {
                CaroRelicType.ThawCharm,
                new CaroRelic
                {
                    type = CaroRelicType.ThawCharm,
                    id = "relic_thaw_charm",
                    name = "Thaw Charm",
                    description = "Boss ice turns on the Boss: a cell it freezes is locked for the Boss only, you can still play it!",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.RedTalisman,
                new CaroRelic
                {
                    type = CaroRelicType.RedTalisman,
                    id = "relic_red_talisman",
                    name = "Red Talisman",
                    description = "SINGLE USE. When the Boss would win, its winning line is erased and the match goes on!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 60
                }
            },
            {
                CaroRelicType.CrimsonWard,
                new CaroRelic
                {
                    type = CaroRelicType.CrimsonWard,
                    id = "relic_crimson_ward",
                    name = "Crimson Ward",
                    description = "SINGLE USE. Losing a floor costs no Heart. The ward shatters.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 50
                }
            },
            {
                CaroRelicType.SecondWind,
                new CaroRelic
                {
                    type = CaroRelicType.SecondWind,
                    id = "relic_second_wind",
                    name = "Second Wind",
                    description = "SINGLE USE. When you run out of hands, gain 10 more.",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 30
                }
            },
            {
                CaroRelicType.FortuneScroll,
                new CaroRelic
                {
                    type = CaroRelicType.FortuneScroll,
                    id = "relic_fortune_scroll",
                    name = "Fortune Scroll",
                    description = "SINGLE USE. Your next floor victory pays triple coins.",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.OpeningGambit,
                new CaroRelic
                {
                    type = CaroRelicType.OpeningGambit,
                    id = "relic_opening_gambit",
                    name = "Opening Gambit",
                    description = "Your 3rd stone each match grants an extra turn.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 45
                }
            },
            {
                CaroRelicType.GlassCannon,
                new CaroRelic
                {
                    type = CaroRelicType.GlassCannon,
                    id = "relic_glass_cannon",
                    name = "Glass Cannon",
                    description = "-8 hands, but every 12th stone you place grants an extra turn.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 40
                }
            },
            {
                CaroRelicType.CursedCoin,
                new CaroRelic
                {
                    type = CaroRelicType.CursedCoin,
                    id = "relic_cursed_coin",
                    name = "Cursed Coin",
                    description = "The Boss plays +150 Elo, but floor rewards are 50% higher.",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 30
                }
            },
            {
                CaroRelicType.FateDice,
                new CaroRelic
                {
                    type = CaroRelicType.FateDice,
                    id = "relic_fate_dice",
                    name = "Fate Dice",
                    description = "3 gold tiles appear near the center at the start of each match.",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.Haggler,
                new CaroRelic
                {
                    type = CaroRelicType.Haggler,
                    id = "relic_haggler",
                    name = "Haggler's Tag",
                    description = "Relics cost 20% less in the caravan.",
                    rarity = CaroRelicRarity.Common,
                    cost = 25
                }
            },
            {
                CaroRelicType.SiegeRam,
                new CaroRelic
                {
                    type = CaroRelicType.SiegeRam,
                    id = "relic_siege_ram",
                    name = "Siege Ram",
                    description = "Once per match, place a stone on a Rock obstacle and shatter it.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 50
                }
            },
            {
                CaroRelicType.WarDrum,
                new CaroRelic
                {
                    type = CaroRelicType.WarDrum,
                    id = "relic_war_drum",
                    name = "War Drum",
                    description = "ATTACK. +2 hands for every Attack relic you own (itself included).",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 35
                }
            },
            {
                CaroRelicType.BulwarkIdol,
                new CaroRelic
                {
                    type = CaroRelicType.BulwarkIdol,
                    id = "relic_bulwark_idol",
                    name = "Bulwark Idol",
                    description = "DEFENCE. Bosses play 40 Elo weaker for every Defence relic you own.",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 35
                }
            },
            {
                CaroRelicType.MerchantCrown,
                new CaroRelic
                {
                    type = CaroRelicType.MerchantCrown,
                    id = "relic_merchant_crown",
                    name = "Merchant's Crown",
                    description = "ECONOMY. +10% floor rewards for every Economy relic you own.",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 35
                }
            },
            {
                CaroRelicType.CartographerEye,
                new CaroRelic
                {
                    type = CaroRelicType.CartographerEye,
                    id = "relic_cartographer_eye",
                    name = "Cartographer's Eye",
                    description = "TERRAIN. +1 gold tile near the center for every Terrain relic you own.",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 30
                }
            },
            {
                CaroRelicType.EmberBrand,
                new CaroRelic
                {
                    type = CaroRelicType.EmberBrand,
                    id = "relic_ember_brand",
                    name = "Ember Brand",
                    description = "ATTACK. Grows: +1 hand for every floor cleared since you equipped it (max 8). Losing a Heart snuffs it out.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 40
                }
            },
            {
                CaroRelicType.Hourglass,
                new CaroRelic
                {
                    type = CaroRelicType.Hourglass,
                    id = "relic_hourglass",
                    name = "Sand Hourglass",
                    description = "+6 moves (hands) on every floor!",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 30
                }
            },
            {
                CaroRelicType.Counterstrike,
                new CaroRelic
                {
                    type = CaroRelicType.Counterstrike,
                    id = "relic_counterstrike",
                    name = "Counterstrike",
                    description = "Blocking a Four or a fork grants +1 extra turn! (Once per match)",
                    rarity = CaroRelicRarity.Rare,
                    cost = 50
                }
            },
            {
                CaroRelicType.MirrorPrism,
                new CaroRelic
                {
                    type = CaroRelicType.MirrorPrism,
                    id = "relic_mirror_prism",
                    name = "Mirror Prism",
                    description = "SLOT ORDER. Copies & doubles the effect or charges of the Relic directly to its right! Drag slots in Shop to pair.",
                    rarity = CaroRelicRarity.Rare,
                    cost = 55
                }
            },
            {
                CaroRelicType.OverclockCoil,
                new CaroRelic
                {
                    type = CaroRelicType.OverclockCoil,
                    id = "relic_overclock_coil",
                    name = "Overclock Coil",
                    description = "SLOT ORDER. Your Relic in Slot #1 can trigger TWICE per match, and your extra-turn cap rises by +1!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 65
                }
            },
            {
                CaroRelicType.DominoGauntlet,
                new CaroRelic
                {
                    type = CaroRelicType.DominoGauntlet,
                    id = "relic_domino_gauntlet",
                    name = "Domino Gauntlet",
                    description = "RULE-BENDER. Once per match, placing next to a Boss stone pushes it 1 cell backward (even onto mines!).",
                    rarity = CaroRelicRarity.Rare,
                    cost = 45
                }
            },
            {
                CaroRelicType.TorusRing,
                new CaroRelic
                {
                    type = CaroRelicType.TorusRing,
                    id = "relic_torus_ring",
                    name = "Torus Ring",
                    description = "RULE-BENDER. Your horizontal X lines wrap seamlessly across left and right board edges to win!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 60
                }
            },
            {
                CaroRelicType.PhantomBridge,
                new CaroRelic
                {
                    type = CaroRelicType.PhantomBridge,
                    id = "relic_phantom_bridge",
                    name = "Phantom Bridge",
                    description = "RULE-BENDER. Once per match, a 1-gap line (XX_XX or X_XXX) manifests a Phantom X in the gap to complete 5!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 55
                }
            },
            {
                CaroRelicType.BloodPact,
                new CaroRelic
                {
                    type = CaroRelicType.BloodPact,
                    id = "relic_blood_pact",
                    name = "Blood Pact",
                    description = "HIGH-RISK PACT. Both sides win at 4-in-a-row (+100% floor coins)!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 50
                }
            },
            {
                CaroRelicType.CrossSigil,
                new CaroRelic
                {
                    type = CaroRelicType.CrossSigil,
                    id = "relic_cross_sigil",
                    name = "Cross Sigil (+)",
                    description = "SHAPE (+). Form a 5-stone '+' cross with X to unleash Sacred Cross: 90 DMG, +1 Extra Turn & clear the '+'!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 45
                }
            },
            {
                CaroRelicType.XBladeCrest,
                new CaroRelic
                {
                    type = CaroRelicType.XBladeCrest,
                    id = "relic_xblade_crest",
                    name = "X-Blade Crest (×)",
                    description = "SHAPE (×). Form a 5-stone diagonal '×' with X to unleash Execution: 110 CRIT DMG, shatter 1 enemy O & clear!",
                    rarity = CaroRelicRarity.Rare,
                    cost = 55
                }
            },
            {
                CaroRelicType.BastionSquare,
                new CaroRelic
                {
                    type = CaroRelicType.BastionSquare,
                    id = "relic_bastion_square",
                    name = "Bastion Square (2×2)",
                    description = "SHAPE (2×2). Form a 2×2 square of X to unleash Iron Bastion: +25 Shield, 35 DMG & clear the block!",
                    rarity = CaroRelicRarity.Uncommon,
                    cost = 40
                }
            },
            {
                CaroRelicType.EncircleRing,
                new CaroRelic
                {
                    type = CaroRelicType.EncircleRing,
                    id = "relic_encircle_ring",
                    name = "Encircle Ring (◇)",
                    description = "SHAPE (◇). Surround an enemy O on all 4 orthogonal sides to devour it, deal 85 DMG & heal +12 HP!",
                    rarity = CaroRelicRarity.Legendary,
                    cost = 55
                }
            }
        };

        public static readonly TowerFloorBlind[] FloorBlinds = new TowerFloorBlind[]
        {
            new TowerFloorBlind
            {
                floorNumber = 1,
                floorTitle = "Floor 1 - Verdant Plains",
                mapName = "Verdant Plains",
                mapThemeId = "plains",
                mapAccentColor = XOThemeDatabase.Hex("#4ED6A4"),
                bossName = "Apprentice Nova",
                bossTitle = "Novice Challenger",
                bossElo = 650,
                difficulty = AIDifficulty.Easy,
                botEquipment = BotEquipmentType.None,
                blindType = BossBlindType.TheApprentice,
                blindName = "Pure 15x15 Caro",
                blindDescription = "Classic 15x15 Gomoku. Connect 5 pieces in a row to win!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 25,
                variantRule = XOVariantRule.ClassicCaro
            },
            new TowerFloorBlind
            {
                floorNumber = 2,
                floorTitle = "Floor 2 - Jungle Minefield",
                mapName = "Jungle Minefield",
                mapThemeId = "jungle",
                mapAccentColor = XOThemeDatabase.Hex("#10B981"),
                bossName = "Sentinel Jax",
                bossTitle = "Jungle Warden",
                bossElo = 800,
                difficulty = AIDifficulty.Easy,
                botEquipment = BotEquipmentType.None,
                blindType = BossBlindType.ChaosMinefield,
                blindName = "Blast Mines & Warp Portals",
                blindDescription = "15x15 board seeded with 3 hidden landmines & 2 warp portals!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 30,
                variantRule = XOVariantRule.ChaosMinefield
            },
            new TowerFloorBlind
            {
                floorNumber = 3,
                floorTitle = "Floor 3 - Glacial Chasm",
                mapName = "Glacial Chasm",
                mapThemeId = "frost",
                mapAccentColor = XOThemeDatabase.Hex("#0EA5E9"),
                bossName = "Cryo Knight Freya",
                bossTitle = "Frost Knight",
                bossElo = 950,
                difficulty = AIDifficulty.Normal,
                botEquipment = BotEquipmentType.FrostStaff,
                blindType = BossBlindType.TheNeedle,
                blindName = "The Needle (Frost Staff)",
                blindDescription = "Win in 25 moves! Boss equips Frost Staff to freeze your open threat cells.",
                maxPlayerMoves = 25,
                boardSize = 15,
                coinReward = 35,
                variantRule = XOVariantRule.ClassicCaro
            },
            new TowerFloorBlind
            {
                floorNumber = 4,
                floorTitle = "Floor 4 - The Abyssal Void",
                mapName = "The Abyssal Void",
                mapThemeId = "void",
                mapAccentColor = XOThemeDatabase.Hex("#8B5CF6"),
                bossName = "Ironclad Boris",
                bossTitle = "Impenetrable Bastion",
                bossElo = 1100,
                difficulty = AIDifficulty.Normal,
                botEquipment = BotEquipmentType.MirrorAegis,
                blindType = BossBlindType.TheVoid,
                blindName = "The Void (3x3 Dead Zone)",
                blindDescription = "Center 3x3 is blocked + Mirror Aegis. Surround the glowing Boss Core on 3 sides to Stun the Boss!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 40,
                variantRule = XOVariantRule.ClassicCaro
            },
            new TowerFloorBlind
            {
                floorNumber = 5,
                floorTitle = "Floor 5 - Pyro Volcano",
                mapName = "Pyro Volcano",
                mapThemeId = "volcano",
                mapAccentColor = XOThemeDatabase.Hex("#EF4444"),
                bossName = "Pyro Berserker Ignis",
                bossTitle = "Fire Dragon Champion",
                bossElo = 1250,
                difficulty = AIDifficulty.Hard,
                bossSkillMaxUses = 1,
                botEquipment = BotEquipmentType.FlameBlade,
                blindType = BossBlindType.TheArm,
                blindName = "Strict Gomoku Seal (The Arm)",
                blindDescription = "Disables 1 random Relic! Turn 10 Mutation: Double-blocked 5-in-a-row does NOT win! Must win with open ends.",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 45,
                variantRule = XOVariantRule.ClassicCaro,
                hasMidMatchShift = true,
                midMatchShiftTurn = 10,
                midMatchShiftTitle = "MUTATION: GOMOKU SEAL ACTIVATED!",
                midMatchShiftDesc = "Seal engaged! Double-blocked 5-in-a-row does NOT win! Only open ends count!"
            },
            new TowerFloorBlind
            {
                floorNumber = 6,
                floorTitle = "Floor 6 - Gravity Abyss",
                mapName = "Gravity Abyss",
                mapThemeId = "gravity",
                mapAccentColor = XOThemeDatabase.Hex("#F97316"),
                bossName = "Thornguard Vane",
                bossTitle = "Abyssal Warlord",
                bossElo = 1300,
                difficulty = AIDifficulty.Boss,
                bossSkillMaxUses = 2,
                bossSkillCooldown = 10,
                botEquipment = BotEquipmentType.ThornArmor,
                maxPlayerMoves = 80,
                blindType = BossBlindType.GravityDrop,
                blindName = "Gravity Drop (15x15)",
                blindDescription = "15x15 board. Pieces drop to lowest empty column cell! Connect 5 in a row to win! You have 80 hands.",
                boardSize = 15,
                coinReward = 50,
                variantRule = XOVariantRule.GravityDrop
            },
            new TowerFloorBlind
            {
                floorNumber = 7,
                floorTitle = "Floor 7 - Gobblet Colosseum",
                mapName = "Gobblet Colosseum",
                mapThemeId = "gobblet",
                mapAccentColor = XOThemeDatabase.Hex("#3B82F6"),
                bossName = "Thunder Archon Raiden",
                bossTitle = "Thunder God",
                bossElo = 1350,
                difficulty = AIDifficulty.Boss,
                bossSkillMaxUses = 1,
                bossSkillCooldown = 0,
                botEquipment = BotEquipmentType.ThunderHammer,
                blindType = BossBlindType.GobbletStack,
                blindName = "Gobblet Stack (15x15)",
                blindDescription = "Stack up to Lv.3 & devour smaller pieces! Surround the Boss Core on 3 sides to Stun & silence Thunder Hammer!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 60,
                variantRule = XOVariantRule.GobbletStack
            },
            new TowerFloorBlind
            {
                floorNumber = 8,
                floorTitle = "Floor 8 - Twin Dragon Mountain",
                mapName = "Twin Dragon Mountain",
                mapThemeId = "dragon",
                mapAccentColor = XOThemeDatabase.Hex("#14B8A6"),
                bossName = "Shadowblade Kage",
                bossTitle = "Shadow Assassin",
                bossElo = 1450,
                difficulty = AIDifficulty.Boss,
                bossSkillMaxUses = 2,
                bossSkillCooldown = 8,
                botEquipment = BotEquipmentType.FlameBlade,
                blindType = BossBlindType.TwinDragon,
                blindName = "Twin Dragon Awakening (2x5)",
                blindDescription = "Turn 10 Mutation: Boss summons twin dragons! You must build TWO 5-in-a-rows to win!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 70,
                variantRule = XOVariantRule.ClassicCaro,
                hasMidMatchShift = true,
                midMatchShiftTurn = 10,
                midMatchShiftTitle = "MUTATION: TWIN DRAGON AWAKENED!",
                midMatchShiftDesc = "Second dragon summoned! You must complete TWO separate 5-in-a-rows to win!"
            },
            new TowerFloorBlind
            {
                floorNumber = 9,
                floorTitle = "Floor 9 - Mist Fog Citadel",
                mapName = "Mist Fog Citadel",
                mapThemeId = "mist",
                mapAccentColor = XOThemeDatabase.Hex("#A855F7"),
                bossName = "Frost Empress Sylvan",
                bossTitle = "Eternal Frost Queen",
                bossElo = 1550,
                difficulty = AIDifficulty.Boss,
                bossSkillMaxUses = 2,
                bossSkillCooldown = 8,
                botEquipment = BotEquipmentType.FrostStaff,
                blindType = BossBlindType.FogOfWar,
                blindName = "Fog of War & Blizzard",
                blindDescription = "Turn 12 Blizzard freezes 3 cells! Surround the glowing Boss Core on 3 sides to Stun Empress Sylvan!",
                maxPlayerMoves = 0,
                boardSize = 15,
                coinReward = 85,
                variantRule = XOVariantRule.ClassicCaro,
                hasMidMatchShift = true,
                midMatchShiftTurn = 12,
                midMatchShiftTitle = "MUTATION: BLIZZARD STRUCK!",
                midMatchShiftDesc = "Blizzard freezes 3 tactical cells for 2 turns! Fog of War remains active!"
            },
            new TowerFloorBlind
            {
                floorNumber = 10,
                floorTitle = "Floor 10 - Overlord Celestial Summit",
                mapName = "Overlord Celestial Summit",
                mapThemeId = "apex",
                mapAccentColor = XOThemeDatabase.Hex("#F59E0B"),
                bossName = "Overlord Rex",
                bossTitle = "The Almighty",
                bossElo = 1850,
                difficulty = AIDifficulty.Boss,
                bossSkillMaxUses = 2,
                bossSkillCooldown = 8,
                doubleMoveEvery = 8,
                botEquipment = BotEquipmentType.OmniCrown,
                blindType = BossBlindType.OverlordApex,
                blindName = "Overlord Apex (2x5 & Collapse)",
                blindDescription = "FINAL BOSS: Connect TWO 5-in-a-rows within 34 moves on a collapsing board! Shatter Overlord Rex's Boss Core to Stun him!",
                maxPlayerMoves = 34,
                boardSize = 15,
                coinReward = 200,
                variantRule = XOVariantRule.ClassicCaro,
                requiredWinLines = 2,
                hasCollapsingPerimeter = true
            }
        };

        public static int FloorCount => FloorBlinds.Length;

        /// <summary>Hands per floor when a blind does not set its own limit (a full 15x15 draw needs ~112).</summary>
        public const int DefaultMoveLimit = 45;

        public static CaroRelic GetRelicData(CaroRelicType type)
            => RelicDatabase.TryGetValue(type, out CaroRelic r) ? r : null;

        /// <summary>
        /// Returns a pure standalone Relic description tailored to the active Tower mode
        /// with zero cross-mode references between Classic Tower and Boss HP / Shape mode.
        /// </summary>
        public static string GetRelicDescription(CaroRelic relic, bool isTower2)
        {
            if (relic == null) return string.Empty;
            if (!isTower2) return relic.description;

            switch (relic.type)
            {
                case CaroRelicType.BloodPact:
                    return "HIGH-RISK PACT. Both sides unleash Finishers at 4-in-a-row! +0.5x DMG Mult & +100% floor coins, but Boss hits x1.5 harder.";
                case CaroRelicType.WarDrum:
                    return "ATTACK. +2 hands & +0.2x DMG Mult for every Attack relic you own (itself included).";
                case CaroRelicType.EmberBrand:
                    return "ATTACK. Grows per floor cleared (max 8): +1 hand & +15 Base DMG per stack. Resets if defeated.";
                case CaroRelicType.GlassCannon:
                    return "-8 hands, +0.6x DMG Mult on all strikes, and every 12th stone you place grants an extra turn.";
                case CaroRelicType.BulwarkIdol:
                    return "DEFENCE. Bosses play 40 Elo weaker & you start every floor with +20 Shield per Defence relic owned.";
                case CaroRelicType.VampireFang:
                    return "Lifesteal +15 HP on big strikes! Once per match, revives you at 15 HP if a Boss Finisher would KO you.";
                case CaroRelicType.RedTalisman:
                    return "SINGLE USE. Blocks a Boss Finisher completely, erases its line & reflects 100 DMG back to the Boss!";
                case CaroRelicType.CrimsonWard:
                    return "SINGLE USE. If a Boss Finisher would KO you, the ward shatters and saves you at 25 HP!";
                case CaroRelicType.DiagonalPrism:
                    return "Open-ended diagonal 4-in-a-row triggers a Finisher & diagonal Finishers deal +0.4x DMG Mult!";
                case CaroRelicType.KnightStep:
                    return "Each stone placed a knight's move from one of yours earns +10 Coins & adds +25 Base DMG on strikes!";
                case CaroRelicType.OverclockCoil:
                    return "SLOT ORDER. Your Slot #1 Relic triggers TWICE per match, gains +0.35x DMG Mult & extra-turn cap rises by +1!";
                case CaroRelicType.MirrorPrism:
                    return "SLOT ORDER. Copies & amplifies the effect, DMG, Shield or charges of the Relic directly to its right! Drag slots in Shop.";
                case CaroRelicType.TorusRing:
                    return "RULE-BENDER. Your horizontal X lines wrap seamlessly across left and right board edges to unleash Finishers!";
                case CaroRelicType.PhantomBridge:
                    return "RULE-BENDER. Once per match, a 1-gap line (XX_XX or X_XXX) manifests a Phantom X to complete a Finisher!";
                default:
                    return relic.description;
            }
        }

        public static TowerFloorBlind GetFloorBlind(int floorNumber)
            => FloorBlinds[XOMath.Clamp(floorNumber - 1, 0, FloorBlinds.Length - 1)];
    }
}

