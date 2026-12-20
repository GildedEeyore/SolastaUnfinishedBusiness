using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Artificer (Inventor) subclass features: Armorer, Artillerist and Battle Smith
internal static class SubclassEditionInventor
{
    private static readonly Dictionary<BaseDefinition, string> OriginalDescriptions = [];

    // the description keys of the 2024 text are named <definition name>2024Description
    internal static void SwapDescription(BaseDefinition definition, bool is2024)
    {
        if (!definition)
        {
            return;
        }

        OriginalDescriptions.TryAdd(definition, definition.GuiPresentation.Description);

        definition.GuiPresentation.description = is2024
            ? $"Feature/&{definition.Name}2024Description"
            : OriginalDescriptions[definition];
    }

    private static readonly Dictionary<BaseDefinition, string> OriginalTitles = [];

    // the title keys of the 2024 name are named <definition name>2024Title
    internal static void SwapTitle(BaseDefinition definition, bool is2024)
    {
        if (!definition)
        {
            return;
        }

        OriginalTitles.TryAdd(definition, definition.GuiPresentation.Title);

        definition.GuiPresentation.title = is2024
            ? $"{(definition is ConditionDefinition ? "Condition" : "Feature")}/&{definition.Name}2024Title"
            : OriginalTitles[definition];
    }

    internal static T Find<T>(string name) where T : BaseDefinition
    {
        // some definition types (e.g. FeatureDefinitionPowerUseModifier) have no database of their own
        var database = DatabaseRepository.GetDatabase<T>();

        if (database != null && database.TryGetElement(name, out var definition))
        {
            return definition;
        }

        if (typeof(FeatureDefinition).IsAssignableFrom(typeof(T)) &&
            DatabaseRepository.GetDatabase<FeatureDefinition>().TryGetElement(name, out var feature) &&
            feature is T typed)
        {
            return typed;
        }

        Main.Error($"SubclassEditionInventor: {typeof(T).Name} {name} not found.");

        return null;
    }

    //
    // Armorer
    //

    internal static bool IsBloodied(RulesetCharacter character)
    {
        return character.CurrentHitPoints * 2 <= character.TryGetAttributeValue(AttributeDefinitions.HitPoints);
    }

