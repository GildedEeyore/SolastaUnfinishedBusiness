using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Behaviors.Specific;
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
// Aspect of the Wilds is chosen with a power that recharges on a long rest, and Salmon uses Freedom of
// Movement's movement rules in place of a swim speed.
internal static class SubclassEditionBarbarian
{
    private const string Name = "PathOfTheSpiritsWildHeart";

    internal static string LionActiveConditionName;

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

    private static bool IsLargeOrSmaller(GameLocationCharacter defender)
    {
        var size = defender.RulesetCharacter?.SizeDefinition;

        return size != CharacterSizeDefinitions.Huge &&
               size != CharacterSizeDefinitions.Gargantuan &&
               size != CharacterSizeDefinitions.DragonSize &&
               size != CharacterSizeDefinitions.SpiderQueenSize;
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

        // Dash and Disengage as part of activating the Rage, and both together as a Bonus Action while it is active
        var eagleStart = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RageOfTheWildsEagleStart")
            .SetGuiPresentation($"FeatureSet{Name}RageOfTheWildsEagle", Category.Feature)
            .SetUsesFixed(ActivationTime.OnRageStartAutomatic)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 0, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionDashingBonus),
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionDisengaging))
                    .Build())
            .AddToDB();

        var eagleAction = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RageOfTheWildsEagleAction")
            .SetGuiPresentation($"FeatureSet{Name}RageOfTheWildsEagle", Category.Feature,
                FeatureDefinitionPowers.PowerMonkStepOfTheWindDash)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 0, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionDashingBonus),
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionDisengaging))
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        var eagle = BuildOption("RageOfTheWildsEagle", eagleStart, eagleAction);

        // Allies have Advantage against enemies within 5 feet of you (the Totem Warrior's Wolf Leadership)
        var wolf = BuildOption("RageOfTheWildsWolf",
            Find<FeatureDefinitionFeatureSet>("FeatureSetPathOfTheSpiritsWolfLeadership"));

        return BuildChoice("RageOfTheWilds", bear, eagle, wolf);
    }

    // level 6: Aspect of the Wilds (Owl, Panther or Salmon): chosen with a power that recharges on a long rest,
    // so the choice can be changed after each long rest
    internal static FeatureDefinition BuildAspectOfTheWilds()
    {
        var master = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AspectOfTheWilds")
            .SetGuiPresentation($"FeatureSet{Name}AspectOfTheWilds", Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .AddToDB();

        var aspects = new (string Option, FeatureDefinition Feature)[]
        {
            ("Owl", FeatureDefinitionSenses.SenseSuperiorDarkvision),
            ("Panther", FeatureDefinitionMovementAffinitys.MovementAffinitySpiderClimb),
            ("Salmon", FeatureDefinitionMovementAffinitys.MovementAffinityFreedomOfMovement)
        };

        var conditions = aspects
            .Select(x => ConditionDefinitionBuilder
                .Create($"Condition{Name}AspectOfTheWilds{x.Option}")
                .SetGuiPresentation($"FeatureSet{Name}AspectOfTheWilds{x.Option}", Category.Feature,
                    ConditionDefinitions.ConditionBarkskin)
                .SetPossessive()
                .SetFeatures(x.Feature)
                .AddToDB())
            .ToArray();

        var subPowers = new List<FeatureDefinitionPower>();

        for (var i = 0; i < aspects.Length; i++)
        {
            var forms = new List<EffectForm>();

            for (var j = 0; j < aspects.Length; j++)
            {
                if (j != i)
                {
                    forms.Add(EffectFormBuilder.ConditionForm(
                        conditions[j], ConditionForm.ConditionOperation.Remove, true, true));
                }
            }

            forms.Add(EffectFormBuilder.ConditionForm(conditions[i], ConditionForm.ConditionOperation.Add, true, true));

            var subPower = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"Power{Name}AspectOfTheWilds{aspects[i].Option}")
                .SetGuiPresentation($"FeatureSet{Name}AspectOfTheWilds{aspects[i].Option}", Category.Feature,
                    SpellDefinitions.Barkskin)
                .SetSharedPool(ActivationTime.NoCost, master)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.UntilLongRest)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms([.. forms])
                        .Build())
                .AddToDB();

            subPower.AddCustomSubFeatures(new RefreshAfterPower());
            subPowers.Add(subPower);
        }

        PowerBundle.RegisterPowerBundle(master, false, subPowers);

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}AspectOfTheWilds")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(master)
            .AddToDB();
    }

    private sealed class RefreshAfterPower : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.RefreshAll();

            yield break;
        }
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

        // enemies within 5 feet have Disadvantage on attack rolls against targets other than you or another Barbarian
        // who has this option active (a marker condition tells which Barbarians have it active)
        var lionActive = BuildRagePower("PowerOfTheWildsLionActive", "PowerOfTheWildsLion");

        var combatAffinityLion = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{Name}PowerOfTheWildsLion")
            .SetGuiPresentation($"FeatureSet{Name}PowerOfTheWildsLion", Category.Feature, Gui.NoLocalization)
            .SetMyAttackAdvantage(AdvantageType.Disadvantage)
            .SetSituationalContext(ExtraSituationalContext.IsNotConditionSourceOrLionBarbarian)
            .AddToDB();

        var conditionLionAura = ConditionDefinitionBuilder
            .Create($"Condition{Name}PowerOfTheWildsLionAura")
            .SetGuiPresentation($"FeatureSet{Name}PowerOfTheWildsLion", Category.Feature,
                ConditionDefinitions.ConditionDistracted)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ExtraConditionInterruption.SourceRageStop)
            .SetFeatures(combatAffinityLion)
            .AddToDB();

        combatAffinityLion.requiredCondition = conditionLionAura;

        var lionAura = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PowerOfTheWildsLionAura")
            .SetGuiPresentation($"FeatureSet{Name}PowerOfTheWildsLion", Category.Feature)
            .SetUsesFixed(ActivationTime.PermanentUnlessIncapacitated)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Cube, 3)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionLionAura))
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        LionActiveConditionName = $"Condition{Name}PowerOfTheWildsLionActive";

        var lion = BuildOption("PowerOfTheWildsLion", lionActive, lionAura);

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
            .AddCustomSubFeatures(
                ValidatorsValidatePowerUse.IsRaging,
                new RestrictReactionAttackMode((_, _, defender, _, _) => IsLargeOrSmaller(defender)))
            .AddToDB();

        var ram = BuildOption("PowerOfTheWildsRam", ramPower);

        return BuildChoice("PowerOfTheWilds", falcon, lion, ram);
    }

    // Path of the Berserker: Intimidating Presence is a Bonus Action that doesn't need a Rage, and it is restored
    // by expending a use of your Rage (here a second power that costs a use of your Rage)
    internal static FeatureDefinition BuildBerserkerIntimidatingPresence()
    {
        const string BerserkerName = "PathBerserkerIntimidatingPresence2024";

        var powerLongRest = FeatureDefinitionPowerBuilder
            .Create($"Power{BerserkerName}")
            .SetGuiPresentation($"FeatureSet{BerserkerName}", Category.Feature,
                FeatureDefinitionPowers.PowerBerserkerIntimidatingPresence)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Strength, 8)
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerBerserkerIntimidatingPresence)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(
                                ConditionDefinitions.ConditionFrightened,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        powerLongRest.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => c.GetRemainingPowerUses(powerLongRest) > 0));

        var powerRageCost = FeatureDefinitionPowerBuilder
            .Create(powerLongRest, $"Power{BerserkerName}RageCost")
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.RagePoints)
            .AddToDB();

        powerRageCost.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => c.GetRemainingPowerUses(powerLongRest) == 0));

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{BerserkerName}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerLongRest, powerRageCost)
            .AddToDB();
    }
}
