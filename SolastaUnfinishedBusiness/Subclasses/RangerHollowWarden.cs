using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Spells;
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
using static SolastaUnfinishedBusiness.Models.Tabletop2024Context;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Hollow Warden (2024 tabletop, Ravenloft: The Horrors Within), Ranger subclass
[UsedImplicitly]
public sealed class RangerHollowWarden : AbstractSubclass
{
    private const string Name = "RangerHollowWarden";
    private const string HungeringMightKey = "HungeringMightUsed";

    private static ConditionDefinition _conditionWrath;

    public RangerHollowWarden()
    {
        // LEVEL 03

        // Hollow Warden Spells (Tier 2: Phantom Steed isn't in the game, Haste is the closest 3rd level spell)

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag("Ranger")
            .SetSpellcastingClass(CharacterClassDefinitions.Ranger)
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, SpellsContext.WrathfulSmite),
                BuildSpellGroup(5, SpellBuilders.AlterSelf),
                BuildSpellGroup(9, Haste),
                BuildSpellGroup(13, DominateBeast),
                BuildSpellGroup(17, SpellsContext.SteelWhirlwind))
            .AddToDB();

        // Wrath of the Wild

        var conditionFrightenedByAura = ConditionDefinitionBuilder
            .Create($"Condition{Name}UnnervingAura")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFrightened)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionFrightened)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .AddToDB();

        var conditionMenacing = ConditionDefinitionBuilder
            .Create($"Condition{Name}MenacingAura")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{Name}MenacingAura")
                    .SetGuiPresentationNoContent(true)
                    .SetAllowedActionTypes(reaction: false)
                    .AddToDB(),
                FeatureDefinitionHealingModifiers.HealingModifierChilledByTouch)
            .AddToDB();

        var featureArmor = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{Name}AncientArmor")
            .SetGuiPresentationNoContent(true)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                AttributeDefinitions.ArmorClass, 1)
            .AddToDB();

        var featureArmorImproved = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{Name}AncientArmorImproved")
            .SetGuiPresentationNoContent(true)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                AttributeDefinitions.ArmorClass, 1)
            .AddCustomSubFeatures(new ValidateDefinitionApplication(c => RangerLevel(c) >= 11))
            .AddToDB();

        _conditionWrath = ConditionDefinitionBuilder
            .Create($"Condition{Name}WrathOfTheWild")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBarkskin)
            .SetPossessive()
            .SetFeatures(featureArmor, featureArmorImproved)
            .AddCustomSubFeatures(
                new PhysicalAttackFinishedOnMeOrAllyProwlingRetribution(),
                new PhysicalAttackFinishedByMeHungeringMight())
            .AddToDB();

        var powerWrath = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}WrathOfTheWild")
            .SetGuiPresentation(Category.Feature, DivineFavor)
            .SetSharedPool(ActivationTime.BonusAction, PowerFavoredEnemyHuntersMark)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 2)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            _conditionWrath, ConditionForm.ConditionOperation.Add, true, true),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionFrightenedByAura, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionMenacing, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Fear)
                    .Build())
            .AddCustomSubFeatures(ClassHolder.Ranger, new ModifyEffectDescriptionWrath(conditionMenacing))
            .AddToDB();

        // LEVEL 07

        // Hungering Might: Constitution saving throws

        var featureHungeringMight = FeatureDefinitionBuilder
            .Create($"Feature{Name}HungeringMight")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new RollSavingThrowInitiatedHungeringMight())
            .AddToDB();

        // LEVEL 11

        // Rot and Violence: Strangling Roots (Sap or Slow, chosen when the feature is learned)

        var featureRootsSap = FeatureDefinitionBuilder
            .Create($"Feature{Name}StranglingRootsSap")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ExtraMastery(MasteryProperty.Sap))
            .AddToDB();

        var featureRootsSlow = FeatureDefinitionBuilder
            .Create($"Feature{Name}StranglingRootsSlow")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ExtraMastery(MasteryProperty.Slow))
            .AddToDB();

        var featureSetRotAndViolence = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RotAndViolence")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(featureRootsSap, featureRootsSlow)
            .AddToDB();

        // LEVEL 15

        // Ominous Strikes

        var additionalDamageOminous = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}OminousStrikes")
            .SetGuiPresentation(Category.Feature)
            .SetNotificationTag("OminousStrikes")
            .SetDamageDice(DieType.D1, 0)
            .SetSpecificDamageType(DamageTypePsychic)
            .SetTargetCondition(ConditionDefinitions.ConditionFrightened,
                AdditionalDamageTriggerCondition.TargetHasCondition)
            .AddCustomSubFeatures(ClassHolder.Ranger, new ModifyAdditionalDamageWisdom())
            .AddToDB();

        // the extra damage is of the type of the attack
        additionalDamageOminous.additionalDamageType = AdditionalDamageType.SameAsBaseDamage;

        // Persistent Wrath

        var powerPersistentWrath = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PersistentWrath")
            .SetGuiPresentation(Category.Feature, Heroism)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        powerPersistentWrath.AddCustomSubFeatures(new ReducedToZeroHpPersistentWrath(powerPersistentWrath));

        // the use can also be restored by expending a level 4+ spell slot
        var powerPersistentWrathSlot = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PersistentWrathSlot")
            .SetGuiPresentation(Category.Feature, Heroism)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(new RestorePersistentWrath(powerPersistentWrath))
            .AddToDB();

        var featureSetAncientMight = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}AncientMight")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                additionalDamageOminous,
                powerPersistentWrath,
                powerPersistentWrathSlot,
                FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RangerHollowWarden, 256))
            .AddFeaturesAtLevel(3, autoPreparedSpells, powerWrath)
            .AddFeaturesAtLevel(7, featureHungeringMight)
            .AddFeaturesAtLevel(11, featureSetRotAndViolence)
            .AddFeaturesAtLevel(15, featureSetAncientMight)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Ranger;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRangerArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int RangerLevel(RulesetCharacter character)
    {
        return character.GetClassLevel(CharacterClassDefinitions.Ranger);
    }

    private static int WisdomModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Wisdom));
    }

    private static bool IsTransformed(RulesetCharacter character)
    {
        return character.HasConditionOfType(_conditionWrath.Name);
    }

    // Menacing Aura only applies from Ranger level 11
    private sealed class ModifyEffectDescriptionWrath(ConditionDefinition conditionMenacing)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == $"Power{Name}WrathOfTheWild" && RangerLevel(character) < 11;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.EffectForms.RemoveAll(x =>
                x.FormType == EffectForm.EffectFormType.Condition &&
                x.ConditionForm.ConditionDefinition == conditionMenacing);

            return effectDescription;
        }
    }

    // Prowling Retribution: an Opportunity Attack against a creature that damages you or an ally within 5 feet
    private sealed class PhysicalAttackFinishedOnMeOrAllyProwlingRetribution : IPhysicalAttackFinishedOnMeOrAlly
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
            if (damageAmount <= 0 ||
                !helper.CanReact() ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.IsOppositeSide(helper.Side) ||
                (defender != helper && (defender.IsOppositeSide(helper.Side) || !defender.IsWithinRange(helper, 1))))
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
                "ProwlingRetribution",
                battleManager: battleManager);
        }
    }

    // Hungering Might: regain 1d10 + Wisdom modifier once per turn when you hit while Bloodied
    private sealed class PhysicalAttackFinishedByMeHungeringMight : IPhysicalAttackFinishedByMe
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
                RangerLevel(rulesetAttacker) < 7 ||
                rulesetAttacker.CurrentHitPoints > rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.HitPoints) / 2 ||
                !attacker.OncePerTurnIsValid(HungeringMightKey))
            {
                yield break;
            }

            attacker.UsedSpecialFeatures.TryAdd(HungeringMightKey, 1);

            var roll = rulesetAttacker.RollDie(DieType.D10, RollContext.HealValueRoll, false, AdvantageType.None,
                out _, out _);

            rulesetAttacker.ReceiveHealing(System.Math.Max(1, roll + WisdomModifier(rulesetAttacker)), true,
                rulesetAttacker.Guid);
        }
    }

    // Hungering Might: a bonus to Constitution saving throws equal to the Wisdom modifier (minimum +1)
    private sealed class RollSavingThrowInitiatedHungeringMight : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            List<EffectForm> effectForms)
        {
            if (abilityScoreName != AttributeDefinitions.Constitution ||
                rulesetActorDefender is not RulesetCharacter character)
            {
                return;
            }

            var bonus = System.Math.Max(1, WisdomModifier(character));

            saveBonus += bonus;
            modifierTrends.Add(new TrendInfo(bonus, FeatureSourceType.CharacterFeature,
                $"Feature{Name}HungeringMight", null));
        }
    }

    // Strangling Roots: while transformed, one more of Sap or Slow
    private sealed class ExtraMastery(MasteryProperty mastery) : IExtraWeaponMasteryProvider
    {
        public MasteryProperty[] GetExtraMasteries(RulesetCharacter character, RulesetAttackMode attackMode)
        {
            return IsTransformed(character) && RangerLevel(character) >= 11 ? [mastery] : [];
        }
    }

    private sealed class ModifyAdditionalDamageWisdom : IModifyAdditionalDamage
    {
        public void ModifyAdditionalDamage(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            FeatureDefinitionAdditionalDamage featureDefinitionAdditionalDamage,
            List<EffectForm> actualEffectForms,
            ref DamageForm damageForm)
        {
            damageForm.BonusDamage = System.Math.Max(0, WisdomModifier(attacker.RulesetCharacter));
        }
    }

    private static int LowestSlotAtLeast4(RulesetCharacter character)
    {
        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Ranger);

        if (repertoire == null)
        {
            return 0;
        }

        for (var level = 4; level <= 9; level++)
        {
            repertoire.GetSlotsNumber(level, out var remaining, out _);

            if (remaining > 0)
            {
                return level;
            }
        }

        return 0;
    }

    private sealed class RestorePersistentWrath(FeatureDefinitionPower power)
        : IValidatePowerUse, IPowerOrSpellFinishedByMe
    {
        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower featureDefinitionPower)
        {
            return LowestSlotAtLeast4(character) > 0 && character.GetRemainingPowerUses(power) == 0;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var level = LowestSlotAtLeast4(character);

            if (level == 0)
            {
                yield break;
            }

            character.GetClassSpellRepertoire(CharacterClassDefinitions.Ranger)?.SpendSpellSlot(level);
            character.UpdateUsageForPower(power, -1);
        }
    }

    // Persistent Wrath: when reduced to 0 Hit Points while transformed, your Hit Points become twice your Ranger level
    private sealed class ReducedToZeroHpPersistentWrath(FeatureDefinitionPower power) : IOnReducedToZeroHpByEnemy
    {
        public IEnumerator HandleReducedToZeroHpByEnemy(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var rulesetDefender = defender.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetDefender);

            if (!IsTransformed(rulesetDefender) || rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            rulesetDefender.UsePower(usablePower);
            rulesetDefender.LogCharacterUsedPower(power);
            defender.MyExecuteActionStabilizeAndStandUp(RangerLevel(rulesetDefender) * 2);
        }
    }
}
