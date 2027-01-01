using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Circle of the Sea (2024 Player's Handbook), Druid subclass
//
// Deviations: Gust of Wind and Control Water do not exist in the game: Misty Step and Freedom of Movement stand in.
// Wrath of the Sea can be manifested with or without a target; the 5 foot (10 foot at level 6) Emanation is a reach
// check around the Druid. Pushing ignores the "Large or smaller" limit. The Emanation is not dropped when the Druid
// is Incapacitated: it can be dismissed or runs out after 10 minutes. Swim and Fly Speeds use a 30 foot base.
// Oceanic Gift: the willing creature uses the Druid's spell save DC and Wisdom modifier for its strikes.
[UsedImplicitly]
public sealed class CircleOfTheSea : AbstractSubclass
{
    internal const string Name = "CircleOfTheSea";

    public CircleOfTheSea()
    {
        // LEVEL 03

        // Circle of the Sea Spells

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&CircleOfTheSeaTitle", "Feature/&AutoPreparedSpellsCircleOfTheSeaDescription")
            .SetAutoTag("Circle")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, FogCloud, MistyStep, Shatter, Thunderwave),
                BuildSpellGroup(5, LightningBolt),
                BuildSpellGroup(7, FreedomOfMovement, IceStorm),
                BuildSpellGroup(9, ConjureElemental, HoldMonster))
            .SetSpellcastingClass(Druid)
            .AddToDB();

        var bonusCantrips = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrips{Name}")
            .SetGuiPresentationNoContent(true)
            .SetBonusCantrips(RayOfFrost)
            .AddToDB();

        // Wrath of the Sea

        var conditionWrath = BuildWrathCondition("", false, false);
        var conditionWrath10 = BuildWrathCondition("10", true, false);
        var conditionWrathGift = BuildWrathCondition("Gift", false, true);
        var conditionWrathGift10 = BuildWrathCondition("Gift10", true, true);

        var conditionNames = new[]
        {
            conditionWrath.Name, conditionWrath10.Name, conditionWrathGift.Name, conditionWrathGift10.Name
        };

        var powerStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WrathStrike")
            .SetGuiPresentation(Category.Feature, PowerOathOfJugementWeightOfJustice)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(BuildStrikeEffect())
            .AddToDB();

        powerStrike.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionNames)),
            new ModifyEffectDescriptionWrathStrike(powerStrike, conditionNames));

        foreach (var condition in new[] { conditionWrath, conditionWrath10, conditionWrathGift, conditionWrathGift10 })
        {
            condition.Features.Add(powerStrike);
            condition.AddCustomSubFeatures(AddUsablePowersFromCondition.Marker);
        }

        var powerDismiss = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WrathDismiss")
            .SetGuiPresentation(Category.Feature, PowerOathOfJugementWeightOfJustice)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        conditionNames
                            .Select(x => EffectFormBuilder.ConditionForm(
                                DatabaseRepository.GetDatabase<ConditionDefinition>().GetElement(x),
                                ConditionForm.ConditionOperation.Remove))
                            .ToArray())
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionNames)))
            .AddToDB();

        // manifest around yourself, no target

        var powerManifest = BuildManifest("Manifest", ActivationTime.BonusAction, 1, conditionWrath, conditionWrath10,
            false, false, false);

        // manifest around yourself and strike a creature in the Emanation in the same Bonus Action

        var powerManifestStrike = BuildManifest("ManifestStrike", ActivationTime.BonusAction, 1, conditionWrath,
            conditionWrath10, false, true, false);

        var featureSetWrath = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WrathOfTheSea")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(powerManifest, powerManifestStrike, powerStrike, powerDismiss)
            .AddToDB();

        // LEVEL 06

        // Aquatic Affinity

        var moveModeSwim = FeatureDefinitionMoveModeBuilder
            .Create($"MoveMode{Name}AquaticAffinity")
            .SetGuiPresentationNoContent(true)
            .SetMode(MoveMode.Swim, 6)
            .AddToDB();

        var featureSetAquaticAffinity = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}AquaticAffinity")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(moveModeSwim)
            .AddToDB();

        // LEVEL 10

        // Stormborn is part of the Wrath conditions (10 variants): Fly Speed and Cold, Lightning and Thunder Resistance

        var featureStormborn = FeatureDefinitionBuilder
            .Create($"Feature{Name}Stormborn")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 14

        // Oceanic Gift

        var powerGift = BuildManifest("OceanicGift", ActivationTime.BonusAction, 1, conditionWrathGift,
            conditionWrathGift10, true, false, false);

        var powerGiftTwo = BuildManifest("OceanicGiftTwo", ActivationTime.BonusAction, 2, conditionWrathGift,
            conditionWrathGift10, true, false, true);

        var featureSetOceanicGift = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}OceanicGift")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(powerGift, powerGiftTwo)
            .AddToDB();

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.CircleOfTheSea, 256))
            .AddFeaturesAtLevel(2, autoPreparedSpells, bonusCantrips, featureSetWrath)
            .AddFeaturesAtLevel(6, featureSetAquaticAffinity)
            .AddFeaturesAtLevel(10, featureStormborn)
            .AddFeaturesAtLevel(14, featureSetOceanicGift)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => Druid;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceDruidCircle;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static ConditionDefinition BuildWrathCondition(string suffix, bool stormborn, bool gift)
    {
        var builder = ConditionDefinitionBuilder
            .Create($"Condition{Name}Wrath{suffix}")
            .SetGuiPresentation($"Power{Name}WrathStrike", Category.Feature, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            // frost and ocean spray around the Druid, so the Emanation can be seen
            .CopyParticleReferences(PowerDomainElementalHeraldOfTheElementsCold)
            .SetSpecialInterruptions(ConditionInterruption.BattleEnd);

        if (stormborn)
        {
            builder.SetFeatures(
                FeatureDefinitionMoveModes.MoveModeFly6,
                FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityThunderResistance);
        }

        _ = gift;

        var condition = builder.AddToDB();

        condition.GuiPresentation.description = Gui.EmptyContent;

        return condition;
    }

    private static EffectDescription BuildStrikeEffect()
    {
        return EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Instantaneous)
            .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
            .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                EffectDifficultyClassComputation.FixedValue, AttributeDefinitions.Wisdom, 8)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetDamageForm(DamageTypeCold, 1, DieType.D6)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 3)
                    .Build())
            .SetParticleEffectParameters(ConeOfCold)
            .Build();
    }

    // the Emanation around the Druid (or the willing creature)
    private static FeatureDefinitionPowerSharedPool BuildManifest(
        string name,
        ActivationTime activationTime,
        int cost,
        ConditionDefinition condition,
        ConditionDefinition condition10,
        bool onAlly,
        bool withStrike,
        bool alsoSelf)
    {
        var effect = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 10)
            .SetParticleEffectParameters(ConeOfCold);

        if (onAlly)
        {
            effect.SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique);
            effect.SetEffectForms(EffectFormBuilder.ConditionForm(condition));
        }
        else if (withStrike)
        {
            effect.SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique);
            effect.SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                EffectDifficultyClassComputation.FixedValue, AttributeDefinitions.Wisdom, 8);
            effect.SetEffectForms(
                EffectFormBuilder.ConditionForm(condition, ConditionForm.ConditionOperation.Add, true, true),
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetDamageForm(DamageTypeCold, 1, DieType.D6)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 3)
                    .Build());
        }
        else
        {
            effect.SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self);
            effect.SetEffectForms(EffectFormBuilder.ConditionForm(condition));
        }

        var power = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}{name}")
            .SetGuiPresentation(Category.Feature, PowerOathOfJugementWeightOfJustice)
            .SetSharedPool(activationTime, PowerDruidWildShape, cost)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetShowCasting(false)
            .SetEffectDescription(effect.Build())
            .AddToDB();

        if (withStrike)
        {
            power.AddCustomSubFeatures(new ModifyEffectDescriptionWrathStrike(power, []));
        }

        power.AddCustomSubFeatures(
            new ModifyEffectDescriptionWrath(power, condition, condition10, alsoSelf));

        return power;
    }

    // spell save DC and Wisdom modifier of the Druid that manifested the Emanation
    private static (int dc, int wisdom, RulesetCharacter source) GetSaveData(RulesetCharacter character, IEnumerable<string> conditionNames)
    {
        var source = character;

        var condition = character.ConditionsByCategory
            .SelectMany(x => x.Value)
            .FirstOrDefault(x => conditionNames.Contains(x.ConditionDefinition.Name));

        if (condition != null &&
            condition.SourceGuid != character.Guid &&
            EffectHelpers.GetCharacterByGuid(condition.SourceGuid) is { } druid)
        {
            source = druid;
        }

        var wisdom = AttributeDefinitions.ComputeAbilityScoreModifier(
            source.TryGetAttributeValue(AttributeDefinitions.Wisdom));

        return (8 + source.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus) + wisdom, wisdom, source);
    }

    //
    // Wrath of the Sea strike: Wisdom modifier d6 (minimum 1), spell save DC, 5 or 10 foot reach
    //

    private sealed class ModifyEffectDescriptionWrathStrike(
        FeatureDefinitionPower power,
        string[] conditionNames) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var (dc, wisdom, source) = GetSaveData(character, conditionNames.Length == 0
                ? DatabaseRepository.GetDatabase<ConditionDefinition>()
                    .Where(x => x.Name.StartsWith($"Condition{Name}Wrath"))
                    .Select(x => x.Name)
                    .ToArray()
                : conditionNames);

            effectDescription.fixedSavingThrowDifficultyClass = dc;
            effectDescription.difficultyClassComputation = EffectDifficultyClassComputation.FixedValue;

            var damageForm = effectDescription.FindFirstDamageForm();

            if (damageForm != null)
            {
                damageForm.DiceNumber = wisdom < 1 ? 1 : wisdom;
            }

            // Aquatic Affinity: 10 foot Emanation
            if (source.GetClassLevel(Druid) >= 6)
            {
                effectDescription.rangeParameter = 2;
            }

            return effectDescription;
        }
    }

    //
    // Manifest: Stormborn benefits from level 10, and Oceanic Gift (level 14) can include the Druid as well
    //

    private sealed class ModifyEffectDescriptionWrath(
        FeatureDefinitionPower power,
        ConditionDefinition condition,
        ConditionDefinition condition10,
        bool alsoSelf) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var level = character.GetClassLevel(Druid);

            foreach (var form in effectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Condition &&
                                     x.ConditionForm.ConditionDefinition == condition))
            {
                form.ConditionForm.conditionDefinition = level >= 10 ? condition10 : condition;
                form.ConditionForm.conditionDefinitionName = form.ConditionForm.conditionDefinition.Name;
            }

            if (level >= 6 && effectDescription.TargetType == TargetType.IndividualsUnique &&
                effectDescription.targetSide == Side.Enemy)
            {
                effectDescription.rangeParameter = 2;
            }

            if (alsoSelf && effectDescription.EffectForms.All(x => x.FormType != EffectForm.EffectFormType.Condition || !x.ConditionForm.applyToSelf))
            {
                var selfForm = EffectFormBuilder.ConditionForm(
                    level >= 10 ? condition10 : condition, ConditionForm.ConditionOperation.Add, true, true);

                effectDescription.EffectForms.Add(selfForm);
            }

            var (dc, _, _) = GetSaveData(character, []);

            if (effectDescription.HasSavingThrow)
            {
                effectDescription.fixedSavingThrowDifficultyClass = dc;
                effectDescription.difficultyClassComputation = EffectDifficultyClassComputation.FixedValue;

                var damageForm = effectDescription.FindFirstDamageForm();

                if (damageForm != null)
                {
                    var wisdom = AttributeDefinitions.ComputeAbilityScoreModifier(
                        character.TryGetAttributeValue(AttributeDefinitions.Wisdom));

                    damageForm.DiceNumber = wisdom < 1 ? 1 : wisdom;
                }
            }

            return effectDescription;
        }
    }
}
