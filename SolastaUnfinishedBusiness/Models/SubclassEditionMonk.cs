using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Warrior of the Open Hand and Thief features that the 2014 versions don't have
//
// Deviations: Fleet Step is granted after a bonus action power or spell (not after a bonus attack) and allows a
// second Bonus Action power, Wholeness of Body uses its own recharge text, and the Thief's Use Magic Device only
// raises the attunement limit (item charges and spell scrolls have no support in the game).
internal static class SubclassEditionMonk
{
    private const string OpenHandName = "TraditionOpenHand";

    //
    // Open Hand Technique: Addle (the target can't make Opportunity Attacks) replaces Dazzle
    //

    internal static FeatureDefinition BuildOpenHandTechnique(FeatureDefinitionFeatureSet original)
    {
        var dazzle = original.FeatureSet.FirstOrDefault(x => x.Name.Contains("Dazzle")) as FeatureDefinitionPower;

        if (!dazzle)
        {
            Main.Error("SubclassEdition: Open Hand Technique has no Dazzle power.");

            return original;
        }

        var addled = ConditionDefinitionBuilder
            .Create($"Condition{OpenHandName}Addled")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{OpenHandName}Addled")
                    .SetGuiPresentation($"Condition{OpenHandName}Addled", Category.Condition, Gui.NoLocalization)
                    .SetForbiddenActions(ActionDefinitions.Id.AttackOpportunity)
                    .AddToDB())
            .AddToDB();

        var addle = FeatureDefinitionPowerBuilder
            .Create(dazzle, $"Power{OpenHandName}OpenHandTechniqueAddle")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        foreach (var form in addle.EffectDescription.EffectForms
                     .Where(x => x.FormType == EffectForm.EffectFormType.Condition))
        {
            form.ConditionForm.ConditionDefinition = addled;
        }

        var features = original.FeatureSet.Select(x => x == dazzle ? addle : x).ToArray();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{OpenHandName}OpenHandTechnique2024")
            .SetGuiPresentation(Category.Feature)
            .SetMode(original.Mode)
            .AddFeatureSet(features)
            .AddToDB();
    }

    //
    // Wholeness of Body: a Bonus Action, the Martial Arts die plus the Wisdom modifier, Wisdom modifier uses
    //

    internal static FeatureDefinition BuildWholenessOfBody()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{OpenHandName}WholenessOfBody2024")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D6, 1, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new ModifyEffectDescriptionWholenessOfBody(power));

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{OpenHandName}WholenessOfBody2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionWholenessOfBody(FeatureDefinitionPower power) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var wisdom = character.TryGetAttributeValue(AttributeDefinitions.Wisdom);
            var modifier = AttributeDefinitions.ComputeAbilityScoreModifier(wisdom);

            foreach (var form in effectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Healing))
            {
                form.HealingForm.DieType = character.GetMonkDieType();
                form.HealingForm.DiceNumber = 1;
                form.HealingForm.BonusHealing = System.Math.Max(1, modifier);
            }

            return effectDescription;
        }
    }

    //
    // Fleet Step: after a Bonus Action other than Step of the Wind you can take another Bonus Action power,
    // meant for Step of the Wind
    //

    internal static FeatureDefinition BuildFleetStep()
    {
        var additionalAction = FeatureDefinitionAdditionalActionBuilder
            .Create($"AdditionalAction{OpenHandName}FleetStep")
            .SetGuiPresentationNoContent(true)
            .SetActionType(ActionDefinitions.ActionType.Bonus)
            .SetRestrictedActions(ActionDefinitions.Id.PowerBonus)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{OpenHandName}FleetStep")
            .SetGuiPresentation($"Feature{OpenHandName}FleetStep", Category.Feature, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .SetFeatures(additionalAction)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{OpenHandName}FleetStep")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeFleetStep(condition));

        return feature;
    }

    private sealed class MagicEffectFinishedByMeFleetStep(ConditionDefinition condition) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCharacter = attacker.RulesetCharacter;
            var sourceName = action.ActionParams.RulesetEffect?.SourceDefinition?.Name ?? string.Empty;

            if (Gui.Battle == null ||
                action.ActionType != ActionDefinitions.ActionType.Bonus ||
                sourceName.Contains("StepOfTheWind") ||
                rulesetCharacter.HasConditionOfType(condition.Name))
            {
                yield break;
            }

            rulesetCharacter.InflictCondition(
                condition.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    //
    // Quivering Palm: 4 Focus Points and 10d12 Force damage (3 Ki points and 10d10 Necrotic in 2014)
    //

    internal static void ApplyQuiveringPalm(bool is2024)
    {
        var power = SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerTraditionOpenHandQuiveringPalm");
        var damage = SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerTraditionOpenHandQuiveringPalmDamage");

        if (power)
        {
            power.costPerUse = is2024 ? 4 : 3;
            power.fixedUsesPerRecharge = is2024 ? 4 : 3;

            SubclassEditionInventor.SwapDescription(
                SubclassEditionInventor.Find<FeatureDefinitionFeatureSet>("FeatureSetTraditionOpenHandQuiveringPalm"),
                is2024);
        }

        if (!damage)
        {
            return;
        }

        foreach (var form in damage.EffectDescription.EffectForms
                     .Where(x => x.FormType == EffectForm.EffectFormType.Damage))
        {
            form.DamageForm.DieType = is2024 ? DieType.D12 : DieType.D10;
            form.DamageForm.DamageType = is2024 ? DamageTypeForce : DamageTypeNecrotic;
        }
    }

    //
    // Thief: Use Magic Device
    //

    internal static FeatureDefinition BuildUseMagicDevice()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureRoguishThiefUseMagicDevice")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyAttunementLimit(1))
            .AddToDB();
    }
}
