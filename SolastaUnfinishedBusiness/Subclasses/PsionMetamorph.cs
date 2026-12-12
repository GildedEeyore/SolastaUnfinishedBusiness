using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using UnityEngine.AddressableAssets;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class PsionMetamorph : AbstractSubclass
{
    private const string Name = "PsionMetamorph";

    private const string GrappledConditionName = "ConditionGrappleTarget";

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    private static readonly List<string> MutableFormConditions = [];
    private static readonly List<string> ImprovedMutableFormConditions = [];

    public PsionMetamorph()
    {
        // LEVEL 03

        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(PsionClass.Class)
            .AddPreparedSpellGroup(3, SpellDefinitions.CureWounds, SpellDefinitions.InflictWounds,
                SpellDefinitions.LesserRestoration)
            .AddPreparedSpellGroup(5, SpellDefinitions.Haste)
            .AddPreparedSpellGroup(7, SpellDefinitions.Stoneskin)
            .AddPreparedSpellGroup(9, SpellDefinitions.Contagion, SpellDefinitions.MassCureWounds)
            .AddToDB();

        // Mutable Form

        var conditionMutableForm = BuildMutableFormCondition($"Condition{Name}MutableForm", false);
        var conditionMutableFormFleshWeaver = BuildMutableFormCondition($"Condition{Name}FleshWeaver", true);

        var powerMutableForm = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MutableForm")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionMutableForm", Resources.PsionMutableForm, 128))
            .SetSharedPool(ActivationTime.BonusAction, PsionClass.PowerPsionicEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionMutableForm))
                    .SetParticleEffectParameters(SpellDefinitions.Longstrider)
                    .Build())
            .AddToDB();

        powerMutableForm.AddCustomSubFeatures(new PowerOrSpellFinishedByMeMutableForm(1));

        // Flesh Weaver

        var powerFleshWeaver = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}FleshWeaver")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionFleshWeaver", Resources.PsionFleshWeaver, 128))
            .SetSharedPool(ActivationTime.BonusAction, PsionClass.PowerPsionicEnergyDice, 2)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionMutableFormFleshWeaver))
                    .SetParticleEffectParameters(SpellDefinitions.Longstrider)
                    .Build())
            .AddToDB();

        powerFleshWeaver.AddCustomSubFeatures(new PowerOrSpellFinishedByMeMutableForm(2));

        // Improved Mutable Form (level 10): the duration becomes 10 minutes and you choose one more benefit

        var modifyDuration = new ModifyEffectDescriptionImprovedMutableForm();

        powerMutableForm.AddCustomSubFeatures(modifyDuration);
        powerFleshWeaver.AddCustomSubFeatures(modifyDuration);

        var featureSetImprovedMutableForm = BuildImprovedMutableForm();

        // Life-Bending Weapons (level 14)

        var featureLifeBendingWeapons = FeatureDefinitionBuilder
            .Create($"Feature{Name}LifeBendingWeapons")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureLifeBendingWeapons.AddCustomSubFeatures(new PhysicalAttackFinishedByMeLifeBendingWeapons(featureLifeBendingWeapons));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PsionMetamorph, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, powerMutableForm)
            .AddFeaturesAtLevel(6,
                FeatureDefinitionAttributeModifiers.AttributeModifierFighterExtraAttack, powerFleshWeaver)
            .AddFeaturesAtLevel(10, featureSetImprovedMutableForm)
            .AddFeaturesAtLevel(14, featureLifeBendingWeapons)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => PsionClass.Class;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => PsionClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(
            _autoPreparedSpells, (3, "AlterSelf"), (5, "AuraOfLife"), (7, "Polymorph"));
    }

    private static ConditionDefinition BuildMutableFormCondition(string name, bool fleshWeaver)
    {
        MutableFormConditions.Add(name);

        var condition = ConditionDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(
                fleshWeaver ? $"Condition{Name}FleshWeaver" : $"Condition{Name}MutableForm",
                Category.Condition,
                ConditionDefinitions.ConditionLongstrider)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{name}")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(1)
                    .AddToDB())
            .AddCustomSubFeatures(new ModifyWeaponAttackModeMutableForm())
            .AddToDB();

        if (!fleshWeaver)
        {
            return condition;
        }

        condition.Features.Add(
            FeatureDefinitionAttributeModifierBuilder
                .Create($"AttributeModifier{name}")
                .SetGuiPresentationNoContent(true)
                .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                    AttributeDefinitions.ArmorClass, 2)
                .AddToDB());

        return condition;
    }

    private static AssetReferenceSprite SubPowerSprite(string suffix)
    {
        return suffix switch
        {
            "StonyEpidermis" => Sprites.GetSprite("PsionStonyEpidermis", Resources.PsionStonyEpidermis, 128),
            "SuperiorStride" => Sprites.GetSprite("PsionSuperiorStride", Resources.PsionSuperiorStride, 128),
            _ => Sprites.GetSprite("PsionUnnaturalFlexibility", Resources.PsionUnnaturalFlexibility, 128)
        };
    }

    private static bool CanChooseImprovedBenefit(RulesetCharacter character)
    {
        return character.GetSubclassLevel(PsionClass.Class, Name) >= 10 &&
               character.HasAnyConditionOfType(MutableFormConditions.ToArray()) &&
               !character.HasAnyConditionOfType(ImprovedMutableFormConditions.ToArray());
    }

    private static FeatureDefinitionFeatureSet BuildImprovedMutableForm()
    {
        var powerImproved = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ImprovedMutableForm")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionMutableForm", Resources.PsionMutableForm, 128), hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .AddToDB();

        var subPowers = new List<FeatureDefinitionPower>();

        FeatureDefinitionPower BuildSubPower(string suffix, params FeatureDefinition[] features)
        {
            var condition = ConditionDefinitionBuilder
                .Create($"Condition{Name}{suffix}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
                .SetPossessive()
                .SetFeatures(features)
                .AddToDB();

            ImprovedMutableFormConditions.Add(condition.Name);

            var subPower = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}{suffix}")
                .SetGuiPresentation(Category.Feature, SubPowerSprite(suffix), hidden: true)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 10)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                        .Build())
                .AddCustomSubFeatures(
                    ModifyPowerVisibility.Hidden,
                    new ValidatorsValidatePowerUse(CanChooseImprovedBenefit))
                .AddToDB();

            subPowers.Add(subPower);

            return subPower;
        }

        // Stony Epidermis: advantage on concentration saves and resistance to one chosen damage type
        var damageTypes = new[]
        {
            DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeLightning,
            DamageTypePiercing, DamageTypePoison, DamageTypeSlashing, DamageTypeThunder
        };

        var resistanceConditions = new Dictionary<string, ConditionDefinition>();

        foreach (var damageType in damageTypes)
        {
            var resistanceCondition = ConditionDefinitionBuilder
                .Create($"Condition{Name}StonyEpidermis{damageType}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
                .SetPossessive()
                .SetFeatures(
                    FeatureDefinitionDamageAffinityBuilder
                        .Create($"DamageAffinity{Name}StonyEpidermis{damageType}")
                        .SetGuiPresentationNoContent(true)
                        .SetDamageAffinityType(DamageAffinityType.Resistance)
                        .SetDamageType(damageType)
                        .AddToDB())
                .AddToDB();

            resistanceConditions.Add(damageType, resistanceCondition);
        }

        var subPowerStony = BuildSubPower(
            "StonyEpidermis",
            FeatureDefinitionMagicAffinityBuilder
                .Create($"MagicAffinity{Name}StonyEpidermis")
                .SetGuiPresentationNoContent(true)
                .SetConcentrationModifiers(ConcentrationAffinity.Advantage)
                .AddToDB());

        subPowerStony.AddCustomSubFeatures(new PowerOrSpellFinishedByMeStonyEpidermis(resistanceConditions));

        // Superior Stride: Dash as a bonus action and a Climb Speed while not wearing armor
        var subPowerStride = BuildSubPower(
            "SuperiorStride",
            FeatureDefinitionActionAffinityBuilder
                .Create($"ActionAffinity{Name}SuperiorStride")
                .SetGuiPresentationNoContent(true)
                .SetAuthorizedActions(ActionDefinitions.Id.DashBonus)
                .AddToDB(),
            GetDefinition<FeatureDefinitionMoveMode>("MoveModeClimb6"));

        subPowerStride.AddCustomSubFeatures(new ValidatorsValidatePowerUse(
            c => CanChooseImprovedBenefit(c) && ValidatorsCharacter.HasNoArmor(c)));

        // Unnatural Flexibility: +1 AC and spending 5 feet of movement to end the Grappled condition
        var powerSlipFree = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}UnnaturalFlexibilitySlipFree")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionUnnaturalFlexibility", Resources.PsionUnnaturalFlexibility, 128))
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c =>
                    c.HasConditionOfType(GrappledConditionName) &&
                    ValidatorsCharacter.HasTacticalMovesAvailable(c)),
                new PowerOrSpellFinishedByMeSlipFree())
            .AddToDB();

        BuildSubPower(
            "UnnaturalFlexibility",
            FeatureDefinitionAttributeModifierBuilder
                .Create($"AttributeModifier{Name}UnnaturalFlexibility")
                .SetGuiPresentationNoContent(true)
                .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                    AttributeDefinitions.ArmorClass, 1)
                .AddToDB(),
            powerSlipFree);

        PowerBundle.RegisterPowerBundle(powerImproved, true, subPowers);

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ImprovedMutableForm")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerImproved)
            .AddToDB();
    }

    // you are prompted to choose the damage type you gain resistance to
    private sealed class PowerOrSpellFinishedByMeStonyEpidermis(
        Dictionary<string, ConditionDefinition> resistanceConditions) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;
            var types = resistanceConditions.Keys.ToList();
            var options = types
                .Select(x => (Gui.Localize($"Tooltip/&Tag{x}Title"), true))
                .ToList();
            var choice = 0;

            yield return actingCharacter.MyReactToSelectOption(
                actingCharacter,
                "PsionicDiscipline",
                Gui.Localize("Reaction/&CustomReactionPsionicDisciplineStonyEpidermisDescription"),
                options,
                option => choice = option);

            var condition = resistanceConditions[types[choice]];

            rulesetCharacter.AddConditionOfCategory(
                AttributeDefinitions.TagEffect,
                RulesetCondition.CreateActiveCondition(
                    rulesetCharacter.Guid,
                    condition,
                    DurationType.Minute,
                    10,
                    TurnOccurenceType.EndOfTurn,
                    rulesetCharacter.Guid,
                    rulesetCharacter.CurrentFaction.Name));
        }
    }

    // spend 5 feet of movement to end the Grappled condition
    private sealed class PowerOrSpellFinishedByMeSlipFree : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;

            if (rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, GrappledConditionName, out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
                actingCharacter.UsedTacticalMoves += 1;
                actingCharacter.UsedTacticalMovesChanged?.Invoke(actingCharacter);
            }

            yield break;
        }
    }

    // the duration of Mutable Form becomes 10 minutes
    private sealed class ModifyEffectDescriptionImprovedMutableForm : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return character.GetSubclassLevel(PsionClass.Class, Name) >= 10;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.durationParameter = 10;

            return effectDescription;
        }
    }

    // roll one Psionic Energy Die (not expended) and deal that much extra Necrotic damage with a weapon hit
    private sealed class PhysicalAttackFinishedByMeLifeBendingWeapons(FeatureDefinition feature)
        : IPhysicalAttackFinishedByMe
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

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode == null ||
                rulesetAttacker.GetSubclassLevel(PsionClass.Class, Name) < 14 ||
                !rulesetAttacker.HasAnyConditionOfType(MutableFormConditions.ToArray()) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var roll = PsionClass.RollPsionicDice(rulesetAttacker, 1, feature.GuiPresentation.Title);

            PsionDisciplines.InflictDamage(attacker, defender, roll, DamageTypeNecrotic);
        }
    }

    // you roll the expended dice and gain Temporary Hit Points equal to the total plus your Intelligence modifier
    private sealed class PowerOrSpellFinishedByMeMutableForm(int dice) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var roll = PsionClass.RollPsionicDice(rulesetCharacter, dice, baseDefinition.GuiPresentation.Title);

            rulesetCharacter.ReceiveTemporaryHitPoints(
                System.Math.Max(1, roll + PsionClass.GetIntModifier(rulesetCharacter)),
                DurationType.Minute, 1, TurnOccurenceType.EndOfTurn, rulesetCharacter.Guid);

            yield break;
        }
    }

    // your reach increases by 5 feet
    private sealed class ModifyWeaponAttackModeMutableForm : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode.Reach)
            {
                attackMode.reachRange += 1;
            }
        }
    }
}