    // level 15: Infiltrator glimmer only (the 2014 advantage and extra lightning damage are gone) and Powered Flight
    internal static FeatureDefinition BuildPerfectedArmor(Func<RulesetCharacter, bool> inInfiltratorMode)
    {
        var glimmer = FeatureDefinitionPowerBuilder
            .Create(Find<FeatureDefinitionPower>("PowerInventorArmorerPerfectedArmorInfiltrator"),
                "PowerInventorArmorerPerfectedArmorInfiltrator2024")
            .AddToDB();

        glimmer.EffectDescription.EffectForms.RemoveAll(x =>
            x.FormType == EffectForm.EffectFormType.Condition &&
            x.ConditionForm.ConditionDefinition.Name == "ConditionInventorArmorerInfiltratorDamage");

        var flight = FeatureDefinitionPowerBuilder
            .Create("PowerInventorArmorerPoweredFlight")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Fly)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitionBuilder
                                .Create("ConditionInventorArmorerPoweredFlight")
                                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
                                .SetPossessive()
                                .SetFeatures(FeatureDefinitionMoveModes.MoveModeFly12)
                                .AddToDB()))
                    .Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ValidatorsValidatePowerUse(c => inInfiltratorMode(c)))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetInventorArmorerPerfectedArmor2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(glimmer, flight, SubclassEditionArmorer.BuildGuardianPull())
            .AddToDB();
    }

    //
    // Artillerist: Firepower is +1d8 at level 9 only (no further increase at level 15), Arcane Firearm stays 1d8
    // and Detonate deals 3d10 Force damage
    //

    private static readonly Dictionary<DiceByRank, int> OriginalDice = [];
    private static readonly Dictionary<EffectForm, DieType> OriginalDie = [];

    internal static void ApplyArtilleristNumbers(bool is2024)
    {
        // Arcane Firearm: 1d8, not 2d8 at level 15
        var firearm = Find<FeatureDefinitionAdditionalDamage>("AdditionalDamageInnovationArtilleristArcaneFirearm");

        if (firearm)
        {
            foreach (var rank in firearm.DiceByRankTable)
            {
                OriginalDice.TryAdd(rank, rank.diceNumber);
                rank.diceNumber = is2024 ? 1 : OriginalDice[rank];
            }
        }

        // cannon damage: no extra die at level 15
        foreach (var name in new[] { "PowerInnovationArtilleristFlamethrower", "PowerInnovationArtilleristForceBallista" })
        {
            var power = Find<FeatureDefinitionPower>(name);

            if (!power)
            {
                continue;
            }

            foreach (var form in power.EffectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Damage))
            {
                foreach (var rank in form.DiceByLevelTable)
                {
                    OriginalDice.TryAdd(rank, rank.diceNumber);
                }

                var level14 = form.DiceByLevelTable.FirstOrDefault(x => x.rank == 14);

                foreach (var rank in form.DiceByLevelTable)
                {
                    rank.diceNumber = is2024 && rank.rank >= 15 && level14 != null
                        ? OriginalDice[level14]
                        : OriginalDice[rank];
                }
            }
        }

        // Detonate: 3d10
        foreach (var name in new[]
                 {
                     "PowerInnovationArtilleristEldritchCannonDetonateSelf",
                     "PowerInnovationArtilleristEldritchCannonDetonateCannon"
                 })
        {
            var power = Find<FeatureDefinitionPower>(name);

            if (!power)
            {
                continue;
            }

            foreach (var form in power.EffectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Damage))
            {
                OriginalDie.TryAdd(form, form.DamageForm.dieType);
                form.DamageForm.dieType = is2024 ? DieType.D10 : OriginalDie[form];
            }
        }
    }

    //
    // Battle Smith: Steel Defender Armor Class is 12 + your Intelligence modifier and Improved Deflection makes the
    // attacker take 1d4 + your Intelligence modifier Force damage whenever the defender uses Deflect Attack
    //

    internal static (ConditionDefinition, ConditionDefinition) BuildRendDamage()
    {
        var intelligenceDamage = Find<FeatureDefinitionAttackModifier>(
            "AttackModifierInnovationWeaponSummonSteelDefenderDamage");

        var flatDamage = FeatureDefinitionAttackModifierBuilder
            .Create("AttackModifierInnovationWeaponSteelDefenderRend2024")
            .SetGuiPresentationNoContent(true)
            .SetDamageRollModifier(2)
            .AddToDB();

        return (
            ConditionDefinitionBuilder
                .Create("ConditionInnovationWeaponSteelDefenderRendIntelligence2024")
                .SetGuiPresentationNoContent(true)
                .SetSilent(Silent.WhenAddedOrRemoved)
                .SetAmountOrigin(ExtraOriginOfAmount.SourceAbilityBonus, AttributeDefinitions.Intelligence)
                .SetFeatures(intelligenceDamage)
                .AddToDB(),
            ConditionDefinitionBuilder
                .Create("ConditionInnovationWeaponSteelDefenderRendFlat2024")
                .SetGuiPresentationNoContent(true)
                .SetSilent(Silent.WhenAddedOrRemoved)
                .SetFeatures(flatDamage)
                .AddToDB());
    }

    internal static ConditionDefinition BuildSteelDefenderArmorClass()
    {
        var armorClassFromIntelligence = FeatureDefinitionAttributeModifierBuilder
            .Create("AttributeModifierInnovationWeaponSteelDefenderArmorClassIntelligence")
            .SetGuiPresentationNoContent(true)
            .SetAddConditionAmount(AttributeDefinitions.ArmorClass)
            .AddToDB();

        // the monster has natural armor 15
        var armorClassBase = FeatureDefinitionAttributeModifierBuilder
            .Create("AttributeModifierInnovationWeaponSteelDefenderArmorClassBase")
            .SetGuiPresentationNoContent(true)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, -3)
            .AddToDB();

        return ConditionDefinitionBuilder
            .Create("ConditionInnovationWeaponSteelDefenderArmorClass2024")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetAmountOrigin(ExtraOriginOfAmount.SourceAbilityBonus, AttributeDefinitions.Intelligence)
            .SetFeatures(armorClassFromIntelligence, armorClassBase)
            .AddToDB();
    }

    internal static ConditionDefinition BuildImprovedDeflection()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerInnovationWeaponImprovedDeflectionStrike")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.ShockingGrasp)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 2, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 1, DieType.D4)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(new ModifyEffectDescriptionImprovedDeflection())
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create("FeatureInnovationWeaponImprovedDeflection")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        feature.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeOrAllyImprovedDeflection(power));

        return ConditionDefinitionBuilder
            .Create("ConditionInnovationWeaponImprovedDeflection2024")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(feature)
            .AddToDB();
    }

    internal static FeatureDefinition BuildImprovedDefender()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureInnovationWeaponImprovedDefender2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();
    }

    private sealed class PhysicalAttackFinishedOnMeOrAllyImprovedDeflection(FeatureDefinitionPower power)
        : IPhysicalAttackFinishedOnMeOrAlly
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
            if (!SubclassEditionContext.Uses2024 ||
                helper == defender ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                helper.RulesetCharacter.GetMySummoner()?.RulesetCharacter is not { } summoner ||
                summoner.GetClassLevel(InventorClass.Class) < 15)
            {
                yield break;
            }

            // only when the defender actually used Deflect Attack: it adds a Disadvantage trend named after it
            var usedDeflect = action.ActionParams.ActionModifiers
                .Any(x => x.AttackAdvantageTrends.Any(t =>
                    t.value < 0 && t.sourceName != null && t.sourceName.Contains("Protection")));

            if (!usedDeflect)
            {
                yield break;
            }

            helper.MyExecuteActionPowerNoCost(PowerProvider.Get(power, helper.RulesetCharacter), attacker);
        }
    }

    // adds the Intelligence modifier of the summoner to the damage
    internal sealed class ModifyEffectDescriptionImprovedDeflection : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == "PowerInnovationWeaponImprovedDeflectionStrike";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var summoner = character.GetMySummoner()?.RulesetCharacter;

            if (summoner == null)
            {
                return effectDescription;
            }

            var bonus = AttributeDefinitions.ComputeAbilityScoreModifier(
                summoner.TryGetAttributeValue(AttributeDefinitions.Intelligence));

            foreach (var form in effectDescription.EffectForms.Where(x => x.FormType == EffectForm.EffectFormType.Damage))
            {
                form.DamageForm.bonusDamage = bonus;
            }

            return effectDescription;
        }
    }
}
