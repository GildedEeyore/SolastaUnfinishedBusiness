using System.Collections;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class PsionMetamorph : AbstractSubclass
{
    private const string Name = "PsionMetamorph";

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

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
            .SetGuiPresentation(Category.Feature)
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
            .SetGuiPresentation(Category.Feature)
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

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WizardTransmuter, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, powerMutableForm)
            .AddFeaturesAtLevel(6,
                FeatureDefinitionAttributeModifiers.AttributeModifierFighterExtraAttack, powerFleshWeaver)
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
