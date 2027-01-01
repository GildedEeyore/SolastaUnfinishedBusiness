using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Displays;
using SolastaUnfinishedBusiness.Interfaces;
using TA.AI;
using static SolastaUnfinishedBusiness.Spells.SpellBuilders;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellListDefinitions;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.MonsterDefinitions;

namespace SolastaUnfinishedBusiness.Models;

internal static class SpellsContext
{
    private const string InvisibleStalkerSubspellName = "ConjureElementalInvisibleStalker";

    internal static readonly Dictionary<SpellDefinition, SpellDefinition> SpellsChildMaster = [];
    internal static readonly Dictionary<SpellListDefinition, SpellListContext> SpellListContextTab = [];

    internal static readonly SpellListDefinition EmptySpellList = SpellListDefinitionBuilder
        .Create("SpellListEmpty")
        .SetGuiPresentationNoContent(true)
        .ClearSpells()
        .FinalizeSpells(false)
        .AddToDB();

    private static readonly DecisionPackageDefinition DecisionPackageRestrained =
        AiHelpers.BuildDecisionPackageBreakFree(ConditionRestrainedByEntangle.Name);

    // ReSharper disable once InconsistentNaming
    private static readonly SortedList<string, SpellListDefinition> spellLists = [];
    private static readonly Dictionary<SpellDefinition, List<SpellListDefinition>> SpellSpellListMap = [];

    internal static readonly SpellDefinition AirBlast = BuildAirBlast();
    internal static readonly SpellDefinition ArcaneVigor = BuildArcaneVigor();
    internal static readonly SpellDefinition AshardalonStride = BuildAshardalonStride();
    internal static readonly SpellDefinition AuraOfLife = BuildAuraOfLife();
    internal static readonly SpellDefinition AuraOfVitality = BuildAuraOfVitality();
    internal static readonly SpellDefinition BanishingSmite = BuildBanishingSmite();
    internal static readonly SpellDefinition BindingIce = BuildBindingIce();
    internal static readonly SpellDefinition BladeWard = BuildBladeWard();
    internal static readonly SpellDefinition BlessingOfRime = BuildBlessingOfRime();
    internal static readonly SpellDefinition BlindingSmite = BuildBlindingSmite();
    internal static readonly SpellDefinition BurstOfRadiance = BuildBurstOfRadiance();
    internal static readonly SpellDefinition CircleOfMagicalNegation = BuildCircleOfMagicalNegation();
    internal static readonly SpellDefinition ChromaticOrb = BuildChromaticOrb();
    internal static readonly SpellDefinition Command = BuildCommand();
    internal static readonly SpellDefinition CorruptingBolt = BuildCorruptingBolt();
    internal static readonly SpellDefinition CausticZap = BuildCausticZap();
    internal static readonly SpellDefinition SorcerousBurst = BuildSorcerousBurst();
    internal static readonly SpellDefinition ColorBurst = BuildColorBurst();
    internal static readonly SpellDefinition DivineWrath = BuildDivineWrath();
    internal static readonly SpellDefinition ElementalInfusion = BuildElementalInfusion();
    internal static readonly SpellDefinition IceBlade = BuildIceBlade();
    internal static readonly SpellDefinition SummonElemental = BuildSummonElemental();
    internal static readonly SpellDefinition ElementalWeapon = BuildElementalWeapon();
    internal static readonly SpellDefinition EarthTremor = BuildEarthTremor();
    internal static readonly SpellDefinition EnduringSting = BuildEnduringSting();
    internal static readonly SpellDefinition EnsnaringStrike = BuildEnsnaringStrike();
    internal static readonly SpellDefinition FarStep = BuildFarStep();
    // removed from play, but still built so saves that hold it load; see BuildGentleRepose
    internal static readonly SpellDefinition GentleRepose = BuildGentleRepose();
    internal static readonly SpellDefinition MaddeningDarkness = BuildMaddeningDarkness();
    internal static readonly SpellDefinition MantleOfThorns = BuildMantleOfThorns();
    internal static readonly SpellDefinition MirrorImage = BuildMirrorImage();
    internal static readonly SpellDefinition PetalStorm = BuildPetalStorm();
    internal static readonly SpellDefinition PowerWordHeal = BuildPowerWordHeal();
    internal static readonly SpellDefinition PowerWordKill = BuildPowerWordKill();
    internal static readonly SpellDefinition PsychicLance = BuildPsychicLance();
    internal static readonly SpellDefinition MindSpike = BuildMindSpike();
    internal static readonly SpellDefinition DissonantWhispers = BuildDissonantWhispers();
    internal static readonly SpellDefinition SummonUndead = BuildSummonUndead();
    internal static readonly SpellDefinition PsychicWhip = BuildPsychicWhip();
    internal static readonly SpellDefinition PulseWave = BuildPulseWave();
    internal static readonly SpellDefinition RayOfSickness = BuildRayOfSickness();
    internal static readonly SpellDefinition CrusadersMantle = BuildCrusadersMantle();
    internal static readonly SpellDefinition Sanctuary = BuildSanctuary();
    internal static readonly SpellDefinition SearingSmite = BuildSearingSmite();
    internal static readonly SpellDefinition SkinOfRetribution = BuildSkinOfRetribution();
    internal static readonly SpellDefinition SonicBoom = BuildSonicBoom();
    internal static readonly SpellDefinition SpiritShroud = BuildSpiritShroud();
    internal static readonly SpellDefinition StaggeringSmite = BuildStaggeringSmite();
    internal static readonly SpellDefinition SteelWhirlwind = BuildSteelWhirlwind();
    internal static readonly SpellDefinition SunlightBlade = BuildSunlightBlade();
    internal static readonly SpellDefinition Telekinesis = BuildTelekinesis();
    internal static readonly SpellDefinition ThornyVines = BuildThornyVines();
    internal static readonly SpellDefinition ThunderousSmite = BuildThunderousSmite();
    internal static readonly SpellDefinition VitriolicSphere = BuildVitriolicSphere();

    internal static readonly SpellDefinition TashasBubblingCauldron = BuildTashasBubblingCauldron();
    internal static readonly SpellDefinition WallOfIce = BuildWallOfIce();
    internal static readonly SpellDefinition Web = BuildWeb();
    internal static readonly SpellDefinition Wrack = BuildWrack();
    internal static readonly SpellDefinition WrathfulSmite = BuildWrathfulSmite();

