using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Oath of the Holy (2024 homebrew), Paladin subclass
[UsedImplicitly]
public sealed class OathOfTheHoly : AbstractSubclass
{
    internal const string Name = "OathOfTheHoly";

    private static ConditionDefinition _conditionBeaconOfLight;
    private static FeatureDefinition _featureLightbringersAura;
    private static FeatureDefinition _featureInfusionOfLight;

    // per-cast bookkeeping so an area spell only counts each radiant damage form once
    private static RulesetEffect _infusionEffect;
    private static readonly HashSet<DamageForm> InfusionCountedForms = [];

    public OathOfTheHoly()
    {
        // LEVEL 3

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&OathOfTheHolyTitle", "Feature/&DomainSpellsDescription")
            .SetAutoTag("Oath")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, CureWounds, HealingWord),
                BuildSpellGroup(5, LesserRestoration, PrayerOfHealing),
                BuildSpellGroup(9, DispelMagic, MassHealingWord),
                BuildSpellGroup(13, SpellsContext.AuraOfVitality, DeathWard),
                BuildSpellGroup(17, GreaterRestoration, MassCureWounds))
            .SetSpellcastingClass(CharacterClassDefinitions.Paladin)
            .AddToDB();

        _conditionBeaconOfLight = ConditionDefinitionBuilder
            .Create($"Condition{Name}BeaconOfLight")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .AddToDB();

        var powerBeaconOfLight = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeaconOfLight")
            .SetGuiPresentation(Category.Feature, BeaconOfHope)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionBeaconOfLight))
                    .SetParticleEffectParameters(BeaconOfHope)
                    .Build())
            .AddToDB();

        // LEVEL 7

        _featureLightbringersAura = FeatureDefinitionBuilder
            .Create($"Feature{Name}LightbringersAura")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 15

        _featureInfusionOfLight = FeatureDefinitionBuilder
            .Create($"Feature{Name}InfusionOfLight")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 20

        var conditionHolyDeliverance = ConditionDefinitionBuilder
            .Create($"Condition{Name}HolyDeliverance")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .AddCustomSubFeatures(new CharacterTurnStartListenerHolyDeliverance())
            .AddToDB();

        // the vanilla Daylight spell has no light source form as it uses a proxy, so borrow Faerie Fire's one
        var lightSourceForm = FaerieFire.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

        var powerHolyDeliverance = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyDeliverance")
            .SetGuiPresentation(Category.Feature, Daylight)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionHolyDeliverance),
                        EffectFormBuilder
                            .Create()
                            .SetLightSourceForm(
                                LightSourceType.Sun, 6, 6,
                                lightSourceForm.color,
                                lightSourceForm.graphicsPrefabReference)
                            .Build())
                    .SetParticleEffectParameters(Daylight)
                    .Build())
            .AddToDB();

        var powerHolyDeliveranceRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyDeliveranceRestore")
            .SetGuiPresentation(Category.Feature, Daylight)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerHolyDeliveranceRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreHolyDeliverance(c, powerHolyDeliverance)),
            new PowerOrSpellFinishedByMeRestoreHolyDeliverance(powerHolyDeliverance));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.OathOfTheHoly, 256))
            .AddFeaturesAtLevel(3, autoPreparedSpells, powerBeaconOfLight)
            .AddFeaturesAtLevel(7, _featureLightbringersAura)
            .AddFeaturesAtLevel(15, _featureInfusionOfLight)
            .AddFeaturesAtLevel(20, powerHolyDeliverance, powerHolyDeliveranceRestore)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Paladin;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => FeatureDefinitionSubclassChoices
        .SubclassChoicePaladinSacredOaths;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static bool IsSpellOrLayOnHands(RulesetEffect rulesetEffect)
    {
        return rulesetEffect is RulesetEffectSpell ||
               (rulesetEffect is RulesetEffectPower power &&
                power.PowerDefinition.Name.Contains("LayOnHands"));
    }

    private static bool IsBloodied(RulesetCharacter character, int hitPoints)
    {
        return hitPoints > 0 && hitPoints <= character.TryGetAttributeValue(AttributeDefinitions.HitPoints) / 2;
    }

    private static bool IsInAura(RulesetCharacter paladin, RulesetCharacter target)
    {
        return target == paladin ||
               target.ConditionsByCategory
                   .SelectMany(x => x.Value)
                   .Any(x => x.SourceGuid == paladin.Guid &&
                             x.ConditionDefinition.Name.StartsWith("ConditionAuraOfProtection"));
    }

    //
    // Beacon of Light and Lightbringer's Aura
    // called on RulesetImplementationManager.ApplyHealingForm
    //

    internal static void AfterApplyHealingForm(
        RulesetImplementationDefinitions.ApplyFormsParams formsParams, int hitPointsBefore)
    {
        if (!_featureLightbringersAura ||
            formsParams.sourceCharacter is not RulesetCharacter paladin ||
            formsParams.targetCharacter is not RulesetCharacter target ||
            !IsSpellOrLayOnHands(formsParams.activeEffect))
        {
            return;
        }

        var healed = target.CurrentHitPoints - hitPointsBefore;

        if (healed <= 0)
        {
            return;
        }

        // Lightbringer's Aura: extra 1d6 to a Bloodied creature in the aura
        if (paladin.HasAnyFeature(_featureLightbringersAura) &&
            IsBloodied(target, hitPointsBefore) &&
            IsInAura(paladin, target))
        {
            var extra = paladin.RollDie(DieType.D6, RollContext.HealValueRoll, false, AdvantageType.None,
                out _, out _);

            target.ReceiveHealing(extra, true, paladin.Guid);
        }

        // Beacon of Light: the marked ally regains half as much
        if (healed / 2 <= 0)
        {
            return;
        }

        foreach (var ally in Gui.Battle?.AllContenders.Select(x => x.RulesetCharacter) ??
                             GetPartyAndGuests())
        {
            if (ally == null ||
                ally == target ||
                ally.IsDeadOrDyingOrUnconscious ||
                !ally.ConditionsByCategory
                    .SelectMany(x => x.Value)
                    .Any(x => x.ConditionDefinition == _conditionBeaconOfLight && x.SourceGuid == paladin.Guid))
            {
                continue;
            }

            ally.ReceiveHealing(healed / 2, true, paladin.Guid);
        }
    }

    private static IEnumerable<RulesetCharacter> GetPartyAndGuests()
    {
        var gameLocationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();

        return gameLocationCharacterService == null
            ? []
            : gameLocationCharacterService.PartyCharacters
                .Concat(gameLocationCharacterService.GuestCharacters)
                .Select(x => x.RulesetCharacter);
    }

    //
    // Infusion of Light
    // called on RulesetImplementationManager.ApplyDamageForm after the damage is rolled
    //

    internal static void HandleInfusionOfLight(
        RulesetCharacter caster,
        DamageForm damageForm,
        RulesetImplementationDefinitions.ApplyFormsParams formsParams,
        int damage)
    {
        if (!_featureInfusionOfLight ||
            damage <= 0 ||
            damageForm.DamageType != DamageTypeRadiant ||
            formsParams.activeEffect is not RulesetEffectSpell ||
            !caster.HasAnyFeature(_featureInfusionOfLight) ||
            caster.UsedHealingPool <= 0)
        {
            return;
        }

        if (_infusionEffect != formsParams.activeEffect)
        {
            _infusionEffect = formsParams.activeEffect;
            InfusionCountedForms.Clear();
        }

        if (!InfusionCountedForms.Add(damageForm))
        {
            return;
        }

        caster.usedHealingPool = Math.Max(0, caster.UsedHealingPool - damage);
    }

    //
    // Holy Deliverance
    //

    private static bool CanRestoreHolyDeliverance(RulesetCharacter character, FeatureDefinitionPower power)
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

    private sealed class PowerOrSpellFinishedByMeRestoreHolyDeliverance(FeatureDefinitionPower power)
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

    private sealed class CharacterTurnStartListenerHolyDeliverance : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !IsBloodied(rulesetCharacter, rulesetCharacter.CurrentHitPoints))
            {
                return;
            }

            var rulesetCondition = rulesetCharacter.ConditionsByCategory
                .SelectMany(x => x.Value)
                .FirstOrDefault(x => x.ConditionDefinition.Name == $"Condition{Name}HolyDeliverance");

            if (rulesetCondition == null)
            {
                return;
            }

            var paladin = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);

            // the feature heals allies; the paladin is not healed by their own aura
            if (paladin == null || paladin == rulesetCharacter)
            {
                return;
            }

            var chaMod = AttributeDefinitions.ComputeAbilityScoreModifier(
                paladin.TryGetAttributeValue(AttributeDefinitions.Charisma));
            var pb = paladin.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            rulesetCharacter.ReceiveHealing(Math.Max(0, chaMod + pb), true, paladin.Guid);
        }
    }
}
