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
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class WizardDiviner : AbstractSubclass
{
    internal const string Name = "WizardDiviner";
    internal const string SpellTag = "Diviner";

    private static readonly SpellListDefinition SpellListDiviner = SpellListDefinitionBuilder
        .Create(SpellListDefinitions.SpellListWizard, $"SpellList{Name}")
        .AddToDB();

    // the first 2 spells are limited to level 2 or lower
    private static readonly SpellListDefinition SpellListDivinerStart = SpellListDefinitionBuilder
        .Create(SpellListDefinitions.SpellListWizard, $"SpellList{Name}Start")
        .AddToDB();

    // no spell tag here as this works correctly with vanilla
    private static readonly FeatureDefinitionPointPool PointPoolSavant = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}Savant")
        .SetGuiPresentation(Category.Feature)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 2, SpellListDivinerStart)
        .AddToDB();

    // need spell tag here to get this offered on level up and
    // let custom behavior at CharacterBuildingManager.FinalizeCharacter grant the spell
    private static readonly FeatureDefinitionPointPool PointPoolSavantProgression = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}SavantProgression")
        .SetGuiPresentationNoContent(true)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 1, SpellListDiviner, SpellTag)
        .AddToDB();

    private static FeatureDefinition _featurePortent;
    private static FeatureDefinition _featureGreaterPortent;
    private static ConditionDefinition _conditionPortentRoll;

    // per diviner: the round and active contender of the last Portent use (once per turn)
    private static readonly Dictionary<ulong, (int, GameLocationCharacter)> PortentUsedOnTurn = [];

    public WizardDiviner()
    {
        // LEVEL 03 (02 unless the wizard learns the school at level 3)

        // Portent

        _conditionPortentRoll = ConditionDefinitionBuilder
            .Create($"Condition{Name}PortentRoll")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            // Fixed keeps the foretold d20 stored in Amount; the default origin resets it to 0 when applied
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddToDB();

        _featurePortent = FeatureDefinitionBuilder
            .Create($"Feature{Name}Portent")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TryAlterOutcomePortent())
            .AddToDB();

        // LEVEL 06

        // Expert Divination

        var featureExpertDivination = FeatureDefinitionBuilder
            .Create($"Feature{Name}ExpertDivination")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureExpertDivination.AddCustomSubFeatures(new MagicEffectFinishedByMeExpertDivination(featureExpertDivination));

        // LEVEL 10

        // The Third Eye

        var powerThirdEye = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ThirdEye")
            .SetGuiPresentation(Category.Feature, SeeInvisibility)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ShortRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var conditionThirdEyeDarkvision = ConditionDefinitionBuilder
            .Create($"Condition{Name}ThirdEyeDarkvision")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDarkvision)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                FeatureDefinitionSenseBuilder
                    .Create(FeatureDefinitionSenses.SenseDarkvision24, $"Sense{Name}ThirdEyeDarkvision")
                    .AddToDB())
            .AddToDB();

        var powerThirdEyeDarkvision = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}ThirdEyeDarkvision")
            .SetGuiPresentation(Category.Feature, Darkvision)
            .SetSharedPool(ActivationTime.BonusAction, powerThirdEye)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.UntilAnyRest)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionThirdEyeDarkvision))
                    .SetParticleEffectParameters(Darkvision)
                    .Build())
            .AddToDB();

        var conditionThirdEyeSeeInvisibility = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionSeeInvisibility, $"Condition{Name}ThirdEyeSeeInvisibility")
            .AddToDB();

        var powerThirdEyeSeeInvisibility = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}ThirdEyeSeeInvisibility")
            .SetGuiPresentation(Category.Feature, SeeInvisibility)
            .SetSharedPool(ActivationTime.BonusAction, powerThirdEye)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.UntilAnyRest)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionThirdEyeSeeInvisibility))
                    .SetParticleEffectParameters(SeeInvisibility)
                    .Build())
            .AddToDB();

        var powerThirdEyeComprehendLanguages = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}ThirdEyeComprehendLanguages")
            .SetGuiPresentation(Category.Feature, ComprehendLanguages)
            .SetSharedPool(ActivationTime.BonusAction, powerThirdEye)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ComprehendLanguages)
                    .SetDurationData(DurationType.UntilAnyRest)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        var featureSetThirdEye = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ThirdEye")
            .SetGuiPresentation($"Power{Name}ThirdEye", Category.Feature)
            .SetFeatureSet(powerThirdEye, powerThirdEyeDarkvision, powerThirdEyeSeeInvisibility,
                powerThirdEyeComprehendLanguages)
            .AddToDB();

        // LEVEL 14

        // Greater Portent

        _featureGreaterPortent = FeatureDefinitionBuilder
            .Create($"Feature{Name}GreaterPortent")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WizardDiviner, 256))
            .AddFeaturesAtLevel(2, PointPoolSavant, _featurePortent)
            .AddFeaturesAtLevel(6, featureExpertDivination)
            .AddFeaturesAtLevel(10, featureSetThirdEye)
            .AddFeaturesAtLevel(14, _featureGreaterPortent)
            .AddToDB();

        // a free spell each time the wizard gains a new level of spell slots
        for (var i = 5; i <= 17; i += 2)
        {
            Subclass.FeatureUnlocks.Add(new FeatureUnlockByLevel(PointPoolSavantProgression, i));
        }

        Subclass.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Wizard;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceWizardArcaneTraditions;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        // keep an entry for every spell level (empty when filtered out) so the spell selection screen
        // never indexes past the end of the list when the wizard reaches higher level spell slots
        SpellListDiviner.SpellsByLevel.SetRange(
            SpellListDefinitions.SpellListWizard.SpellsByLevel
                .Select(spellByLevel => new SpellListDefinition.SpellsByLevelDuplet
                {
                    Level = spellByLevel.Level,
                    Spells = [.. spellByLevel.Spells.Where(x => x.SchoolOfMagic == SchoolDivination)]
                }));

        SpellListDivinerStart.SpellsByLevel.SetRange(
            SpellListDefinitions.SpellListWizard.SpellsByLevel
                .Select(spellByLevel => new SpellListDefinition.SpellsByLevelDuplet
                {
                    Level = spellByLevel.Level,
                    Spells =
                    [
                        .. spellByLevel.Spells.Where(x =>
                            spellByLevel.Level <= 2 && x.SchoolOfMagic == SchoolDivination)
                    ]
                }));
    }

    //
    // Portent: roll the foretelling d20s when a long rest finishes
    //

    internal static void OnLongRestFinished(RulesetCharacter rulesetCharacter)
    {
        if (_featurePortent == null || rulesetCharacter is not RulesetCharacterHero)
        {
            return;
        }

        foreach (var condition in rulesetCharacter.AllConditions
                     .Where(x => x.ConditionDefinition == _conditionPortentRoll)
                     .ToArray())
        {
            rulesetCharacter.RemoveCondition(condition);
        }

        if (!rulesetCharacter.HasAnyFeature(_featurePortent))
        {
            return;
        }

        var count = rulesetCharacter.HasAnyFeature(_featureGreaterPortent) ? 3 : 2;
        var rolls = new List<int>();

        for (var i = 0; i < count; i++)
        {
            var roll = rulesetCharacter.RollDie(DieType.D20, RollContext.None, false, AdvantageType.None, out _,
                out _);

            rolls.Add(roll);
            rulesetCharacter.InflictCondition(
                _conditionPortentRoll.Name,
                DurationType.Permanent,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                _conditionPortentRoll.Name,
                roll,
                0,
                0);
        }

        rulesetCharacter.LogCharacterActivatesAbility(
            $"Feature/&Feature{Name}PortentTitle",
            "Feedback/&WizardDivinerPortentRolled",
            extra: [(ConsoleStyleDuplet.ParameterType.Positive, string.Join(", ", rolls))]);
    }

    private static List<RulesetCondition> GetPortentRolls(RulesetCharacter rulesetCharacter)
    {
        return rulesetCharacter.AllConditions
            .Where(x => x.ConditionDefinition == _conditionPortentRoll)
            .ToList();
    }

    private static bool CanUsePortent(GameLocationCharacter helper, GameLocationCharacter roller)
    {
        var rulesetHelper = helper.RulesetCharacter;

        if (rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
            rulesetHelper.HasConditionOfTypeOrSubType(ConditionIncapacitated) ||
            (helper != roller && !helper.CanPerceiveTarget(roller)))
        {
            return false;
        }

        var battle = Gui.Battle;

        return battle == null ||
               !PortentUsedOnTurn.TryGetValue(rulesetHelper.Guid, out var used) ||
               used.Item1 != battle.CurrentRound ||
               used.Item2 != battle.ActiveContender;
    }

    // pick the foretold roll that flips the outcome in the helper's favor
    private static RulesetCondition PickPortentRoll(
        List<RulesetCondition> rolls, bool isAlly, int successDelta, int rawRoll)
    {
        var candidates = rolls
            .Where(x => isAlly
                ? successDelta - rawRoll + x.Amount >= 0
                : successDelta - rawRoll + x.Amount < 0)
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        // allies use the lowest roll that succeeds, enemies get the highest roll that fails
        return isAlly
            ? candidates.OrderBy(x => x.Amount).First()
            : candidates.OrderByDescending(x => x.Amount).First();
    }

    private static void ConsumePortentRoll(GameLocationCharacter helper, RulesetCondition roll)
    {
        var rulesetHelper = helper.RulesetCharacter;
        var battle = Gui.Battle;

        rulesetHelper.RemoveCondition(roll);

        if (battle != null)
        {
            PortentUsedOnTurn[rulesetHelper.Guid] = (battle.CurrentRound, battle.ActiveContender);
        }
    }

    private sealed class TryAlterOutcomePortent
        : ITryAlterOutcomeAttack, ITryAlterOutcomeAttributeCheck, ITryAlterOutcomeSavingThrow
    {
        public int HandlerPriority => -10;

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            var isAlly = !attacker.IsOppositeSide(helper.Side);
            var succeeded = action.AttackRollOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess;

            if (isAlly == succeeded || !CanUsePortent(helper, attacker))
            {
                yield break;
            }

            var rawRoll = action.AttackRoll;
            var roll = PickPortentRoll(
                GetPortentRolls(helper.RulesetCharacter), isAlly, action.AttackSuccessDelta, rawRoll);

            if (roll == null)
            {
                yield break;
            }

            var value = roll.Amount;

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "WizardDivinerPortent",
                "CustomReactionWizardDivinerPortentDescription".Formatted(
                    Category.Reaction, attacker.Name, rawRoll, value),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                ConsumePortentRoll(helper, roll);

                action.AttackSuccessDelta += value - rawRoll;
                action.AttackRoll = value;

                if (action.AttackSuccessDelta >= 0 && value != 1)
                {
                    action.AttackRollOutcome = value == 20 ? RollOutcome.CriticalSuccess : RollOutcome.Success;
                }
                else
                {
                    action.AttackRollOutcome = value == 1 ? RollOutcome.CriticalFailure : RollOutcome.Failure;
                }

                LogPortent(helper, attacker, rawRoll, value);
            }
        }

        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var isAlly = !defender.IsOppositeSide(helper.Side);
            var succeeded = abilityCheckData.AbilityCheckRollOutcome is RollOutcome.Success
                or RollOutcome.CriticalSuccess;

            if (rawRoll == 0 || isAlly == succeeded || !CanUsePortent(helper, defender))
            {
                yield break;
            }

            var roll = PickPortentRoll(
                GetPortentRolls(helper.RulesetCharacter), isAlly, abilityCheckData.AbilityCheckSuccessDelta, rawRoll);

            if (roll == null)
            {
                yield break;
            }

            var value = roll.Amount;

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                helper,
                "WizardDivinerPortent",
                "CustomReactionWizardDivinerPortentDescription".Formatted(
                    Category.Reaction, defender.Name, rawRoll, value),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                ConsumePortentRoll(helper, roll);

                abilityCheckData.AbilityCheckSuccessDelta += value - rawRoll;
                abilityCheckData.AbilityCheckRoll = value;
                abilityCheckData.AbilityCheckRollOutcome = abilityCheckData.AbilityCheckSuccessDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                LogPortent(helper, defender, rawRoll, value);
            }
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var isAlly = !defender.IsOppositeSide(helper.Side);
            var succeeded = savingThrowData.SaveOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess;

            // the save delta is roll + bonuses - DC, so the raw d20 can be recovered from it
            var rawRoll = savingThrowData.SaveOutcomeDelta + savingThrowData.SaveDC -
                          savingThrowData.SaveBonusAndRollModifier;

            if (rawRoll is < 1 or > 20 || isAlly == succeeded || !CanUsePortent(helper, defender))
            {
                yield break;
            }

            var roll = PickPortentRoll(
                GetPortentRolls(helper.RulesetCharacter), isAlly, savingThrowData.SaveOutcomeDelta, rawRoll);

            if (roll == null)
            {
                yield break;
            }

            var value = roll.Amount;

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                helper,
                "WizardDivinerPortent",
                "CustomReactionWizardDivinerPortentDescription".Formatted(
                    Category.Reaction, defender.Name, rawRoll, value),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                ConsumePortentRoll(helper, roll);

                savingThrowData.SaveOutcomeDelta += value - rawRoll;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                LogPortent(helper, defender, rawRoll, value);
            }
        }

        private static void LogPortent(GameLocationCharacter helper, GameLocationCharacter roller, int rawRoll,
            int value)
        {
            helper.RulesetCharacter.LogCharacterActivatesAbility(
                $"Feature/&Feature{Name}PortentTitle",
                "Feedback/&WizardDivinerPortentUsed",
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.Player, roller.Name),
                    (ConsoleStyleDuplet.ParameterType.Negative, rawRoll.ToString()),
                    (ConsoleStyleDuplet.ParameterType.Positive, value.ToString())
                ]);
        }
    }

    //
    // Expert Divination
    //

    private sealed class MagicEffectFinishedByMeExpertDivination(FeatureDefinition featureExpertDivination)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect is not RulesetEffectSpell spell ||
                spell.SpellDefinition.SchoolOfMagic != SchoolDivination ||
                spell.SpellDefinition.SpellLevel == 0 ||
                spell.SlotLevel < 2 ||
                spell.OriginItem != null ||
                spell.SpellRepertoire == null)
            {
                yield break;
            }

            var repertoire = spell.SpellRepertoire;
            var maxLevel = System.Math.Min(spell.SlotLevel - 1, 5);

            for (var level = maxLevel; level >= 1; level--)
            {
                if (!repertoire.usedSpellsSlots.TryGetValue(level, out var used) || used <= 0)
                {
                    continue;
                }

                repertoire.usedSpellsSlots[level] = used - 1;
                repertoire.RepertoireRefreshed?.Invoke(repertoire);
                attacker.RulesetCharacter.LogCharacterActivatesAbility(
                    featureExpertDivination.GuiPresentation.Title,
                    "Feedback/&RecoverSpellSlotOfLevel",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, level.ToString())]);

                yield break;
            }
        }
    }
}
