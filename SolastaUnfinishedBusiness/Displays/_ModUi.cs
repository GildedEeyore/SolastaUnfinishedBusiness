using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Api.ModKit;
using SolastaUnfinishedBusiness.Models;
using UnityModManagerNet;
using static SolastaUnfinishedBusiness.Displays.BackgroundsAndRacesDisplay;
using static SolastaUnfinishedBusiness.Displays.BlueprintDisplay;
using static SolastaUnfinishedBusiness.Displays.ClassesDisplay;
using static SolastaUnfinishedBusiness.Displays.CreditsDisplay;
using static SolastaUnfinishedBusiness.Displays.DungeonMakerDisplay;
using static SolastaUnfinishedBusiness.Displays.EffectsDisplay;
using static SolastaUnfinishedBusiness.Displays.EncountersDisplay;
using static SolastaUnfinishedBusiness.Displays.GameServicesDisplay;
using static SolastaUnfinishedBusiness.Displays.CampaignsDisplay;
using static SolastaUnfinishedBusiness.Displays.CraftingAndItems;
using static SolastaUnfinishedBusiness.Displays.ProficienciesDisplay;
using static SolastaUnfinishedBusiness.Displays.RulesDisplay;
using static SolastaUnfinishedBusiness.Displays.SpellsDisplay;
using static SolastaUnfinishedBusiness.Displays.SubclassesDisplay;
using static SolastaUnfinishedBusiness.Displays.ToolsDisplay;

namespace SolastaUnfinishedBusiness.Displays;

internal static class ModUi
{
    internal const int DontDisplayDescription = 4;
    internal const float PixelsPerColumn = 220;

