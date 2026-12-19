using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Oath of Glory (2024 Player's Handbook), Paladin subclass
[UsedImplicitly]
public sealed class OathOfGlory : AbstractSubclass
{
    internal const string Name = "OathOfGlory";

    private const string UnerringStrike = "OathOfGloryUnerringStrike";

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    public OathOfGlory()
    {
        // LEVEL 3

        // Oath of Glory spells.
        // Legend Lore does not exist in the game: replaced by Mass Cure Wounds (same level).
        // Compulsion and Yolande's Regal Presence are spells of this mod, added in LateLoad.
        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&OathOfGloryTitle", "Feature/&DomainSpellsDescription")
            .SetAutoTag("Oath")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, GuidingBolt, Heroism),
                BuildSpellGroup(5, EnhanceAbility, MagicWeapon),
                BuildSpellGroup(9, Haste, ProtectionFromEnergy),
                BuildSpellGroup(13, FreedomOfMovement),
                BuildSpellGroup(17, MassCureWounds))
            .SetSpellcastingClass(CharacterClassDefinitions.Paladin)
            .AddToDB();

        // Inspiring Smite

        var featureInspiringSmite = FeatureDefinitionBuilder
            .Create($"Feature{Name}InspiringSmite")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureInspiringSmite.AddCustomSubFeatures(new MagicEffectFinishedByMeInspiringSmite(featureInspiringSmite));

        // Peerless Athlete

        var abilityCheckAffinityPeerlessAthlete = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{Name}PeerlessAthlete")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(
                CharacterAbilityCheckAffinity.Advantage,
                DieType.D1,
                0,
                AbilityCheckGroupOperation.AddDie,
                (AttributeDefinitions.Strength, SkillDefinitions.Athletics),
                (AttributeDefinitions.Dexterity, SkillDefinitions.Acrobatics))
            .AddToDB();

        // +10 feet to the Long Jump and High Jump distance
        var movementAffinityPeerlessAthlete = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{Name}PeerlessAthlete")
            .SetGuiPresentationNoContent(true)
            .SetAdditionalJumpCells(2)
            .AddToDB();

        var conditionPeerlessAthlete = ConditionDefinitionBuilder
            .Create($"Condition{Name}PeerlessAthlete")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
            .SetPossessive()
            .SetFeatures(abilityCheckAffinityPeerlessAthlete, movementAffinityPeerlessAthlete)
            .AddToDB();

        var powerPeerlessAthlete = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PeerlessAthlete")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerPeerlessAthlete", Resources.PowerPeerlessAthlete, 128))
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionPeerlessAthlete))
                    .SetParticleEffectParameters(PowerPaladinAuraOfCourage)
                    .Build())
            .AddToDB();

        // LEVEL 7

        // Aura of Alacrity: +10 feet of Speed for you and for the allies within your Aura of Protection.
        // Simplified: the bonus lasts while the ally is inside the aura

        var movementAffinityAlacrity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{Name}AuraOfAlacrity")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(2)
            .AddToDB();

        var conditionAuraOfAlacrity = ConditionDefinitionBuilder
            .Create($"Condition{Name}AuraOfAlacrity")
            .SetGuiPresentation($"Power{Name}AuraOfAlacrity", Category.Feature, ConditionDefinitions.ConditionHasted)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(movementAffinityAlacrity)
            .AddToDB();

        var powerAuraOfAlacrity = FeatureDefinitionPowerBuilder
            .Create(PowerPaladinAuraOfProtection, $"Power{Name}AuraOfAlacrity")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerAuraOfAlacrity", Resources.PowerAuraOfAlacrity, 128))
            .AddToDB();

        // keep it simple and ensure it'll follow any changes from Aura of Protection
        powerAuraOfAlacrity.EffectDescription.EffectForms[0] = EffectFormBuilder
            .Create()
            .SetConditionForm(conditionAuraOfAlacrity, ConditionForm.ConditionOperation.Add)
            .Build();

        // LEVEL 15

        // Glorious Defense

        var powerGloriousDefense = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}GloriousDefense")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerGloriousDefense", Resources.PowerGloriousDefense, 128))
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Charisma)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetShowCasting(false)
            .AddToDB();

        powerGloriousDefense.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttackGloriousDefense(powerGloriousDefense));

        var featureSetGloriousDefense = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}GloriousDefense")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerGloriousDefense)
            .AddToDB();

        // LEVEL 18

        var powerAuraOfAlacrity18 = FeatureDefinitionPowerBuilder
            .Create(powerAuraOfAlacrity, $"Power{Name}AuraOfAlacrity18")
            .SetOrUpdateGuiPresentation(Category.Feature)
            .SetOverriddenPower(powerAuraOfAlacrity)
            .AddToDB();

        powerAuraOfAlacrity18.EffectDescription.targetParameter = 13;

        // LEVEL 20

        // Living Legend

        var abilityCheckAffinityCharismatic = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{Name}LivingLegendCharismatic")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage, AttributeDefinitions.Charisma)
            .AddToDB();

        var conditionLivingLegend = ConditionDefinitionBuilder
            .Create($"Condition{Name}LivingLegend")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
            .SetPossessive()
            .SetFeatures(abilityCheckAffinityCharismatic)
            .AddCustomSubFeatures(new TryAlterOutcomeLivingLegend())
            .AddToDB();

        var powerLivingLegend = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}LivingLegend")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerLivingLegend", Resources.PowerLivingLegend, 128))
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionLivingLegend))
                    .SetParticleEffectParameters(PowerPaladinAuraOfCourage)
                    .Build())
            .AddToDB();

        var powerLivingLegendRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}LivingLegendRestore")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerLivingLegend", Resources.PowerLivingLegend, 128))
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerLivingLegendRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreLivingLegend(c, powerLivingLegend)),
            new PowerOrSpellFinishedByMeRestoreLivingLegend(powerLivingLegend));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.OathOfGlory, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, featureInspiringSmite, powerPeerlessAthlete)
            .AddFeaturesAtLevel(7, powerAuraOfAlacrity)
            .AddFeaturesAtLevel(15, featureSetGloriousDefense)
            .AddFeaturesAtLevel(18, powerAuraOfAlacrity18)
            .AddFeaturesAtLevel(20, powerLivingLegend, powerLivingLegendRestore)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Paladin;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => FeatureDefinitionSubclassChoices
        .SubclassChoicePaladinSacredOaths;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    // spells of this mod are not in the database yet when the subclass is built
    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(
            _autoPreparedSpells, (13, "Compulsion"), (17, "YolandesRegalPresence"));
    }

    //
    // Inspiring Smite
    //

    private sealed class MagicEffectFinishedByMeInspiringSmite(FeatureDefinition featureInspiringSmite)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (Gui.Battle == null ||
                action.ActionParams.RulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                rulesetEffectSpell.SpellDefinition != Tabletop2024Context.DivineSmiteSpell ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker.UsedChannelDivinity >=
                rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.ChannelDivinityNumber))
            {
                yield break;
            }

            var level = rulesetAttacker.GetClassLevel(CharacterClassDefinitions.Paladin);

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "OathOfGloryInspiringSmite",
                "CustomReactionOathOfGloryInspiringSmiteDescription".Formatted(Category.Reaction, level),
                ReactionValidated,
                resource: ReactionResourceChannelDivinity.Instance);

            yield break;

            void ReactionValidated()
            {
                rulesetAttacker.UsedChannelDivinity++;

                // creatures of your choice within 30 feet (you included): the total is split evenly
                var recipients = Gui.Battle
                    .GetContenders(attacker, isOppositeSide: false, excludeSelf: false, withinRange: 6)
                    .ToList();

                if (!recipients.Contains(attacker))
                {
                    recipients.Add(attacker);
                }

                var rolls = new List<int>();
                var total = rulesetAttacker.RollDiceAndSum(DieType.D8, RollContext.None, 2, rolls, false) + level;
                var each = total / recipients.Count;
                var remainder = total % recipients.Count;

                rulesetAttacker.LogCharacterUsedFeature(featureInspiringSmite);

                foreach (var recipient in recipients)
                {
                    var amount = each + (recipient == attacker ? remainder : 0);

                    if (amount <= 0)
                    {
                        continue;
                    }

                    recipient.RulesetCharacter.ReceiveTemporaryHitPoints(
                        amount, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetAttacker.Guid);
                }
            }
        }
    }

    //
    // Glorious Defense
    //

    private sealed class TryAlterOutcomeAttackGloriousDefense(FeatureDefinitionPower powerGloriousDefense)
        : ITryAlterOutcomeAttack
    {
        // anything that buff defender, debuff attacker or damages attacker
        public int HandlerPriority => 25;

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
            var rulesetHelper = helper.RulesetCharacter;

            if (action.AttackRollOutcome != RollOutcome.Success ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.IsOppositeSide(helper.Side) ||
                defender.IsOppositeSide(helper.Side) ||
                !helper.CanReact() ||
                !helper.CanPerceiveTarget(defender) ||
                (helper != defender && !helper.IsWithinRange(defender, 2)))
            {
                yield break;
            }

            var charisma = rulesetHelper.TryGetAttributeValue(AttributeDefinitions.Charisma);
            var bonus = Math.Max(AttributeDefinitions.ComputeAbilityScoreModifier(charisma), 1);

            // the bonus must be enough to turn the hit into a miss
            if (action.AttackSuccessDelta - bonus >= 0)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerGloriousDefense, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "OathOfGloryGloriousDefense",
                "CustomReactionOathOfGloryGloriousDefenseDescription".Formatted(
                    Category.Reaction, defender.Name, attacker.Name, bonus),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetHelper.UpdateUsageForPower(powerGloriousDefense, 1);
                rulesetHelper.LogCharacterUsedPower(powerGloriousDefense);

                // the bonus to AC is a penalty to the attack roll
                actionModifier.AttackRollModifier -= bonus;
                actionModifier.AttacktoHitTrends.Add(
                    new TrendInfo(-bonus, FeatureSourceType.Power, powerGloriousDefense.Name, powerGloriousDefense));
                action.AttackSuccessDelta -= bonus;
                action.AttackRollOutcome = RollOutcome.Failure;

                // if the attack misses, you can make one weapon attack against the attacker as part of the Reaction
                var (mode, modifier) = helper.GetFirstMeleeModeThatCanAttack(attacker, battleManager);

                if (mode == null)
                {
                    (mode, modifier) = helper.GetFirstRangedModeThatCanAttack(attacker, battleManager);
                }

                if (mode == null || modifier == null)
                {
                    return;
                }

                var attackModeCopy = RulesetAttackMode.AttackModesPool.Get();

                attackModeCopy.Copy(mode);
                attackModeCopy.AddAttackTagAsNeeded(AttacksOfOpportunity.NotAoOTag);
                helper.MyExecuteActionAttack(Id.AttackOpportunity, attacker, attackModeCopy, modifier);
            }
        }
    }

    //
    // Living Legend: Unerring Strike and Saving Throw Reroll
    //

    private sealed class TryAlterOutcomeLivingLegend : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        // anything that changes attack rolls
        public int HandlerPriority => -5;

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
            // Unerring Strike: once per turn, when you miss with a weapon attack roll, it hits instead
            if (helper != attacker ||
                attackMode == null ||
                action.AttackRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !attacker.OncePerTurnIsValid(UnerringStrike))
            {
                yield break;
            }

            attacker.IncrementSpecialFeatureUses(UnerringStrike);

            // the attack is re-evaluated from the d20 and the roll modifiers right after this handler runs,
            // so forcing the outcome alone gets overwritten: raise the roll modifier so the hit really lands
            if (action.AttackRoll <= 1)
            {
                action.AttackSuccessDelta += 2 - action.AttackRoll;
                action.AttackRoll = 2;
            }

            var needed = Math.Max(0, -action.AttackSuccessDelta);

            actionModifier.AttackRollModifier += needed;
            action.AttackSuccessDelta += needed;
            action.AttackRollOutcome = RollOutcome.Success;

            attacker.RulesetCharacter.LogCharacterActivatesAbility(
                Gui.Localize("Feature/&PowerOathOfGloryLivingLegendTitle"), "Feedback/&TriggerFeatureLine");
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            // Saving Throw Reroll: after you fail a saving throw, reroll it and use the new roll
            if (helper != defender ||
                savingThrowData.SaveOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !helper.CanReact())
            {
                yield break;
            }

            // the save delta is roll + bonuses - DC, so the raw d20 can be recovered from it
            var rawRoll = savingThrowData.SaveOutcomeDelta + savingThrowData.SaveDC -
                          savingThrowData.SaveBonusAndRollModifier;

            if (rawRoll is < 1 or > 20)
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                helper,
                "OathOfGloryLivingLegendReroll",
                "CustomReactionOathOfGloryLivingLegendRerollDescription".Formatted(Category.Reaction, rawRoll),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var newRoll = helper.RulesetCharacter.RollDie(
                    DieType.D20, RollContext.None, false, AdvantageType.None, out _, out _);

                savingThrowData.SaveOutcomeDelta += newRoll - rawRoll;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                helper.RulesetCharacter.LogCharacterActivatesAbility(
                    Gui.Localize("Feature/&PowerOathOfGloryLivingLegendTitle"),
                    "Feedback/&TriggerFeatureLine");
            }
        }
    }

    private static bool CanRestoreLivingLegend(RulesetCharacter character, FeatureDefinitionPower power)
    {
        if (character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) > 0)
        {
            return false;
        }

        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

        if (repertoire == null)
        {
            return false;
        }

        repertoire.GetSlotsNumber(5, out var remaining, out _);

        return remaining > 0;
    }

    private sealed class PowerOrSpellFinishedByMeRestoreLivingLegend(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

            if (repertoire == null)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(5);
            character.UpdateUsageForPower(power, -1);
        }
    }
}
