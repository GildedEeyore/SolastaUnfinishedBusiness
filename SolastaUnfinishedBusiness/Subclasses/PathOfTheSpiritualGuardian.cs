using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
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

namespace SolastaUnfinishedBusiness.Subclasses;

// Path of the Spiritual Guardian (2024 tabletop, World of Warcraft), Barbarian subclass
[UsedImplicitly]
public sealed class PathOfTheSpiritualGuardian : AbstractSubclass
{
    private const string Name = "PathOfTheSpiritualGuardian";
    private const string SpiritsFuryKey = "SpiritsFuryUsed";

    public PathOfTheSpiritualGuardian()
    {
        // LEVEL 03

        // Spiritual Protectors (Tier 2: the effect is chosen with a free power while raging and applies to every hit)

        var conditionDistracted = ConditionDefinitionBuilder
            .Create($"Condition{Name}Distracted")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDistracted)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}Distracted")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Disadvantage)
                    .SetSituationalContext(ExtraSituationalContext.IsNotConditionSource)
                    .AddToDB())
            .AddToDB();

        var modes = new List<ConditionDefinition>();
        var subPowers = new List<FeatureDefinitionPower>();

        AddMode("Distract", ConditionDefinitions.ConditionDistracted,
            new RageHelpers.ApplyConditionOnHit(conditionDistracted, (int)ExtraTurnOccurenceType.StartOfSourceTurn));
        AddMode("Hinder", ConditionDefinitions.ConditionSlowed, new ExtraMastery(MasteryProperty.Slow));

        foreach (var (type, damageType) in new[]
                     { ("Cold", DamageTypeCold), ("Fire", DamageTypeFire), ("Lightning", DamageTypeLightning) })
        {
            AddMode($"Strike{type}", ConditionDefinitions.ConditionBlessed,
                FeatureDefinitionAdditionalDamageBuilder
                    .Create($"AdditionalDamage{Name}Strike{type}")
                    .SetGuiPresentationNoContent(true)
                    .SetNotificationTag("SpiritualProtectors")
                    .SetDamageDice(DieType.D4, 1)
                    .SetSpecificDamageType(damageType)
                    .AddCustomSubFeatures(ClassHolder.Barbarian)
                    .AddToDB());
        }

        foreach (var mode in modes)
        {
            mode.cancellingConditions.AddRange(modes.Where(x => x != mode));
        }

        var powerSpiritualProtectors = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SpiritualProtectors")
            .SetGuiPresentation(Category.Feature, Bless)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(ValidatorsValidatePowerUse.IsRaging)
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerSpiritualProtectors, true, subPowers);

        // LEVEL 06

        // Spirit Shield

        var conditionSpiritShield = ConditionDefinitionBuilder
            .Create($"Condition{Name}SpiritShield")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ExtraConditionInterruption.AfterWasAttacked)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddFeatures(
                FeatureDefinitionReduceDamageBuilder
                    .Create($"ReduceDamage{Name}SpiritShield")
                    .SetGuiPresentationNoContent(true)
                    .SetAlwaysActiveReducedDamage(
                        (_, defender) =>
                            defender.RulesetActor.ConditionsByCategory
                                .SelectMany(x => x.Value)
                                .FirstOrDefault(x => x.ConditionDefinition.Name == $"Condition{Name}SpiritShield")!
                                .Amount)
                    .AddToDB())
            .AddToDB();

        var featureSpiritShield = FeatureDefinitionBuilder
            .Create($"Feature{Name}SpiritShield")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TryAlterOutcomeAttackSpiritShield(conditionSpiritShield))
            .AddToDB();

        // LEVEL 10

        // Consult the Spirits (Tier 2: Augury and Clairvoyance don't exist in the game, Detect Magic and
        // Detect Evil and Good are the closest divinations)

        var powerConsultPool = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ConsultTheSpiritsPool")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var powerConsultMagic = BuildConsult(powerConsultPool, DetectMagic);
        var powerConsultEvil = BuildConsult(powerConsultPool, DetectEvilAndGood);

        var featureSetConsult = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ConsultTheSpirits")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerConsultPool, powerConsultMagic, powerConsultEvil)
            .AddToDB();

        // LEVEL 14

        // Spirits' Fury

        var featureSpiritsFury = FeatureDefinitionBuilder
            .Create($"Feature{Name}SpiritsFury")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedByMeSpiritsFury())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PathOfTheSpiritualGuardian, 256))
            .AddFeaturesAtLevel(3, powerSpiritualProtectors)
            .AddFeaturesAtLevel(6, featureSpiritShield)
            .AddFeaturesAtLevel(10, featureSetConsult)
            .AddFeaturesAtLevel(14, featureSpiritsFury)
            .AddToDB();

        return;

        void AddMode(string mode, ConditionDefinition sprite, object feature)
        {
            var condition = ConditionDefinitionBuilder
                .Create($"Condition{Name}{mode}")
                .SetGuiPresentation(Category.Condition, sprite)
                .SetPossessive()
                .SetSpecialInterruptions(ExtraConditionInterruption.SourceRageStop)
                .AddToDB();

            if (feature is FeatureDefinition definition)
            {
                condition.Features.Add(definition);
            }
            else
            {
                condition.AddCustomSubFeatures(feature);
            }

            modes.Add(condition);

            subPowers.Add(FeatureDefinitionPowerBuilder
                .Create($"Power{Name}{mode}")
                .SetGuiPresentation(Category.Feature, Bless, hidden: true)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Permanent)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB());
        }
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Barbarian;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceBarbarianPrimalPath;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionPower BuildConsult(FeatureDefinitionPower pool, SpellDefinition spell)
    {
        return FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}ConsultTheSpirits{spell.Name}")
            .SetGuiPresentation(spell.GuiPresentation)
            .SetSharedPool(ActivationTime.Action, pool)
            .SetEffectDescription(EffectDescriptionBuilder.Create(spell.EffectDescription).Build())
            .AddToDB();
    }

    private sealed class ExtraMastery(MasteryProperty mastery) : IExtraWeaponMasteryProvider
    {
        public MasteryProperty[] GetExtraMasteries(RulesetCharacter character, RulesetAttackMode attackMode)
        {
            return [mastery];
        }
    }

    private sealed class TryAlterOutcomeAttackSpiritShield(ConditionDefinition conditionDefinition)
        : ITryAlterOutcomeAttack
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
            var rulesetHelper = helper.RulesetCharacter;

            if (helper == defender ||
                helper.IsOppositeSide(defender.Side) ||
                !helper.CanReact() ||
                !helper.CanPerceiveTarget(defender) ||
                !helper.IsWithinRange(defender, 6) ||
                !rulesetHelper.HasConditionOfTypeOrSubType(ConditionRaging))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "SpiritShield",
                "CustomReactionSpiritShieldDescription".Formatted(Category.Reaction, defender.Name, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var reducedDamage = 0;

                for (var i = 0; i < RageHelpers.RageDamage(rulesetHelper); i++)
                {
                    reducedDamage += rulesetHelper.RollDie(
                        DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);
                }

                defender.RulesetActor.InflictCondition(
                    conditionDefinition.Name,
                    DurationType.Round,
                    0,
                    TurnOccurenceType.StartOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetHelper.Guid,
                    rulesetHelper.CurrentFaction.Name,
                    1,
                    conditionDefinition.Name,
                    reducedDamage,
                    0,
                    0);
            }
        }
    }

    // when a melee attack roll is 18 to 20, one additional attack with the same weapon (once per turn)
    private sealed class PhysicalAttackFinishedByMeSpiritsFury : IPhysicalAttackFinishedByMe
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
            if (action is not CharacterActionAttack { AttackRoll: >= 18 } ||
                attackMode == null ||
                !ValidatorsWeapon.IsMelee(attackMode) ||
                !attacker.OnceInMyTurnIsValid(SpiritsFuryKey) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            attacker.UsedSpecialFeatures.TryAdd(SpiritsFuryKey, 1);

            attacker.MyExecuteActionAttack(
                ActionDefinitions.Id.AttackFree,
                defender,
                attackMode,
                new ActionModifier());
        }
    }
}
