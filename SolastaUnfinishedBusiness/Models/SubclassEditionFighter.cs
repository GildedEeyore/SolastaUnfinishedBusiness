using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Subclasses.Builders;
using SolastaUnfinishedBusiness.Validators;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Battle Master, Eldritch Knight and Psi Warrior features that the 2014 versions don't have
//
// Deviations: Relentless refunds the Superiority Die of the first maneuver each turn that uses the shared pool
// (the game can't roll a d8 instead) and War Bond is not built (nothing in the game disarms a hero or summons
// an item).
internal static class SubclassEditionFighter
{
    //
    // Battle Master
    //

    internal static FeatureDefinition BuildStudentOfWar()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialTacticianStudentOfWar")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionPointPoolBuilder
                    .Create("PointPoolTacticianStudentOfWarSkill")
                    .SetGuiPresentationNoContent(true)
                    .SetPool(HeroDefinitions.PointsPoolType.Skill, 1)
                    .AddToDB(),
                FeatureDefinitionPointPoolBuilder
                    .Create("PointPoolTacticianStudentOfWarTool")
                    .SetGuiPresentationNoContent(true)
                    .SetPool(HeroDefinitions.PointsPoolType.Tool, 1)
                    .RestrictChoices(
                        ToolTypeDefinitions.ArtisanToolSmithToolsType.Name,
                        ToolTypeDefinitions.DisguiseKitType.Name,
                        ToolTypeDefinitions.EnchantingToolType.Name,
                        ToolTypeDefinitions.HerbalismKitType.Name,
                        ToolTypeDefinitions.PoisonersKitType.Name,
                        ToolTypeDefinitions.ScrollKitType.Name,
                        ToolTypeDefinitions.ThievesToolsType.Name)
                    .AddToDB())
            .AddToDB();
    }

    internal static FeatureDefinition BuildKnowYourEnemy()
    {
        var conditionStudied = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetConditionType(ConditionType.Neutral)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.IdentifyCreatures)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionStudied))
                    .Build())
            .AddToDB();

        var conditionRestored = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianKnowYourEnemyRestore")
            .SetGuiPresentation("PowerMartialTacticianKnowYourEnemyRestore", Category.Feature)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        // spend a Superiority Die (no action) to restore the use of Know Your Enemy
        var restore = FeatureDefinitionPowerSharedPoolBuilder
            .Create("PowerMartialTacticianKnowYourEnemyRestore")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.IdentifyCreatures)
            .SetSharedPool(ActivationTime.NoCost, GambitsBuilders.GambitPool)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionRestored))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character =>
                    character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) == 0))
            .AddToDB();

        power.AddCustomSubFeatures(new MagicEffectFinishedByMeKnowYourEnemy(power, restore));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialTacticianKnowYourEnemy")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power, restore)
            .AddToDB();
    }

    private sealed class MagicEffectFinishedByMeKnowYourEnemy(
        FeatureDefinitionPower power,
        FeatureDefinitionPower restore) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var source = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (source == restore)
            {
                var rulesetCharacter = attacker.RulesetCharacter;
                var usablePower = PowerProvider.Get(power, rulesetCharacter);

                usablePower.remainingUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);
                rulesetCharacter.LogCharacterUsedFeature(restore);

                yield break;
            }

            if (source != power)
            {
                yield break;
            }

            foreach (var target in targets.Where(x => x.RulesetCharacter != null))
            {
                SubclassEditionRanger.LogAffinities(attacker, target, power);
            }
        }
    }

    // once per turn, when you use a maneuver you roll a d8 in place of expending a Superiority Die: the maneuver
    // resolves with a d8 (the condition below makes GetGambitDieSize return a d8) and the die is not spent
    internal const string RelentlessD8ConditionName = "ConditionMartialTacticianRelentlessD8";

    internal static FeatureDefinition BuildRelentless()
    {
        var conditionUsed = ConditionDefinitionBuilder
            .Create("ConditionMartialTacticianRelentlessUsed")
            .SetGuiPresentation("FeatureMartialTacticianRelentless", Category.Feature)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var conditionD8 = ConditionDefinitionBuilder
            .Create(RelentlessD8ConditionName)
            .SetGuiPresentation("FeatureMartialTacticianRelentless", Category.Feature)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create("FeatureMartialTacticianRelentless")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectByMeRelentless(feature, conditionUsed, conditionD8));

        return feature;
    }

    private sealed class MagicEffectByMeRelentless(
        FeatureDefinition feature,
        ConditionDefinition conditionUsed,
        ConditionDefinition conditionD8) : IMagicEffectInitiatedByMe, IMagicEffectFinishedByMe
    {
        private static bool IsManeuver(CharacterAction action)
        {
            return action.ActionParams.RulesetEffect?.SourceDefinition is FeatureDefinitionPowerSharedPool power &&
                   power.GetUsagePoolPower() == GambitsBuilders.GambitPool;
        }

        // the maneuver is about to resolve: it uses a d8 instead of the Superiority Die
        public IEnumerator OnMagicEffectInitiatedByMe(
            CharacterAction action,
            RulesetEffect activeEffect,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCharacter = attacker.RulesetCharacter;

            if (Gui.Battle == null ||
                !IsManeuver(action) ||
                rulesetCharacter.HasConditionOfType(conditionUsed.Name))
            {
                yield break;
            }

            rulesetCharacter.InflictCondition(
                conditionD8.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionD8.Name,
                0,
                0,
                0);
        }

        // the Superiority Die is not expended
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCharacter = attacker.RulesetCharacter;

            if (!IsManeuver(action) ||
                !rulesetCharacter.HasConditionOfType(conditionD8.Name))
            {
                yield break;
            }

            rulesetCharacter.RemoveAllConditionsOfType(conditionD8.Name);

            var usablePower = PowerProvider.Get(GambitsBuilders.GambitPool, rulesetCharacter);
            var maxUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);

            if (usablePower.remainingUses >= maxUses)
            {
                yield break;
            }

            // cannot call RepayUse() here as a dynamic pool
            usablePower.remainingUses++;

            rulesetCharacter.InflictCondition(
                conditionUsed.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionUsed.Name,
                0,
                0,
                0);

            rulesetCharacter.LogCharacterUsedFeature(feature);
        }
    }

    //
    // Eldritch Knight
    //

    internal static FeatureDefinition BuildImprovedWarMagic()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureMartialSpellShieldImprovedWarMagic")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new AttackReplaceWithSpell())
            .AddToDB();
    }

    private sealed class AttackReplaceWithSpell : IAttackReplaceWithSpell;

    // after Action Surge: teleport up to 30 feet to an unoccupied space you can see
    internal static FeatureDefinition BuildArcaneCharge()
    {
        const string Name = "MartialSpellShieldArcaneCharge";

        var conditionReady = ConditionDefinitionBuilder
            .Create($"Condition{Name}Ready")
            .SetGuiPresentation($"Power{Name}", Category.Feature, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var powerTeleport = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder.MotionForm(MotionForm.MotionType.TeleportToDestination),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionReady, ConditionForm.ConditionOperation.Remove)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.MistyStep)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character => character.HasConditionOfType(conditionReady.Name)))
            .AddToDB();

        var feature = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerTeleport)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeArcaneCharge(conditionReady));

        return feature;
    }

    private sealed class MagicEffectFinishedByMeArcaneCharge(ConditionDefinition conditionReady)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var baseDefinition = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (!baseDefinition || !baseDefinition.Name.StartsWith("PowerFighterActionSurge"))
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionReady.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionReady.Name,
                0,
                0,
                0);
        }
    }

    //
    // Psi Warrior (the mod's Force Knight)
    //

    private const string PsionicInitiate = "PowerMartialForceKnightPsionicInitiate";

    // Psionic Energy Dice: 4 at level 3, 6 at 5, 8 at 9, 8 at 11, 10 at 13 and 12 at 17 (the die size is
    // switched in MartialForceKnight)
    internal static FeatureDefinition[] BuildPsionicEnergyDice(FeatureDefinitionPower pool)
    {
        return
        [
            Build(pool, 3, 1),
            Build(pool, 5, 2),
            Build(pool, 9, 2),
            Build(pool, 13, 2),
            Build(pool, 17, 2)
        ];

        static FeatureDefinition Build(FeatureDefinitionPower power, int level, int dice)
        {
            return FeatureDefinitionPowerUseModifierBuilder
                .Create($"PowerUseModifierMartialForceKnightPsionicInitiate2024{level:00}")
                .SetGuiPresentationNoContent(true)
                .SetFixedValue(power, dice)
                .AddToDB();
        }
    }

    internal static int[] PsionicEnergyDiceLevels2024 => [3, 5, 9, 13, 17];

    // Guarded Mind: Resistance to Psychic damage and a Psionic Energy Die ends Charmed and Frightened
    internal static FeatureDefinition BuildGuardedMind()
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureMartialForceKnightGuardedMind")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        feature.AddCustomSubFeatures(new CharacterTurnStartListenerGuardedMind(feature));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialForceKnightGuardedMind")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(FeatureDefinitionDamageAffinitys.DamageAffinityPsychicResistance, feature)
            .AddToDB();
    }

    private sealed class CharacterTurnStartListenerGuardedMind(FeatureDefinition feature) : ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                return;
            }

            var conditions = rulesetCharacter.AllConditions
                .Where(x =>
                    x.ConditionDefinition.IsSubtypeOf(RuleDefinitions.ConditionCharmed) ||
                    x.ConditionDefinition.IsSubtypeOf(RuleDefinitions.ConditionFrightened))
                .ToList();

            if (conditions.Count == 0)
            {
                return;
            }

            var power = SubclassEditionInventor.Find<FeatureDefinitionPower>(PsionicInitiate);

            if (rulesetCharacter.GetRemainingPowerUses(power) == 0)
            {
                return;
            }

            rulesetCharacter.UpdateUsageForPower(power, 1);

            foreach (var condition in conditions)
            {
                rulesetCharacter.RemoveCondition(condition);
            }

            rulesetCharacter.LogCharacterUsedFeature(feature);
        }
    }

    //
    // Psi Warrior: Protective Field. When you or another creature you can see within 30 feet of you takes damage,
    // you can take a Reaction to expend one Psionic Energy Die, roll it and reduce the damage by the number rolled
    // plus your Intelligence modifier (minimum of 1)
    //

    //
    // Psi Warrior: Telekinetic Movement. As a Magic action, one willing creature other than you that you can see within
    // 30 feet is transported up to 30 feet to an unoccupied space you can see. Once you take this action, you can't do so
    // again until you finish a Short or Long Rest unless you expend a Psionic Energy Die (no action required). Loose
    // objects can't be moved: the game has no hook to relocate items on the ground (checked: nothing in the mod or the
    // game's targeting accepts an item as a target of a power), so only creatures are supported
    //

    internal static FeatureDefinitionFeatureSet BuildTelekineticMovement(FeatureDefinitionPower pool)
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerMartialForceKnightTelekineticMovement2024")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainSunHeraldOfTheSun)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetParticleEffectParameters(SpellDefinitions.MistyStep)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new TelekineticMovementBehavior());

        var powerRestore = FeatureDefinitionPowerSharedPoolBuilder
            .Create("PowerMartialForceKnightTelekineticMovementRestore2024")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainSunHeraldOfTheSun)
            .SetSharedPool(ActivationTime.NoCost, pool)
            .SetShowCasting(false)
            .AddToDB();

        powerRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => c.GetRemainingUsesOfPower(PowerProvider.Get(power, c)) == 0),
            new PowerOrSpellFinishedByMeTelekineticMovementRestore(power));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetMartialForceKnightTelekineticMovement2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power, powerRestore)
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeTelekineticMovementRestore(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            rulesetCharacter.RepayPowerUse(PowerProvider.Get(power, rulesetCharacter));

            yield break;
        }
    }

    private sealed class TelekineticMovementBehavior :
        IFilterTargetingCharacter, ISelectPositionAfterCharacter, IFilterTargetingPosition, IPowerOrSpellFinishedByMe
    {
        public bool EnforceFullSelection => false;

        public int PositionRange => 12;

        public bool EnforcePositionSelection(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            return true;
        }

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            if (target.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                return false;
            }

            // the creature must be willing, so not a restrained, paralyzed or otherwise helpless one
            var isValid = !target.RulesetCharacter.IsIncapacitated &&
                          !target.RulesetCharacter.HasAnyConditionOfTypeOrSubType(ConditionParalyzed, ConditionRestrained);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&SelfOrTargetCannotAct");
            }

            return isValid;
        }

        // unoccupied spaces that the character can see, up to 30 feet from the target
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            cursorLocationSelectPosition.validPositionsCache.Clear();

            var caster = cursorLocationSelectPosition.ActionParams.ActingCharacter;
            var target = cursorLocationSelectPosition.ActionParams.TargetCharacters[0];
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();
            var visibilityService = ServiceRepository.GetService<IGameLocationVisibilityService>();
            var boxInt = new BoxInt(target.LocationPosition, int3.zero, int3.zero);

            boxInt.Inflate(6);

            foreach (var position in boxInt.EnumerateAllPositionsWithin())
            {
                if (int3.Distance(target.LocationPosition, position) <= 6 &&
                    positioningService.CanPlaceCharacter(target, position, CellHelpers.PlacementMode.Station) &&
                    positioningService.CanCharacterStayAtPosition_Floor(
                        target, position, onlyCheckCellsWithRealGround: false) &&
                    visibilityService.MyIsCellPerceivedByCharacter(position, caster, requireLineOfSight: true))
                {
                    cursorLocationSelectPosition.validPositionsCache.Add(position);
                }

                if (cursorLocationSelectPosition.stopwatch.Elapsed.TotalMilliseconds > 0.5)
                {
                    yield return null;
                }
            }
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var target = action.ActionParams.TargetCharacters[0];
            var position = action.ActionParams.Positions[0];
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();

            target.Pushed = true;
            positioningService.TeleportCharacter(target, position, target.Orientation);
            target.Pushed = false;

            yield break;
        }
    }

    internal const string ProtectiveFieldConditionName = "ConditionMartialForceKnightProtectiveField2024";

    internal static FeatureDefinitionPower BuildProtectiveField(FeatureDefinitionPower pool)
    {
        var condition = ConditionDefinitionBuilder
            .Create(ProtectiveFieldConditionName)
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetConditionType(ConditionType.Beneficial)
            .SetSpecialInterruptions(
                (ConditionInterruption)ExtraConditionInterruption.AfterWasAttacked,
                ConditionInterruption.Damaged,
                ConditionInterruption.AnyBattleTurnEnd)
            .SetPossessive()
            .AddCustomSubFeatures(ProtectiveFieldModifyDamage())
            .AddToDB();

        var power = FeatureDefinitionPowerSharedPoolBuilder
            .Create("PowerMartialForceKnightProtectiveField2024")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, pool)
            .SetShowCasting(false)
            .AddToDB();

        power.AddCustomSubFeatures(new ProtectiveFieldBehavior(power, condition));

        return power;
    }

    private static ModifySustainedDamageHandler ProtectiveFieldModifyDamage()
    {
        return (RulesetCharacter character, ref int damage, string _, bool _, ulong _, RollInfo _) =>
        {
            if (!character.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, ProtectiveFieldConditionName, out var activeCondition))
            {
                return;
            }

            damage -= Math.Min(damage, activeCondition.Amount);
        };
    }

    private sealed class ProtectiveFieldBehavior(FeatureDefinitionPower power, ConditionDefinition condition)
        : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        public int HandlerPriority => 20;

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
            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                defender.RulesetCharacter == null)
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return HandleReaction(battleManager, attacker, defender, helper);
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            if (defender.RulesetCharacter == null)
            {
                yield break;
            }

            var effectDescription = savingThrowData.EffectDescription;
            var canForceHalfDamage = attacker != null
                                     && savingThrowData.SourceDefinition is SpellDefinition spell
                                     && attacker.RulesetCharacter.CanForceHalfDamage(spell);
            var hasSpecialHalfDamage =
                defender.RulesetCharacter.HasSpecialHalfDamage(effectDescription.SavingThrowAbility);

            if (!effectDescription.HasNotNegatedDamageForm(savingThrowData, canForceHalfDamage, hasSpecialHalfDamage))
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return HandleReaction(battleManager, helper, defender, helper);
        }

        private IEnumerator HandleReaction(
            GameLocationBattleManager battleManager,
            GameLocationCharacter waiter,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                helper.IsOppositeSide(defender.Side) ||
                !helper.CanReact() ||
                (helper != defender && (!helper.IsWithinRange(defender, 6) || !helper.CanPerceiveTarget(defender))) ||
                // must use GetRemainingPowerUses as a shared pool power
                rulesetHelper.GetRemainingPowerUses(power) == 0 ||
                defender.RulesetCharacter.HasConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(power, rulesetHelper);

            yield return helper.MyReactToSpendPower(
                usablePower,
                waiter,
                "ProtectiveField",
                "SpendPowerProtectiveFieldDescription".Formatted(Category.Reaction, defender.Name, helper.Name),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieType = MartialForceKnight.GetForcePoweredStrikeSize(rulesetHelper);
                var roll = rulesetHelper.RollDie(dieType, RollContext.None, false, AdvantageType.None, out _, out _);
                var intMod = AttributeDefinitions.ComputeAbilityScoreModifier(
                    rulesetHelper.TryGetAttributeValue(AttributeDefinitions.Intelligence));
                var reduction = Math.Max(1, roll + intMod);
                var activeCondition = RulesetCondition.CreateCondition(defender.Guid, condition);

                activeCondition.sourceGuid = rulesetHelper.Guid;
                activeCondition.Amount = reduction;

                rulesetHelper.LogCharacterUsedFeature(power);
                defender.RulesetCharacter.AddConditionOfCategory(AttributeDefinitions.TagEffect, activeCondition);
            }
        }
    }
}
