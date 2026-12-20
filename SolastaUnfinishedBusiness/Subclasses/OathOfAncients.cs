using System;
using System.Collections;
using System.Collections.Generic;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionActionAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;
using static SolastaUnfinishedBusiness.Models.SpellsContext;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class OathOfAncients : AbstractSubclass
{
    private const string Name = "OathOfAncients";

    // used by the 2014 / 2024 subclass edition swap
    internal static FeatureDefinitionPower PowerAuraWarding2024 { get; private set; }
    internal static FeatureDefinitionPower PowerAuraWarding182024 { get; private set; }
    internal static FeatureDefinitionPower PowerTurnFaithlessFeature { get; private set; }
    internal static FeatureDefinitionPower PowerAuraWardingFeature { get; private set; }
    internal static FeatureDefinitionPower PowerAuraWarding18Feature { get; private set; }
    internal static FeatureDefinitionPower PowerNaturesWrath2024 { get; private set; }
    internal static FeatureDefinition FeatureUndyingSentinel2024 { get; private set; }
    internal static FeatureDefinitionPower PowerElderChampion2024 { get; private set; }
    internal static FeatureDefinitionPower PowerElderChampionRestore2024 { get; private set; }
    internal static FeatureDefinitionFeatureSet FeatureSetSwiftSpells2024 { get; private set; }
    internal const string ConditionElderChampion2024Name = $"Condition{Name}ElderChampion2024";

    internal const string ConditionElderChampionName = $"Condition{Name}ElderChampion";

    internal static readonly ConditionDefinition ConditionElderChampionEnemy = ConditionDefinitionBuilder
        .Create($"Condition{Name}ElderChampionEnemy")
        .SetGuiPresentation(ConditionElderChampionName, Category.Condition)
        .SetSilent(Silent.WhenAddedOrRemoved)
        .SetPossessive()
        .SetSpecialInterruptions(ConditionInterruption.SavingThrow)
        .SetFeatures(
            FeatureDefinitionSavingThrowAffinityBuilder
                .Create($"SavingThrowAffinity{Name}ElderChampionEnemy")
                .SetGuiPresentation(ConditionElderChampionName, Category.Condition, Gui.NoLocalization)
                .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AttributeDefinitions.AbilityScoreNames)
                .AddToDB())
        .AddToDB();

    public OathOfAncients()
    {
        //
        // LEVEL 03
        //

        //Based on Oath of the Ancients prepared spells though changed Planet Growth to Spirit Guardians.
        var autoPreparedSpellsOathAncients = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&OathOfAncientsTitle", "Feature/&DomainSpellsDescription")
            .SetAutoTag("Oath")
            .SetPreparedSpellGroups(
                BuildSpellGroup(2, EnsnaringStrike, AnimalFriendship),
                BuildSpellGroup(5, MoonBeam, MistyStep),
                BuildSpellGroup(9, ProtectionFromEnergy, SpiritGuardians),
                BuildSpellGroup(13, IceStorm, Stoneskin))
            .SetSpellcastingClass(CharacterClassDefinitions.Paladin)
            .AddToDB();

        var battlePackage = AiHelpers.BuildDecisionPackageBreakFree($"Condition{Name}NaturesWrath");

        var conditionNaturesWrath = ConditionDefinitionBuilder
            .Create($"Condition{Name}NaturesWrath")
            .SetGuiPresentation(ConditionDefinitions.ConditionRestrained.GuiPresentation)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC)
            .SetBrain(battlePackage, true)
            .SetFeatures(ActionAffinityGrappled)
            .AddToDB();

        //Free single target entangle on Channel Divinity use
        var powerNaturesWrath = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}NaturesWrath")
            .SetGuiPresentation(Category.Feature, Entangle)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 8, TargetType.IndividualsUnique)
                    .SetParticleEffectParameters(Entangle)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(
                                conditionNaturesWrath,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        true,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Wisdom,
                        16)
                    .Build())
            .AddToDB();

        // 2024 version: Magic action, each creature of your choice within 15 feet, Strength saving throw against
        // your spell save DC or Restrained for 1 minute
        PowerNaturesWrath2024 = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}NaturesWrath2024")
            .SetGuiPresentation(Category.Feature, Entangle)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 3)
                    .SetParticleEffectParameters(Entangle)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(
                                conditionNaturesWrath,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .Build())
            .AddToDB();

        //AoE Turned on failed Wisdom saving throw for Fey and the 0 Fiends in game.
        var powerTurnFaithless = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TurnFaithless")
            .SetGuiPresentation(Category.Feature, PowerWindShelteringBreeze)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRestrictedCreatureFamilies(
                        CharacterFamilyDefinitions.Fey.Name,
                        CharacterFamilyDefinitions.Fiend.Name,
                        CharacterFamilyDefinitions.Elemental.Name)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Wisdom,
                        true,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Wisdom,
                        16)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(
                                ConditionDefinitions.ConditionTurned,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(PowerWindShelteringBreeze)
                    .Build())
            .AddToDB();

        //
        // LEVEL 7
        //

        var conditionAuraWardingResistance = ConditionDefinitionBuilder
            .Create($"Condition{Name}AuraWardingResistance")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddFeatures(
                DamageAffinityAcidResistance,
                DamageAffinityBludgeoningResistanceTrue,
                DamageAffinityColdResistance,
                DamageAffinityFireResistance,
                DamageAffinityForceDamageResistance,
                DamageAffinityLightningResistance,
                DamageAffinityNecroticResistance,
                DamageAffinityPiercingResistanceTrue,
                DamageAffinityPoisonResistance,
                DamageAffinityPsychicResistance,
                DamageAffinityRadiantResistance,
                DamageAffinitySlashingResistanceTrue,
                DamageAffinityThunderResistance)
            .AddToDB();

        var featureAuraWarding = FeatureDefinitionBuilder
            .Create($"Feature{Name}AuraWarding")
            .AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnMeAuraWarding(conditionAuraWardingResistance))
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        var conditionAuraWarding = ConditionDefinitionBuilder
            .Create($"Condition{Name}AuraWarding")
            .SetGuiPresentation($"Power{Name}AuraWarding", Category.Feature, ConditionDefinitions.ConditionBlessed)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(featureAuraWarding)
            .AddToDB();

        var powerAuraWarding = FeatureDefinitionPowerBuilder
            .Create(PowerPaladinAuraOfProtection, $"Power{Name}AuraWarding")
            .SetGuiPresentation(Category.Feature, PowerOathOfDevotionAuraDevotion)
            .AddToDB();

        // keep it simple and ensure it'll follow any changes from Aura of Protection
        powerAuraWarding.EffectDescription.EffectForms[0] = EffectFormBuilder
            .Create()
            .SetConditionForm(conditionAuraWarding, ConditionForm.ConditionOperation.Add)
            .Build();

        // 2024 version: Resistance to Necrotic, Psychic and Radiant damage while in the aura
        var conditionAuraWarding2024 = ConditionDefinitionBuilder
            .Create($"Condition{Name}AuraWarding2024")
            .SetGuiPresentation($"Power{Name}AuraWarding2024", Category.Feature, ConditionDefinitions.ConditionBlessed)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                DamageAffinityNecroticResistance,
                DamageAffinityPsychicResistance,
                DamageAffinityRadiantResistance)
            .AddToDB();

        PowerAuraWarding2024 = FeatureDefinitionPowerBuilder
            .Create(PowerPaladinAuraOfProtection, $"Power{Name}AuraWarding2024")
            .SetGuiPresentation(Category.Feature, PowerOathOfDevotionAuraDevotion)
            .AddToDB();

        PowerAuraWarding2024.EffectDescription.EffectForms[0] = EffectFormBuilder
            .Create()
            .SetConditionForm(conditionAuraWarding2024, ConditionForm.ConditionOperation.Add)
            .Build();

        PowerAuraWarding182024 = FeatureDefinitionPowerBuilder
            .Create(PowerAuraWarding2024, $"Power{Name}AuraWarding182024")
            .SetGuiPresentation($"Power{Name}AuraWarding18", Category.Feature)
            .SetOverriddenPower(PowerAuraWarding2024)
            .AddToDB();

        PowerAuraWarding182024.EffectDescription.targetParameter = 13;

        PowerTurnFaithlessFeature = powerTurnFaithless;
        PowerAuraWardingFeature = powerAuraWarding;
        PowerAuraWarding18Feature = null;

        //
        // Level 15
        //

        var damageAffinityUndyingSentinel = FeatureDefinitionDamageAffinityBuilder
            .Create(DamageAffinityHalfOrcRelentlessEndurance, $"DamageAffinity{Name}UndyingSentinel")
            .SetOrUpdateGuiPresentation(Category.Feature)
            .AddToDB();

        //
        // Level 18
        //

        var powerAuraWarding18 = FeatureDefinitionPowerBuilder
            .Create(powerAuraWarding, $"Power{Name}AuraWarding18")
            .SetOrUpdateGuiPresentation(Category.Feature)
            .SetOverriddenPower(powerAuraWarding)
            .AddToDB();

        powerAuraWarding18.EffectDescription.targetParameter = 13;
        PowerAuraWarding18Feature = powerAuraWarding18;

        //
        // Level 20
        //

        var additionalActionElderChampion = FeatureDefinitionAdditionalActionBuilder
            .Create($"AdditionalAction{Name}ElderChampion")
            .SetGuiPresentationNoContent(true)
            .SetActionType(ActionDefinitions.ActionType.Main)
            .SetRestrictedActions(ActionDefinitions.Id.AttackMain)
            .SetMaxAttacksNumber(2)
            .AddToDB();

        var conditionElderChampionAdditionalAttack = ConditionDefinitionBuilder
            .Create($"Condition{Name}ElderChampionAdditionalAttack")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(additionalActionElderChampion)
            .AddToDB();

        var conditionElderChampion = ConditionDefinitionBuilder
            .Create(ConditionElderChampionName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionPactChainImp)
            .SetPossessive()
            .AddCustomSubFeatures(new CustomBehaviorElderChampion(conditionElderChampionAdditionalAttack))
            .AddToDB();

        var powerElderChampion = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElderChampion")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite(Name, Resources.PowerElderChampion, 256, 128))
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetParticleEffectParameters(PowerRangerSwiftBladeBattleFocus)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionElderChampion, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        // 2024 Undying Sentinel: also regain Hit Points equal to three times your Paladin level
        var damageAffinityUndyingSentinel2024 = FeatureDefinitionDamageAffinityBuilder
            .Create(DamageAffinityHalfOrcRelentlessEndurance, $"DamageAffinity{Name}UndyingSentinel2024")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        var featureUndyingSentinelHealing = FeatureDefinitionBuilder
            .Create($"Feature{Name}UndyingSentinelHealing2024")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new UndyingSentinelHealing2024(damageAffinityUndyingSentinel2024))
            .AddToDB();

        FeatureUndyingSentinel2024 = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}UndyingSentinel2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(damageAffinityUndyingSentinel2024, featureUndyingSentinelHealing)
            .AddToDB();

        // 2024 Elder Champion: Bonus Action, 1 minute, Regeneration (10 Hit Points at the start of each of your turns)
        // and Diminish Defiance (enemies near you have Disadvantage on saving throws against your spells and
        // Channel Divinity options). It can be restored by expending a level 5 spell slot.
        var conditionElderChampion2024 = ConditionDefinitionBuilder
            .Create(ConditionElderChampion2024Name)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionPactChainImp)
            .SetPossessive()
            .AddCustomSubFeatures(new CustomBehaviorElderChampion2024())
            .AddToDB();

        PowerElderChampion2024 = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElderChampion2024")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite(Name, Resources.PowerElderChampion, 256, 128))
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetParticleEffectParameters(PowerRangerSwiftBladeBattleFocus)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionElderChampion2024, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        PowerElderChampionRestore2024 = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElderChampionRestore2024")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite(Name, Resources.PowerElderChampion, 256, 128))
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        PowerElderChampionRestore2024.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreElderChampion(c, PowerElderChampion2024)),
            new PowerOrSpellFinishedByMeRestoreElderChampion(PowerElderChampion2024));

        // Swift Spells: while the Elder Champion benefits last, a spell that takes an action can be cast as a Bonus Action
        // instead. It is a free Quickened Spell option (the game has no hook to change a casting time otherwise, as the
        // Embodiment of the Law of the Order Domain also does) that only works while Elder Champion is active
        var metamagicSwiftSpells = MetamagicOptionDefinitionBuilder
            .Create(MetamagicOptionDefinitions.MetamagicQuickenedSpell, $"Metamagic{Name}SwiftSpells2024")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetType(MetamagicType.QuickenedSpell)
            .SetCost(MetamagicCostMethod.FixedValue, 0)
            .AddCustomSubFeatures(
                new ValidateMetamagicApplication(
                    (RulesetCharacter rulesetCharacter,
                        RulesetEffectSpell spell,
                        MetamagicOptionDefinition _,
                        ref bool result,
                        ref string failure) =>
                    {
                        if (spell.ActionType == ActionDefinitions.ActionType.Main &&
                            rulesetCharacter.HasConditionOfType(ConditionElderChampion2024Name))
                        {
                            return;
                        }

                        failure = "Failure/&FailureFlagOnlyElderChampion";
                        result = false;
                    }))
            .AddToDB();

        var featureSwiftSpells = FeatureDefinitionBuilder
            .Create($"Feature{Name}SwiftSpells2024")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new CustomBehaviorSwiftSpells(metamagicSwiftSpells))
            .AddToDB();

        // required to get the Metamagic panel to show up
        var sorceryPointsSwiftSpells = FeatureDefinitionAttributeModifierBuilder
            .Create(FeatureDefinitionAttributeModifiers.AttributeModifierSorcererSorceryPointsBase,
                $"AttributeModifier{Name}SwiftSpellsSorceryPoints2024")
            .SetGuiPresentationNoContent(true)
            .SetModifier(
                FeatureDefinitionAttributeModifier.AttributeModifierOperation.ForceIfBetter,
                AttributeDefinitions.SorceryPoints, 1)
            .AddToDB();

        FeatureSetSwiftSpells2024 = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SwiftSpells2024")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                featureSwiftSpells,
                FeatureDefinitionActionAffinitys.ActionAffinitySorcererMetamagicToggle,
                sorceryPointsSwiftSpells)
            .AddToDB();

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite("OathOfAncients", Resources.OathOfAncients, 256))
            .AddFeaturesAtLevel(3,
                autoPreparedSpellsOathAncients,
                powerNaturesWrath,
                powerTurnFaithless)
            .AddFeaturesAtLevel(7, powerAuraWarding)
            .AddFeaturesAtLevel(15, damageAffinityUndyingSentinel)
            .AddFeaturesAtLevel(18, powerAuraWarding18)
            .AddFeaturesAtLevel(20, powerElderChampion)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Paladin;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => FeatureDefinitionSubclassChoices
        .SubclassChoicePaladinSacredOaths;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private sealed class MagicEffectBeforeHitConfirmedOnMeAuraWarding(ConditionDefinition conditionWardingAura)
        : IMagicEffectBeforeHitConfirmedOnMe
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetDefender = defender.RulesetCharacter;

            rulesetDefender.InflictCondition(
                conditionWardingAura.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                conditionWardingAura.Name,
                0,
                0,
                0);

            yield break;
        }
    }

    private sealed class CustomBehaviorElderChampion(
        // ReSharper disable once SuggestBaseTypeForParameterInConstructor
        ConditionDefinition conditionElderChampionAdditionalAttack)
        : ICharacterTurnStartListener, IMagicEffectFinishedByMe
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            locationCharacter.RulesetCharacter.ReceiveHealing(10, true, locationCharacter.Guid);
        }

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionType != ActionDefinitions.ActionType.Main ||
                action is not CharacterActionCastSpell actionCastSpell ||
                actionCastSpell.Countered ||
                actionCastSpell.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionElderChampionAdditionalAttack.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionElderChampionAdditionalAttack.Name,
                0,
                0,
                0);
        }
    }

    private sealed class CustomBehaviorSwiftSpells(MetamagicOptionDefinition metamagic) : ICustomLevelUpLogic
    {
        public void ApplyFeature(RulesetCharacterHero hero, [UsedImplicitly] string tag)
        {
            if (hero.trainedMetamagicOptions.Contains(metamagic))
            {
                return;
            }

            hero.trainedMetamagicOptions.Add(metamagic);
            hero.trainedMetamagicOptions.Sort((x, y) => string.CompareOrdinal(x.Name, y.Name));
        }

        public void RemoveFeature(RulesetCharacterHero hero, [UsedImplicitly] string tag)
        {
            hero.trainedMetamagicOptions.Remove(metamagic);
        }
    }

    private sealed class CustomBehaviorElderChampion2024 : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            locationCharacter.RulesetCharacter.ReceiveHealing(10, true, locationCharacter.Guid);
        }
    }

    private static bool CanRestoreElderChampion(RulesetCharacter character, FeatureDefinitionPower power)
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

    private sealed class PowerOrSpellFinishedByMeRestoreElderChampion(FeatureDefinitionPower power)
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

    // when the damage affinity keeps you at 1 Hit Point, you also regain 3 x your Paladin level Hit Points
    private sealed class UndyingSentinelHealing2024(FeatureDefinitionDamageAffinity affinity)
        : IPhysicalAttackBeforeHitConfirmedOnMe, IMagicEffectBeforeHitConfirmedOnMe,
            IPhysicalAttackFinishedOnMe, IMagicEffectFinishedOnMe
    {
        private readonly string _tag = affinity.Name + "Prevented";

        public IEnumerator OnMagicEffectBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            Subscribe(defender);

            yield break;
        }

        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnMe(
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
            Subscribe(defender);

            yield break;
        }

        public IEnumerator OnMagicEffectFinishedOnMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<GameLocationCharacter> targets)
        {
            Heal(defender);

            yield break;
        }

        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            Heal(defender);

            yield break;
        }

        private void Subscribe(GameLocationCharacter defender)
        {
            var rulesetDefender = defender.RulesetCharacter;

            defender.UsedSpecialFeatures[_tag] = 0;
            rulesetDefender.KnockOutPrevented -= KnockOutPreventedHandler;
            rulesetDefender.KnockOutPrevented += KnockOutPreventedHandler;
        }

        private void KnockOutPreventedHandler(RulesetCharacter rulesetCharacter, BaseDefinition source)
        {
            var character = GameLocationCharacter.GetFromActor(rulesetCharacter);

            if (character == null || source != affinity)
            {
                return;
            }

            character.UsedSpecialFeatures[_tag] = 1;
        }

        private void Heal(GameLocationCharacter defender)
        {
            var rulesetDefender = defender.RulesetCharacter;

            rulesetDefender.KnockOutPrevented -= KnockOutPreventedHandler;

            if (!defender.UsedSpecialFeatures.TryGetValue(_tag, out var value) || value == 0)
            {
                return;
            }

            defender.UsedSpecialFeatures[_tag] = 0;

            var amount = rulesetDefender.GetClassLevel(CharacterClassDefinitions.Paladin) * 3;

            rulesetDefender.ReceiveHealing(amount, true, defender.Guid);
        }
    }
}
