using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using TA;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Player's Handbook Light Domain (on the Sun domain) and Trickery Domain (on the Mischief domain)
internal static class SubclassEditionCleric
{
    private const string Sun = "DomainSun";
    private const string Mischief = "DomainMischief";

    //
    // LIGHT
    //

    // Radiance of the Dawn: Channel Divinity, 30-foot Emanation, dispels magical Darkness and deals
    // 2d10 + Cleric level Radiant damage (Constitution save for half)

    internal static FeatureDefinition BuildRadianceOfTheDawn()
    {
        var sprite = Sprites.GetSprite("PowerRadianceOfTheDawn", Resources.PowerRadianceOfTheDawn, 128);

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Sun}RadianceOfTheDawn")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeRadiant, 2, DieType.D10)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetCounterForm(CounterForm.CounterType.RemoveDarkness, 3, 10, false, false)
                            .Build())
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerDomainSunHeraldOfTheSun)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new ModifyEffectDescriptionRadianceOfTheDawn(power));

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Sun}RadianceOfTheDawn")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionRadianceOfTheDawn(FeatureDefinitionPower power)
        : IModifyEffectDescription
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
            var damageForm = effectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage)?.DamageForm;

            if (damageForm != null)
            {
                damageForm.BonusDamage = character.GetClassLevel(Cleric);
            }

            return effectDescription;
        }
    }

    // Warding Flare: Reaction, Disadvantage on an attack roll of a creature within 30 feet, Wisdom modifier uses
    // per Long Rest. Improved Warding Flare (level 6): uses come back on a Short Rest too and the target of the
    // attack gains 2d6 + Wisdom modifier Temporary Hit Points

    internal static FeatureDefinition BuildWardingFlare()
    {
        var sprite = Sprites.GetSprite("PowerWardingFlare", Resources.PowerWardingFlare, 128);

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Sun}WardingFlare")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetShowCasting(false)
            .AddToDB();

        var powerImproved = FeatureDefinitionPowerBuilder
            .Create($"Power{Sun}WardingFlareImproved")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.ShortRest, AttributeDefinitions.Wisdom)
            .SetShowCasting(false)
            .SetOverriddenPower(power)
            .AddToDB();

        var behavior = new TryAlterOutcomeAttackWardingFlare(power, powerImproved);

        power.AddCustomSubFeatures(ModifyPowerVisibility.Hidden, behavior);
        powerImproved.AddCustomSubFeatures(ModifyPowerVisibility.Hidden);

        WardingFlarePower = power;
        WardingFlarePowerImproved = powerImproved;

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Sun}WardingFlare")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    internal static FeatureDefinition BuildImprovedWardingFlare()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Sun}ImprovedWardingFlare")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(WardingFlarePowerImproved)
            .AddToDB();
    }

    internal static FeatureDefinitionPower WardingFlarePower;
    internal static FeatureDefinitionPower WardingFlarePowerImproved;

    private sealed class TryAlterOutcomeAttackWardingFlare(
        FeatureDefinitionPower power,
        FeatureDefinitionPower powerImproved) : ITryAlterOutcomeAttack
    {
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
            var rulesetHelper = helper.RulesetCharacter;

            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.IsOppositeSide(helper.Side) ||
                !helper.CanReact() ||
                !helper.IsWithinRange(attacker, 6) ||
                !helper.CanPerceiveTarget(attacker) ||
                ComputeAdvantage(actionModifier.AttackAdvantageTrends) == AdvantageType.Disadvantage)
            {
                yield break;
            }

            var improved = rulesetHelper.GetClassLevel(Cleric) >= 6;
            var activePower = improved ? powerImproved : power;
            var usablePower = PowerProvider.Get(activePower, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "WardingFlare",
                "CustomReactionWardingFlareDescription".Formatted(Category.Reaction, attacker.Name, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetHelper.UpdateUsageForPower(activePower, 1);
                rulesetHelper.LogCharacterUsedPower(activePower);

                var attackRoll = action.AttackRoll;
                var outcome = action.AttackRollOutcome;
                var rollCaption = outcome == RollOutcome.CriticalSuccess
                    ? "Feedback/&RollAttackCriticalSuccessTitle"
                    : "Feedback/&RollAttackSuccessTitle";
                var rulesetAttacker = attacker.RulesetCharacter;

                int roll;
                int toHitBonus;
                int successDelta;

                actionModifier.AttackAdvantageTrends.Add(
                    new TrendInfo(-1, FeatureSourceType.Power, activePower.Name, activePower));

                if (attackMode != null)
                {
                    toHitBonus = attackMode.ToHitBonus + actionModifier.AttackRollModifier;
                    roll = rulesetAttacker.RollAttack(
                        toHitBonus,
                        defender.RulesetActor,
                        attackMode.SourceDefinition,
                        attackMode.ToHitBonusTrends,
                        false,
                        actionModifier.AttackAdvantageTrends,
                        attackMode.Ranged,
                        false,
                        actionModifier.AttackRollModifier,
                        out outcome,
                        out successDelta,
                        -1,
                        true);
                }
                else if (rulesetEffect != null)
                {
                    toHitBonus = rulesetEffect.MagicAttackBonus + actionModifier.AttackRollModifier;
                    roll = rulesetAttacker.RollMagicAttack(
                        rulesetEffect,
                        defender.RulesetActor,
                        rulesetEffect.GetEffectSource(),
                        actionModifier.AttacktoHitTrends,
                        actionModifier.AttackAdvantageTrends,
                        false,
                        actionModifier.AttackRollModifier,
                        out outcome,
                        out successDelta,
                        -1,
                        true);
                }
                // should never happen
                else
                {
                    return;
                }

                var sign = toHitBonus >= 0 ? "+" : string.Empty;

                rulesetHelper.LogCharacterUsedFeature(
                    activePower,
                    "Feedback/&TriggerRerollLine",
                    false,
                    (ConsoleStyleDuplet.ParameterType.Base, $"{attackRoll}{sign}{toHitBonus}"),
                    (ConsoleStyleDuplet.ParameterType.FailedRoll,
                        Gui.Format(rollCaption, $"{attackRoll + toHitBonus}")));

                action.AttackRollOutcome = outcome;
                action.AttackSuccessDelta = successDelta;
                action.AttackRoll = roll;

                if (!improved || defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetDefender)
                {
                    return;
                }

                var temporaryHitPoints = RollDie(DieType.D6, AdvantageType.None, out _, out _) +
                                         RollDie(DieType.D6, AdvantageType.None, out _, out _) +
                                         rulesetHelper.TryGetAbilityModifier(AttributeDefinitions.Wisdom);

                rulesetDefender.ReceiveTemporaryHitPoints(
                    System.Math.Max(0, temporaryHitPoints), DurationType.UntilLongRest, 0,
                    TurnOccurenceType.StartOfTurn, rulesetHelper.Guid);
            }
        }
    }

    // Corona of Light (level 17): bright light 60 feet, dim light 30 feet more for 1 minute. Enemies in the bright
    // light have Disadvantage on the saving throws against Radiance of the Dawn and Fire or Radiant spells

    private const string CoronaConditionName = $"Condition{Sun}CoronaOfLight";

    internal static FeatureDefinition BuildCoronaOfLight()
    {
        var sprite = Sprites.GetSprite("PowerCoronaOfLight", Resources.PowerCoronaOfLight, 128);
        var lightForm = SpellDefinitions.Light.EffectDescription.EffectForms
            .First(x => x.FormType == EffectForm.EffectFormType.LightSource).LightSourceForm;

        var conditionCorona = ConditionDefinitionBuilder
            .Create(CoronaConditionName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionLightSensitive)
            .SetPossessive()
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Sun}CoronaOfLight")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesAbilityBonus(ActivationTime.Action, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionCorona),
                        EffectFormBuilder
                            .Create()
                            .SetLightSourceForm(
                                LightSourceType.Basic, 12, 6, lightForm.color, lightForm.graphicsPrefabReference,
                                true, true)
                            .Build())
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerDomainSunHeraldOfTheSun)
                    .Build())
            .AddToDB();

        _conditionCorona = conditionCorona;

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Sun}CoronaOfLight")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private static ConditionDefinition _conditionCorona;

    // Called from the saving throw roll (see RulesetActorExtensions.MyRollSavingThrow), so it covers every effect
    // that asks for a saving throw: spells (RulesetEffectSpell) and powers (RulesetEffectPower) alike. The caster's
    // enemies within 60 feet have Disadvantage on the saving throw against Radiance of the Dawn and any spell that
    // deals Fire or Radiant damage while Corona of Light is active
    internal static void OnSavingThrowCoronaOfLight(
        RulesetActor rulesetActorCaster,
        RulesetActor rulesetActorTarget,
        BaseDefinition sourceDefinition,
        List<TrendInfo> advantageTrends,
        List<EffectForm> effectForms)
    {
        if (_conditionCorona == null ||
            rulesetActorCaster is not RulesetCharacter caster ||
            rulesetActorTarget is not RulesetCharacter target ||
            !caster.HasConditionOfType(_conditionCorona.Name))
        {
            return;
        }

        var forms = effectForms is { Count: > 0 }
            ? effectForms
            : (sourceDefinition as IMagicEffect)?.EffectDescription?.EffectForms;

        var isRadiance = sourceDefinition.Name == $"Power{Sun}RadianceOfTheDawn";
        var isFireOrRadiant = sourceDefinition is SpellDefinition &&
                              forms != null &&
                              forms.Any(x =>
                                  x.FormType == EffectForm.EffectFormType.Damage &&
                                  x.DamageForm.DamageType is DamageTypeFire or DamageTypeRadiant);

        if (!isRadiance && !isFireOrRadiant)
        {
            return;
        }

        var gameLocationCaster = GameLocationCharacter.GetFromActor(caster);
        var gameLocationTarget = GameLocationCharacter.GetFromActor(target);

        if (gameLocationCaster == null ||
            gameLocationTarget == null ||
            !gameLocationCaster.IsOppositeSide(gameLocationTarget.Side) ||
            !gameLocationCaster.IsWithinRange(gameLocationTarget, 12))
        {
            return;
        }

        advantageTrends.Add(new TrendInfo(-1, FeatureSourceType.Condition, _conditionCorona.Name, _conditionCorona));
    }

    //
    // TRICKERY
    //

    private const string ProxyName = $"Proxy{Mischief}InvokeDuplicity";
    private const string BlessingName = $"Power{Mischief}BlessingOfTheTrickster";

    // Blessing of the Trickster: Magic action, Advantage on Dexterity (Stealth) checks until a Long Rest or until
    // the feature is used again

    internal static FeatureDefinition BuildBlessingOfTheTrickster()
    {
        var sprite = Sprites.GetSprite("PowerBlessingOfTheTrickster", Resources.PowerBlessingOfTheTrickster, 128);

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Mischief}BlessingOfTheTrickster")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .AddFeatures(
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create($"AbilityCheckAffinity{Mischief}BlessingOfTheTrickster")
                    .SetGuiPresentation($"Condition{Mischief}BlessingOfTheTrickster", Category.Condition,
                        Gui.NoLocalization)
                    .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage,
                        abilityProficiencyPairs: (AttributeDefinitions.Dexterity, SkillDefinitions.Stealth))
                    .AddToDB())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create(BlessingName)
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.UntilLongRest)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(SpellDefinitions.PassWithoutTrace)
                    .Build())
            .AddCustomSubFeatures(new LimitEffectInstances("BlessingOfTheTrickster", _ => 1))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Mischief}BlessingOfTheTrickster")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private static GameLocationCharacter GetIllusion(RulesetCharacter caster)
    {
        var proxy = caster?.ControlledEffectProxies.FirstOrDefault(x => x.EffectProxyDefinition.Name == ProxyName);

        return proxy == null ? null : GameLocationCharacter.GetFromActor(proxy);
    }

    // Invoke Duplicity: Bonus Action and a Channel Divinity use create an illusion of yourself. The game can't copy
    // the Cleric's looks onto a proxy, so it is shown as the spectral guardian figure of Guardian of Faith.
    // Distract: Advantage on attacks against a creature that has both you and the illusion within 5 feet.
    // Move Illusion: a Bonus Action that places the same illusion up to 30 feet away (the 1 minute isn't reset).
    // Trickster's Transposition (level 6): swap places with the illusion.
    // Improved Duplicity (level 17): allies get Advantage too, and the illusion's end heals the most injured creature
    // within 5 feet of you or of the illusion

    private static int3 _illusionPosition;
    private static int3 _casterPositionBeforeSwap;
    private static int _transpositionReady;

    private static void MoveIllusion(GameLocationCharacter illusion, int3 position)
    {
        var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();

        positioningService.PlaceCharacter(illusion, position, LocationDefinitions.Orientation.North);
        _illusionPosition = position;
    }

    internal static FeatureDefinition BuildInvokeDuplicity()
    {
        var sprite = Sprites.GetSprite("PowerInvokeDuplicity", Resources.PowerInvokeDuplicity, 128);

        var proxy = EffectProxyDefinitionBuilder
            .Create(GetDefinition<EffectProxyDefinition>("ProxyGuardianOfFaith"), ProxyName)
            .SetGuiPresentation(Category.Proxy, Gui.NoLocalization, sprite)
            .SetPortrait(sprite)
            .SetCanMove(false, false)
            .SetAdditionalFeatures()
            .AddToDB();

        // the illusion can't attack and is intangible: it doesn't occupy its space
        proxy.actionId = Id.NoAction;
        proxy.freeActionId = Id.NoAction;
        proxy.firstAttackIsFree = false;
        proxy.impactsPlacement = false;

        var conditionIllusion = ConditionDefinitionBuilder
            .Create($"Condition{Mischief}InvokeDuplicity")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlurred)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        // only to give the Move Illusion power an effect form
        var conditionMoved = ConditionDefinitionBuilder
            .Create($"Condition{Mischief}InvokeDuplicityMoved")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{Mischief}InvokeDuplicity")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        var behavior = new CustomBehaviorInvokeDuplicity(conditionIllusion);

        feature.AddCustomSubFeatures(behavior);
        conditionIllusion.AddCustomSubFeatures(new ConditionRemovedIllusion());

        var powerInvoke = FeatureDefinitionPowerBuilder
            .Create($"Power{Mischief}InvokeDuplicity")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder.Create().SetSummonEffectProxyForm(proxy).Build(),
                        EffectFormBuilder.ConditionForm(
                            conditionIllusion, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(SpellDefinitions.MirrorImage)
                    .Build())
            .AddCustomSubFeatures(
                new LimitEffectInstances("DomainMischiefIllusion", _ => 1),
                SkipEffectRemovalOnLocationChange.Always,
                behavior)
            .AddToDB();

        var powerMove = FeatureDefinitionPowerBuilder
            .Create($"Power{Mischief}InvokeDuplicityMove")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            conditionMoved, ConditionForm.ConditionOperation.Add, true, true))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c => GetIllusion(c) != null),
                new FilterTargetingPositionMove(),
                behavior)
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Mischief}InvokeDuplicity")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerInvoke, powerMove, feature)
            .AddToDB();
    }

    private sealed class CustomBehaviorInvokeDuplicity(ConditionDefinition conditionIllusion)
        : IModifyAttackActionModifier, IPowerOrSpellFinishedByMe, ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            _transpositionReady = 0;
        }

        // Distract
        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            var illusion = GetIllusion(myself);
            var gameLocationAttacker = GameLocationCharacter.GetFromActor(myself);
            var gameLocationDefender = GameLocationCharacter.GetFromActor(defender);

            if (illusion == null ||
                gameLocationAttacker == null ||
                gameLocationDefender == null ||
                DistanceCalculation.GetDistanceFromCharacters(illusion, gameLocationDefender) > 1 ||
                DistanceCalculation.GetDistanceFromCharacters(gameLocationAttacker, gameLocationDefender) > 1)
            {
                return;
            }

            attackModifier.AttackAdvantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.Condition, conditionIllusion.Name, conditionIllusion));
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var positions = action.ActionParams.Positions;

            if (positions == null || positions.Count == 0)
            {
                yield break;
            }

            if (baseDefinition.Name.EndsWith("InvokeDuplicityMove"))
            {
                var illusion = GetIllusion(actingCharacter.RulesetCharacter);

                if (illusion != null)
                {
                    MoveIllusion(illusion, positions[0]);
                }
            }
            else
            {
                _illusionPosition = positions[0];
            }

            _transpositionReady = 1;
        }
    }

    // the illusion can only be moved 30 feet from where it is
    private sealed class FilterTargetingPositionMove : IFilterTargetingPosition
    {
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            var illusion = GetIllusion(cursorLocationSelectPosition.ActionParams.ActingCharacter.RulesetCharacter);

            yield return cursorLocationSelectPosition.MyComputeValidPositions(
                LocationDefinitions.LightingState.Darkness, 24);

            if (illusion == null)
            {
                yield break;
            }

            var origin = illusion.LocationPosition;
            var tooFar = cursorLocationSelectPosition.validPositionsCache
                .Where(x => int3.Distance(x, origin) > 6)
                .ToList();

            foreach (var position in tooFar)
            {
                cursorLocationSelectPosition.validPositionsCache.Remove(position);
            }
        }
    }

    // Improved Duplicity, Healing Illusion: when the illusion ends (it isn't ending when it is moved), the most
    // injured creature of your side within 5 feet of you or of the illusion regains Hit Points equal to your
    // Cleric level
    private sealed class ConditionRemovedIllusion : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // nothing to do
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var level = target.GetClassLevel(Cleric);
            var cleric = GameLocationCharacter.GetFromActor(target);

            if (level < 17 ||
                cleric == null ||
                !target.HasAnyFeature(ImprovedDuplicityMarker) ||
                target.IsDeadOrDyingOrUnconscious)
            {
                return;
            }

            var candidates = ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                .Where(x =>
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } and not RulesetCharacterEffectProxy &&
                    x.Side == cleric.Side &&
                    (int3.Distance(x.LocationPosition, cleric.LocationPosition) <= 1.5f ||
                     int3.Distance(x.LocationPosition, _illusionPosition) <= 1.5f))
                .OrderBy(x => (float)x.RulesetCharacter.CurrentHitPoints /
                              x.RulesetCharacter.TryGetAttributeValue(AttributeDefinitions.HitPoints))
                .FirstOrDefault();

            (candidates?.RulesetCharacter ?? target).ReceiveHealing(level, true, target.Guid);
        }
    }

    // Improved Duplicity, Shared Distraction: every ally of a Cleric with Improved Duplicity has Advantage on attack
    // rolls against a creature within 5 feet of that Cleric's illusion. Called from the attack modifiers
    // (see GameLocationBattleManagerPatcher)
    internal static void OnAttackComputeModifierSharedDistraction(
        GameLocationCharacter attacker,
        GameLocationCharacter defender,
        ActionModifier attackModifier)
    {
        if (ImprovedDuplicityMarker == null || attacker == null || defender == null)
        {
            return;
        }

        foreach (var ally in ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters)
        {
            if (ally.RulesetCharacter == null ||
                ally.Side != attacker.Side ||
                !ally.RulesetCharacter.HasAnyFeature(ImprovedDuplicityMarker))
            {
                continue;
            }

            var illusion = GetIllusion(ally.RulesetCharacter);

            if (illusion == null || DistanceCalculation.GetDistanceFromCharacters(illusion, defender) > 1)
            {
                continue;
            }

            attackModifier.AttackAdvantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.CharacterFeature, ImprovedDuplicityMarker.Name,
                    ImprovedDuplicityMarker));

            return;
        }
    }

    internal static FeatureDefinition ImprovedDuplicityMarker;

    internal static FeatureDefinition BuildImprovedDuplicity()
    {
        ImprovedDuplicityMarker = FeatureDefinitionBuilder
            .Create($"Feature{Mischief}ImprovedDuplicity")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        return ImprovedDuplicityMarker;
    }

    // Trickster's Transposition (level 6): after creating or moving the illusion you teleport onto its space and
    // the illusion takes the space you left
    internal static FeatureDefinition BuildTransposition()
    {
        var misty = SpellDefinitions.MistyStep;

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Mischief}TricksterTransposition")
            .SetGuiPresentation(Category.Feature, misty)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(misty.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Position)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c => _transpositionReady == 1 && GetIllusion(c) != null),
                new FilterTargetingPositionTransposition(),
                new PowerOrSpellTransposition())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Mischief}TricksterTransposition")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    // the only valid position is the space of the illusion
    private sealed class FilterTargetingPositionTransposition : IFilterTargetingPosition
    {
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            var illusion = GetIllusion(cursorLocationSelectPosition.ActionParams.ActingCharacter.RulesetCharacter);

            cursorLocationSelectPosition.validPositionsCache.Clear();

            if (illusion != null)
            {
                cursorLocationSelectPosition.validPositionsCache.Add(illusion.LocationPosition);
            }

            yield break;
        }
    }

    private sealed class PowerOrSpellTransposition : IPowerOrSpellInitiatedByMe, IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            _casterPositionBeforeSwap = action.ActingCharacter.LocationPosition;

            yield break;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var illusion = GetIllusion(action.ActingCharacter.RulesetCharacter);

            _transpositionReady = 0;

            if (illusion != null)
            {
                MoveIllusion(illusion, _casterPositionBeforeSwap);
            }

            yield break;
        }
    }
}
