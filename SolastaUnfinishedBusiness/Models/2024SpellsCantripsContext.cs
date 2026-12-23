using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the cantrips, switched by SpellEditionContext.
// The 2014 effect of an official spell is copied before it is touched, so switching back is lossless.
public static partial class Tabletop2024Context
{
    // every spell whose 2014 and 2024 rules are swapped by the spell edition mode
    internal static void SwitchSpellEdition()
    {
        SwitchOneDndDamagingSpellsUpgrade();
        SwitchOneDndHealingSpellsUpgrade();
        SwitchOneDndSpellBarkskin();
        SwitchOneDndCantripAcidSplash();
        SwitchOneDndCantripChillTouch();
        SwitchOneDndCantripBladeWard();
        SwitchOneDndCantripPoisonSpray();
        SwitchOneDndCantripProduceFlame();
        SwitchOneDndCantripResistance();
        SwitchOneDndCantripShillelagh();
        SwitchOneDndCantripShockingGrasp();
        SwitchOneDndSpellDivineFavor();
        SwitchOneDndSpellGuidance();
        SwitchOneDndSpellHideousLaughter();
        SwitchOneDndSpellHuntersMark();
        SwitchOneDndSpellLesserRestoration();
        SwitchOneDndSpellMagicWeapon();
        SwitchOneDndSpellPowerWordStun();
        SwitchOneDndSpellSpareTheDying();
        SwitchOneDndSpellSpiderClimb();
        SwitchOneDndSpellStoneSkin();
        SwitchOneDndSpellTrueStrike();
        SwitchOneDndSpellWitchBolt();
        SwitchSpellEditionLevel1And2();
    }

    private static void LoadOneDndCantrips()
    {
        LoadOneDndCantripAcidSplash();
        LoadOneDndCantripPoisonSpray();
        LoadOneDndCantripProduceFlame();
        LoadOneDndCantripResistance();
        LoadOneDndCantripShillelagh();
        LoadOneDndCantripShockingGrasp();
        LoadOneDndLevel1And2Spells();
    }

    //
    // Acid Splash: 60 feet, every creature in a 5-foot-radius Sphere makes the Dexterity saving throw
    //

    private static string _acidSplashDescription2014;
    private static EffectDescription _acidSplashEffect2014;
    private static EffectDescription _acidSplashEffect2024;

