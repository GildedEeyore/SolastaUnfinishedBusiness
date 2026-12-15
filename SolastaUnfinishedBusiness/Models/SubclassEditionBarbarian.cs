using System.Collections.Generic;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Path of the Wild Heart. It is the same definition as the 2014 Totem Warrior (PathOfTheSpirits): in the
// 2024 modes its features are swapped for the ones below.
//
// Deviations: Speak with Animals, Beast Sense and Commune with Nature do not exist in the game. Animal Friendship
// and Find Traps (the spells the Totem Warrior already used) are the closest equivalents and cost a rest use.
// Aspect of the Wilds cannot be changed after a Long Rest (it is chosen at level up), Salmon uses Freedom of
// Movement's movement rules in place of a swim speed, and Ram does not check the target size.
internal static class SubclassEditionBarbarian
{
    private const string Name = "PathOfTheSpiritsWildHeart";

    private static FeatureDefinitionFeatureSet BuildOption(string option, params FeatureDefinition[] features)
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}{option}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(features)
            .AddToDB();
    }

    private static FeatureDefinitionFeatureSet BuildChoice(string choice, params FeatureDefinition[] options)
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}{choice}")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(options)
            .AddToDB();
    }

    // a rage power that applies a condition until the rage stops
    private static FeatureDefinitionPower BuildRagePower(
        string name, string guiName, params FeatureDefinition[] features)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Name}{name}")
            .SetGuiPresentation($"FeatureSet{Name}{guiName}", Category.Feature, ConditionDefinitions.ConditionBarkskin)
            .SetPossessive()
            // don't use vanilla RageStop with permanent conditions
            .SetSpecialInterruptions(ExtraConditionInterruption.SourceRageStop)
            .SetFeatures(features)
            .AddToDB();

        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}{name}")
            .SetGuiPresentation($"FeatureSet{Name}{guiName}", Category.Feature)
            .SetUsesFixed(ActivationTime.OnRageStartAutomatic)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildSpellPower(string name, SpellDefinition spell, RechargeRate recharge)
    {
        var effectDescription = EffectDescriptionBuilder
            .Create(spell.EffectDescription)
            .Build();

        effectDescription.difficultyClassComputation = EffectDifficultyClassComputation.AbilityScoreAndProficiency;

        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}{name}")
            .SetGuiPresentation(spell.GuiPresentation)
            .SetUsesFixed(ActivationTime.Action, recharge)
            .SetEffectDescription(effectDescription)
            .AddToDB();
    }

    private static T Find<T>(string name) where T : BaseDefinition
    {
        return SubclassEditionInventor.Find<T>(name);
    }

    // level 3: Animal Speaker
    internal static FeatureDefinition BuildAnimalSpeaker()
    {
        return BuildOption("AnimalSpeaker",
            BuildSpellPower("AnimalSpeaker", SpellDefinitions.AnimalFriendship, RechargeRate.ShortRest));
    }

    // level 3: Rage of the Wilds (Bear, Eagle or Wolf)
    internal static FeatureDefinition BuildRageOfTheWilds()
    {
        // Resistance to every damage type except Force, Necrotic, Psychic and Radiant
        var bear = BuildOption("RageOfTheWildsBear",
            BuildRagePower("RageOfTheWildsBear", "RageOfTheWildsBear",
                DamageAffinityAcidResistance,
                DamageAffinityBludgeoningResistanceTrue,
                DamageAffinityColdResistance,
                DamageAffinityFireResistance,
                DamageAffinityLightningResistance,
                DamageAffinityPiercingResistanceTrue,
                DamageAffinityPoisonResistance,
                DamageAffinitySlashingResistanceTrue,
                DamageAffinityThunderResistance));

        // Dash and Disengage as a Bonus Action while the Rage is active
        var eagle = BuildOption("RageOfTheWildsEagle",
            BuildRagePower("RageOfTheWildsEagle", "RageOfTheWildsEagle",
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{Name}RageOfTheWildsEagle")
                    .SetGuiPresentation($"FeatureSet{Name}RageOfTheWildsEagle", Category.Feature, Gui.NoLocalization)
                    .SetAuthorizedActions(Id.DashBonus, Id.DisengageBonus)
                    .AddToDB()));

        // Allies have Advantage against enemies within 5 feet of you (the Totem Warrior's Wolf Leadership)
        var wolf = BuildOption("RageOfTheWildsWolf",
            Find<FeatureDefinitionFeatureSet>("FeatureSetPathOfTheSpiritsWolfLeadership"));

        return BuildChoice("RageOfTheWilds", bear, eagle, wolf);
    }

    // level 6: Aspect of the Wilds (Owl, Panther or Salmon)
    internal static FeatureDefinition BuildAspectOfTheWilds()
    {
        var owl = BuildOption("AspectOfTheWildsOwl", FeatureDefinitionSenses.SenseSuperiorDarkvision);
        var panther = BuildOption("AspectOfTheWildsPanther", FeatureDefinitionMovementAffinitys.MovementAffinitySpiderClimb);
        var salmon = BuildOption("AspectOfTheWildsSalmon",
            FeatureDefinitionMovementAffinitys.MovementAffinityFreedomOfMovement);

        return BuildChoice("AspectOfTheWilds", owl, panther, salmon);
    }

    // level 10: Nature Speaker
    internal static FeatureDefinition BuildNatureSpeaker()
    {
        return BuildOption("NatureSpeaker",
            BuildSpellPower("NatureSpeaker", SpellDefinitions.FindTraps, RechargeRate.ShortRest));
    }

    // level 14: Power of the Wilds (Falcon, Lion or Ram)
    internal static FeatureDefinition BuildPowerOfTheWilds()
    {
        // flies while raging (the Totem Warrior's honed eagle)
        var falcon = BuildOption("PowerOfTheWildsFalcon",
            Find<FeatureDefinitionPower>("PowerPathOfTheSpiritsHonedAnimalAspectsEagle"));

        // enemies within 5 feet have Disadvantage against targets other than you (the honed bear)
        var lion = BuildOption("PowerOfTheWildsLion",
            Find<FeatureDefinitionPower>("PowerPathOfTheSpiritsHonedAnimalAspectsBear"));

        var ramPower = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PowerOfTheWildsRam")
            .SetGuiPresentation($"FeatureSet{Name}PowerOfTheWildsRam", Category.Feature)
            .SetUsesFixed(ActivationTime.OnAttackHitMeleeAuto)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.MeleeHit, 1, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.FallProne)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        var ram = BuildOption("PowerOfTheWildsRam", ramPower);

        return BuildChoice("PowerOfTheWilds", falcon, lion, ram);
    }

}
