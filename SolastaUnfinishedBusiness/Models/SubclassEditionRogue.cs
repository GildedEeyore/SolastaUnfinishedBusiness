using System.Collections;
using System.Collections.Generic;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Arcane Trickster features on the Arcane Scoundrel definition
internal static class SubclassEditionRogue
{
    private const string Name = "RoguishArcaneScoundrel";
    private const string ConditionMagicalAmbushName = $"Condition{Name}MagicalAmbush";
    private const string ConditionSpellThiefName = $"Condition{Name}SpellThief";

    //
    // Magical Ambush (level 9): a spell cast while Invisible gives its targets Disadvantage on the saving throw
    //

    internal static FeatureDefinition BuildMagicalAmbush()
    {
        var conditionMagicalAmbush = ConditionDefinitionBuilder
            .Create(ConditionMagicalAmbushName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDistracted)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialInterruptions(ConditionInterruption.SavingThrow)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{Name}MagicalAmbush")
                    .SetGuiPresentation(ConditionMagicalAmbushName, Category.Condition, Gui.NoLocalization)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB())
            .AddToDB();

        return FeatureDefinitionBuilder
            .Create($"Feature{Name}MagicalAmbush")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyMagicalAmbush(conditionMagicalAmbush))
            .AddToDB();
    }

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyMagicalAmbush(ConditionDefinition condition)
        : IMagicEffectBeforeHitConfirmedOnEnemy
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetEffect is not { SourceDefinition: SpellDefinition } ||
                rulesetAttacker == null ||
                rulesetDefender == null ||
                rulesetAttacker.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) < 9 ||
                !rulesetAttacker.HasConditionOfTypeOrSubType(ConditionDefinitions.ConditionInvisible.Name) ||
                !attacker.IsOppositeSide(defender.Side))
            {
                yield break;
            }

            rulesetDefender.InflictCondition(
                condition.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    //
    // Spell Thief (level 17): a Reaction when a spell targets you or includes you. The caster makes an Intelligence
    // saving throw against your spell save DC and, on a failure, the spell has no effect on you. The spell isn't stolen
    //

    internal static FeatureDefinition BuildSpellThief()
    {
        var conditionSpellThief = ConditionDefinitionBuilder
            .Create(ConditionSpellThiefName)
            .SetGuiPresentationNoContent(true)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var powerSpellThief = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SpellThief")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 120, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionSpellThief, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetCasterEffectParameters(SpellDefinitions.Counterspell)
                    .Build())
            .AddToDB();

        powerSpellThief.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnMeSpellThief(powerSpellThief, conditionSpellThief));

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SpellThief")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerSpellThief)
            .AddToDB();
    }

    private sealed class MagicEffectBeforeHitConfirmedOnMeSpellThief(
        FeatureDefinitionPower powerSpellThief,
        ConditionDefinition conditionSpellThief) : IMagicEffectBeforeHitConfirmedOnMe
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetDefender = defender.RulesetCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetEffect is not { SourceDefinition: SpellDefinition } ||
                rulesetDefender == null ||
                rulesetAttacker == null ||
                actualEffectForms.Count == 0 ||
                !attacker.IsOppositeSide(defender.Side) ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerSpellThief, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            yield return defender.MyReactToUsePower(
                ActionDefinitions.Id.PowerReaction,
                usablePower,
                [attacker],
                attacker,
                "SpellThief",
                battleManager: battleManager);

            // the caster failed the saving throw: the spell has no effect on the Arcane Trickster
            if (!rulesetAttacker.HasConditionOfType(conditionSpellThief.Name))
            {
                yield break;
            }

            rulesetAttacker.RemoveAllConditionsOfType(conditionSpellThief.Name);
            actualEffectForms.Clear();
        }
    }
}
