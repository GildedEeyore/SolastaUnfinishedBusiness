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
using SolastaUnfinishedBusiness.Behaviors.Specific;
using static RuleDefinitions;
using static AttributeDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionSubclassChoices;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// College of Spirits (Ravenloft: The Horrors Within), Bard subclass
[UsedImplicitly]
public sealed class CollegeOfSpirits : AbstractSubclass
{
    private const string Name = "CollegeOfSpirits";
    private const int RangeInCells = 6; // 30 feet

    // index + 1 is the number on the Spirits from Beyond table
    internal static readonly string[] SpiritNames =
    [
        "Beloved", "Sharpshooter", "Avenger", "Renegade", "FortuneTeller", "Wayfarer",
        "Trickster", "Shade", "Arsonist", "Coward", "Brute", "Priest"
    ];

    private static readonly List<ConditionDefinition> ChannelingConditions = [];
    private static readonly List<FeatureDefinitionPower> UnleashPowers = [];
    private static readonly List<FeatureDefinitionPower> ControlledChannelingPowers = [];

    private static FeatureDefinition _featureMysticalConnection;
    private static ConditionDefinition _conditionPowerFromBeyondUsed;

    public CollegeOfSpirits()
    {
        // LEVEL 03 - Channeler

        const string ChannelerName = $"FeatureSet{Name}Channeler";

        // Guiding Whispers: Guidance with a range of 60 feet
        var featureGuidingWhispersRange = FeatureDefinitionBuilder
            .Create($"Feature{Name}GuidingWhispersRange")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        featureGuidingWhispersRange.AddCustomSubFeatures(
            new ModifyEffectDescriptionGuidingWhispers(featureGuidingWhispersRange));

        var bonusCantripGuidingWhispers = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrips{Name}GuidingWhispers")
            .SetGuiPresentationNoContent(true)
            .SetBonusCantrips(Guidance)
            .AddToDB();

        // Spiritual Focus: gaming set proficiency
        var proficiencySpiritualFocus = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}SpiritualFocus")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.ToolOrExpertise, GetDefinition<ToolTypeDefinition>("GamingSetDiceType").Name)
            .AddToDB();

        var featureSetChanneler = FeatureDefinitionFeatureSetBuilder
            .Create(ChannelerName)
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(bonusCantripGuidingWhispers, featureGuidingWhispersRange, proficiencySpiritualFocus)
            .AddToDB();

        // LEVEL 03 - Spirits from Beyond

        const string SpiritsFromBeyondName = $"FeatureSet{Name}SpiritsFromBeyond";

        var powerControlledChanneling = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ControlledChanneling")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.BardicInspiration)
            .AddToDB();

        for (var i = 0; i < SpiritNames.Length; i++)
        {
            var spiritName = SpiritNames[i];
            var spiritNumber = i + 1;

            // the condition that keeps the spirit channeled and grants the power to unleash it
            var powerUnleash = BuildUnleashPower(spiritName, spiritNumber);

            UnleashPowers.Add(powerUnleash);

            var conditionChanneling = ConditionDefinitionBuilder
                .Create($"Condition{Name}Channeling{spiritName}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(powerUnleash)
                .AddCustomSubFeatures(new OnConditionAddedOrRemovedUnleash())
                .AddToDB();

            ChannelingConditions.Add(conditionChanneling);

            var powerChannel = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"Power{Name}Channel{spiritName}")
                .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
                .SetSharedPool(ActivationTime.BonusAction, powerControlledChanneling)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .Build())
                .AddToDB();