    private static SpellDefinition ConjureElementalInvisibleStalker { get; set; }
    internal static List<SpellDefinition> Spells { get; private set; } = [];

    [NotNull]
    internal static SortedList<string, SpellListDefinition> SpellLists
    {
        get
        {
            if (spellLists.Count != 0)
            {
                return spellLists;
            }

            // only this sub matters for spell selection. this might change if we add additional subs to mod
            var characterSubclass = CharacterSubclassDefinitions.TraditionLight;

            var title = characterSubclass.FormatTitle();

            var featureDefinitions = characterSubclass.FeatureUnlocks
                .Select(x => x.FeatureDefinition)
                .Where(x => x is FeatureDefinitionCastSpell or FeatureDefinitionMagicAffinity);

            foreach (var featureDefinition in featureDefinitions)
            {
                switch (featureDefinition)
                {
                    case FeatureDefinitionMagicAffinity featureDefinitionMagicAffinity
                        when featureDefinitionMagicAffinity.ExtendedSpellList &&
                             !spellLists.ContainsValue(featureDefinitionMagicAffinity.ExtendedSpellList):
                        spellLists.Add(title, featureDefinitionMagicAffinity.ExtendedSpellList);

                        foreach (var spell in featureDefinitionMagicAffinity.ExtendedSpellList.SpellsByLevel.SelectMany(
                                     x => x.Spells))
                        {
                            if (!SpellSpellListMap.TryGetValue(spell, out var value))
                            {
                                value = [];
                                SpellSpellListMap.Add(spell, value);
                            }

                            value.Add(featureDefinitionMagicAffinity.ExtendedSpellList);
                        }

                        break;
                    case FeatureDefinitionCastSpell featureDefinitionCastSpell
                        when featureDefinitionCastSpell.SpellListDefinition &&
                             !spellLists.ContainsValue(featureDefinitionCastSpell.SpellListDefinition):
                        spellLists.Add(title, featureDefinitionCastSpell.SpellListDefinition);

                        foreach (var spell in featureDefinitionCastSpell.SpellListDefinition.SpellsByLevel.SelectMany(
                                     x => x.Spells))
                        {
                            if (!SpellSpellListMap.TryGetValue(spell, out var value))
                            {
                                value = [];
                                SpellSpellListMap.Add(spell, value);
                            }

                            value.Add(featureDefinitionCastSpell.SpellListDefinition);
                        }

                        break;
                }
            }

            var dbCharacterClassDefinition = DatabaseRepository.GetDatabase<CharacterClassDefinition>();

            foreach (var characterClass in dbCharacterClassDefinition)
            {
                title = characterClass.FormatTitle();

                var featureDefinitionCastSpell = characterClass.FeatureUnlocks
                    .Select(x => x.FeatureDefinition)
                    .OfType<FeatureDefinitionCastSpell>()
                    .FirstOrDefault();

                // NOTE: don't use featureDefinitionCastSpell?. which bypasses Unity object lifetime check
                if (!featureDefinitionCastSpell
                    || !featureDefinitionCastSpell.SpellListDefinition
                    || spellLists.ContainsValue(featureDefinitionCastSpell.SpellListDefinition))
                {
                    continue;
                }

                spellLists.Add(title, featureDefinitionCastSpell.SpellListDefinition);

                foreach (var spell in featureDefinitionCastSpell.SpellListDefinition.SpellsByLevel.SelectMany(
                             x => x.Spells))
                {
                    if (!SpellSpellListMap.TryGetValue(spell, out var value))
                    {
                        value = [];
                        SpellSpellListMap.Add(spell, value);
                    }

                    value.Add(featureDefinitionCastSpell.SpellListDefinition);
                }
            }

            return spellLists;
        }
    }

    internal static bool IsAllSetSelected()
    {
        return SpellListContextTab.Values.All(spellListContext => spellListContext.IsAllSetSelected);
    }

    internal static bool IsSuggestedSetSelected()
    {
        return SpellListContextTab.Values.All(spellListContext => spellListContext.IsSuggestedSetSelected);
    }

    internal static bool IsTabletopSetSelected()
    {
        return SpellListContextTab.Values.All(spellListContext => spellListContext.IsTabletopSetSelected);
    }

    internal static void SelectAllSet(bool toggle)
    {
        foreach (var spellListContext in SpellListContextTab.Values)
        {
            spellListContext.SelectAllSetInternal(toggle);
        }
    }

    internal static void SelectSuggestedSet(bool toggle)
    {
        foreach (var spellListContext in SpellListContextTab.Values)
        {
            spellListContext.SelectSuggestedSetInternal(toggle);
        }
    }

    internal static void SelectTabletopSet(bool toggle)
    {
        foreach (var spellListContext in SpellListContextTab.Values)
        {
            spellListContext.SelectTabletopSetInternal(toggle);
        }
    }

    internal static void RefreshSpellEditionAvailability()
    {
        foreach (var spell in Spells.Where(x => SpellEditionContext.IsEditionSpecific(x.Name)))
        {
            foreach (var spellListContext in SpellListContextTab.Values)
            {
                spellListContext.ApplyEdition(spell);
            }
        }
    }

    internal static void RecalculateDisplayedSpells()
    {
        foreach (var spellListContext in SpellListContextTab.Values)
        {
            spellListContext.CalculateDisplayedSpellsInternal();
        }
    }

