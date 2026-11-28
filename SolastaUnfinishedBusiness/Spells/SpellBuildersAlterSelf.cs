using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Alter Self

    internal const string AlterSelfName = "AlterSelf";

    private static SpellDefinition _alterSelf;

    // the Transmuter's Wondrous Alteration enhances each option while this feature is present
    internal static FeatureDefinition FeatureAlterSelfWondrousAlteration { get; private set; }

    internal static SpellDefinition AlterSelf => _alterSelf ??= BuildAlterSelf();

    private static SpellDefinition BuildAlterSelf()
    {
        const string NAME = AlterSelfName;

        var sprite = Sprites.GetSprite(NAME, Resources.AlterSelf, 128);

        FeatureAlterSelfWondrousAlteration = FeatureDefinitionBuilder
            .Create($"Feature{NAME}WondrousAlteration")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        // Aquatic Adaptation

        var conditionAquaticAdaptation = ConditionDefinitionBuilder
            .Create($"Condition{NAME}AquaticAdaptation")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        // Change Appearance

        var conditionChangeAppearanceEnhanced = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ChangeAppearanceEnhanced")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create($"AbilityCheckAffinity{NAME}ChangeAppearanceEnhanced")
                    .SetGuiPresentation($"Condition{NAME}ChangeAppearance", Category.Condition)
                    .BuildAndSetAffinityGroups(
                        CharacterAbilityCheckAffinity.Advantage,
                        abilityProficiencyPairs: (AttributeDefinitions.Charisma, SkillDefinitions.Deception))
                    .AddToDB())
            .AddToDB();

        var conditionChangeAppearance = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ChangeAppearance")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        conditionChangeAppearance.AddCustomSubFeatures(
            new OnConditionAddedOrRemovedAlterSelf(conditionChangeAppearanceEnhanced));

        // Natural Weapons

        var conditionNaturalWeaponsEnhanced = ConditionDefinitionBuilder
            .Create($"Condition{NAME}NaturalWeaponsEnhanced")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                FeatureDefinitionMagicAffinityBuilder
                    .Create($"MagicAffinity{NAME}NaturalWeaponsEnhanced")
                    .SetGuiPresentation($"Condition{NAME}NaturalWeapons", Category.Condition)
                    .SetConcentrationModifiers(ConcentrationAffinity.Advantage)
                    .AddToDB())
            .AddToDB();

        var conditionNaturalWeapons = ConditionDefinitionBuilder
            .Create($"Condition{NAME}NaturalWeapons")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBullsStrength)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        conditionNaturalWeapons.AddCustomSubFeatures(
            new OnConditionAddedOrRemovedAlterSelf(conditionNaturalWeaponsEnhanced),
            new ModifyWeaponAttackModeNaturalWeapons(),
            new CanUseAttribute(
                CanUseAttribute.SpellCastingAbilityTag, (mode, _, _) => ValidatorsWeapon.IsUnarmed(mode)));

        var subSpells = new[]
            {
                ("AquaticAdaptation", conditionAquaticAdaptation),
                ("ChangeAppearance", conditionChangeAppearance),
                ("NaturalWeapons", conditionNaturalWeapons)
            }
            .Select(x => SpellDefinitionBuilder
                .Create($"{NAME}{x.Item1}")
                .SetGuiPresentation(Category.Spell, sprite)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
                .SetSpellLevel(2)
                .SetCastingTime(ActivationTime.Action)
                .SetSomaticComponent(true)
                .SetVerboseComponent(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Buff)
                .SetRequiresConcentration(true)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Hour, 1)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(x.Item2))
                        .SetParticleEffectParameters(Stoneskin)
                        .Build())
                .AddToDB())
            .ToArray();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                // UI Only
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .SetSubSpells(subSpells)
            .AddToDB();
    }

    // adds the Wondrous Alteration benefit of an option while the option lasts
    private sealed class OnConditionAddedOrRemovedAlterSelf(ConditionDefinition conditionEnhanced)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            if (!target.HasAnyFeature(FeatureAlterSelfWondrousAlteration))
            {
                return;
            }

            target.InflictCondition(
                conditionEnhanced.Name,
                DurationType.Permanent,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                target.Guid,
                target.CurrentFaction.Name,
                1,
                conditionEnhanced.Name,
                0,
                0,
                0);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.RemoveAllConditionsOfCategoryAndType(AttributeDefinitions.TagEffect, conditionEnhanced.Name);
        }
    }

    // unarmed strikes deal 1d6 slashing damage (2d6 with Wondrous Alteration)
    private sealed class ModifyWeaponAttackModeNaturalWeapons : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (!ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null)
            {
                return;
            }

            var diceNumber = character.HasAnyFeature(FeatureAlterSelfWondrousAlteration) ? 2 : 1;

            if (damage.DieType < DieType.D6 || damage.DiceNumber < diceNumber)
            {
                damage.DieType = DieType.D6;
                damage.DiceNumber = diceNumber;
            }

            damage.DamageType = DamageTypeSlashing;
        }
    }

    #endregion
}
