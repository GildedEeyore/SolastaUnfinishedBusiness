using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

// Path of the Elements (2024 tabletop, World of Warcraft), Barbarian subclass.
// The internal name differs from the older homebrew PathOfTheElements, which is a 2014 subclass
[UsedImplicitly]
public sealed class PathOfTheRagingElements : AbstractSubclass
{
    private const string Name = "PathOfTheRagingElements";

    private static readonly (string Option, string DamageType, DieType Die, string Rider, int RiderDie)[] Options =
    [
        ("Icefury", DamageTypeCold, DieType.D8, DamageTypeFire, 10),
        ("LavaBurst", DamageTypeFire, DieType.D4, DamageTypeLightning, 8),
        ("LightningBolt", DamageTypeLightning, DieType.D6, DamageTypeCold, 6)
    ];

    private static readonly Dictionary<string, ConditionDefinition> RiderConditions = [];

    private static ConditionDefinition _conditionFree;
    private static ConditionDefinition _conditionIcefuryWeakened;

    public PathOfTheRagingElements()
    {
        // LEVEL 03

        // Rider conditions: the next time the target takes damage from an attack before the end of your next turn

        foreach (var (option, _, _, rider, riderDie) in Options)
        {
            var condition = ConditionDefinitionBuilder
                .Create($"Condition{Name}{option}Rider")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
                .SetConditionType(ConditionType.Detrimental)
                .SetSpecialDuration(DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn)
                .AddToDB();

            condition.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeRider(condition, rider, riderDie));
            RiderConditions.Add(option, condition);
        }

