using System;
using System.Collections;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Oath of Vengeance (2024 Player's Handbook), Paladin subclass
[UsedImplicitly]
public sealed class OathOfVengeance : AbstractSubclass
{
    internal const string Name = "OathOfVengeance";

    private static ConditionDefinition _conditionVowOfEnmity;
    private static ConditionDefinition _conditionAvengingAngel;
    private static ConditionDefinition _conditionFrightened;

    public OathOfVengeance()
    {
        // LEVEL 3

        // Oath of Vengeance spells.
        // Scrying does not exist in the game: replaced by Dispel Evil and Good (same level)
        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&OathOfVengeanceTitle", "Feature/&DomainSpellsDescription")
            .SetAutoTag("Oath")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, Bane, HuntersMark),
                BuildSpellGroup(5, HoldPerson, MistyStep),
                BuildSpellGroup(9, Haste, ProtectionFromEnergy),
                BuildSpellGroup(13, Banishment, DimensionDoor),
                BuildSpellGroup(17, HoldMonster, DispelEvilAndGood))
            .SetSpellcastingClass(CharacterClassDefinitions.Paladin)
            .AddToDB();

        // Vow of Enmity

        var conditionVowSelf = ConditionDefinitionBuilder
            .Create($"Condition{Name}VowOfEnmitySelf")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        _conditionVowOfEnmity = ConditionDefinitionBuilder
            .Create($"Condition{Name}VowOfEnmity")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionMarkedByHunter)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}VowOfEnmity")
                    .SetGuiPresentationNoContent(true)
                    .SetAttackOnMeAdvantage(AdvantageType.Advantage)
                    .SetSituationalContext(SituationalContext.SourceHasCondition, conditionVowSelf)
                    .AddToDB())
            .AddToDB();

        var powerVowOfEnmity = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}VowOfEnmity")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerVowOfEnmity", Resources.PowerVowOfEnmity, 128))
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(_conditionVowOfEnmity, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionVowSelf, ConditionForm.ConditionOperation.Add, true, true)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.HuntersMark)
                    .Build())
            .AddToDB();

        powerVowOfEnmity.AddCustomSubFeatures(
            ValidatorsValidatePowerUse.HasMainAttackAvailable,
            new PowerOrSpellInitiatedByMeVowOfEnmity(),
            new OnReducedToZeroHpByMeOrAllyVowOfEnmity());

        // LEVEL 7

        // Relentless Avenger

        var conditionRelentlessAvenger = ConditionDefinitionBuilder
            .Create($"Condition{Name}RelentlessAvenger")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}RelentlessAvenger")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedMultiplicativeModifier(0)
                    .AddToDB())
            .AddToDB();

        // movement up to half your Speed: it is a teleport so it doesn't provoke Opportunity Attacks
        var powerRelentlessAvengerMove = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RelentlessAvengerMove")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 3, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddToDB();

        powerRelentlessAvengerMove.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new ModifyEffectDescriptionRelentlessAvengerMove(powerRelentlessAvengerMove));

        var featureRelentlessAvenger = FeatureDefinitionBuilder
            .Create($"Feature{Name}RelentlessAvenger")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureRelentlessAvenger.AddCustomSubFeatures(
            new PhysicalAttackFinishedByMeRelentlessAvenger(
                featureRelentlessAvenger, powerRelentlessAvengerMove, conditionRelentlessAvenger));

        // LEVEL 15

        // Soul of Vengeance

        var featureSoulOfVengeance = FeatureDefinitionBuilder
            .Create($"Feature{Name}SoulOfVengeance")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        _featureSoulOfVengeance = featureSoulOfVengeance;
        featureSoulOfVengeance.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeOrAllySoulOfVengeance());

        // LEVEL 20

        // Avenging Angel

        _conditionFrightened = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFrightened, $"Condition{Name}FrightfulAura")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFrightened)
            .SetParentCondition(ConditionDefinitions.ConditionFrightened)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .AddFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}FrightfulAura")
                    .SetGuiPresentationNoContent(true)
                    .SetAttackOnMeAdvantage(AdvantageType.Advantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.Damaged)
            .AddToDB();

        // Spectral wings: Fly Speed of 60 feet and the ability to hover
        _conditionAvengingAngel = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFlying, $"Condition{Name}AvengingAngel")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
            .SetParentCondition(ConditionDefinitions.ConditionFlying)
            .SetPossessive()
            .SetFeatures(FeatureDefinitionMoveModes.MoveModeFly12)
            .AddToDB();

        var powerAvengingAngel = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AvengingAngel")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerAvengingAngel", Resources.PowerAvengingAngel, 128))
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionAvengingAngel))
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerPaladinAuraOfCourage)
                    .Build())
            .AddToDB();

        var powerAvengingAngelRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AvengingAngelRestore")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerAvengingAngel", Resources.PowerAvengingAngel, 128))
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerAvengingAngelRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreAvengingAngel(c, powerAvengingAngel)),
            new PowerOrSpellFinishedByMeRestoreAvengingAngel(powerAvengingAngel));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.OathOfVengeance, 256))
            .AddFeaturesAtLevel(3, autoPreparedSpells, powerVowOfEnmity)
            .AddFeaturesAtLevel(7, featureRelentlessAvenger, powerRelentlessAvengerMove)
            .AddFeaturesAtLevel(15, featureSoulOfVengeance)
            .AddFeaturesAtLevel(20, powerAvengingAngel, powerAvengingAngelRestore)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Paladin;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => FeatureDefinitionSubclassChoices
        .SubclassChoicePaladinSacredOaths;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static RulesetCondition GetVowOfEnmity(RulesetCharacter target, RulesetCharacter paladin)
    {
        return target.ConditionsByCategory
            .SelectMany(x => x.Value)
            .FirstOrDefault(x => x.ConditionDefinition == _conditionVowOfEnmity && x.SourceGuid == paladin.Guid);
    }

    //
    // Vow of Enmity
    //

    // using the vow again ends the previous one
    private sealed class PowerOrSpellInitiatedByMeVowOfEnmity : IPowerOrSpellInitiatedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var paladin = action.ActingCharacter.RulesetCharacter;
            var contenders = Gui.Battle?.AllContenders ?? [];

            foreach (var contender in contenders.ToArray())
            {
                var rulesetContender = contender.RulesetCharacter;

                if (rulesetContender == null)
                {
                    continue;
                }

                var vow = GetVowOfEnmity(rulesetContender, paladin);

                if (vow != null)
                {
                    rulesetContender.RemoveCondition(vow);
                }
            }

            yield break;
        }
    }

    // if the creature drops to 0 Hit Points before the vow ends, it passes to the closest creature within 30 feet
    private sealed class OnReducedToZeroHpByMeOrAllyVowOfEnmity : IOnReducedToZeroHpByMeOrAlly
    {
        public IEnumerator HandleReducedToZeroHpByMeOrAlly(
            GameLocationCharacter attacker,
            GameLocationCharacter downedCreature,
            GameLocationCharacter ally,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var rulesetPaladin = ally.RulesetCharacter;
            var rulesetDowned = downedCreature.RulesetCharacter;

            if (Gui.Battle == null ||
                rulesetPaladin is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDowned == null)
            {
                yield break;
            }

            var vow = GetVowOfEnmity(rulesetDowned, rulesetPaladin);

            if (vow == null)
            {
                yield break;
            }

            var next = Gui.Battle
                .GetContenders(ally, hasToPerceiveTarget: true, withinRange: 6)
                .Where(x => x != downedCreature && x.RulesetCharacter != null)
                .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(ally, x))
                .FirstOrDefault();

            if (next == null)
            {
                yield break;
            }

            var remainingRounds = Math.Max(1, vow.RemainingRounds);

            rulesetDowned.RemoveCondition(vow);
            next.RulesetCharacter.InflictCondition(
                _conditionVowOfEnmity.Name,
                DurationType.Round,
                remainingRounds,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetPaladin.Guid,
                rulesetPaladin.CurrentFaction.Name,
                1,
                _conditionVowOfEnmity.Name,
                0,
                0,
                0);
        }
    }

    //
    // Relentless Avenger
    //

    private sealed class ModifyEffectDescriptionRelentlessAvengerMove(FeatureDefinitionPower powerMove)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == powerMove;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var locationCharacter = GameLocationCharacter.GetFromActor(character);

            if (locationCharacter != null)
            {
                // up to half your Speed
                effectDescription.rangeParameter = Math.Max(1, locationCharacter.MaxTacticalMoves / 2);
            }

            return effectDescription;
        }
    }

    private sealed class PhysicalAttackFinishedByMeRelentlessAvenger(
        FeatureDefinition featureRelentlessAvenger,
        FeatureDefinitionPower powerMove,
        ConditionDefinition conditionSpeedZero) : IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            // only real Opportunity Attacks that hit
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                action.ActionType is not ActionType.Reaction ||
                attackMode == null ||
                attackMode.AttackTags.Contains(AttacksOfOpportunity.NotAoOTag) ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "OathOfVengeanceRelentlessAvenger",
                "CustomReactionOathOfVengeanceRelentlessAvengerDescription".Formatted(
                    Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetAttacker.LogCharacterUsedFeature(featureRelentlessAvenger);

                // the target's Speed is 0 until the end of the current turn
                rulesetDefender.InflictCondition(
                    conditionSpeedZero.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.Guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    conditionSpeedZero.Name,
                    0,
                    0,
                    0);

                attacker.MyExecuteActionPowerNoCost(PowerProvider.Get(powerMove, rulesetAttacker));
            }
        }
    }

    //
    // Soul of Vengeance
    //

    private static FeatureDefinition _featureSoulOfVengeance;

    private static IEnumerator ReactSoulOfVengeance(
        GameLocationBattleManager battleManager,
        GameLocationCharacter attacker,
        GameLocationCharacter helper)
    {
        var rulesetHelper = helper.RulesetCharacter;
        var rulesetAttacker = attacker.RulesetCharacter;

        if (attacker == helper ||
            rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
            rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
            GetVowOfEnmity(rulesetAttacker, rulesetHelper) == null ||
            !helper.CanReact() ||
            !helper.CanPerceiveTarget(attacker))
        {
            yield break;
        }

        var (retaliationMode, retaliationModifier) = helper.GetFirstMeleeModeThatCanAttack(attacker, battleManager);

        if (retaliationMode == null)
        {
            yield break;
        }

        retaliationMode.AddAttackTagAsNeeded(AttacksOfOpportunity.NotAoOTag);

        yield return helper.MyReactForOpportunityAttack(
            attacker,
            attacker,
            retaliationMode,
            retaliationModifier,
            "SoulOfVengeance",
            battleManager: battleManager);
    }

    // weapon attack rolls
    private sealed class PhysicalAttackFinishedOnMeOrAllySoulOfVengeance : IPhysicalAttackFinishedOnMeOrAlly
    {
        public IEnumerator OnPhysicalAttackFinishedOnMeOrAlly(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            yield return ReactSoulOfVengeance(battleManager, attacker, helper);
        }
    }

    // spell attack rolls: called when a spell or power finishes
    internal static IEnumerator HandleSoulOfVengeanceMagicAttack(
        GameLocationBattleManager battleManager,
        CharacterAction action,
        GameLocationCharacter attacker)
    {
        if (Gui.Battle == null ||
            !_featureSoulOfVengeance ||
            action.ActionParams?.RulesetEffect?.EffectDescription is not
                { RangeType: RangeType.MeleeHit or RangeType.RangeHit })
        {
            yield break;
        }

        foreach (var helper in Gui.Battle.GetContenders(attacker).ToArray())
        {
            if (helper.RulesetCharacter != null && helper.RulesetCharacter.HasAnyFeature(_featureSoulOfVengeance))
            {
                yield return ReactSoulOfVengeance(battleManager, attacker, helper);
            }
        }
    }

    //
    // Avenging Angel
    //

    // Frightful Aura: called when a character starts its turn in battle
    internal static void HandleFrightfulAura(GameLocationCharacter character)
    {
        var battle = Gui.Battle;

        if (battle == null ||
            !_conditionAvengingAngel ||
            character.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetCharacter ||
            rulesetCharacter.HasConditionOfType(_conditionFrightened))
        {
            return;
        }

        foreach (var angel in battle.AllContenders
                     .Where(x =>
                         x != character &&
                         x.IsOppositeSide(character.Side) &&
                         x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                         x.RulesetCharacter.HasConditionOfType(_conditionAvengingAngel) &&
                         // the Aura of Protection of a level 18 or higher Paladin is 30 feet
                         x.IsWithinRange(character, 6))
                     .ToArray())
        {
            var rulesetAngel = angel.RulesetCharacter;
            var repertoire = rulesetAngel.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

            if (repertoire == null ||
                rulesetCharacter.IsImmuneToCondition(ConditionFrightened, rulesetAngel.Guid, out _))
            {
                continue;
            }

            var outcome = rulesetCharacter.MakeSimpleSavingThrow(
                AttributeDefinitions.Wisdom,
                rulesetAngel.ComputeSaveDC(repertoire),
                _conditionAvengingAngel,
                conditionType: ConditionFrightened);

            if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                continue;
            }

            // for 1 minute or until it takes any damage
            rulesetCharacter.InflictCondition(
                _conditionFrightened.Name,
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAngel.Guid,
                rulesetAngel.CurrentFaction.Name,
                1,
                _conditionFrightened.Name,
                0,
                0,
                0);

            break;
        }
    }

    private static bool CanRestoreAvengingAngel(RulesetCharacter character, FeatureDefinitionPower power)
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

    private sealed class PowerOrSpellFinishedByMeRestoreAvengingAngel(FeatureDefinitionPower power)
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
