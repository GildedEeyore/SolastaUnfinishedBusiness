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
using static ActionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionConditionAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Winter Walker (2024, Heroes of Faerun), Ranger subclass
[UsedImplicitly]
public sealed class RangerWinterWalker : AbstractSubclass
{
    internal const string Name = "RangerWinterWalker";

    private static FeatureDefinition _featureBitingCold;
    private static FeatureDefinition _featureHuntersRime;
    private static FeatureDefinitionPower _powerChillingRetribution;
    private static FeatureDefinitionPower _powerFrozenHaunt;
    private static FeatureDefinitionPower _powerFrozenSoulAura;
    private static ConditionDefinition _conditionFrozenHaunt;

    private static readonly ConditionDefinition ConditionHuntersMark =
        GetDefinition<ConditionDefinition>("ConditionHuntersMark");

    public RangerWinterWalker()
    {
        // LEVEL 03

        // Winter Walker Spells

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag("Ranger")
            .SetSpellcastingClass(CharacterClassDefinitions.Ranger)
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, SpellsContext.IceBlade),
                BuildSpellGroup(5, HoldPerson),
                BuildSpellGroup(9, RemoveCurse),
                BuildSpellGroup(13, IceStorm),
                BuildSpellGroup(17, ConeOfCold))
            .AddToDB();

        // Frigid Explorer

        _featureBitingCold = FeatureDefinitionBuilder
            .Create($"Feature{Name}BitingCold")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyDamageAffinityBitingCold())
            .AddToDB();

        var additionalDamagePolarStrikes = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}PolarStrikes")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag("PolarStrikes")
            .SetRequiredProperty(RestrictedContextRequiredProperty.Weapon)
            .SetAttackModeOnly()
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetDamageDice(DieType.D4, 1)
            .SetSpecificDamageType(DamageTypeCold)
            .SetImpactParticleReference(RayOfFrost)
            .AddCustomSubFeatures(new ModifyAdditionalDamagePolarStrikes())
            .AddToDB();

        var featureSetFrigidExplorer = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}FrigidExplorer")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_featureBitingCold, DamageAffinityColdResistance, additionalDamagePolarStrikes)
            .AddToDB();

        // Hunter's Rime

        _featureHuntersRime = FeatureDefinitionBuilder
            .Create($"Feature{Name}HuntersRime")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeHuntersMark())
            .AddToDB();

        // a creature marked by a Winter Walker's Hunter's Mark can't take the Disengage action
        var actionAffinityHuntersRime = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{Name}HuntersRime")
            .SetGuiPresentationNoContent(true)
            .SetForbiddenActions(Id.DisengageMain, Id.DisengageBonus)
            .AddCustomSubFeatures(new ValidateDefinitionApplication(IsMarkedByWinterWalker))
            .AddToDB();

        ConditionDefinitions.ConditionMarkedByHunter.Features.Add(actionAffinityHuntersRime);

        // LEVEL 07

        // Fortifying Soul

        var conditionFortifyingSoul = ConditionDefinitionBuilder
            .Create($"Condition{Name}FortifyingSoul")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(GetDefinition<FeatureDefinitionConditionAffinity>("ConditionAffinityFrightenedAdvantage"))
            .AddToDB();

        var powerFortifyingSoul = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FortifyingSoul")
            .SetGuiPresentation(Category.Feature, MassHealingWord)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D10, 1, false,
                                HealingCap.MaximumHitPoints)
                            .Build(),
                        EffectFormBuilder.ConditionForm(conditionFortifyingSoul))
                    .SetParticleEffectParameters(MassHealingWord)
                    .Build())
            .AddCustomSubFeatures(new ModifyEffectDescriptionFortifyingSoul())
            .AddToDB();

        // LEVEL 11

        // Chilling Retribution

        _powerChillingRetribution = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ChillingRetribution")
            .SetGuiPresentation(Category.Feature, PowerDomainElementalHeraldOfTheElementsCold)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionStunned,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(RayOfFrost)
                    .Build())
            .AddToDB();

        // required to use the ranger spell save DC
        _powerChillingRetribution.AddCustomSubFeatures(ClassHolder.Ranger);

        var featureChillingRetribution = FeatureDefinitionBuilder
            .Create($"Feature{Name}ChillingRetribution")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new PhysicalAttackFinishedOnMeChillingRetribution())
            .AddToDB();

        // LEVEL 15

        // Frozen Haunt

        _powerFrozenSoulAura = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FrozenSoul")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 3, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeCold, 2, DieType.D4))
                    .SetImpactEffectParameters(RayOfFrost)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, ClassHolder.Ranger)
            .AddToDB();

        _conditionFrozenHaunt = ConditionDefinitionBuilder
            .Create($"Condition{Name}FrozenHaunt")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionChilled)
            .SetPossessive()
            .SetFeatures(
                DamageAffinityColdImmunity,
                GetDefinition<FeatureDefinitionConditionAffinity>("ConditionAffinityGrappledImmunity"),
                ConditionAffinityProneImmunity,
                ConditionAffinityRestrainedmmunity)
            .CopyParticleReferences(PowerDomainElementalHeraldOfTheElementsCold)
            .AddCustomSubFeatures(new CharacterTurnStartListenerFrozenSoul())
            .AddToDB();

        _powerFrozenHaunt = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FrozenHaunt")
            .SetGuiPresentation(Category.Feature, PowerDomainElementalHeraldOfTheElementsCold)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionFrozenHaunt))
                    .SetParticleEffectParameters(PowerDomainElementalHeraldOfTheElementsCold)
                    .Build())
            .AddToDB();

        _powerFrozenHaunt.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(CanAdoptFrozenHaunt),
            new PowerOrSpellFinishedByMeFrozenHaunt());

        var powerFrozenHauntSlot = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FrozenHauntSlot")
            .SetGuiPresentation(Category.Feature, PowerDomainElementalHeraldOfTheElementsCold)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerFrozenHauntSlot.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(CanRestoreFrozenHaunt),
            new PowerOrSpellFinishedByMeRestoreFrozenHaunt());

        // the form lasts until Hunter's Mark ends
        ConditionHuntersMark.AddCustomSubFeatures(new OnConditionRemovedHuntersMark());

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RangerWinterWalker, 256))
            .AddFeaturesAtLevel(3,
                autoPreparedSpells,
                featureSetFrigidExplorer,
                _featureHuntersRime)
            .AddFeaturesAtLevel(7,
                powerFortifyingSoul)
            .AddFeaturesAtLevel(11,
                _powerChillingRetribution,
                featureChillingRetribution)
            .AddFeaturesAtLevel(15,
                _powerFrozenHaunt,
                powerFrozenHauntSlot)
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

    private static bool HasFeature(RulesetCharacter character, FeatureDefinition feature)
    {
        return character is RulesetCharacterHero hero &&
               hero.ActiveFeatures.Values.Any(features => features.Any(f =>
                   f == feature ||
                   (f is FeatureDefinitionFeatureSet set && set.FeatureSet.Contains(feature))));
    }

    //
    // Biting Cold: the Winter Walker's cold damage ignores resistance
    //

    private sealed class ModifyDamageAffinityBitingCold : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            // only when the Winter Walker deals the damage, never when they take it
            if (attacker is not RulesetCharacter rulesetAttacker ||
                attacker == defender ||
                !HasFeature(rulesetAttacker, _featureBitingCold))
            {
                return;
            }

            features.RemoveAll(x =>
                x is IDamageAffinityProvider
                {
                    DamageAffinityType: DamageAffinityType.Resistance, DamageType: DamageTypeCold
                });
        }
    }

    //
    // Polar Strikes: 1d4 cold, 1d6 from ranger level 11
    //

    private sealed class ModifyAdditionalDamagePolarStrikes : IModifyAdditionalDamage
    {
        public void ModifyAdditionalDamage(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            FeatureDefinitionAdditionalDamage featureDefinitionAdditionalDamage,
            List<EffectForm> actualEffectForms,
            ref DamageForm damageForm)
        {
            if (featureDefinitionAdditionalDamage.Name != $"AdditionalDamage{Name}PolarStrikes" ||
                RangerLevel(attacker.RulesetCharacter) < 11)
            {
                return;
            }

            damageForm.DieType = DieType.D6;
        }
    }

    //
    // Hunter's Rime
    //

    private static bool IsMarkedByWinterWalker(RulesetCharacter character)
    {
        if (character == null)
        {
            return false;
        }

        return character.ConditionsByCategory
            .SelectMany(x => x.Value)
            .Where(x => x.ConditionDefinition == ConditionDefinitions.ConditionMarkedByHunter)
            .Select(x => EffectHelpers.GetCharacterByGuid(x.SourceGuid))
            .Any(source => source != null && HasFeature(source, _featureHuntersRime));
    }

    private sealed class MagicEffectFinishedByMeHuntersMark : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell actionCastSpell ||
                actionCastSpell.ActiveSpell?.SpellDefinition != HuntersMark)
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;
            var tempHitPoints =
                rulesetCharacter.RollDie(DieType.D10, RollContext.None, false, AdvantageType.None, out _, out _) +
                RangerLevel(rulesetCharacter);

            rulesetCharacter.ReceiveTemporaryHitPoints(
                tempHitPoints, DurationType.UntilAnyRest, 0, TurnOccurenceType.StartOfTurn, rulesetCharacter.Guid);
        }
    }

    //
    // Fortifying Soul: Wisdom modifier targets, heals 1d10 + ranger level
    //

    private sealed class ModifyEffectDescriptionFortifyingSoul : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == $"Power{Name}FortifyingSoul";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var wisMod = AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(AttributeDefinitions.Wisdom));

            effectDescription.targetParameter = System.Math.Max(1, wisMod);
            effectDescription.EffectForms[0].HealingForm.BonusHealing = RangerLevel(character);

            return effectDescription;
        }
    }

    //
    // Chilling Retribution
    //

    private sealed class PhysicalAttackFinishedOnMeChillingRetribution : IPhysicalAttackFinishedOnMe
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
            var rulesetDefender = defender.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(_powerChillingRetribution, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return defender.MyReactToUsePower(
                Id.PowerReaction,
                usablePower,
                [attacker],
                attacker,
                "ChillingRetribution",
                battleManager: battleManager);
        }
    }

    //
    // Frozen Haunt
    //

    private static bool CanAdoptFrozenHaunt(RulesetCharacter character)
    {
        return character.HasConditionOfType(ConditionHuntersMark.Name) &&
               !character.HasConditionOfType(_conditionFrozenHaunt.Name);
    }

    private static int LowestSlotAtLeast4(RulesetCharacter character)
    {
        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Ranger);

        if (repertoire == null)
        {
            return 0;
        }

        for (var level = 4; level <= repertoire.MaxSpellLevelOfSpellCastingLevel; level++)
        {
            repertoire.GetSlotsNumber(level, out var remaining, out _);

            if (remaining > 0)
            {
                return level;
            }
        }

        return 0;
    }

    private static bool CanRestoreFrozenHaunt(RulesetCharacter character)
    {
        return character.GetRemainingUsesOfPower(PowerProvider.Get(_powerFrozenHaunt, character)) == 0 &&
               CanAdoptFrozenHaunt(character) &&
               LowestSlotAtLeast4(character) > 0;
    }

    private static void PulseFrozenSoul(GameLocationCharacter character)
    {
        if (Gui.Battle == null)
        {
            return;
        }

        var targets = Gui.Battle.GetContenders(character, withinRange: 3);

        if (targets.Count == 0)
        {
            return;
        }

        var usablePower = PowerProvider.Get(_powerFrozenSoulAura, character.RulesetCharacter);

        character.MyExecuteActionSpendPower(usablePower, [.. targets]);
    }

    private sealed class PowerOrSpellFinishedByMeFrozenHaunt : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            PulseFrozenSoul(action.ActingCharacter);

            yield break;
        }
    }

    private sealed class PowerOrSpellFinishedByMeRestoreFrozenHaunt : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Ranger);
            var level = LowestSlotAtLeast4(character);

            if (repertoire == null || level == 0)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(level);
            character.UpdateUsageForPower(_powerFrozenHaunt, -1);
        }
    }

    private sealed class CharacterTurnStartListenerFrozenSoul : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            if (locationCharacter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                return;
            }

            PulseFrozenSoul(locationCharacter);
        }
    }

    private sealed class OnConditionRemovedHuntersMark : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            if (target.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, _conditionFrozenHaunt.Name, out var activeCondition))
            {
                target.RemoveCondition(activeCondition);
            }
        }
    }
}
