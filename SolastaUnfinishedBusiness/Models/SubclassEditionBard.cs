using System;
using System.Collections;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Bard college features that need their own behavior
internal static class SubclassEditionBard
{
    private const int RangeInCells = 12; // 60 feet

    private static bool HasBardicInspiration(GameLocationCharacter helper)
    {
        var rulesetHelper = helper.RulesetCharacter;

        return rulesetHelper is { IsDeadOrDyingOrUnconscious: false } &&
               rulesetHelper.GetRemainingUsesOfPower(PowerProvider.Get(PowerBardGiveBardicInspiration, rulesetHelper)) >
               0;
    }

    private static void AddAttackRollModifier(
        ActionModifier actionModifier, FeatureDefinition feature, int value, RuleDefinitions.DieType dieType)
    {
        actionModifier.AttackRollModifier += value;
        actionModifier.AttacktoHitTrends.Add(
            new RuleDefinitions.TrendInfo(value, RuleDefinitions.FeatureSourceType.CharacterFeature, feature.Name, feature)
            {
                dieType = dieType, dieFlag = RuleDefinitions.TrendInfoDieFlag.None
            });
    }

    private static void AddAbilityCheckModifier(
        AbilityCheckData abilityCheckData, FeatureDefinition feature, int value, RuleDefinitions.DieType dieType)
    {
        var modifier = abilityCheckData.AbilityCheckActionModifier;

        if (modifier == null)
        {
            return;
        }

        modifier.AbilityCheckModifier += value;
        modifier.AbilityCheckModifierTrends.Add(
            new RuleDefinitions.TrendInfo(value, RuleDefinitions.FeatureSourceType.CharacterFeature, feature.Name, feature)
            {
                dieType = dieType, dieFlag = RuleDefinitions.TrendInfoDieFlag.None
            });
    }

    private static void SpendBardicInspiration(GameLocationCharacter helper)
    {
        var rulesetHelper = helper.RulesetCharacter;

        rulesetHelper.UsePower(PowerProvider.Get(PowerBardGiveBardicInspiration, rulesetHelper));
    }

    //
    // Lore: Cutting Words (2024): Reaction, subtract the Bardic Inspiration die from a creature's successful attack
    // roll or ability check. Damage rolls are not supported
    //

    internal static FeatureDefinition BuildCuttingWords()
    {
        var behavior = new CuttingWordsBehavior();
        var feature = FeatureDefinitionBuilder
            .Create("FeatureCollegeOfLoreCuttingWords2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(behavior)
            .AddToDB();

        behavior.Feature = feature;

        return feature;
    }

    private sealed class CuttingWordsBehavior : ITryAlterOutcomeAttack, ITryAlterOutcomeAttributeCheck
    {
        internal FeatureDefinition Feature;

        private const string Type = "CollegeOfLoreCuttingWords";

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
            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !attacker.IsOppositeSide(helper.Side) ||
                !helper.CanReact() ||
                !HasBardicInspiration(helper) ||
                !helper.IsWithinRange(attacker, RangeInCells) ||
                !helper.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var rulesetHelper = helper.RulesetCharacter;
            var dieType = rulesetHelper.GetBardicInspirationDieValue();

            // only a natural 20 can't be cut
            if (action.AttackRollOutcome == RollOutcome.CriticalSuccess ||
                action.AttackSuccessDelta >= DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                Type,
                "CustomReactionCollegeOfLoreCuttingWordsDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                SpendBardicInspiration(helper);

                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                action.AttackSuccessDelta -= dieRoll;

                // the attack flow rolls the outcome again from the modifier, so the die must be part of it
                AddAttackRollModifier(actionModifier, Feature, -dieRoll, dieType);

                if (action.AttackSuccessDelta < 0)
                {
                    action.AttackRollOutcome = RollOutcome.Failure;
                }

                rulesetHelper.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfLoreCuttingWordsRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }

        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            if (rawRoll == 0 ||
                abilityCheckData.AbilityCheckRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !defender.IsOppositeSide(helper.Side) ||
                !helper.CanReact() ||
                !HasBardicInspiration(helper) ||
                !helper.IsWithinRange(defender, RangeInCells) ||
                !helper.CanPerceiveTarget(defender))
            {
                yield break;
            }

            var rulesetHelper = helper.RulesetCharacter;
            var dieType = rulesetHelper.GetBardicInspirationDieValue();

            if (abilityCheckData.AbilityCheckSuccessDelta >= DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                helper,
                Type,
                "CustomReactionCollegeOfLoreCuttingWordsDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                SpendBardicInspiration(helper);

                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                abilityCheckData.AbilityCheckSuccessDelta -= dieRoll;
                AddAbilityCheckModifier(abilityCheckData, Feature, -dieRoll, dieType);
                abilityCheckData.AbilityCheckRollOutcome = abilityCheckData.AbilityCheckSuccessDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                rulesetHelper.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfLoreCuttingWordsRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }
    }

    //
    // Lore: Peerless Skill (2024): add the Bardic Inspiration die to your own failed ability check or attack roll,
    // the use is only spent if the roll then succeeds
    //

    internal static FeatureDefinition BuildPeerlessSkill()
    {
        var behavior = new PeerlessSkillBehavior();
        var feature = FeatureDefinitionBuilder
            .Create("FeatureCollegeOfLorePeerlessSkill2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(behavior)
            .AddToDB();

        behavior.Feature = feature;

        return feature;
    }

    private sealed class PeerlessSkillBehavior : ITryAlterOutcomeAttack, ITryAlterOutcomeAttributeCheck
    {
        internal FeatureDefinition Feature;

        private const string Type = "CollegeOfLorePeerlessSkill";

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
            if (action.AttackRollOutcome != RollOutcome.Failure ||
                helper != attacker ||
                !HasBardicInspiration(helper))
            {
                yield break;
            }

            var rulesetHelper = helper.RulesetCharacter;
            var dieType = rulesetHelper.GetBardicInspirationDieValue();

            if (-action.AttackSuccessDelta > DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                Type,
                "CustomReactionCollegeOfLorePeerlessSkillDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                action.AttackSuccessDelta += dieRoll;
                AddAttackRollModifier(actionModifier, Feature, dieRoll, dieType);

                var success = action.AttackSuccessDelta >= 0;

                if (success)
                {
                    action.AttackRollOutcome = RollOutcome.Success;
                    SpendBardicInspiration(helper);
                }

                rulesetHelper.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfLorePeerlessSkillRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (success
                        ? ConsoleStyleDuplet.ParameterType.Positive
                        : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }

        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            if (rawRoll == 0 ||
                helper != defender ||
                abilityCheckData.AbilityCheckRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !HasBardicInspiration(helper))
            {
                yield break;
            }

            var rulesetHelper = helper.RulesetCharacter;
            var dieType = rulesetHelper.GetBardicInspirationDieValue();

            if (-abilityCheckData.AbilityCheckSuccessDelta > DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                helper,
                Type,
                "CustomReactionCollegeOfLorePeerlessSkillDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                abilityCheckData.AbilityCheckSuccessDelta += dieRoll;
                AddAbilityCheckModifier(abilityCheckData, Feature, dieRoll, dieType);

                var success = abilityCheckData.AbilityCheckSuccessDelta >= 0;

                if (success)
                {
                    abilityCheckData.AbilityCheckRollOutcome = RollOutcome.Success;
                    SpendBardicInspiration(helper);
                }

                rulesetHelper.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfLorePeerlessSkillRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (success
                        ? ConsoleStyleDuplet.ParameterType.Positive
                        : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }
    }
}
