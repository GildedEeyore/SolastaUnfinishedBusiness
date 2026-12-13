using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static ConditionForm;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Armorer: the Dreadnaught model (Force Demolisher and Giant Stature) and the Guardian pull of Perfected Armor
internal static class SubclassEditionArmorer
{
    internal const string DreadnaughtMarkerName = "ConditionInnovationArmorDreadnaughtMode";
    private const string GiantStatureName = "PowerInnovationArmorGiantStature";
    private const string GuardianPullName = "PowerInnovationArmorGuardianPull";

    // features that only exist in the 2024 version of the Armorer
    internal static readonly List<FeatureDefinition> Features2024 = [];

    internal static bool InDreadnaughtMode(RulesetCharacter character)
    {
        return character.HasConditionOfType(DreadnaughtMarkerName);
    }

    private static int ArmorerLevel(RulesetCharacter character)
    {
        return character.GetOriginalHero()?.GetSubclassLevel(InventorClass.Class, "InnovationArmor") ?? 0;
    }

    private static int IntelligenceModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    internal static ConditionDefinition BuildDreadnaughtMarker()
    {
        return ConditionDefinitionBuilder
            .Create(DreadnaughtMarkerName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetSilent(Silent.WhenRemoved)
            .SetFeatures(
                FeatureDefinitionBuilder
                    .Create("FeatureInnovationArmorDreadnaughtMode")
                    .SetGuiPresentation(DreadnaughtMarkerName, Category.Condition)
                    .AddToDB())
            .AddToDB();
    }

    //
    // Giant Stature: bonus action, 1 minute, reach increases by 5 feet (10 feet at level 15, when you also have
    // Advantage on Strength checks and saving throws). Intelligence modifier (minimum 1) uses per long rest
    //

    internal static FeatureDefinitionPower BuildGiantStature()
    {
        var conditionReach = ConditionDefinitionBuilder
            .Create("ConditionInnovationArmorGiantStature")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionBuilder
                    .Create("FeatureInnovationArmorGiantStatureReach")
                    .SetGuiPresentation("ConditionInnovationArmorGiantStature", Category.Condition,
                        Gui.NoLocalization)
                    .AddCustomSubFeatures(new ModifyWeaponAttackModeGiantStature())
                    .AddToDB())
            .AddToDB();

        var conditionStrength = ConditionDefinitionBuilder
            .Create("ConditionInnovationArmorGiantStaturePerfected")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create("AbilityCheckAffinityInnovationArmorGiantStature")
                    .SetGuiPresentation("ConditionInnovationArmorGiantStaturePerfected", Category.Condition,
                        Gui.NoLocalization)
                    .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage,
                        abilityProficiencyPairs: (AttributeDefinitions.Strength, string.Empty))
                    .AddToDB(),
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create("SavingThrowAffinityInnovationArmorGiantStature")
                    .SetGuiPresentation("ConditionInnovationArmorGiantStaturePerfected", Category.Condition,
                        Gui.NoLocalization)
                    .SetAffinities(CharacterSavingThrowAffinity.Advantage, false, AttributeDefinitions.Strength)
                    .AddToDB())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create(GiantStatureName)
            .SetGuiPresentation(Category.Feature, ConditionDefinitions.ConditionBlessed)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest, 1, 0)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionReach))
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            // required as in a feature set
            ClassHolder.Inventor,
            new ValidatorsValidatePowerUse(InDreadnaughtMode),
            new ModifyEffectDescriptionGiantStature(conditionStrength),
            HasModifiedUses.Marker,
            new IntelligenceModifierPool(power));

        return power;
    }

    private sealed class IntelligenceModifierPool(FeatureDefinitionPower pool) : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => pool;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(1, IntelligenceModifier(character));
        }
    }

    private sealed class ModifyWeaponAttackModeGiantStature : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode is not { Reach: true })
            {
                return;
            }

            // 5 feet, or 10 feet from level 15
            attackMode.reachRange += ArmorerLevel(character) >= 15 ? 2 : 1;
        }
    }

    private sealed class ModifyEffectDescriptionGiantStature(ConditionDefinition conditionStrength)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == GiantStatureName && ArmorerLevel(character) >= 15;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            if (effectDescription.EffectForms.All(x => x.ConditionForm?.ConditionDefinition != conditionStrength))
            {
                effectDescription.EffectForms.Add(EffectFormBuilder.ConditionForm(conditionStrength));
            }

            return effectDescription;
        }
    }

    //
    // Guardian (level 15): when a creature ends its turn within 30 feet, you can use your Reaction to pull it up to
    // 25 feet toward you (Strength saving throw). It is a toggle so that it does not prompt after every turn
    //

    internal static FeatureDefinitionFeatureSet BuildGuardianPull()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create(GuardianPullName)
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Shatter, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 0)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, false,
                        EffectDifficultyClassComputation.FixedValue)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(MotionForm.MotionType.DragToOrigin, 5)
                            .Build())
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            // required as in a feature set
            ClassHolder.Inventor,
            ModifyPowerVisibility.Hidden,
            HasModifiedUses.Marker,
            new IntelligenceModifierPool(power),
            new ModifyEffectDescriptionGuardianPull());

        var actionAffinity = FeatureDefinitionActionAffinityBuilder
            .Create(FeatureDefinitionActionAffinitys.ActionAffinitySorcererMetamagicToggle,
                "ActionAffinityInnovationArmorGuardianPullToggle")
            .SetGuiPresentationNoContent(true)
            .SetAuthorizedActions((ActionDefinitions.Id)ExtraActionId.GuardianPullToggle)
            .AddToDB();

        var listener = FeatureDefinitionBuilder
            .Create("FeatureInnovationArmorGuardianPullListener")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new GuardianPullListener(power))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetInnovationArmorGuardianPull")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power, actionAffinity, listener)
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionGuardianPull : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == GuardianPullName;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var repertoire = character.GetClassSpellRepertoire(InventorClass.Class);

            effectDescription.fixedSavingThrowDifficultyClass = repertoire?.SaveDC ?? 15;

            return effectDescription;
        }
    }

    private sealed class GuardianPullListener(FeatureDefinitionPower power) : IOtherCharacterTurnEndedListener
    {
        public void OnOtherCharacterTurnEnded(GameLocationCharacter owner, GameLocationCharacter ender)
        {
            var rulesetOwner = owner.RulesetCharacter;
            var id = (ActionDefinitions.Id)ExtraActionId.GuardianPullToggle;

            if (rulesetOwner is not { IsDeadOrDyingOrUnconscious: false } ||
                ender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !SubclassEditionContext.Uses2024 ||
                !InnovationArmor.InGuardianMode(rulesetOwner) ||
                ArmorerLevel(rulesetOwner) < 15 ||
                !(rulesetOwner.IsToggleEnabled(id) || (rulesetOwner.GetOriginalHero()?.IsToggleEnabled(id) ?? false)) ||
                !ender.IsOppositeSide(owner.Side) ||
                !owner.CanReact() ||
                !owner.IsWithinRange(ender, 6) ||
                !owner.CanPerceiveTarget(ender))
            {
                return;
            }

            var usablePower = PowerProvider.Get(power, rulesetOwner);

            if (rulesetOwner.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                return;
            }

            owner.SpendActionType(ActionDefinitions.ActionType.Reaction);
            owner.MyExecuteActionPowerNoCost(usablePower, ender);
        }
    }
}
