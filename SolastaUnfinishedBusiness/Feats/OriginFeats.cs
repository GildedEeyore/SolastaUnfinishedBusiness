using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Feats;

internal static class OriginFeats
{
    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        var featSurvivor = BuildSurvivor();
        var featTavernBrawler = BuildTavernBrawler();

        feats.AddRange(featSurvivor, featTavernBrawler);

        GroupFeats.FeatGroupOrigin.AddFeats(featSurvivor, featTavernBrawler);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(featTavernBrawler);
    }

    #region Tavern Brawler

    private static FeatDefinition BuildTavernBrawler()
    {
        const string NAME = "FeatTavernBrawler";

        // damage rerolls: same machinery as the Brawler feat, with its own feedback text
        var dieRollModifier = FeatureDefinitionDieRollModifierBuilder
            .Create($"DieRollModifier{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetModifiers(
                RollContext.AttackDamageValueRoll, 1, 0, 1,
                $"Feedback/&{NAME}Reroll")
            .AddToDB();

        var conditionRerolls = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Rerolls")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(dieRollModifier)
            .AddToDB();

        conditionRerolls.AddCustomSubFeatures(new OtherFeats.AllowRerollDiceBrawler());

        var featureEnhancedUnarmedStrike = FeatureDefinitionBuilder
            .Create($"Feature{NAME}EnhancedUnarmedStrike")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(
                new UpgradeWeaponDice(
                    (_, d) => (Math.Max(1, d.DiceNumber), DieType.D4, DieType.D4),
                    (a, _, _) => a?.SourceDefinition == ItemDefinitions.UnarmedStrikeBase))
            .AddToDB();

        var featureDamageRerolls = FeatureDefinitionBuilder
            .Create($"Feature{NAME}DamageRerolls")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new OtherFeats.CustomBehaviorBrawler(conditionRerolls))
            .AddToDB();

        var featureImprovisedWeaponry = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ImprovisedWeaponry")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var powerPush = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Push")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerPush.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new PhysicalAttackBeforeHitConfirmedOnEnemyPush(powerPush));

        return FeatDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(
                featureEnhancedUnarmedStrike,
                featureDamageRerolls,
                featureImprovisedWeaponry,
                powerPush)
            .AddToDB();
    }

    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyPush(FeatureDefinitionPower powerPush)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy
    {
        private static readonly EffectForm PushForm = EffectFormBuilder
            .Create()
            .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 1)
            .Build();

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
            // only unarmed strikes made as part of the Attack action, once per turn
            if (!ValidatorsWeapon.IsUnarmed(attackMode) ||
                attackMode.ActionType != ActionDefinitions.ActionType.Main ||
                !attacker.OnceInMyTurnIsValid(powerPush.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerPush, attacker.RulesetCharacter);

            yield return attacker.MyReactToSpendPower(
                usablePower,
                attacker,
                "TavernBrawlerPush",
                reactionValidated: ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                attacker.UsedSpecialFeatures.TryAdd(powerPush.Name, 0);
                actualEffectForms.Add(PushForm);
            }
        }
    }

    #endregion

    #region Survivor

    private static FeatDefinition BuildSurvivor()
    {
        const string NAME = "FeatSurvivor";

        var featureHypervigilance = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Hypervigilance")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureHypervigilance.AddCustomSubFeatures(new ModifyDiceRollHypervigilance(featureHypervigilance));

        var powerSteelYourself = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}SteelYourself")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        powerSteelYourself.AddCustomSubFeatures(new TryAlterOutcomeSavingThrowSteelYourself(powerSteelYourself));

        return FeatDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(featureHypervigilance, powerSteelYourself)
            .AddToDB();
    }

    private sealed class ModifyDiceRollHypervigilance(FeatureDefinition featureHypervigilance) : IModifyDiceRoll
    {
        public void BeforeRoll(
            RollContext rollContext,
            RulesetCharacter rulesetCharacter,
            ref DieType dieType,
            ref AdvantageType advantageType)
        {
            // empty
        }

        public void AfterRoll(
            DieType dieType,
            AdvantageType advantageType,
            RollContext rollContext,
            RulesetCharacter rulesetCharacter,
            ref int firstRoll,
            ref int secondRoll,
            ref int result)
        {
            if (rollContext != RollContext.InitiativeRoll ||
                dieType != DieType.D20 ||
                result > 9)
            {
                return;
            }

            var oldRoll = result;

            // the new roll replaces the old one even if it's lower
            result = RollDie(DieType.D20, AdvantageType.None, out var newRoll, out _, 0f);
            firstRoll = newRoll;
            secondRoll = newRoll;

            rulesetCharacter?.LogCharacterUsedFeature(
                featureHypervigilance,
                "Feedback/&FeatSurvivorHypervigilanceReroll",
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.Negative, oldRoll.ToString()),
                    (ConsoleStyleDuplet.ParameterType.Positive, result.ToString())
                ]);
        }
    }

    private sealed class TryAlterOutcomeSavingThrowSteelYourself(FeatureDefinitionPower powerSteelYourself)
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
                !HasCharmedOrFrightened(savingThrowData.EffectDescription) ||
                !helper.CanReact())
            {
                yield break;
            }

            var bonus = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            if (savingThrowData.SaveOutcomeDelta + bonus < 0)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerSteelYourself, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                "SteelYourself",
                "SpendPowerSteelYourselfDescription".Formatted(
                    Category.Reaction, attacker?.Name ?? ReactionRequestCustom.EnvTitle, savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                helper.SpendActionType(ActionDefinitions.ActionType.Reaction);

                savingThrowData.SaveOutcomeDelta += bonus;
                savingThrowData.SaveOutcome = RollOutcome.Success;

                var actionModifier = savingThrowData.SaveActionModifier;

                if (actionModifier == null)
                {
                    return;
                }

                actionModifier.SavingThrowModifier += bonus;
                actionModifier.SavingThrowModifierTrends.Add(new TrendInfo(
                    bonus, FeatureSourceType.Power, powerSteelYourself.Name, powerSteelYourself));
            }
        }

        private static bool HasCharmedOrFrightened(EffectDescription effectDescription)
        {
            return effectDescription != null &&
                   effectDescription.EffectForms.Any(x =>
                       x.FormType == EffectForm.EffectFormType.Condition &&
                       x.ConditionForm.ConditionDefinition != null &&
                       (x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionCharmed) ||
                        x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionFrightened)));
        }
    }

    #endregion
}
