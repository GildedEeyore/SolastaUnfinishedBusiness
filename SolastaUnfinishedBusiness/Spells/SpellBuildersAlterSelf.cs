using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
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

    // one entry per option: the option name and the condition it applies
    private static readonly List<(string, ConditionDefinition)> AlterSelfOptions = [];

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

        // a Magic action replaces the current option with a different one while the spell lasts

        var powerChangeOption = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}ChangeOption")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        // Aquatic Adaptation

        var conditionAquaticAdaptation = BuildAlterSelfCondition(
            "AquaticAdaptation", ConditionDefinitions.ConditionBlessed, powerChangeOption);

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

        var conditionChangeAppearance = BuildAlterSelfCondition(
            "ChangeAppearance", ConditionDefinitions.ConditionBlessed, powerChangeOption);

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
                    .SetGuiPresentation($"Feature{NAME}NaturalWeaponsEnhanced", Category.Feature)
                    .SetConcentrationModifiers(ConcentrationAffinity.Advantage)
                    .AddToDB())
            .AddToDB();

        var naturalWeapons = new[]
            {
                ("NaturalWeaponsClaws", DamageTypeSlashing),
                ("NaturalWeaponsFangs", DamageTypePiercing),
                ("NaturalWeaponsHooves", DamageTypeBludgeoning)
            }
            .Select(x =>
            {
                var condition = BuildAlterSelfCondition(
                    x.Item1, ConditionDefinitions.ConditionBullsStrength, powerChangeOption);

                condition.AddCustomSubFeatures(
                    new OnConditionAddedOrRemovedAlterSelf(conditionNaturalWeaponsEnhanced),
                    new ModifyWeaponAttackModeNaturalWeapons(x.Item2));

                return (x.Item1, condition);
            })
            .ToArray();

        AlterSelfOptions.Add(("AquaticAdaptation", conditionAquaticAdaptation));
        AlterSelfOptions.Add(("ChangeAppearance", conditionChangeAppearance));
        AlterSelfOptions.AddRange(naturalWeapons);

        // one hidden sub power per option to swap to it

        var changeOptionPowers = AlterSelfOptions
            .Select(x =>
            {
                var power = FeatureDefinitionPowerSharedPoolBuilder
                    .Create($"Power{NAME}ChangeOption{x.Item1}")
                    .SetGuiPresentation($"Spell/&{NAME}{x.Item1}Title", $"Spell/&{NAME}{x.Item1}Description")
                    .SetSharedPool(ActivationTime.NoCost, powerChangeOption)
                    .SetEffectDescription(
                        EffectDescriptionBuilder
                            .Create()
                            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                            .SetParticleEffectParameters(Stoneskin)
                            .Build())
                    .AddToDB();

                power.GuiPresentation.hidden = true;
                power.AddCustomSubFeatures(new CustomBehaviorAlterSelfChangeOption(x.Item2));

                return power;
            })
            .ToArray();

        PowerBundle.RegisterPowerBundle(powerChangeOption, false, changeOptionPowers);

        foreach (var (_, condition) in AlterSelfOptions)
        {
            condition.Features.AddRange(changeOptionPowers);
        }

        var subSpells = AlterSelfOptions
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

    private static ConditionDefinition BuildAlterSelfCondition(
        string option, ConditionDefinition reference, FeatureDefinitionPower powerChangeOption)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{AlterSelfName}{option}")
            .SetGuiPresentation(Category.Condition, reference)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(powerChangeOption)
            .AddToDB();

        condition.AddCustomSubFeatures(AddUsablePowersFromCondition.Marker);

        return condition;
    }

    private static List<RulesetCondition> GetAlterSelfConditions(RulesetCharacter character)
    {
        return character.ConditionsByCategory
            .SelectMany(x => x.Value)
            .Where(x => x.SourceGuid == character.Guid &&
                        AlterSelfOptions.Any(y => y.Item2 == x.ConditionDefinition))
            .ToList();
    }

    // replaces the current option with a different one and keeps it tied to the spell's concentration
    private sealed class CustomBehaviorAlterSelfChangeOption(ConditionDefinition condition)
        : IValidatePowerUse, IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var concentratedSpell = rulesetCharacter.ConcentratedSpell;

            if (concentratedSpell == null ||
                !concentratedSpell.SpellDefinition.Name.StartsWith(AlterSelfName))
            {
                yield break;
            }

            var oldConditions = GetAlterSelfConditions(rulesetCharacter);

            if (oldConditions.Any(x => x.ConditionDefinition == condition))
            {
                yield break;
            }

            var newCondition = rulesetCharacter.InflictCondition(
                condition.Name,
                DurationType.Round,
                concentratedSpell.RemainingRounds,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.Guid,
                rulesetCharacter.CurrentFaction.Name,
                concentratedSpell.EffectLevel,
                condition.Name,
                0,
                0,
                0);

            concentratedSpell.TrackCondition(
                rulesetCharacter, rulesetCharacter.Guid, rulesetCharacter, rulesetCharacter.Guid,
                newCondition, AttributeDefinitions.TagEffect);

            // remove the old option only after the new one is tracked so the spell keeps a tracked condition
            foreach (var oldCondition in oldConditions)
            {
                rulesetCharacter.RemoveCondition(oldCondition);
            }
        }

        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower power)
        {
            // only offer the options that aren't already active
            return GetAlterSelfConditions(character).Count > 0 &&
                   !character.HasConditionOfType(condition.Name);
        }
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

            // swapping between two natural weapons keeps a single enhanced condition
            target.RemoveAllConditionsOfCategoryAndType(AttributeDefinitions.TagEffect, conditionEnhanced.Name);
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
            // keep the enhancement if another option that shares it is still active
            if (GetAlterSelfConditions(target).Any(x =>
                    x != rulesetCondition &&
                    x.ConditionDefinition.GetFirstSubFeatureOfType<OnConditionAddedOrRemovedAlterSelf>()
                        ?.ConditionEnhanced == conditionEnhanced))
            {
                return;
            }

            target.RemoveAllConditionsOfCategoryAndType(AttributeDefinitions.TagEffect, conditionEnhanced.Name);
        }

        private ConditionDefinition ConditionEnhanced => conditionEnhanced;
    }

    // unarmed strikes deal 1d6 damage of the chosen type (2d6 with Wondrous Alteration) and use the
    // spellcasting ability modifier rather than Strength
    private sealed class ModifyWeaponAttackModeNaturalWeapons(string damageType) : IModifyWeaponAttackMode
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

            damage.DamageType = damageType;

            if (attackMode.AbilityScore != AttributeDefinitions.Strength ||
                !CanUseAttribute.GetBestSpellCastingAbility(character, out var ability))
            {
                return;
            }

            CanUseAttribute.ChangeAttackModeAttributeIfBetter(
                character, attackMode, attackMode.AbilityScore, ability, canAddAbilityDamageBonus, false);
        }
    }

    #endregion
}
