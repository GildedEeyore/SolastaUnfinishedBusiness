using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionConditionAffinitys;
using static FeatureDefinitionAttributeModifier;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

// Oath of the Noble Genies (2024, Heroes of Faerun), Paladin subclass
[UsedImplicitly]
public sealed class OathOfTheNobleGenies : AbstractSubclass
{
    internal const string Name = "OathOfTheNobleGenies";

    private static readonly string[] ShieldingTypes =
        [DamageTypeAcid, DamageTypeCold, DamageTypeFire, DamageTypeLightning, DamageTypeThunder];

    private static readonly Dictionary<string, ConditionDefinition> ShieldingConditions = [];

    private static ConditionDefinition _conditionSmiteWindow;
    private static ConditionDefinition _conditionNobleScion;
    private static FeatureDefinitionPower _powerElementalRebuke;
    private static FeatureDefinitionPower _powerNobleScion;

    // total spell slots used by an attacker when its attack started, to notice that a Divine Smite was spent
    private static readonly Dictionary<ulong, int> SlotsAtAttackStart = [];

    public OathOfTheNobleGenies()
    {
        // LEVEL 3

        // Phantasmal Force is intentionally not on this list yet (the spell does not exist in this mod)
        // Elementalism, Gaseous Form and Contact Other Plane are intentionally omitted on request
        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("Subclass/&OathOfTheNobleGeniesTitle", "Feature/&DomainSpellsDescription")
            .SetAutoTag("Oath")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3,
                    SpellsContext.ChromaticOrb,
                    SpellsContext.ThunderousSmite),
                BuildSpellGroup(5, SpellDefinitions.MirrorImage),
                BuildSpellGroup(9, Fly),
                BuildSpellGroup(13, ConjureMinorElementals, SpellsContext.SummonElemental),
                BuildSpellGroup(17, SpellsContext.BanishingSmite))
            .SetSpellcastingClass(CharacterClassDefinitions.Paladin)
            .AddToDB();

        // Elemental Smite

        _conditionSmiteWindow = ConditionDefinitionBuilder
            .Create($"Condition{Name}SmiteWindow")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetSpecialInterruptions(ConditionInterruption.BattleEnd)
            .AddToDB();

        var powerElementalSmite = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalSmite")
            .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ChannelDivinity)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .AddToDB();

        var smiteValidator = new ValidatorsValidatePowerUse(
            c => c.HasConditionOfType(_conditionSmiteWindow));

        powerElementalSmite.AddCustomSubFeatures(smiteValidator);

        var conditionDaoCrush = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionRestrained, $"Condition{Name}DaoCrush")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetFeatures(ConditionDefinitions.ConditionRestrained.Features)
            .AddToDB();

        var powerDao = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}DaoCrush")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, powerElementalSmite)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionDaoCrush))
                    .Build())
            .AddToDB();

        var conditionDjinniEscape = ConditionDefinitionBuilder
            .Create($"Condition{Name}DjinniEscape")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(
                GetDefinition<FeatureDefinitionDamageAffinity>("DamageAffinityBludgeoningResistance"),
                GetDefinition<FeatureDefinitionDamageAffinity>("DamageAffinityPiercingResistance"),
                GetDefinition<FeatureDefinitionDamageAffinity>("DamageAffinitySlashingResistance"),
                GetDefinition<FeatureDefinitionConditionAffinity>("ConditionAffinityGrappledImmunity"),
                ConditionAffinityProneImmunity,
                ConditionAffinityRestrainedmmunity)
            .SetSpecialDuration(DurationType.Round, 2, TurnOccurenceType.EndOfTurn)
            .AddToDB();

        var powerDjinni = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}DjinniEscape")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, powerElementalSmite)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(MistyStep.EffectDescription)
                    .AddEffectForms(EffectFormBuilder.ConditionForm(conditionDjinniEscape))
                    .Build())
            .AddToDB();

        var powerEfreeti = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}EfreetiFury")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, powerElementalSmite)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique, 2)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeFire, 2, DieType.D4))
                    .Build())
            .AddToDB();

        var powerMarid = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MaridSurge")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, powerElementalSmite)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 2)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                        AttributeDefinitions.Charisma)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 3)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionProne, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .Build())
            .AddToDB();

        foreach (var power in new[] { powerDao, powerDjinni, powerEfreeti, powerMarid })
        {
            power.AddCustomSubFeatures(smiteValidator);
        }

        var featureSetElementalSmite = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ElementalSmite")
            .SetGuiPresentation($"Power{Name}ElementalSmite", Category.Feature)
            .AddFeatureSet(powerElementalSmite, powerDao, powerDjinni, powerEfreeti, powerMarid)
            .AddToDB();

        PowerBundle.RegisterPowerBundle(powerElementalSmite, false, powerDao, powerDjinni, powerEfreeti, powerMarid);

        var featureSmiteWatcher = FeatureDefinitionBuilder
            .Create($"Feature{Name}SmiteWatcher")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new SmiteWatcher())
            .AddToDB();

        // Genie's Splendor

        var featureGeniesSplendor = FeatureDefinitionBuilder
            .Create($"Feature{Name}GeniesSplendor")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyAcGeniesSplendor())
            .AddToDB();

        var pointPoolSkill = FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{Name}Skill")
            .SetGuiPresentationNoContent(true)
            .SetPool(HeroDefinitions.PointsPoolType.Skill, 1)
            .RestrictChoices(
                SkillDefinitions.Acrobatics,
                SkillDefinitions.Intimidation,
                SkillDefinitions.Performance,
                SkillDefinitions.Persuasion)
            .AddToDB();

        // LEVEL 7 - Aura of Elemental Shielding

        var shieldingPowers = new List<FeatureDefinitionPower>();

        foreach (var damageType in ShieldingTypes)
        {
            var affinity = damageType switch
            {
                DamageTypeAcid => DamageAffinityAcidResistance,
                DamageTypeCold => DamageAffinityColdResistance,
                DamageTypeFire => DamageAffinityFireResistance,
                DamageTypeLightning => DamageAffinityLightningResistance,
                _ => DamageAffinityThunderResistance
            };

            var condition = ConditionDefinitionBuilder
                .Create($"Condition{Name}Shielding{damageType}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
                .SetPossessive()
                .SetFeatures(affinity)
                .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                .AddToDB();

            ShieldingConditions.Add(damageType, condition);
        }

        foreach (var damageType in ShieldingTypes)
        {
            var forms = ShieldingTypes
                .Where(x => x != damageType)
                .Select(x => EffectFormBuilder.RemoveConditionForm(ShieldingConditions[x]))
                .Append(EffectFormBuilder.ConditionForm(ShieldingConditions[damageType]))
                .ToArray();

            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}Shielding{damageType}")
                .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 10)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 2)
                        .SetRecurrentEffect(
                            RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                        .SetEffectForms(forms)
                        .Build())
                .AddToDB();

            shieldingPowers.Add(power);
        }

        var powerShieldingMaster = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalShielding")
            .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
            .SetUsesFixed(ActivationTime.NoCost)
            .AddToDB();

        // sub powers must be shared pool powers to be bundled
        var shieldingSubPowers = new List<FeatureDefinitionPower>();

        foreach (var damageType in ShieldingTypes)
        {
            var source = shieldingPowers.First(x => x.Name == $"Power{Name}Shielding{damageType}");
            var sub = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"PowerSharedPool{Name}Shielding{damageType}")
                .SetGuiPresentation($"Power{Name}Shielding{damageType}", Category.Feature, hidden: true)
                .SetSharedPool(ActivationTime.NoCost, powerShieldingMaster)
                .SetEffectDescription(source.EffectDescription)
                .AddToDB();

            shieldingSubPowers.Add(sub);
        }

        PowerBundle.RegisterPowerBundle(powerShieldingMaster, false, shieldingSubPowers);

        var featureSetShielding = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ElementalShielding")
            .SetGuiPresentation($"Power{Name}ElementalShielding", Category.Feature)
            .AddFeatureSet(powerShieldingMaster)
            .AddFeatureSet(shieldingSubPowers.ToArray())
            .AddToDB();

        // LEVEL 15 - Elemental Rebuke

        _powerElementalRebuke = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ElementalRebuke")
            .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Charisma)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .AddToDB();

        var featureElementalRebuke = FeatureDefinitionBuilder
            .Create($"Feature{Name}ElementalRebuke")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new PhysicalAttackFinishedOnMeElementalRebuke())
            .AddToDB();

        // LEVEL 20 - Noble Scion

        _conditionNobleScion = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFlying, $"Condition{Name}NobleScion")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
            .SetParentCondition(ConditionDefinitions.ConditionFlying)
            .SetFeatures(FeatureDefinitionMoveModes.MoveModeFly12)
            .AddCustomSubFeatures(new TryAlterOutcomeMinorWish())
            .AddToDB();

        _powerNobleScion = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}NobleScion")
            .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionNobleScion))
                    .Build())
            .AddToDB();

        var powerNobleScionRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}NobleScionRestore")
            .SetGuiPresentation(Category.Feature, PowerPaladinAuraOfProtection)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerNobleScionRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreNobleScion(c, _powerNobleScion)),
            new PowerOrSpellFinishedByMeRestoreNobleScion(_powerNobleScion));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.OathOfTheNobleGenies, 256))
            .AddFeaturesAtLevel(3,
                autoPreparedSpells, featureSetElementalSmite, featureSmiteWatcher, featureGeniesSplendor,
                pointPoolSkill)
            .AddFeaturesAtLevel(7, featureSetShielding)
            .AddFeaturesAtLevel(15, _powerElementalRebuke, featureElementalRebuke)
            .AddFeaturesAtLevel(20, _powerNobleScion, powerNobleScionRestore)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Paladin;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => FeatureDefinitionSubclassChoices
        .SubclassChoicePaladinSacredOaths;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int CountUsedSlots(RulesetCharacter character)
    {
        return character.SpellRepertoires.Sum(x => x.usedSpellsSlots.Values.Sum());
    }

    private static int GetAuraRange(RulesetCharacter paladin)
    {
        return paladin.GetClassLevel(CharacterClassDefinitions.Paladin) >= 18 ? 6 : 2;
    }

    //
    // Elemental Smite: a window opens after a hit that spent a spell slot (a Divine Smite)
    //

    private sealed class SmiteWatcher : IPhysicalAttackInitiatedByMe, IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPhysicalAttackInitiatedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            SlotsAtAttackStart[attacker.Guid] = CountUsedSlots(attacker.RulesetCharacter);

            yield break;
        }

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
                !SlotsAtAttackStart.TryGetValue(attacker.Guid, out var before) ||
                CountUsedSlots(rulesetAttacker) <= before)
            {
                yield break;
            }

            rulesetAttacker.InflictCondition(
                _conditionSmiteWindow.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                _conditionSmiteWindow.Name,
                0,
                0,
                0);
        }
    }

    //
    // Genie's Splendor: unarmored AC also adds the Charisma modifier
    //

    private sealed class ModifyAcGeniesSplendor : IModifyAC
    {
        public void ModifyAC(
            RulesetCharacter owner,
            bool callRefresh,
            bool dryRun,
            FeatureDefinition dryRunFeature,
            RulesetAttribute armorClass)
        {
            if (!ValidatorsCharacter.HasNoArmor(owner))
            {
                return;
            }

            var bonus = AttributeDefinitions.ComputeAbilityScoreModifier(
                owner.TryGetAttributeValue(AttributeDefinitions.Charisma));

            if (bonus == 0)
            {
                return;
            }

            var attributeModifier = RulesetAttributeModifier.BuildAttributeModifier(
                AttributeModifierOperation.Additive, bonus, AttributeDefinitions.TagEffect);

            armorClass.AddModifier(attributeModifier);
            armorClass.ValueTrends.Add(new TrendInfo(
                bonus, FeatureSourceType.CharacterFeature, $"Feature{Name}GeniesSplendor", null,
                attributeModifier));
        }
    }

    //
    // Elemental Rebuke
    //

    private static string GetRebukeDamageType(RulesetCharacter paladin)
    {
        foreach (var pair in ShieldingConditions)
        {
            if (paladin.HasConditionOfType(pair.Value))
            {
                return pair.Key;
            }
        }

        return DamageTypeFire;
    }

    private sealed class PhysicalAttackFinishedOnMeElementalRebuke : IPhysicalAttackFinishedOnMe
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
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                damageAmount <= 0 ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(_powerElementalRebuke, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            var damageType = GetRebukeDamageType(rulesetDefender);

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "OathOfTheNobleGeniesElementalRebuke",
                "CustomReactionOathOfTheNobleGeniesElementalRebukeDescription".Formatted(
                    Category.Reaction, attacker.Name, damageAmount, damageType),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetDefender.UsePower(usablePower);

                // half the damage is turned aside
                rulesetDefender.ReceiveHealing(damageAmount / 2, true, rulesetDefender.Guid);

                var chaMod = AttributeDefinitions.ComputeAbilityScoreModifier(
                    rulesetDefender.TryGetAttributeValue(AttributeDefinitions.Charisma));
                var rolls = new List<int>();
                var damage = rulesetDefender.RollDiceAndSum(DieType.D10, RollContext.None, 2, rolls, false) + chaMod;
                var dc = 8 + chaMod + rulesetDefender.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

                // Dexterity save: half damage on success
                var dexSave = AttributeDefinitions.ComputeAbilityScoreModifier(
                    rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Dexterity));
                var saveRoll = rulesetDefender.RollDie(DieType.D20, RollContext.None, false, AdvantageType.None,
                    out _, out _) + dexSave;

                if (saveRoll >= dc)
                {
                    damage /= 2;
                }

                rulesetAttacker.SustainDamage(
                    Math.Max(0, damage), damageType, false, rulesetDefender.Guid,
                    new RollInfo(DieType.D10, rolls, chaMod), out _);
            }
        }
    }

    //
    // Noble Scion: Minor Wish
    //

    private sealed class TryAlterOutcomeMinorWish : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        public int HandlerPriority => -5;

        private static bool CanHelp(GameLocationCharacter helper, GameLocationCharacter roller)
        {
            var rulesetHelper = helper.RulesetCharacter;

            return rulesetHelper is { IsDeadOrDyingOrUnconscious: false } &&
                   !roller.IsOppositeSide(helper.Side) &&
                   helper.CanReact() &&
                   (helper == roller || helper.IsWithinRange(roller, GetAuraRange(rulesetHelper)));
        }

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            if (action.AttackRollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !CanHelp(helper, attacker))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "OathOfTheNobleGeniesMinorWish",
                "CustomReactionOathOfTheNobleGeniesMinorWishDescription".Formatted(
                    Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                // the attack is re-evaluated from the d20 and the roll modifiers right after this handler runs,
                // so forcing the outcome alone gets overwritten: raise the roll modifier so the hit really lands
                if (action.AttackRoll <= 1)
                {
                    action.AttackSuccessDelta += 2 - action.AttackRoll;
                    action.AttackRoll = 2;
                }

                var needed = Math.Max(0, -action.AttackSuccessDelta);

                attackModifier.AttackRollModifier += needed;
                action.AttackSuccessDelta += needed;
                action.AttackRollOutcome = RollOutcome.Success;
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
            if (savingThrowData.SaveOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !CanHelp(helper, defender))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                helper,
                "OathOfTheNobleGeniesMinorWish",
                "CustomReactionOathOfTheNobleGeniesMinorWishDescription".Formatted(
                    Category.Reaction, defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                savingThrowData.SaveOutcomeDelta = Math.Max(0, savingThrowData.SaveOutcomeDelta);
                savingThrowData.SaveOutcome = RollOutcome.Success;
            }
        }
    }

    private static bool CanRestoreNobleScion(RulesetCharacter character, FeatureDefinitionPower power)
    {
        if (character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) > 0)
        {
            return false;
        }

        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

        if (repertoire == null)
        {
            return false;
        }

        repertoire.GetSlotsNumber(5, out var remaining, out _);

        return remaining > 0;
    }

    private sealed class PowerOrSpellFinishedByMeRestoreNobleScion(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

            if (repertoire == null)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(5);
            character.UpdateUsageForPower(power, -1);
        }
    }
}
