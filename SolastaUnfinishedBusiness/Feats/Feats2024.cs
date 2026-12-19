using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

internal static class Feats2024
{
    private static readonly string[] AllAbilityScores = AttributeDefinitions.AbilityScoreNames;

    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        var featDefensiveDuelist = BuildDefensiveDuelist();

        feats.Add(featDefensiveDuelist);

        GroupFeats.FeatGroupDefenseCombat.AddFeats(featDefensiveDuelist);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(featDefensiveDuelist);

        var groupMageSlayer = BuildMageSlayer(feats);

        GroupFeats.FeatGroupSupportCombat.AddFeats(groupMageSlayer);

        var groupFairyTrickster = BuildFairyTrickster(feats);

        GroupFeats.FeatGroupAgilityCombat.AddFeats(groupFairyTrickster);

        var featCrossbowExpert = BuildCrossbowExpert();
        var featShieldMaster = BuildShieldMaster();
        var featGreatWeaponMaster = BuildGreatWeaponMaster();

        feats.AddRange(featCrossbowExpert, featShieldMaster, featGreatWeaponMaster);

        var groupCrusher = BuildCrusher(feats);
        var groupGrappler = BuildGrappler(feats);

        GroupFeats.FeatGroupRangedCombat.AddFeats(featCrossbowExpert);
        GroupFeats.FeatGroupDefenseCombat.AddFeats(featShieldMaster);
        GroupFeats.FeatGroupTwoHandedCombat.AddFeats(featGreatWeaponMaster);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(featShieldMaster, featGreatWeaponMaster, groupCrusher, groupGrappler);
        GroupFeats.FeatGroupUnarmoredCombat.AddFeats(groupGrappler);

        var featSharpshooter = BuildSharpshooter();
        var featSkulker = BuildSkulker();

        feats.AddRange(featSharpshooter, featSkulker);

        var groupSentinel = BuildSentinel(feats);
        var groupPolearmMaster = BuildPolearmMaster(feats);
        var groupSpellSubterfuge = BuildSpellSubterfuge(feats);

        GroupFeats.FeatGroupRangedCombat.AddFeats(featSharpshooter);
        GroupFeats.FeatGroupAgilityCombat.AddFeats(featSkulker);
        GroupFeats.FeatGroupDefenseCombat.AddFeats(groupSentinel);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(groupSentinel, groupPolearmMaster);
        GroupFeats.FeatGroupSpellCombat.AddFeats(groupSpellSubterfuge);

        var groupDualWielder = BuildDualWielder(feats);
        var groupMediumArmorMaster = BuildMediumArmorMaster(feats);

