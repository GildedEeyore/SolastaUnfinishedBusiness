using System;
using System.Collections;
using System.Collections.Generic;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Warlock patron features that need their own behavior
internal static class SubclassEditionWarlock
{
    //
    // Fiend: Dark One's Own Luck (2024): Charisma modifier uses per long rest, add 1d10 to your own ability check or
    // saving throw after seeing the roll
    //

    internal static FeatureDefinitionPower BuildDarkOnesOwnLuck()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerPatronFiendDarkOnesOwnLuck2024")
            .SetGuiPresentation(Category.Feature)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Charisma)
            .SetShowCasting(false)
            .AddToDB();

        power.AddCustomSubFeatures(ModifyPowerVisibility.Hidden, new DarkOnesOwnLuckBehavior(power));

        return power;
    }

    private sealed class DarkOnesOwnLuckBehavior(FeatureDefinitionPower power)
        : ITryAlterOutcomeAttributeCheck, ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetHelper);

            if (helper != defender ||
                !helper.CanReact() ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) <= 0 ||
                abilityCheckData.AbilityCheckRoll <= 0 ||
                abilityCheckData.AbilityCheckRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                abilityCheckData.AbilityCheckSuccessDelta < -10)
            {
                yield break;
            }

            const string StringParameter = "DarkOnesOwnLuckCheck";

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                StringParameter,
                $"SpendPower{StringParameter}Description".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = rulesetHelper.RollDie(
                    DieType.D10, RollContext.None, false, AdvantageType.None, out _, out _);
                var abilityCheckModifier = abilityCheckData.AbilityCheckActionModifier;

                abilityCheckModifier.AbilityCheckModifierTrends.Add(
                    new TrendInfo(dieRoll, FeatureSourceType.Power, power.Name, power)
                    {
                        dieType = DieType.D10, dieFlag = TrendInfoDieFlag.None
                    });

                abilityCheckModifier.AbilityCheckModifier += dieRoll;
                abilityCheckData.AbilityCheckSuccessDelta += dieRoll;
                abilityCheckData.AbilityCheckRollOutcome = abilityCheckData.AbilityCheckSuccessDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                rulesetHelper.LogCharacterActivatesAbility(
                    power.GuiPresentation.Title,
                    "Feedback/&DarkOnesOwnLuckCheckToHitRoll",
                    tooltipContent: power.Name,
                    tooltipClass: "PowerDefinition",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(DieType.D10)),
                        (abilityCheckData.AbilityCheckSuccessDelta >= 0
                            ? ConsoleStyleDuplet.ParameterType.Positive
                            : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString())
                    ]);
            }
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetHelper);

            if (helper != defender ||
                !helper.CanReact() ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) <= 0 ||
                savingThrowData.SaveOutcome != RollOutcome.Failure ||
                savingThrowData.SaveOutcomeDelta < -10)
            {
                yield break;
            }

            const string StringParameter = "DarkOnesOwnLuckSaving";

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                StringParameter,
                $"SpendPower{StringParameter}Description".Formatted(Category.Reaction,
                    defender.Name, attacker?.Name ?? ReactionRequestCustom.EnvTitle, savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = rulesetHelper.RollDie(
                    DieType.D10, RollContext.None, false, AdvantageType.None, out _, out _);

                savingThrowData.SaveOutcomeDelta += dieRoll;
                savingThrowData.SaveOutcome =
                    savingThrowData.SaveOutcomeDelta >= 0 ? RollOutcome.Success : RollOutcome.Failure;

                rulesetHelper.LogCharacterActivatesAbility(
                    power.GuiPresentation.Title,
                    "Feedback/&DarkOnesOwnLuckSavingToHitRoll",
                    tooltipContent: power.Name,
                    tooltipClass: "PowerDefinition",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(DieType.D10)),
                        (savingThrowData.SaveOutcomeDelta >= 0
                            ? ConsoleStyleDuplet.ParameterType.Positive
                            : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString())
                    ]);
            }
        }
    }

    //
    // Archfey: Bewitching Magic (2024): after casting an Enchantment or Illusion spell with an action and a spell
    // slot, cast Misty Step without a spell slot
    //

    internal static FeatureDefinition BuildBewitchingMagic()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerPatronArchfeyBewitchingMagicMistyStep")
            .SetGuiPresentation("PowerPatronArchfeyBewitchingMagic", Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(EffectDescriptionBuilder.Create(MistyStep).Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        return FeatureDefinitionBuilder
            .Create("FeaturePatronArchfeyBewitchingMagic")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeBewitchingMagic(power))
            .AddToDB();
    }

    private sealed class MagicEffectFinishedByMeBewitchingMagic(FeatureDefinitionPower powerMistyStep)
        : IMagicEffectFinishedByMe
    {
        private const string TagBewitchingMagic = "BewitchingMagic";

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect is not RulesetEffectSpell { SlotLevel: > 0 } rulesetEffect ||
                rulesetEffect.SpellDefinition.ActivationTime != ActivationTime.Action ||
                rulesetEffect.SpellDefinition.SchoolOfMagic !=
                SchoolOfMagicDefinitions.SchoolEnchantment.Name &&
                rulesetEffect.SpellDefinition.SchoolOfMagic != SchoolIllusion ||
                rulesetEffect.SpellDefinition == MistyStep ||
                !attacker.CanAct())
            {
                yield break;
            }

            var accepted = false;

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                TagBewitchingMagic,
                $"CustomReaction{TagBewitchingMagic}Description".Localized(Category.Reaction),
                () => accepted = true);

            if (!accepted)
            {
                yield break;
            }

            yield return SelectPositionAndExecutePower(attacker);
        }

        private IEnumerator SelectPositionAndExecutePower(GameLocationCharacter character)
        {
            CampaignsContext.ResetCamera();

            var rulesetCharacter = character.RulesetCharacter;
            var cursorManager = ServiceRepository.GetService<ICursorService>() as CursorManager;
            var implementationService = ServiceRepository.GetService<IRulesetImplementationService>();
            var usablePower = PowerProvider.Get(powerMistyStep, rulesetCharacter);
            var rulesetEffect = implementationService.InstantiateEffectPower(rulesetCharacter, usablePower, false);

            var actionParams = new CharacterActionParams(character, (ActionDefinitions.Id)ExtraActionId.DoNothingFree)
            {
                RulesetEffect = rulesetEffect, UsablePower = usablePower
            };

            var cursorLocationSelectPosition =
                cursorManager!.cursorsByType[typeof(CursorLocationSelectPosition)] as CursorLocationSelectPosition;

            cursorLocationSelectPosition!.selectedPositions.Clear();

            // need this outer loop to ensure we re-activate cursor if game cancels it
            while (cursorLocationSelectPosition.selectedPositions.Count == 0)
            {
                cursorManager.ActivateCursor<CursorLocationSelectPosition>(actionParams);

                while (cursorManager.CurrentCursor is CursorLocationSelectPosition)
                {
                    yield return null;
                }
            }

            actionParams = new CharacterActionParams(character, ActionDefinitions.Id.PowerNoCost)
            {
                ActionModifiers = { new ActionModifier() },
                RulesetEffect = rulesetEffect,
                UsablePower = usablePower,
                TargetCharacters = { character },
                positions = [.. cursorLocationSelectPosition.selectedPositions]
            };

            ServiceRepository.GetService<IGameLocationActionService>().ExecuteAction(actionParams, null, true);
        }
    }
}
