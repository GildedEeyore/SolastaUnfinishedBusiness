using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

// Path of the Zealot (2024 Player's Handbook), Barbarian subclass
[UsedImplicitly]
public sealed class PathOfTheZealot : AbstractSubclass
{
    private const string Name = "PathOfTheZealot";

    private static FeatureDefinitionPower _powerZealousPresence;
    private static FeatureDefinitionPower _powerZealousPresenceRageCost;

    public PathOfTheZealot()
    {
        // LEVEL 03

        // Divine Fury: the damage type is chosen when the feature is learned

        var featureSetDivineFury = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}DivineFury")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(BuildDivineFury("Necrotic", DamageTypeNecrotic), BuildDivineFury("Radiant", DamageTypeRadiant))
            .AddToDB();

        // Warrior of the Gods: pool of d12s, 4 / 5 / 6 / 7 dice

        var powerWarriorPool = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarriorOfTheGodsPool")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 4)
            .AddCustomSubFeatures(HasModifiedUses.Marker, ModifyPowerVisibility.Hidden)
            .AddToDB();

        var powerWarriorHeal = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}WarriorOfTheGods")
            .SetGuiPresentation(Category.Feature, CureWounds)
            .SetSharedPool(ActivationTime.BonusAction, powerWarriorPool)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D12, 1, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .SetParticleEffectParameters(CureWounds)
                    .Build())
            .AddToDB();

        var featureSetWarrior = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WarriorOfTheGods")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerWarriorPool, powerWarriorHeal)
            .AddToDB();

        // LEVEL 06

        // Fanatical Focus

        var conditionFanaticalFocusUsed = ConditionDefinitionBuilder
            .Create($"Condition{Name}FanaticalFocusUsed")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ExtraConditionInterruption.SourceRageStop)
            .AddToDB();

        var featureFanaticalFocus = FeatureDefinitionBuilder
            .Create($"Feature{Name}FanaticalFocus")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TryAlterOutcomeSavingThrowFanaticalFocus(conditionFanaticalFocusUsed))
            .AddToDB();

        // LEVEL 10

        // Zealous Presence

        var conditionZealousPresence = ConditionDefinitionBuilder
            .Create($"Condition{Name}ZealousPresence")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeraldOfBattle)
            .SetPossessive()
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}ZealousPresence")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Advantage)
                    .AddToDB(),
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{Name}ZealousPresence")
                    .SetGuiPresentationNoContent(true)
                    .SetAffinities(CharacterSavingThrowAffinity.Advantage, false,
                        AttributeDefinitions.Strength, AttributeDefinitions.Dexterity,
                        AttributeDefinitions.Constitution, AttributeDefinitions.Intelligence,
                        AttributeDefinitions.Wisdom, AttributeDefinitions.Charisma)
                    .AddToDB())
            .AddToDB();

        _powerZealousPresence = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ZealousPresence")
            .SetGuiPresentation(Category.Feature, Bless)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique, 10)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionZealousPresence))
                    .SetParticleEffectParameters(Bless)
                    .Build())
            .AddToDB();

        _powerZealousPresence.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => c.GetRemainingPowerUses(_powerZealousPresence) > 0));

        _powerZealousPresenceRageCost = FeatureDefinitionPowerBuilder
            .Create(_powerZealousPresence, $"Power{Name}ZealousPresenceRageCost")
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.RagePoints)
            .AddToDB();

        _powerZealousPresenceRageCost.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c =>
                c.HasConditionOfTypeOrSubType(ConditionRaging) &&
                c.GetRemainingPowerUses(_powerZealousPresence) == 0));

        var featureSetZealousPresence = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ZealousPresence")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerZealousPresence, _powerZealousPresenceRageCost)
            .AddToDB();

        // LEVEL 14

        // Rage of the Gods

        var conditionRageOfTheGods = ConditionDefinitionBuilder
            .Create($"Condition{Name}RageOfTheGods")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlyingAdaptive)
            .SetPossessive()
            .SetFeatures(
                DamageAffinityNecroticResistance,
                DamageAffinityPsychicResistance,
                DamageAffinityRadiantResistance)
            .AddToDB();

        var powerRageOfTheGods = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RageOfTheGods")
            .SetGuiPresentation(Category.Feature, DivineFavor)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionRageOfTheGods),
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionFlyingAdaptive))
                    .SetParticleEffectParameters(DivineFavor)
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        // Revivification: a Reaction that spends a Rage use when a creature within 30 feet would drop to 0 hit points
        var powerRevivification = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Revivification")
            .SetGuiPresentation(Category.Feature, Revivify)
            .SetUsesFixed(ActivationTime.Reaction, RechargeRate.RagePoints)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                new OnAllyReducedToZeroHpRevivification(conditionRageOfTheGods))
            .AddToDB();

        var featureSetRageOfTheGods = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RageOfTheGods")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerRageOfTheGods, powerRevivification)
            .AddToDB();

        // MAIN

        var subclassBuilder = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PathOfTheZealot, 256))
            .AddFeaturesAtLevel(3, featureSetDivineFury, featureSetWarrior)
            .AddFeaturesAtLevel(6, featureFanaticalFocus)
            .AddFeaturesAtLevel(10, featureSetZealousPresence)
            .AddFeaturesAtLevel(14, featureSetRageOfTheGods);

        // one more die at Barbarian levels 6, 12 and 17
        foreach (var level in new[] { 6, 12, 17 })
        {
            subclassBuilder.AddFeaturesAtLevel(level,
                FeatureDefinitionPowerUseModifierBuilder
                    .Create($"PowerUseModifier{Name}WarriorOfTheGods{level:00}")
                    .SetGuiPresentationNoContent(true)
                    .SetFixedValue(powerWarriorPool, 1)
                    .AddToDB());
        }

        Subclass = subclassBuilder.AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Barbarian;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceBarbarianPrimalPath;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionFeatureSet BuildDivineFury(string type, string damageType)
    {
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}DivineFury{type}")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag("DivineFury")
            .SetDamageDice(DieType.D6, 1)
            .SetSpecificDamageType(damageType)
            .SetFrequencyLimit(FeatureLimitedUsage.OnceInMyTurn)
            .SetRequiredProperty(RestrictedContextRequiredProperty.Weapon)
            .AddCustomSubFeatures(ClassHolder.Barbarian, new ModifyAdditionalDamageDivineFury())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}DivineFury{type}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(RageHelpers.WhileRaging($"{Name}DivineFury{type}", additionalDamage))
            .AddToDB();
    }

    private sealed class ModifyAdditionalDamageDivineFury : IModifyAdditionalDamage
    {
        public void ModifyAdditionalDamage(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            FeatureDefinitionAdditionalDamage featureDefinitionAdditionalDamage,
            List<EffectForm> actualEffectForms,
            ref DamageForm damageForm)
        {
            damageForm.BonusDamage = RageHelpers.BarbarianLevel(attacker.RulesetCharacter) / 2;
        }
    }

    private sealed class TryAlterOutcomeSavingThrowFanaticalFocus(ConditionDefinition conditionUsed)
        : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (helper != defender ||
                savingThrowData.SaveOutcome != RollOutcome.Failure ||
                !rulesetHelper.HasConditionOfTypeOrSubType(ConditionRaging) ||
                rulesetHelper.HasConditionOfType(conditionUsed.Name))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                helper,
                "FanaticalFocus",
                "CustomReactionFanaticalFocusDescription".Formatted(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetHelper.InflictCondition(
                    conditionUsed.Name,
                    DurationType.Permanent,
                    0,
                    TurnOccurenceType.StartOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetHelper.Guid,
                    rulesetHelper.CurrentFaction.Name,
                    1,
                    conditionUsed.Name,
                    0,
                    0,
                    0);

                savingThrowData.SaveActionModifier.SavingThrowModifier += RageHelpers.RageDamage(rulesetHelper);

                TryAlterOutcomeSavingThrow.TryRerollSavingThrow(attacker, defender, savingThrowData, hasHitVisual);
            }
        }
    }

    // Revivification sets the Hit Points of a creature at 0 to the Barbarian level
    private sealed class OnAllyReducedToZeroHpRevivification(ConditionDefinition conditionRageOfTheGods)
        : IOnSideAllyReducedToZeroHp
    {
        public IEnumerator HandleSideAllyReducedToZeroHp(
            GameLocationCharacter attacker,
            GameLocationCharacter downedCreature,
            GameLocationCharacter owner)
        {
            var rulesetOwner = owner.RulesetCharacter;
            var power = GetDefinition<FeatureDefinitionPower>($"Power{Name}Revivification");

            if (rulesetOwner is not { IsDeadOrDyingOrUnconscious: false } ||
                !rulesetOwner.HasConditionOfType(conditionRageOfTheGods) ||
                downedCreature.RulesetCharacter is not { IsDead: false } ||
                !owner.CanReact() ||
                !owner.IsWithinRange(downedCreature, 6) ||
                !owner.CanPerceiveTarget(downedCreature))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(power, rulesetOwner);

            if (rulesetOwner.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            yield return owner.MyReactToSpendPower(
                usablePower,
                owner,
                "Revivification",
                "SpendPowerRevivificationDescription".Formatted(Category.Reaction, downedCreature.Name),
                ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                downedCreature.MyExecuteActionStabilizeAndStandUp(RageHelpers.BarbarianLevel(rulesetOwner));
            }
        }
    }
}
