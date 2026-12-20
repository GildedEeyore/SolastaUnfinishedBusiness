using System;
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
    // roll or ability check, or from a creature's damage with a weapon attack. The game has no hook between the damage
    // roll and the damage being applied (checked: IPhysicalAttackBeforeHitConfirmedOnMe/OnEnemy only reach the attacker
    // and the target), so the damage is reduced after it is dealt by healing the target for the die (limited to the damage
    // dealt). Damage from spells is not reduced as IMagicEffectFinishedByMeOrAlly has no per-target damage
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

    private sealed class CuttingWordsBehavior
        : ITryAlterOutcomeAttack, ITryAlterOutcomeAttributeCheck, IPhysicalAttackFinishedOnMeOrAlly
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

        public IEnumerator OnPhysicalAttackFinishedOnMeOrAlly(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (damageAmount <= 0 ||
                rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetDefender is not { IsDead: false } ||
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

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                Type,
                "CustomReactionCollegeOfLoreCuttingWordsDamageDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                SpendBardicInspiration(helper);

                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);
                var reduction = System.Math.Min(dieRoll, damageAmount);

                rulesetDefender.ReceiveHealing(reduction, true, rulesetHelper.Guid);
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
    //
    // Valor: Combat Inspiration (2024). A creature that has a Bardic Inspiration die from a Valor Bard can use it to
    // add the die to its AC against an attack that hits it (Reaction), or to add it to the damage right after it hits.
    // The behavior is attached to the vanilla Bardic Inspiration condition and only works when the condition comes
    // from a College of Valor Bard of level 3+ and the 2024 rules are on
    //

    private const string ValorName = "CollegeOfGuts";

    internal static FeatureDefinition BuildCombatInspiration()
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureCollegeOfGutsCombatInspiration2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var behavior = new CombatInspirationBehavior();
        var allyFeature = FeatureDefinitionBuilder
            .Create("FeatureCollegeOfGutsCombatInspirationAlly2024")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(behavior)
            .AddToDB();

        behavior.Feature = feature;
        ConditionDefinitions.ConditionBardicInspiration.Features.Add(allyFeature);

        return feature;
    }

    private sealed class CombatInspirationBehavior : ITryAlterOutcomeAttack, IPhysicalAttackFinishedByMe
    {
        internal FeatureDefinition Feature;

        public int HandlerPriority => -10;

        private static bool TryGetInspiration(
            RulesetCharacter character, out RulesetCondition inspiration, out RulesetCharacter bard)
        {
            inspiration = null;
            bard = null;

            if (!SubclassEditionContext.Uses2024)
            {
                return false;
            }

            var conditions = new List<RulesetCondition>();

            character.GetAllConditions(conditions);

            foreach (var condition in conditions)
            {
                if (condition.ConditionDefinition != ConditionDefinitions.ConditionBardicInspiration ||
                    !RulesetEntity.TryGetEntity<RulesetCharacter>(condition.SourceGuid, out var source) ||
                    source.GetSubclassLevel(CharacterClassDefinitions.Bard, ValorName) < 3)
                {
                    continue;
                }

                inspiration = condition;
                bard = source;

                return true;
            }

            return false;
        }

        // Defense: add the die to the AC against an attack that hits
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

            if (helper != defender ||
                action.AttackRollOutcome is not RollOutcome.Success ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                !helper.CanReact() ||
                !TryGetInspiration(rulesetHelper, out var inspiration, out var bard))
            {
                yield break;
            }

            var dieType = bard.GetBardicInspirationDieValue();

            if (action.AttackSuccessDelta >= DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "CombatInspirationDefense",
                "CustomReactionCombatInspirationDefenseDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                rulesetHelper.RemoveCondition(inspiration);

                action.AttackSuccessDelta -= dieRoll;

                // the attack flow rolls the outcome again from the modifier, so the die must be part of it
                AddAttackRollModifier(actionModifier, Feature, -dieRoll, dieType);

                if (action.AttackSuccessDelta < 0)
                {
                    action.AttackRollOutcome = RollOutcome.Failure;
                }

                rulesetHelper.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfGutsCombatInspirationDefenseRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Positive, dieRoll.ToString()));
            }
        }

        // Offense: add the die to the damage right after the creature hits
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;
            var damageForm = attackMode?.EffectDescription.FindFirstDamageForm();

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                damageForm == null ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                !TryGetInspiration(rulesetAttacker, out var inspiration, out var bard))
            {
                yield break;
            }

            var dieType = bard.GetBardicInspirationDieValue();

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "CombatInspirationOffense",
                "CustomReactionCombatInspirationOffenseDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var rolls = new List<int>();
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                rolls.Add(dieRoll);
                rulesetAttacker.RemoveCondition(inspiration);

                var form = new DamageForm
                {
                    DamageType = damageForm.DamageType, DieType = dieType, DiceNumber = 1
                };

                var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
                {
                    sourceCharacter = rulesetAttacker,
                    targetCharacter = rulesetDefender,
                    position = defender.LocationPosition
                };

                RulesetActor.InflictDamage(
                    dieRoll,
                    form,
                    form.DamageType,
                    applyFormsParams,
                    rulesetDefender,
                    false,
                    rulesetAttacker.Guid,
                    false,
                    [],
                    new RollInfo(dieType, rolls, 0),
                    false,
                    out _);

                rulesetAttacker.LogCharacterUsedFeature(
                    Feature,
                    "Feedback/&CollegeOfGutsCombatInspirationOffenseRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Positive, dieRoll.ToString()));
            }
        }
    }
}
