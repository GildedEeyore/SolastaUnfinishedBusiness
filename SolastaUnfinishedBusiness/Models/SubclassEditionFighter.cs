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
// Deviations: Relentless regains one Superiority Die at the start of each turn (the game spends a die for a
// maneuver, it can't roll a d8 instead), Know Your Enemy cannot be restored with a Superiority Die, Student of
// War grants no Artisan's Tools (the game has no tool proficiencies to pick), War Bond is not built (nothing in
// the game disarms a hero or summons an item) and Improved War Magic gives a bonus attack after any spell instead
// of replacing two attacks with a level 1 or 2 spell.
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

        power.AddCustomSubFeatures(new MagicEffectFinishedByMeKnowYourEnemy(power));

        return power;
    }

    private sealed class MagicEffectFinishedByMeKnowYourEnemy(FeatureDefinitionPower power) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect?.SourceDefinition != power)
            {
                yield break;
            }

            foreach (var target in targets.Where(x => x.RulesetCharacter != null))
            {
                SubclassEditionRanger.LogAffinities(attacker, target, power);
            }
        }
    }

    // once per turn a maneuver doesn't cost a Superiority Die: a die is regained at the start of each turn
    internal static FeatureDefinition BuildRelentless()
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureMartialTacticianRelentless")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new CharacterTurnStartListenerRelentless(feature));

        return feature;
    }

    private sealed class CharacterTurnStartListenerRelentless(FeatureDefinition feature) : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter character)
        {
            var rulesetCharacter = character.RulesetCharacter;
            var usablePower = PowerProvider.Get(GambitsBuilders.GambitPool, rulesetCharacter);
            var maxUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);

            // cannot call RepayUse() here as a dynamic pool
            usablePower.remainingUses++;

            if (usablePower.remainingUses > maxUses)
            {
                usablePower.remainingUses = maxUses;
            }
            else
            {
                rulesetCharacter.LogCharacterUsedFeature(feature);
            }
        }
    }

    //
    // Eldritch Knight
    //

    internal static FeatureDefinition BuildImprovedWarMagic()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialSpellShieldImprovedWarMagic")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(CommonBuilders.PowerCasterFightingWarMagic)
            .AddToDB();
    }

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