            // only reachable through the Controlled Channeling bundle, so hidden from the power menu
            powerChannel.AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden, new ValidatePowerUseControlledChanneling(spiritNumber));
            ControlledChannelingPowers.Add(powerChannel);
        }

        PowerBundle.RegisterPowerBundle(powerControlledChanneling, false, ControlledChannelingPowers);

        _featureMysticalConnection = FeatureDefinitionBuilder
            .Create($"Feature{Name}MysticalConnection")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var featureSpirits = FeatureDefinitionBuilder
            .Create($"Feature{Name}SpiritsBehavior")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeSpirits())
            .AddToDB();

        var featureSetSpiritsFromBeyond = FeatureDefinitionFeatureSetBuilder
            .Create(SpiritsFromBeyondName)
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                [featureSpirits, powerControlledChanneling, .. ControlledChannelingPowers])
            .AddToDB();

        // LEVEL 06 - Empowered Channeling

        // Spiritual Manifestation: Spirit Guardians always prepared, free cast once per long rest
        var autoPreparedSpellsSpiritualManifestation = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}SpiritualManifestation")
            .SetGuiPresentationNoContent(true)
            .SetAutoTag("College")
            .SetSpellcastingClass(CharacterClassDefinitions.Bard)
            .SetPreparedSpellGroups(BuildSpellGroup(6, SpiritGuardians))
            .AddToDB();

        var powerSpiritualManifestation = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SpiritualManifestation")
            .SetGuiPresentation(Category.Feature, SpiritGuardians)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        powerSpiritualManifestation.AddCustomSubFeatures(
            new MagicEffectFinishedByMeFreeCast(powerSpiritualManifestation, SpiritGuardians.Name));

        // Spiritual Manifestation: when you cast Spirit Guardians you can modify it so that you and allies within the Emanation
        // have Half Cover, once per Short or Long Rest. The game has no hook for an area that follows a caster to
        // grant a condition to who is inside it, so the condition is given to you and the allies within 15 feet when
        // the spell is cast and lasts as long as the spell
        var conditionSpiritualManifestationCover = ConditionDefinitionBuilder
            .Create($"Condition{Name}SpiritualManifestationCover")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}SpiritualManifestationCover")
                    .SetGuiPresentation($"Condition{Name}SpiritualManifestationCover", Category.Condition,
                        "UI/&HasHalfCover")
                    .SetPermanentCover(CoverType.Half)
                    .AddToDB())
            .AddToDB();

        var powerSpiritualManifestationCover = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SpiritualManifestationCover")
            .SetGuiPresentation(Category.Feature, SpiritGuardians)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        powerSpiritualManifestationCover.AddCustomSubFeatures(
            new MagicEffectFinishedByMeSpiritualManifestationCover(
                powerSpiritualManifestationCover, conditionSpiritualManifestationCover));

        // Power from Beyond: once per turn, bonus 1d6 on a Bard spell that deals damage or restores Hit Points
        _conditionPowerFromBeyondUsed = ConditionDefinitionBuilder
            .Create($"Condition{Name}PowerFromBeyondUsed")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialDuration(DurationType.Round, 1)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var featurePowerFromBeyond = FeatureDefinitionBuilder
            .Create($"Feature{Name}PowerFromBeyond")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMePowerFromBeyond())
            .AddToDB();

        var featureSetEmpoweredChanneling = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}EmpoweredChanneling")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                featurePowerFromBeyond,
                autoPreparedSpellsSpiritualManifestation,
                powerSpiritualManifestation,
                powerSpiritualManifestationCover)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.CollegeOfSpirits, 256))
            .AddFeaturesAtLevel(3, featureSetChanneler, featureSetSpiritsFromBeyond)
            .AddFeaturesAtLevel(6, featureSetEmpoweredChanneling)
            .AddFeaturesAtLevel(14, _featureMysticalConnection)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Bard;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => SubclassChoiceBardColleges;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    //
    // Unleashing a Spirit: one power for each of the 12 spirits
    //

    private static FeatureDefinitionPower BuildUnleashPower(string spiritName, int spiritNumber)
    {
        var effect = spiritNumber switch
        {
            1 => SingleTarget(Side.All)
                .SetEffectForms(HealingForm(1, false))
                .Build(),
            2 => SingleTarget(Side.Enemy)
                .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeForce, 1, DieType.D6))
                .Build(),
            3 => SingleTarget(Side.All)
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                .SetEffectForms(EffectFormBuilder.ConditionForm(BuildAvengerCondition()))
                .Build(),
            4 => SingleTarget(Side.All)
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                .SetEffectForms(EffectFormBuilder.ConditionForm(BuildRenegadeCondition()))
                .Build(),
            5 => SingleTarget(Side.All)
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                .SetEffectForms(EffectFormBuilder.ConditionForm(BuildFortuneTellerCondition()))
                .Build(),
            6 => SingleTarget(Side.All)
                .SetDurationData(DurationType.Minute, 1)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .SetTempHpForm(0, DieType.D6, 1)
                        .Build(),
                    EffectFormBuilder.ConditionForm(BuildWayfarerCondition()))
                .Build(),
            7 => SingleTarget(Side.Enemy)
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                .SetSavingThrowData(false, Wisdom, true, EffectDifficultyClassComputation.SpellCastingFeature)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                        .SetDamageForm(DamageTypePsychic, 2, DieType.D6)
                        .Build(),
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.Negates)
                        .SetConditionForm(
                            ConditionDefinitions.ConditionCharmed, ConditionForm.ConditionOperation.Add)
                        .Build())
                .Build(),
            8 => SingleTarget(Side.All)
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                .SetEffectForms(EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionInvisible))
                .Build(),
            9 => SingleTarget(Side.Enemy)
                .SetSavingThrowData(false, Dexterity, true, EffectDifficultyClassComputation.SpellCastingFeature)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                        .SetDamageForm(DamageTypeFire, 4, DieType.D6)
                        .Build())
                .Build(),
            10 => Emanation()
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                .SetSavingThrowData(false, Wisdom, true, EffectDifficultyClassComputation.SpellCastingFeature)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.Negates)
                        .SetConditionForm(
                            ConditionDefinitions.ConditionFrightened, ConditionForm.ConditionOperation.Add)
                        .Build())
                .Build(),
            11 => Emanation()
                .SetSavingThrowData(false, Strength, true, EffectDifficultyClassComputation.SpellCastingFeature)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                        .SetDamageForm(DamageTypeThunder, 3, DieType.D6)
                        .Build(),
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.Negates)
                        .SetConditionForm(
                            ConditionDefinitions.ConditionProne, ConditionForm.ConditionOperation.Add)
                        .Build())
                .Build(),
            _ => SingleTarget(Side.All)
                .SetEffectForms(
                    HealingForm(2, false),
                    BuildPriestRemoveConditionForm())
                .Build()
        };

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Unleash{spiritName}")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(effect)
            .AddToDB();

        power.AddCustomSubFeatures(new ModifyEffectDescriptionSpirit(power, spiritNumber));

        return power;
    }

    private static EffectDescriptionBuilder SingleTarget(Side side)
    {
        return EffectDescriptionBuilder
            .Create()
            .SetTargetingData(side, RangeType.Distance, RangeInCells, TargetType.IndividualsUnique);
    }

    // simplified: a 30-foot Emanation originating from the target is a 30-foot sphere centered on a point within 30 feet
    private static EffectDescriptionBuilder Emanation()
    {
        return EffectDescriptionBuilder
            .Create()
            .SetTargetingData(Side.Enemy, RangeType.Distance, RangeInCells, TargetType.Sphere, RangeInCells);
    }

    // same mechanic as Lesser Restoration: one condition from the list ends on the target
    private static EffectForm BuildPriestRemoveConditionForm()
    {
        var lesserRestorationForm = LesserRestoration.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.Condition);

        return EffectFormBuilder
            .Create()
            .SetConditionForm(
                lesserRestorationForm.ConditionForm.ConditionDefinition,
                lesserRestorationForm.ConditionForm.Operation,
                false,
                false,
                ConditionDefinitions.ConditionBlinded,
                ConditionDefinitions.ConditionCharmed,
                ConditionDefinitions.ConditionDeafened,
                ConditionDefinitions.ConditionParalyzed,
                ConditionDefinitions.ConditionPoisoned,
                ConditionDefinitions.ConditionStunned)
            .Build();
    }

    private static EffectForm HealingForm(int diceNumber, bool variablePool)
    {
        return EffectFormBuilder
            .Create()
            .SetHealingForm(HealingComputation.Dice, 0, DieType.D6, diceNumber, variablePool,
                HealingCap.MaximumHitPoints)
            .Build();
    }

    private static ConditionDefinition BuildAvengerCondition()
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Name}Avenger")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        condition.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeAvenger(condition));

        return condition;
    }

    private static ConditionDefinition BuildRenegadeCondition()
    {
        // the target can teleport up to 30 feet to an unoccupied space it can see
        var powerTeleport = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RenegadeTeleport")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(EffectDescriptionBuilder.Create(MistyStep).Build())
            .AddToDB();

        return ConditionDefinitionBuilder
            .Create($"Condition{Name}Renegade")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(powerTeleport)
            .SetSpecialInterruptions(ConditionInterruption.UsePowerExecuted)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();
    }

    private static ConditionDefinition BuildFortuneTellerCondition()
    {
        return ConditionDefinitionBuilder
            .Create($"Condition{Name}FortuneTeller")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}FortuneTeller")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Advantage)
                    .AddToDB(),
                FeatureDefinitionSavingThrowAffinitys.SavingThrowAffinityAdvantageToAll,
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create($"AbilityCheckAffinity{Name}FortuneTeller")
                    .SetGuiPresentationNoContent(true)
                    .BuildAndSetAffinityGroups(
                        CharacterAbilityCheckAffinity.Advantage,
                        abilityProficiencyPairs:
                        [
                            (Strength, string.Empty), (Dexterity, string.Empty), (Constitution, string.Empty),
                            (Intelligence, string.Empty), (Wisdom, string.Empty), (Charisma, string.Empty)
                        ])
                    .AddToDB())
            .AddToDB();
    }

    private static ConditionDefinition BuildWayfarerCondition()
    {
        return ConditionDefinitionBuilder
            .Create($"Condition{Name}Wayfarer")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}Wayfarer")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(2) // 10 feet
                    .AddToDB())
            .AddToDB();
    }

    //
    // Channeling helpers
    //

    private static int GetMaxDieNumber(RulesetCharacter character)
    {
        return character.GetBardicInspirationDieValue() switch
        {
            DieType.D8 => 8,
            DieType.D10 => 10,
            DieType.D12 => 12,
            _ => 6
        };
    }

    private static void RemoveChanneledSpirits(RulesetCharacter character)
    {
        character.RemoveAllConditionsOfType(ChannelingConditions.Select(x => x.Name).ToArray());
    }

    private static void ChannelSpirit(RulesetCharacter character, int spiritNumber)
    {
        var condition = ChannelingConditions[spiritNumber - 1];

        if (character.HasConditionOfType(condition.Name))
        {
            return;
        }

        var activeCondition = RulesetCondition.CreateActiveCondition(
            character.Guid,
            condition,
            DurationType.UntilShortRest,
            0,
            TurnOccurenceType.StartOfTurn,
            character.Guid,
            character.CurrentFaction.Name);

        character.AddConditionOfCategory(TagEffect, activeCondition);
    }

    private sealed class ValidatePowerUseControlledChanneling(int spiritNumber) : IValidatePowerUse
    {
        // the chosen spirit's number must be less than or equal to the highest number on the Bardic Inspiration die
        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower power)
        {
            return spiritNumber <= GetMaxDieNumber(character);
        }
    }

    // grants the Unleash power while a spirit is channeled; unlike AddUsablePowersFromCondition it does not
    // terminate the power's effect on removal, or unleashing would immediately end its own conditions
    private sealed class OnConditionAddedOrRemovedUnleash : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            AddUsablePowersFromCondition.Marker.OnConditionAdded(target, rulesetCondition);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var powers = rulesetCondition.ConditionDefinition.Features.OfType<FeatureDefinitionPower>().ToArray();

            target.UsablePowers.RemoveAll(x => powers.Contains(x.PowerDefinition));
        }
    }

    // must be a character wide hook: IPowerOrSpellFinishedByMe only fires from the used power itself
    private sealed class MagicEffectFinishedByMeSpirits : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCharacter = attacker.RulesetCharacter;
            var baseDefinition = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            if (baseDefinition == PowerBardGiveBardicInspiration)
            {
                // giving Bardic Inspiration calls forth a random spirit, two with Mystical Connection
                var dieType = rulesetCharacter.GetBardicInspirationDieValue();

                if (dieType == DieType.D1)
                {
                    yield break;
                }

                RemoveChanneledSpirits(rulesetCharacter);

                var roll = RollDie(dieType, AdvantageType.None, out var firstRoll, out var secondRoll);

                rulesetCharacter.ShowDieRoll(dieType, firstRoll, secondRoll, advantage: AdvantageType.None,
                    title: Gui.Localize($"Feature/&FeatureSet{Name}SpiritsFromBeyondTitle"));

                if (!rulesetCharacter.HasAnyFeature(_featureMysticalConnection))
                {
                    ChannelSpirit(rulesetCharacter, roll);

                    yield break;
                }

                // Mystical Connection: roll twice and choose one of the two spirits, or any spirit on a repeated number
                var roll2 = RollDie(dieType, AdvantageType.None, out firstRoll, out secondRoll);

                rulesetCharacter.ShowDieRoll(dieType, firstRoll, secondRoll, advantage: AdvantageType.None,
                    title: Gui.Localize($"Feature/&Feature{Name}MysticalConnectionTitle"));

                var numbers = roll == roll2
                    ? Enumerable.Range(1, GetMaxDieNumber(rulesetCharacter)).ToList()
                    : [roll, roll2];
                var chosen = numbers[0];

                yield return action.ActingCharacter.MyReactToSelectOption(
                    action.ActingCharacter,
                    "MysticalConnection",
                    Gui.Localize("Reaction/&CustomReactionMysticalConnectionDescription"),
                    numbers
                        .Select(x => (Gui.Format("Reaction/&CustomReactionMysticalConnectionOption",
                            x.ToString(),
                            Gui.Localize($"Feature/&Power{Name}Channel{SpiritNames[x - 1]}Title")), true))
                        .ToList(),
                    option => chosen = numbers[option]);

                ChannelSpirit(rulesetCharacter, chosen);
            }
            else if (baseDefinition is FeatureDefinitionPower power)
            {
                var index = ControlledChannelingPowers.IndexOf(power);

                if (index >= 0)
                {
                    // Controlled Channeling: the bard picks the spirit
                    RemoveChanneledSpirits(rulesetCharacter);
                    ChannelSpirit(rulesetCharacter, index + 1);
                }
                else if (UnleashPowers.Contains(power))
                {
                    // the spirit is gone once unleashed
                    RemoveChanneledSpirits(rulesetCharacter);
                }
            }
        }
    }

    private sealed class ModifyEffectDescriptionSpirit(FeatureDefinitionPower power, int spiritNumber)
        : IModifyEffectDescription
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
            var dieType = character.GetBardicInspirationDieValue();

            if (dieType == DieType.D1)
            {
                dieType = DieType.D6;
            }

            var charismaModifier = ComputeAbilityScoreModifier(character.TryGetAttributeValue(Charisma));
            var bardLevel = character is RulesetCharacterHero hero
                ? hero.GetClassLevel(CharacterClassDefinitions.Bard)
                : 0;

            foreach (var effectForm in effectDescription.EffectForms)
            {
                switch (effectForm.FormType)
                {
                    case EffectForm.EffectFormType.Damage:
                        // damage dice are rolls of the Bardic Inspiration die
                        effectForm.DamageForm.OverrideWithBardicInspirationDie = true;
                        effectForm.DamageForm.BonusDamage = spiritNumber == 2 ? charismaModifier : 0;
                        break;
                    case EffectForm.EffectFormType.Healing:
                        effectForm.HealingForm.DieType = dieType;
                        effectForm.HealingForm.BonusHealing = spiritNumber == 1 ? charismaModifier : 0;
                        break;
                    case EffectForm.EffectFormType.TemporaryHitPoints:
                        effectForm.TemporaryHitPointsForm.DieType = dieType;
                        effectForm.TemporaryHitPointsForm.BonusHitPoints = bardLevel;
                        break;
                }
            }

            return effectDescription;
        }
    }

    private sealed class PhysicalAttackFinishedOnMeAvenger(ConditionDefinition conditionAvenger)
        : IPhysicalAttackFinishedOnMe
    {
        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode is not { Ranged: false } ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetAttacker ||
                !defender.RulesetCharacter.TryGetConditionOfCategoryAndType(
                    TagEffect, conditionAvenger.Name, out var activeCondition))
            {
                yield break;
            }

            var bard = EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid);

            if (bard == null)
            {
                yield break;
            }

            // Force damage equal to a roll of the bard's Bardic Inspiration die
            var dieType = bard.GetBardicInspirationDieValue();
            var roll = RollDie(dieType, AdvantageType.None, out _, out _);
            var damageForm = new DamageForm
            {
                DamageType = DamageTypeForce, DiceNumber = 1, DieType = dieType, damageBonusTrends = []
            };
            var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
            {
                sourceCharacter = bard, targetCharacter = rulesetAttacker, position = attacker.LocationPosition
            };

            RulesetActor.InflictDamage(
                roll,
                damageForm,
                DamageTypeForce,
                applyFormsParams,
                rulesetAttacker,
                false,
                bard.Guid,
                false,
                [],
                new RollInfo(dieType, [], roll),
                false,
                out _);
        }
    }

    //
    // Guiding Whispers
    //

    private sealed class ModifyEffectDescriptionGuidingWhispers(FeatureDefinition featureRange)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == Guidance && character.HasAnyFeature(featureRange);
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.rangeType = RangeType.Distance;
            effectDescription.rangeParameter = 12;

            return effectDescription;
        }
    }

    //
    // Spiritual Manifestation: Half Cover
    //

    private sealed class MagicEffectFinishedByMeSpiritualManifestationCover(
        FeatureDefinitionPower power, ConditionDefinition condition) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                !actionCastSpell.ActiveSpell.SpellDefinition.Name.StartsWith(SpiritGuardians.Name))
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetCaster);

            if (rulesetCaster is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetCaster.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            rulesetCaster.UsePower(usablePower);
            rulesetCaster.LogCharacterUsedPower(power);

            var recipients = ServiceRepository.GetService<IGameLocationCharacterService>().AllValidEntities
                .Where(x =>
                    x.Side == attacker.Side &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    (x == attacker || x.IsWithinRange(attacker, 3)))
                .ToArray();

            foreach (var recipient in recipients)
            {
                var rulesetRecipient = recipient.RulesetCharacter;

                rulesetRecipient.InflictCondition(
                    condition.Name,
                    DurationType.Minute,
                    10,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name,
                    1,
                    condition.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    //
    // Spiritual Manifestation: once per long rest, casting Spirit Guardians with a slot gives the slot back
    //

    private sealed class MagicEffectFinishedByMeFreeCast(FeatureDefinitionPower power, string spellName)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                !rulesetEffectSpell.SpellDefinition.Name.StartsWith(spellName) ||
                rulesetEffectSpell.SlotLevel <= 0 ||
                rulesetEffectSpell.OriginItem != null ||
                rulesetEffectSpell.SpellRepertoire == null)
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetCaster);

            if (rulesetCaster.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            rulesetCaster.UsePower(usablePower);
            rulesetEffectSpell.SpellRepertoire.RecoverMissingSlots(
                new Dictionary<int, int> { { rulesetEffectSpell.SlotLevel, 1 } });
            rulesetCaster.LogCharacterUsedPower(power);
        }
    }

    //
    // Power from Beyond
    //

    private sealed class MagicEffectFinishedByMePowerFromBeyond : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell is not { OriginItem: null, SlotLevel: > 0 } activeSpell ||
                activeSpell.SpellRepertoire?.SpellCastingClass != CharacterClassDefinitions.Bard)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker.HasConditionOfType(_conditionPowerFromBeyondUsed.Name))
            {
                yield break;
            }

            var healsOrDamages = activeSpell.EffectDescription.EffectForms
                .FirstOrDefault(x => x.FormType is EffectForm.EffectFormType.Damage
                    or EffectForm.EffectFormType.Healing);

            var rulesetTarget = targets
                .Select(x => x.RulesetCharacter)
                .FirstOrDefault(x => x is { IsDeadOrDyingOrUnconscious: false });

            if (healsOrDamages == null || rulesetTarget == null)
            {
                yield break;
            }

            var roll = RollDie(DieType.D6, AdvantageType.None, out var firstRoll, out var secondRoll);

            rulesetAttacker.ShowDieRoll(DieType.D6, firstRoll, secondRoll, advantage: AdvantageType.None,
                title: Gui.Localize($"Feature/&Feature{Name}PowerFromBeyondTitle"));

            if (healsOrDamages.FormType == EffectForm.EffectFormType.Healing)
            {
                rulesetTarget.ReceiveHealing(roll, true, rulesetAttacker.Guid);
            }
            else
            {
                var damageForm = new DamageForm
                {
                    DamageType = healsOrDamages.DamageForm.DamageType,
                    DiceNumber = 1,
                    DieType = DieType.D6,
                    damageBonusTrends = []
                };
                var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
                {
                    sourceCharacter = rulesetAttacker,
                    targetCharacter = rulesetTarget,
                    position = GameLocationCharacter.GetFromActor(rulesetTarget)?.LocationPosition ?? default
                };

                RulesetActor.InflictDamage(
                    roll,
                    damageForm,
                    damageForm.DamageType,
                    applyFormsParams,
                    rulesetTarget,
                    false,
                    rulesetAttacker.Guid,
                    false,
                    [],
                    new RollInfo(DieType.D6, [], roll),
                    false,
                    out _);
            }

            // once per turn
            rulesetAttacker.AddConditionOfCategory(
                TagEffect, RulesetCondition.CreateCondition(rulesetAttacker.Guid, _conditionPowerFromBeyondUsed));
        }
    }
}
