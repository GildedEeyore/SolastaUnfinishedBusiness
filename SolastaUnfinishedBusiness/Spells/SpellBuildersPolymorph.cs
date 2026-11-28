using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Polymorph

    internal const string PolymorphName = "Polymorph";

    private static SpellDefinition _polymorph;

    internal static SpellDefinition Polymorph => _polymorph ??= BuildPolymorph();

    private static SpellDefinition BuildPolymorph()
    {
        const string NAME = PolymorphName;

        // the Beasts in the game, from lowest to highest Challenge Rating
        var shapes = new[]
            {
                "Poisonous_Snake", // 1/8
                "WildShapeWolf", // 1/4
                "WildShapeBadlandsSpider", // 1/2
                "WildshapeBlackBear", // 1/2
                "Giant_Crow", // 1
                "WildshapeDirewolf", // 1
                "WildShapeBrownBear", // 1
                "WildShapeGiant_Eagle", // 1
                "Giant_Beetle", // 2
                "WildshapeDeepSpider", // 2
                "WildshapeTiger_Drake", // 2
                "WildShapeApe", // 3
                "BadlandsBear", // 4
                "WildShapeTundraTiger", // 4
                "Polar_Bear", // 5
                "Giant_Ape" // 7
            }
            .Select(x => new ShapeOptionDescription
            {
                requiredLevel = 1, substituteMonster = DatabaseHelper.GetDefinition<MonsterDefinition>(x)
            })
            .ToList();

        // a child of the vanilla substitute form so the form ends like any other substitute, but without the
        // Wild Shape revert action as the target can't end the spell
        var conditionPolymorphed = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ed")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBullsStrength)
            .SetParentCondition(DatabaseHelper.GetDefinition<ConditionDefinition>(ConditionSubstituteForm))
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures(
                DatabaseHelper.GetDefinition<FeatureDefinitionActionAffinity>("ActionAffinitySubstituteForm"))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Polymorph, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetParticleEffectParameters(PowerDruidWildShape)
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(true, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetShapeChangeForm(
                                ShapeChangeForm.Type.FreeListSelection, false, conditionPolymorphed, shapes)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(new FilterTargetingCharacterPolymorph())
            .AddToDB();
    }

    // the chosen Beast's Challenge Rating can't exceed the target's Challenge Rating or level
    private sealed class FilterTargetingCharacterPolymorph : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var rulesetTarget = target.RulesetCharacter;

            if (rulesetTarget == null)
            {
                return false;
            }

            if (rulesetTarget.IsSubstitute)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&FailureFlagPolymorphAlreadyShapeChanged");

                return false;
            }

            var beast = __instance.ActionParams?.TargetSubstitute;

            if (!beast)
            {
                return true;
            }

            var maxChallengeRating = rulesetTarget is RulesetCharacterMonster rulesetMonster
                ? rulesetMonster.MonsterDefinition.ChallengeRating
                : rulesetTarget.TryGetAttributeValue(AttributeDefinitions.CharacterLevel);

            if (beast.ChallengeRating <= maxChallengeRating)
            {
                return true;
            }

            __instance.actionModifier.FailureFlags.Add("Failure/&FailureFlagPolymorphChallengeRatingTooHigh");

            return false;
        }
    }

    #endregion
}