        GroupFeats.FeatGroupTwoWeaponCombat.AddFeats(groupDualWielder);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(groupDualWielder);
        GroupFeats.FeatGroupDefenseCombat.AddFeats(groupMediumArmorMaster);
    }

    private static bool IsFinesse(RulesetItem rulesetItem)
    {
        return rulesetItem?.ItemDefinition?.WeaponDescription != null &&
               rulesetItem.ItemDefinition.WeaponDescription.WeaponTags.Contains(TagsDefinitions.WeaponTagFinesse);
    }

    private static bool IsHoldingFinesseWeapon(RulesetCharacter rulesetCharacter)
    {
        return IsFinesse(rulesetCharacter.GetMainWeapon()) || IsFinesse(rulesetCharacter.GetOffhandWeapon());
    }

    #region Defensive Duelist (2024)

    private static FeatDefinition BuildDefensiveDuelist()
    {
        const string NAME = "FeatDefensiveDuelist2024";

        var conditionParry = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Parry")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionMagicallyArmored)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{NAME}Parry")
                    .SetGuiPresentation($"Condition{NAME}Parry", Category.Condition)
                    .SetModifier(
                        FeatureDefinitionAttributeModifier.AttributeModifierOperation.AddProficiencyBonus,
                        AttributeDefinitions.ArmorClass)
                    .AddToDB())
            .AddToDB();

        var powerParry = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Parry")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionParry))
                    .SetCasterEffectParameters(FeatureDefinitionPowers.PowerKnightLeadership)
                    .Build())
            .AddToDB();

        powerParry.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttackDefensiveDuelist(powerParry));

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, powerParry)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Dexterity, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private sealed class TryAlterOutcomeAttackDefensiveDuelist(FeatureDefinitionPower powerParry)
        : ITryAlterOutcomeAttack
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
            var rulesetHelper = helper.RulesetCharacter;

            if (action.AttackRollOutcome is not RollOutcome.Success ||
                helper != defender ||
                rulesetHelper == null ||
                !helper.CanReact() ||
                (rulesetEffect != null && rulesetEffect.EffectDescription.RangeType is not RangeType.MeleeHit) ||
                (attackMode != null && !ValidatorsWeapon.IsMelee(attackMode)) ||
                !IsHoldingFinesseWeapon(rulesetHelper))
            {
                yield break;
            }

            var armorClass = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ArmorClass);
            var attackRoll = action.AttackRoll;
            var totalAttack =
                attackRoll +
                (attackMode?.ToHitBonus ?? rulesetEffect?.MagicAttackBonus ?? 0) +
                actionModifier.AttackRollModifier;

            if (armorClass > totalAttack)
            {
                yield break;
            }

            var pb = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            // only offer the reaction if the bonus can turn this hit into a miss
            if (armorClass + pb <= totalAttack)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerParry, rulesetHelper);

            yield return helper.MyReactToUsePower(
                Id.PowerReaction,
                usablePower,
                [defender],
                attacker,
                "DefensiveDuelist2024",
                battleManager: battleManager);
        }
    }

    #endregion

    #region Mage Slayer (2024)

    private static FeatDefinition BuildMageSlayer(List<FeatDefinition> feats)
    {
        const string NAME = "FeatMageSlayer2024";
        const string FAMILY = "MageSlayer2024";

        var conditionConcentrationBreaker = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ConcentrationBreaker")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddFeatures(
                FeatureDefinitionMagicAffinityBuilder
                    .Create($"MagicAffinity{NAME}ConcentrationBreaker")
                    .SetGuiPresentationNoContent(true)
                    .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var featureConcentrationBreaker = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ConcentrationBreaker")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var powerGuardedMind = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}GuardedMind")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .AddToDB();

        featureConcentrationBreaker.AddCustomSubFeatures(
            new ConcentrationBreaker(conditionConcentrationBreaker));
        powerGuardedMind.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeSavingThrowGuardedMind(powerGuardedMind));

        var featStr = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Str")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Einar, featureConcentrationBreaker, powerGuardedMind)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        var featDex = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Dex")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, featureConcentrationBreaker, powerGuardedMind)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupMageSlayer2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    private sealed class ConcentrationBreaker(ConditionDefinition conditionConcentrationBreaker)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IMagicEffectBeforeHitConfirmedOnEnemy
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
            Apply(attacker, defender);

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
            Apply(attacker, defender);

            yield break;
        }

        private void Apply(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null || rulesetDefender == null)
            {
                return;
            }

            rulesetDefender.InflictCondition(
                conditionConcentrationBreaker.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionConcentrationBreaker.Name,
                0,
                0,
                0);
        }
    }

    private sealed class TryAlterOutcomeSavingThrowGuardedMind(FeatureDefinitionPower powerGuardedMind)
        : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (helper != defender ||
                rulesetHelper == null ||
                savingThrowData.SaveOutcome != RollOutcome.Failure ||
                savingThrowData.SavingThrowAbility is not
                    (AttributeDefinitions.Intelligence or AttributeDefinitions.Wisdom or AttributeDefinitions.Charisma))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerGuardedMind, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return defender.MyReactToSpendPower(
                usablePower,
                defender,
                "GuardedMind2024",
                "SpendPowerGuardedMind2024Description".Formatted(
                    Category.Reaction, attacker?.Name ?? ReactionRequestCustom.EnvTitle, savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                savingThrowData.SaveOutcomeDelta = 0;
                savingThrowData.SaveOutcome = RollOutcome.Success;
            }
        }
    }

    #endregion

    #region Fairy Trickster

    private static FeatDefinition BuildFairyTrickster(List<FeatDefinition> feats)
    {
        const string NAME = "FeatFairyTrickster";
        const string FAMILY = "FairyTrickster";

        // Faerie Trod Trotter
        var conditionTrod = ConditionDefinitionBuilder
            .Create($"Condition{NAME}FaerieTrod")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDisengaging)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{NAME}FaerieTrod")
                    .SetGuiPresentationNoContent(true)
                    .SetImmunities(difficultTerrainImmunity: true)
                    .AddToDB())
            .AddToDB();

        var featureTrod = FeatureDefinitionBuilder
            .Create($"Feature{NAME}FaerieTrod")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ActionFinishedByMeFaerieTrod(conditionTrod))
            .AddToDB();

        // Flustering Strike
        var conditionFlustered = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Flustered")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{NAME}Flustered")
                    .SetGuiPresentationNoContent(true)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AllAbilityScores)
                    .AddToDB())
            .AddToDB();

        var featDex = BuildFairyTricksterVariant(
            $"{NAME}Dex", FAMILY, AttributeDefinitions.Dexterity, AttributeModifierCreed_Of_Misaye,
            featureTrod, conditionFlustered);

        var featCha = BuildFairyTricksterVariant(
            $"{NAME}Cha", FAMILY, AttributeDefinitions.Charisma, AttributeModifierCreed_Of_Solasta,
            featureTrod, conditionFlustered);

        feats.AddRange(featDex, featCha);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupFairyTrickster", FAMILY, ValidatorsFeat.IsLevel4, featDex, featCha);
    }

    private static FeatDefinition BuildFairyTricksterVariant(
        string name,
        string family,
        string abilityScore,
        FeatureDefinition abilityScoreIncrease,
        FeatureDefinition featureTrod,
        ConditionDefinition conditionFlustered)
    {
        var powerFlusteringStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{name}FlusteringStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerFlusteringStrike.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new PhysicalAttackBeforeHitConfirmedOnEnemyFlusteringStrike(
                powerFlusteringStrike, conditionFlustered, abilityScore));

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, featureTrod, powerFlusteringStrike)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private sealed class ActionFinishedByMeFaerieTrod(ConditionDefinition conditionTrod) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action.ActionId is not (Id.DisengageMain or Id.DisengageBonus))
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            rulesetCharacter.InflictCondition(
                conditionTrod.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionTrod.Name,
                0,
                0,
                0);
        }
    }

    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyFlusteringStrike(
        FeatureDefinitionPower powerFlusteringStrike,
        ConditionDefinition conditionFlustered,
        string abilityScore) : IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionFlustered.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerFlusteringStrike, rulesetAttacker);

            if (rulesetAttacker.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return attacker.MyReactToSpendPower(
                usablePower,
                attacker,
                "FlusteringStrike",
                reactionValidated: ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dc = 8 +
                         rulesetAttacker.TryGetAbilityModifier(abilityScore) +
                         rulesetAttacker.TryGetProficiencyBonus();

                var outcome = rulesetDefender.MakeSimpleSavingThrow(
                    AttributeDefinitions.Wisdom, dc, powerFlusteringStrike);

                if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
                {
                    return;
                }

                rulesetDefender.InflictCondition(
                    conditionFlustered.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    conditionFlustered.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    #endregion

    #region Crossbow Expert (2024)

    private sealed class CrossbowExpert2024Marker
    {
        internal static readonly CrossbowExpert2024Marker Mark = new();
    }

    private static IsWeaponValidHandler IsCrossbow()
    {
        return ValidatorsWeapon.IsOfWeaponType(
            WeaponTypeDefinitions.LightCrossbowType,
            WeaponTypeDefinitions.HeavyCrossbowType,
            CustomWeaponsContext.HandXbowWeaponType);
    }

    // used to remove the Loading tag and the free hand requirement from crossbows
    internal static bool IgnoresCrossbowLoading(RulesetItem item, RulesetCharacter character)
    {
        return item != null &&
               character != null &&
               IsCrossbow()(null, item, character) &&
               character.HasSubFeatureOfType<CrossbowExpert2024Marker>();
    }

    private static FeatDefinition BuildCrossbowExpert()
    {
        const string NAME = "FeatCrossbowExpert2024";

        var featureCrossbowExpert = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(
                CrossbowExpert2024Marker.Mark,
                new RemoveRangedAttackInMeleeDisadvantage(IsCrossbow()),
                new ModifyWeaponAttackModeCrossbowExpert())
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, featureCrossbowExpert)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Dexterity, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    // Dual Wielding: add the ability modifier to the damage of the off-hand Light crossbow attack
    private sealed class ModifyWeaponAttackModeCrossbowExpert : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (canAddAbilityDamageBonus ||
                attackMode.ActionType != ActionType.Bonus ||
                attackMode.SlotName != EquipmentDefinitions.SlotTypeOffHand ||
                attackMode.SourceObject is not RulesetItem item ||
                !ValidatorsWeapon.IsOfWeaponType(CustomWeaponsContext.HandXbowWeaponType)(null, item, character))
            {
                return;
            }

            var damage = attackMode.EffectDescription.FindFirstDamageForm();
            var ability = attackMode.AbilityScore;

            if (damage == null ||
                string.IsNullOrEmpty(ability) ||
                damage.DamageBonusTrends.Exists(x =>
                    x.sourceType == FeatureSourceType.AbilityScore && x.sourceName == ability))
            {
                return;
            }

            var modifier = AttributeDefinitions.ComputeAbilityScoreModifier(character.TryGetAttributeValue(ability));

            if (modifier <= 0)
            {
                return;
            }

            damage.BonusDamage += modifier;
            damage.DamageBonusTrends.Add(new TrendInfo(modifier, FeatureSourceType.AbilityScore, ability, null));
        }
    }

    #endregion

    #region Shield Master (2024)

    private static FeatDefinition BuildShieldMaster()
    {
        const string NAME = "FeatShieldMaster2024";

        // Shield Bash
        var powerBash = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Bash")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        var powerBashPush = BuildShieldBashOption(
            $"Power{NAME}BashPush", powerBash, MotionForm.MotionType.PushFromOrigin);
        var powerBashProne = BuildShieldBashOption(
            $"Power{NAME}BashProne", powerBash, MotionForm.MotionType.FallProne);

        PowerBundle.RegisterPowerBundle(powerBash, true, powerBashPush, powerBashProne);

        powerBash.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new PhysicalAttackFinishedByMeShieldBash(powerBash));

        // Interpose Shield
        var powerInterpose = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}InterposeShield")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerInterpose.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeSavingThrowInterposeShield(powerInterpose));

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(
                AttributeModifierCreed_Of_Einar, powerBash, powerBashPush, powerBashProne, powerInterpose)
            .SetArmorProficiencyPrerequisite(EquipmentDefinitions.ShieldCategory)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildShieldBashOption(
        string name, FeatureDefinitionPower powerPool, MotionForm.MotionType motionType)
    {
        return FeatureDefinitionPowerSharedPoolBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        true,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                        AttributeDefinitions.Strength,
                        8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(motionType, 1)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();
    }

    private sealed class PhysicalAttackFinishedByMeShieldBash(FeatureDefinitionPower powerBash)
        : IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetAttacker == null ||
                attackMode == null ||
                attackMode.ActionType != ActionType.Main ||
                attackMode.Ranged ||
                !ValidatorsWeapon.IsMelee(attackMode) ||
                ValidatorsWeapon.IsUnarmed(attackMode) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false } ||
                !rulesetAttacker.IsWearingShield() ||
                !attacker.IsWithinRange(defender, 1) ||
                !attacker.OnceInMyTurnIsValid(powerBash.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerBash, rulesetAttacker);

            yield return attacker.MyReactToSpendPowerBundle(
                usablePower,
                [defender],
                attacker,
                "ShieldMaster2024",
                reactionValidated: _ => attacker.UsedSpecialFeatures.TryAdd(powerBash.Name, 0),
                battleManager: battleManager);
        }
    }

    // targets whose successful Dexterity saving throw negates the damage of the stored effect
    private static readonly Dictionary<ulong, EffectDescription> InterposedShields = new();

    // used by RulesetImplementationManagerPatcher through RulesetActor.HasSpecialHalfDamage
    internal static bool HasInterposeShieldNoDamage(
        RulesetActor target, EffectForm effectForm, RollOutcome saveOutcome)
    {
        return target != null &&
               saveOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess &&
               effectForm.SavingThrowAffinity == EffectSavingThrowType.HalfDamage &&
               InterposedShields.TryGetValue(target.Guid, out var effectDescription) &&
               effectDescription.EffectForms.Contains(effectForm);
    }

    private sealed class TryAlterOutcomeSavingThrowInterposeShield(FeatureDefinitionPower powerInterpose)
        : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (helper != defender || rulesetHelper == null)
            {
                yield break;
            }

            // forget any previous effect
            InterposedShields.Remove(rulesetHelper.Guid);

            var effectDescription = savingThrowData.EffectDescription;

            if (savingThrowData.SaveOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                savingThrowData.SavingThrowAbility != AttributeDefinitions.Dexterity ||
                effectDescription == null ||
                !effectDescription.EffectForms.Exists(x =>
                    x.FormType == EffectForm.EffectFormType.Damage &&
                    x.SavingThrowAffinity == EffectSavingThrowType.HalfDamage) ||
                !rulesetHelper.IsWearingShield() ||
                !helper.CanReact())
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerInterpose, rulesetHelper);

            // any reaction within a saving flow must use the yielder as waiter
            yield return defender.MyReactToSpendPower(
                usablePower,
                defender,
                "InterposeShield2024",
                "SpendPowerInterposeShield2024Description".Formatted(
                    Category.Reaction, attacker?.Name ?? ReactionRequestCustom.EnvTitle, savingThrowData.Title),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                defender.SpendActionType(ActionType.Reaction);
                InterposedShields[rulesetHelper.Guid] = effectDescription;
            }
        }
    }

    #endregion

    #region Great Weapon Master (2024)

    private static FeatDefinition BuildGreatWeaponMaster()
    {
        const string NAME = "FeatGreatWeaponMaster2024";

        var conditionHew = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Hew")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDisengaging)
            .SetPossessive()
            .AddCustomSubFeatures(
                new AddExtraMainHandAttack(ActionType.Bonus, ValidatorsCharacter.HasMeleeWeaponInMainHand))
            .AddToDB();

        var featureGreatWeaponMaster = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new CustomBehaviorGreatWeaponMaster(conditionHew))
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Einar, featureGreatWeaponMaster)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Strength, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private sealed class CustomBehaviorGreatWeaponMaster(ConditionDefinition conditionHew)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe, IOnReducedToZeroHpByMe
    {
        // Heavy Weapon Mastery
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
            var damage = attackMode?.EffectDescription.FindFirstDamageForm();

            if (damage == null ||
                attackMode.ActionType != ActionType.Main ||
                (Gui.Battle != null && Gui.Battle.ActiveContender != attacker) ||
                !ValidatorsWeapon.HasAnyWeaponTag(
                    attackMode.SourceDefinition as ItemDefinition, TagsDefinitions.WeaponTagHeavy))
            {
                yield break;
            }

            actualEffectForms.Add(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(
                        damage.DamageType,
                        bonusDamage: attacker.RulesetCharacter.TryGetAttributeValue(
                            AttributeDefinitions.ProficiencyBonus))
                    .Build());
        }

        // Hew
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (rollOutcome == RollOutcome.CriticalSuccess)
            {
                ApplyHew(attacker, attackMode);
            }

            yield break;
        }

        public IEnumerator HandleReducedToZeroHpByMe(
            GameLocationCharacter attacker,
            GameLocationCharacter downedCreature,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            ApplyHew(attacker, attackMode);

            yield break;
        }

        private void ApplyHew(GameLocationCharacter attacker, RulesetAttackMode attackMode)
        {
            var rulesetCharacter = attacker.RulesetCharacter;

            if (attackMode?.SourceObject is not RulesetItem item ||
                !ValidatorsWeapon.IsMelee(null, item, rulesetCharacter) ||
                (Gui.Battle != null && Gui.Battle.ActiveContender != attacker))
            {
                return;
            }

            rulesetCharacter.InflictCondition(
                conditionHew.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionHew.Name,
                0,
                0,
                0);
        }
    }

    #endregion

    #region Crusher (2024)

    private static FeatDefinition BuildCrusher(List<FeatDefinition> feats)
    {
        const string NAME = "FeatCrusher2024";
        const string FAMILY = "Crusher2024";

        var conditionCrushed = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Crushed")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDistracted)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn)
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{NAME}Crushed")
                    .SetGuiPresentation($"Condition{NAME}Crushed", Category.Condition, Gui.NoLocalization)
                    .SetAttackOnMeAdvantage(AdvantageType.Advantage)
                    .AddToDB())
            .AddToDB();

        var featureCrusher = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new CustomBehaviorCrusher(conditionCrushed))
            .AddToDB();

        var featStr = BuildCrusherVariant($"{NAME}Str", FAMILY, AttributeModifierCreed_Of_Einar, featureCrusher);
        var featCon = BuildCrusherVariant($"{NAME}Con", FAMILY, AttributeModifierCreed_Of_Arun, featureCrusher);

        feats.AddRange(featStr, featCon);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupCrusher2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featCon);
    }

    private static FeatDefinition BuildCrusherVariant(
        string name, string family, FeatureDefinition abilityScoreIncrease, FeatureDefinition featureCrusher)
    {
        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, featureCrusher, CampaignsContext.ActionAffinityFeatCrusherToggle)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private sealed class CustomBehaviorCrusher(ConditionDefinition conditionCrushed)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IMagicEffectBeforeHitConfirmedOnEnemy
    {
        private const string SpecialFeatureName = "FeatureCrusher2024";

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
            Apply(attacker, defender, actualEffectForms, criticalHit);

            yield break;
        }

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
            // only spell attacks count as attacks
            if (rulesetEffect.EffectDescription.RangeType is RangeType.MeleeHit or RangeType.RangeHit)
            {
                Apply(attacker, defender, actualEffectForms, criticalHit);
            }

            yield break;
        }

        private void Apply(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<EffectForm> actualEffectForms,
            bool criticalHit)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetAttacker == null ||
                rulesetDefender == null ||
                !actualEffectForms.Exists(x =>
                    x.FormType == EffectForm.EffectFormType.Damage &&
                    x.DamageForm.DamageType == DamageTypeBludgeoning))
            {
                return;
            }

            if (criticalHit)
            {
                actualEffectForms.Add(EffectFormBuilder.ConditionForm(conditionCrushed));
            }

            // no more than one size larger than the attacker
            if (!attacker.OncePerTurnIsValid(SpecialFeatureName) ||
                !rulesetAttacker.IsToggleEnabled((Id)ExtraActionId.FeatCrusherToggle) ||
                GrappleContext.TooBigToGrapple(rulesetAttacker, rulesetDefender))
            {
                return;
            }

            attacker.UsedSpecialFeatures.TryAdd(SpecialFeatureName, 1);
            actualEffectForms.Add(
                EffectFormBuilder
                    .Create()
                    .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 1)
                    .Build());
        }
    }

    #endregion

    #region Grappler (2024)

    internal static readonly List<FeatDefinition> Grappler2024Feats = [];

    private static FeatDefinition BuildGrappler(List<FeatDefinition> feats)
    {
        const string NAME = "FeatGrappler2024";
        const string FAMILY = "Grappler2024";

        // Attack Advantage and Fast Wrestler are handled by the grapple conditions in GrappleContext
        var featurePunchAndGrab = FeatureDefinitionBuilder
            .Create($"Feature{NAME}PunchAndGrab")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedByMePunchAndGrab())
            .AddToDB();

        var featStr = BuildGrapplerVariant(
            $"{NAME}Str", FAMILY, AttributeModifierCreed_Of_Einar, featurePunchAndGrab);
        var featDex = BuildGrapplerVariant(
            $"{NAME}Dex", FAMILY, AttributeModifierCreed_Of_Misaye, featurePunchAndGrab);

        feats.AddRange(featStr, featDex);
        Grappler2024Feats.Clear();
        Grappler2024Feats.Add(featStr);
        Grappler2024Feats.Add(featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupGrappler2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    private static FeatDefinition BuildGrapplerVariant(
        string name, string family, FeatureDefinition abilityScoreIncrease, FeatureDefinition featurePunchAndGrab)
    {
        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, featurePunchAndGrab)
            .SetValidators(ValidatorsFeat.IsLevel4, IsStrengthOrDexterity13)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private static (bool result, string output) IsStrengthOrDexterity13(
        FeatDefinition featDefinition, RulesetCharacterHero hero)
    {
        var text = Gui.Localize("Tooltip/&PreReqStrengthOrDexterity13");
        var isValid = hero.TryGetAttributeValue(AttributeDefinitions.Strength) >= 13 ||
                      hero.TryGetAttributeValue(AttributeDefinitions.Dexterity) >= 13;

        return isValid ? (true, text) : (false, Gui.Colorize(text, Gui.ColorFailure));
    }

    private sealed class PhysicalAttackFinishedByMePunchAndGrab : IPhysicalAttackFinishedByMe
    {
        private const string SpecialFeatureName = "FeaturePunchAndGrab2024";

        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetAttacker == null ||
                attackMode == null ||
                attackMode.ActionType != ActionType.Main ||
                !ValidatorsWeapon.IsUnarmed(attackMode) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.OnceInMyTurnIsValid(SpecialFeatureName) ||
                GrappleContext.HasGrappleSource(rulesetAttacker) ||
                GrappleContext.CantGrapple(rulesetAttacker, rulesetDefender))
            {
                yield break;
            }

            var grab = false;

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "Grappler2024",
                "CustomReactionGrappler2024Description".Formatted(Category.Reaction, defender.Name),
                () => grab = true);

            if (!grab)
            {
                yield break;
            }

            attacker.UsedSpecialFeatures.TryAdd(SpecialFeatureName, 0);

            yield return GrappleContext.CustomBehaviorGrapple.ExecuteGrapple(false, attacker, defender);
        }
    }

    #endregion

    #region Sharpshooter (2024)

    private static bool IsRangedWeapon(RulesetAttackMode attackMode, RulesetItem item, RulesetCharacter character)
    {
        var itemDefinition = attackMode?.SourceDefinition as ItemDefinition ?? item?.ItemDefinition;

        return itemDefinition?.WeaponDescription?.WeaponTypeDefinition.WeaponProximity == AttackProximity.Range;
    }

    private static FeatDefinition BuildSharpshooter()
    {
        const string NAME = "FeatSharpshooter2024";

        var featureSharpshooter = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(NAME, Category.Feat, Gui.NoLocalization)
            .AddCustomSubFeatures(
                new ModifyAttackActionModifierBypassCover(),
                // Firing in Melee
                new RemoveRangedAttackInMeleeDisadvantage(IsRangedWeapon),
                // Long Shots
                new BumpWeaponWeaponAttackRangeToMax(IsRangedWeapon))
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, featureSharpshooter)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Dexterity, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    private sealed class ModifyAttackActionModifierBypassCover : IModifyAttackActionModifier
    {
        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            // only ranged weapon attacks, never total cover
            if (attackProximity == BattleDefinitions.AttackProximity.PhysicalRange &&
                attackMode != null &&
                attackModifier.coverType is CoverType.Half or CoverType.ThreeQuarter)
            {
                attackModifier.coverType = CoverType.None;
            }
        }
    }

    #endregion

    #region Sentinel (2024)

    internal sealed class Sentinel2024Marker : CustomReactionAttack
    {
        internal static readonly Sentinel2024Marker Mark = new();

        private Sentinel2024Marker()
        {
            Name = "ReactionAttackSentinel";
        }
    }

    // Guardian: an enemy within 5 feet disengaged or hit somebody else
    internal static IEnumerator HandleSentinelGuardian(
        GameLocationCharacter enemy, GameLocationCharacter target)
    {
        if (Gui.Battle == null)
        {
            yield break;
        }

        var actionManager = ServiceRepository.GetService<IGameLocationActionService>() as GameLocationActionManager;
        var battleManager = ServiceRepository.GetService<IGameLocationBattleService>() as GameLocationBattleManager;

        foreach (var unit in Gui.Battle.AllContenders
                     .Where(u =>
                         u != enemy &&
                         u != target &&
                         u.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                         enemy.IsOppositeSide(u.Side) &&
                         u.IsWithinRange(enemy, 1))
                     .ToArray())
        {
            foreach (var marker in unit.RulesetCharacter.GetSubFeaturesByType<Sentinel2024Marker>()
                         .Where(x => x.IsValid(unit, enemy)))
            {
                yield return marker.Process(unit, enemy, null, battleManager, actionManager, false);
            }
        }
    }

    private static FeatDefinition BuildSentinel(List<FeatDefinition> feats)
    {
        const string NAME = "FeatSentinel2024";
        const string FAMILY = "Sentinel2024";

        var conditionHalted = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Halted")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var featureSentinel = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(Sentinel2024Marker.Mark, new PhysicalAttackBeforeHitConfirmedHalt(conditionHalted))
            .AddToDB();

        var featStr = BuildStrOrDexVariant(
            $"{NAME}Str", FAMILY, AttributeModifierCreed_Of_Einar, featureSentinel);
        var featDex = BuildStrOrDexVariant(
            $"{NAME}Dex", FAMILY, AttributeModifierCreed_Of_Misaye, featureSentinel);

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupSentinel2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    private static FeatDefinition BuildStrOrDexVariant(
        string name, string family, FeatureDefinition abilityScoreIncrease, FeatureDefinition feature)
    {
        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, feature)
            .SetValidators(ValidatorsFeat.IsLevel4, IsStrengthOrDexterity13)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private sealed class PhysicalAttackBeforeHitConfirmedHalt(ConditionDefinition conditionHalted)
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
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            if (rulesetAttacker == null ||
                rulesetDefender == null ||
                attackMode.ActionType != ActionType.Reaction ||
                attackMode.AttackTags.Contains(AttacksOfOpportunity.NotAoOTag))
            {
                yield break;
            }

            ServiceRepository.GetService<IGameLocationActionService>()
                .StopCharacterActions(defender, CharacterAction.InterruptionType.ForcedMovement);

            rulesetDefender.InflictCondition(
                conditionHalted.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionHalted.Name,
                0,
                0,
                0);
        }
    }

    #endregion

    #region Polearm Master (2024)

    private static FeatDefinition BuildPolearmMaster(List<FeatDefinition> feats)
    {
        const string NAME = "FeatPolearmMaster2024";
        const string FAMILY = "PolearmMaster2024";

        var featurePolearmMaster = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(
                // Reactive Strike
                new CanMakeAoOOnReachEntered
                {
                    WeaponValidator = (mode, _, _) => ValidatorsWeapon.IsPolearmType(mode)
                },
                // Pole Strike
                new AddPolearmFollowUpAttack(WeaponTypeDefinitions.QuarterstaffType),
                new AddPolearmFollowUpAttack(WeaponTypeDefinitions.SpearType),
                new AddPolearmFollowUpAttack(CustomWeaponsContext.HalberdWeaponType),
                new AddPolearmFollowUpAttack(CustomWeaponsContext.PikeWeaponType),
                new AddPolearmFollowUpAttack(CustomWeaponsContext.LongMaceWeaponType))
            .AddToDB();

        var featStr = BuildStrOrDexVariant(
            $"{NAME}Str", FAMILY, AttributeModifierCreed_Of_Einar, featurePolearmMaster);
        var featDex = BuildStrOrDexVariant(
            $"{NAME}Dex", FAMILY, AttributeModifierCreed_Of_Misaye, featurePolearmMaster);

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupPolearmMaster2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    #endregion

    #region Skulker

    private sealed class SkulkerMarker
    {
        internal static readonly SkulkerMarker Mark = new();
    }

    private static FeatDefinition BuildSkulker()
    {
        const string NAME = "FeatSkulker";

        var senseBlindsight = FeatureDefinitionSenseBuilder
            .Create($"Sense{NAME}Blindsight")
            .SetGuiPresentation(NAME, Category.Feat, Gui.NoLocalization)
            .SetSense(SenseMode.Type.Blindsight, 2)
            .AddCustomSubFeatures(SkulkerMarker.Mark)
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, senseBlindsight)
            .SetAbilityScorePrerequisite(AttributeDefinitions.Dexterity, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();
    }

    internal static bool HasSkulker(RulesetCharacter character)
    {
        return character != null && character.HasSubFeatureOfType<SkulkerMarker>();
    }

    // Fog of War
    internal static void AddFogOfWarAdvantage(GameLocationCharacter character, ActionModifier actionModifier)
    {
        if (Gui.Battle != null && HasSkulker(character.RulesetCharacter))
        {
            actionModifier.AbilityCheckAdvantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.Feat, "FeatSkulker", null));
        }
    }

    #endregion

    #region Spell Subterfuge

    private sealed class SneakyCastingMarker
    {
        internal static readonly SneakyCastingMarker Mark = new();
    }

    private const string SneakyCastingPending = "SneakyCastingPending";

    // true when no enemy can see the character other than through three-quarters or total cover
    private static bool IsHiddenFromAllEnemies(GameLocationCharacter character)
    {
        if (Gui.Battle == null ||
            ServiceRepository.GetService<IGameLocationBattleService>() is not GameLocationBattleManager battleManager)
        {
            return true;
        }

        foreach (var enemy in Gui.Battle.AllContenders
                     .Where(x =>
                         x.IsOppositeSide(character.Side) &&
                         x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false })
                     .ToArray())
        {
            if (!enemy.CanPerceiveTarget(character))
            {
                continue;
            }

            // trace a ranged spell attack from the enemy to find the cover in between
            var attackParams = new BattleDefinitions.AttackEvaluationParams();

            attackParams.FillForMagic(
                enemy,
                enemy.LocationPosition,
                SpellDefinitions.FireBolt.EffectDescription,
                "FireBolt",
                character,
                character.LocationPosition,
                new ActionModifier());

            if (battleManager.CanAttack(attackParams) &&
                attackParams.attackModifier.coverType is not (CoverType.ThreeQuarter or CoverType.Full))
            {
                return false;
            }
        }

        return true;
    }

    // Sneaky Casting: returns true when the stealth check is postponed to the end of the turn
    internal static bool TrySneakyCasting(GameLocationCharacter character, CharacterAction action)
    {
        if (Gui.Battle == null ||
            Gui.Battle.ActiveContender != character ||
            character.RulesetCharacter?.HasSubFeatureOfType<SneakyCastingMarker>() != true)
        {
            return false;
        }

        var isSpellAttackOrVerbal = action switch
        {
            CharacterActionCastSpell cast =>
                cast.ActiveSpell.SpellDefinition.VerboseComponent ||
                cast.ActiveSpell.SpellDefinition.EffectDescription.RangeType
                    is RangeType.MeleeHit or RangeType.RangeHit,
            _ => false
        };

        if (!isSpellAttackOrVerbal)
        {
            return false;
        }

        character.UsedSpecialFeatures.TryAdd(SneakyCastingPending, 0);

        return true;
    }

    private sealed class CharacterBeforeTurnEndSneakyCasting : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            if (!locationCharacter.UsedSpecialFeatures.Remove(SneakyCastingPending) ||
                !locationCharacter.Stealthy ||
                IsHiddenFromAllEnemies(locationCharacter))
            {
                return;
            }

            locationCharacter.SetStealthy(false);
        }
    }

    private static FeatDefinition BuildSpellSubterfuge(List<FeatDefinition> feats)
    {
        const string NAME = "FeatSpellSubterfuge";
        const string FAMILY = "SpellSubterfuge";

        var featureSneakyCasting = FeatureDefinitionBuilder
            .Create($"Feature{NAME}SneakyCasting")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(SneakyCastingMarker.Mark, new CharacterBeforeTurnEndSneakyCasting())
            .AddToDB();

        var variants = new List<FeatDefinition>();

        foreach (var (abilityScoreIncrease, abilityScore, postfix) in
                 new (FeatureDefinition, string, string)[]
                 {
                     (AttributeModifierCreed_Of_Pakri, AttributeDefinitions.Intelligence, "Int"),
                     (AttributeModifierCreed_Of_Maraike, AttributeDefinitions.Wisdom, "Wis"),
                     (AttributeModifierCreed_Of_Solasta, AttributeDefinitions.Charisma, "Cha")
                 })
        {
            var powerShroudingSpells = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}{postfix}ShroudingSpells")
                .SetGuiPresentation($"Power{NAME}ShroudingSpells", Category.Feature)
                .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, abilityScore)
                .SetShowCasting(false)
                .AddToDB();

            powerShroudingSpells.AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                new MagicEffectFinishedByMeShroudingSpells(powerShroudingSpells));

            variants.Add(FeatDefinitionWithPrerequisitesBuilder
                .Create($"{NAME}{postfix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures(abilityScoreIncrease, powerShroudingSpells, featureSneakyCasting)
                .SetValidators(ValidatorsFeat.IsLevel4)
                .SetMustCastSpellsPrerequisite()
                .SetFeatFamily(FAMILY)
                .AddToDB());
        }

        feats.AddRange(variants);

        var group = GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupSpellSubterfuge", FAMILY, ValidatorsFeat.IsLevel4, [.. variants]);

        group.mustCastSpellsPrerequisite = !Main.Settings.DisableCastSpellPreRequisitesOnModFeats;

        return group;
    }

    private sealed class MagicEffectFinishedByMeShroudingSpells(FeatureDefinitionPower powerShroudingSpells)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            // only action spells that expend a spell slot
            if (Gui.Battle == null ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                action is not CharacterActionCastSpell
                {
                    Countered: false, ExecutionFailed: false, ActionId: Id.CastMain
                } actionCastSpell ||
                actionCastSpell.ActiveSpell is not { OriginItem: null, SlotLevel: > 0 } activeSpell ||
                activeSpell.SpellDefinition.SpellLevel == 0 ||
                attacker.GetActionTypeStatus(ActionType.Bonus) != ActionStatus.Available)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerShroudingSpells, rulesetAttacker);

            if (rulesetAttacker.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            var accepted = false;

            yield return attacker.MyReactToSpendPower(
                usablePower,
                attacker,
                "ShroudingSpells",
                reactionValidated: () => accepted = true);

            if (!accepted)
            {
                yield break;
            }

            // Dash spends the bonus action and Hide comes with it
            ServiceRepository.GetService<IGameLocationActionService>()
                .ExecuteInstantSingleAction(new CharacterActionParams(attacker, Id.DashBonus));

            if (IsHiddenFromAllEnemies(attacker))
            {
                attacker.SetStealthy(true);
            }
        }
    }

    #endregion

    #region Dual Wielder (2024)

    private static FeatDefinition BuildDualWielder(List<FeatDefinition> feats)
    {
        const string NAME = "FeatDualWielder2024";
        const string FAMILY = "DualWielder2024";

        var featStr = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Str")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Einar, FeatureDefinitionAttackModifiers.AttackModifierFeatAmbidextrous)
            .SetValidators(ValidatorsFeat.IsLevel4, IsStrengthOrDexterity13)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        var featDex = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Dex")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye, FeatureDefinitionAttackModifiers.AttackModifierFeatAmbidextrous)
            .SetValidators(ValidatorsFeat.IsLevel4, IsStrengthOrDexterity13)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupDualWielder2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    #endregion

    #region Medium Armor Master (2024)

    internal static readonly List<FeatDefinition> MediumArmorMaster2024Feats = [];

    private static FeatDefinition BuildMediumArmorMaster(List<FeatDefinition> feats)
    {
        const string NAME = "FeatMediumArmorMaster2024";
        const string FAMILY = "MediumArmorMaster2024";

        var featStr = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Str")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Einar)
            .SetArmorProficiencyPrerequisite(EquipmentDefinitions.MediumArmorCategory)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        var featDex = FeatDefinitionWithPrerequisitesBuilder
            .Create($"{NAME}Dex")
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(AttributeModifierCreed_Of_Misaye)
            .SetArmorProficiencyPrerequisite(EquipmentDefinitions.MediumArmorCategory)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(FAMILY)
            .AddToDB();

        feats.AddRange(featStr, featDex);
        MediumArmorMaster2024Feats.Clear();
        MediumArmorMaster2024Feats.AddRange(featStr, featDex);

        var group = GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupMediumArmorMaster2024", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);

        group.armorProficiencyPrerequisite = true;
        group.armorProficiencyCategory = EquipmentDefinitions.MediumArmorCategory;

        return group;
    }

    #endregion
}
