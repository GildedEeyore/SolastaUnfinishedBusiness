using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using Resources = SolastaUnfinishedBusiness.Properties.Resources;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Classes;

// Psionic Discipline options. Options that rely on actions Solasta does not have (Influence, Search and Study)
// are not implemented, and neither are Bolstering Precognition and Sharpened Mind
internal static class PsionDisciplines
{
    internal static void Build()
    {
        BuildDiscipline(BuildBiofeedback());
        BuildDiscipline(BuildDestructiveThoughts());
        BuildDiscipline(BuildIdInsinuation());
        BuildDiscipline(BuildInerrantAim());
        BuildDiscipline(BuildPsionicBacklash());
        BuildDiscipline(BuildPsionicGuards());
    }

    private static void BuildDiscipline(FeatureDefinition feature)
    {
        CustomInvocationDefinitionBuilder
            .Create($"CustomInvocation{feature.Name}")
            .SetGuiPresentation(feature.Name, Category.Feature, Sprites.GetSprite(feature.Name, DisciplineIcon(feature.Name), 128))
            .SetPoolType(InvocationPoolTypeCustom.Pools.PsionicDiscipline)
            .SetGrantedFeature(feature)
            .SetRequirements(0)
            .AddToDB();
    }

    private static byte[] DisciplineIcon(string name)
    {
        return name switch
        {
            "PsionicDisciplineBiofeedback" => Resources.PsionDisciplineBiofeedback,
            "PsionicDisciplineDestructiveThoughts" => Resources.PsionDisciplineDestructiveThoughts,
            "PsionicDisciplineIdInsinuation" => Resources.PsionDisciplineIdInsinuation,
            "PsionicDisciplineInerrantAim" => Resources.PsionDisciplineInerrantAim,
            "PsionicDisciplinePsionicBacklash" => Resources.PsionDisciplinePsionicBacklash,
            _ => Resources.PsionDisciplinePsionicGuards
        };
    }

