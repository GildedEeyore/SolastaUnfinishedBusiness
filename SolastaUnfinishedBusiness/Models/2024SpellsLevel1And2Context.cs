using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterFamilyDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the level 1 and 2 spells, switched by SpellEditionContext.
public static partial class Tabletop2024Context
{
    private static void LoadOneDndLevel1And2Spells()
    {
        LoadOneDndSpellSleep();
        LoadOneDndSpellShiningSmite();
        LoadOneDndSpellSpiritualWeapon();
        LoadOneDndSpellChromaticOrb();
    }

    // level 1 and 2 spells swapped by the spell edition mode
    private static void SwitchSpellEditionLevel1And2()
    {
        SwitchOneDndSpellChromaticOrb();
        SwitchOneDndSpellShiningSmite();
        SwitchOneDndSpellSleep();
        SwitchOneDndSpellSpiritualWeapon();
    }

    //
    // Spiritual Weapon: requires Concentration
    //

    private static bool _spiritualWeaponConcentration2014;

    private static void LoadOneDndSpellSpiritualWeapon()
    {
        _spiritualWeaponConcentration2014 = SpellDefinitions.SpiritualWeapon.requiresConcentration;
    }

    internal static void SwitchOneDndSpellSpiritualWeapon()
    {
        SpellDefinitions.SpiritualWeapon.requiresConcentration =
            SpellEditionContext.Uses2024 || _spiritualWeaponConcentration2014;
    }

    //
    // Shining Smite: the 2024 name and school of Branding Smite (the definition is kept so known spells stay valid)
    //

    private static string _brandingSmiteTitle2014;
    private static string _brandingSmiteDescription2014;
    private static string _brandingSmiteSchool2014;

    private static void LoadOneDndSpellShiningSmite()
    {
        _brandingSmiteTitle2014 = SpellDefinitions.BrandingSmite.GuiPresentation.Title;
        _brandingSmiteDescription2014 = SpellDefinitions.BrandingSmite.GuiPresentation.Description;
        _brandingSmiteSchool2014 = SpellDefinitions.BrandingSmite.schoolOfMagic;
    }

    internal static void SwitchOneDndSpellShiningSmite()
    {
        var uses2024 = SpellEditionContext.Uses2024;
        var spell = SpellDefinitions.BrandingSmite;

        spell.GuiPresentation.title = uses2024 ? "Spell/&ShiningSmiteTitle" : _brandingSmiteTitle2014;
        spell.GuiPresentation.description = uses2024 ? "Spell/&ShiningSmiteDescription" : _brandingSmiteDescription2014;
        spell.schoolOfMagic = uses2024 ? SchoolTransmutation : _brandingSmiteSchool2014;
    }

    //
    // Chromatic Orb: 90 feet
    //

    private static List<(EffectDescription Effect, int Range2014)> _chromaticOrbRanges;

    private static void LoadOneDndSpellChromaticOrb()
    {
        _chromaticOrbRanges = [];
    }

    internal static void SwitchOneDndSpellChromaticOrb()
    {
        var orb = SpellsContext.ChromaticOrb;

        // the ranges are read once, from the 2014 definition
        if (_chromaticOrbRanges.Count == 0)
        {
            _chromaticOrbRanges.Add((orb.EffectDescription, orb.EffectDescription.RangeParameter));
            _chromaticOrbRanges.AddRange(orb.SubspellsList.Select(x => (x.EffectDescription, x.EffectDescription.RangeParameter)));
        }

        foreach (var (effect, range2014) in _chromaticOrbRanges)
        {
            effect.rangeParameter = SpellEditionContext.Uses2024 ? 18 : range2014;
        }
    }

    //
    // Sleep: concentration, 60 feet, 5-foot-radius Sphere. A creature that fails a Wisdom saving throw is Incapacitated
    // until the end of its next turn, then repeats the save and falls Unconscious on a failure.
    //

    private const string ConditionSleepName = "ConditionSleep2024Drowsy";

    private static string _sleepDescription2014;
    private static EffectDescription _sleepEffect2014;
    private static EffectDescription _sleepEffect2024;

    private static void LoadOneDndSpellSleep()
    {
        var sleep = SpellDefinitions.Sleep;

        _sleepDescription2014 = sleep.GuiPresentation.Description;
        _sleepEffect2014 = EffectDescriptionBuilder.Create(sleep.EffectDescription).Build();

        var conditionDrowsy = ConditionDefinitionBuilder
            .Create(ConditionSleepName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionIncapacitated)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetSpecialInterruptions(ConditionInterruption.Damaged)
            .SetFeatures(ConditionDefinitions.ConditionIncapacitated.Features.ToArray())
            .AddToDB();

        conditionDrowsy.AddCustomSubFeatures(new OnConditionAddedOrRemovedSleep());

        _sleepEffect2024 = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Sphere, 1)
            .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                EffectDifficultyClassComputation.SpellCastingFeature)
            // creatures that don't sleep or are immune to Exhaustion succeed automatically
            .AddImmuneCreatureFamilies(Undead, Construct)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetConditionForm(conditionDrowsy, ConditionForm.ConditionOperation.Add)
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .Build())
            .SetParticleEffectParameters(sleep)
            .Build();
    }

    internal static void SwitchOneDndSpellSleep()
    {
        var uses2024 = SpellEditionContext.Uses2024;
        var sleep = SpellDefinitions.Sleep;

        sleep.requiresConcentration = uses2024;
        sleep.effectDescription = uses2024 ? _sleepEffect2024 : _sleepEffect2014;
        sleep.GuiPresentation.description = uses2024 ? "Spell/&Sleep2024Description" : _sleepDescription2014;
    }

    private sealed class OnConditionAddedOrRemovedSleep : IOnConditionAddedOrRemoved
    {
        // the hit points when the spell took hold, to tell damage from the end of the turn
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            rulesetCondition.Amount = target.CurrentHitPoints;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // the spell ends on a target that took damage, and it needs a second save only while its turn ends
            if (target is not { IsDeadOrDyingOrUnconscious: false } ||
                target.CurrentHitPoints < rulesetCondition.Amount)
            {
                return;
            }

            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);
            var saveDc = rulesetCaster?.SpellRepertoires
                .Where(x => x.HasKnowledgeOfSpell(SpellDefinitions.Sleep))
                .Select(x => x.SaveDC)
                .DefaultIfEmpty(13)
                .Max() ?? 13;
            var wisdomModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                target.TryGetAttributeValue(AttributeDefinitions.Wisdom));

            target.RollSavingThrow(
                0,
                AttributeDefinitions.Wisdom,
                null,
                target.actionModifier.savingThrowModifierTrends,
                target.actionModifier.savingThrowAdvantageTrends,
                wisdomModifier,
                saveDc,
                true,
                out var outcome,
                out _);

            if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                return;
            }

            target.InflictCondition(
                ConditionDefinitions.ConditionMagicallyAsleep.Name,
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCondition.SourceGuid,
                target.CurrentFaction.Name,
                1,
                ConditionDefinitions.ConditionMagicallyAsleep.Name,
                0,
                0,
                0);
        }
    }
}