    private static void LoadOneDndCantripAcidSplash()
    {
        _acidSplashDescription2014 = SpellDefinitions.AcidSplash.GuiPresentation.Description;
        _acidSplashEffect2014 = EffectDescriptionBuilder.Create(SpellDefinitions.AcidSplash.EffectDescription).Build();
        _acidSplashEffect2024 = EffectDescriptionBuilder
            .Create(SpellDefinitions.AcidSplash.EffectDescription)
            .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Sphere, 1)
            .Build();
        _acidSplashEffect2024.effectAdvancement.additionalTargetsPerIncrement = 0;
    }

    internal static void SwitchOneDndCantripAcidSplash()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        SpellDefinitions.AcidSplash.effectDescription = uses2024 ? _acidSplashEffect2024 : _acidSplashEffect2014;
        SpellDefinitions.AcidSplash.GuiPresentation.description =
            uses2024 ? "Spell/&AcidSplash2024Description" : _acidSplashDescription2014;
    }

    //
    // Poison Spray: 30 feet, ranged spell attack instead of a Constitution saving throw, 1d12 Poison damage
    //

    private static string _poisonSprayDescription2014;
    private static EffectDescription _poisonSprayEffect2014;
    private static EffectDescription _poisonSprayEffect2024;

    private static void LoadOneDndCantripPoisonSpray()
    {
        _poisonSprayDescription2014 = SpellDefinitions.PoisonSpray.GuiPresentation.Description;
        _poisonSprayEffect2014 = EffectDescriptionBuilder.Create(SpellDefinitions.PoisonSpray.EffectDescription).Build();

        // an attack roll cantrip is a copy of Fire Bolt with the Poison Spray damage and effects
        _poisonSprayEffect2024 = EffectDescriptionBuilder
            .Create(SpellDefinitions.FireBolt.EffectDescription)
            .SetTargetingData(Side.Enemy, RangeType.RangeHit, 6, TargetType.IndividualsUnique)
            .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypePoison, 1, DieType.D12))
            .SetParticleEffectParameters(SpellDefinitions.PoisonSpray)
            .Build();
    }

    internal static void SwitchOneDndCantripPoisonSpray()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        SpellDefinitions.PoisonSpray.effectDescription = uses2024 ? _poisonSprayEffect2024 : _poisonSprayEffect2014;
        SpellDefinitions.PoisonSpray.GuiPresentation.description =
            uses2024 ? "Spell/&PoisonSpray2024Description" : _poisonSprayDescription2014;
    }

    //
    // Produce Flame: cast as a Bonus Action
    //

    private static string _produceFlameDescription2014;
    private static ActivationTime _produceFlameCastingTime2014;

    private static void LoadOneDndCantripProduceFlame()
    {
        _produceFlameDescription2014 = SpellDefinitions.ProduceFlame.GuiPresentation.Description;
        _produceFlameCastingTime2014 = SpellDefinitions.ProduceFlame.castingTime;
    }

    internal static void SwitchOneDndCantripProduceFlame()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        SpellDefinitions.ProduceFlame.castingTime = uses2024 ? ActivationTime.BonusAction : _produceFlameCastingTime2014;
        SpellDefinitions.ProduceFlame.GuiPresentation.description =
            uses2024 ? "Spell/&ProduceFlame2024Description" : _produceFlameDescription2014;
    }

    //
    // Resistance: choose a damage type, the target reduces the damage of that type it takes by 1d4,
    // once per turn (the 2014 version adds 1d4 to one saving throw)
    //

    private static readonly string[] ResistanceDamageTypes2024 =
    [
        DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeLightning,
        DamageTypeNecrotic, DamageTypePiercing, DamageTypePoison, DamageTypeRadiant, DamageTypeSlashing,
        DamageTypeThunder
    ];

    private static readonly List<SpellDefinition> ResistanceSubSpells2024 = [];
    private static List<EffectForm> _resistanceForms2014;
    private static string _resistanceDescription2014;

    private static void LoadOneDndCantripResistance()
    {
        var resistance = SpellDefinitions.Resistance;

        _resistanceDescription2014 = resistance.GuiPresentation.Description;
        _resistanceForms2014 = [.. resistance.EffectDescription.EffectForms];

        // the reduction is used up for the rest of the creature's turn
        var conditionUsed = ConditionDefinitionBuilder
            .Create("ConditionResistance2024Used")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        foreach (var damageType in ResistanceDamageTypes2024)
        {
            var reduceDamage = FeatureDefinitionReduceDamageBuilder
                .Create($"ReduceDamageResistance2024{damageType}")
                .SetGuiPresentationNoContent(true)
                .SetAlwaysActiveReducedDamage((_, defender) => RollResistanceReduction(defender, conditionUsed),
                    damageType)
                .AddToDB();

            var condition = ConditionDefinitionBuilder
                .Create($"ConditionResistance2024{damageType}")
                .SetGuiPresentation(Category.Condition, ConditionGuided)
                .SetFeatures(reduceDamage)
                .AddToDB();

            var subSpell = SpellDefinitionBuilder
                .Create($"Resistance2024{damageType}")
                .SetGuiPresentation(Category.Spell, resistance.GuiPresentation.SpriteReference)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
                .SetSpellLevel(0)
                .SetCastingTime(ActivationTime.Action)
                .SetMaterialComponent(MaterialComponentType.None)
                .SetVerboseComponent(true)
                .SetSomaticComponent(true)
                .SetRequiresConcentration(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Buff)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                        .SetParticleEffectParameters(resistance)
                        .Build())
                .AddToDB();

            // listed only through the bundle
            subSpell.implemented = false;
            ResistanceSubSpells2024.Add(subSpell);
        }
    }

    private static int RollResistanceReduction(GameLocationCharacter defender, BaseDefinition conditionUsed)
    {
        var rulesetDefender = defender.RulesetCharacter;

        if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
            rulesetDefender.HasConditionOfType(conditionUsed.Name))
        {
            return 0;
        }

        rulesetDefender.InflictCondition(
            conditionUsed.Name,
            DurationType.Round,
            1,
            TurnOccurenceType.EndOfTurn,
            AttributeDefinitions.TagEffect,
            rulesetDefender.guid,
            rulesetDefender.CurrentFaction.Name,
            1,
            conditionUsed.Name,
            0,
            0,
            0);

        return rulesetDefender.RollDie(DieType.D4, RollContext.None, false, AdvantageType.None, out _, out _);
    }

    internal static void SwitchOneDndCantripResistance()
    {
        var resistance = SpellDefinitions.Resistance;

        if (SpellEditionContext.Uses2024)
        {
            resistance.spellsBundle = true;
            resistance.SubspellsList.SetRange(ResistanceSubSpells2024);
            resistance.compactSubspellsTooltip = true;
            resistance.EffectDescription.EffectForms.Clear();
            resistance.GuiPresentation.description = "Spell/&Resistance2024Description";
        }
        else
        {
            resistance.spellsBundle = false;
            resistance.SubspellsList.Clear();
            resistance.EffectDescription.EffectForms.SetRange(_resistanceForms2014);
            resistance.GuiPresentation.description = _resistanceDescription2014;
        }
    }

    //
    // Shocking Grasp: no advantage against metal armor, the target can't make Opportunity Attacks
    // until the start of its next turn (the 2014 version takes away its reactions)
    //

    private static string _shockingGraspDescription2014;
    private static EffectDescription _shockingGraspEffect2014;
    private static EffectDescription _shockingGraspEffect2024;

    private static void LoadOneDndCantripShockingGrasp()
    {
        var shockingGrasp = SpellDefinitions.ShockingGrasp;

        _shockingGraspDescription2014 = shockingGrasp.GuiPresentation.Description;
        _shockingGraspEffect2014 = EffectDescriptionBuilder.Create(shockingGrasp.EffectDescription).Build();

        var conditionNoOpportunityAttacks = ConditionDefinitionBuilder
            .Create("ConditionShockingGrasp2024")
            .SetGuiPresentation(Category.Condition, ConditionShocked)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create("ActionAffinityShockingGrasp2024")
                    .SetGuiPresentationNoContent(true)
                    .SetForbiddenActions(ActionDefinitions.Id.AttackOpportunity)
                    .AddToDB())
            .AddToDB();

        _shockingGraspEffect2024 = EffectDescriptionBuilder
            .Create(shockingGrasp.EffectDescription)
            .SetEffectForms(
                EffectFormBuilder.DamageForm(DamageTypeLightning, 1, DieType.D8),
                EffectFormBuilder.ConditionForm(conditionNoOpportunityAttacks))
            .Build();
        _shockingGraspEffect2024.hitAffinitiesByTargetTag = [];
    }

    internal static void SwitchOneDndCantripShockingGrasp()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        SpellDefinitions.ShockingGrasp.effectDescription =
            uses2024 ? _shockingGraspEffect2024 : _shockingGraspEffect2014;
        SpellDefinitions.ShockingGrasp.GuiPresentation.description =
            uses2024 ? "Spell/&ShockingGrasp2024Description" : _shockingGraspDescription2014;
    }

    //
    // Shillelagh: the weapon die is d8, d10 at level 5, d12 at level 11 and 2d6 at level 17
    // (the 2014 version is always a d8)
    //

    private static string _shillelaghDescription2014;
    private static readonly List<DieTypeByRank> ShillelaghDieTypeByRank2024 = [];

    private static void LoadOneDndCantripShillelagh()
    {
        _shillelaghDescription2014 = SpellDefinitions.Shillelagh.GuiPresentation.Description;

        for (var level = 1; level <= 20; level++)
        {
            // 2d6 at level 17 can't be a single die, a d12 is the closest
            var dieType = level >= 11 ? DieType.D12 : level >= 5 ? DieType.D10 : DieType.D8;

            ShillelaghDieTypeByRank2024.Add(new DieTypeByRank { rank = level, dieType = dieType });
        }
    }

    internal static void SwitchOneDndCantripShillelagh()
    {
        var uses2024 = SpellEditionContext.Uses2024;
        var attackModifier = FeatureDefinitionAttackModifiers.AttackModifierShillelagh;

        attackModifier.damageDieReplacement = uses2024
            ? DamageDieReplacement.DieTypeByRankIfBetterThanNatural
            : DamageDieReplacement.FirstDamageForm;
        attackModifier.dieTypeByRankTable = uses2024 ? ShillelaghDieTypeByRank2024 : [];
        SpellDefinitions.Shillelagh.GuiPresentation.description =
            uses2024 ? "Spell/&Shillelagh2024Description" : _shillelaghDescription2014;
    }
}
