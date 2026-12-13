using System.Collections;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Druid circle features
internal static class SubclassEditionDruid
{
    private static readonly ValidatorsValidatePowerUse WildShaped =
        new(ValidatorsCharacter.HasAnyOfConditions(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name));

    //
    // Moon: Circle Forms (2024): Temporary Hit Points equal to three times your Druid level when you assume a Wild
    // Shape form. The Armor Class and Challenge Rating parts are not supported
    //

    internal static FeatureDefinition BuildCircleForms()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureCircleOfTheNightCircleForms2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CircleFormsTemporaryHitPoints())
            .AddToDB();
    }

    internal sealed class CircleFormsTemporaryHitPoints : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition power)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var levels = rulesetCharacter?.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") ?? 0;

            if (levels == 0 || !SubclassEditionContext.Uses2024)
            {
                yield break;
            }

            rulesetCharacter.ReceiveTemporaryHitPoints(
                levels * 3, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetCharacter.Guid);
        }
    }

    //
    // Moon: Moonlight Step (2024): Bonus Action teleport up to 30 feet and Advantage on the next attack roll, Wisdom
    // modifier uses per long rest (restoring uses with spell slots is not supported)
    //

    internal static FeatureDefinitionPower BuildMoonlightStep()
    {
        var conditionAdvantage = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightMoonlightStep")
            .SetGuiPresentation("PowerCircleOfTheNightMoonlightStep", Category.Feature,
                ConditionDefinitions.ConditionTrueStrike)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create("CombatAffinityCircleOfTheNightMoonlightStep")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Advantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.Attacks)
            .AddToDB();

        var effect = EffectDescriptionBuilder.Create(SpellDefinitions.MistyStep).Build();

        effect.EffectForms.Add(EffectFormBuilder.ConditionForm(
            conditionAdvantage, ConditionForm.ConditionOperation.Add, true, true));

        return FeatureDefinitionPowerBuilder
            .Create("PowerCircleOfTheNightMoonlightStep")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(effect)
            .AddToDB();
    }

    //
    // Moon: Lunar Form (2024): once per turn, 2d10 extra Radiant damage with a Wild Shape form's attack
    //

    internal static FeatureDefinition BuildLunarForm()
    {
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create("AdditionalDamageCircleOfTheNightLunarForm")
            .SetGuiPresentation("FeatureCircleOfTheNightLunarForm2024", Category.Feature)
            .SetNotificationTag("LunarForm")
            .SetDamageDice(DieType.D10, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetAttackOnly()
            .AddToDB();

        additionalDamage.AddCustomSubFeatures(
            new ValidateDefinitionApplication(
                ValidatorsCharacter.HasAnyOfConditions(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name)));

        return FeatureDefinitionBuilder
            .Create("FeatureCircleOfTheNightLunarForm2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(additionalDamage)
            .AddToDB();
    }

    internal static FeatureDefinition NatureWard2024 { get; } = FeatureDefinitionFeatureSetBuilder
        .Create("FeatureSetCircleLandNaturesWard2024")
        .SetGuiPresentation(Category.Feature)
        .AddFeatureSet(FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity)
        .AddToDB();
}
