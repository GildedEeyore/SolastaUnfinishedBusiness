using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

// Warrior of the Elements (2024 Player's Handbook), Monk subclass
//
// Deviations: Elementalism is not in the game, so Manipulate Elements grants Sparkle (Wisdom). Elemental Attunement can
// be started at any time on your turn (not only at its start) and is not dropped when Incapacitated. Elemental
// Strikes' forced movement is two optional rider powers (push or pull 10 feet) offered after a hit. The Destructive
// Stride damage is dealt to creatures within 5 feet of where each move ends, once per creature per turn.
// Swim and Fly Speeds use a 30 foot base.
[UsedImplicitly]
public sealed class WayOfTheElements : AbstractSubclass
{
    internal const string Name = "WayOfTheElements";

    private const string StrideMarker = "ElementalStride";

    private static readonly string[] DamageTypes =
        [DamageTypeAcid, DamageTypeCold, DamageTypeFire, DamageTypeLightning, DamageTypeThunder];

    private static ConditionDefinition[] _conditionsStrikeType;
    private static ConditionDefinition[] _conditionsResistance;
    private static ConditionDefinition _conditionStride;

    public WayOfTheElements()
    {
        // LEVEL 03

        // Elemental Attunement

        var featureAttunement = FeatureDefinitionBuilder
            .Create($"Feature{Name}ElementalAttunementEffects")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeElementalStrikes())
            .AddToDB();

