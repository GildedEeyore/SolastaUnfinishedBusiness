using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Validators;
using TA;
using UnityEngine.AddressableAssets;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDieRollModifiers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionActionAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionMovementAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionProficiencys;

namespace SolastaUnfinishedBusiness.Models;

public static partial class Tabletop2024Context
{
    private const string FeatSteadyAim = "FeatSteadyAim";

    internal static readonly FeatureDefinitionPower PowerFeatSteadyAim = FeatureDefinitionPowerBuilder
        .Create($"Power{FeatSteadyAim}")
        .SetGuiPresentation(Category.Feature, Sprites.GetSprite(FeatSteadyAim, Resources.PowerSteadyAim, 256, 128))
        .SetUsesFixed(ActivationTime.BonusAction)
        .SetEffectDescription(
            EffectDescriptionBuilder
                .Create()
                .SetDurationData(DurationType.Round)
                .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .SetConditionForm(
                            ConditionDefinitionBuilder
                                .Create($"Condition{FeatSteadyAim}Advantage")
                                .SetGuiPresentation(Category.Condition,
                                    ConditionGuided)
                                .SetPossessive()
                                .SetSilent(Silent.WhenAddedOrRemoved)
                                .SetSpecialInterruptions(ConditionInterruption.Attacks)
                                .AddFeatures(
                                    FeatureDefinitionCombatAffinityBuilder
                                        .Create($"CombatAffinity{FeatSteadyAim}")
                                        .SetGuiPresentation($"Power{FeatSteadyAim}", Category.Feature,
                                            Gui.NoLocalization)
                                        .SetMyAttackAdvantage(AdvantageType.Advantage)
                                        .AddToDB())
                                .AddToDB(),
                            ConditionForm.ConditionOperation.Add)
                        .Build(),
                    EffectFormBuilder
                        .Create()
                        .SetConditionForm(
                            ConditionDefinitionBuilder
                                .Create($"Condition{FeatSteadyAim}Restrained")
                                .SetGuiPresentation(Category.Condition)
                                .SetSilent(Silent.WhenAddedOrRemoved)
                                .AddFeatures(MovementAffinityConditionRestrained)
                                .AddToDB(),
                            ConditionForm.ConditionOperation.Add)
                        .Build())
                .SetParticleEffectParameters(PowerFunctionWandFearCommand)
                .SetImpactEffectParameters(new AssetReference())
                .Build())
        .AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => GameLocationCharacter.GetFromActor(c) is { UsedTacticalMoves: 0 }))
        .AddToDB();

    internal static readonly ConditionDefinition ConditionReduceSneakDice = ConditionDefinitionBuilder
        .Create("ConditionReduceSneakDice")
        .SetGuiPresentationNoContent(true)
        .SetSilent(Silent.WhenAddedOrRemoved)
        .SetConditionType(ConditionType.Detrimental)
        .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
        .AllowMultipleInstances()
        .SetSpecialInterruptions(ConditionInterruption.Attacks)
        .AddToDB();

    // Swashbuckler options of Cunning Strike (Panache and Dashing Strikes)
    internal static FeatureDefinitionPower PowerCunningStrikeGoad;
    internal static FeatureDefinitionPower PowerCunningStrikeTerrify;
    internal static FeatureDefinitionPower PowerCunningStrikeAwe;
    internal static FeatureDefinitionPower PowerCunningStrikeInvigorate;
    internal static FeatureDefinitionPower PowerCunningStrikeParryingStance;
    private static ConditionDefinition _conditionInvigorate;
    private static ConditionDefinition _conditionParryingStance;

    internal static FeatureDefinitionFeatureSet _featureSetRogueCunningStrike;
    private static FeatureDefinition _featureRogueImprovedCunningStrike;
    private static FeatureDefinitionFeatureSet _featureSetRogueDeviousStrike;

    private static readonly ConditionDefinition ConditionWithdrawn = ConditionDefinitionBuilder
        .Create(ConditionDefinitions.ConditionDisengaging, "ConditionWithdrawn")
        .SetSilent(Silent.None)
        .SetParentCondition(ConditionDefinitions.ConditionDisengaging)
        .SetFeatures()
        .SetFixedAmount(0)
        .AddCustomSubFeatures(new ActionFinishedByWithdraw())
        .AddToDB();

    private static void LoadRogueCunningStrike()
    {
        const string Cunning = "RogueCunningStrike";
        const string Devious = "RogueDeviousStrike";

        var powerPool = FeatureDefinitionPowerBuilder
            .Create($"Power{Cunning}")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.Individuals)
                    .Build())
            .AddToDB();

        // Disarm

        var combatAffinityDisarmed = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{Cunning}Disarmed")
            .SetGuiPresentation($"Condition{Cunning}Disarmed", Category.Condition, Gui.NoLocalization)
            .SetMyAttackAdvantage(AdvantageType.Disadvantage)
            .AddToDB();

        var conditionDisarmed = ConditionDefinitionBuilder
            .Create($"Condition{Cunning}Disarmed")
            .SetGuiPresentation(Category.Condition, Gui.EmptyContent, ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .AddFeatures(combatAffinityDisarmed)
            .AddToDB();

        var powerDisarm = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Disarm")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionDisarmed, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Poison

        var powerPoison = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Poison")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(
                                ConditionDefinitions.ConditionPoisoned, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Trip

        var powerTrip = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Trip")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(MotionForm.MotionType.FallProne)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Withdraw

        var powerWithdraw = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Withdraw")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.Position)
                    .Build())
            .AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                PowerUsesSneakDiceTooltipModifier.Instance,
                new CustomBehaviorFilterTargetingPositionHalfMove())
            .AddToDB();

        //
        // DEVIOUS STRIKES - LEVEL 14
        //

        // Dazed

        var actionAffinityDazedOnlyMovement = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{Devious}DazedOnlyMovement")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(false, false, freeOnce: false, reaction: false, noCost: false)
            .AddToDB();

        var conditionDazedOnlyMovement = ConditionDefinitionBuilder
            .Create($"Condition{Devious}DazedOnlyMovement")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetConditionType(ConditionType.Detrimental)
            .AddFeatures(actionAffinityDazedOnlyMovement)
            .AddToDB();

        var actionAffinityDazed = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{Devious}Dazed")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(reaction: false, bonus: false)
            .AddToDB();

        var conditionDazed = ConditionDefinitionBuilder
            .Create(ConditionDazzled, $"Condition{Devious}Dazed")
            .SetGuiPresentation(Category.Condition, ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(actionAffinityDazed)
            .AddCustomSubFeatures(new ActionFinishedByMeDazed(conditionDazedOnlyMovement))
            .AddToDB();

        var powerDaze = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Devious}Daze")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool, 2)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionDazed, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Knock Out

        var conditionKnockOut = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionIncapacitated, $"Condition{Devious}KnockOut")
            .SetGuiPresentation(Category.Condition, Gui.EmptyContent, ConditionDefinitions.ConditionAsleep)
            .SetParentCondition(ConditionDefinitions.ConditionIncapacitated)
            .SetFeatures()
            .SetSpecialInterruptions(ConditionInterruption.Damaged)
            .AddToDB();

        var powerKnockOut = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Devious}KnockOut")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool, 5)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        var powerKnockOutApply = FeatureDefinitionPowerBuilder
            .Create($"Power{Devious}KnockOutApply")
            .SetGuiPresentation($"Power{Devious}KnockOut", Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionKnockOut, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        // Obscure

        var powerObscure = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Devious}Obscure")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.NoCost, powerPool, 3)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(ConditionDefinitions.ConditionBlinded,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        //
        // SWASHBUCKLER OPTIONS (Panache and Dashing Strikes): only granted by the Swashbuckler subclass
        //

        // Goad

        var conditionGoad = ConditionDefinitionBuilder
            .Create($"Condition{Cunning}Goad")
            .SetGuiPresentation(Category.Condition, Gui.EmptyContent, ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .AddToDB();

        conditionGoad.AddCustomSubFeatures(new RoguishSwashbuckler.ModifyAttackActionModifierPanache(conditionGoad));

        PowerCunningStrikeGoad = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Goad")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PowerCunningStrikeGoad", Resources.PowerGoad, 128))
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionGoad, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Terrify (Scion of the Three, Strike Fear): the target is Frightened for 1 minute and repeats the save at the
        // end of each of its turns

        PowerCunningStrikeTerrify = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Terrify")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PowerCunningStrikeAwe", Resources.PowerAwe, 128))
            .SetSharedPool(ActivationTime.NoCost, powerPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(ConditionDefinitions.ConditionFrightened,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Awe: the effect is applied after the attack, to every enemy within 30 feet

        PowerCunningStrikeAwe = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Awe")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PowerCunningStrikeAwe", Resources.PowerAwe, 128))
            .SetSharedPool(ActivationTime.NoCost, powerPool, 3)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Invigorate: the ally is chosen after the attack

        var combatAffinityInvigorate = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{Cunning}Invigorate")
            .SetGuiPresentation($"Condition{Cunning}Invigorate", Category.Condition, Gui.NoLocalization)
            .SetMyAttackModifierDie(DieType.D6)
            .AddToDB();

        var savingThrowAffinityInvigorate = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{Cunning}Invigorate")
            .SetGuiPresentation($"Condition{Cunning}Invigorate", Category.Condition, Gui.NoLocalization)
            .SetModifiers(FeatureDefinitionSavingThrowAffinity.ModifierType.AddDice, DieType.D6, 1, false,
                AttributeDefinitions.Charisma,
                AttributeDefinitions.Constitution,
                AttributeDefinitions.Dexterity,
                AttributeDefinitions.Intelligence,
                AttributeDefinitions.Strength,
                AttributeDefinitions.Wisdom)
            .AddToDB();

        _conditionInvigorate = ConditionDefinitionBuilder
            .Create($"Condition{Cunning}Invigorate")
            .SetGuiPresentation(Category.Condition, ConditionBlessed)
            .SetPossessive()
            .SetFeatures(combatAffinityInvigorate, savingThrowAffinityInvigorate)
            .AddToDB();

        PowerCunningStrikeInvigorate = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}Invigorate")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerCunningStrikeInvigorate", Resources.PowerInvigorate, 128))
            .SetSharedPool(ActivationTime.NoCost, powerPool, 2)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // Parrying Stance

        var attributeModifierParryingStance = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{Cunning}ParryingStance")
            .SetGuiPresentation($"Condition{Cunning}ParryingStance", Category.Condition, Gui.NoLocalization)
            .SetAddConditionAmount(AttributeDefinitions.ArmorClass)
            .AddToDB();

        _conditionParryingStance = ConditionDefinitionBuilder
            .Create($"Condition{Cunning}ParryingStance")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionMagicallyArmored)
            .SetPossessive()
            .SetFixedAmount(1)
            .SetFeatures(attributeModifierParryingStance)
            .AddToDB();

        PowerCunningStrikeParryingStance = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Cunning}ParryingStance")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerCunningStrikeParryingStance", Resources.PowerParryingStance, 128))
            .SetSharedPool(ActivationTime.NoCost, powerPool, 2)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, PowerUsesSneakDiceTooltipModifier.Instance)
            .AddToDB();

        // MAIN

        powerPool.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new CustomBehaviorCunningStrike(powerPool, powerKnockOut, powerKnockOutApply, powerWithdraw));

        PowerBundle.RegisterPowerBundle(powerPool, true,
            powerDisarm, powerPoison, powerTrip, powerWithdraw, powerDaze, powerKnockOut, powerObscure,
            PowerCunningStrikeGoad, PowerCunningStrikeAwe, PowerCunningStrikeInvigorate,
            PowerCunningStrikeParryingStance, PowerCunningStrikeTerrify);

        var actionAffinityToggle = FeatureDefinitionActionAffinityBuilder
            .Create(ActionAffinitySorcererMetamagicToggle, "ActionAffinityCunningStrikeToggle")
            .SetGuiPresentationNoContent(true)
            .SetAuthorizedActions((Id)ExtraActionId.CunningStrikeToggle)
            .AddToDB();

        _featureSetRogueCunningStrike = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Cunning}")
            .SetGuiPresentation($"Power{Cunning}", Category.Feature)
            .SetFeatureSet(powerPool, actionAffinityToggle, powerDisarm, powerPoison, powerTrip, powerWithdraw)
            .AddToDB();

        _featureRogueImprovedCunningStrike = FeatureDefinitionBuilder
            .Create($"FeatureImproved{Cunning}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        _featureSetRogueDeviousStrike = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Devious}")
            .SetGuiPresentation($"Power{Devious}", Category.Feature)
            .SetFeatureSet(powerDaze, powerKnockOut, powerObscure)
            .AddToDB();
    }

    internal static void SwitchRogueReliableTalent()
    {
        Rogue.FeatureUnlocks.RemoveAll(x => x.FeatureDefinition == DieRollModifierRogueReliableTalent);

        Rogue.FeatureUnlocks.Add(Main.Settings.EnableRogueReliableTalent2024
            ? new FeatureUnlockByLevel(DieRollModifierRogueReliableTalent, 7)
            : new FeatureUnlockByLevel(DieRollModifierRogueReliableTalent, 11));

        Rogue.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    internal static void SwitchRogueSlipperyMind()
    {
        ProficiencyRogueSlipperyMind.Proficiencies.Remove(AttributeDefinitions.Charisma);

        if (Main.Settings.EnableRogueSlipperyMind2024)
        {
            ProficiencyRogueSlipperyMind.Proficiencies.Add(AttributeDefinitions.Charisma);
            ProficiencyRogueSlipperyMind.GuiPresentation.description = "Feature/&RogueSlipperyMindExtendedDescription";
        }
        else
        {
            ProficiencyRogueSlipperyMind.GuiPresentation.description = "Feature/&RogueSlipperyMindDescription";
        }
    }

    internal static void SwitchRogueSteadyAim()
    {
        Rogue.FeatureUnlocks.RemoveAll(x => x.FeatureDefinition == PowerFeatSteadyAim);

        if (Main.Settings.EnableRogueSteadyAim2024)
        {
            Rogue.FeatureUnlocks.Add(new FeatureUnlockByLevel(PowerFeatSteadyAim, 3));
        }

        Rogue.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
        RoguishAssassin.RefreshStandaloneFeatures();
        SubclassEditionSwashbuckler.RefreshStandaloneFeatures();
    }

    internal static void SwitchRogueBlindSense()
    {
        Rogue.FeatureUnlocks.RemoveAll(x => x.FeatureDefinition == FeatureDefinitionSenses.SenseRogueBlindsense);

        if (!Main.Settings.RemoveRogueBlindSense2024)
        {
            Rogue.FeatureUnlocks.Add(new FeatureUnlockByLevel(FeatureDefinitionSenses.SenseRogueBlindsense, 14));
        }

        Rogue.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    internal static bool IsSneakAttackValid(
        ActionModifier attackModifier,
        GameLocationCharacter attacker,
        GameLocationCharacter defender)
    {
        // only trigger if it hasn't used sneak attack yet
        if (!attacker.OncePerTurnIsValid("AdditionalDamageRogueSneakAttack") ||
            !attacker.OncePerTurnIsValid("AdditionalDamageRoguishHoodlumNonFinesseSneakAttack") ||
            !attacker.OncePerTurnIsValid("AdditionalDamageRoguishDuelistDaringDuel") ||
            !attacker.OncePerTurnIsValid("AdditionalDamageRoguishSwashbucklerRakishAudacity1v1") ||
            !attacker.OncePerTurnIsValid("AdditionalDamageRoguishUmbralStalkerDeadlyShadows"))
        {
            return false;
        }

        var advantageType = ComputeAdvantage(attackModifier.AttackAdvantageTrends);

        return advantageType switch
        {
            AdvantageType.Advantage => true,
            AdvantageType.Disadvantage => false,
            _ =>
                // it's an attack with a nearby enemy (standard sneak attack)
                ServiceRepository.GetService<IGameLocationBattleService>()
                    .IsConsciousCharacterOfSideNextToCharacter(defender, attacker.Side, attacker) ||
                // it's a Duelist and target is dueling with him
                RoguishDuelist.TargetIsDuelingWithRoguishDuelist(attacker, defender, advantageType) ||
                // it's a Swashbuckler and meets 1v1 conditions
                RoguishSwashbuckler.IsRakishAudacity1v1Valid(attacker, defender, advantageType) ||
                // it's an Umbral Stalker and source or target are in dim light or darkness
                RoguishUmbralStalker.SourceOrTargetAreNotBright(attacker, defender, advantageType)
        };
    }

    internal static void SwitchRogueCunningStrike()
    {
        Rogue.FeatureUnlocks.RemoveAll(x =>
            x.FeatureDefinition == _featureSetRogueCunningStrike ||
            x.FeatureDefinition == _featureRogueImprovedCunningStrike ||
            x.FeatureDefinition == _featureSetRogueDeviousStrike);

        if (Main.Settings.EnableRogueCunningStrike2024)
        {
            Rogue.FeatureUnlocks.AddRange(
                new FeatureUnlockByLevel(_featureSetRogueCunningStrike, 5),
                new FeatureUnlockByLevel(_featureRogueImprovedCunningStrike, 11),
                new FeatureUnlockByLevel(_featureSetRogueDeviousStrike, 14));
        }

        Rogue.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
        RoguishAssassin.RefreshStandaloneFeatures();
        SubclassEditionSwashbuckler.RefreshStandaloneFeatures();
    }

    private sealed class CustomBehaviorCunningStrike(
        FeatureDefinitionPower powerRogueCunningStrike,
        FeatureDefinitionPower powerKnockOut,
        FeatureDefinitionPower powerKnockOutApply,
        FeatureDefinitionPower powerWithdraw)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe
    {
        private readonly List<FeatureDefinitionPower> _selectedPowers = [];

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
            _selectedPowers.Clear();

            var rulesetAttacker = attacker.RulesetCharacter;

            if (!rulesetAttacker.IsToggleEnabled((Id)ExtraActionId.CunningStrikeToggle) ||
                !IsSneakAttackValid(actionModifier, attacker, defender))
            {
                yield break;
            }

            var aborted = false;
            var attempts = rulesetAttacker.GetClassLevel(Rogue) >= 11 ? 2 : 1;
            var usablePower = PowerProvider.Get(powerRogueCunningStrike, rulesetAttacker);
            RulesetUsablePower savedUsablePower = null;

            for (var i = 0; i < attempts; i++)
            {
                yield return attacker.MyReactToSpendPowerBundle(
                    usablePower,
                    [defender],
                    attacker,
                    powerRogueCunningStrike.Name,
                    reactionValidated: ReactionValidated,
                    reactionNotValidated: ReactionNotValidated,
                    battleManager: battleManager);

                if (aborted)
                {
                    break;
                }

                if (_selectedPowers.Count < 1)
                {
                    continue;
                }

                // don't offer 1st selected effect again
                savedUsablePower = PowerProvider.Get(_selectedPowers[0], rulesetAttacker);
                rulesetAttacker.UsablePowers.Remove(PowerProvider.Get(_selectedPowers[0], rulesetAttacker));
            }

            // recover first selected usable power
            if (savedUsablePower != null)
            {
                rulesetAttacker.UsablePowers.Add(savedUsablePower);
            }

            yield break;

            void ReactionValidated(ReactionRequestSpendBundlePower reactionRequest)
            {
                // determine selected power to collect cost
                var option = reactionRequest.SelectedSubOption;
                var subPowers = powerRogueCunningStrike.GetBundle()?.SubPowers;

                if (subPowers == null)
                {
                    return;
                }

                var selectedPower = subPowers[option];

                _selectedPowers.Add(selectedPower);

                // inflict condition passing power cost on amount to be deducted later on from sneak dice
                rulesetAttacker.InflictCondition(
                    ConditionReduceSneakDice.Name,
                    DurationType.Round,
                    0,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    ConditionReduceSneakDice.Name,
                    selectedPower.CostPerUse,
                    0,
                    0);
            }

            void ReactionNotValidated(ReactionRequestSpendBundlePower reactionRequest)
            {
                aborted = true;
            }
        }

        // handle Knock Out exception which should apply condition after attack
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            foreach (var selectedPower in _selectedPowers)
            {
                if (selectedPower == powerKnockOut)
                {
                    yield return HandleKnockOut(attacker, defender);
                }
                else if (selectedPower == powerWithdraw)
                {
                    yield return HandleWithdraw(action, attacker);
                }
                else if (selectedPower.Name == "PowerRogueCunningStrikeTrip")
                {
                    HandleVersatileTrickster(attacker, defender);
                }
                else if (rollOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
                {
                    if (selectedPower == PowerCunningStrikeAwe)
                    {
                        HandleAwe(attacker);
                    }
                    else if (selectedPower == PowerCunningStrikeInvigorate)
                    {
                        yield return HandleInvigorate(battleManager, attacker);
                    }
                    else if (selectedPower == PowerCunningStrikeParryingStance)
                    {
                        HandleParryingStance(attacker);
                    }
                }
            }

            _selectedPowers.Clear();
        }

        // Versatile Trickster: the Trip option also affects another creature within 5 feet of the Mage Hand
        private static void HandleVersatileTrickster(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (!rulesetAttacker.HasAnyFeature(SubclassEditionRogue.VersatileTricksterMarkerName))
            {
                return;
            }

            var hand = Spells.SpellBuilders.GetMageHand(rulesetAttacker);

            if (hand == null || Gui.Battle == null)
            {
                return;
            }

            var dc = 8 +
                     AttributeDefinitions.ComputeAbilityScoreModifier(
                         rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Dexterity)) +
                     rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            foreach (var enemy in Gui.Battle.GetContenders(attacker).ToArray())
            {
                var rulesetEnemy = enemy.RulesetCharacter;

                if (enemy == defender ||
                    rulesetEnemy is not { IsDeadOrDyingOrUnconscious: false } ||
                    DistanceCalculation.GetDistanceFromCharacters(hand, enemy) > 1)
                {
                    continue;
                }

                var outcome = rulesetEnemy.MakeSimpleSavingThrow(
                    AttributeDefinitions.Dexterity, dc, PowerCunningStrikeAwe);

                if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
                {
                    continue;
                }

                rulesetEnemy.InflictCondition(
                    ConditionDefinitions.ConditionProne.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.Guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    ConditionDefinitions.ConditionProne.Name,
                    0,
                    0,
                    0);
            }
        }

        // Awe: each enemy within 30 feet must succeed on a Wisdom save or be Charmed until the end of the rogue's next turn
        private static void HandleAwe(GameLocationCharacter attacker)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var dc = 8 +
                     AttributeDefinitions.ComputeAbilityScoreModifier(
                         rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Dexterity)) +
                     rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            foreach (var enemy in Gui.Battle.GetContenders(attacker, withinRange: 6).ToArray())
            {
                var rulesetEnemy = enemy.RulesetCharacter;

                if (rulesetEnemy is not { IsDeadOrDyingOrUnconscious: false } ||
                    rulesetEnemy.IsImmuneToCondition(RuleDefinitions.ConditionCharmed, rulesetAttacker.Guid, out _))
                {
                    continue;
                }

                var outcome = rulesetEnemy.MakeSimpleSavingThrow(
                    AttributeDefinitions.Wisdom, dc, PowerCunningStrikeAwe, conditionType: RuleDefinitions.ConditionCharmed);

                if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
                {
                    continue;
                }

                rulesetEnemy.InflictCondition(
                    ConditionDefinitions.ConditionCharmed.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.Guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    ConditionDefinitions.ConditionCharmed.Name,
                    0,
                    0,
                    0);
            }
        }

        // Invigorate: a creature the rogue can see within 30 feet adds 1d6 to attack rolls and saving throws
        private static IEnumerator HandleInvigorate(
            GameLocationBattleManager battleManager, GameLocationCharacter attacker)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var candidates = Gui.Battle
                .GetContenders(attacker, isOppositeSide: false, excludeSelf: false, withinRange: 6)
                .Where(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false })
                .ToList();

            if (candidates.Count == 0)
            {
                yield break;
            }

            var chosen = candidates[0];

            if (candidates.Count > 1)
            {
                yield return attacker.MyReactToSelectOption(
                    attacker,
                    "Invigorate",
                    "CustomReactionInvigorateDescription".Formatted(Category.Reaction, attacker.Name),
                    candidates.Select(x => (x.Name, true)).ToList(),
                    option => chosen = candidates[option],
                    candidates.IndexOf(attacker) < 0 ? 0 : candidates.IndexOf(attacker),
                    battleManager);
            }

            var rulesetChosen = chosen.RulesetCharacter;

            rulesetChosen.InflictCondition(
                _conditionInvigorate.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                _conditionInvigorate.Name,
                0,
                0,
                0);
        }

        // Parrying Stance: bonus to AC equal to a d6 roll until the start of the rogue's next turn
        private static void HandleParryingStance(GameLocationCharacter attacker)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var roll = rulesetAttacker.RollDie(
                DieType.D6, RollContext.None, false, AdvantageType.None, out var firstRoll, out var secondRoll);

            rulesetAttacker.ShowDieRoll(
                DieType.D6, firstRoll, secondRoll, advantage: AdvantageType.None,
                title: _conditionParryingStance.GuiPresentation.Title);

            rulesetAttacker.InflictCondition(
                _conditionParryingStance.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                _conditionParryingStance.Name,
                roll,
                0,
                0);
        }

        private IEnumerator HandleWithdraw(CharacterAction action, GameLocationCharacter attacker)
        {
            yield return CampaignsContext.SelectPosition(action, powerWithdraw);

            var position = action.ActionParams.Positions[0];

            if (attacker.LocationPosition == position)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            rulesetAttacker.InflictCondition(
                ConditionWithdrawn.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                // all disengaging in game is set under TagCombat (why?)
                AttributeDefinitions.TagCombat,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                ConditionWithdrawn.Name,
                attacker.UsedTacticalMoves,
                0,
                0);

            var distance = (int)int3.Distance(attacker.LocationPosition, position);

            attacker.UsedTacticalMoves -= distance;
            attacker.UsedTacticalMovesChanged?.Invoke(attacker);

            var actionParams = new CharacterActionParams(
                attacker, Id.TacticalMove, MoveStance.Run, position, LocationDefinitions.Orientation.North)
            {
                BoolParameter3 = false, BoolParameter5 = false
            };

            action.ResultingActions.Add(new CharacterActionMove(actionParams));
        }

        private IEnumerator HandleKnockOut(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var rulesetDefender = defender.RulesetActor;

            if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerKnockOutApply, rulesetAttacker);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    private sealed class ActionFinishedByMeDazed(
        // ReSharper disable once SuggestBaseTypeForParameterInConstructor
        ConditionDefinition conditionDazedOnlyMovement) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action is not (CharacterActionMove or CharacterActionDash))
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionDazedOnlyMovement.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionDazedOnlyMovement.Name,
                0,
                0,
                0);
        }
    }

    private sealed class ActionFinishedByWithdraw : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            var actingCharacter = action.ActingCharacter;

            if (action is not CharacterActionMoveStepBase || actingCharacter.MovingToDestination)
            {
                yield break;
            }

            var rulesetCharacter = actingCharacter.RulesetCharacter;

            if (!rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagCombat, ConditionWithdrawn.Name, out var activeCondition))
            {
                yield break;
            }

            actingCharacter.UsedTacticalMoves = activeCondition.Amount;
            actingCharacter.UsedTacticalMovesChanged?.Invoke(actingCharacter);
            rulesetCharacter.RemoveCondition(activeCondition);
        }
    }
}
