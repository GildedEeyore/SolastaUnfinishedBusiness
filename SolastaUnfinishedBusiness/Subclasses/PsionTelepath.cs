using System.Collections;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class PsionTelepath : AbstractSubclass
{
    private const string Name = "PsionTelepath";

    // range of the telepathy of a Psion: 30 feet, 60 feet with Potent Thoughts
    private static int GetTelepathyRange(RulesetCharacter character)
    {
        return character.GetSubclassLevel(PsionClass.Class, Name) >= 6 ? 12 : 6;
    }

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    public PsionTelepath()
    {
        // LEVEL 03

        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(PsionClass.Class)
            .AddPreparedSpellGroup(3, SpellDefinitions.Bane)
            .AddPreparedSpellGroup(5, SpellDefinitions.Counterspell, SpellDefinitions.Slow)
            .AddPreparedSpellGroup(7, SpellDefinitions.Confusion)
            .AddToDB();

        // Telepathic Distraction

        var featureTelepathicDistraction = FeatureDefinitionBuilder
            .Create($"Feature{Name}TelepathicDistraction")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTelepathicDistraction.AddCustomSubFeatures(
            new TryAlterOutcomeAttackTelepathicDistraction(featureTelepathicDistraction));

        // Bulwark Mind

        var conditionBulwarkMind = ConditionDefinitionBuilder
            .Create($"Condition{Name}BulwarkMind")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionDamageAffinityBuilder
                    .Create($"DamageAffinity{Name}BulwarkMind")
                    .SetGuiPresentationNoContent(true)
                    .SetDamageAffinityType(DamageAffinityType.Resistance)
                    .SetDamageType(DamageTypePsychic)
                    .AddToDB())
            .AddToDB();

        conditionBulwarkMind.AddCustomSubFeatures(new RollSavingThrowInitiatedBulwarkMind(conditionBulwarkMind));

        var powerBulwarkMind = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}BulwarkMind")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionBulwarkMind", Resources.PsionBulwarkMind, 128))
            .SetSharedPool(ActivationTime.NoCost, PsionClass.PowerPsionicEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionBulwarkMind))
                    .SetParticleEffectParameters(SpellDefinitions.MindTwist)
                    .Build())
            .AddToDB();

        // Telepathic Bolstering

        var featureTelepathicBolstering = FeatureDefinitionBuilder
            .Create($"Feature{Name}TelepathicBolstering")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTelepathicBolstering.AddCustomSubFeatures(
            new TryAlterOutcomeAttackTelepathicBolstering(featureTelepathicBolstering));

        // Potent Thoughts (level 6): telepathy 60 feet and your Intelligence modifier added to Psion cantrip damage

        var featurePotentThoughts = FeatureDefinitionBuilder
            .Create($"Feature{Name}PotentThoughts")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featurePotentThoughts.AddCustomSubFeatures(
            new Feats.ClassFeats.CustomBehaviorFeatPotentSpellcaster(featurePotentThoughts, PsionClass.Class));

        // Scramble Minds (level 14): Confusion for four Psionic Energy Dice

        var powerScrambleMinds = PsionClass.BuildSpellPower(
            $"Power{Name}ScrambleMinds", SpellDefinitions.Confusion, 4, 1, 6);

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PsionTelepath, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, featureTelepathicDistraction)
            .AddFeaturesAtLevel(6, powerBulwarkMind, featurePotentThoughts)
            .AddFeaturesAtLevel(10, featureTelepathicBolstering)
            .AddFeaturesAtLevel(14, powerScrambleMinds)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => PsionClass.Class;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => PsionClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(
            _autoPreparedSpells,
            (3, "CommandSpell"), (3, "MindSpikeSpell"), (7, "Compulsion"), (9, "YolandesRegalPresence"));
    }

    //
    // Telepathic Distraction
    //

    private sealed class TryAlterOutcomeAttackTelepathicDistraction(FeatureDefinition feature) : ITryAlterOutcomeAttack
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

            // a creature within range of your telepathy hits with an attack roll
            if (action.AttackRollOutcome != RollOutcome.Success ||
                rulesetHelper.GetSubclassLevel(PsionClass.Class, PsionTelepath.Name) == 0 ||
                !helper.IsOppositeSide(attacker.Side) ||
                !helper.CanReact() ||
                !helper.CanPerceiveTarget(attacker) ||
                !helper.IsWithinRange(attacker, GetTelepathyRange(rulesetHelper)))
            {
                yield break;
            }

            var spent = false;
            var reduction = 0;

            yield return PsionClass.PromptPsionicDice(
                helper,
                attacker,
                "CustomReactionPsionicDisciplineTelepathicDistractionDescription",
                1,
                count =>
                {
                    spent = true;
                    reduction = PsionClass.RollPsionicDice(rulesetHelper, count, feature.GuiPresentation.Title);
                },
                battleManager,
                attacker.Name);

            if (!spent)
            {
                yield break;
            }

            helper.SpendActionType(ActionDefinitions.ActionType.Reaction);

            if (action.AttackSuccessDelta - reduction >= 0)
            {
                // the die is only expended if the attack misses
                rulesetHelper.UpdateUsageForPower(PsionClass.PowerPsionicEnergyDice, -1);

                yield break;
            }

            actionModifier.AttackRollModifier -= reduction;
            action.AttackSuccessDelta -= reduction;
            action.AttackRollOutcome = RollOutcome.Failure;
        }
    }

    //
    // Bulwark Mind
    //

    private sealed class RollSavingThrowInitiatedBulwarkMind(ConditionDefinition condition) : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            System.Collections.Generic.List<TrendInfo> modifierTrends,
            System.Collections.Generic.List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            System.Collections.Generic.List<EffectForm> effectForms)
        {
            if (rulesetActorDefender is not RulesetCharacter rulesetCharacter ||
                rulesetCharacter.IsIncapacitated ||
                abilityScoreName is not (AttributeDefinitions.Intelligence or AttributeDefinitions.Wisdom
                    or AttributeDefinitions.Charisma) ||
                !rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition) ||
                activeCondition.SourceGuid != rulesetCharacter.Guid)
            {
                return;
            }

            // rolling the die does not expend it
            var bonus = PsionClass.RollPsionicDice(rulesetCharacter, 1, condition.GuiPresentation.Title);

            rollModifier += bonus;
            modifierTrends.Add(new TrendInfo(bonus, FeatureSourceType.Condition, condition.Name, condition));
        }
    }

    //
    // Telepathic Bolstering
    //

    private sealed class TryAlterOutcomeAttackTelepathicBolstering(FeatureDefinition feature) : ITryAlterOutcomeAttack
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
            var rulesetHelper = helper.RulesetCharacter;

            // you or a creature within range of your telepathy misses with an attack roll
            if (action.AttackRollOutcome != RollOutcome.Failure ||
                action.AttackRoll == 1 ||
                rulesetHelper.GetSubclassLevel(PsionClass.Class, PsionTelepath.Name) < 10 ||
                helper.IsOppositeSide(attacker.Side) ||
                (helper != attacker &&
                 (!helper.CanReact() ||
                  !helper.CanPerceiveTarget(attacker) ||
                  !helper.IsWithinRange(attacker, GetTelepathyRange(rulesetHelper)))) ||
                action.AttackSuccessDelta + DiceMaxValue[(int)PsionClass.GetDieType(rulesetHelper)] < 0)
            {
                yield break;
            }

            var spent = false;
            var bonus = 0;

            yield return PsionClass.PromptPsionicDice(
                helper,
                attacker,
                "CustomReactionPsionicDisciplineTelepathicBolsteringDescription",
                1,
                count =>
                {
                    spent = true;
                    bonus = PsionClass.RollPsionicDice(rulesetHelper, count, feature.GuiPresentation.Title);
                },
                battleManager,
                attacker.Name,
                defender.Name);

            if (!spent)
            {
                yield break;
            }

            if (helper != attacker)
            {
                helper.SpendActionType(ActionDefinitions.ActionType.Reaction);
            }

            if (action.AttackSuccessDelta + bonus < 0)
            {
                // the die is only expended if the attack hits
                rulesetHelper.UpdateUsageForPower(PsionClass.PowerPsionicEnergyDice, -1);

                yield break;
            }

            actionModifier.AttackRollModifier += bonus;
            action.AttackSuccessDelta += bonus;
            action.AttackRollOutcome = RollOutcome.Success;
        }
    }
}