    internal static readonly HashSet<string> TabletopDefinitionNames =
    [
        "AbiDalzimHorridWilting",
        "AganazzarScorcher",
        "AlterSelf",
        "AlustrielsMooncloak",
        "AmuletOfRetributiveHealing",
        "AmuletOfTheDevoutPlus1",
        "AmuletOfTheDevoutPlus2",
        "AmuletOfTheDevoutPlus3",
        "AnstruthHarp",
        "AntilifeShell",
        "ArcaneVigor",
        "ArrowCatchingShield",
        "AshardalonStride",
        "AstralFlood",
        "AuraOfEvasion",
        "AuraOfLife",
        "AuraOfPerseverance",
        "AuraOfVitality",
        "Background2024Acolyte",
        "Background2024AgentOfTheNinthQuill",
        "Background2024BejeweledConclaveSpy",
        "Background2024Charlatan",
        "Background2024ChondathanFreebooter",
        "Background2024CosmicDawnExperiment",
        "Background2024Criminal",
        "Background2024DeadMagicDweller",
        "Background2024Farmer",
        "Background2024FlamingFistMercenary",
        "Background2024GenieTouched",
        "Background2024Guard",
        "Background2024Guide",
        "Background2024Hermit",
        "Background2024HorizonWeaverInitiate",
        "Background2024IceFisher",
        "Background2024Merchant",
        "Background2024MoonwellPilgrim",
        "Background2024MulhorandiTombRaider",
        "Background2024Noble",
        "Background2024RashemiWanderer",
        "Background2024Sage",
        "Background2024Sailor",
        "Background2024Scribe",
        "Background2024SeerApprentice",
        "Background2024ShadowmastersExile",
        "Background2024Soldier",
        "Background2024Wayfarer",
        "Backlash",
        "BanishingSmite",
        "BigbysHand",
        "BellowsOfStrangulation",
        "BindingIce",
        "BladeOfDisaster",
        "BladeWard",
        "BleedingDarkness",
        "BlessedWarrior",
        "BlindFighting",
        "BlindingSmite",
        "Blink",
        "BloodAmulet",
        "BoomingBlade",
        "BoomingStep",
        "BootsOfSpeed",
        "BootsOfTheWindingPath",
        "BorrowedKnowledge",
        "BurstOfRadiance",
        "BuzzingBee",
        "CacophonicShield",
        "CanaithMandolin",
        "ChromaticOrb",
        "CircleOfMagicalNegation",
        "CircleOfTheCosmos",
        "CircleOfTheNight",
        "CircleOfTheSea",
        "CircleOfTheWildfire",
        "ChaosBolt",
        "CharmMonster",
        "ChillingFog",
        "CliLyre",
        "CloudOfDaggers",
        "CollegeOfAudacity",
        "CollegeOfDance",
        "CollegeOfGlamour",
        "CollegeOfGuts",
        "CollegeOfSpirits",
        "CollegeOfValiance",
        "CommandSpell",
        "Compulsion",
        "ConjureBarrage",
        "ConjureTools",
        "ConjureWoodlandBeings",
        "CreateBonfire",
        "CrownOfMadness",
        "CrownOfStars",
        "CrusadersMantle",
        "Dawn",
        "DazzlingWeaponBattleaxe",
        "DazzlingWeaponDagger",
        "DazzlingWeaponGreataxe",
        "DazzlingWeaponGreatsword",
        "DazzlingWeaponHalberd",
        "DazzlingWeaponHandXbow",
        "DazzlingWeaponHeavyCrossbow",
        "DazzlingWeaponKatana",
        "DazzlingWeaponLongbow",
        "DazzlingWeaponLongMace",
        "DazzlingWeaponLongsword",
        "DazzlingWeaponMace",
        "DazzlingWeaponMaul",
        "DazzlingWeaponMorningstar",
        "DazzlingWeaponPike",
        "DazzlingWeaponRapier",
        "DazzlingWeaponScimitar",
        "DazzlingWeaponShortsword",
        "DazzlingWeaponWarhammer",
        "DeathArmor",
        "Detonate",
        "DisruptiveTune",
        "DissonantWhispers",
        "Diamond1500GP",
        "Dirge",
        "Dissuader",
        "DivineWrath",
        "DomainArcana",
        "DomainDiscipline",
        "DomainGrave",
        "DomainMischief",
        "DomainNature",
        "DomainOrder",
        "DomainShadow",
        "DomainSun",
        "DomainTempest",
        "DomainSmith",
        "DomainWar",
        "Doomtide",
        "DossLute",
        "DraconicTransformation",
        "DragonsWrathWeaponAscendantAcid",
        "DragonsWrathWeaponAscendantCold",
        "DragonsWrathWeaponAscendantFire",
        "DragonsWrathWeaponAscendantLightning",
        "DragonsWrathWeaponAscendantPoison",
        "DragonsWrathWeaponSlumberingAcid",
        "DragonsWrathWeaponSlumberingCold",
        "DragonsWrathWeaponSlumberingFire",
        "DragonsWrathWeaponSlumberingLightning",
        "DragonsWrathWeaponSlumberingPoison",
        "DragonsWrathWeaponStirringAcid",
        "DragonsWrathWeaponStirringCold",
        "DragonsWrathWeaponStirringFire",
        "DragonsWrathWeaponStirringLightning",
        "DragonsWrathWeaponStirringPoison",
        "DragonsWrathWeaponWakenedAcid",
        "DragonsWrathWeaponWakenedCold",
        "DragonsWrathWeaponWakenedFire",
        "DragonsWrathWeaponWakenedLightning",
        "DragonsWrathWeaponWakenedPoison",
        "DruidicWarrior",
        "DragonsBreathSpell",
        "DragonSlayerBattleaxe",
        "DragonSlayerDagger",
        "DragonSlayerGreataxe",
        "DragonSlayerGreatsword",
        "DragonSlayerHalberd",
        "DragonSlayerHandXbow",
        "DragonSlayerHeavyCrossbow",
        "DragonSlayerKatana",
        "DragonSlayerLongbow",
        "DragonSlayerLongMace",
        "DragonSlayerLongsword",
        "DragonSlayerMace",
        "DragonSlayerMaul",
        "DragonSlayerMorningstar",
        "DragonSlayerPike",
        "DragonSlayerRapier",
        "DragonSlayerScimitar",
        "DragonSlayerShortsword",
        "DragonSlayerWarhammer",
        "EarthTremor",
        "EctoplasmicTrail",
        "EgoWhip",
        "ElementalBane",
        "ElementalInfusion",
        "ElementalWeapon",
        "ElminstersEffulgentSpheres",
        "ElminstersElusion",
        "EnemiesAbound",
        "EmpoweredKnowledge",
        "EnduringSting",
        "Enervation",
        "EnlargeReduce",
        "EnsnaringStrike",
        "EntrancingMirrors",
        "FaithfulHound",
        "FarRealmShard",
        "FarStep",
        "FeatAcrobat",
        "FeatAlert",
        "FeatAlert2024",
        "FeatArcaneInfiltrator",
        "FeatArcanist",
        "FeatBladeMastery",
        "FeatBlindFighting",
        "FeatBountifulLuck",
        "FeatCharger",
        "FeatCleavingAttack",
        "FeatClearcasting",
        "FeatDarkElfMagic",
        "FeatDeadeye",
        "FeatDefensiveDuelist",
        "FeatDefensiveDuelist2024",
        "FeatCrossbowExpert2024",
        "FeatDurable",
        "FeatGroupAthlete2024",
        "FeatGroupBoonOfCombatProwess",
        "FeatGroupBoonOfDimensionalTravel",
        "FeatGroupBoonOfEnergyResistance",
        "FeatGroupBoonOfFate",
        "FeatGroupBoonOfFortitude",
        "FeatGroupBoonOfIrresistibleOffense",
        "FeatGroupBoonOfRecovery",
        "FeatGroupBoonOfSkill",
        "FeatGroupBoonOfSpeed",
        "FeatGroupBoonOfSpellRecall",
        "FeatGroupBoonOfTheNightSpirit",
        "FeatGroupBoonOfTruesight",
        "FeatGroupCharger2024",
        "FeatGroupDualWielder2024",
        "FeatGroupEpicBoon",
        "FeatGroupGenieMagic",
        "FeatGroupHeavilyArmored",
        "FeatGroupHeavyArmorMaster2024",
        "FeatGroupInspiringLeader2024",
        "FeatGroupLightlyArmored",
        "FeatGroupMartialWeaponTraining",
        "FeatGroupMediumArmorMaster2024",
        "FeatGroupPoisoner2024",
        "FeatGroupResilient",
        "FeatGroupShadowTouched2024",
        "FeatGroupSpeedy",
        "FeatGroupSpellfireAdept",
        "FeatGroupSpellfireSpark",
        "FeatHealer2024",
        "FeatLucky2024",
        "FeatShieldMaster2024",
        "FeatGreatWeaponMaster2024",
        "FeatGroupCrusher2024",
        "FeatGroupDualWielder2024",
        "FeatGroupGrappler2024",
        "FeatGroupMediumArmorMaster2024",
        "FeatSharpshooter2024",
        "FeatSkulker",
        "FeatGroupSentinel2024",
        "FeatGroupPolearmMaster2024",
        "FeatGroupSpellSubterfuge",
        "FeatDragonWings",
        "FeatDualWeaponDefense",
        "FeatDungeonDelver",
        "FeatDwarvenFortitude",
        "FeatEldritchAdept",
        "FeatFellHanded",
        "FeatFingersOfFrost",
        "FeatGiftOfTheChromaticDragon",
        "FeatGroupAbjurationAdept",
        "FeatGroupArcaneEloquence",
        "FeatGroupArcaneOmens",
        "FeatGroupConjurationAdept",
        "FeatGroupEvocationAdept",
        "FeatGroupFairyTrickster",
        "FeatGroupGiftOfTheGemDragon",
        "FeatGroupMageSlayer2024",
        "FeatGroupAthlete",
        "FeatGroupBalefulScion",
        "FeatGroupChef",
        "FeatGroupColdCaster",
        "FeatGroupCrusher",
        "FeatGroupDragonFear",
        "FeatGroupDragonHide",
        "FeatGroupElementalAdept",
        "FeatGroupElvenAccuracy",
        "FeatGroupFadeAway",
        "FeatGroupFightingStyle",
        "FeatGroupFlamesOfPhlegethos",
        "FeatGroupGrudgeBearer",
        "FeatGroupInfernalBulwark",
        "FeatGroupInfernalPact",
        "FeatGroupMagicConnoisseur",
        "FeatGroupMagicInitiate",
        "FeatGroupMediumArmor",
        "FeatGroupNecromancyAdept",
        "FeatGroupOrcishAggression",
        "FeatGroupOrcishFury",
        "FeatGroupPiercer",
        "FeatGroupPortalJumper",
        "FeatGroupRevenantGreatSword",
        "FeatGroupRuneShaper",
        "FeatGroupSecondChance",
        "FeatGroupSkillExpert",
        "FeatGroupSlasher",
        "FeatGroupSpellResistant",
        "FeatGroupSpellSniper",
        "FeatGroupSquatNimbleness",
        "FeatGroupTacticalCombatant",
        "FeatGroupTelekinetic",
        "FeatGroupFeyTouched",
        "FeatGroupWarCaster",
        "FeatGroupWeaponMaster",
        "FeatGroupWeaponMastery",
        "FeatHealer",
        "FeatHeavyArmorMaster",
        "FeatInfernalConstitution",
        "FeatInspiringLeader",
        "FeatLucky",
        "FeatMageSlayer",
        "FeatMediumArmorMaster",
        "FeatMenacing",
        "FeatMetamagicAdept",
        "FeatMobile",
        "FeatPoisoner",
        "FeatPolearmExpert",
        "FeatRangedExpert",
        "FeatRemarkableTechnique",
        "FeatSavageAttack",
        "FeatSentinel",
        "FeatShieldTechniques",
        "FeatSkilled",
        "FeatSpearMastery",
        "FeatStealthy",
        "FeatSurvivor",
        "FeatTacticianAdept",
        "FeatTavernBrawler",
        "FeatThrownWeaponFighting",
        "FeatTough",
        "FeatTheologian",
        "FeatTransmutedAnatomy",
        "FeatUnarmedFighting",
        "FeatWoodElfMagic",
        "FesteringBlast",
        "FindFamiliar",
        "FizbanPlatinumShield",
        "FlameArrows",
        "FlameTongueBattleaxe",
        "FlameTongueDagger",
        "FlameTongueGreataxe",
        "FlameTongueGreatsword",
        "FlameTongueHandaxe",
        "FlameTongueLongsword",
        "FlameTongueMace",
        "FlameTongueMaul",
        "FlameTongueMorningstar",
        "FlameTongueRapier",
        "FlameTongueScimitar",
        "FlameTongueShortsword",
        "FlameTongueSpear",
        "FlameTongueWarhammer",
        "FleshToStone",
        "FochlucanBandore",
        "Forcecage",
        "Foresight",
        "ForestGuardian",
        "FountOfMoonlight",
        "FracturedAwareness",
        "GiantSlayerBattleaxe",
        "GiantSlayerDagger",
        "GiantSlayerGreataxe",
        "GiantSlayerGreatsword",
        "GiantSlayerHalberd",
        "GiantSlayerHandXbow",
        "GiantSlayerHeavyCrossbow",
        "GiantSlayerKatana",
        "GiantSlayerLongbow",
        "GiantSlayerLongMace",
        "GiantSlayerLongsword",
        "GiantSlayerMace",
        "GiantSlayerMaul",
        "GiantSlayerMorningstar",
        "GiantSlayerPike",
        "GiantSlayerRapier",
        "GiantSlayerScimitar",
        "GiantSlayerShortsword",
        "GiantSlayerWarhammer",
        "Glibness",
        "GogglesOfNight",
        "GiftOfAlacrity",
        "GogglesOfFoeFinding",
        "GraspingVine",
        "GraveGround",
        "GravityFissure",
        "GravitySinkhole",
        "GreaterPsionicBlast",
        "HeroicInfusion",
        "Hex",
        "HolyAvengerBattleaxe",
        "HolyAvengerGreatsword",
        "HolyAvengerLongsword",
        "HolyAvengerMace",
        "HolyAvengerWarhammer",
        "HolyStarOfMystra",
        "HolyWeapon",
        "HomunculusServant",
        "HungerOfTheVoid",
        "IceBlade",
        "Imprisonment",
        "Incineration",
        "Infestation",
        "InnovationAlchemist",
        "InnovationArmor",
        "InnovationArtillerist",
        "InnovationCartographer",
        "InnovationWeapon",
        "InsidiousRhythm",
        "IntellectFortress",
        "Interception",
        "InvocationAbilitiesOfTheChainMaster",
        "InvocationAspectOfTheMoon",
        "InvocationBondOfTheTalisman",
        "InvocationBurningHex",
        "InvocationChillingHex",
        "InvocationDevouringBlade",
        "InvocationEldritchMind",
        "InvocationEldritchSmite",
        "InvocationGiftOfTheEverLivingOnes",
        "InvocationGiftOfTheProtectors",
        "InvocationGraspingBlast",
        "InvocationHinderingBlast",
        "InvocationImprovedPactWeapon",
        "InvocationInexorableHex",
        "InvocationLessonsOfTheFirstOnes",
        "InvocationPerniciousCloak",
        "InvocationShroudOfShadow",
        "InvocationSuperiorPactWeapon",
        "InvocationTombOfFrost",
        "InvocationTrickstersEscape",
        "InvocationUltimatePactWeapon",
        "InvocationUndyingServitude",
        "InvocationVexingHex",
        "Invulnerability",
        "IronBody",
        "JavelinOfLightning",
        "KineticJaunt",
        "LaeralsSilverLance",
        "LifeInversionField",
        "LifeSappingBladeDagger",
        "LifeSappingBladeRapier",
        "LifeSappingBladeScimitar",
        "LifeSappingBladeShortsword",
        "LifeSiphon",
        "LightningArrow",
        "LightningLure",
        "LightningRing",
        "MaceOfDisruption",
        "MacFuirmidhCittern",
        "MaddeningDarkness",
        "MageBreaker",
        "MageHand",
        "MagicStone",
        "MagnifyGravity",
        "ManifoldTool",
        "MartialArcaneArcher",
        "MartialForceKnight",
        "MartialistsQuarterstaff",
        "MartialRoyalKnight",
        "MartialSorrowKnight",
        "MartialSpellShield",
        "MartialTactician",
        "MassHeal",
        "MentalPrison",
        "MetamagicSeekingSpell",
        "MetamagicTransmutedSpell",
        "MeteorSwarmSingleTarget",
        "MindBlank",
        "MindSpikeSpell",
        "MindSpike",
        "MirrorImage",
        "MomentOfPrescience",
        "MordenkainensLucubration",
        "MysticalCloak",
        "NegativeEnergyFlood",
        "OathOfAncients",
        "OathOfGlory",
        "OathOfTheHoly",
        "OathOfTheNobleGenies",
        "OathOfVengeance",
        "OllamhHarp",
        "OrbOfSorcery",
        "OtilukesResilientSphere",
        "PathOfTheBattlerager",
        "PathOfTheBeast",
        "PathOfTheRagingElements",
        "PathOfTheRavager",
        "PathOfTheSpirits",
        "PathOfTheSpiritualGuardian",
        "PathOfTheWildMagic",
        "PathOfTheWorldTree",
        "PathOfTheZealot",
        "PatronArchfey",
        "PatronCelestial",
        "PatronGreatOldOne",
        "PatronSoulBlade",
        "PatronUndead",
        "PlantGrowth",
        "Polymorph",
        "PotionOfDragonsBreathBlack",
        "PotionOfDragonsBreathBlue",
        "PotionOfDragonsBreathGreen",
        "PotionOfDragonsBreathRed",
        "PotionOfDragonsBreathWhite",
        "PowerWordFortify",
        "PowerWordHeal",
        "PowerWordKill",
        "PowerWordPain",
        "PrimalSavagery",
        "PrismaticRune",
        "PrismaticWall",
        "PsionMetamorph",
        "PsionPsykinetic",
        "PsionTelepath",
        "PsychicLance",
        "PsychicScream",
        "PsychicWhip",
        "PulseWave",
        "RaceAasimar2024",
        "RaceBattleborn",
        "RaceBolgrif",
        "RaceDhampir2024",
        "RaceDragonbornBlack2024",
        "RaceDragonbornBlue2024",
        "RaceDragonbornBrass2024",
        "RaceDragonbornBronze2024",
        "RaceDragonbornCopper2024",
        "RaceDragonbornGold2024",
        "RaceDragonbornGreen2024",
        "RaceDragonbornRed2024",
        "RaceDragonbornSilver2024",
        "RaceDragonbornWhite2024",
        "RaceDwarf2024",
        "RaceElfDrow2024",
        "RaceElfHigh2024",
        "RaceElfLorwyn2024",
        "RaceElfWood2024",
        "RaceFairy",
        "RaceGnomeForest2024",
        "RaceGnomeRock2024",
        "RaceGoliathCloud2024",
        "RaceGoliathFire2024",
        "RaceGoliathFrost2024",
        "RaceGoliathHill2024",
        "RaceGoliathStone2024",
        "RaceGoliathStorm2024",
        "RaceHalfling2024",
        "RaceHuman2024",
        "RaceKobold",
        "RaceMalakh",
        "RaceOligath",
        "RaceDarkelf",
        "RaceHalfElfVariant",
        "RaceHalfElfDark",
        "RaceHalfElfHigh",
        "RaceHalfElfSylvan",
        "RaceOrc2024",
        "RaceReborn2024",
        "RaceTiefling",
        "RaceLizardfolk",
        "RaceShadarKai",
        "RaceTieflingAbyssal2024",
        "RaceTieflingChthonic2024",
        "RaceTieflingDevilTongue",
        "RaceTieflingFeral",
        "RaceTieflingInfernal2024",
        "RaceTieflingLevistus",
        "RaceTieflingMephistopheles",
        "RaceTieflingZariel",
        "RaceWarforged2024",
        "RangerBeastMaster",
        "RangerFeyWanderer",
        "RangerGloomStalker",
        "RangerHollowWarden",
        "RangerWildMaster",
        "RangerWinterWalker",
        "RayOfSickness",
        "RemarkableTechnique",
        "RepulsionShield",
        "ResonatingStrike",
        "ReweaveFate",
        "ReverseGravity",
        "RingOfDedicatedFocus",
        "RingOfFreeAction",
        "RingOfTheRam",
        "RingOfWarmth",
        "RobeOfTheArchmagi",
        "RoguishArcaneScoundrel",
        "RoguishAssassin",
        "RoguishPhantom",
        "RoguishScionOfTheThree",
        "RoguishSlayer",
        "RoguishSoulknife",
        "RoguishSwashbuckler",
        "RopeOfEntanglement",
        "Sanctuary",
        "Scatter",
        "ScimitarOfSpeed",
        "SearingOrb",
        "SearingSmite",
        "SentinelShield",
        "ShadowBlade",
        "ShadowOfMoil",
        "Shapechange",
        "SickeningRadiance",
        "SilencingSatchel",
        "SimbulsSynostodweomer",
        "SkinOfRetribution",
        "SongalsElementalSuffusion",
        "SorcerousBurst",
        "SorcerousAberrantSorcery",
        "SorcerousClockworkSorcery",
        "SorcerousDivineHeart",
        "SorcerousShadowSorcery",
        "SorcerousSpellfire",
        "SorcerousWildMagic",
        "SnillocSnowballStorm",
        "SpellDuelistsTrophy",
        "SpellfireFlare",
        "SpellfireStorm",
        "SpellWeb",
        "SpellguardShield",
        "SpellRefuelingRing",
        "SpikeBarrage",
        "SpiritLantern",
        "SpiritShroud",
        "StaffOfCharming",
        "StaffOfFrost",
        "StaffOfPower",
        "StaffOfSkullsChattering",
        "StaffOfSkullsOminous",
        "StaffOfSkullsPulverizing",
        "StaffOfStriking",
        "StaffOfTheMagi",
        "StaffOfThunderAndLightning",
        "StaffOfWithering",
        "StaggeringSmite",
        "StarryWisp",
        "SteelWhirlwind",
        "StormOfVengeance",
        "StormwalkersCloak",
        "StrikeWithTheWind",
        "SummonAstralEntity",
        "SummonAberration",
        "SummonBeast",
        "SummonCelestial",
        "SummonConstruct",
        "SummonDragon",
        "SummonElemental",
        "SummonFiend",
        "SummonUndead",
        "SunBlade",
        "SwiftQuiver",
        "SwordOfLifeStealingGreatsword",
        "SwordOfLifeStealingLongsword",
        "SwordOfLifeStealingRapier",
        "SwordOfLifeStealingScimitar",
        "SwordOfLifeStealingShortsword",
        "SwordOfWoundingGreatsword",
        "SwordOfWoundingLongsword",
        "SwordOfWoundingRapier",
        "SwordOfWoundingScimitar",
        "SwordOfWoundingShortsword",
        "SwordStorm",
        "SylunesViper",
        "SynapticStatic",
        "TashasBubblingCauldron",
        "Telekinesis",
        "TelekineticCrush",
        "TelekineticFling",
        "ThornyVines",
        "ThoughtForm",
        "ThunderousGreatclub",
        "ThunderousSmite",
        "ThunderStrike",
        "TimeStop",
        "TollTheDead",
        "Transfix",
        "TramontaneArmorBreastplate",
        "TramontaneArmorChainShirt",
        "TramontaneArmorHalfPlate",
        "TramontaneArmorHideArmor",
        "TramontaneArmorLeather",
        "TramontaneArmorScaleMail",
        "TramontaneArmorStuddedLeather",
        "TrollsBloodElixir",
        "TrollsBloodElixirGreater",
        "TrollsBloodElixirSuperior",
        "TrollsBloodElixirSupreme",
        "ViciousWeaponBattleaxe",
        "ViciousWeaponDagger",
        "ViciousWeaponGreataxe",
        "ViciousWeaponGreatsword",
        "ViciousWeaponHalberd",
        "ViciousWeaponHandXbow",
        "ViciousWeaponHeavyCrossbow",
        "ViciousWeaponKatana",
        "ViciousWeaponLongbow",
        "ViciousWeaponLongMace",
        "ViciousWeaponLongsword",
        "ViciousWeaponMaul",
        "ViciousWeaponMorningstar",
        "ViciousWeaponPike",
        "ViciousWeaponRapier",
        "ViciousWeaponScimitar",
        "ViciousWeaponShortsword",
        "ViciousWeaponWarhammer",
        "VileBrew",
        "VisionOfElapsingEons",
        "VitalityTransfer",
        "VitriolicSphere",
        "VoidStar",
        "VortexWarp",
        "VoidGrasp",
        "VoyagerStaff",
        "WailOfTheBanshee",
        "WallOfForce",
        "WallOfIce",
        "WallopingAmmunitionArrow",
        "WallopingAmmunitionBolt",
        "WandOfBinding",
        "WandOfParalysis",
        "WandOfTeeth",
        "Wardaway",
        "WardingBond",
        "WavesOfExhaustion",
        "WayOfMercy",
        "WayOfTheElements",
        "WayOfTheMysticArts",
        "WayOfTheShadow",
        "WeaponOfWarningBattleaxe",
        "WeaponOfWarningDagger",
        "WeaponOfWarningGreataxe",
        "WeaponOfWarningGreatsword",
        "WeaponOfWarningHalberd",
        "WeaponOfWarningHandXbow",
        "WeaponOfWarningHeavyCrossbow",
        "WeaponOfWarningKatana",
        "WeaponOfWarningLongbow",
        "WeaponOfWarningLongMace",
        "WeaponOfWarningLongsword",
        "WeaponOfWarningMaul",
        "WeaponOfWarningMorningstar",
        "WeaponOfWarningPike",
        "WeaponOfWarningRapier",
        "WeaponOfWarningScimitar",
        "WeaponOfWarningShortsword",
        "WeaponOfWarningWarhammer",
        "Weird",
        "Wendigo",
        "Wildling",
        "Wish",
        "WingsOfFlying",
        "WitchBolt",
        "WitherAndBloom",
        "WizardAbjuration",
        "WizardBladeDancer",
        "WizardConjurer",
        "WizardDiviner",
        "WizardEvocation",
        "WizardGraviturgist",
        "WizardTheurgy",
        "WizardTransmuter",
        "WizardWarMagic",
        "WrapsOfUnarmedPowerPlus1",
        "WrapsOfUnarmedPowerPlus2",
        "WrapsOfUnarmedPowerPlus3",
        "WrathfulSmite",
        "YolandesRegalPresence"
    ];

