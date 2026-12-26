using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using static RuleDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

internal static class RageHelpers
{
    // a hidden power that, whenever the Rage starts, applies a hidden condition carrying the given features until the
    // Rage ends. It is how subclass features that only work while raging are granted
    internal static FeatureDefinitionPower WhileRaging(string name, params FeatureDefinition[] features)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{name}Raging")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.RageStop)
            .SetFeatures(features)
            .AddToDB();

        return FeatureDefinitionPowerBuilder
            .Create($"Power{name}RageStart")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.OnRageStartAutomatic)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();
    }

    internal static int RageDamage(RulesetCharacter character)
    {
        return character.TryGetAttributeValue(AttributeDefinitions.RageDamage);
    }

    internal static int BarbarianLevel(RulesetCharacter character)
    {
        return character.GetClassLevel(SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions.Barbarian);
    }
}
