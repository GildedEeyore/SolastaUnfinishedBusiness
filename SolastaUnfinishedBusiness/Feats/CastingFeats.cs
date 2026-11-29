using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static FeatureDefinitionSavingThrowAffinity;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

// Cold Caster (Forgotten Realms - Heroes of Faerun), Clearcasting and Fingers of Frost (World of Warcraft)
internal static class CastingFeats
{
    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        var groupColdCaster = BuildColdCaster(feats);
        var featClearcasting = BuildClearcasting();
        var featFingersOfFrost = BuildFingersOfFrost();

        feats.AddRange(featClearcasting, featFingersOfFrost);

        GroupFeats.FeatGroupSpellCombat.AddFeats(groupColdCaster, featClearcasting, featFingersOfFrost);
    }

    private static bool HasColdDamage(IEnumerable<EffectForm> effectForms)
    {
        return effectForms.Any(x =>
            x.FormType == EffectForm.EffectFormType.Damage && x.DamageForm.DamageType == DamageTypeCold);
    }

    // true when the magic effect is resolved with an attack roll
    private static bool IsAttackRoll(RulesetEffect rulesetEffect)
    {
        return rulesetEffect?.EffectDescription.RangeType is RangeType.MeleeHit or RangeType.RangeHit;
    }

    // once per turn, which isn't a restriction outside combat
    private static string GetOncePerTurnKey(string key)
    {
        var battle = Gui.Battle;

        return battle == null ? null : $"{key}{battle.CurrentRound}{battle.ActiveContender?.Guid}";
    }

    #region Cold Caster

    private static FeatDefinition BuildColdCaster(List<FeatDefinition> feats)
    {
        const string NAME = "FeatColdCaster";
        const string FAMILY = "ColdCaster";

        // Frostbite: the target subtracts 1d4 from its next saving throw
        var conditionFrostbite = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Frostbite")
            .SetGuiPresentation(Category.Condition, DatabaseHelper.ConditionDefinitions.ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{NAME}Frostbite")
                    .SetGuiPresentationNoContent(true)
                    .SetModifiers(ModifierType.RemoveDice, DieType.D4, 1, false,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.SavingThrow)
            .AddToDB();

        var featureFrostbite = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Frostbite")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new FrostbiteColdCaster(conditionFrostbite, $"Feature{NAME}Frostbite"))
            .AddToDB();

        var castingAbilities = new List<(string, FeatureDefinition, string)>
        {
            (AttributeDefinitions.Intelligence, AttributeModifierCreed_Of_Pakri, "Int"),
            (AttributeDefinitions.Wisdom, AttributeModifierCreed_Of_Maraike, "Wis"),
            (AttributeDefinitions.Charisma, AttributeModifierCreed_Of_Solasta, "Cha")
        };

        var groupFeats = new List<FeatDefinition>();

        foreach (var (castingAbility, attributeIncrease, postfix) in castingAbilities)
        {
            // cantrip only repertoire that learns one Wizard cantrip (Ray of Frost, or another if it's already known)
            var castSpell = FeatureDefinitionCastSpellBuilder
                .Create(DatabaseHelper.FeatureDefinitionCastSpells.CastSpellGnomeShadow, $"CastSpell{NAME}{postfix}")
                .SetGuiPresentation($"CastSpell{NAME}", Category.Feature)
                .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
                .SetSpellCastingAbility(castingAbility)
                .SetSpellKnowledge(SpellKnowledge.Selection)
                .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                .AddCustomSubFeatures(new FeatHelpers.SpellTag(FAMILY))
                .SetSpellList(DatabaseHelper.SpellListDefinitions.SpellListWizard)
                .AddToDB();

            var pointPool = FeatureDefinitionPointPoolBuilder
                .Create($"PointPool{NAME}{postfix}")
                .SetGuiPresentationNoContent(true)
                .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Cantrip, 1, null, FAMILY)
                .AddToDB();

            groupFeats.Add(FeatDefinitionWithPrerequisitesBuilder
                .Create($"{NAME}{postfix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures(attributeIncrease, castSpell, pointPool, featureFrostbite)
                .SetValidators(ValidatorsFeat.IsLevel4)
                .SetFeatFamily(FAMILY)
                .AddToDB());
        }

        feats.AddRange(groupFeats);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupColdCaster", FAMILY, ValidatorsFeat.IsLevel4, [.. groupFeats]);
    }

    private sealed class FrostbiteColdCaster(ConditionDefinition conditionFrostbite, string usageKey)
        : IMagicEffectBeforeHitConfirmedOnEnemy, IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            if (IsAttackRoll(rulesetEffect))
            {
                Apply(attacker, defender, actualEffectForms);
            }

            yield break;
        }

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
            Apply(attacker, defender, actualEffectForms);

            yield break;
        }

        private void Apply(
            GameLocationCharacter attacker, GameLocationCharacter defender, List<EffectForm> actualEffectForms)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                !HasColdDamage(actualEffectForms) ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionFrostbite.Name))
            {
                return;
            }

            var key = GetOncePerTurnKey(usageKey);

            if (key != null)
            {
                if (!attacker.OncePerTurnIsValid(key))
                {
                    return;
                }

                attacker.UsedSpecialFeatures.TryAdd(key, 0);
            }

            rulesetAttacker.LogCharacterActivatesAbility(string.Empty, "Feedback/&FeatColdCasterFrostbiteLine");
            rulesetDefender.InflictCondition(
                conditionFrostbite.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionFrostbite.Name,
                0,
                0,
                0);
        }
    }

    #endregion

    #region Clearcasting

    private static FeatDefinition BuildClearcasting()
    {
        const string NAME = "FeatClearcasting";

        var featureClearcasting = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ClearcastingBehavior())
            .AddToDB();

        // Force Adept: 1s on the damage dice of spells that deal force damage count as 2s
        var featureForceAdept = FeatureDefinitionDieRollModifierBuilder
            .Create($"DieRollModifier{NAME}ForceAdept")
            .SetGuiPresentation($"Feature{NAME}ForceAdept", Category.Feature)
            .SetModifiers(RollContext.MagicDamageValueRoll, 0, 2, 0, $"Feedback/&{NAME}ForceAdeptRoll")
            .AddCustomSubFeatures(new ValidateDieRollModifierForceAdept())
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Pakri, featureClearcasting, featureForceAdept)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private sealed class ValidateDieRollModifierForceAdept : IValidateDieRollModifier
    {
        public bool CanModifyRoll(
            RulesetCharacter character, List<FeatureDefinition> features, List<string> damageTypes)
        {
            return damageTypes.Contains(DamageTypeForce);
        }
    }

    private sealed class ClearcastingBehavior : IMagicEffectBeforeHitConfirmedOnEnemy, IMagicEffectFinishedByMe
    {
        private const string Clearcasting = "Clearcasting";

        // a spell attack roll critical hit seen by the caster, handled once the spell is finished
        private readonly Dictionary<ulong, GameLocationCharacter> _criticalTargets = new();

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

            if (criticalHit &&
                rulesetAttacker != null &&
                rulesetEffect is RulesetEffectSpell &&
                IsAttackRoll(rulesetEffect))
            {
                _criticalTargets.TryAdd(rulesetAttacker.guid, defender);
            }

            yield break;
        }

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker == null ||
                !_criticalTargets.TryGetValue(rulesetAttacker.guid, out var defender))
            {
                yield break;
            }

            _criticalTargets.Remove(rulesetAttacker.guid);

            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } ||
                rulesetAttacker.IsDeadOrDyingOrUnconscious ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.CanReact())
            {
                yield break;
            }

            var cantrips = GetValidCantrips(attacker, defender);

            if (cantrips.Count == 0)
            {
                yield break;
            }

            (SpellDefinition cantrip, GameLocationCharacter target) selected = default;

            // one prompt listing every cantrip that can be cast
            yield return attacker.MyReactToSelectOption(
                attacker,
                Clearcasting,
                Gui.Format($"Reaction/&CustomReaction{Clearcasting}Description", defender.Name),
                cantrips.Select(x => (x.cantrip.FormatTitle(), true)).ToList(),
                option => selected = cantrips[option]);

            if (selected.cantrip == null ||
                !rulesetAttacker.CanCastCantrip(selected.cantrip, out var spellRepertoire))
            {
                yield break;
            }

            attacker.SpendActionType(ActionType.Reaction);

            var actionParams = new CharacterActionParams(attacker, Id.CastNoCost)
            {
                ActionModifiers = { new ActionModifier() }, TargetCharacters = { selected.target }
            };

            attacker.MyExecuteActionCastNoCost(selected.cantrip, 0, actionParams, spellRepertoire);
        }

        // known cantrips that take an action to cast and can be cast now, harmful ones at the creature that was hit
        private static List<(SpellDefinition cantrip, GameLocationCharacter target)> GetValidCantrips(
            GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var battleManager = ServiceRepository.GetService<IGameLocationBattleService>() as GameLocationBattleManager;
            var rulesetAttacker = attacker.RulesetCharacter;
            var result = new List<(SpellDefinition, GameLocationCharacter)>();

            if (!battleManager || rulesetAttacker is not RulesetCharacterHero)
            {
                return result;
            }

            var cantrips = rulesetAttacker.SpellRepertoires
                .SelectMany(x => x.KnownCantrips.Concat(x.ExtraSpellsByTag.SelectMany(y => y.Value)))
                .Where(x => x.SpellLevel == 0 && !x.SpellsBundle && x.ActivationTime == ActivationTime.Action)
                .Distinct();

            foreach (var cantrip in cantrips)
            {
                var effectDescription = cantrip.EffectDescription;

                if (!rulesetAttacker.CanCastCantrip(cantrip, out _))
                {
                    continue;
                }

                var harmful = effectDescription.TargetSide == Side.Enemy ||
                              effectDescription.HasFormOfType(EffectForm.EffectFormType.Damage);

                if (!harmful)
                {
                    // beneficial or utility cantrips, like Light, are cast on the caster
                    result.Add((cantrip, attacker));

                    continue;
                }

                if (effectDescription.TargetType is not (TargetType.Individuals or TargetType.IndividualsUnique))
                {
                    continue;
                }

                var attackParams = new BattleDefinitions.AttackEvaluationParams();

                attackParams.FillForMagic(
                    attacker,
                    attacker.LocationPosition,
                    effectDescription,
                    cantrip.Name,
                    defender,
                    defender.LocationPosition,
                    new ActionModifier());

                if (battleManager.IsValidAttackForReadiedAction(attackParams, false, CoverType.ThreeQuarter))
                {
                    result.Add((cantrip, defender));
                }
            }

            return result;
        }
    }

    #endregion

    #region Fingers of Frost

    private static FeatDefinition BuildFingersOfFrost()
    {
        const string NAME = "FeatFingersOfFrost";

        var featureColdMastery = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ColdMastery")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ColdMasteryBehavior())
            .AddToDB();

        var featureFrostbite = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Frostbite")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new FrostbiteFingersOfFrost())
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Pakri, featureColdMastery, featureFrostbite)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    // resistance to cold is ignored by any damage the character deals, spells and weapons alike
    private sealed class ColdMasteryBehavior : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            // also called for the owner as the defender, so only the attacker that has the feature counts
            if (attacker == null || !attacker.GetSubFeaturesByType<IModifyDamageAffinity>().Contains(this))
            {
                return;
            }

            features.RemoveAll(x =>
                x is IDamageAffinityProvider { DamageAffinityType: DamageAffinityType.Resistance } y &&
                y.DamageType == DamageTypeCold);
        }
    }

    private sealed class FrostbiteFingersOfFrost
        : IMagicEffectBeforeHitConfirmedOnEnemy, IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            Apply(attacker, defender, actualEffectForms);

            yield break;
        }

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
            Apply(attacker, defender, actualEffectForms);

            yield break;
        }

        private static void Apply(
            GameLocationCharacter attacker, GameLocationCharacter defender, List<EffectForm> actualEffectForms)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                !HasColdDamage(actualEffectForms) ||
                !rulesetDefender.HasConditionOfTypeOrSubType(DatabaseHelper.ConditionDefinitions.ConditionRestrained.Name))
            {
                return;
            }

            var proficiencyBonus = rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            actualEffectForms.Add(EffectFormBuilder.DamageForm(DamageTypeCold, proficiencyBonus, DieType.D4));
            rulesetAttacker.LogCharacterActivatesAbility(string.Empty, "Feedback/&FeatFingersOfFrostFrostbiteLine");
        }
    }

    #endregion
}