    internal static readonly HashSet<BaseDefinition> TabletopDefinitions = [];

    internal static void LoadTabletopDefinitions()
    {
        var raceDb = DatabaseRepository.GetDatabase<CharacterRaceDefinition>();
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();
        var featDb = DatabaseRepository.GetDatabase<FeatDefinition>();
        var fightingStyleDb = DatabaseRepository.GetDatabase<FightingStyleDefinition>();
        var invocationDb = DatabaseRepository.GetDatabase<InvocationDefinition>();
        var metamagicOptionDb = DatabaseRepository.GetDatabase<MetamagicOptionDefinition>();
        var spellDb = DatabaseRepository.GetDatabase<SpellDefinition>();
        var backgroundDb = DatabaseRepository.GetDatabase<CharacterBackgroundDefinition>();

        foreach (var definitionName in TabletopDefinitionNames)
        {
            if (raceDb.TryGetElement(definitionName, out var race))
            {
                TabletopDefinitions.Add(race);
            }
            else if (subclassDb.TryGetElement(definitionName, out var subclass))
            {
                TabletopDefinitions.Add(subclass);
            }
            else if (featDb.TryGetElement(definitionName, out var feat))
            {
                TabletopDefinitions.Add(feat);
            }
            else if (fightingStyleDb.TryGetElement(definitionName, out var fightingStyle))
            {
                TabletopDefinitions.Add(fightingStyle);
            }
            else if (invocationDb.TryGetElement(definitionName, out var invocation))
            {
                TabletopDefinitions.Add(invocation);
            }
            else if (metamagicOptionDb.TryGetElement(definitionName, out var metamagicOption))
            {
                TabletopDefinitions.Add(metamagicOption);
            }
            else if (spellDb.TryGetElement(definitionName, out var spell))
            {
                TabletopDefinitions.Add(spell);
            }
            else if (backgroundDb.TryGetElement(definitionName, out var background))
            {
                TabletopDefinitions.Add(background);
            }
        }
    }

