using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Models.Tabletop2024Context;

namespace SolastaUnfinishedBusiness.Subclasses;

// Path of the World Tree (2024 Player's Handbook), Barbarian subclass
[UsedImplicitly]
public sealed class PathOfTheWorldTree : AbstractSubclass
{
    private const string Name = "PathOfTheWorldTree";

    public PathOfTheWorldTree()
    {
        // LEVEL 03

        // Vitality of the Tree: Vitality Surge

        var powerVitalitySurge = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}VitalitySurge")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.OnRageStartAutomatic)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.Create().SetTempHpForm(1).Build())
                    .Build())
            .AddCustomSubFeatures(new ModifyEffectDescriptionTempHp($"Power{Name}VitalitySurge", false))
            .AddToDB();

        // Vitality of the Tree: Life-Giving Force

        var powerLifeGivingForce = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}LifeGivingForce")
            .SetGuiPresentation(Category.Feature, CureWounds)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.TurnStart)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 2, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.Create().SetTempHpForm(0, DieType.D6, 1).Build())
                    .SetParticleEffectParameters(CureWounds)
                    .Build())
            .AddCustomSubFeatures(
                ValidatorsValidatePowerUse.IsRaging,
                new ModifyEffectDescriptionTempHp($"Power{Name}LifeGivingForce", true))
            .AddToDB();

        var featureSetVitality = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}VitalityOfTheTree")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerVitalitySurge, powerLifeGivingForce)
            .AddToDB();

        // LEVEL 06

        // Branches of the Tree (Tier 1/2: a Reaction used automatically when an enemy within 30 feet starts its turn
        // while you rage, the target is pulled next to you and can't move for the rest of the turn)

        var conditionBranches = ConditionDefinitionBuilder
            .Create($"Condition{Name}BranchesOfTheTree")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetFeatures(FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
            .AddToDB();

        var powerBranches = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BranchesOfTheTree")
            .SetGuiPresentation(Category.Feature, Entangle)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, true,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                        AttributeDefinitions.Strength, 8)
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(MotionForm.MotionType.DragToOrigin, 6)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionBranches, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Entangle)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        powerBranches.AddCustomSubFeatures(new OtherTurnStartedBranches(powerBranches));

        // LEVEL 10

        // Battering Roots: 10 feet of extra reach on your turn with Heavy or Versatile melee weapons and one of the
        // Push or Topple mastery properties (chosen when the feature is learned)

        var reach = new IncreaseWeaponReach(2, IsHeavyOrVersatileMeleeWeapon, $"Feature{Name}BatteringRoots",
            c => GameLocationCharacter.GetFromActor(c) is not { } gl || Gui.Battle == null || gl.IsMyTurn());

        var featureBatteringRootsPush = FeatureDefinitionBuilder
            .Create($"Feature{Name}BatteringRootsPush")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(reach, new ExtraMastery(MasteryProperty.Push))
            .AddToDB();

        var featureBatteringRootsTopple = FeatureDefinitionBuilder
            .Create($"Feature{Name}BatteringRootsTopple")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(reach, new ExtraMastery(MasteryProperty.Topple))
            .AddToDB();

        var featureSetBatteringRoots = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}BatteringRoots")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(featureBatteringRootsPush, featureBatteringRootsTopple)
            .AddToDB();

        // LEVEL 14

        // Travel along the Tree (Tier 2: 60 feet as a Bonus Action while raging, or 150 feet once per Rage)

        var conditionLongTravelUsed = ConditionDefinitionBuilder
            .Create($"Condition{Name}TravelUsed")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ExtraConditionInterruption.SourceRageStop)
            .AddToDB();

        var powerTravel = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TravelAlongTheTree")
            .SetGuiPresentation(Category.Feature, DimensionDoor)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(MistyStep.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Position)
                    .SetDurationData(DurationType.Instantaneous)
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        var powerTravelFar = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TravelAlongTheTreeFar")
            .SetGuiPresentation(Category.Feature, DimensionDoor)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(MistyStep.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 30, TargetType.Position)
                    .SetDurationData(DurationType.Instantaneous)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build(),
                        EffectFormBuilder.ConditionForm(conditionLongTravelUsed, ConditionForm.ConditionOperation.Add,
                            true, true))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c =>
                    c.HasConditionOfTypeOrSubType(ConditionRaging) && !c.HasConditionOfType(conditionLongTravelUsed.Name)))
            .AddToDB();

        var featureSetTravel = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}TravelAlongTheTree")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerTravel, powerTravelFar)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PathOfTheWorldTree, 256))
            .AddFeaturesAtLevel(3, featureSetVitality)
            .AddFeaturesAtLevel(6, powerBranches)
            .AddFeaturesAtLevel(10, featureSetBatteringRoots)
            .AddFeaturesAtLevel(14, featureSetTravel)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Barbarian;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceBarbarianPrimalPath;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static bool IsHeavyOrVersatileMeleeWeapon(
        RulesetAttackMode attackMode, RulesetItem rulesetItem, RulesetCharacter character)
    {
        var item = attackMode?.SourceDefinition as ItemDefinition ?? rulesetItem?.ItemDefinition;

        return item is { IsWeapon: true } &&
               ValidatorsWeapon.IsMelee(item) &&
               (item.WeaponDescription.WeaponTags.Contains(TagsDefinitions.WeaponTagHeavy) ||
                item.WeaponDescription.WeaponTags.Contains(TagsDefinitions.WeaponTagVersatile));
    }

    private sealed class OtherTurnStartedBranches(FeatureDefinitionPower power) : IOtherCharacterTurnStartedListener
    {
        public void OnOtherCharacterTurnStarted(GameLocationCharacter owner, GameLocationCharacter starter)
        {
            var rulesetOwner = owner.RulesetCharacter;

            if (rulesetOwner is not { IsDeadOrDyingOrUnconscious: false } ||
                starter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !rulesetOwner.HasConditionOfTypeOrSubType(ConditionRaging) ||
                !starter.IsOppositeSide(owner.Side) ||
                !owner.CanReact() ||
                !owner.IsWithinRange(starter, 6) ||
                !owner.CanPerceiveTarget(starter))
            {
                return;
            }

            var usablePower = PowerProvider.Get(power, rulesetOwner);

            owner.SpendActionType(ActionDefinitions.ActionType.Reaction);
            owner.MyExecuteActionPowerNoCost(usablePower, starter);
        }
    }

    private sealed class ExtraMastery(MasteryProperty mastery) : IExtraWeaponMasteryProvider
    {
        public MasteryProperty[] GetExtraMasteries(RulesetCharacter character, RulesetAttackMode attackMode)
        {
            return IsHeavyOrVersatileMeleeWeapon(attackMode, null, character) &&
                   GameLocationCharacter.GetFromActor(character) is { } gl &&
                   (Gui.Battle == null || gl.IsMyTurn())
                ? [mastery]
                : [];
        }
    }

    // Vitality Surge: temporary Hit Points equal to the barbarian level.
    // Life-Giving Force: a number of d6 equal to the Rage Damage bonus
    private sealed class ModifyEffectDescriptionTempHp(string powerName, bool dice) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == powerName;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var form = effectDescription.EffectForms.First(x => x.TemporaryHitPointsForm != null)
                .TemporaryHitPointsForm;

            if (dice)
            {
                form.DiceNumber = RageHelpers.RageDamage(character);
            }
            else
            {
                form.BonusHitPoints = RageHelpers.BarbarianLevel(character);
            }

            return effectDescription;
        }
    }
}
