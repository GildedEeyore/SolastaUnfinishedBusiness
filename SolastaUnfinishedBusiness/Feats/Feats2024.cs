using System.Collections;
using System.Collections.Generic;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

internal static class Feats2024
{
    private static readonly string[] AllAbilityScores = AttributeDefinitions.AbilityScoreNames;

    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        var featDefensiveDuelist = BuildDefensiveDuelist();

        feats.Add(featDefensiveDuelist);

        GroupFeats.FeatGroupDefenseCombat.AddFeats(featDefensiveDuelist);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(featDefensiveDuelist);

        var groupMageSlayer = BuildMageSlayer(feats);

        GroupFeats.FeatGroupSupportCombat.AddFeats(groupMageSlayer);

        var groupFairyTrickster = BuildFairyTrickster(feats);

        GroupFeats.FeatGroupAgilityCombat.AddFeats(groupFairyTrickster);
    }

    private static bool IsFinesse(RulesetItem rulesetItem)
    {
        return rulesetItem?.ItemDefinition?.WeaponDescription != null &&
               rulesetItem.ItemDefinition.WeaponDescription.WeaponTags.Contains(TagsDefinitions.WeaponTagFinesse);
    }

    private static bool IsHoldingFinesseWeapon(RulesetCharacter rulesetCharacter)
    {
        return IsFinesse(rulesetCharacter.GetMainWeapon()) || IsFinesse(rulesetCharacter.GetOffhandWeapon());
    }

    #region Defensive Duelist (2024)

    private static FeatDefinition BuildDefensiveDuelist()
    {
        const string NAME = "FeatDefensiveDuelist2024";

        var conditionParry = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Parry")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionMagicallyArmored)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{NAME}Parry")
                    .SetGuiPresentation($"Condition{NAME}Parry", Category.Condition)
                    .SetModifier(
                        FeatureDefinitionAttributeModifier.AttributeModifierOperation.AddProficiencyBonus,
                        AttributeDefinitions.ArmorClass)
                    .AddToDB())
            .AddToDB();

        var powerParry = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Parry")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionParry))
                    .SetCasterEffectParameters(FeatureDefinitionPowers.PowerKnightLeadership)
                    .Build())
            .AddToDB();

        powerParry.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttackDefensiveDuelist(powerParry));

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, powerParry)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Dexterity, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private sealed class TryAlterOutcomeAttackDefensiveDuelist(FeatureDefinitionPower powerParry)
        : ITryAlterOutcomeAttack
    {
        public int HandlerPriority => -10;

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (action.AttackRollOutcome is not RollOutcome.Success ||
                helper != defender ||
                rulesetHelper == null ||
                !helper.CanReact() ||
                (rulesetEffect != null && rulesetEffect.EffectDescription.RangeType is not RangeType.MeleeHit) ||
                (attackMode != null && !ValidatorsWeapon.IsMelee(attackMode)) ||
                !IsHoldingFinesseWeapon(rulesetHelper))
            {
                yield break;
            }

            var armorClass = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ArmorClass);
            var attackRoll = action.AttackRoll;
            var totalAttack =
                attackRoll +
                (attackMode?.ToHitBonus ?? rulesetEffect?.MagicAttackBonus ?? 0) +
                actionModifier.AttackRollModifier;

            if (armorClass > totalAttack)
            {
                yield break;
            }

            var pb = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            // only offer the reaction if the bonus can turn this hit into a miss
            if (armorClass + pb <= totalAttack)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerParry, rulesetHelper);

            yield return helper.MyReactToUsePower(
                Id.PowerReaction,
                usablePower,
                [defender],
                attacker,
                "DefensiveDuelist2024",
                battleManager: battleManager);
        }
    }

    #endregion

    #region Mage Slayer (2024)

    private static FeatDefinition BuildMageSlayer(List<FeatDefinition> feats)
    {
        const string NAME = "FeatMageSlayer2024";
        const string FAMILY = "MageSlayer2024";

        var conditionConcentrationBreaker = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ConcentrationBreaker")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddFeatures(
                FeatureDefinitionMagicAffinityBuilder
                    .Create($"MagicAffinity{NAME}ConcentrationBreaker")
                    .SetGuiPresentationNoContent(true)
                    .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var featureConcentrationBreaker = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ConcentrationBreaker")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var powerGuardedMind = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}GuardedMind")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .AddToDB();

        featureConcentrationBreaker.AddCustomSubFeatures(
            new ConcentrationBreaker(conditionConcentrationBreaker));
        powerGuardedMind.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeSavingThrowGuardedMind(powerGuardedMind));

        var featStr = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Str")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Einar, featureConcentrationBreaker, powerGuardedMind)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        var featDex = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Dex")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, featureConcentrationBreaker, powerGuardedMind)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupMageSlayer2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    private sealed class ConcentrationBreaker(ConditionDefinition conditionConcentrationBreaker)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IMagicEffectBeforeHitConfirmedOnEnemy
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            Apply(attacker, defender);

            yield break;
        }

        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            bool rangedAttack,
            AdvantageType advantageType,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            Apply(attacker, defender);

            yield break;
        }

        private void Apply(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null || rulesetDefender == null)
            {
                return;
            }

            rulesetDefender.InflictCondition(
                conditionConcentrationBreaker.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionConcentrationBreaker.Name,
                0,
                0,
                0);
        }
    }

    private sealed class TryAlterOutcomeSavingThrowGuardedMind(FeatureDefinitionPower powerGuardedMind)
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
                rulesetHelper == null ||
                savingThrowData.SaveOutcome != RollOutcome.Failure ||
                savingThrowData.SavingThrowAbility is not
                    (AttributeDefinitions.Intelligence or AttributeDefinitions.Wisdom or AttributeDefinitions.Charisma))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerGuardedMind, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return defender.MyReactToSpendPower(
                usablePower,
                defender,
                "GuardedMind2024",
                "SpendPowerGuardedMind2024Description".Formatted(
                    Category.Reaction, attacker?.Name ?? ReactionRequestCustom.EnvTitle, savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                savingThrowData.SaveOutcomeDelta = 0;
                savingThrowData.SaveOutcome = RollOutcome.Success;
            }
        }
    }

    #endregion

    #region Fairy Trickster

    private static FeatDefinition BuildFairyTrickster(List<FeatDefinition> feats)
    {
        const string NAME = "FeatFairyTrickster";
        const string FAMILY = "FairyTrickster";

        // Faerie Trod Trotter
        var conditionTrod = ConditionDefinitionBuilder
            .Create($"Condition{NAME}FaerieTrod")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDisengaging)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{NAME}FaerieTrod")
                    .SetGuiPresentationNoContent(true)
                    .SetImmunities(difficultTerrainImmunity: true)
                    .AddToDB())
            .AddToDB();

        var featureTrod = FeatureDefinitionBuilder
            .Create($"Feature{NAME}FaerieTrod")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ActionFinishedByMeFaerieTrod(conditionTrod))
            .AddToDB();

        // Flustering Strike
        var conditionFlustered = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Flustered")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{NAME}Flustered")
                    .SetGuiPresentationNoContent(true)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AllAbilityScores)
                    .AddToDB())
            .AddToDB();

        var featDex = BuildFairyTricksterVariant(
            $"{NAME}Dex", FAMILY, AttributeDefinitions.Dexterity, AttributeModifierCreed_Of_Misaye,
            featureTrod, conditionFlustered);

        var featCha = BuildFairyTricksterVariant(
            $"{NAME}Cha", FAMILY, AttributeDefinitions.Charisma, AttributeModifierCreed_Of_Solasta,
            featureTrod, conditionFlustered);

        feats.AddRange(featDex, featCha);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupFairyTrickster", FAMILY, ValidatorsFeat.IsLevel4, featDex, featCha);
    }

    private static FeatDefinition BuildFairyTricksterVariant(
        string name,
        string family,
        string abilityScore,
        FeatureDefinition abilityScoreIncrease,
        FeatureDefinition featureTrod,
        ConditionDefinition conditionFlustered)
    {
        var powerFlusteringStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{name}FlusteringStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerFlusteringStrike.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new PhysicalAttackBeforeHitConfirmedOnEnemyFlusteringStrike(
                powerFlusteringStrike, conditionFlustered, abilityScore));

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, featureTrod, powerFlusteringStrike)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private sealed class ActionFinishedByMeFaerieTrod(ConditionDefinition conditionTrod) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action.ActionId is not (Id.DisengageMain or Id.DisengageBonus))
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            rulesetCharacter.InflictCondition(
                conditionTrod.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionTrod.Name,
                0,
                0,
                0);
        }
    }

    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyFlusteringStrike(
        FeatureDefinitionPower powerFlusteringStrike,
        ConditionDefinition conditionFlustered,
        string abilityScore) : IPhysicalAttackBeforeHitConfirmedOnEnemy
    {
        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            bool rangedAttack,
            AdvantageType advantageType,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionFlustered.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerFlusteringStrike, rulesetAttacker);

            if (rulesetAttacker.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return attacker.MyReactToSpendPower(
                usablePower,
                attacker,
                "FlusteringStrike",
                reactionValidated: ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dc = 8 +
                         rulesetAttacker.TryGetAbilityModifier(abilityScore) +
                         rulesetAttacker.TryGetProficiencyBonus();

                var outcome = rulesetDefender.MakeSimpleSavingThrow(
                    AttributeDefinitions.Wisdom, dc, powerFlusteringStrike);

                if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
                {
                    return;
                }

                rulesetDefender.InflictCondition(
                    conditionFlustered.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    conditionFlustered.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    #endregion
}
