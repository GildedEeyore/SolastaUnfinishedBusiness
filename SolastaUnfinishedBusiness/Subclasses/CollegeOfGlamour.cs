using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// College of Glamour (2024 Player's Handbook), Bard subclass
[UsedImplicitly]
public sealed class CollegeOfGlamour : AbstractSubclass
{
    internal const string Name = "CollegeOfGlamour";

    private const int RangeInCells = 12; // 60 feet
    private const int MantleOfMajestyRestoreSlotLevel = 3;

    private static readonly HashSet<string> CommandPowerNames = [];

    public CollegeOfGlamour()
    {
        // LEVEL 03 - Beguiling Magic

        const string BeguilingMagicName = $"FeatureSet{Name}BeguilingMagic";

        var autoPreparedSpellsBeguilingMagic = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}BeguilingMagic")
            .SetGuiPresentationNoContent(true)
            .SetAutoTag("College")
            .SetSpellcastingClass(CharacterClassDefinitions.Bard)
            .SetPreparedSpellGroups(BuildSpellGroup(3, CharmPerson, SpellDefinitions.MirrorImage))
            .AddToDB();

        var powerBeguilingMagic = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeguilingMagic")
            .SetGuiPresentation(BeguilingMagicName, Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        // spending this power is how one use of Bardic Inspiration restores Beguiling Magic
        var powerBeguilingMagicBardicInspiration = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeguilingMagicBardicInspiration")
            .SetGuiPresentation(BeguilingMagicName, Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.BardicInspiration)
            .SetShowCasting(false)
            .AddToDB();

        var powerBeguilingMagicCharmed = BuildBeguilingMagicEffectPower("Charmed", ConditionDefinitions.ConditionCharmed);
        var powerBeguilingMagicFrightened =
            BuildBeguilingMagicEffectPower("Frightened", ConditionDefinitions.ConditionFrightened);

        powerBeguilingMagic.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new MagicEffectFinishedByMeBeguilingMagic(
                powerBeguilingMagic,
                powerBeguilingMagicBardicInspiration,
                powerBeguilingMagicCharmed,
                powerBeguilingMagicFrightened));
        powerBeguilingMagicBardicInspiration.AddCustomSubFeatures(ModifyPowerVisibility.Hidden);