        var additionalDamageEmpoweredStrikes = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}EmpoweredStrikes")
            .SetGuiPresentation($"FeatureSet{Name}ElementalEpitome", Category.Feature)
            .SetNotificationTag("EmpoweredStrikes")
            .SetRequiredProperty(RestrictedContextRequiredProperty.Unarmed)
            .SetDamageValueDetermination(AdditionalDamageValueDetermination.SameAsBaseWeaponDie)
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .AddToDB();

        var conditionAttunement = BuildAttunementCondition("", featureAttunement);
        var swim = BuildSwim($"MoveMode{Name}StrideOfTheElementsSwim");
        var conditionAttunement11 = BuildAttunementCondition(
            "11", featureAttunement,
            FeatureDefinitionMoveModes.MoveModeFly6,
            swim);
        var conditionAttunement17 = BuildAttunementCondition(
            "17", featureAttunement,
            FeatureDefinitionMoveModes.MoveModeFly6,
            swim,
            additionalDamageEmpoweredStrikes);

        var attunementNames = new[]
        {
            conditionAttunement.Name, conditionAttunement11.Name, conditionAttunement17.Name
        };

        var powerAttunement = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalAttunement")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStepOfTheWindDash)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.KiPoints, 1, 1)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionAttunement))
                    .SetParticleEffectParameters(SpellDefinitions.ProtectionFromEnergyFire)
                    .Build())
            .AddToDB();

        powerAttunement.AddCustomSubFeatures(
            new ModifyEffectDescriptionAttunement(
                powerAttunement, conditionAttunement, conditionAttunement11, conditionAttunement17),
            new ValidatorsValidatePowerUse(c => !ValidatorsCharacter.HasAnyOfConditions(attunementNames)(c)));

        // Elemental Strikes: damage type

        _conditionsStrikeType = BuildChoiceConditions("Strike", "ElementalStrikes");

        var strikeTypePowers = DamageTypes
            .Select((type, index) => BuildChoicePower(
                "Strike", type, _conditionsStrikeType, index, attunementNames,
                Category.Feature))
            .ToArray();

        var powerStrikeTypes = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalStrikes")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerStrikeTypes, false, strikeTypePowers);

        // Elemental Strikes: Strength save to move the target

        var powerPush = BuildMovePower("Push", MotionForm.MotionType.PushFromOrigin, attunementNames);
        var powerPull = BuildMovePower("Pull", MotionForm.MotionType.DragToOrigin, attunementNames);

        var featureSetAttunement = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ElementalAttunement")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(powerAttunement, powerStrikeTypes, powerPush, powerPull)
            .AddFeatureSet(strikeTypePowers.Cast<FeatureDefinition>().ToArray())
            .AddToDB();

        // Manipulate Elements: Elementalism is not in the game, Sparkle stands in

        var castSpellManipulateElements = FeatureDefinitionCastSpellBuilder
            .Create($"CastSpell{Name}ManipulateElements")
            .SetGuiPresentation($"FeatureSet{Name}ManipulateElements", Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Subclass)
            .SetSpellCastingAbility(AttributeDefinitions.Wisdom)
            .SetSpellKnowledge(SpellKnowledge.FixedList)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetSlotsPerLevel(SharedSpellsContext.RaceEmptyCastingSlots)
            .SetReplacedSpells(1, 0)
            .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
            .SetSpellList(
                SpellListDefinitionBuilder
                    .Create($"SpellList{Name}ManipulateElements")
                    .SetGuiPresentationNoContent(true)
                    .ClearSpells()
                    .SetSpellsAtLevel(0, SpellDefinitions.Sparkle)
                    .FinalizeSpells(true, 0)
                    .AddToDB())
            .AddToDB();

        var featureSetManipulateElements = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ManipulateElements")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(castSpellManipulateElements)
            .AddToDB();

        // LEVEL 06

        // Elemental Burst

        var burstPowers = DamageTypes.Select(BuildBurst).ToArray();

        var powerBurst = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalBurst")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Fireball)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.KiPoints, 2, 2)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerBurst, false, burstPowers);

        var featureSetBurst = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ElementalBurst")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(powerBurst)
            .AddFeatureSet(burstPowers.Cast<FeatureDefinition>().ToArray())
            .AddToDB();

        // LEVEL 11

        // Stride of the Elements (Fly and Swim Speeds are part of Elemental Attunement at level 11)

        var featureStride = FeatureDefinitionBuilder
            .Create($"Feature{Name}StrideOfTheElements")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 17

        // Elemental Epitome

        _conditionsResistance = BuildChoiceConditions("Resistance", "ElementalEpitome");

        var resistances = new[]
        {
            FeatureDefinitionDamageAffinitys.DamageAffinityAcidResistance,
            FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
            FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
            FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
            FeatureDefinitionDamageAffinitys.DamageAffinityThunderResistance
        };

        for (var i = 0; i < _conditionsResistance.Length; i++)
        {
            _conditionsResistance[i].Features.Add(resistances[i]);
        }

        var resistancePowers = DamageTypes
            .Select((type, index) => BuildChoicePower(
                "Resistance", type, _conditionsResistance, index, attunementNames, Category.Feature))
            .ToArray();

        var powerResistance = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalEpitomeResistance")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStepOfTheWindDash)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerResistance, false, resistancePowers);

        // Destructive Stride

        _conditionStride = ConditionDefinitionBuilder
            .Create($"Condition{Name}DestructiveStride")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}DestructiveStride")
                    .SetGuiPresentation($"Condition{Name}DestructiveStride", Category.Condition, Gui.NoLocalization)
                    .SetBaseSpeedAdditiveModifier(4)
                    .AddToDB(),
                FeatureDefinitionBuilder
                    .Create($"Feature{Name}DestructiveStrideDamage")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new ActionFinishedByMeDestructiveStride())
                    .AddToDB())
            .AddToDB();

        var featureDestructiveStride = FeatureDefinitionBuilder
            .Create($"Feature{Name}DestructiveStride")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeStepOfTheWind(attunementNames[2]))
            .AddToDB();

        var featureSetEpitome = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ElementalEpitome")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(powerResistance, featureDestructiveStride)
            .AddFeatureSet(resistancePowers.Cast<FeatureDefinition>().ToArray())
            .AddToDB();

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WayOfTheElements, 256))
            .AddFeaturesAtLevel(3, featureSetAttunement, featureSetManipulateElements)
            .AddFeaturesAtLevel(6, featureSetBurst)
            .AddFeaturesAtLevel(11, featureStride)
            .AddFeaturesAtLevel(17, featureSetEpitome)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Monk;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceMonkMonasticTraditions;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionMoveMode BuildSwim(string name)
    {
        return FeatureDefinitionMoveModeBuilder
            .Create(name)
            .SetGuiPresentationNoContent(true)
            .SetMode(MoveMode.Swim, 6)
            .AddToDB();
    }

    private static ConditionDefinition BuildAttunementCondition(
        string suffix, params FeatureDefinition[] features)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Name}ElementalAttunement{suffix}")
            .SetGuiPresentation($"Power{Name}ElementalAttunement", Category.Feature,
                ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(features)
            .AddToDB();

        condition.GuiPresentation.description = Gui.EmptyContent;

        return condition;
    }

    // one condition per damage type, each one cancels the others
    // "DamageAcid" -> "Acid": the text keys are named after the damage type only
    private static string Short(string damageType)
    {
        return damageType.Replace("Damage", string.Empty);
    }

    private static ConditionDefinition[] BuildChoiceConditions(string kind, string titleSource)
    {
        var conditions = DamageTypes
            .Select(type => ConditionDefinitionBuilder
                .Create($"Condition{Name}{kind}{Short(type)}")
                .SetGuiPresentation($"Condition{Name}{kind}{Short(type)}", Category.Condition,
                    ConditionDefinitions.ConditionBlessed)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .AddToDB())
            .ToArray();

        foreach (var condition in conditions)
        {
            condition.cancellingConditions.AddRange(conditions.Where(x => x != condition));
        }

        _ = titleSource;

        return conditions;
    }

    private static FeatureDefinitionPower BuildChoicePower(
        string kind,
        string damageType,
        ConditionDefinition[] conditions,
        int index,
        string[] attunementNames,
        Category category)
    {
        _ = category;

        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}{kind}{Short(damageType)}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStepOfTheWindDash)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditions[index]))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(attunementNames)))
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildMovePower(
        string name, MotionForm.MotionType motion, string[] attunementNames)
    {
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Elemental{name}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.OnAttackHitAuto)
            .SetShowCasting(false)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.MeleeHit, 1, TargetType.Individuals)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Wisdom, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(motion, 2)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Thunderwave)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            new RestrictReactionAttackMode((_, attacker, _, mode, _) =>
                ValidatorsWeapon.IsUnarmed(mode) &&
                attacker.RulesetCharacter.HasAnyConditionOfType(attunementNames)));

        return power;
    }

    private static FeatureDefinitionPower BuildBurst(string damageType)
    {
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalBurst{Short(damageType)}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Fireball)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.KiPoints, 2, 2)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.Sphere, 4)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Wisdom, 8)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(damageType, 3, DieType.D6)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Fireball)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new ModifyEffectDescriptionBurst(power));

        return power;
    }

    //
    // Elemental Attunement
    //

    private sealed class ModifyEffectDescriptionAttunement(
        FeatureDefinitionPower power,
        ConditionDefinition condition,
        ConditionDefinition condition11,
        ConditionDefinition condition17) : IModifyEffectDescription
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
            var level = character.GetClassLevel(CharacterClassDefinitions.Monk);
            var chosen = level >= 17 ? condition17 : level >= 11 ? condition11 : condition;
            var conditionForm = effectDescription.EffectForms
                .First(x => x.FormType == EffectForm.EffectFormType.Condition).ConditionForm;

            conditionForm.conditionDefinition = chosen;
            conditionForm.conditionDefinitionName = chosen.Name;

            return effectDescription;
        }
    }

    // Reach 10 feet greater and the chosen damage type on Unarmed Strikes
    private sealed class ModifyWeaponAttackModeElementalStrikes : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode == null || !ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            attackMode.reachRange += 2;
            attackMode.reach = true;

            var damageForm = attackMode.EffectDescription.FindFirstDamageForm();

            if (damageForm == null)
            {
                return;
            }

            for (var i = 0; i < DamageTypes.Length; i++)
            {
                if (character.HasConditionOfType(_conditionsStrikeType[i].Name))
                {
                    damageForm.DamageType = DamageTypes[i];

                    return;
                }
            }
        }
    }

    //
    // Elemental Burst: three rolls of the Martial Arts die
    //

    private sealed class ModifyEffectDescriptionBurst(FeatureDefinitionPower power) : IModifyEffectDescription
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
            var damageForm = effectDescription.FindFirstDamageForm();

            if (damageForm != null)
            {
                damageForm.DieType = character.GetMonkDieType();
            }

            return effectDescription;
        }
    }

    //
    // Destructive Stride
    //

    private sealed class PowerOrSpellFinishedByMeStepOfTheWind(string attunement17) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (!baseDefinition.Name.StartsWith("PowerMonkStepOfTheWind"))
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (!rulesetCharacter.HasConditionOfType(attunement17))
            {
                yield break;
            }

            rulesetCharacter.InflictCondition(
                _conditionStride.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                _conditionStride.Name,
                0,
                0,
                0);

            action.ActingCharacter.UsedSpecialFeatures.Remove(StrideMarker);
        }
    }

    private sealed class ActionFinishedByMeDestructiveStride : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action is not CharacterActionMove || Gui.Battle == null)
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;
            var damageType = DamageTypeFire;

            for (var i = 0; i < DamageTypes.Length; i++)
            {
                if (rulesetAttacker.HasConditionOfType(_conditionsStrikeType[i].Name))
                {
                    damageType = DamageTypes[i];

                    break;
                }
            }

            foreach (var enemy in Gui.Battle.GetContenders(attacker, withinRange: 1))
            {
                var key = $"{StrideMarker}{enemy.Guid}";

                if (!attacker.OncePerTurnIsValid(key))
                {
                    continue;
                }

                attacker.UsedSpecialFeatures.TryAdd(key, 1);

                var roll = rulesetAttacker.RollDie(
                    rulesetAttacker.GetMonkDieType(), RollContext.AttackDamageValueRoll, false, AdvantageType.None,
                    out _, out _);

                PsionDisciplines.InflictDamage(attacker, enemy, roll, damageType);
            }
        }
    }
}
