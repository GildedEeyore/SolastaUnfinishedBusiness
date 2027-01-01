using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

// Clockwork Sorcery (2024 tabletop, Player's Handbook), Sorcerer subclass
[UsedImplicitly]
public sealed class SorcerousClockworkSorcery : AbstractSubclass
{
    private const string Name = "SorcerousClockworkSorcery";

    private static FeatureDefinitionPower _powerRestoreBalance;
    private static ConditionDefinition _conditionWard;
    private static ConditionDefinition _conditionWardReduction;

    public SorcerousClockworkSorcery()
    {
        // LEVEL 03

        // Clockwork Spells (the game has no Summon Construct, Summon Elemental is the same level)

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(CharacterClassDefinitions.Sorcerer)
            .AddPreparedSpellGroup(3, Aid, GetDefinition<SpellDefinition>("Alarm"), LesserRestoration,
                ProtectionFromEvilGood)
            .AddPreparedSpellGroup(5, DispelMagic, ProtectionFromEnergy)
            .AddPreparedSpellGroup(7, FreedomOfMovement, SpellsContext.SummonElemental)
            .AddPreparedSpellGroup(9, GreaterRestoration, WallOfForce)
            .AddToDB();

        // Restore Balance (Tier 2: a Reaction that re-rolls an attack roll or saving throw that benefits from
        // Advantage or Disadvantage as a single d20, as the game has no prompt before the d20 is rolled)

        _powerRestoreBalance = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RestoreBalance")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 0)
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Sorcerer,
                HasModifiedUses.Marker,
                ModifyPowerVisibility.Hidden,
                new CharismaModifierPool())
            .AddToDB();