        var featureSetBeguilingMagic = FeatureDefinitionFeatureSetBuilder
            .Create(BeguilingMagicName)
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                autoPreparedSpellsBeguilingMagic,
                powerBeguilingMagic,
                powerBeguilingMagicBardicInspiration,
                powerBeguilingMagicCharmed,
                powerBeguilingMagicFrightened)
            .AddToDB();

        // LEVEL 03 - Mantle of Inspiration

        var powerMantleOfInspiration = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}MantleOfInspiration")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.BardicInspiration)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, RangeInCells, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetParticleEffectParameters(PowerBardGiveBardicInspiration)
                    .Build())
            .AddToDB();

        powerMantleOfInspiration.AddCustomSubFeatures(new MantleOfInspirationBehavior(powerMantleOfInspiration));

        // LEVEL 06 - Mantle of Majesty

        const string MantleOfMajestyName = $"Power{Name}MantleOfMajesty";

        var autoPreparedSpellsMantleOfMajesty = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}MantleOfMajesty")
            .SetGuiPresentationNoContent(true)
            .SetAutoTag("College")
            .SetSpellcastingClass(CharacterClassDefinitions.Bard)
            .SetPreparedSpellGroups(BuildSpellGroup(6, SpellsContext.Command))
            .AddToDB();

        // one bonus action power for each way of casting Command (Approach, Flee, Grovel and Halt)
        var commandPowers = new List<FeatureDefinitionPower>();

        foreach (var subspell in SpellsContext.Command.SubspellsList)
        {
            var suffix = subspell.Name.Replace("CommandSpell", string.Empty);
            var powerCommand = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}Command{suffix}")
                .SetGuiPresentation(Category.Feature, subspell)
                .SetUsesFixed(ActivationTime.BonusAction)
                .SetEffectDescription(EffectDescriptionBuilder.Create(subspell).Build())
                .AddToDB();

            CommandPowerNames.Add(powerCommand.Name);
            commandPowers.Add(powerCommand);
        }

        var conditionUnearthlyAppearance = ConditionDefinitionBuilder
            .Create($"Condition{Name}UnearthlyAppearance")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(commandPowers.ToArray<FeatureDefinition>())
            .AddToDB();

        // powers can't hold concentration, so the unearthly appearance ends when the bard concentrates on a spell
        var featureConcentration = FeatureDefinitionBuilder
            .Create($"Feature{Name}UnearthlyAppearanceConcentration")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeUnearthlyAppearance(conditionUnearthlyAppearance))
            .AddToDB();

        conditionUnearthlyAppearance.Features.Add(featureConcentration);

        var powerMantleOfMajesty = FeatureDefinitionPowerBuilder
            .Create(MantleOfMajestyName)
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionUnearthlyAppearance))
                    .SetParticleEffectParameters(PowerBardGiveBardicInspiration)
                    .Build())
            .AddToDB();

        powerMantleOfMajesty.AddCustomSubFeatures(
            new PowerOrSpellFinishedByMeMantleOfMajesty(powerMantleOfMajesty, commandPowers));

        var powerMantleOfMajestyRestore = FeatureDefinitionPowerBuilder
            .Create($"{MantleOfMajestyName}Restore")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerMantleOfMajestyRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreMantleOfMajesty(c, powerMantleOfMajesty)),
            new PowerOrSpellFinishedByMeRestoreMantleOfMajesty(powerMantleOfMajesty));

        var featureSetMantleOfMajesty = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MantleOfMajesty")
            .SetGuiPresentation(MantleOfMajestyName, Category.Feature)
            .SetFeatureSet(autoPreparedSpellsMantleOfMajesty, powerMantleOfMajesty, powerMantleOfMajestyRestore)
            .AddToDB();

        // LEVEL 14 - Unbreakable Majesty

        var conditionUnbreakableMajestyMarker = ConditionDefinitionBuilder
            .Create($"Condition{Name}UnbreakableMajestyMarker")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var featureUnbreakableMajesty = FeatureDefinitionBuilder
            .Create($"Feature{Name}UnbreakableMajesty")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureUnbreakableMajesty.AddCustomSubFeatures(
            new AttackBeforeHitPossibleOnMeUnbreakableMajesty(
                featureUnbreakableMajesty, conditionUnbreakableMajestyMarker));

        var conditionUnbreakableMajesty = ConditionDefinitionBuilder
            .Create($"Condition{Name}UnbreakableMajesty")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(featureUnbreakableMajesty)
            .AddToDB();

        var powerUnbreakableMajesty = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}UnbreakableMajesty")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionUnbreakableMajesty))
                    .SetParticleEffectParameters(PowerBardGiveBardicInspiration)
                    .Build())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.CollegeOfGlamour, 256))
            .AddFeaturesAtLevel(3, featureSetBeguilingMagic, powerMantleOfInspiration)
            .AddFeaturesAtLevel(6, featureSetMantleOfMajesty)
            .AddFeaturesAtLevel(14, powerUnbreakableMajesty)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Bard;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceBardColleges;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionPower BuildBeguilingMagicEffectPower(
        string suffix, ConditionDefinition conditionDefinition)
    {
        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeguilingMagic{suffix}")
            .SetGuiPresentation($"FeatureSet{Name}BeguilingMagic", Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, RangeInCells, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionDefinition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();
    }

    // creatures within 60 feet that the bard can see, closest first
    private static List<GameLocationCharacter> GetEnemiesInRange(GameLocationCharacter bard)
    {
        var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
        var contenders =
            Gui.Battle?.AllContenders ??
            locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters);

        return contenders
            .Where(x =>
                x != bard &&
                x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                x.IsOppositeSide(bard.Side) &&
                bard.IsWithinRange(x, RangeInCells) &&
                bard.CanPerceiveTarget(x))
            .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(bard, x))
            .Take(8)
            .ToList();
    }

    //
    // Mantle of Majesty: creatures Charmed by the bard automatically fail the save against the Command powers.
    // Called from RulesetActor.MyRollSavingThrow
    //

    internal static bool AutomaticallyFailsCommand(
        RulesetActor rulesetActorCaster, RulesetCharacter rulesetCharacterTarget, BaseDefinition sourceDefinition)
    {
        if (rulesetActorCaster == null ||
            sourceDefinition == null ||
            !CommandPowerNames.Contains(sourceDefinition.Name) ||
            !rulesetCharacterTarget.ConditionsByCategory.TryGetValue(
                AttributeDefinitions.TagEffect, out var conditions))
        {
            return false;
        }

        return conditions.Any(x =>
            x.SourceGuid == rulesetActorCaster.Guid &&
            x.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionCharmed.Name));
    }

    //
    // Beguiling Magic
    //

    private sealed class MagicEffectFinishedByMeBeguilingMagic(
        FeatureDefinitionPower powerBeguilingMagic,
        FeatureDefinitionPower powerBardicInspiration,
        FeatureDefinitionPower powerCharmed,
        FeatureDefinitionPower powerFrightened) : IMagicEffectFinishedByMe
    {
        private const string BeguilingMagic = "BeguilingMagic";

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            // only Enchantment or Illusion casts that expend a spell slot
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell is not { OriginItem: null, SlotLevel: > 0 } activeSpell ||
                activeSpell.SpellDefinition.SpellLevel == 0 ||
                activeSpell.SpellDefinition.SchoolOfMagic is not ("SchoolEnchantment" or "SchoolIllusion"))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerBeguilingMagic, rulesetAttacker);
            var usablePowerBardicInspiration = PowerProvider.Get(powerBardicInspiration, rulesetAttacker);
            var hasUse = rulesetAttacker.GetRemainingUsesOfPower(usablePower) > 0;

            if (!hasUse && rulesetAttacker.GetRemainingUsesOfPower(usablePowerBardicInspiration) == 0)
            {
                yield break;
            }

            var candidates = GetEnemiesInRange(attacker);

            if (candidates.Count == 0)
            {
                yield break;
            }

            // one prompt listing every creature in range twice, once for each condition
            var options = new List<(string label, bool available)>();
            var charmed = Gui.Localize($"Reaction/&CustomReaction{BeguilingMagic}Charmed");
            var frightened = Gui.Localize($"Reaction/&CustomReaction{BeguilingMagic}Frightened");

            foreach (var candidate in candidates)
            {
                options.Add((Gui.Format($"Reaction/&CustomReaction{BeguilingMagic}Target",
                    candidate.Name, charmed), true));
                options.Add((Gui.Format($"Reaction/&CustomReaction{BeguilingMagic}Target",
                    candidate.Name, frightened), true));
            }

            var selectedOption = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                BeguilingMagic,
                Gui.Localize(hasUse
                    ? $"Reaction/&CustomReaction{BeguilingMagic}Description"
                    : $"Reaction/&CustomReaction{BeguilingMagic}BardicInspirationDescription"),
                options,
                option => selectedOption = option);

            if (selectedOption < 0)
            {
                yield break;
            }

            var target = candidates[selectedOption / 2];
            var effectPower = selectedOption % 2 == 0 ? powerCharmed : powerFrightened;

            rulesetAttacker.UsePower(hasUse ? usablePower : usablePowerBardicInspiration);
            rulesetAttacker.LogCharacterUsedPower(powerBeguilingMagic);

            attacker.MyExecuteActionPowerNoCost(PowerProvider.Get(effectPower, rulesetAttacker), target);
        }
    }

    //
    // Mantle of Inspiration
    //

    private sealed class MantleOfInspirationBehavior(FeatureDefinitionPower powerMantleOfInspiration)
        : IModifyEffectDescription, IPowerOrSpellFinishedByMe
    {
        // up to a number of creatures equal to the Charisma modifier (minimum of one)
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == powerMantleOfInspiration;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var chaMod = AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(AttributeDefinitions.Charisma));

            effectDescription.targetParameter = Math.Max(1, chaMod);

            return effectDescription;
        }

        // each creature gains temporary hit points equal to two times the number rolled on the Bardic Inspiration die
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != powerMantleOfInspiration)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var dieType = rulesetCharacter.GetBardicInspirationDieValue();
            var dieRoll = RollDie(dieType, AdvantageType.None, out var firstRoll, out var secondRoll);
            var tempHitPoints = dieRoll * 2;

            rulesetCharacter.ShowDieRoll(dieType, firstRoll, secondRoll, advantage: AdvantageType.None,
                title: powerMantleOfInspiration.GuiPresentation.Title);

            foreach (var rulesetTarget in action.ActionParams.TargetCharacters
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x is { IsDeadOrDyingOrUnconscious: false }))
            {
                rulesetTarget.ReceiveTemporaryHitPoints(
                    tempHitPoints, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn,
                    rulesetCharacter.Guid);
            }

            // and then each can use its Reaction to move up to its Speed without provoking Opportunity Attacks
            foreach (var target in action.ActionParams.TargetCharacters.ToArray())
            {
                if (Gui.Battle == null ||
                    target.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                    !target.CanReact())
                {
                    continue;
                }

                var validated = false;

                yield return target.MyReactToDoNothing(
                    ExtraActionId.DoNothingReaction,
                    target,
                    "MantleOfInspiration",
                    "CustomReactionMantleOfInspirationDescription".Localized(Category.Reaction),
                    () => validated = true);

                if (validated)
                {
                    yield return ReactionMove.Move(target, false);
                }
            }
        }
    }

    //
    // Mantle of Majesty
    //

    private sealed class PowerOrSpellFinishedByMeMantleOfMajesty(
        FeatureDefinitionPower powerMantleOfMajesty,
        List<FeatureDefinitionPower> commandPowers) : IPowerOrSpellFinishedByMe
    {
        private const string MantleOfMajesty = "MantleOfMajesty";

        // the activation itself casts Command, so there is a free cast right away
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != powerMantleOfMajesty)
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;
            var candidates = GetEnemiesInRange(attacker);

            if (rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } || candidates.Count == 0)
            {
                yield break;
            }

            var options = new List<(string label, bool available)>();

            foreach (var candidate in candidates)
            {
                foreach (var commandPower in commandPowers)
                {
                    options.Add((Gui.Format($"Reaction/&CustomReaction{MantleOfMajesty}Target",
                        candidate.Name, commandPower.FormatTitle()), true));
                }
            }

            var selectedOption = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                MantleOfMajesty,
                Gui.Localize($"Reaction/&CustomReaction{MantleOfMajesty}Description"),
                options,
                option => selectedOption = option);

            if (selectedOption < 0)
            {
                yield break;
            }

            var target = candidates[selectedOption / commandPowers.Count];
            var selectedPower = commandPowers[selectedOption % commandPowers.Count];

            attacker.MyExecuteActionPowerNoCost(PowerProvider.Get(selectedPower, rulesetAttacker), target);
        }
    }

    private static bool CanRestoreMantleOfMajesty(RulesetCharacter character, FeatureDefinitionPower power)
    {
        if (character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) > 0)
        {
            return false;
        }

        return GetLowestSlotLevel(character) > 0;
    }

    // lowest available spell slot of 3rd level or higher, or 0 when there is none
    private static int GetLowestSlotLevel(RulesetCharacter character)
    {
        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Bard);

        if (repertoire == null)
        {
            return 0;
        }

        for (var level = MantleOfMajestyRestoreSlotLevel; level <= 9; level++)
        {
            repertoire.GetSlotsNumber(level, out var remaining, out _);

            if (remaining > 0)
            {
                return level;
            }
        }

        return 0;
    }

    private sealed class PowerOrSpellFinishedByMeRestoreMantleOfMajesty(FeatureDefinitionPower powerMantleOfMajesty)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Bard);
            var slotLevel = GetLowestSlotLevel(character);

            if (repertoire == null || slotLevel == 0)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(slotLevel);
            character.UpdateUsageForPower(powerMantleOfMajesty, -1);
        }
    }

    private sealed class MagicEffectFinishedByMeUnearthlyAppearance(ConditionDefinition conditionUnearthlyAppearance)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell is not { } activeSpell ||
                !activeSpell.SpellDefinition.RequiresConcentration)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker != null &&
                rulesetAttacker.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionUnearthlyAppearance.Name, out var activeCondition))
            {
                rulesetAttacker.RemoveCondition(activeCondition);
            }
        }
    }

    //
    // Unbreakable Majesty
    //

    private sealed class AttackBeforeHitPossibleOnMeUnbreakableMajesty(
        // ReSharper disable once SuggestBaseTypeForParameterInConstructor
        FeatureDefinition featureUnbreakableMajesty,
        // ReSharper disable once SuggestBaseTypeForParameterInConstructor
        ConditionDefinition conditionMarker) : ITryAlterOutcomeAttack
    {
        public int HandlerPriority => 30;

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
            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                helper != defender ||
                !defender.IsOppositeSide(attacker.Side))
            {
                yield break;
            }

            var rulesetDefender = defender.RulesetCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            // the majesty ends when the bard has the Incapacitated condition
            if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker == null ||
                rulesetDefender.HasConditionOfType(ConditionDefinitions.ConditionIncapacitated))
            {
                yield break;
            }

            // only the first time a creature hits the bard on its turn
            if (rulesetAttacker.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionMarker.Name))
            {
                yield break;
            }

            rulesetAttacker.InflictCondition(
                conditionMarker.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.Guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                conditionMarker.Name,
                0,
                0,
                0);

            var repertoire = rulesetDefender.GetClassSpellRepertoire(CharacterClassDefinitions.Bard);
            var saveDc = repertoire?.SaveDC ?? 8 + rulesetDefender.TryGetAttributeValue(
                AttributeDefinitions.ProficiencyBonus);
            var modifierTrend = rulesetAttacker.actionModifier.SavingThrowModifierTrends;
            var advantageTrends = rulesetAttacker.actionModifier.SavingThrowAdvantageTrends;
            var attackerCharismaModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Charisma));

            rulesetAttacker.RollSavingThrow(
                0, AttributeDefinitions.Charisma, featureUnbreakableMajesty,
                modifierTrend, advantageTrends, attackerCharismaModifier,
                saveDc, false, out var savingOutcome, out _);

            if (savingOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                yield break;
            }

            // the attacker recoils from the majesty and the attack misses
            action.AttackRollOutcome = RollOutcome.Failure;
            rulesetDefender.LogCharacterUsedFeature(featureUnbreakableMajesty);
        }
    }
}
