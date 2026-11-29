using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using UnityEngine.AddressableAssets;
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

        // the Beasts in the game, from lowest to highest Challenge Rating, split in groups of 4 as the game's
        // form selection list runs off the screen with more entries: each group is a sub spell of Polymorph
        var shapeGroups = new (string suffix, string[] shapes)[]
        {
            ("CrLow", ["Poisonous_Snake", "WildShapeWolf", "WildShapeBadlandsSpider", "WildshapeBlackBear"]), // 1/8 - 1/2
            ("Cr1", ["Giant_Crow", "WildshapeDirewolf", "WildShapeBrownBear", "WildShapeGiant_Eagle"]), // 1
            ("Cr2To3", ["Giant_Beetle", "WildshapeDeepSpider", "WildshapeTiger_Drake", "WildShapeApe"]), // 2 - 3
            ("Cr4Up", ["BadlandsBear", "WildShapeTundraTiger", "Polar_Bear", "Giant_Ape"]) // 4 - 7
        };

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

        var sprite = Sprites.GetSprite(NAME, Resources.Polymorph, 128);
        var filter = new FilterTargetingCharacterPolymorph();
        var subSpells = new List<SpellDefinition>();

        foreach (var (suffix, shapeNames) in shapeGroups)
        {
            var shapes = shapeNames
                .Select(x => new ShapeOptionDescription
                {
                    requiredLevel = 1, substituteMonster = DatabaseHelper.GetDefinition<MonsterDefinition>(x)
                })
                .ToList();

            subSpells.Add(
                BuildPolymorphSpell($"{NAME}{suffix}", sprite, filter,
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.Negates)
                        .SetShapeChangeForm(
                            ShapeChangeForm.Type.FreeListSelection, false, conditionPolymorphed, shapes)
                        .Build()));
        }

        return BuildPolymorphSpell(NAME, sprite, filter, null, [.. subSpells]);
    }

    private static SpellDefinition BuildPolymorphSpell(
        string name,
        AssetReferenceSprite sprite,
        FilterTargetingCharacterPolymorph filter,
        EffectForm effectForm,
        params SpellDefinition[] subSpells)
    {
        var effectDescription = EffectDescriptionBuilder
            .Create()
            .SetParticleEffectParameters(PowerDruidWildShape)
            .SetDurationData(DurationType.Hour, 1)
            .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
            .SetSavingThrowData(true, AttributeDefinitions.Wisdom, false,
                EffectDifficultyClassComputation.SpellCastingFeature);

        if (effectForm != null)
        {
            effectDescription.SetEffectForms(effectForm);
        }

        var builder = SpellDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(effectDescription.Build())
            .AddCustomSubFeatures(filter);

        if (subSpells.Length > 0)
        {
            builder.SetSubSpells(subSpells);
        }

        return builder.AddToDB();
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
