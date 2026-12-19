using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Subclasses.Builders;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Battle Master, Eldritch Knight and Psi Warrior features that the 2014 versions don't have
//
// Deviations: Relentless refunds the Superiority Die of the first maneuver each turn that uses the shared pool
// (the game can't roll a d8 instead) and War Bond is not built (nothing in the game disarms a hero or summons
// an item).
internal static class SubclassEditionFighter
{
    //
    // Battle Master
    //

    internal static FeatureDefinition BuildStudentOfWar()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialTacticianStudentOfWar")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionPointPoolBuilder
                    .Create("PointPoolTacticianStudentOfWarSkill")
                    .SetGuiPresentationNoContent(true)
                    .SetPool(HeroDefinitions.PointsPoolType.Skill, 1)
                    .AddToDB(),
                FeatureDefinitionPointPoolBuilder
                    .Create("PointPoolTacticianStudentOfWarTool")
                    .SetGuiPresentationNoContent(true)
                    .SetPool(HeroDefinitions.PointsPoolType.Tool, 1)
                    .RestrictChoices(
                        ToolTypeDefinitions.ArtisanToolSmithToolsType.Name,
                        ToolTypeDefinitions.DisguiseKitType.Name,
                        ToolTypeDefinitions.EnchantingToolType.Name,
                        ToolTypeDefinitions.HerbalismKitType.Name,
                        ToolTypeDefinitions.PoisonersKitType.Name,
                        ToolTypeDefinitions.ScrollKitType.Name,
                        ToolTypeDefinitions.ThievesToolsType.Name)
                    .AddToDB())
            .AddToDB();
    }

    internal static FeatureDefinition BuildKnowYourEnemy()
    {
        var conditionStudied = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetConditionType(ConditionType.Neutral)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.IdentifyCreatures)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionStudied))
                    .Build())
            .AddToDB();

        var conditionRestored = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianKnowYourEnemyRestore")
            .SetGuiPresentation("PowerMartialTacticianKnowYourEnemyRestore", Category.Feature)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        // spend a Superiority Die (no action) to restore the use of Know Your Enemy
        var restore = FeatureDefinitionPowerSharedPoolBuilder
            .Create("PowerMartialTacticianKnowYourEnemyRestore")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.IdentifyCreatures)
            .SetSharedPool(ActivationTime.NoCost, GambitsBuilders.GambitPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionRestored))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character =>
                    character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) == 0))
            .AddToDB();

        power.AddCustomSubFeatures(new MagicEffectFinishedByMeKnowYourEnemy(power, restore));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power, restore)
            .AddToDB();
    }

    private sealed class MagicEffectFinishedByMeKnowYourEnemy(
        FeatureDefinitionPower power,
        FeatureDefinitionPower restore) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var source = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (source == restore)
            {
                var rulesetCharacter = attacker.RulesetCharacter;
                var usablePower = PowerProvider.Get(power, rulesetCharacter);

                usablePower.remainingUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);
                rulesetCharacter.LogCharacterUsedFeature(restore);

                yield break;
            }

            if (source != power)
            {
                yield break;
            }

            foreach (var target in targets.Where(x => x.RulesetCharacter != null))
            {
                SubclassEditionRanger.LogAffinities(attacker, target, power);
            }
        }
    }

    // once per turn, when a maneuver spends a Superiority Die the die is refunded
    internal static FeatureDefinition BuildRelentless()
    {
        var conditionUsed = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianRelentlessUsed")
            .SetGuiPresentation("FeatureMartialTacticianRelentless", Category.Feature)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create("FeatureMartialTacticianRelentless")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeRelentless(feature, conditionUsed));

        return feature;
    }

    private sealed class MagicEffectFinishedByMeRelentless(
        FeatureDefinition feature,
        ConditionDefinition conditionUsed) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCharacter = attacker.RulesetCharacter;

            if (Gui.Battle == null ||
                action.ActionParams.RulesetEffect?.SourceDefinition is not FeatureDefinitionPowerSharedPool power ||
                power.GetUsagePoolPower() != GambitsBuilders.GambitPool ||
                rulesetCharacter.HasConditionOfType(conditionUsed.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(GambitsBuilders.GambitPool, rulesetCharacter);
            var maxUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);

            if (usablePower.remainingUses >= maxUses)
            {
                yield break;
            }

            // cannot call RepayUse() here as a dynamic pool
            usablePower.remainingUses++;

            rulesetCharacter.InflictCondition(
                conditionUsed.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionUsed.Name,
                0,
                0,
                0);

            rulesetCharacter.LogCharacterUsedFeature(feature);
        }
    }

    //
    // Eldritch Knight
    //

    internal static FeatureDefinition BuildImprovedWarMagic()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureMartialSpellShieldImprovedWarMagic")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new AttackReplaceWithSpell())
            .AddToDB();
    }

    private sealed class AttackReplaceWithSpell : IAttackReplaceWithSpell;

    // after Action Surge: teleport up to 30 feet to an unoccupied space you can see
    internal static FeatureDefinition BuildArcaneCharge()
    {
        const string Name = "MartialSpellShieldArcaneCharge";

        var conditionReady = ConditionDefinitionBuilder
            .Create($"Condition{Name}Ready")
            .SetGuiPresentation($"Power{Name}", Category.Feature, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var powerTeleport = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder.MotionForm(MotionForm.MotionType.TeleportToDestination),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionReady, ConditionForm.ConditionOperation.Remove)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.MistyStep)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character => character.HasConditionOfType(conditionReady.Name)))
            .AddToDB();

        var feature = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerTeleport)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeArcaneCharge(conditionReady));

        return feature;
    }

    private sealed class MagicEffectFinishedByMeArcaneCharge(ConditionDefinition conditionReady)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var baseDefinition = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (!baseDefinition || !baseDefinition.Name.StartsWith("PowerFighterActionSurge"))
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionReady.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionReady.Name,
                0,
                0,
                0);
        }
    }

    //
    // Psi Warrior (the mod's Force Knight)
    //

    private const string PsionicInitiate = "PowerMartialForceKnightPsionicInitiate";

    // Psionic Energy Dice: 4 at level 3, 6 at 5, 8 at 9, 8 at 11, 10 at 13 and 12 at 17 (the die size is
    // switched in MartialForceKnight)
    internal static FeatureDefinition[] BuildPsionicEnergyDice(FeatureDefinitionPower pool)
    {
        return
        [
            Build(pool, 3, 1),
            Build(pool, 5, 2),
            Build(pool, 9, 2),
            Build(pool, 13, 2),
            Build(pool, 17, 2)
        ];

        static FeatureDefinition Build(FeatureDefinitionPower power, int level, int dice)
        {
            return FeatureDefinitionPowerUseModifierBuilder
                .Create($"PowerUseModifierMartialForceKnightPsionicInitiate2024{level:00}")
                .SetGuiPresentationNoContent(true)
                .SetFixedValue(power, dice)
                .AddToDB();
        }
    }

    internal static int[] PsionicEnergyDiceLevels2024 => [3, 5, 9, 13, 17];

    // Guarded Mind: Resistance to Psychic damage and a Psionic Energy Die ends Charmed and Frightened
    internal static FeatureDefinition BuildGuardedMind()
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureMartialForceKnightGuardedMind")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        feature.AddCustomSubFeatures(new CharacterTurnStartListenerGuardedMind(feature));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialForceKnightGuardedMind")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(FeatureDefinitionDamageAffinitys.DamageAffinityPsychicResistance, feature)
            .AddToDB();
    }

    private sealed class CharacterTurnStartListenerGuardedMind(FeatureDefinition feature) : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                return;
            }

            var conditions = rulesetCharacter.AllConditions
                .Where(x =>
                    x.ConditionDefinition.IsSubtypeOf(RuleDefinitions.ConditionCharmed) ||
                    x.ConditionDefinition.IsSubtypeOf(RuleDefinitions.ConditionFrightened))
                .ToList();

            if (conditions.Count == 0)
            {
                return;
            }

            var power = SubclassEditionInventor.Find<FeatureDefinitionPower>(PsionicInitiate);

            if (rulesetCharacter.GetRemainingPowerUses(power) == 0)
            {
                return;
            }

            rulesetCharacter.UpdateUsageForPower(power, 1);

            foreach (var condition in conditions)
            {
                rulesetCharacter.RemoveCondition(condition);
            }

            rulesetCharacter.LogCharacterUsedFeature(feature);
        }
    }
}
