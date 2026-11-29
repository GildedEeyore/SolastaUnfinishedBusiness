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

        var spellList = SpellListDefinitionBuilder
            .Create($"SpellList{NAME}")
            .SetGuiPresentationNoContent(true)
            .ClearSpells()
            .SetSpellsAtLevel(0, DatabaseHelper.SpellDefinitions.RayOfFrost)
            .FinalizeSpells()
            .AddToDB();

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
            // same cantrip only repertoire as Arcane Omens, with the ability chosen with the feat
            var castSpell = FeatureDefinitionCastSpellBuilder
                .Create(DatabaseHelper.FeatureDefinitionCastSpells.CastSpellGnomeShadow, $"CastSpell{NAME}{postfix}")
                .SetGuiPresentation($"CastSpell{NAME}", Category.Feature)
                .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
                .SetSpellCastingAbility(castingAbility)
                .SetSpellKnowledge(SpellKnowledge.FixedList)
                .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                .AddCustomSubFeatures(new FeatHelpers.SpellTag(FAMILY))
                .SetSpellList(spellList)
                .AddToDB();

            groupFeats.Add(FeatDefinitionWithPrerequisitesBuilder
                .Create($"{NAME}{postfix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures(attributeIncrease, castSpell, featureFrostbite)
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

            SpellDefinition selectedCantrip = null;

            // one prompt listing every cantrip that can be cast at the creature that was hit
            yield return attacker.MyReactToSelectOption(
                attacker,
                Clearcasting,
                Gui.Format($"Reaction/&CustomReaction{Clearcasting}Description", defender.Name),
                cantrips.Select(x => (x.FormatTitle(), true)).ToList(),
                option => selectedCantrip = cantrips[option]);

            if (selectedCantrip == null ||
                !rulesetAttacker.CanCastCantrip(selectedCantrip, out var spellRepertoire))
            {
                yield break;
            }

            attacker.SpendActionType(ActionType.Reaction);

            var actionParams = new CharacterActionParams(attacker, Id.CastNoCost)
            {
                ActionModifiers = { new ActionModifier() }, TargetCharacters = { defender }
            };

            attacker.MyExecuteActionCastNoCost(selectedCantrip, 0, actionParams, spellRepertoire);
        }

        // ready attack cantrips that take an action to cast, hit one creature and reach the creature that was hit
        private static List<SpellDefinition> GetValidCantrips(
            GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var battleManager = ServiceRepository.GetService<IGameLocationBattleService>() as GameLocationBattleManager;
            var rulesetAttacker = attacker.RulesetCharacter;
            var cantrips = new List<SpellDefinition>();

            if (!battleManager || rulesetAttacker is not RulesetCharacterHero)
            {
                return cantrips;
            }

            rulesetAttacker.EnumerateReadyAttackCantrips(cantrips);

            cantrips.RemoveAll(cantrip =>
            {
                if (cantrip.ActivationTime != ActivationTime.Action ||
                    cantrip.SpellsBundle ||
                    cantrip.EffectDescription.TargetType is not (TargetType.Individuals or TargetType.IndividualsUnique) ||
                    !rulesetAttacker.CanCastCantrip(cantrip, out _))
                {
                    return true;
                }

                var attackParams = new BattleDefinitions.AttackEvaluationParams();

                attackParams.FillForMagic(
                    attacker,
                    attacker.LocationPosition,
                    cantrip.EffectDescription,
                    cantrip.Name,
                    defender,
                    defender.LocationPosition,
                    new ActionModifier());

                return !battleManager.IsValidAttackForReadiedAction(attackParams, false, CoverType.ThreeQuarter);
            });

            return cantrips;
        }
    }

    #endregion

    #region Fingers of Frost

    private static FeatDefinition BuildFingersOfFrost()
    {
        const string NAME = "FeatFingersOfFrost";

        var behaviorColdMastery = new ColdMasteryBehavior();

        var featureColdMastery = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ColdMastery")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(behaviorColdMastery)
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

    // resistance to cold is ignored while the character is casting a spell
    private sealed class ColdMasteryBehavior
        : IModifyDamageAffinity, IMagicEffectInitiatedByMe, IMagicEffectFinishedByMe
    {
        private readonly Dictionary<ulong, int> _castingSpells = new();

        public IEnumerator OnMagicEffectInitiatedByMe(
            CharacterAction action,
            RulesetEffect activeEffect,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker != null && action is CharacterActionCastSpell)
            {
                _castingSpells.TryGetValue(rulesetAttacker.guid, out var count);
                _castingSpells[rulesetAttacker.guid] = count + 1;
            }

            yield break;
        }

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker != null &&
                action is CharacterActionCastSpell &&
                _castingSpells.TryGetValue(rulesetAttacker.guid, out var count))
            {
                if (count <= 1)
                {
                    _castingSpells.Remove(rulesetAttacker.guid);
                }
                else
                {
                    _castingSpells[rulesetAttacker.guid] = count - 1;
                }
            }

            yield break;
        }

        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            if (attacker == null || !_castingSpells.ContainsKey(attacker.guid))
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