        _conditionIcefuryWeakened = ConditionDefinitionBuilder
            .Create($"Condition{Name}IcefuryWeakened")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionChilled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionAttackModifierBuilder
                    .Create($"AttackModifier{Name}IcefuryWeakened")
                    .SetGuiPresentationNoContent(true)
                    .SetDamageRollModifier(-1, AttackModifierMethod.SourceConditionAmount)
                    .AddToDB())
            .AddToDB();

        // Raging Elements: free once when the Rage starts, then as a Bonus Action

        _conditionFree = ConditionDefinitionBuilder
            .Create($"Condition{Name}FreeUse")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.NoAttackOrDamagedInTurn)
            .AddToDB();

        var powerFreeUseOnRage = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FreeUseOnRage")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.OnRageStartAutomatic)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionFree))
                    .Build())
            .AddToDB();

        var powerBonus = BuildBundle(false);
        var powerFree = BuildBundle(true);

        var featureSetRagingElements = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RagingElements")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerFreeUseOnRage, powerBonus, powerFree)
            .AddToDB();

        // LEVEL 06

        // Echo of the Elements (Tier 2: Elementalism doesn't exist, Air Blast is the closest cantrip)

        var bonusCantrip = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrip{Name}EchoOfTheElements")
            .SetGuiPresentation(Category.Feature)
            .SetBonusCantrips(SpellsContext.AirBlast)
            .AddToDB();

        var featureSetEcho = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}EchoOfTheElements")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                bonusCantrip,
                BuildEcho(Daylight),
                BuildEcho(GetDefinition<SpellDefinition>("WaterWalk")),
                BuildEcho(WindWall))
            .AddToDB();

        // LEVEL 10

        // Primordial Bond

        var featurePrimordialBond = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PrimordialBond")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(RageHelpers.WhileRaging(
                $"{Name}PrimordialBond",
                DamageAffinityColdResistance,
                DamageAffinityFireResistance,
                DamageAffinityLightningResistance))
            .AddToDB();

        // LEVEL 14

        // Elemental Overload: handled by the Raging Elements options once the barbarian level is 14

        var featureOverload = FeatureDefinitionBuilder
            .Create($"Feature{Name}ElementalOverload")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PathOfTheRagingElements, 256))
            .AddFeaturesAtLevel(3, featureSetRagingElements)
            .AddFeaturesAtLevel(6, featureSetEcho)
            .AddFeaturesAtLevel(10, featurePrimordialBond)
            .AddFeaturesAtLevel(14, featureOverload)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Barbarian;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceBarbarianPrimalPath;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionPower BuildBundle(bool free)
    {
        var suffix = free ? "Free" : string.Empty;
        var activation = free ? ActivationTime.NoCost : ActivationTime.BonusAction;
        var subPowers = new List<FeatureDefinitionPower>();

        foreach (var (option, damageType, die, _, _) in Options)
        {
            var save = option != "Icefury";
            var effect = EffectDescriptionBuilder
                .Create()
                .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique);

            var formBuilder = EffectFormBuilder.Create();

            if (save)
            {
                effect.SetSavingThrowData(false, AttributeDefinitions.Dexterity, true,
                    EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                    AttributeDefinitions.Constitution, 8);
                formBuilder.HasSavingThrow(EffectSavingThrowType.HalfDamage);
            }

            var powerBuilder = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}{option}{suffix}")
                .SetGuiPresentation($"Power{Name}{option}", Category.Feature, Fireball, hidden: true)
                .SetUsesFixed(activation)
                .SetEffectDescription(
                    effect
                        .SetEffectForms(
                            formBuilder.SetDamageForm(damageType, 1, die).Build(),
                            save
                                ? EffectFormBuilder
                                    .Create()
                                    .HasSavingThrow(EffectSavingThrowType.Negates)
                                    .SetConditionForm(RiderConditions[option], ConditionForm.ConditionOperation.Add)
                                    .Build()
                                : EffectFormBuilder
                                    .Create()
                                    .SetConditionForm(RiderConditions[option], ConditionForm.ConditionOperation.Add)
                                    .Build())
                        .SetParticleEffectParameters(Fireball)
                        .Build())
                .AddCustomSubFeatures(
                    ModifyPowerVisibility.Hidden,
                    new ValidatorsValidatePowerUse(c =>
                        c.HasConditionOfTypeOrSubType(ConditionRaging) &&
                        c.HasConditionOfType(_conditionFree.Name) == free),
                    new ModifyEffectDescriptionOption($"Power{Name}{option}{suffix}", die),
                    new PowerOrSpellFinishedByMeOption(option, damageType, die, free))
                ;

            if (!save)
            {
                powerBuilder.SetUseSpellAttack().SetExplicitAbilityScore(AttributeDefinitions.Constitution);
            }

            var power = powerBuilder.AddToDB();

            if (!save)
            {
                power.EffectDescription.rangeType = RangeType.RangeHit;
            }

            subPowers.Add(power);
        }

        var master = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RagingElements{suffix}")
            .SetGuiPresentation($"Power{Name}RagingElements", Category.Feature, Fireball)
            .SetUsesFixed(activation)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c =>
                    c.HasConditionOfTypeOrSubType(ConditionRaging) &&
                    c.HasConditionOfType(_conditionFree.Name) == free))
            .AddToDB();

        PowerBundle.RegisterPowerBundle(master, true, subPowers);

        return master;
    }

    private static FeatureDefinitionPower BuildEcho(SpellDefinition spell)
    {
        var effect = EffectDescriptionBuilder.Create(spell.EffectDescription).Build();

        effect.difficultyClassComputation = EffectDifficultyClassComputation.AbilityScoreAndProficiency;
        effect.savingThrowDifficultyAbility = AttributeDefinitions.Wisdom;

        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Echo{spell.Name}")
            .SetGuiPresentation(spell.GuiPresentation)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.RagePoints)
            .SetEffectDescription(effect)
            .AddToDB();
    }

    // the dice are as many as the Rage Damage bonus. Elemental Overload (14): Icefury also applies on a miss
    private sealed class ModifyEffectDescriptionOption(string powerName, DieType die) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == powerName;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var damageForm = effectDescription.EffectForms.First(x => x.FormType == EffectForm.EffectFormType.Damage)
                .DamageForm;

            damageForm.DiceNumber = RageHelpers.RageDamage(character);
            damageForm.DieType = die;

            return effectDescription;
        }
    }

    private sealed class PowerOrSpellFinishedByMeOption(string option, string damageType, DieType die, bool free)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;
            var level = RageHelpers.BarbarianLevel(rulesetAttacker);

            if (free)
            {
                rulesetAttacker.RemoveAllConditionsOfType(_conditionFree.Name);
            }

            if (level < 14 || Gui.Battle == null)
            {
                yield break;
            }

            foreach (var target in action.ActionParams.TargetCharacters
                         .Where(x => x.RulesetActor is { IsDeadOrDyingOrUnconscious: false })
                         .ToList())
            {
                switch (option)
                {
                    case "Icefury":
                        // Tier 2: the damage of the target is reduced by half of the average of the dice rolled
                        target.RulesetActor.InflictCondition(
                            _conditionIcefuryWeakened.Name,
                            DurationType.Round,
                            1,
                            TurnOccurenceType.EndOfTurn,
                            AttributeDefinitions.TagEffect,
                            rulesetAttacker.Guid,
                            rulesetAttacker.CurrentFaction.Name,
                            1,
                            _conditionIcefuryWeakened.Name,
                            RageHelpers.RageDamage(rulesetAttacker) * 9 / 4,
                            0,
                            0);
                        break;
                    case "LavaBurst":
                        foreach (var burning in Gui.Battle.GetContenders(target, isOppositeSide: false, withinRange: 2)
                                     .Append(target))
                        {
                            if (!burning.IsOppositeSide(attacker.Side))
                            {
                                continue;
                            }

                            burning.RulesetActor.InflictCondition(
                                ConditionDefinitions.ConditionOnFire.Name,
                                DurationType.Round,
                                1,
                                TurnOccurenceType.EndOfTurn,
                                AttributeDefinitions.TagEffect,
                                rulesetAttacker.Guid,
                                rulesetAttacker.CurrentFaction.Name,
                                1,
                                ConditionDefinitions.ConditionOnFire.Name,
                                0,
                                0,
                                0);
                        }

                        break;
                    case "LightningBolt":
                        var arcTarget = Gui.Battle.GetContenders(target, isOppositeSide: false, withinRange: 6)
                            .FirstOrDefault(x => x != attacker && x.IsOppositeSide(attacker.Side));

                        if (arcTarget != null)
                        {
                            // Tier 2: the leap deals half of the damage rolled, as if the save was succeeded
                            var roll = 0;

                            for (var i = 0; i < RageHelpers.RageDamage(rulesetAttacker); i++)
                            {
                                roll += rulesetAttacker.RollDie(die, RollContext.AttackDamageValueRoll, false,
                                    AdvantageType.None, out _, out _);
                            }

                            PsionDisciplines.InflictDamage(attacker, arcTarget, roll / 2, damageType);
                        }

                        break;
                }
            }
        }
    }

    // the next time the marked target takes damage from an attack, it takes the extra rider damage
    private sealed class PhysicalAttackFinishedOnMeRider(ConditionDefinition condition, string damageType, int dieSides)
        : IPhysicalAttackFinishedOnMe
    {
        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetDefender = defender.RulesetActor;

            if (damageAmount <= 0 ||
                !rulesetDefender.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
            {
                yield break;
            }

            var source = EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid);
            var sourceLocation = source == null ? null : GameLocationCharacter.GetFromActor(source);

            rulesetDefender.RemoveCondition(activeCondition);

            if (sourceLocation == null)
            {
                yield break;
            }

            var die = dieSides switch { 10 => DieType.D10, 8 => DieType.D8, _ => DieType.D6 };
            var roll = source.RollDie(die, RollContext.AttackDamageValueRoll, false, AdvantageType.None,
                out _, out _);

            PsionDisciplines.InflictDamage(sourceLocation, defender, roll, damageType);
        }
    }
}
