using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

// Beast Master (2024 Player's Handbook), Ranger subclass. The companion is built with the Wild Master companion
[UsedImplicitly]
public sealed class RangerBeastMaster : AbstractSubclass
{
    private const string Name = "RangerBeastMaster";

    public RangerBeastMaster()
    {
        // LEVEL 03

        // Primal Companion (Tier 2: Beast of the Land is the bear or the wolf, Beast of the Sky is the eagle;
        // there is no Beast of the Sea)

        var featureSetPrimalCompanion = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PrimalCompanion")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(RangerWildMaster.FeatureSetBeastCompanion)
            .AddToDB();

        // LEVEL 07

        // Exceptional Training (Tier 2: Dash and Disengage)

        // the Force damage option is a toggle power that makes the companion's attacks deal Force damage

        var conditionForceStrikes = ConditionDefinitionBuilder
            .Create($"Condition{Name}ForceStrikes")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDivineFavor)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionBuilder
                    .Create($"Feature{Name}ForceStrikesEffect")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new ModifyWeaponAttackModeForce())
                    .AddToDB())
            .AddToDB();

        var powerForceStrikes = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ForceStrikes")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MagicWeapon)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c => FindCompanion(c) != null),
                new PowerOrSpellFinishedByMeForceStrikes(conditionForceStrikes))
            .AddToDB();

        var featureSetExceptionalTraining = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ExceptionalTraining")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(RangerWildMaster.FeatureSetAdvancedTraining, powerForceStrikes)
            .AddToDB();

        // LEVEL 11

        // Bestial Fury: the companion attacks twice from this level, and deals extra Force damage once per turn to a
        // creature under your Hunter's Mark

        var additionalDamageBestialFury = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}BestialFury")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag("BestialFury")
            .SetDamageDice(DieType.D6, 1)
            .SetSpecificDamageType(DamageTypeForce)
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetTargetCondition(ConditionDefinitions.ConditionMarkedByHunter,
                AdditionalDamageTriggerCondition.TargetHasCondition)
            .AddToDB();

        var summoningAffinityBestialFury = FeatureDefinitionSummoningAffinityBuilder
            .Create($"SummoningAffinity{Name}BestialFury")
            .SetGuiPresentation(Category.Feature)
            .SetRequiredMonsterTag(RangerWildMaster.CompanionTag)
            .SetAddedConditions(
                ConditionDefinitionBuilder
                    .Create($"Condition{Name}BestialFury")
                    .SetGuiPresentationNoContent(true)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetFeatures(additionalDamageBestialFury)
                    .AddToDB())
            .AddToDB();

        // LEVEL 15

        // Share Spells (Tier 2: the conditions of the spell are applied to the companion)

        var featureShareSpells = FeatureDefinitionBuilder
            .Create($"Feature{Name}ShareSpells")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeShareSpells())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RangerBeastMaster, 256))
            .AddFeaturesAtLevel(3, featureSetPrimalCompanion)
            .AddFeaturesAtLevel(7, featureSetExceptionalTraining)
            .AddFeaturesAtLevel(11, summoningAffinityBestialFury)
            .AddFeaturesAtLevel(15, featureShareSpells)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Ranger;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRangerArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static GameLocationCharacter FindCompanion(RulesetCharacter ranger)
    {
        var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();

        return locationCharacterService.PartyCharacters
            .Union(locationCharacterService.GuestCharacters)
            .FirstOrDefault(x =>
                x.RulesetCharacter is RulesetCharacterMonster
                {
                    IsDeadOrDyingOrUnconscious: false, MonsterDefinition: { } monster
                } &&
                monster.CreatureTags.Contains(RangerWildMaster.CompanionTag) &&
                x.RulesetCharacter.GetMySummoner()?.Guid == ranger.Guid);
    }

    // turns the Force damage of the companion on and off
    private sealed class PowerOrSpellFinishedByMeForceStrikes(ConditionDefinition condition)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetRanger = action.ActingCharacter.RulesetCharacter;
            var companion = FindCompanion(rulesetRanger)?.RulesetCharacter;

            if (companion == null)
            {
                yield break;
            }

            if (companion.HasConditionOfType(condition.Name))
            {
                companion.RemoveAllConditionsOfType(condition.Name);

                yield break;
            }

            companion.InflictCondition(
                condition.Name,
                DurationType.Permanent,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetRanger.Guid,
                rulesetRanger.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    private sealed class ModifyWeaponAttackModeForce : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            foreach (var form in attackMode.EffectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Damage))
            {
                form.DamageForm.DamageType = DamageTypeForce;
            }
        }
    }

    private sealed class MagicEffectFinishedByMeShareSpells : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { ActiveSpell: { } activeSpell })
            {
                yield break;
            }

            var effect = activeSpell.SpellDefinition.EffectDescription;

            if (effect.RangeType != RangeType.Self || effect.TargetType != TargetType.Self)
            {
                yield break;
            }

            var companion = FindCompanion(attacker.RulesetCharacter);

            if (companion != null && !attacker.IsWithinRange(companion, 6))
            {
                companion = null;
            }

            if (companion == null)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            foreach (var form in effect.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Condition &&
                                     x.ConditionForm.Operation == ConditionForm.ConditionOperation.Add))
            {
                var condition = form.ConditionForm.ConditionDefinition;

                companion.RulesetCharacter.InflictCondition(
                    condition.Name,
                    effect.DurationType,
                    effect.DurationParameter,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.Guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    condition.Name,
                    0,
                    0,
                    0);
            }
        }
    }
}