        var featureRestoreBalance = FeatureDefinitionBuilder
            .Create($"Feature{Name}RestoreBalance")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new RestoreBalanceBehavior())
            .AddToDB();

        var featureSetRestoreBalance = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RestoreBalance")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerRestoreBalance, featureRestoreBalance)
            .AddToDB();

        // LEVEL 06

        // Bastion of Law (Tier 2: the dice are spent automatically, half of those left each time the ward is hit
        // by an attack)

        _conditionWardReduction = ConditionDefinitionBuilder
            .Create($"Condition{Name}BastionOfLawReduction")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ExtraConditionInterruption.AfterWasAttacked)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddFeatures(
                FeatureDefinitionReduceDamageBuilder
                    .Create($"ReduceDamage{Name}BastionOfLaw")
                    .SetGuiPresentationNoContent(true)
                    .SetAlwaysActiveReducedDamage(
                        (_, defender) =>
                            defender.RulesetActor.ConditionsByCategory
                                .SelectMany(x => x.Value)
                                .FirstOrDefault(x => x.ConditionDefinition.Name == _conditionWardReduction.Name)?
                                .Amount ?? 0)
                    .AddToDB())
            .AddToDB();

        _conditionWard = ConditionDefinitionBuilder
            .Create($"Condition{Name}BastionOfLaw")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddCustomSubFeatures(new TryAlterOutcomeAttackBastion())
            .AddToDB();

        var powerBastions = new List<FeatureDefinitionPower>();

        for (var i = 1; i <= 5; i++)
        {
            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}BastionOfLaw{i}")
                .SetGuiPresentation(Category.Feature, ShieldOfFaith)
                .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints, i, 0)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.UntilLongRest)
                        .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionWard))
                        .SetParticleEffectParameters(ShieldOfFaith)
                        .Build())
                .AddCustomSubFeatures(new PowerOrSpellFinishedByMeBastion(i))
                .AddToDB();

            powerBastions.Add(power);
        }

        var powerBastionOfLaw = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BastionOfLaw")
            .SetGuiPresentation(Category.Feature, ShieldOfFaith)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints)
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerBastionOfLaw, true, powerBastions);

        // LEVEL 14

        // Trance of Order

        var featureTrance = FeatureDefinitionBuilder
            .Create($"Feature{Name}TranceOfOrderEffects")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new TranceBehavior())
            .AddToDB();

        var conditionTrance = ConditionDefinitionBuilder
            .Create($"Condition{Name}TranceOfOrder")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeraldOfBattle)
            .SetPossessive()
            .SetFeatures(featureTrance)
            .AddToDB();

        var effectTrance = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
            .SetEffectForms(EffectFormBuilder.ConditionForm(conditionTrance))
            .SetParticleEffectParameters(Haste)
            .Build();

        var powerTrance = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TranceOfOrder")
            .SetGuiPresentation(Category.Feature, Haste)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(effectTrance)
            .AddToDB();

        var powerTranceRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TranceOfOrderSorceryPoints")
            .SetGuiPresentation(Category.Feature, Haste)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.SorceryPoints, 5, 0)
            .SetEffectDescription(effectTrance)
            .AddToDB();

        var featureSetTrance = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}TranceOfOrder")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerTrance, powerTranceRestore)
            .AddToDB();

        // LEVEL 18

        // Clockwork Cavalcade (the repair part has nothing to repair in the game)

        var effectCavalcade = EffectDescriptionBuilder
            .Create(DispelMagic.EffectDescription)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Cube, 6)
            .SetDurationData(DurationType.Instantaneous)
            .Build();

        var powerCavalcade = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ClockworkCavalcade")
            .SetGuiPresentation(Category.Feature, GreaterRestoration)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(effectCavalcade)
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeCavalcade())
            .AddToDB();

        var powerCavalcadeRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ClockworkCavalcadeSorceryPoints")
            .SetGuiPresentation(Category.Feature, GreaterRestoration)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints, 7, 0)
            .SetEffectDescription(effectCavalcade)
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeCavalcade())
            .AddToDB();

        var featureSetCavalcade = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ClockworkCavalcade")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerCavalcade, powerCavalcadeRestore)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.SorcerousClockworkSorcery, 256))
            .AddFeaturesAtLevel(1, autoPreparedSpells, featureSetRestoreBalance)
            .AddFeaturesAtLevel(6, powerBastionOfLaw)
            .AddFeaturesAtLevel(14, featureSetTrance)
            .AddFeaturesAtLevel(18, featureSetCavalcade)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Sorcerer;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceSorcerousOrigin;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private sealed class CharismaModifierPool : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => _powerRestoreBalance;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(1, AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(AttributeDefinitions.Charisma)));
        }
    }

    private sealed class RestoreBalanceBehavior : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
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
            var advantage = ComputeAdvantage(actionModifier.AttackAdvantageTrends);

            if (action is not CharacterActionAttack attackAction ||
                !IsWorthIt(helper, attacker, advantage,
                    attackAction.AttackRollOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "RestoreBalance",
                "CustomReactionRestoreBalanceDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var rulesetHelper = helper.RulesetCharacter;
                var roll = rulesetHelper.RollDie(
                    DieType.D20, RollContext.AttackRoll, false, AdvantageType.None, out _, out _);

                rulesetHelper.UpdateUsageForPower(_powerRestoreBalance, 1);
                attackAction.AttackSuccessDelta += roll - attackAction.AttackRoll;
                attackAction.AttackRoll = roll;
                attackAction.AttackRollOutcome = roll == 20
                    ? RollOutcome.CriticalSuccess
                    : roll == 1
                        ? RollOutcome.CriticalFailure
                        : attackAction.AttackSuccessDelta >= 0
                            ? RollOutcome.Success
                            : RollOutcome.Failure;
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
            var advantage = ComputeAdvantage(savingThrowData.SaveActionModifier.SavingThrowAdvantageTrends);

            // the roller is the defender, who is hurt by the save outcome when it fails
            if (attacker == null ||
                savingThrowData.Action == null ||
                !IsWorthIt(helper, defender, advantage, savingThrowData.SaveOutcome == RollOutcome.Success, true))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                defender,
                "RestoreBalance",
                "CustomReactionRestoreBalanceDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                helper.RulesetCharacter.UpdateUsageForPower(_powerRestoreBalance, 1);
                savingThrowData.SaveActionModifier.SavingThrowAdvantageTrends.Clear();
                TryAlterOutcomeSavingThrow.TryRerollSavingThrow(attacker, defender, savingThrowData, hasHitVisual);
            }
        }

        // the reaction is only offered when it can turn the roll against the side that benefited from it
        private static bool IsWorthIt(
            GameLocationCharacter helper,
            GameLocationCharacter roller,
            AdvantageType advantage,
            bool rollSucceeded,
            bool saveRoll = false)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (advantage == AdvantageType.None ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                !helper.CanReact() ||
                rulesetHelper.GetRemainingPowerUses(_powerRestoreBalance) == 0 ||
                !helper.CanPerceiveTarget(roller) ||
                !helper.IsWithinRange(roller, 12))
            {
                return false;
            }

            var rollerIsEnemy = helper.IsOppositeSide(roller.Side);

            // an enemy attack roll with Advantage that hits, or an ally attack roll with Disadvantage that misses;
            // for saving throws the roller's success is what hurts the other side
            if (saveRoll)
            {
                return rollerIsEnemy
                    ? advantage == AdvantageType.Advantage && rollSucceeded
                    : advantage == AdvantageType.Disadvantage && !rollSucceeded;
            }

            return rollerIsEnemy
                ? advantage == AdvantageType.Advantage && rollSucceeded
                : advantage == AdvantageType.Disadvantage && !rollSucceeded;
        }
    }

    // sets the dice of the ward on the condition amount
    private sealed class PowerOrSpellFinishedByMeBastion(int dice) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            // the ward lasts until the next Long Rest or until the feature is used again
            var service = ServiceRepository.GetService<IGameLocationCharacterService>();

            foreach (var other in service.PartyCharacters.Union(service.GuestCharacters)
                         .Where(x => !action.ActionParams.TargetCharacters.Contains(x) &&
                                     x.RulesetCharacter != null))
            {
                other.RulesetCharacter.RemoveAllConditionsOfType(_conditionWard.Name);
            }

            foreach (var target in action.ActionParams.TargetCharacters)
            {
                var condition = target.RulesetCharacter.ConditionsByCategory
                    .SelectMany(x => x.Value)
                    .FirstOrDefault(x => x.ConditionDefinition == _conditionWard);

                if (condition != null)
                {
                    condition.Amount = dice;
                }
            }

            yield break;
        }
    }

    private sealed class TryAlterOutcomeAttackBastion : ITryAlterOutcomeAttack
    {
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
            var rulesetDefender = defender.RulesetCharacter;

            if (helper != defender || rulesetDefender == null)
            {
                yield break;
            }

            var ward = rulesetDefender.ConditionsByCategory
                .SelectMany(x => x.Value)
                .FirstOrDefault(x => x.ConditionDefinition == _conditionWard);

            if (ward == null || ward.Amount <= 0)
            {
                yield break;
            }

            var spent = (ward.Amount + 1) / 2;
            var reduced = 0;

            for (var i = 0; i < spent; i++)
            {
                reduced += rulesetDefender.RollDie(
                    DieType.D8, RollContext.None, false, AdvantageType.None, out _, out _);
            }

            ward.Amount -= spent;

            rulesetDefender.InflictCondition(
                _conditionWardReduction.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.Guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                _conditionWardReduction.Name,
                reduced,
                0,
                0);

            if (ward.Amount <= 0)
            {
                rulesetDefender.RemoveCondition(ward);
            }
        }
    }

    // Trance of Order: attack rolls against you can't benefit from Advantage and low d20 rolls count as 10
    private sealed class TranceBehavior : IPhysicalAttackInitiatedOnMe, IMagicEffectAttackInitiatedOnMe, IModifyDiceRoll
    {
        public IEnumerator OnMagicEffectAttackInitiatedOnMe(
            CharacterActionMagicEffect action,
            RulesetEffect activeEffect,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            bool firstTarget,
            bool checkMagicalAttackDamage)
        {
            RemoveAdvantage(attackModifier);

            yield break;
        }

        public IEnumerator OnPhysicalAttackInitiatedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            RemoveAdvantage(attackModifier);

            yield break;
        }

        public void BeforeRoll(
            RollContext rollContext,
            RulesetCharacter rulesetCharacter,
            ref DieType dieType,
            ref AdvantageType advantageType)
        {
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
            if (dieType != DieType.D20 ||
                rollContext is not (RollContext.AttackRoll or RollContext.SavingThrow or RollContext.AbilityCheck) ||
                result >= 10)
            {
                return;
            }

            result = 10;
        }

        private static void RemoveAdvantage(ActionModifier attackModifier)
        {
            attackModifier.AttackAdvantageTrends.RemoveAll(x => x.value > 0);
        }
    }

    // Clockwork Cavalcade: up to 100 hit points are shared out among the allies in the cube, most hurt first,
    // and spells of level 6 and lower end on them
    private sealed class PowerOrSpellFinishedByMeCavalcade : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;
            var remaining = 100;

            foreach (var ally in action.ActionParams.TargetCharacters
                         .Where(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } ||
                                     x.RulesetCharacter is { IsDeadOrDying: false })
                         .Select(x => x.RulesetCharacter)
                         .OrderBy(x => x.CurrentHitPoints * 100 / x.TryGetAttributeValue(AttributeDefinitions.HitPoints))
                         .ToList())
            {
                var missing = ally.TryGetAttributeValue(AttributeDefinitions.HitPoints) - ally.CurrentHitPoints;
                var amount = System.Math.Min(remaining, missing);

                if (amount <= 0)
                {
                    continue;
                }

                ally.ReceiveHealing(amount, true, caster.Guid);
                remaining -= amount;
            }

            yield break;
        }
    }
}