    private static FeatureDefinition BuildBiofeedback()
    {
        return FeatureDefinitionBuilder
            .Create("PsionicDisciplineBiofeedback")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeBiofeedback())
            .AddToDB();
    }

    private static FeatureDefinition BuildDestructiveThoughts()
    {
        return FeatureDefinitionBuilder
            .Create("PsionicDisciplineDestructiveThoughts")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeDestructiveThoughts())
            .AddToDB();
    }

    private static FeatureDefinition BuildIdInsinuation()
    {
        return FeatureDefinitionBuilder
            .Create("PsionicDisciplineIdInsinuation")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TryAlterOutcomeSavingThrowIdInsinuation())
            .AddToDB();
    }

    private static FeatureDefinition BuildInerrantAim()
    {
        return FeatureDefinitionBuilder
            .Create("PsionicDisciplineInerrantAim")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TryAlterOutcomeAttackInerrantAim())
            .AddToDB();
    }

    private static FeatureDefinition BuildPsionicBacklash()
    {
        var feature = FeatureDefinitionBuilder
            .Create("PsionicDisciplinePsionicBacklash")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new TryAlterOutcomeAttackPsionicBacklash(feature));

        return feature;
    }

    private static FeatureDefinition BuildPsionicGuards()
    {
        var condition = ConditionDefinitionBuilder
            .Create("ConditionPsionicDisciplinePsionicGuards")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionConditionAffinityBuilder
                    .Create("ConditionAffinityPsionicDisciplinePsionicGuardsCharmed")
                    .SetGuiPresentationNoContent(true)
                    .SetConditionAffinityType(ConditionAffinityType.Immunity)
                    .SetConditionType(ConditionDefinitions.ConditionCharmed)
                    .AddToDB(),
                FeatureDefinitionConditionAffinityBuilder
                    .Create("ConditionAffinityPsionicDisciplinePsionicGuardsFrightened")
                    .SetGuiPresentationNoContent(true)
                    .SetConditionAffinityType(ConditionAffinityType.Immunity)
                    .SetConditionType(ConditionDefinitions.ConditionFrightened)
                    .AddToDB(),
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create("SavingThrowAffinityPsionicDisciplinePsionicGuards")
                    .SetGuiPresentationNoContent(true)
                    .SetAffinities(CharacterSavingThrowAffinity.Advantage, false, AttributeDefinitions.Intelligence)
                    .AddToDB())
            .AddToDB();

        return FeatureDefinitionPowerSharedPoolBuilder
            .Create("PsionicDisciplinePsionicGuards")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionDisciplinePsionicGuards", Resources.PsionDisciplinePsionicGuards, 128))
            .SetSharedPool(ActivationTime.NoCost, PsionClass.PowerPsionicEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitions.ConditionCharmed, ConditionForm.ConditionOperation.Remove),
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitions.ConditionFrightened, ConditionForm.ConditionOperation.Remove),
                        EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(SpellDefinitions.MindTwist)
                    .Build())
            .AddToDB();
    }

    //
    // Biofeedback
    //

    private sealed class MagicEffectFinishedByMeBiofeedback : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (!PsionClass.IsPsionSpell(
                    action, out _, SchoolNecromancy, SchoolTransmutation))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var intModifier = PsionClass.GetIntModifier(rulesetAttacker);
            var total = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionPsionicDisciplineBiofeedbackDescription",
                Math.Max(1, intModifier),
                count => total = PsionClass.RollPsionicDice(rulesetAttacker, count, "PsionicDisciplineBiofeedback"),
                arguments: Math.Max(1, intModifier).ToString());

            if (total <= 0)
            {
                yield break;
            }

            rulesetAttacker.ReceiveTemporaryHitPoints(
                Math.Max(1, total + intModifier),
                DurationType.UntilAnyRest, 0, TurnOccurenceType.StartOfTurn, rulesetAttacker.Guid);
        }
    }

    //
    // Destructive Thoughts
    //

    private sealed class MagicEffectFinishedByMeDestructiveThoughts : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (!PsionClass.IsPsionSpell(
                    action, out var activeSpell, SchoolConjuration, SchoolEvocation) ||
                activeSpell.EffectDescription.EffectForms.All(x => !x.HasSavingThrow) ||
                targets.Count == 0)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var intModifier = PsionClass.GetIntModifier(rulesetAttacker);
            var total = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionPsionicDisciplineDestructiveThoughtsDescription",
                Math.Max(1, intModifier),
                count => total = PsionClass.RollPsionicDice(
                    rulesetAttacker, count, "PsionicDisciplineDestructiveThoughts"),
                arguments: Math.Max(1, intModifier).ToString());

            if (total <= 0)
            {
                yield break;
            }

            var damage = Math.Max(1, total + intModifier);

            foreach (var target in targets
                         .Where(x => x.RulesetActor is { IsDeadOrDyingOrUnconscious: false } &&
                                     x.IsOppositeSide(attacker.Side)))
            {
                InflictPsychicDamage(attacker, target, damage);
            }
        }
    }

    internal static void InflictPsychicDamage(GameLocationCharacter attacker, GameLocationCharacter target, int amount)
    {
        InflictDamage(attacker, target, amount, DamageTypePsychic);
    }

    internal static void InflictDamage(
        GameLocationCharacter attacker, GameLocationCharacter target, int amount, string damageType)
    {
        var damageForm = new DamageForm
        {
            DamageType = damageType, DieType = DieType.D1, DiceNumber = 0, BonusDamage = amount
        };
        var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
        {
            sourceCharacter = attacker.RulesetCharacter,
            targetCharacter = target.RulesetCharacter,
            position = target.LocationPosition
        };

        RulesetActor.InflictDamage(
            amount,
            damageForm,
            damageType,
            applyFormsParams,
            target.RulesetActor,
            false,
            attacker.Guid,
            false,
            [],
            new RollInfo(DieType.D1, [], amount),
            false,
            out _);
    }

    //
    // Id Insinuation
    //

    private sealed class TryAlterOutcomeSavingThrowIdInsinuation : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            if (attacker == null ||
                helper != attacker ||
                !defender.IsOppositeSide(attacker.Side) ||
                savingThrowData.SaveOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                savingThrowData.SourceDefinition is not SpellDefinition spell ||
                (spell.SchoolOfMagic != SchoolOfMagicDefinitions.SchoolEnchantment.Name &&
                 spell.SchoolOfMagic != SchoolOfMagicDefinitions.SchoolIllusion.Name))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker.GetClassLevel(PsionClass.Class) == 0)
            {
                yield break;
            }

            var maxReduction = (DiceMaxValue[(int)PsionClass.GetDieType(rulesetAttacker)] + 1) / 2;

            // even the best roll cannot turn this save into a failure
            if (savingThrowData.SaveOutcomeDelta >= maxReduction)
            {
                yield break;
            }

            var reduction = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionPsionicDisciplineIdInsinuationDescription",
                1,
                count =>
                {
                    reduction = (PsionClass.RollPsionicDice(rulesetAttacker, count, "PsionicDisciplineIdInsinuation") +
                                 1) / 2;
                },
                battleManager,
                defender.Name);

            if (reduction <= 0)
            {
                yield break;
            }

            savingThrowData.SaveOutcomeDelta -= reduction;

            if (savingThrowData.SaveOutcomeDelta < 0)
            {
                savingThrowData.SaveOutcome = RollOutcome.Failure;
            }
        }
    }

    //
    // Inerrant Aim
    //

    private sealed class TryAlterOutcomeAttackInerrantAim : ITryAlterOutcomeAttack
    {
        // anything that changes attack rolls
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
            if (helper != attacker ||
                action.AttackRollOutcome != RollOutcome.Failure)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var maxBonus = DiceMaxValue[(int)PsionClass.GetDieType(rulesetAttacker)];

            // a natural 1 can't be saved and the best roll must be able to turn the miss into a hit
            if (action.AttackRoll == 1 ||
                action.AttackSuccessDelta + maxBonus < 0 ||
                rulesetAttacker.GetClassLevel(PsionClass.Class) == 0)
            {
                yield break;
            }

            var spent = false;
            var bonus = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionPsionicDisciplineInerrantAimDescription",
                1,
                count =>
                {
                    spent = true;
                    bonus = PsionClass.RollPsionicDice(rulesetAttacker, count, "PsionicDisciplineInerrantAim");
                },
                battleManager,
                defender.Name);

            if (!spent)
            {
                yield break;
            }

            if (action.AttackSuccessDelta + bonus < 0)
            {
                // the die is only expended if the attack hits
                rulesetAttacker.UpdateUsageForPower(PsionClass.PowerPsionicEnergyDice, -1);

                yield break;
            }

            actionModifier.AttackRollModifier += bonus;
            action.AttackSuccessDelta += bonus;
            action.AttackRollOutcome = RollOutcome.Success;
        }
    }

    //
    // Psionic Backlash
    //

    private sealed class TryAlterOutcomeAttackPsionicBacklash(FeatureDefinition feature) : ITryAlterOutcomeAttack
    {
        // anything that reduces damage
        public int HandlerPriority => 20;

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
                action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !helper.CanReact() ||
                !helper.CanPerceiveTarget(attacker) ||
                rulesetHelper.GetClassLevel(PsionClass.Class) == 0)
            {
                yield break;
            }

            var reduction = 0;

            yield return PsionClass.PromptPsionicDice(
                helper,
                attacker,
                "CustomReactionPsionicDisciplinePsionicBacklashDescription",
                1,
                count =>
                {
                    var roll = PsionClass.RollPsionicDice(rulesetHelper, count, "PsionicDisciplinePsionicBacklash");

                    reduction = Math.Max(2, (2 * roll) + PsionClass.GetIntModifier(rulesetHelper));
                },
                battleManager,
                attacker.Name);

            if (reduction <= 0)
            {
                yield break;
            }

            helper.SpendActionType(ActionDefinitions.ActionType.Reaction);
            actionModifier.DamageRollReduction += reduction;

            var saveDc = 8 + rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus) +
                         PsionClass.GetIntModifier(rulesetHelper);
            var outcome = attacker.RulesetActor.MakeSimpleSavingThrow(
                AttributeDefinitions.Wisdom, saveDc, feature);

            if (outcome is RollOutcome.Failure or RollOutcome.CriticalFailure)
            {
                InflictPsychicDamage(helper, attacker, reduction);
            }
        }
    }
}
