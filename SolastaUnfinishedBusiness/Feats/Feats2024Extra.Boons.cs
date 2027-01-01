using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Feats;

// The Epic Boon feats of the 2024 Player's Handbook, taken at level 19 and above.
// Their ability score increase goes up to 30, so it raises the maximum of the score as well.
internal static partial class Feats2024Extra
{
    // every Epic Boon feat and group, enabled once for existing settings so the level 19 choice is not empty
    internal static readonly List<string> BoonFeatNames = ["FeatGroupEpicBoon"];

    private static readonly string[] AllAbilities = ["Str", "Dex", "Con", "Int", "Wis", "Cha"];
    private static readonly Dictionary<string, FeatureDefinition> BoonAsiFeatures = new();

    private static readonly Func<FeatDefinition, RulesetCharacterHero, (bool result, string output)> IsLevel19 =
        (_, hero) =>
        {
            var guiFormat = Gui.Format("Tooltip/&PreReqIsWithLevel", string.Empty, "19");

            return hero.ClassesHistory.Count >= 19 ? (true, guiFormat) : (false, Gui.Colorize(guiFormat, Gui.ColorFailure));
        };

    private static void BuildBoons(List<FeatDefinition> feats)
    {
        var groups = new List<FeatDefinition>
        {
            BuildBoonOfCombatProwess(feats),
            BuildBoonOfDimensionalTravel(feats),
            BuildBoonOfFate(feats),
            BuildBoonOfFortitude(feats),
            BuildBoonOfIrresistibleOffense(feats),
            BuildBoonOfRecovery(feats),
            BuildBoonOfSkill(feats),
            BuildBoonOfSpeed(feats),
            BuildBoonOfSpellRecall(feats),
            BuildBoonOfTheNightSpirit(feats),
            BuildBoonOfTruesight(feats)
        };

        Feats2024Set.Add(GroupFeats.MakeGroup("FeatGroupEpicBoon", null, [.. groups]));
    }

    private static FeatureDefinition GetBoonAsi(string suffix, string attribute)
    {
        if (!BoonAsiFeatures.TryGetValue(suffix, out var feature))
        {
            feature = FeatureDefinitionBuilder
                .Create($"CustomCodeFeatBoonAsi{suffix}")
                .SetGuiPresentationNoContent(true)
                .AddCustomSubFeatures(new CustomLevelUpLogicBoonAsi(attribute))
                .AddToDB();

            BoonAsiFeatures.Add(suffix, feature);
        }

        return feature;
    }

    private sealed class CustomLevelUpLogicBoonAsi(string attribute) : ICustomLevelUpLogic
    {
        public void ApplyFeature(RulesetCharacterHero hero, string tag)
        {
            hero.ModifyAttributeAndMax(attribute, 1);
            hero.RefreshAll();
        }

        public void RemoveFeature(RulesetCharacterHero hero, string tag)
        {
            hero.ModifyAttributeAndMax(attribute, -1);
            hero.RefreshAll();
        }
    }

    // one feat per ability score that can be increased, plus the group that offers them
    private static FeatDefinition BuildBoon(
        List<FeatDefinition> feats,
        string name,
        string[] suffixes,
        Func<(string Suffix, string Attribute), FeatureDefinition[]> extraFeatures,
        Action<FeatDefinitionWithPrerequisitesBuilder> customize = null)
    {
        var variants = new List<FeatDefinition>();

        foreach (var (suffix, attribute, _) in Abilities.Where(x => suffixes.Contains(x.Suffix)))
        {
            var builder = FeatDefinitionWithPrerequisitesBuilder
                .Create($"FeatBoonOf{name}{suffix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures([GetBoonAsi(suffix, attribute), .. extraFeatures((suffix, attribute))])
                .SetValidators(IsLevel19)
                .SetFeatFamily($"BoonOf{name}");

            customize?.Invoke(builder);

            variants.Add(builder.AddToDB());
        }

        feats.AddRange(variants);
        BoonFeatNames.AddRange(variants.Select(x => x.Name));
        BoonFeatNames.Add($"FeatGroupBoonOf{name}");

        return Feats2024Set.Add(GroupFeats.MakeGroupWithPreRequisite(
            $"FeatGroupBoonOf{name}", $"BoonOf{name}", IsLevel19, [.. variants]));
    }

    private static void InflictMarker(RulesetCharacter character, ConditionDefinition condition)
    {
        character.InflictCondition(
            condition.Name,
            DurationType.Round,
            1,
            TurnOccurenceType.StartOfTurn,
            AttributeDefinitions.TagEffect,
            character.guid,
            character.CurrentFaction.Name,
            1,
            condition.Name,
            0,
            0,
            0);
    }

    #region Combat Prowess

    private static FeatDefinition BuildBoonOfCombatProwess(List<FeatDefinition> feats)
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureFeatBoonOfCombatProwessPeerlessAim")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new TryAlterOutcomeAttackPeerlessAim(feature));

        return BuildBoon(feats, "CombatProwess", AllAbilities, _ => [feature]);
    }