    internal static void DisplaySubMenu(ref int selectedPane, string title = null, params NamedAction[] actions)
    {
        if (!Main.Enabled)
        {
            return;
        }

        if (title != null)
        {
            UI.Div();
            UI.Label(title);
            UI.Space(7f);
        }

        UI.SubMenu(ref selectedPane, title != null, null, actions);
    }

    internal static bool DisplayDefinitions<T>(
        string label,
        Action<T, bool> switchAction,
        [NotNull] HashSet<T> registeredDefinitions,
        [NotNull] List<string> selectedDefinitions,
        ref bool displayToggle,
        ref int sliderPosition,
        bool useAlternateDescription = false,
        [CanBeNull] Action headerRendering = null,
        [CanBeNull] Action additionalRendering = null,
        bool displaySelectTabletop = true) where T : BaseDefinition
    {
        if (registeredDefinitions.Count == 0)
        {
            return false;
        }

        var selectAll = selectedDefinitions.Count == registeredDefinitions.Count;
        var selectTabletop =
            selectedDefinitions.Count == TabletopDefinitions.Intersect(registeredDefinitions).Count() &&
            selectedDefinitions.All(TabletopDefinitionNames.Contains);

        UI.Label();

        var toggle = displayToggle;

        if (UI.DisclosureToggle($"{label}:", ref toggle, 200))
        {
            displayToggle = toggle;
        }

        if (!displayToggle)
        {
            return selectTabletop;
        }

        UI.Label();

        headerRendering?.Invoke();

        using (UI.HorizontalScope())
        {
            toggle = sliderPosition == 1;

            if (UI.Toggle(Gui.Localize("ModUi/&ShowDescriptions"), ref toggle, UI.Width(PixelsPerColumn)))
            {
                sliderPosition = toggle ? 1 : 4;
            }

            if (additionalRendering != null)
            {
                additionalRendering.Invoke();
            }
            else
            {
                if (UI.Toggle(Gui.Localize("ModUi/&SelectAll"), ref selectAll, UI.Width(PixelsPerColumn)))
                {
                    foreach (var registeredDefinition in registeredDefinitions)
                    {
                        switchAction.Invoke(registeredDefinition, selectAll);
                    }
                }

                if (displaySelectTabletop)
                {
                    if (UI.Toggle(Gui.Localize("ModUi/&SelectTabletop"), ref selectTabletop,
                            UI.Width(PixelsPerColumn)))
                    {
                        foreach (var registeredDefinition in registeredDefinitions)
                        {
                            switchAction.Invoke(
                                registeredDefinition,
                                selectTabletop && TabletopDefinitions.Contains(registeredDefinition));
                        }
                    }
                }
            }
        }

        // UI.Slider("slide left for description / right to collapse".white().bold().italic(), ref sliderPosition, 1, maxColumns, 1, "");

        UI.Label();

        var flip = false;
        var current = 0;
        var count = registeredDefinitions.Count;

        using (UI.VerticalScope())
        {
            while (current < count)
            {
                var columns = sliderPosition;

                using (UI.HorizontalScope())
                {
                    while (current < count && columns-- > 0)
                    {
                        var definition = registeredDefinitions.ElementAt(current);
                        var title = definition.FormatTitle();
                        var isTabletop = TabletopDefinitions.Contains(definition);
                        var isVanilla = definition.ContentPack != CeContentPackContext.CeContentPack;

                        if (flip)
                        {
                            title = title.Khaki();
                        }
                        else if (sliderPosition == 1)
                        {
                            title = title.White();
                        }
                        else if (isTabletop)
                        {
                            title = title.Color("#D89555").Bold() + " \u00a9".Grey(); // copyright symbol
                        }
                        else if (isVanilla)
                        {
                            title = title.Orange() + " \u263c".Grey(); // sun symbol
                        }

                        toggle = selectedDefinitions.Contains(definition.Name);

                        if (UI.Toggle(title, ref toggle, UI.Width(PixelsPerColumn)))
                        {
                            switchAction.Invoke(definition, toggle);
                        }

                        if (sliderPosition == 1)
                        {
                            var description = useAlternateDescription
                                ? Gui.Localize($"ModUi/&{definition.Name}Description")
                                : definition.FormatDescription();

                            description = flip ? description.Khaki() : description.White();

                            UI.Label(description, UI.Width(PixelsPerColumn * 3));

                            flip = !flip;
                        }

                        current++;
                    }
                }
            }
        }

        return selectTabletop;
    }
}

