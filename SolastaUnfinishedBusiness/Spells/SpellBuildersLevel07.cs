using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Reverse Gravity

    internal static SpellDefinition BuildReverseGravity()
    {
        const string NAME = "ReverseGravity";

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ReverseGravity, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 20, TargetType.Cylinder, 10, 10)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(
                                ConditionDefinitionBuilder
                                    .Create(ConditionDefinitions.ConditionLevitate, "ConditionReverseGravity")
                                    .SetOrUpdateGuiPresentation(Category.Condition)
                                    .SetConditionType(ConditionType.Neutral)
                                    .SetParentCondition(ConditionDefinitions.ConditionFlying)
                                    .SetFeatures(
                                        FeatureDefinitionActionAffinitys.ActionAffinityConditionRestrained,
                                        FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
                                    .AddToDB(),
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.Levitate, 10)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetRecurrentEffect(RecurrentEffect.OnActivation | RecurrentEffect.OnEnter)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Draconic Transformation

    internal static SpellDefinition BuildDraconicTransformation()
    {
        const string NAME = "DraconicTransformation";

        var sprite = Sprites.GetSprite(NAME, Resources.DraconicTransformation, 128);

        var conditionMark = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Mark")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, 12)
                    .SetSavingThrowData(false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeForce, 6, DieType.D8)
                            .Build())
                    .SetParticleEffectParameters(ConeOfCold)
                    .SetCasterEffectParameters(GravitySlam)
                    .SetImpactEffectParameters(EldritchBlast)
                    .Build())
            .AddToDB();

        power.disableIfConditionIsOwned = conditionMark;

        var condition = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFlyingAdaptive, $"Condition{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, ConditionDefinitions.ConditionFlying)
            .SetPossessive()
            .SetParentCondition(ConditionDefinitions.ConditionFlying)
            .SetFeatures(
                power,
                FeatureDefinitionMoveModes.MoveModeFly12,
                FeatureDefinitionSenses.SenseBlindSight6)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        condition.GuiPresentation.description = Gui.EmptyContent;

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.Specific)
            .SetSpecificMaterialComponent(TagsDefinitions.ItemTagDiamond, 500, false)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, 12)
                    .SetSavingThrowData(false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            conditionMark,
                            ConditionForm.ConditionOperation.Add, true, true),
                        EffectFormBuilder.ConditionForm(
                            condition,
                            ConditionForm.ConditionOperation.Add, true, true),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeForce, 6, DieType.D8)
                            .Build())
                    .SetParticleEffectParameters(ConeOfCold)
                    .SetCasterEffectParameters(GravitySlam)
                    .SetImpactEffectParameters(EldritchBlast)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Rescue the Dying

    internal static SpellDefinition BuildRescueTheDying()
    {
        const string RescueTheDyingName = "RescueTheDying";

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{RescueTheDyingName}")
            .SetGuiPresentation(RescueTheDyingName, Category.Spell, ConditionDefinitions.ConditionMagicallyArmored)
            .SetPossessive()
            .SetFeatures(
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
            .SetSpecialInterruptions(ExtraConditionInterruption.AfterWasAttacked)
            .AddToDB();

        condition.GuiPresentation.description = Gui.EmptyContent;

        var spell = SpellDefinitionBuilder
            .Create(RescueTheDyingName)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(RescueTheDyingName, Resources.RescueTheDying, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Reaction)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.All, RangeType.Distance, 18, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 2)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 30, DieType.D10, 4, false,
                                HealingCap.MaximumHitPoints)
                            .Build(),
                        EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Resurrection)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new CustomBehaviorRescueTheDying(spell));

        return spell;
    }

    internal sealed class CustomBehaviorRescueTheDying : IPowerOrSpellInitiatedByMe, IPowerOrSpellFinishedByMe
    {
        private static SpellDefinition _rescueTheDying;

        internal CustomBehaviorRescueTheDying(SpellDefinition rescueTheDying)
        {
            _rescueTheDying = rescueTheDying;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetTarget = action.ActionParams.TargetCharacters[0].RulesetCharacter;

            rulesetTarget.HealingReceived -= HealingReceivedHandler;

            yield break;
        }

        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetTarget = action.ActionParams.TargetCharacters[0].RulesetCharacter;

            rulesetTarget.HealingReceived += HealingReceivedHandler;

            yield break;
        }

        internal static IEnumerator HandleRescueTheDyingReaction(
            GameLocationBattleManager battleManager,
            GameLocationCharacter waiter,
            GameLocationCharacter defender)
        {
            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var contenders = locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters)
                .Where(x =>
                    x.Side == defender.Side &&
                    x.CanReact() &&
                    x.IsWithinRange(defender, 18) &&
                    x.CanPerceiveTarget(defender) &&
                    x.RulesetCharacter.UsableSpells.Contains(_rescueTheDying) &&
                    x.RulesetCharacter.AreSpellComponentsValid(_rescueTheDying))
                .ToArray();

            foreach (var contender in contenders)
            {
                yield return contender
                    .MyReactToCastSpell(_rescueTheDying, defender, waiter, battleManager: battleManager);
            }
        }

        private static void HealingReceivedHandler(
            RulesetCharacter character,
            int healing,
            ulong sourceGuid,
            HealingCap healingCaps,
            IHealingModificationProvider healingModificationProvider)
        {
            character.ReceiveTemporaryHitPoints(
                healing / 2, DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn, sourceGuid);
        }
    }

    #endregion

    #region Power Word Fortify

    private const int PowerWordFortifyTemporaryHitPoints = 120;

    internal static SpellDefinition BuildPowerWordFortify()
    {
        const string NAME = "PowerWordFortify";

        // temporary hit points are granted by the custom behavior as they depend on the number of targets
        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PowerWordFortify, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique, 6)
                    .SetParticleEffectParameters(Aid)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMePowerWordFortify())
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMePowerWordFortify : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var targets = action.ActionParams.TargetCharacters
                .Where(x => x.RulesetCharacter is { IsDead: false })
                .Distinct()
                .ToArray();

            if (targets.Length == 0)
            {
                yield break;
            }

            // the pool is divided evenly as the game has no UI to split it by hand
            // 120 divides evenly by 1 to 6 so no hit points are lost
            var tempHitPoints = PowerWordFortifyTemporaryHitPoints / targets.Length;

            foreach (var target in targets)
            {
                target.RulesetCharacter.ReceiveTemporaryHitPoints(
                    tempHitPoints, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetCaster.Guid);
            }
        }
    }

    #endregion

    #region Crown of Stars

    internal static SpellDefinition BuildCrownOfStars()
    {
        const string NAME = "CrownOfStars";

        var sprite = Sprites.GetSprite($"Power{NAME}", Resources.CrownOfStars, 128);
        var powerCrownOfStars = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.None, 1, 7)
            .SetUseSpellAttack()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalSummonsPerIncrement: 2)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeRadiant, 4, DieType.D12))
                    .SetParticleEffectParameters(ShadowDagger)
                    .SetParticleEffectParameters(GuidingBolt)
                    .SetCasterEffectParameters(PowerPaladinAuraOfCourage)
                    .Build())
            .AddToDB();

        var conditionCrownOfStars = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation($"Power{NAME}", Category.Feature, ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(powerCrownOfStars)
            .AddCustomSubFeatures(
                // order matters
                new ConditionAddedOrRemovedCrownOfStars(),
                AddUsablePowersFromCondition.Marker)
            .CopyParticleReferences(DeathWard)
            .AddToDB();

        conditionCrownOfStars.GuiPresentation.description = Gui.EmptyContent;

        var lightSourceForm = Light.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(Light)
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalSummonsPerIncrement: 2)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionCrownOfStars),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetLightSourceForm(
                                LightSourceType.Basic, 6, 6, lightSourceForm.Color,
                                lightSourceForm.graphicsPrefabReference)
                            .Build())
                    .SetCasterEffectParameters(Sparkle)
                    .SetEffectEffectParameters(PowerOathOfJugementPurgeCorruption)
                    .Build())
            .AddToDB();

        powerCrownOfStars.AddCustomSubFeatures(
            new ModifyPowerPoolAmount
            {
                PowerPool = powerCrownOfStars,
                Type = PowerPoolBonusCalculationType.ConditionAmount,
                Attribute = conditionCrownOfStars.Name
            },
            new CustomBehaviorPowerCrownOfStars(spell, powerCrownOfStars, conditionCrownOfStars));

        return spell;
    }

    private sealed class ConditionAddedOrRemovedCrownOfStars : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            rulesetCondition.Amount = (rulesetCondition.EffectLevel - 7) * 2;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }
    }

    private sealed class CustomBehaviorPowerCrownOfStars(
        SpellDefinition spellCrownOfStars,
        FeatureDefinitionPower powerMotes,
        ConditionDefinition conditionCrownOfStars) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            // must use GetRemainingPowerUses for convenience
            var remainingUses = rulesetCharacter.GetRemainingPowerUses(powerMotes);

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (remainingUses == 0 &&
                rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionCrownOfStars.Name, out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }
            else if (remainingUses < 4)
            {
                var usablePower =
                    rulesetCharacter.SpellsCastByMe.FirstOrDefault(x => x.SpellDefinition == spellCrownOfStars);

                if (usablePower != null &&
                    usablePower.TrackedLightSourceGuids.Count > 0 &&
                    usablePower.TrackedLightSourceGuids[0] == rulesetCharacter.PersonalLightSource.Guid)
                {
                    rulesetCharacter.PersonalLightSource.brightRange = 0;
                }
            }

            yield break;
        }
    }

    #endregion

    #region Fractured Awareness

    internal static SpellDefinition BuildFracturedAwareness()
    {
        const string NAME = "FracturedAwareness";

        var conditionFracturedAwareness = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFeebleMinded)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{NAME}")
                    .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
                    .SetMyAttackAdvantage(AdvantageType.Disadvantage)
                    .AddToDB(),
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{NAME}")
                    .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB(),
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create($"AbilityCheckAffinity{NAME}")
                    .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
                    .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Disadvantage,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB())
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.FracturedAwareness, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolDivination)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePsychic, 12, DieType.D10)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionFracturedAwareness, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Feeblemind)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeFracturedAwareness(conditionFracturedAwareness))
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeFracturedAwareness(ConditionDefinition conditionFracturedAwareness)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var target = action.ActionParams.TargetCharacters.FirstOrDefault()?.RulesetCharacter;

            // on a successful save the spell ends
            if (target != null &&
                !target.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionFracturedAwareness.Name))
            {
                rulesetCaster.BreakConcentration();
            }
        }
    }

    #endregion

    #region Reweave Fate

    internal static SpellDefinition BuildReweaveFate()
    {
        const string NAME = "ReweaveFate";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ReweaveFate, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolDivination)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Reaction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(false)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetParticleEffectParameters(Aid)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new TryAlterOutcomeReweaveFate(spell));

        return spell;
    }

    private sealed class TryAlterOutcomeReweaveFate(SpellDefinition spellReweaveFate)
        : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        // anything that changes attack rolls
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
            // only when a hit would likely kill the target, to avoid prompting on every missed attack
            if (action.AttackRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !CanReweave(helper, attacker) ||
                !WouldKill(defender, (attackMode?.EffectDescription ?? rulesetEffect?.EffectDescription)?.EffectForms))
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToCastSpell(
                spellReweaveFate, attacker, attacker, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                var rawRoll = action.AttackRoll;
                var newRoll = RollWithAdvantage(helper);

                action.AttackSuccessDelta += newRoll - rawRoll;
                action.AttackRoll = newRoll;

                if (action.AttackSuccessDelta >= 0 && newRoll != 1)
                {
                    action.AttackRollOutcome = newRoll == 20 ? RollOutcome.CriticalSuccess : RollOutcome.Success;
                }
                else
                {
                    action.AttackRollOutcome = newRoll == 1 ? RollOutcome.CriticalFailure : RollOutcome.Failure;
                }

                Finish(helper, attacker, rawRoll, newRoll,
                    action.AttackRollOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess);
            }
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            // the save delta is roll + bonuses - DC, so the raw d20 can be recovered from it
            var rawRoll = savingThrowData.SaveOutcomeDelta + savingThrowData.SaveDC -
                          savingThrowData.SaveBonusAndRollModifier;

            // any failed save, as many spells have side effects that can prove indirectly fatal
            if (rawRoll is < 1 or > 20 ||
                savingThrowData.SaveOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !CanReweave(helper, defender))
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToCastSpell(
                spellReweaveFate, defender, helper, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                var newRoll = RollWithAdvantage(helper);

                savingThrowData.SaveOutcomeDelta += newRoll - rawRoll;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                Finish(helper, defender, rawRoll, newRoll, savingThrowData.SaveOutcome == RollOutcome.Success);
            }
        }

        private bool CanReweave(GameLocationCharacter helper, GameLocationCharacter roller)
        {
            var rulesetHelper = helper.RulesetCharacter;

            // only creatures on the caster's side are helped
            return rulesetHelper is { IsDeadOrDyingOrUnconscious: false } &&
                   !roller.IsOppositeSide(helper.Side) &&
                   helper.CanReact() &&
                   helper.IsWithinRange(roller, 12) &&
                   helper.CanPerceiveTarget(roller) &&
                   rulesetHelper.AreSpellComponentsValid(spellReweaveFate);
        }

        // the average damage of the effect forms would reduce the creature to 0 hit points
        private static bool WouldKill(GameLocationCharacter target, List<EffectForm> effectForms)
        {
            var rulesetTarget = target.RulesetCharacter;

            if (rulesetTarget == null || effectForms == null)
            {
                return false;
            }

            var damage = effectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .Sum(x => x.DamageForm.DiceNumber * (DiceMaxValue[(int)x.DamageForm.DieType] + 1) / 2 +
                          x.DamageForm.BonusDamage);

            return damage > 0 && damage >= rulesetTarget.CurrentHitPoints + rulesetTarget.TemporaryHitPoints;
        }

        private static int RollWithAdvantage(GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;
            var first = rulesetHelper.RollDie(DieType.D20, RollContext.None, false, AdvantageType.None, out _, out _);
            var second = rulesetHelper.RollDie(DieType.D20, RollContext.None, false, AdvantageType.None, out _, out _);

            return System.Math.Max(first, second);
        }

        private static void Finish(
            GameLocationCharacter helper,
            GameLocationCharacter roller,
            int rawRoll,
            int newRoll,
            bool succeeded)
        {
            var rulesetHelper = helper.RulesetCharacter;

            rulesetHelper.LogCharacterActivatesAbility(
                "Spell/&ReweaveFateTitle",
                "Feedback/&ReweaveFateUsed",
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.Player, roller.Name),
                    (ConsoleStyleDuplet.ParameterType.Negative, rawRoll.ToString()),
                    (ConsoleStyleDuplet.ParameterType.Positive, newRoll.ToString())
                ]);

            // if the new roll succeeds the creature gains 6d10 temporary hit points
            if (!succeeded || roller.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetRoller)
            {
                return;
            }

            var tempHitPoints = rulesetHelper.RollDiceAndSum(DieType.D10, RollContext.None, 6, [], false);

            rulesetRoller.ReceiveTemporaryHitPoints(
                tempHitPoints, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetHelper.Guid);
        }
    }

    #endregion

    #region Void Star

    private const string VoidStarName = "VoidStar";

    internal static SpellDefinition BuildVoidStar()
    {
        const string NAME = VoidStarName;

        var conditionVoidStar = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDoomLaughter)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Round, 1)
            .AddCustomSubFeatures(new CustomBehaviorVoidStar())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.VoidStar, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            // RAW a fragment of a meteor, covered by a pouch or focus
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeNecrotic, 6, DieType.D12))
                    .SetParticleEffectParameters(FingerOfDeath)
                    .SetImpactEffectParameters(Disintegrate)
                    .SetEffectEffectParameters(Disintegrate)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeVoidStar(conditionVoidStar))
            .AddToDB();

        return spell;
    }

    // hit or miss, the target takes the delayed damage at the end of its next turn
    private sealed class PowerOrSpellFinishedByMeVoidStar(ConditionDefinition conditionVoidStar)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var rulesetCaster = attacker.RulesetCharacter;
            var effectLevel = action.ActionParams.RulesetEffect.EffectLevel;

            foreach (var rulesetTarget in action.ActionParams.TargetCharacters
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x is { IsDeadOrDyingOrUnconscious: false }))
            {
                var rulesetCondition = RulesetCondition.CreateActiveCondition(
                    rulesetTarget.Guid,
                    conditionVoidStar,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfTurn,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name);

                // 3d12 later, plus 1d12 per slot level above 7th
                rulesetCondition.Amount = 3 + System.Math.Max(0, effectLevel - 7);
                rulesetTarget.AddConditionOfCategory(AttributeDefinitions.TagEffect, rulesetCondition);
            }
        }
    }

    private sealed class CustomBehaviorVoidStar : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetTarget = locationCharacter.RulesetCharacter;

            if (rulesetTarget == null)
            {
                return;
            }

            foreach (var activeCondition in rulesetTarget.AllConditions
                         .Where(x => x.ConditionDefinition.Name == $"Condition{VoidStarName}")
                         .ToArray())
            {
                var rulesetCaster = EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid);
                var rolls = new List<int>();
                var damageForm = new DamageForm
                {
                    DamageType = DamageTypeNecrotic, DieType = DieType.D12, DiceNumber = activeCondition.Amount
                };
                var damageRoll = (rulesetCaster ?? rulesetTarget)
                    .RollDamage(damageForm, 0, false, 0, 0, 1, false, false, false, rolls);
                var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
                {
                    sourceCharacter = rulesetCaster ?? rulesetTarget,
                    targetCharacter = rulesetTarget,
                    position = locationCharacter.LocationPosition
                };

                rulesetTarget.RemoveCondition(activeCondition);

                RulesetActor.InflictDamage(
                    damageRoll,
                    damageForm,
                    damageForm.DamageType,
                    applyFormsParams,
                    rulesetTarget,
                    false,
                    (rulesetCaster ?? rulesetTarget).Guid,
                    false,
                    [],
                    new RollInfo(damageForm.DieType, rolls, 0),
                    false,
                    out _);

                // the caster regains hit points equal to that damage
                if (rulesetCaster is { IsDeadOrDyingOrUnconscious: false })
                {
                    rulesetCaster.ReceiveHealing(damageRoll, true, rulesetCaster.Guid);
                }
            }
        }
    }

    #endregion
}
