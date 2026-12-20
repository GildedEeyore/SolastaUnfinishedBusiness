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
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;

namespace SolastaUnfinishedBusiness.Subclasses;

// 2024 Player's Handbook Soulknife
[UsedImplicitly]
public sealed class RoguishSoulknife : AbstractSubclass
{
    internal const string Name = "RoguishSoulknife";

    private const string TagBladeAttack = "SoulknifeBladeAttack";
    private const string VexSelfConditionName = "ConditionWeaponMasteryVexSelf";
    private const string VexConditionName = "ConditionWeaponMasteryVex";

    private static ItemDefinition _psychicBlade;
    private static ItemDefinition _psychicBladeThrown;
    private static ItemDefinition _psychicBladeBonus;

    // the pool of Soulknife Psionic Energy Dice. It is hidden and every die-spending feature draws from it
    private static readonly FeatureDefinitionPower PowerEnergyDice = FeatureDefinitionPowerBuilder
        .Create($"Power{Name}PsionicEnergyDice")
        .SetGuiPresentation(Category.Feature, hidden: true)
        .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 4)
        .AddCustomSubFeatures(HasModifiedUses.Marker, ModifyPowerVisibility.Hidden)
        .AddToDB();

    private static FeatureDefinitionPower _powerPsychicVeil;
    private static FeatureDefinitionPower _powerRendMind;

    public RoguishSoulknife()
    {
        // shows the remaining Psionic Energy Dice next to the portrait, like the Sorcery Points
        PowerEnergyDice.AddCustomSubFeatures(new PowerPortraitPointPool(
            PowerEnergyDice, Sprites.GetSprite("PsionPictogram", Resources.PsionPictogram, 64)));

        BuildBlades();

        // LEVEL 3

        // Psionic Power: dice pool (4 d6 at level 3, 6 at 5, 8 at 9, 10 at 13 and 12 at 17), one die back on a short rest

        const string RegainDie = $"Power{Name}RegainDie";

        RestActivityDefinitionBuilder
            .Create($"RestActivity{Name}RegainDie")
            .SetGuiPresentation(RegainDie, Category.Feature)
            .AddCustomSubFeatures(new ValidateRestActivity(false, false))
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.ShortRest,
                RestActivityDefinition.ActivityCondition.CanUsePower,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                RegainDie)
            .AddToDB();

        var powerRegainDie = FeatureDefinitionPowerBuilder
            .Create(RegainDie)
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.Rest, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, new PowerOrSpellFinishedByMeRegainDie())
            .AddToDB();

        var featureSetPsionicPower = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PsionicPower")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(PowerEnergyDice, powerRegainDie)
            .AddToDB();

        // Psi-Bolstered Knack and Homing Strikes live in one behavior

        var behaviorDice = new DiceBehavior();

        var featurePsiBolsteredKnack = FeatureDefinitionBuilder
            .Create($"Feature{Name}PsiBolsteredKnack")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(behaviorDice)
            .AddToDB();

        behaviorDice.KnackFeature = featurePsiBolsteredKnack;

        // Psychic Blades

        var featurePsychicBlades = FeatureDefinitionBuilder
            .Create($"Feature{Name}PsychicBlades")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PsychicBladesHandler())
            .AddToDB();

        // LEVEL 9

        // Soul Blades: Homing Strikes

        var featureHomingStrikes = FeatureDefinitionBuilder
            .Create($"Feature{Name}HomingStrikes")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(behaviorDice)
            .AddToDB();

        behaviorDice.HomingFeature = featureHomingStrikes;

        // Soul Blades: Psychic Teleportation

        var powerPsychicTeleportation = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}PsychicTeleportation")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetSharedPool(ActivationTime.BonusAction, PowerEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpellDefinitions.MistyStep.EffectDescription)
                    .SetDurationData(DurationType.Instantaneous)
                    .Build())
            .AddToDB();

        // targeting helper used to choose the destination again within the rolled range
        var powerPsychicTeleportationRange = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PsychicTeleportationRange")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 2, TargetType.Position)
                    .Build())
            .AddToDB();

        powerPsychicTeleportationRange.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new ModifyEffectDescriptionPsychicTeleportationRange(powerPsychicTeleportationRange));

        powerPsychicTeleportation.AddCustomSubFeatures(
            new ModifyEffectDescriptionPsychicTeleportation(powerPsychicTeleportation),
            new PowerOrSpellInitiatedByMePsychicTeleportation(powerPsychicTeleportation, powerPsychicTeleportationRange));

        var featureSetSoulBlades = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SoulBlades")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(featureHomingStrikes, powerPsychicTeleportation)
            .AddToDB();

        // LEVEL 13

        // Psychic Veil: once per long rest, or for one more die each time

        _powerPsychicVeil = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PsychicVeil")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Invisibility)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(VeilEffect())
            .AddToDB();

        var powerPsychicVeilDice = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}PsychicVeilDice")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Invisibility)
            .SetSharedPool(ActivationTime.Action, PowerEnergyDice)
            .SetEffectDescription(VeilEffect())
            .AddCustomSubFeatures(new ValidatorsValidatePowerUse(character =>
                character.GetRemainingUsesOfPower(PowerProvider.Get(_powerPsychicVeil, character)) == 0))
            .AddToDB();

        var featureSetPsychicVeil = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PsychicVeil")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerPsychicVeil, powerPsychicVeilDice)
            .AddToDB();

        // LEVEL 17

        // Rend Mind: once per long rest, or for three more dice each time

        _powerRendMind = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RendMind")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.OnSneakAttackHitAuto, RechargeRate.LongRest)
            .SetEffectDescription(RendMindEffect())
            .AddCustomSubFeatures(new ValidatorsValidatePowerUse(IsPsychicBladeSneakAttack))
            .AddToDB();

        var powerRendMindDice = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}RendMindDice")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.OnSneakAttackHitAuto, PowerEnergyDice, 3)
            .SetEffectDescription(RendMindEffect())
            .AddCustomSubFeatures(new ValidatorsValidatePowerUse(character =>
                IsPsychicBladeSneakAttack(character) &&
                character.GetRemainingUsesOfPower(PowerProvider.Get(_powerRendMind, character)) == 0))
            .AddToDB();

        var featureSetRendMind = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RendMind")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerRendMind, powerRendMindDice)
            .AddToDB();

        // MAIN

        var subclassBuilder = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RoguishSoulknife, 256))
            .AddFeaturesAtLevel(3, featureSetPsionicPower, featurePsiBolsteredKnack, featurePsychicBlades)
            .AddFeaturesAtLevel(9, featureSetSoulBlades)
            .AddFeaturesAtLevel(13, featureSetPsychicVeil)
            .AddFeaturesAtLevel(17, featureSetRendMind);

        // 4 d6 at level 3, then two more dice at levels 5, 9, 13 and 17
        foreach (var level in new[] { 5, 9, 13, 17 })
        {
            subclassBuilder.AddFeaturesAtLevel(level,
                FeatureDefinitionPowerUseModifierBuilder
                    .Create($"PowerUseModifier{Name}EnergyDice{level:00}")
                    .SetGuiPresentationNoContent(true)
                    .SetFixedValue(PowerEnergyDice, 2)
                    .AddToDB());
        }

        Subclass = subclassBuilder.AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Rogue;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRogueRoguishArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    //
    // Dice
    //

    private static DieType GetDieType(RulesetCharacter character)
    {
        return character.GetClassLevel(CharacterClassDefinitions.Rogue) switch
        {
            >= 17 => DieType.D12,
            >= 11 => DieType.D10,
            >= 5 => DieType.D8,
            _ => DieType.D6
        };
    }

    private static int RemainingDice(RulesetCharacter character)
    {
        return character.GetRemainingPowerUses(PowerEnergyDice);
    }

    private static void ExpendDice(RulesetCharacter character, int count = 1)
    {
        character.UpdateUsageForPower(PowerEnergyDice, count);
    }

    private static bool IsPsychicBladeSneakAttack(RulesetCharacter character)
    {
        return GameLocationCharacter.GetFromActor(character) is { } location &&
               location.UsedSpecialFeatures.ContainsKey(TagBladeAttack);
    }

    private static bool IsPsychicBlade(RulesetAttackMode attackMode)
    {
        return attackMode?.SourceDefinition is ItemDefinition item &&
               (item == _psychicBlade || item == _psychicBladeThrown || item == _psychicBladeBonus);
    }

    private sealed class PowerOrSpellFinishedByMeRegainDie : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.UpdateUsageForPower(PowerEnergyDice, -1);

            yield break;
        }
    }

    //
    // Psychic Blades: simple melee, finesse, thrown 60/120, 1d6 psychic, Vex. A second blade with 1d4 as a bonus action
    //

    private static void BuildBlades()
    {
        _psychicBlade = BuildBlade("CEPsychicBlade", DieType.D6, false);
        _psychicBladeThrown = BuildBlade("CEPsychicBladeThrown", DieType.D6, true);
        _psychicBladeBonus = BuildBlade("CEPsychicBladeBonus", DieType.D4, false);
    }

    private static ItemDefinition BuildBlade(string name, DieType die, bool thrown)
    {
        var baseItem = ItemDefinitions.Dagger;
        var baseDescription = new WeaponDescription(baseItem.WeaponDescription);
        var damageForm = baseDescription.EffectDescription.FindFirstDamageForm();

        damageForm.dieType = die;
        damageForm.diceNumber = 1;
        damageForm.damageType = DamageTypePsychic;

        if (thrown)
        {
            baseDescription.closeRange = 12; // 60 feet
            baseDescription.maxRange = 24; // 120 feet
            baseDescription.weaponTags = [TagsDefinitions.WeaponTagFinesse, TagsDefinitions.WeaponTagThrown,
                TagsDefinitions.WeaponTagRange];
        }
        else
        {
            baseDescription.weaponTags = [TagsDefinitions.WeaponTagFinesse, TagsDefinitions.WeaponTagMelee];
        }

        return CustomWeaponsContext.BuildWeapon(
            name, baseItem, null, 0, true, ItemRarity.Common, baseItem.ItemPresentation, baseDescription);
    }

    private sealed class PsychicBladesHandler()
        : AddExtraAttackBase(ActionDefinitions.ActionType.None),
            IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe, ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            locationCharacter.UsedSpecialFeatures.Remove(TagBladeAttack);
        }

        // remember that the blades are the weapon of the attack, so Rend Mind can follow a Sneak Attack made with them
        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            bool rangedAttack,
            AdvantageType advantageType,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            if (IsPsychicBlade(attackMode))
            {
                attacker.UsedSpecialFeatures.TryAdd(TagBladeAttack, 1);
            }
            else
            {
                attacker.UsedSpecialFeatures.Remove(TagBladeAttack);
            }

            yield break;
        }

        // Vex: advantage on the next attack against the same creature
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !IsPsychicBlade(attackMode) ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            rulesetAttacker.InflictCondition(
                VexSelfConditionName,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                VexSelfConditionName,
                0,
                0,
                0);
            rulesetDefender.InflictCondition(
                VexConditionName,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                VexConditionName,
                0,
                0,
                0);
        }

        protected override AttackModeOrder GetOrder(RulesetCharacter character)
        {
            return AttackModeOrder.Start;
        }

        protected override List<RulesetAttackMode> GetAttackModes(RulesetCharacter character)
        {
            if (character is not RulesetCharacterHero hero)
            {
                return null;
            }

            var mainFree = hero.GetMainWeapon() == null;
            var offFree = ValidatorsCharacter.IsFreeOffhandVanilla(character);

            if (!mainFree && !offFree)
            {
                return null;
            }

            var attackModifiers = hero.attackModifiers;
            var modes = new List<RulesetAttackMode>();
            var slot = mainFree ? EquipmentDefinitions.SlotTypeMainHand : EquipmentDefinitions.SlotTypeOffHand;

            // the blade of the Attack action and Opportunity Attacks, melee and thrown
            foreach (var type in new[] { ActionDefinitions.ActionType.Reaction, ActionDefinitions.ActionType.Main })
            {
                modes.Add(character.TryRefreshAttackMode(
                    type,
                    _psychicBlade,
                    _psychicBlade.WeaponDescription,
                    offFree,
                    true,
                    slot,
                    attackModifiers,
                    character.FeaturesOrigin));
                modes.Add(character.TryRefreshAttackMode(
                    type,
                    _psychicBladeThrown,
                    _psychicBladeThrown.WeaponDescription,
                    offFree,
                    true,
                    slot,
                    attackModifiers,
                    character.FeaturesOrigin));
            }

            // the second blade, as a bonus action, needs both hands free
            if (mainFree && offFree)
            {
                modes.Add(character.TryRefreshAttackMode(
                    ActionDefinitions.ActionType.Bonus,
                    _psychicBladeBonus,
                    _psychicBladeBonus.WeaponDescription,
                    true,
                    true,
                    EquipmentDefinitions.SlotTypeOffHand,
                    attackModifiers,
                    character.FeaturesOrigin));
            }

            return modes.Where(x => x != null).ToList();
        }
    }

    //
    // Psi-Bolstered Knack (ability checks you are proficient in) and Homing Strikes (missed Psychic Blade attacks)
    //

    private sealed class DiceBehavior : ITryAlterOutcomeAttack, ITryAlterOutcomeAttributeCheck
    {
        internal FeatureDefinition KnackFeature;
        internal FeatureDefinition HomingFeature;

        public int HandlerPriority => -10;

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

            if (action.AttackRollOutcome != RollOutcome.Failure ||
                helper != attacker ||
                rulesetHelper == null ||
                rulesetHelper.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) < 9 ||
                !IsPsychicBlade(attackMode) ||
                RemainingDice(rulesetHelper) <= 0)
            {
                yield break;
            }

            var dieType = GetDieType(rulesetHelper);

            if (-action.AttackSuccessDelta > DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "SoulknifeHomingStrikes",
                "CustomReactionSoulknifeHomingStrikesDescription".Formatted(Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                action.AttackSuccessDelta += dieRoll;
                actionModifier.AttackRollModifier += dieRoll;
                actionModifier.AttacktoHitTrends.Add(
                    new TrendInfo(dieRoll, FeatureSourceType.CharacterFeature, HomingFeature.Name, HomingFeature)
                    {
                        dieType = dieType, dieFlag = TrendInfoDieFlag.None
                    });

                var success = action.AttackSuccessDelta >= 0;

                if (success)
                {
                    action.AttackRollOutcome = RollOutcome.Success;
                    // the die is expended only if the roll turns the miss into a hit
                    ExpendDice(rulesetHelper);
                }

                rulesetHelper.LogCharacterUsedFeature(
                    HomingFeature,
                    "Feedback/&SoulknifePsionicDieRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (success
                        ? ConsoleStyleDuplet.ParameterType.Positive
                        : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }

        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (rawRoll == 0 ||
                helper != defender ||
                rulesetHelper == null ||
                rulesetHelper.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) < 3 ||
                abilityCheckData.AbilityCheckRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                RemainingDice(rulesetHelper) <= 0)
            {
                yield break;
            }

            var modifier = abilityCheckData.AbilityCheckActionModifier;

            // only checks with a skill or tool the character is proficient in: they carry a proficiency trend
            if (modifier == null ||
                modifier.AbilityCheckModifierTrends.All(x => x.sourceType != FeatureSourceType.Proficiency))
            {
                yield break;
            }

            var dieType = GetDieType(rulesetHelper);

            if (-abilityCheckData.AbilityCheckSuccessDelta > DiceMaxValue[(int)dieType])
            {
                yield break;
            }

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                helper,
                "SoulknifePsiBolsteredKnack",
                "CustomReactionSoulknifePsiBolsteredKnackDescription".Formatted(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = RollDie(dieType, AdvantageType.None, out _, out _);

                abilityCheckData.AbilityCheckSuccessDelta += dieRoll;
                modifier.AbilityCheckModifier += dieRoll;
                modifier.AbilityCheckModifierTrends.Add(
                    new TrendInfo(dieRoll, FeatureSourceType.CharacterFeature, KnackFeature.Name, KnackFeature)
                    {
                        dieType = dieType, dieFlag = TrendInfoDieFlag.None
                    });

                var success = abilityCheckData.AbilityCheckSuccessDelta >= 0;

                if (success)
                {
                    abilityCheckData.AbilityCheckRollOutcome = RollOutcome.Success;
                    // the die is expended only if the roll then succeeds
                    ExpendDice(rulesetHelper);
                }

                rulesetHelper.LogCharacterUsedFeature(
                    KnackFeature,
                    "Feedback/&SoulknifePsionicDieRoll",
                    true,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (success
                        ? ConsoleStyleDuplet.ParameterType.Positive
                        : ConsoleStyleDuplet.ParameterType.Negative, dieRoll.ToString()));
            }
        }
    }

    //
    // Psychic Teleportation: the range is 10 feet times the roll. Solasta picks the destination before any die is
    // rolled, so the range is 10 feet times the highest face of the die
    //

    private sealed class ModifyEffectDescriptionPsychicTeleportation(FeatureDefinitionPower power)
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
            // one cell is 5 feet
            effectDescription.rangeParameter = 2 * DiceMaxValue[(int)GetDieType(character)];

            return effectDescription;
        }
    }

    // the range of the cursor is the highest face of the die; once the die is rolled the destination has to be
    // within 10 feet times the roll, and if it is farther the player chooses it again within the rolled range
    private static int _rolledTeleportRange = 2;

    private sealed class ModifyEffectDescriptionPsychicTeleportationRange(FeatureDefinitionPower power)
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
            effectDescription.rangeParameter = _rolledTeleportRange;

            return effectDescription;
        }
    }

    private sealed class PowerOrSpellInitiatedByMePsychicTeleportation(
        FeatureDefinitionPower power,
        FeatureDefinitionPower powerRange) : IPowerOrSpellInitiatedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != power || action.ActionParams.Positions.Count == 0)
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;
            var dieType = GetDieType(rulesetAttacker);
            var dieRoll = RollDie(dieType, AdvantageType.None, out var firstRoll, out var secondRoll);

            rulesetAttacker.ShowDieRoll(
                dieType, firstRoll, secondRoll, advantage: AdvantageType.None, title: power.GuiPresentation.Title);

            // one cell is 5 feet
            var rolledRange = 2 * dieRoll;
            var distance = (int)Math.Ceiling(int3.Distance(attacker.LocationPosition, action.ActionParams.Positions[0]));

            if (distance <= rolledRange)
            {
                yield break;
            }

            _rolledTeleportRange = rolledRange;

            yield return CampaignsContext.SelectPosition(action, powerRange);
        }
    }

    //
    // Psychic Veil and Rend Mind effects
    //

    private static EffectDescription VeilEffect()
    {
        return EffectDescriptionBuilder
            .Create(SpellDefinitions.Invisibility.EffectDescription)
            .SetDurationData(DurationType.Hour, 1)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
            .SetParticleEffectParameters(PowerSorakAssassinShadowMurder)
            .Build();
    }

    private static EffectDescription RendMindEffect()
    {
        var conditionStunned = ConditionDefinitions.ConditionStunned;

        return EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Individuals)
            .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Dexterity, 8)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                    .SetConditionForm(conditionStunned, ConditionForm.ConditionOperation.Add)
                    .Build())
            .SetParticleEffectParameters(FeatureDefinitionPowers.PowerRoguishHoodlumDirtyFighting)
            .Build();
    }
}