[UsedImplicitly]
internal sealed class GameplayViewer : IMenuSelectablePage
{
    private int _gamePlaySelectedPane;
    public string Name => Gui.Localize("ModUi/&Gameplay");

    public int Priority => 100;

    public void OnGUI(UnityModManager.ModEntry modEntry)
    {
        ModUi.DisplaySubMenu(ref _gamePlaySelectedPane, Name,
            new NamedAction(Gui.Localize("ModUi/&GeneralMenu"), DisplayGameplay),
            new NamedAction(Gui.Localize("ModUi/&Rules"), DisplayRules),
            new NamedAction(Gui.Localize("ModUi/&Campaigns"), DisplayGameUi),
            new NamedAction(Gui.Localize("ModUi/&CraftingItems"), DisplayCraftingAndItems),
            new NamedAction(Gui.Localize("ModUi/&DungeonMaker"), DisplayDungeonMaker),
            new NamedAction(Gui.Localize("ModUI/&RoleplaySettings"), RoleplayDisplay.DisplayRoleplaySettings));
    }
}

[UsedImplicitly]
internal sealed class CharacterViewer : IMenuSelectablePage
{
    private int _characterSelectedPane;
    public string Name => Gui.Localize("ModUi/&Character");

    public int Priority => 200;

    public void OnGUI(UnityModManager.ModEntry modEntry)
    {
        ModUi.DisplaySubMenu(ref _characterSelectedPane, Name,
            new NamedAction(Gui.Localize("ModUi/&BackgroundsAndRaces"),
                DisplayBackgroundsAndRaces),
            new NamedAction(Gui.Localize("ModUi/&Classes"),
                DisplayClasses),
            new NamedAction(Gui.Localize("Screen/&FeatureListingProficienciesTitle"),
                DisplayProficiencies),
            new NamedAction(Gui.Localize("ModUi/&SpellsMenu"),
                DisplaySpells),
            new NamedAction(Gui.Localize("ModUi/&Subclasses"),
                DisplaySubclasses));
    }
}