    private sealed class TryAlterOutcomeAttackPeerlessAim(FeatureDefinition feature) : ITryAlterOutcomeAttack
    {
        private const string Key = "PeerlessAim";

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
                action.AttackRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !attacker.OnceInMyTurnIsValid(Key))
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                Key,
                "CustomReactionPeerlessAimDescription".Localized(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                attacker.UsedSpecialFeatures.TryAdd(Key, 0);

                if (action.AttackSuccessDelta < 0)
                {
                    action.AttackSuccessDelta = 0;
                }

                action.AttackRollOutcome = RollOutcome.Success;
                attacker.RulesetCharacter.LogCharacterUsedFeature(feature);
            }
        }
    }

    #endregion

    #region Dimensional Travel

    private static FeatDefinition BuildBoonOfDimensionalTravel(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfDimensionalTravel";

        var conditionReady = ConditionDefinitionBuilder
            .Create($"Condition{NAME}BlinkStepsReady")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        // 30 feet, like Misty Step, once after taking the Attack action or casting a spell with the Magic action
        var powerBlinkSteps = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}BlinkSteps")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpellDefinitions.MistyStep)
                    .Build())
            .AddToDB();

        powerBlinkSteps.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(character => character.HasConditionOfType(conditionReady.Name)),
            new PowerOrSpellFinishedByMeBlinkSteps(conditionReady));

        var featureBlinkSteps = FeatureDefinitionBuilder
            .Create($"Feature{NAME}BlinkSteps")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ActionFinishedByMeBlinkSteps(conditionReady))
            .AddToDB();

        return BuildBoon(feats, "DimensionalTravel", AllAbilities, _ => [powerBlinkSteps, featureBlinkSteps]);
    }

    private sealed class ActionFinishedByMeBlinkSteps(ConditionDefinition conditionReady) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action is CharacterActionAttack ||
                action is CharacterActionCastSpell { ActionId: Id.CastMain })
            {
                InflictMarker(action.ActingCharacter.RulesetCharacter, conditionReady);
            }

            yield break;
        }
    }

    private sealed class PowerOrSpellFinishedByMeBlinkSteps(ConditionDefinition conditionReady)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionReady.Name, out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }

            yield break;
        }
    }

    #endregion

    #region Fate

    private static FeatDefinition BuildBoonOfFate(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfFate";

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}ImproveFate")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .AddToDB();

        var handler = new TryAlterOutcomeBoonOfFate(power);

        power.AddCustomSubFeatures(ModifyPowerVisibility.Hidden, handler);

        return BuildBoon(feats, "Fate", AllAbilities, _ => [power]);
    }

    // 2d4 added to or subtracted from the attack roll or saving throw of a creature within 60 feet
    private sealed class TryAlterOutcomeBoonOfFate(FeatureDefinitionPower power)
        : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        private const int RangeInCells = 12;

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
            var usablePower = PowerProvider.Get(power, rulesetHelper);

            if (action.AttackRollOutcome is not (RollOutcome.Failure or RollOutcome.Success) ||
                rulesetHelper.IsIncapacitated ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0 ||
                !IsInRangeAndPerceived(helper, attacker) ||
                !IsInRangeAndPerceived(helper, defender))
            {
                yield break;
            }

            // allies missing are helped, enemies hitting allies are hindered
            var bonus = attacker.Side == helper.Side;

            if (!bonus && defender.Side != helper.Side)
            {
                yield break;
            }

            if (bonus ? action.AttackRollOutcome != RollOutcome.Failure : action.AttackRollOutcome != RollOutcome.Success)
            {
                yield break;
            }

            // only offered when 2d4 can change the outcome
            if (bonus ? action.AttackSuccessDelta + 8 < 0 : action.AttackSuccessDelta - 8 >= 0)
            {
                yield break;
            }

            yield return helper.MyReactToSpendPower(
                usablePower,
                attacker,
                "BoonFateAttack",
                "SpendPowerBoonFateAttackDescription".Formatted(Category.Reaction, attacker.Name, defender.Name),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                usablePower.Consume();

                var roll = Roll2D4(rulesetHelper);
                var change = bonus ? roll : -roll;

                action.AttackSuccessDelta += change;
                action.AttackRollOutcome = action.AttackSuccessDelta >= 0 ? RollOutcome.Success : RollOutcome.Failure;

                rulesetHelper.LogCharacterUsedPower(
                    power,
                    "Feedback/&BoonOfFateRoll",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, change.ToString("+#;-#"))]);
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

            if (rulesetHelper.IsIncapacitated ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0 ||
                (helper != defender && !IsInRangeAndPerceived(helper, defender)))
            {
                yield break;
            }

            // allies failing are helped, enemies succeeding are hindered
            var bonus = defender.Side == helper.Side;

            if (bonus
                    ? savingThrowData.SaveOutcome != RollOutcome.Failure || savingThrowData.SaveOutcomeDelta + 8 < 0
                    : savingThrowData.SaveOutcome != RollOutcome.Success || savingThrowData.SaveOutcomeDelta - 8 >= 0)
            {
                yield break;
            }

            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                "BoonFateSaving",
                "SpendPowerBoonFateSavingDescription".Formatted(
                    Category.Reaction, defender.Name, attacker?.Name ?? ReactionRequestCustom.EnvTitle,
                    savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                usablePower.Consume();

                var roll = Roll2D4(rulesetHelper);
                var change = bonus ? roll : -roll;

                savingThrowData.SaveOutcomeDelta += change;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                rulesetHelper.LogCharacterUsedPower(
                    power,
                    "Feedback/&BoonOfFateRoll",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, change.ToString("+#;-#"))]);
            }
        }

        private static bool IsInRangeAndPerceived(GameLocationCharacter helper, GameLocationCharacter target)
        {
            return helper == target ||
                   (helper.IsWithinRange(target, RangeInCells) && helper.CanPerceiveTarget(target));
        }

        private static int Roll2D4(RulesetCharacter character)
        {
            var total = 0;

            for (var i = 0; i < 2; i++)
            {
                total += ((RulesetActor)character).RollDie(
                    DieType.D4, RollContext.None, false, AdvantageType.None, out _, out _);
            }

            return total;
        }
    }

    #endregion

    #region Fortitude

    private static FeatDefinition BuildBoonOfFortitude(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfFortitude";

        var attributeModifier = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}FortifiedHealth")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(
                FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                AttributeDefinitions.HitPoints, 40)
            .AddToDB();

        var conditionUsed = ConditionDefinitionBuilder
            .Create($"Condition{NAME}FortifiedHealthUsed")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var featureExtraHealing = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ExtraHealing")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new HealingAppliedOnMeFortitude(conditionUsed))
            .AddToDB();

        return BuildBoon(feats, "Fortitude", AllAbilities, _ => [attributeModifier, featureExtraHealing]);
    }

    private sealed class HealingAppliedOnMeFortitude(ConditionDefinition conditionUsed) : IHealingAppliedOnMe
    {
        public void OnHealingAppliedOnMe(RulesetCharacter healer, RulesetCharacter target, int healedAmount)
        {
            if (target.HasConditionOfType(conditionUsed.Name))
            {
                return;
            }

            var constitution = target.TryGetAttributeValue(AttributeDefinitions.Constitution);
            var modifier = AttributeDefinitions.ComputeAbilityScoreModifier(constitution);

            if (modifier <= 0)
            {
                return;
            }

            InflictMarker(target, conditionUsed);
            target.ReceiveHealing(modifier, true, target.guid);
        }
    }

    #endregion

    #region Irresistible Offense

    private static FeatDefinition BuildBoonOfIrresistibleOffense(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfIrresistibleOffense";

        var featureOvercome = FeatureDefinitionBuilder
            .Create($"Feature{NAME}OvercomeDefenses")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyDamageAffinityOvercomeDefenses())
            .AddToDB();

        return BuildBoon(
            feats,
            "IrresistibleOffense",
            ["Str", "Dex"],
            x =>
            [
                featureOvercome,
                FeatureDefinitionBuilder
                    .Create($"Feature{NAME}OverwhelmingStrike{x.Suffix}")
                    .SetGuiPresentation($"Feature{NAME}OverwhelmingStrike", Category.Feature)
                    .AddCustomSubFeatures(new PhysicalAttackBeforeHitConfirmedOverwhelmingStrike(x.Attribute))
                    .AddToDB()
            ]);
    }

    private sealed class ModifyDamageAffinityOvercomeDefenses : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor attacker, RulesetActor defender, List<FeatureDefinition> features)
        {
            features.RemoveAll(x =>
                x is IDamageAffinityProvider
                {
                    DamageAffinityType: DamageAffinityType.Resistance,
                    DamageType: DamageTypeBludgeoning or DamageTypePiercing or DamageTypeSlashing
                });
        }
    }

    private sealed class PhysicalAttackBeforeHitConfirmedOverwhelmingStrike(string attribute)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            var damageForm = actualEffectForms.FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage);

            if (!criticalHit || damageForm == null)
            {
                yield break;
            }

            var score = attacker.RulesetCharacter.TryGetAttributeValue(attribute);

            actualEffectForms.Add(EffectFormBuilder.DamageForm(damageForm.DamageForm.DamageType, bonusDamage: score));
        }
    }

    #endregion

    #region Recovery

    private static FeatDefinition BuildBoonOfRecovery(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfRecovery";

        var powerLastStand = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}LastStand")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        powerLastStand.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new OnReducedToZeroHpByEnemyLastStand(powerLastStand));

        var conditionVitality = ConditionDefinitionBuilder
            .Create($"Condition{NAME}RecoverVitality")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        // the pool of ten d10 is spent one die for each use
        var powerRecoverVitality = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}RecoverVitality")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.CureWounds)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest, 1, 10)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionVitality))
                    .Build())
            .AddToDB();

        powerRecoverVitality.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(character => character.MissingHitPoints > 0),
            new PowerOrSpellFinishedByMeRecoverVitality(powerRecoverVitality));

        return BuildBoon(feats, "Recovery", AllAbilities, _ => [powerLastStand, powerRecoverVitality]);
    }

    private sealed class OnReducedToZeroHpByEnemyLastStand(FeatureDefinitionPower powerLastStand)
        : IOnReducedToZeroHpByEnemy
    {
        public IEnumerator HandleReducedToZeroHpByEnemy(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var rulesetCharacter = defender.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerLastStand, rulesetCharacter);

            if (rulesetCharacter.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return defender.MyReactToSpendPower(
                usablePower,
                attacker,
                "BoonLastStand",
                reactionValidated: ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                usablePower.Consume();

                var hitPoints = Math.Max(1, rulesetCharacter.TryGetAttributeValue(AttributeDefinitions.HitPoints) / 2);

                defender.MyExecuteActionStabilizeAndStandUp(hitPoints);
            }
        }
    }

    private sealed class PowerOrSpellFinishedByMeRecoverVitality(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != power)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var roll = ((RulesetActor)rulesetCharacter).RollDie(
                DieType.D10, RollContext.HealValueRoll, false, AdvantageType.None, out _, out _);

            EffectHelpers.StartVisualEffect(
                action.ActingCharacter, action.ActingCharacter,
                SpellDefinitions.CureWounds, EffectHelpers.EffectType.Effect);
            rulesetCharacter.ReceiveHealing(roll, true, rulesetCharacter.guid);
        }
    }

    #endregion

    #region Skill

    private static FeatDefinition BuildBoonOfSkill(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfSkill";

        var proficiency = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{NAME}AllAroundAdept")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(
                ProficiencyType.Skill,
                [.. DatabaseRepository.GetDatabase<SkillDefinition>().Select(x => x.Name)])
            .AddToDB();

        var pointPool = FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{NAME}Expertise")
            .SetGuiPresentation(Category.Feature)
            .SetPool(HeroDefinitions.PointsPoolType.Expertise, 1)
            .AddToDB();

        return BuildBoon(feats, "Skill", AllAbilities, _ => [proficiency, pointPool]);
    }

    #endregion

    #region Speed

    private static FeatDefinition BuildBoonOfSpeed(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfSpeed";

        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}Quickness")
            .SetGuiPresentation(Category.Feature)
            .SetBaseSpeedAdditiveModifier(6)
            .AddToDB();

        var actionAffinity = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}EscapeArtist")
            .SetGuiPresentation(Category.Feature)
            .SetAuthorizedActions(Id.DisengageBonus)
            .AddCustomSubFeatures(new ActionFinishedByMeEscapeArtist())
            .AddToDB();

        return BuildBoon(feats, "Speed", AllAbilities, _ => [movementAffinity, actionAffinity]);
    }

    // Disengage taken as a Bonus Action also ends the Grappled condition on you
    private sealed class ActionFinishedByMeEscapeArtist : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action.ActionId != Id.DisengageBonus)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, "ConditionGrappleTarget", out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }
        }
    }

    #endregion

    #region Spell Recall

    private static FeatDefinition BuildBoonOfSpellRecall(List<FeatDefinition> feats)
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureFeatBoonOfSpellRecallFreeCasting")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new PowerOrSpellFinishedByMeFreeCasting(feature));

        return BuildBoon(
            feats,
            "SpellRecall",
            ["Int", "Wis", "Cha"],
            _ => [feature],
            builder => builder.SetMustCastSpellsPrerequisite());
    }

    private sealed class PowerOrSpellFinishedByMeFreeCasting(FeatureDefinition feature) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.ActionParams.RulesetEffect is not RulesetEffectSpell spell ||
                spell.SpellDefinition.SpellLevel == 0 ||
                spell.SlotLevel is < 1 or > 4 ||
                spell.OriginItem != null ||
                spell.SpellRepertoire == null)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var roll = ((RulesetActor)rulesetCharacter).RollDie(
                DieType.D4, RollContext.None, false, AdvantageType.None, out _, out _);

            if (roll != spell.SlotLevel)
            {
                yield break;
            }

            var repertoire = spell.SpellRepertoire;

            if (!repertoire.usedSpellsSlots.TryGetValue(spell.SlotLevel, out var used) || used <= 0)
            {
                yield break;
            }

            repertoire.usedSpellsSlots[spell.SlotLevel] = used - 1;
            repertoire.RepertoireRefreshed?.Invoke(repertoire);
            rulesetCharacter.LogCharacterActivatesAbility(
                feature.GuiPresentation.Title,
                "Feedback/&RecoverSpellSlotOfLevel",
                extra: [(ConsoleStyleDuplet.ParameterType.Positive, spell.SlotLevel.ToString())]);
        }
    }

    #endregion

    #region Night Spirit

    private static FeatDefinition BuildBoonOfTheNightSpirit(List<FeatDefinition> feats)
    {
        const string NAME = "FeatBoonOfTheNightSpirit";

        var powerMergeWithShadows = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}MergeWithShadows")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Invisibility)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionInvisible))
                    .Build())
            .AddToDB();

        powerMergeWithShadows.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(character => ValidatorsCharacter.IsNotInBrightLight(character)));

        var resistances = new[]
            {
                DamageAffinityAcidResistance, DamageAffinityBludgeoningResistanceTrue,
                DamageAffinityColdResistance, DamageAffinityFireResistance, DamageAffinityForceDamageResistance,
                DamageAffinityLightningResistance, DamageAffinityNecroticResistance,
                DamageAffinityPiercingResistanceTrue, DamageAffinityPoisonResistance,
                DamageAffinitySlashingResistanceTrue, DamageAffinityThunderResistance
            }
            .Select(x => (FeatureDefinition)FeatureDefinitionDamageAffinityBuilder
                .Create(x, $"{x.Name}{NAME}ShadowyForm")
                .SetGuiPresentationNoContent(true)
                .AddCustomSubFeatures(ValidatorsCharacter.IsNotInBrightLight)
                .AddToDB())
            .ToArray();

        var featureSetShadowyForm = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{NAME}ShadowyForm")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(resistances)
            .AddToDB();

        return BuildBoon(feats, "TheNightSpirit", AllAbilities, _ => [powerMergeWithShadows, featureSetShadowyForm]);
    }

    #endregion

    #region Truesight

    private static FeatDefinition BuildBoonOfTruesight(List<FeatDefinition> feats)
    {
        var sense = FeatureDefinitionSenseBuilder
            .Create("SenseFeatBoonOfTruesight")
            .SetGuiPresentation("FeatureFeatBoonOfTruesightTruesight", Category.Feature)
            .SetSense(SenseMode.Type.Truesight, 12)
            .AddToDB();

        return BuildBoon(feats, "Truesight", AllAbilities, _ => [sense]);
    }

    #endregion
}