    internal static void LateLoad()
    {
        // init collections
        foreach (var spellList in SpellLists.Values)
        {
            var name = spellList.Name;

            SpellListContextTab.Add(spellList, new SpellListContext(spellList));

            Main.Settings.SpellListSpellEnabled.TryAdd(name, []);
            Main.Settings.DisplaySpellListsToggle.TryAdd(name, false);
            Main.Settings.SpellListSliderPosition.TryAdd(name, 4);
        }

        var spellListInventorClass = InventorClass.SpellList;

        // MUST COME BEFORE ANY MOD REGISTERED SPELL
        foreach (var kvp in SpellSpellListMap)
        {
            RegisterSpell(kvp.Key, kvp.Value.Count, kvp.Value.ToArray());
        }

        // cantrips
        RegisterSpell(AirBlast, 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BladeWard, 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildBoomingBlade(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BurstOfRadiance, 0, SpellListCleric);
        RegisterSpell(BuildCreateBonfire(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(EnduringSting, 0, SpellListWizard);
        RegisterSpell(BuildIlluminatingSphere(), 0, SpellListBard, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildInfestation(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildLightningLure(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        //RegisterSpell(BuildMagicStone(), 0, SpellListDruid, SpellListWarlock, spellListInventorClass);
        // Mage Hand is not on any class spell list: the Arcane Trickster is the only one that gets it
        RegisterSpell(BuildMageHand(), 0);
        RegisterSpell(MindSpike, 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildMinorLifesteal(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPrimalSavagery(), 0, SpellListDruid);
        RegisterSpell(BuildResonatingStrike(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(SunlightBlade, 0, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildSwordStorm(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(SorcerousBurst, 0, SpellListSorcerer);
        RegisterSpell(BuildStarryWisp(), 0, SpellListBard, SpellListDruid);
        RegisterSpell(BuildTollTheDead(), 0, SpellListCleric, SpellListWarlock, SpellListWizard);
        RegisterSpell(ThornyVines, 0, SpellListDruid, spellListInventorClass);
        RegisterSpell(BuildTelekineticFling(), 0);
        RegisterSpell(BuildThunderStrike(), 0, SpellListBard, SpellListDruid, SpellListSorcerer, SpellListWarlock,
            SpellListWizard, spellListInventorClass);
        RegisterSpell(Wrack, 0, SpellListCleric);

        // 1st level
        RegisterSpell(BuildHex(), 0, SpellListWarlock);
        RegisterSpell(CausticZap, 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(Command, 0, SpellListBard, SpellListPaladin, SpellListCleric);
        RegisterSpell(BuildLifeSiphon(), 0);
        RegisterSpell(BuildChaosBolt(), 0, SpellListSorcerer);
        RegisterSpell(ChromaticOrb, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(DissonantWhispers, 0, SpellListBard);
        RegisterSpell(EarthTremor, 0, SpellListBard, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(EnsnaringStrike, 0, SpellListRanger);
        RegisterSpell(ElementalInfusion, 0, SpellListDruid, SpellListRanger, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildFindFamiliar(), 0, SpellListWizard);
        RegisterSpell(BuildGiftOfAlacrity(), 0, SpellListWizard);
        RegisterSpell(BuildGoneWithTheWind(), 0, SpellListRanger);
        RegisterSpell(IceBlade, 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildMagnifyGravity(), 0, SpellListWizard);
        RegisterSpell(BuildMule(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildRadiantMotes(), 0, SpellListWizard, spellListInventorClass);
        RegisterSpell(RayOfSickness, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(Sanctuary, 0, SpellListCleric, spellListInventorClass);
        RegisterSpell(SearingSmite, 0, SpellListPaladin, SpellListRanger);
        RegisterSpell(SkinOfRetribution, 0, SpellListWarlock);
        RegisterSpell(BuildSpikeBarrage(), 0, SpellListRanger);
        RegisterSpell(ThunderousSmite, 0, SpellListPaladin);
        RegisterSpell(BuildVileBrew(), 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildVoidGrasp(), 0, SpellListWarlock);
        RegisterSpell(BuildWardaway(), 0, SpellListBard, SpellListCleric, SpellListPaladin, SpellListWizard);
        RegisterSpell(BuildWitchBolt(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(WrathfulSmite, 0, SpellListPaladin);

        // 2nd level
        RegisterSpell(BuildAganazzarScorcher(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(AlterSelf, 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(ArcaneVigor, 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BindingIce, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildBorrowedKnowledge(), 0, SpellListBard, SpellListCleric, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildCloudOfDaggers(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildCrownOfMadness(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(ColorBurst, 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        ConjureGoblinoids.contentPack = CeContentPackContext.CeContentPack;
        RegisterSpell(ConjureGoblinoids, 0, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildElminstersElusion(), 0, SpellListWizard);
        RegisterSpell(BuildEctoplasmicTrail(), 0, SpellListWarlock);
        RegisterSpell(BuildKineticJaunt(), 0, SpellListBard, SpellListSorcerer, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildDragonsBreath(), 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildEnlargeReduce(), 0, SpellListBard, SpellListDruid, SpellListSorcerer, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildNoxiousSpray(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(PetalStorm, 0, SpellListDruid);
        RegisterSpell(BuildProtectThreshold(), 0, SpellListCleric, SpellListDruid, SpellListPaladin);
        RegisterSpell(PsychicWhip, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildVortexWarp(), 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildSearingOrb(), 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(MirrorImage, 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildMindSpikeSpell(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildShadowBlade(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSnillocSnowballStorm(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildSummonBeast(), 0, SpellListDruid, SpellListRanger);
        RegisterSpell(Web, 0, SpellListSorcerer, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildWitherAndBloom(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);

        // 3rd level
        RegisterSpell(BuildBlink(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildConjureBarrage(), 0, SpellListRanger);
        RegisterSpell(BuildPlantGrowth(), 0, SpellListBard, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildAdderFangs(), 0, SpellListDruid, SpellListRanger, SpellListSorcerer, SpellListWarlock);
        RegisterSpell(AshardalonStride, 0, SpellListRanger, SpellListSorcerer, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(AuraOfVitality, 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(BlindingSmite, 0, SpellListPaladin);
        RegisterSpell(BuildAstralFlood(), 0, SpellListBard, SpellListCleric, SpellListSorcerer, SpellListWarlock,
            SpellListWizard);
        RegisterSpell(BuildBleedingDarkness(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildBoomingStep(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildCacophonicShield(), 0, SpellListBard, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildChillingFog(), 0, SpellListCleric, SpellListDruid, SpellListRanger);
        RegisterSpell(CorruptingBolt, 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(CrusadersMantle, 0, SpellListPaladin);
        RegisterSpell(BuildEnemiesAbound(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(ElementalWeapon, 0, SpellListDruid, SpellListPaladin, SpellListRanger, spellListInventorClass);
        RegisterSpell(BuildHungerOfTheVoid(), 0, SpellListWarlock);
        RegisterSpell(PulseWave, 0, SpellListWizard);
        RegisterSpell(BuildFlameArrows(), 0, SpellListDruid, SpellListRanger, SpellListSorcerer, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildLaeralsSilverLance(), 0, SpellListCleric, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildLightningArrow(), 0, SpellListRanger);
        RegisterSpell(BuildTelekineticCrush(), 0, SpellListSorcerer, SpellListWarlock);
        RegisterSpell(BuildIntellectFortress(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(SpiritShroud, 0, SpellListCleric, SpellListPaladin, SpellListWarlock, SpellListWizard);
        RegisterSpell(SummonUndead, 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSylunesViper(), 0, SpellListDruid, SpellListWizard);
        RegisterSpell(BuildVitalityTransfer(), 0, SpellListCleric, SpellListWizard);
        RegisterSpell(BuildWinterBreath(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);

        // 4th level
        RegisterSpell(BuildSummonAberration(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSummonConstruct(), 0, SpellListWizard);
        RegisterSpell(BuildAuraOfPerseverance(), 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(AuraOfLife, 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(BuildConjureWoodlandBeings(), 0, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildBacklash(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BlessingOfRime, 0, SpellListBard, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildBrainBulwark(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildCharmMonster(), 0, SpellListBard, SpellListDruid, SpellListSorcerer, SpellListWarlock,
            SpellListWizard);
        RegisterSpell(BuildCompulsion(), 0, SpellListBard);
        RegisterSpell(BuildElementalBane(), 0, SpellListDruid, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildFaithfulHound(), 0, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildFesteringBlast(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildForestGuardian(), 0, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildGraspingVine(), 0, SpellListDruid, SpellListRanger);
        RegisterSpell(BuildGravitySinkhole(), 0, SpellListWizard);
        RegisterSpell(BuildIrresistiblePerformance(), 0, SpellListBard);
        RegisterSpell(BuildOtilukesResilientSphere(), 0, SpellListWizard, spellListInventorClass);
        RegisterSpell(BuildLifeInversionField(), 0, SpellListCleric, SpellListSorcerer);
        RegisterSpell(Polymorph, 0, SpellListBard, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(PsychicLance, 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPsionicBlast(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSickeningRadiance(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(StaggeringSmite, 0, SpellListPaladin);
        RegisterSpell(SummonElemental, 0, SpellListDruid, SpellListRanger, SpellListWizard);
        RegisterSpell(VitriolicSphere, 0, SpellListSorcerer, SpellListWizard);

        //5th level
        RegisterSpell(BuildAntilifeShell(), 0, SpellListDruid);
        RegisterSpell(BuildBigbysHand(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BanishingSmite, 0, SpellListPaladin);
        RegisterSpell(CircleOfMagicalNegation, 0, SpellListPaladin, spellListInventorClass);
        RegisterSpell(BuildDawn(), 0, SpellListCleric, SpellListWizard);
        RegisterSpell(BuildSummonCelestial(), 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(BuildSummonDragon(), 0, SpellListWizard);
        RegisterSpell(DivineWrath, 0, SpellListPaladin);
        RegisterSpell(BuildEmpoweredKnowledge(), 0, SpellListBard, SpellListSorcerer, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(FarStep, 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildGraveGround(), 0, SpellListCleric, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildHolyWeapon(), 0, SpellListCleric, SpellListPaladin);
        RegisterSpell(BuildIncineration(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(MantleOfThorns, 0, SpellListDruid);
        RegisterSpell(BuildMordenkainensLucubration(), 0, SpellListWizard);
        RegisterSpell(BuildNegativeEnergyFlood(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(SteelWhirlwind, 0, SpellListRanger, SpellListWizard);
        RegisterSpell(SonicBoom, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildSongalsElementalSuffusion(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildSpiritLantern(), 0, SpellListCleric, SpellListWarlock, SpellListWizard,
            spellListInventorClass);
        RegisterSpell(BuildSwiftQuiver(), 0, SpellListRanger);
        RegisterSpell(BuildSynapticStatic(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(Telekinesis, 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildWallOfForce(), 0, SpellListWizard);
        RegisterSpell(BuildYolandesRegalPresence(), 0, SpellListBard, SpellListWizard);

        // 6th level
        RegisterSpell(BuildFleshToStone(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSummonFiend(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildDirge(), 0, SpellListBard, SpellListCleric);
        RegisterSpell(BuildFlashFreeze(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock);
        RegisterSpell(GravityFissure, 0, SpellListWizard);
        RegisterSpell(BuildGreaterPsionicBlast(), 0, SpellListWizard);
        RegisterSpell(BuildHeroicInfusion(), 0, SpellListWizard);
        RegisterSpell(BuildMentalPrison(), 0, SpellListBard, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildMysticalCloak(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPoisonWave(), 0, SpellListWizard);
        RegisterSpell(BuildFizbanPlatinumShield(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildRingOfBlades(), 0, SpellListWizard);
        RegisterSpell(TashasBubblingCauldron, 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildScatter(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildShelterFromEnergy(), 0, SpellListCleric, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(WallOfIce, 0, SpellListWizard);

        // 7th level
        RegisterSpell(BuildForcecage(), 0, SpellListBard, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildCrownOfStars(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildDraconicTransformation(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildFracturedAwareness(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPowerWordFortify(), 0, SpellListBard, SpellListCleric);
        RegisterSpell(BuildRescueTheDying(), 0, SpellListCleric, SpellListDruid);
        RegisterSpell(BuildReverseGravity(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildReweaveFate(), 0, SpellListBard, SpellListCleric, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildVoidStar(), 0, SpellListWarlock, SpellListWizard);

        // 8th level
        RegisterSpell(BuildMomentOfPrescience(), 0, SpellListWizard);
        RegisterSpell(BuildTsunami(), 0, SpellListDruid);
        RegisterSpell(BuildAbiDalzimHorridWilting(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildGlibness(), 0, SpellListBard, SpellListWarlock);
        RegisterSpell(BuildMindBlank(), 0, SpellListBard, SpellListWizard);
        RegisterSpell(MaddeningDarkness, 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildSoulExpulsion(), 0, SpellListCleric, SpellListSorcerer, SpellListWizard);

        // 9th level
        RegisterSpell(BuildImprisonment(), 0, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPrismaticWall(), 0, SpellListBard, SpellListWizard);
        RegisterSpell(BuildStormOfVengeance(), 0, SpellListDruid);
        RegisterSpell(BuildForesight(), 0, SpellListBard, SpellListDruid, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildInvulnerability(), 0, SpellListWizard);
        RegisterSpell(BuildMassHeal(), 0, SpellListCleric);
        RegisterSpell(BuildMeteorSwarmSingleTarget(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(PowerWordHeal, 0, SpellListBard, SpellListCleric);
        RegisterSpell(PowerWordKill, 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildPsychicScream(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildTimeStop(), 0, SpellListWizard, SpellListSorcerer);
        RegisterSpell(BuildShapechange(), 0, SpellListDruid, SpellListWizard);
        RegisterSpell(BuildWeird(), 0, SpellListWarlock, SpellListWizard);

        // Forgotten Realms: Heroes of Faerun and D&D Beyond Drops
        RegisterSpell(BuildSpellfireFlare(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildBuzzingBee(), 0, SpellListDruid, SpellListRanger, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildInsidiousRhythm(), 0, SpellListBard);
        RegisterSpell(BuildDeathArmor(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildConjureTools(), 0, SpellListBard, SpellListRanger, SpellListWizard, InventorClass.SpellList);
        RegisterSpell(BuildAlustrielsMooncloak(), 0, SpellListBard, SpellListDruid, SpellListRanger, SpellListWizard);
        RegisterSpell(BuildElminstersEffulgentSpheres(), 0, SpellListDruid, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildSimbulsSynostodweomer(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildHolyStarOfMystra(), 0, SpellListCleric, SpellListWizard);
        RegisterSpell(BuildBladeOfDisaster(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildDoomtide(), 0, SpellListBard, SpellListCleric, SpellListWarlock);
        RegisterSpell(BuildSpellfireStorm(), 0, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildPowerWordPain(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildWailOfTheBanshee(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildDisruptiveTune(), 0, SpellListBard, SpellListSorcerer, SpellListWizard);
        RegisterSpell(BuildEnervation(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildDetonate(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildVisionOfElapsingEons(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildTransfix(), 0, SpellListBard, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildHomunculusServant(), 0, InventorClass.SpellList);
        RegisterSpell(BuildEgoWhip(), 0);
        RegisterSpell(BuildSummonAstralEntity(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildThoughtForm(), 0);

        // Arcana Unleashed and Player's Handbook
        RegisterSpell(BuildFountOfMoonlight(), 0, SpellListBard, SpellListDruid);
        RegisterSpell(BuildEntrancingMirrors(), 0, SpellListBard, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildLightningRing(), 0, SpellListDruid, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildWavesOfExhaustion(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildIronBody(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);
        RegisterSpell(BuildAuraOfEvasion(), 0, SpellListSorcerer, SpellListWarlock, SpellListWizard);

        // Wish copies other spells, so it is built after them
        RegisterSpell(BuildWish(), 0, SpellListSorcerer, SpellListWizard);

        Spells = [.. Spells.OrderBy(x => x.SpellLevel).ThenBy(x => x.FormatTitle())];

        foreach (var kvp in SpellListContextTab)
        {
            // caches which spells are toggleable per spell list
            var spellListContext = kvp.Value;

            spellListContext.CalculateAllSpells();
            spellListContext.CalculateDisplayedSpellsInternal();

            // settings paring
            var spellListName = kvp.Key.Name;

            foreach (var name in Main.Settings.SpellListSpellEnabled[spellListName]
                         .Where(name => Spells.All(x => x.Name != name))
                         .ToArray())
            {
                Main.Settings.SpellListSpellEnabled[spellListName].Remove(name);
            }
        }

        // cache spells with subs
        foreach (var parent in DatabaseRepository.GetDatabase<SpellDefinition>()
                     .Where(x => x.spellsBundle))
        {
            foreach (var child in parent.SubspellsList)
            {
                // tryAdd to avoid AtWill spells to mess up this collection
                SpellsChildMaster.TryAdd(child, parent);
            }
        }

        // bootstrap

        BuildConjureElementalInvisibleStalker();

        LoadAllowTargetingSelectionWhenCastingChainLightningSpell();


        SwitchAddBleedingToLesserRestoration();
        SwitchChangeSleetStormToCube();
        SwitchEnableUpcastConjureElementalAndFey();
        SwitchFilterOnHideousLaughter();
        SwitchAllowBladeCantripsToUseReach();
        SwitchHastedCasing();
        SwitchAllowTargetingSelectionWhenCastingChainLightningSpell();
        SwitchRecurringEffectOnEntangle();
        SwitchUseHeightOneCylinderEffect();
    }

    private static void RegisterSpell(
        SpellDefinition spellDefinition,
        int suggestedStartsAt = 0,
        params SpellListDefinition[] registeredSpellLists)
    {
        if (!Spells.TryAdd(spellDefinition))
        {
            return;
        }

        // spells added by this mod to the Psion spell list
        if (PsionClass.ModSpellNames.Contains(spellDefinition.Name))
        {
            registeredSpellLists = [.. registeredSpellLists, PsionClass.SpellList];
        }

        // exclusive to a subclass: settings saved when the spell was on the class lists must not bring it back
        if (spellDefinition.Name == MageHandName)
        {
            return;
        }

        for (var i = 0; i < registeredSpellLists.Length; i++)
        {
            var spellList = registeredSpellLists[i];

            if (i < suggestedStartsAt)
            {
                SpellListContextTab[spellList].MinimumSpells.Add(spellDefinition);
            }
            else
            {
                SpellListContextTab[spellList].SuggestedSpells.Add(spellDefinition);
            }
        }

        foreach (var spellList in SpellLists.Values)
        {
            if (!Main.Settings.SpellListSpellEnabled.ContainsKey(spellList.Name))
            {
                continue;
            }

            if (SpellListContextTab[spellList].MinimumSpells.Contains(spellDefinition))
            {
                continue;
            }

            var enable = Main.Settings.SpellListSpellEnabled[spellList.Name].Contains(spellDefinition.Name);

            SpellListContextTab[spellList].Switch(spellDefinition, enable);
        }

        var isActiveInAtLeastOneRepertoire = SpellLists.Values.Any(x => x.ContainsSpell(spellDefinition));

        if (!isActiveInAtLeastOneRepertoire || spellDefinition.contentPack != CeContentPackContext.CeContentPack)
        {
            return;
        }

        //Add cantrips to `All Cantrips` list, so that Warlock's `Pact of the Tome` and Loremaster's `Arcane Professor` would see them
        if (spellDefinition.SpellLevel == 0)
        {
            SpellListAllCantrips.AddSpell(spellDefinition);
        }

        //Add spells to `All Spells` list, so that Warlock's `Book of Ancient Secrets` and Bard's `Magic Secrets` would see them
        SpellListAllSpells.AddSpell(spellDefinition);

        //Add spells to Snipers lists
        var spellSniperClasses = new List<CharacterClassDefinition>
        {
            Cleric,
            Druid,
            Sorcerer,
            Warlock,
            Wizard
        };

        foreach (var spellSniperClass in spellSniperClasses)
        {
            if (spellDefinition.SpellLevel == 0 &&
                TryGetDefinition<SpellListDefinition>(
                    $"SpellListFeatSpellSniper{spellSniperClass.Name}", out var spellListSniper))
            {
                spellListSniper.AddSpell(spellDefinition);
            }
        }
    }

    private static void LoadAllowTargetingSelectionWhenCastingChainLightningSpell()
    {
        ChainLightning.AddCustomSubFeatures(new FilterTargetingCharacterChainLightning());
    }

    internal static void SwitchAllowTargetingSelectionWhenCastingChainLightningSpell()
    {
        var spell = ChainLightning.EffectDescription;

        if (Main.Settings.AllowTargetingSelectionWhenCastingChainLightningSpell)
        {
            spell.targetType = TargetType.IndividualsUnique;
            spell.targetParameter = 4;
            spell.effectAdvancement.additionalTargetsPerIncrement = 1;
        }
        else
        {
            spell.targetType = TargetType.ArcFromIndividual;
            spell.targetParameter = 3;
            spell.effectAdvancement.additionalTargetsPerIncrement = 0;
        }
    }

    internal static void SwitchFilterOnHideousLaughter()
    {
        HideousLaughter.effectDescription.restrictedCreatureFamilies.Clear();

        if (!Main.Settings.RemoveHumanoidFilterOnHideousLaughter)
        {
            HideousLaughter.effectDescription.restrictedCreatureFamilies.Add(CharacterFamilyDefinitions.Humanoid.Name);
        }
    }

    internal static void SwitchRecurringEffectOnEntangle()
    {
        // Remove recurring effect on Entangle (as per SRD, any creature is only affected at cast time)
        if (Main.Settings.RemoveRecurringEffectOnEntangle)
        {
            Entangle.effectDescription.recurrentEffect = RecurrentEffect.OnActivation;
            Entangle.effectDescription.EffectForms[2].canSaveToCancel = false;
            ConditionRestrainedByEntangle.Features.Add(FeatureDefinitionActionAffinitys.ActionAffinityGrappled);
            ConditionRestrainedByEntangle.amountOrigin = ConditionDefinition.OriginOfAmount.Fixed;
            ConditionRestrainedByEntangle.baseAmount = (int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC;
            ConditionRestrainedByEntangle.addBehavior = true;
            ConditionRestrainedByEntangle.battlePackage = DecisionPackageRestrained;
        }
        else
        {
            Entangle.effectDescription.recurrentEffect =
                RecurrentEffect.OnActivation | RecurrentEffect.OnTurnEnd | RecurrentEffect.OnEnter;
            Entangle.effectDescription.EffectForms[2].canSaveToCancel = true;
            ConditionRestrainedByEntangle.Features.Remove(FeatureDefinitionActionAffinitys.ActionAffinityGrappled);
            ConditionRestrainedByEntangle.amountOrigin = ConditionDefinition.OriginOfAmount.None;
            ConditionRestrainedByEntangle.baseAmount = 0;
            ConditionRestrainedByEntangle.addBehavior = false;
            ConditionRestrainedByEntangle.battlePackage = null;
        }
    }

    internal static void SwitchChangeSleetStormToCube()
    {
        var sleetStormEffect = SleetStorm.EffectDescription;

        if (Main.Settings.ChangeSleetStormToCube)
        {
            // Set to Cube side 8, default height
            sleetStormEffect.targetType = TargetType.Cube;
            sleetStormEffect.targetParameter = 8;
            sleetStormEffect.targetParameter2 = 0;
        }
        else
        {
            // Restore to cylinder radius 4, height 3
            sleetStormEffect.targetType = TargetType.Cylinder;
            sleetStormEffect.targetParameter = 4;
            sleetStormEffect.targetParameter2 = 3;
        }
    }

    internal static void SwitchUseHeightOneCylinderEffect()
    {
        // always applicable
        ClearTargetParameter2ForTargetTypeCube();

        // Change SpikeGrowth to be height 1 round cylinder/sphere
        var spikeGrowthEffect = SpikeGrowth.EffectDescription;

        spikeGrowthEffect.targetParameter = 4;

        if (Main.Settings.UseHeightOneCylinderEffect)
        {
            // Set to Cylinder radius 4, height 1
            spikeGrowthEffect.targetType = TargetType.Cylinder;
            spikeGrowthEffect.targetParameter2 = 1;
        }
        else
        {
            // Restore default of Sphere radius 4
            spikeGrowthEffect.targetType = TargetType.Sphere;
            spikeGrowthEffect.targetParameter2 = 0;
        }

        // Spells with TargetType.Cube and defaults values of (tp, tp2)
        // Note that tp2 should be 0 for Cube and is ignored in game.
        // BlackTentacles: (4, 2)
        // Entangle: (4, 1)
        // FaerieFire: (4, 2)
        // FlamingSphere: (3, 2) <- a flaming sphere is a cube?
        // Grease: (2, 2)
        // HypnoticPattern: (6, 2)
        // Slow: (8, 2)
        // Thunderwave: (3, 2)

        // Change Black Tentacles, Entangle, Grease to be height 1 square cylinder/cube
        if (Main.Settings.UseHeightOneCylinderEffect)
        {
            // Setting height switches to square cylinder (if originally cube)
            SetHeight(BlackTentacles, 1);
            SetHeight(Entangle, 1);
            SetHeight(Grease, 1);
        }
        else
        {
            // Setting height to 0 restores original behaviour
            SetHeight(BlackTentacles, 0);
            SetHeight(Entangle, 0);
            SetHeight(Grease, 0);
        }

        return;

        static void SetHeight([NotNull] IMagicEffect spellDefinition, int height)
        {
            spellDefinition.EffectDescription.targetParameter2 = height;
        }

        static void ClearTargetParameter2ForTargetTypeCube()
        {
            foreach (var sd in DatabaseRepository
                         .GetDatabase<SpellDefinition>()
                         .Where(sd =>
                             sd.EffectDescription.TargetType is TargetType.Cube
                                 or TargetType.CubeWithOffset))
            {
                // TargetParameter2 is not used by TargetType.Cube but has random values assigned.
                // We are going to use it to create a square cylinder with height so set to zero for all spells with TargetType.Cube.
                sd.EffectDescription.targetParameter2 = 0;
            }
        }
    }

    internal static void SwitchAllowBladeCantripsToUseReach()
    {
        var db = DatabaseRepository.GetDatabase<SpellDefinition>();
        var cantrips = new List<string> { "BoomingBlade", "ResonatingStrike", "SunlightBlade" };

        foreach (var bladeCantrip in db.Where(x => cantrips.Contains(x.Name)))
        {
            var text = Main.Settings.AllowBladeCantripsToUseReach ? "Feedback/&WithinReach" : "Feedback/&Within5Ft";

            bladeCantrip.GuiPresentation.Description = Gui.Format($"Spell/&{bladeCantrip.Name}Description", text);
        }
    }

    internal static void SwitchHastedCasing()
    {
        var restrictedActions = FeatureDefinitionAdditionalActions.AdditionalActionHasted.RestrictedActions;
        if (Main.Settings.AllowHasteCasting)
        {
            restrictedActions.TryAdd(Id.CastMain);
        }
        else
        {
            restrictedActions.RemoveAll(id => id == Id.CastMain);
        }
    }

    internal static void SwitchAddBleedingToLesserRestoration()
    {
        var cf = LesserRestoration.EffectDescription.GetFirstFormOfType(EffectForm.EffectFormType.Condition);

        if (cf != null)
        {
            if (Main.Settings.AddBleedingToLesserRestoration)
            {
                cf.ConditionForm.ConditionsList.TryAdd(ConditionBleeding);
            }
            else
            {
                cf.ConditionForm.ConditionsList.Remove(ConditionBleeding);
            }
        }

        var cfg = GreaterRestoration.EffectDescription.GetFirstFormOfType(EffectForm.EffectFormType.Condition);

        if (cfg == null)
        {
            return;
        }

        // NOTE: using the same setting as for Lesser Restoration for compatibility
        if (Main.Settings.AddBleedingToLesserRestoration)
        {
            cfg.ConditionForm.ConditionsList.TryAdd(ConditionBleeding);
        }
        else
        {
            cfg.ConditionForm.ConditionsList.Remove(ConditionBleeding);
        }
    }

    /// <summary>
    ///     Allow conjurations to fully controlled party members instead of AI controlled.
    /// </summary>
    private static void BuildConjureElementalInvisibleStalker()
    {
        ConjureElementalInvisibleStalker = SpellDefinitionBuilder
            .Create(ConjureElementalFire, InvisibleStalkerSubspellName)
            .SetOrUpdateGuiPresentation("Spell/&ConjureElementalInvisibleStalkerTitle",
                "Spell/&ConjureElementalDescription")
            .AddToDB();

        var summonForm = ConjureElementalInvisibleStalker
            .EffectDescription.GetFirstFormOfType(EffectForm.EffectFormType.Summon)?.SummonForm;

        if (summonForm != null)
        {
            summonForm.monsterDefinitionName = InvisibleStalker.Name;
        }
    }


    internal static void SwitchEnableUpcastConjureElementalAndFey()
    {
        if (!Main.Settings.EnableUpcastConjureElementalAndFey)
        {
            ConjureElemental.SubspellsList.Remove(ConjureElementalInvisibleStalker);

            return;
        }

        ConfigureAdvancement(ConjureFey);
        ConfigureAdvancement(ConjureElemental);
        ConfigureAdvancement(ConjureMinorElementals);
        ConjureElemental.SubspellsList.Add(ConjureElementalInvisibleStalker);

        return;

        // Set advancement at spell level, not sub-spell
        static void ConfigureAdvancement([NotNull] IMagicEffect spell)
        {
            var advancement = spell.EffectDescription.EffectAdvancement;

            advancement.effectIncrementMethod = EffectIncrementMethod.PerAdditionalSlotLevel;
            advancement.additionalSpellLevelPerIncrement = 1;
        }
    }

    internal sealed class SpellListContext
    {
        internal SpellListContext(SpellListDefinition spellListDefinition)
        {
            SpellList = spellListDefinition;
            AllSpells = [];
            DisplayedSpells = [];
            DisplayedSuggestedSpells = [];
            DisplayedNonSuggestedSpells = [];
            DisplayedTabletopSpells = [];
            DisplayedNonTabletopSpells = [];
            MinimumSpells = [];
            SuggestedSpells = [];
            TabletopSpells = [];
        }

        private List<string> SelectedSpells => Main.Settings.SpellListSpellEnabled[SpellList.Name];
        private SpellListDefinition SpellList { get; }
        private HashSet<SpellDefinition> AllSpells { get; }
        internal HashSet<SpellDefinition> DisplayedSpells { get; }
        private HashSet<SpellDefinition> DisplayedSuggestedSpells { get; }
        private HashSet<SpellDefinition> DisplayedNonSuggestedSpells { get; }
        private HashSet<SpellDefinition> DisplayedTabletopSpells { get; }
        private HashSet<SpellDefinition> DisplayedNonTabletopSpells { get; }
        internal HashSet<SpellDefinition> MinimumSpells { get; }
        internal HashSet<SpellDefinition> SuggestedSpells { get; }
        private HashSet<SpellDefinition> TabletopSpells { get; }


        // ReSharper disable once MemberHidesStaticFromOuterClass
        internal bool IsAllSetSelected =>
            DisplayedSpells.All(x => SelectedSpells.Contains(x.Name));

        // ReSharper disable once MemberHidesStaticFromOuterClass
        internal bool IsSuggestedSetSelected =>
            DisplayedSuggestedSpells.All(x => SelectedSpells.Contains(x.Name)) &&
            DisplayedNonSuggestedSpells.All(x => !SelectedSpells.Contains(x.Name));

        // ReSharper disable once MemberHidesStaticFromOuterClass
        internal bool IsTabletopSetSelected =>
            DisplayedTabletopSpells.All(x => SelectedSpells.Contains(x.Name)) &&
            DisplayedNonTabletopSpells.All(x => !SelectedSpells.Contains(x.Name));

        internal void CalculateAllSpells()
        {
            var minSpellLevel = SpellList.HasCantrips ? 0 : 1;
            var maxSpellLevel = SpellList.MaxSpellLevel;

            foreach (var spell in Spells.Where(x =>
                         x.SpellLevel >= minSpellLevel &&
                         x.SpellLevel <= maxSpellLevel &&
                         !MinimumSpells.Contains(x)))
            {
                AllSpells.Add(spell);

                if (ModUi.TabletopDefinitionNames.Contains(spell.Name))
                {
                    TabletopSpells.Add(spell);
                }
            }
        }

        internal void CalculateDisplayedSpellsInternal()
        {
            DisplayedSpells.Clear();
            DisplayedSuggestedSpells.Clear();
            DisplayedNonSuggestedSpells.Clear();
            DisplayedTabletopSpells.Clear();
            DisplayedNonTabletopSpells.Clear();

            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var spell in AllSpells)
            {
                if (SpellsDisplay.SpellLevelFilter != -1 &&
                    spell.SpellLevel != SpellsDisplay.SpellLevelFilter)
                {
                    continue;
                }

                if (!Main.Settings.AllowDisplayingOfficialSpells &&
                    spell.ContentPack != CeContentPackContext.CeContentPack)
                {
                    continue;
                }

                if (!Main.Settings.AllowDisplayingNonSuggestedSpells &&
                    spell.ContentPack == CeContentPackContext.CeContentPack &&
                    !SuggestedSpells.Contains(spell))
                {
                    continue;
                }

                DisplayedSpells.Add(spell);

                if (SuggestedSpells.Contains(spell))
                {
                    DisplayedSuggestedSpells.Add(spell);
                }
                else
                {
                    DisplayedNonSuggestedSpells.Add(spell);
                }

                if (TabletopSpells.Contains(spell))
                {
                    DisplayedTabletopSpells.Add(spell);
                }
                else
                {
                    DisplayedNonTabletopSpells.Add(spell);
                }
            }
        }

        internal void SelectAllSetInternal(bool toggle)
        {
            foreach (var spell in DisplayedSpells)
            {
                Switch(spell, toggle);
            }
        }

        internal void SelectSuggestedSetInternal(bool toggle)
        {
            if (toggle)
            {
                SelectAllSetInternal(false);
            }

            foreach (var spell in DisplayedSpells.Intersect(SuggestedSpells))
            {
                Switch(spell, toggle);
            }
        }

        internal void SelectTabletopSetInternal(bool toggle)
        {
            if (toggle)
            {
                SelectAllSetInternal(false);
            }

            foreach (var spell in DisplayedSpells.Intersect(TabletopSpells))
            {
                Switch(spell, toggle);
            }
        }

        // shows or hides a spell according to the spell edition without changing what the player selected
        internal void ApplyEdition([NotNull] SpellDefinition spellDefinition)
        {
            if (!Main.Settings.SpellListSpellEnabled.ContainsKey(SpellList.Name) ||
                (!SpellList.HasCantrips && spellDefinition.SpellLevel == 0))
            {
                return;
            }

            var offered = SelectedSpells.Contains(spellDefinition.Name) &&
                          SpellEditionContext.IsAvailable(spellDefinition.Name);

            if (offered)
            {
                SpellList.AddSpell(spellDefinition);

                return;
            }

            foreach (var spellsByLevel in SpellList.SpellsByLevel)
            {
                spellsByLevel.Spells.RemoveAll(x => x == spellDefinition);
            }
        }

        internal void Switch([NotNull] SpellDefinition spellDefinition, bool active)
        {
            var spellListName = SpellList.Name;
            var spellName = spellDefinition.Name;

            if (!SpellList.HasCantrips && spellDefinition.SpellLevel == 0)
            {
                return;
            }

            InventorClass.SwitchSpellStoringItemSubPower(spellDefinition, active);

            if (!Main.Settings.AllowDisplayingOfficialSpells &&
                spellDefinition.ContentPack != CeContentPackContext.CeContentPack)
            {
                return;
            }

            if (active)
            {
                // a spell that doesn't belong to the current spell edition stays selected but is not offered
                if (SpellEditionContext.IsAvailable(spellName))
                {
                    SpellList.AddSpell(spellDefinition);

                    // sync shock arcanist list with wizard
                    if (SpellList == SpellListWizard && spellDefinition.SchoolOfMagic == SchoolEvocation)
                    {
                        SpellListShockArcanist.AddSpell(spellDefinition);
                    }
                }

                Main.Settings.SpellListSpellEnabled[spellListName].TryAdd(spellName);
            }
            else
            {
                foreach (var spellsByLevel in SpellList.SpellsByLevel)
                {
                    spellsByLevel.Spells.RemoveAll(x => x == spellDefinition);
                }

                // sync shock arcanist list with wizard
                if (SpellList == SpellListWizard && spellDefinition.SchoolOfMagic == SchoolEvocation)
                {
                    foreach (var spellsByLevel in SpellListShockArcanist.SpellsByLevel)
                    {
                        spellsByLevel.Spells.RemoveAll(x => x == spellDefinition);
                    }
                }

                Main.Settings.SpellListSpellEnabled[spellListName].Remove(spellName);
            }
        }
    }

    private sealed class FilterTargetingCharacterChainLightning : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var selectedTargets = __instance.SelectionService.SelectedTargets;

            if (selectedTargets.Count == 0)
            {
                return true;
            }

            var firstTarget = selectedTargets[0];

            var isValid = firstTarget.IsWithinRange(target, 6);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&SecondTargetNotWithinRange");
            }

            return isValid;
        }
    }
}