[UsedImplicitly]
internal sealed class EncountersViewer : IMenuSelectablePage
{
    private int _encountersSelectedPane;
    public string Name => Gui.Localize("ModUi/&Encounters");

    public int Priority => 300;

    public void OnGUI(UnityModManager.ModEntry modEntry)
    {
        ModUi.DisplaySubMenu(ref _encountersSelectedPane, Name,
            new NamedAction(Gui.Localize("ModUi/&GeneralMenu"), DisplayEncountersGeneral),
            new NamedAction(Gui.Localize("ModUi/&Bestiary"), DisplayBestiary),
            new NamedAction(Gui.Localize("ModUi/&CharactersPool"), DisplayNpcs));
    }
}

[UsedImplicitly]
internal sealed class CreditsAndDiagnosticsViewer : IMenuSelectablePage
{
    private int _creditsSelectedPane;
    public string Name => Gui.Localize("ModUi/&CreditsAndDiagnostics");

    public int Priority => 999;

    public void OnGUI(UnityModManager.ModEntry modEntry)
    {
        ModUi.DisplaySubMenu(ref _creditsSelectedPane, null,
            new NamedAction(Gui.Localize("ModUi/&Credits"), DisplayCredits),
            new NamedAction(Gui.Localize("ModUi/&Blueprints"), DisplayBlueprints),
            new NamedAction(Gui.Localize("ModUi/&Effects"), DisplayEffects),
            new NamedAction(Gui.Localize("PartyEditor".Localized()), PartyEditor.OnGUI),
            new NamedAction(Gui.Localize("ModUi/&Services"), DisplayGameServices));
    }
}
