using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

// Warrior of the Mystic Arts (Arcana Unleashed), Monk subclass
[UsedImplicitly]
public sealed class WayOfTheMysticArts : AbstractSubclass
{
    internal const string Name = "WayOfTheMysticArts";
    internal const string CastSpellName = $"CastSpell{Name}";

    // slot level -> (focus point cost, minimum monk level) for Mystic Focus slot recovery
    private static readonly Dictionary<int, (int cost, int level)> SlotRecovery = new()
    {
        { 1, (2, 6) }, { 2, (3, 7) }, { 3, (5, 13) }, { 4, (6, 19) }
    };

    private static FeatureDefinitionCastSpell _castSpell;
    private static FeatureDefinition _featureMysticFocus;

    public WayOfTheMysticArts()
    {
        // LEVEL 03

        // Spellcasting: Sorcerer list, Wisdom, one-third caster slots, 2 cantrips (+1 at 10), 3 to 13 spells

        _castSpell = FeatureDefinitionCastSpellBuilder
            .Create(CastSpellName)
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Subclass)
            .SetSpellCastingAbility(AttributeDefinitions.Wisdom)
            .SetSpellList(SpellListDefinitions.SpellListSorcerer)
            .SetSpellKnowledge(SpellKnowledge.Selection)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetReplacedSpells(4, 1)
            .SetKnownCantrips(2, 3, FeatureDefinitionCastSpellBuilder.CasterProgression.OneThird)
            .SetKnownSpells(3, FeatureDefinitionCastSpellBuilder.CasterProgression.OneThird)
            .SetSlotsPerLevel(FeatureDefinitionCastSpellBuilder.CasterProgression.OneThird)
            .AddToDB();

        // LEVEL 06

        // Mystic Fighting Style

        var featureMysticFightingStyle = FeatureDefinitionBuilder
            .Create($"Feature{Name}MysticFightingStyle")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MysticFightingStyleMarker())
            .AddToDB();

        // Mystic Focus: convert spell slots to focus points

        var powerConvertSlot = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}MysticFocus")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.NoCost)
            .AddToDB();

        var subPowers = new List<FeatureDefinitionPower>();

        for (var slotLevel = 1; slotLevel <= 4; slotLevel++)
        {
            var level = slotLevel;
            var subPower = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}MysticFocusSlot{level}")
                .SetGuiPresentation(Category.Feature, hidden: true)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .Build())
                .AddCustomSubFeatures(
                    ModifyPowerVisibility.Hidden,
                    new ValidatorsValidatePowerUse(c => CanConvertSlot(c, level)),
                    new PowerOrSpellFinishedByMeConvertSlot(level))
                .AddToDB();

            subPowers.Add(subPower);
        }

        PowerBundle.RegisterPowerBundle(powerConvertSlot, true, subPowers);

        _featureMysticFocus = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MysticFocus")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet([powerConvertSlot, ..subPowers])
            .AddToDB();

        // LEVEL 11

        // Focused Strike

        var conditionFocusedStrike = ConditionDefinitionBuilder
            .Create($"Condition{Name}FocusedStrike")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .AddToDB();

        conditionFocusedStrike.AddCustomSubFeatures(new RollSavingThrowInitiatedFocusedStrike(conditionFocusedStrike));

        var featureFocusedStrike = FeatureDefinitionBuilder
            .Create($"Feature{Name}FocusedStrike")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeFocusedStrike(conditionFocusedStrike))
            .AddToDB();

        // LEVEL 17

        // Improved Mystic Fighting Style: a Flurry of Blows that casts a spell instead of making the strikes

        var conditionMysticFlurry = ConditionDefinitionBuilder
            .Create($"Condition{Name}MysticFlurry")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetSpecialInterruptions(ConditionInterruption.CastSpellExecuted)
            .SetFeatures(
                FeatureDefinitionAdditionalActionBuilder
                    .Create($"AdditionalAction{Name}MysticFlurry")
                    .SetGuiPresentationNoContent(true)
                    .SetActionType(ActionDefinitions.ActionType.Main)
                    .SetRestrictedActions(ActionDefinitions.Id.CastMain)
                    .AddToDB())
            .AddToDB();

        var powerMysticFlurry = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ImprovedMysticFightingStyle")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.KiPoints)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 0, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionMysticFlurry))
                    .SetCasterEffectParameters(SpellDefinitions.Shield)
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.InCombat)
            .AddToDB();

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WayOfTheMysticArts, 256))
            .AddFeaturesAtLevel(3, _castSpell)
            .AddFeaturesAtLevel(6, featureMysticFightingStyle, _featureMysticFocus)
            .AddFeaturesAtLevel(11, featureFocusedStrike)
            .AddFeaturesAtLevel(17, powerMysticFlurry)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Monk;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceMonkMonasticTraditions;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static RulesetSpellRepertoire GetRepertoire(RulesetCharacter character)
    {
        return character.SpellRepertoires.FirstOrDefault(x => x.SpellCastingFeature == _castSpell);
    }

    private static bool CanConvertSlot(RulesetCharacter character, int slotLevel)
    {
        var repertoire = GetRepertoire(character);

        if (repertoire == null || character.UsedKiPoints == 0)
        {
            return false;
        }

        repertoire.GetSlotsNumber(slotLevel, out var remaining, out _);

        return remaining > 0;
    }

    //
    // Mystic Focus: recover one expended slot with unexpended focus points
    // called after a short rest and after Uncanny Metabolism
    //

    internal static void RecoverSpellSlot(RulesetCharacter character)
    {
        if (character == null || !character.HasAnyFeature(_featureMysticFocus))
        {
            return;
        }

        var repertoire = GetRepertoire(character);

        if (repertoire == null)
        {
            return;
        }

        var monkLevel = character.GetClassLevel(CharacterClassDefinitions.Monk);

        // recover the highest level slot that is expended and affordable
        for (var slotLevel = 4; slotLevel >= 1; slotLevel--)
        {
            var (cost, minLevel) = SlotRecovery[slotLevel];

            if (monkLevel < minLevel ||
                character.RemainingKiPoints < cost ||
                !repertoire.usedSpellsSlots.TryGetValue(slotLevel, out var used) ||
                used <= 0)
            {
                continue;
            }

            repertoire.usedSpellsSlots[slotLevel] = used - 1;
            repertoire.RepertoireRefreshed?.Invoke(repertoire);
            character.UsedKiPoints += cost;
            character.KiPointsAltered?.Invoke(character, character.RemainingKiPoints);
            character.LogCharacterActivatesAbility(
                _featureMysticFocus.GuiPresentation.Title,
                "Feedback/&RecoverSpellSlotOfLevel",
                extra: [(ConsoleStyleDuplet.ParameterType.Positive, slotLevel.ToString())]);

            return;
        }
    }

    private sealed class PowerOrSpellFinishedByMeConvertSlot(int slotLevel) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = GetRepertoire(character);

            if (repertoire == null)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(slotLevel);
            character.UsedKiPoints = System.Math.Max(0, character.UsedKiPoints - slotLevel);
            character.KiPointsAltered?.Invoke(character, character.RemainingKiPoints);
        }
    }

    //
    // Focused Strike
    //

    private sealed class MagicEffectFinishedByMeFocusedStrike(ConditionDefinition conditionFocusedStrike)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action, GameLocationCharacter attacker, List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect?.SourceDefinition != FeatureDefinitionPowers.PowerMonkStunningStrike)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            foreach (var rulesetTarget in targets
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x is { IsDeadOrDyingOrUnconscious: false }))
            {
                rulesetTarget.InflictCondition(
                    conditionFocusedStrike.Name,
                    DurationType.Round,
                    1,
                    (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    conditionFocusedStrike.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    private sealed class RollSavingThrowInitiatedFocusedStrike(ConditionDefinition conditionFocusedStrike)
        : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            List<EffectForm> effectForms)
        {
            if (sourceDefinition is not SpellDefinition ||
                rulesetActorCaster == null ||
                !rulesetActorDefender.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionFocusedStrike.Name, out var activeCondition) ||
                activeCondition.SourceGuid != rulesetActorCaster.Guid)
            {
                return;
            }

            advantageTrends.Add(
                new TrendInfo(-1, FeatureSourceType.Condition, conditionFocusedStrike.Name, conditionFocusedStrike));
        }
    }

    private sealed class MysticFightingStyleMarker : IAttackReplaceWithCantrip;
}
