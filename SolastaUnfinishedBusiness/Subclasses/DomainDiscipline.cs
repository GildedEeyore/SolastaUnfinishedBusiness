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
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.CustomUI;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class DomainDiscipline : AbstractSubclass
{
    internal const string Name = "DomainDiscipline";

    private const string HolyBoltReaction = "DisciplineHolyBolt";
    private const int HolyBoltRange = 12; // 60 feet
    private const int MaxVolleySlotLevel = 9;

    // every power that hurls Holy Bolt: the base power and one Ascending Volley power per spell slot level
    private static readonly HashSet<FeatureDefinitionPower> HolyBoltPowers = [];

    // volley power -> the spell slot level it expends
    private static readonly Dictionary<FeatureDefinitionPower, int> VolleySlotLevels = [];

    // attackers whose Holy Bolt hit at least one creature, until the power finishes
    private static readonly HashSet<ulong> HolyBoltHits = [];

    public DomainDiscipline()
    {
        // LEVEL 03 - Discipline Domain Spells

        // Arcane Vigor is a spell of this mod and Circle of Power is the game's "CircleOfMagicalNegation", both with
        // Destructive Wave being this mod's "DivineWrath". Prayer of Mending doesn't exist in the game or in the mod,
        // so Prayer of Healing stands in for it
        var autoPreparedSpellsDomainDiscipline = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Domain")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, GuidingBolt, SpellsContext.ArcaneVigor, MagicWeapon, ShieldOfFaith),
                BuildSpellGroup(5, PrayerOfHealing, ProtectionFromEnergy),
                BuildSpellGroup(7, GuardianOfFaith, Stoneskin),
                BuildSpellGroup(9, GetDefinition<SpellDefinition>("CircleOfMagicalNegation"), SpellsContext.DivineWrath))
            .SetSpellcastingClass(Cleric)
            .AddToDB();

        // LEVEL 03 - Atonement

        var conditionAtonement = ConditionDefinitionBuilder
            .Create($"Condition{Name}Atonement")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetConditionType(ConditionType.Beneficial)
            .SetPossessive()
            .AddToDB();

        var featureAtonement = FeatureDefinitionBuilder
            .Create($"Feature{Name}Atonement")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 03 - Holy Bolt

        var powerHolyBolt = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyBolt")
            .SetGuiPresentation(Category.Feature, GuidingBolt)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetUseSpellAttack()
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(BuildHolyBoltEffect(TargetType.IndividualsUnique, 1))
            .AddToDB();

        HolyBoltPowers.Add(powerHolyBolt);

        // LEVEL 06 - Luminous Barrier

        var resistances = new[]
            {
                DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeForce,
                DamageTypeLightning, DamageTypeNecrotic, DamageTypePiercing, DamageTypePoison, DamageTypePsychic,
                DamageTypeRadiant, DamageTypeSlashing, DamageTypeThunder
            }
            .Select(damageType => FeatureDefinitionDamageAffinityBuilder
                .Create($"DamageAffinity{Name}LuminousBarrier{damageType}")
                .SetGuiPresentationNoContent(true)
                .SetDamageType(damageType)
                .SetDamageAffinityType(DamageAffinityType.Resistance)
                .AddToDB())
            .ToArray();

        // the resistance only applies while the creature still has Temporary Hit Points
        resistances[0].AddCustomSubFeatures(new ModifyDamageAffinityLuminousBarrier(resistances));

        var conditionLuminousBarrier = ConditionDefinitionBuilder
            .Create($"Condition{Name}LuminousBarrier")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShieldedByFaith)
            .SetConditionType(ConditionType.Beneficial)
            .SetPossessive()
            .SetFeatures(resistances)
            .AddToDB();

        var powerLuminousBarrier = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}LuminousBarrier")
            .SetGuiPresentation(Category.Feature, ShieldOfFaith)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetParticleEffectParameters(ShieldOfFaith)
                    .Build())
            .AddToDB();

        // the behaviors live on the Atonement feature, which every Discipline cleric has from level 3
        featureAtonement.AddCustomSubFeatures(
            new CustomBehaviorAtonement(conditionAtonement),
            new CustomBehaviorHolyBolt(),
            new CustomBehaviorLuminousBarrier(powerLuminousBarrier, conditionAtonement, conditionLuminousBarrier),
            new CustomBehaviorAscendingVolley());

        // LEVEL 17 - Ultimate Penitence

        var conditionAscendingStep = ConditionDefinitionBuilder
            .Create($"Condition{Name}AscendingStep")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        // 30 feet to an unoccupied space, once per turn while Holy Bolt is available
        var powerAscendingStep = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AscendingStep")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder.MotionForm(MotionForm.MotionType.TeleportToDestination),
                        EffectFormBuilder.AddConditionForm(conditionAscendingStep, true, true))
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character =>
                    GetClericLevel(character) >= 17 &&
                    !character.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect,
                        conditionAscendingStep.Name) &&
                    character.GetRemainingUsesOfPower(PowerProvider.Get(powerHolyBolt, character)) > 0))
            .AddToDB();

        var volleyPowers = new List<FeatureDefinitionPower>();

        for (var slotLevel = 1; slotLevel <= MaxVolleySlotLevel; slotLevel++)
        {
            var localSlotLevel = slotLevel;
            var powerVolley = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"Power{Name}AscendingVolley{slotLevel}")
                .SetGuiPresentation(Category.Feature, GuidingBolt)
                .SetSharedPool(ActivationTime.BonusAction, powerHolyBolt)
                .SetUseSpellAttack()
                .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
                .SetEffectDescription(BuildHolyBoltEffect(TargetType.Individuals, 1 + slotLevel))
                // required as in a feature set of the subclass
                .AddCustomSubFeatures(
                    ClassHolder.Cleric,
                    new ModifyPowerVisibility((character, power, actionType) =>
                        ModifyPowerVisibility.Default.IsVisible(character, power, actionType) &&
                        HasSpellSlot(character, localSlotLevel)),
                    new ValidatorsValidatePowerUse(character => HasSpellSlot(character, localSlotLevel)))
                .AddToDB();

            HolyBoltPowers.Add(powerVolley);
            VolleySlotLevels.Add(powerVolley, slotLevel);
            volleyPowers.Add(powerVolley);
        }

        var featureSetUltimatePenitence = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}UltimatePenitence")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerAscendingStep)
            .AddFeatureSet(volleyPowers.ToArray())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.DomainDiscipline, 256))
            .AddFeaturesAtLevel(3, autoPreparedSpellsDomainDiscipline, featureAtonement, powerHolyBolt)
            .AddFeaturesAtLevel(6, powerLuminousBarrier)
            .AddFeaturesAtLevel(10, PowerClericDivineInterventionCleric)
            .AddFeaturesAtLevel(17, featureSetUltimatePenitence)
            .AddFeaturesAtLevel(20, Level20SubclassesContext.PowerClericDivineInterventionImprovementCleric)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => Cleric;

    internal override CharacterSubclassDefinition Subclass { get; }

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override FeatureDefinitionSubclassChoice SubclassChoice { get; }

    internal override DeityDefinition DeityDefinition => GetDefinition<DeityDefinition>("Misaye");

    private static EffectDescription BuildHolyBoltEffect(TargetType targetType, int targetParameter)
    {
        return EffectDescriptionBuilder
            .Create()
            .SetTargetingData(Side.Enemy, RangeType.RangeHit, HolyBoltRange, targetType, targetParameter)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetBonusMode(AddBonusMode.AbilityBonus)
                    .SetDamageForm(DamageTypeRadiant, 2, DieType.D10)
                    .Build())
            .SetCasterEffectParameters(GuidingBolt)
            .SetImpactEffectParameters(GuidingBolt)
            .Build();
    }

    private static int GetClericLevel(RulesetCharacter character)
    {
        return character.GetOriginalHero()?.GetClassLevel(Cleric) ?? 0;
    }

    private static bool HasSpellSlot(RulesetCharacter character, int slotLevel)
    {
        var repertoire = character.GetClassSpellRepertoire(Cleric);

        if (repertoire == null || slotLevel > repertoire.MaxSpellLevelOfSpellCastingLevel)
        {
            return false;
        }

        repertoire.GetSlotsNumber(slotLevel, out var remaining, out _);

        return remaining > 0;
    }

    private static IEnumerable<GameLocationCharacter> GetCharacters()
    {
        var battle = Gui.Battle;

        return battle != null
            ? battle.AllContenders
            : ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters;
    }

    // the creatures that are blessed by the Atonement of this cleric
    private static List<GameLocationCharacter> GetBlessedCreatures(
        RulesetCharacter rulesetCleric, ConditionDefinition conditionAtonement)
    {
        return GetCharacters()
            .Where(x =>
                x.RulesetCharacter is { IsDead: false } rulesetCharacter &&
                rulesetCharacter.ConditionsByCategory
                    .SelectMany(y => y.Value)
                    .Any(y => y.ConditionDefinition == conditionAtonement && y.SourceGuid == rulesetCleric.Guid))
            .ToList();
    }

    //
    // Atonement
    //

    private sealed class CustomBehaviorAtonement(ConditionDefinition conditionAtonement) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell castSpell ||
                castSpell.Countered ||
                castSpell.ExecutionFailed)
            {
                yield break;
            }

            var activeSpell = castSpell.ActiveSpell;

            if (activeSpell.SpellDefinition.SpellLevel < 1)
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var effectForms = activeSpell.EffectDescription.EffectForms;
            var restoresHitPoints = effectForms.Any(x => x.FormType == EffectForm.EffectFormType.Healing);
            var dealsDamage = effectForms.Any(x => x.FormType == EffectForm.EffectFormType.Damage);

            // a damaging spell cast with a spell slot heals each creature blessed by an earlier spell
            if (dealsDamage && activeSpell.SlotLevel >= 1)
            {
                foreach (var blessed in GetBlessedCreatures(rulesetCaster, conditionAtonement))
                {
                    blessed.RulesetCharacter.ReceiveHealing(activeSpell.SlotLevel, true, rulesetCaster.Guid);
                }
            }

            // a spell that restores Hit Points blesses the creatures it targeted
            if (!restoresHitPoints)
            {
                yield break;
            }

            foreach (var target in targets.Distinct())
            {
                if (target.RulesetCharacter is not { IsDead: false } rulesetTarget ||
                    target.IsOppositeSide(attacker.Side))
                {
                    continue;
                }

                rulesetTarget.InflictCondition(
                    conditionAtonement.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.EndOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name,
                    1,
                    conditionAtonement.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    //
    // Holy Bolt
    //

    private sealed class CustomBehaviorHolyBolt : IMagicEffectBeforeHitConfirmedOnEnemy, IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            if (rulesetEffect is RulesetEffectPower rulesetEffectPower &&
                HolyBoltPowers.Contains(rulesetEffectPower.PowerDefinition))
            {
                HolyBoltHits.Add(attacker.Guid);
            }

            yield break;
        }

        // once per Holy Bolt, if any bolt hit, one creature you can see within 60 feet regains Hit Points
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition is not FeatureDefinitionPower power || !HolyBoltPowers.Contains(power))
            {
                yield break;
            }

            var caster = action.ActingCharacter;

            if (!HolyBoltHits.Remove(caster.Guid) || action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCaster = caster.RulesetCharacter;

            var candidates = GetCharacters()
                .Where(x =>
                    x.RulesetCharacter is { IsDead: false, MissingHitPoints: > 0 } &&
                    !x.IsOppositeSide(caster.Side) &&
                    (x == caster || (caster.IsWithinRange(x, HolyBoltRange) && caster.CanPerceiveTarget(x))))
                .ToList();

            if (candidates.Count == 0)
            {
                yield break;
            }

            var healing = Math.Max(
                0,
                RollDie(DieType.D10, AdvantageType.None, out _, out _) +
                rulesetCaster.TryGetAbilityModifier(AttributeDefinitions.Wisdom));

            var selectedTarget = candidates[0];

            if (candidates.Count > 1)
            {
                yield return caster.MyReactToSelectOption(
                    caster,
                    HolyBoltReaction,
                    "CustomReactionDisciplineHolyBoltDescription".Formatted(Category.Reaction, healing.ToString()),
                    candidates
                        .Select(x => (x == caster
                            ? "CustomReactionDisciplineHolyBoltSelf".Formatted(Category.Reaction, x.Name)
                            : x.Name, true))
                        .ToList(),
                    option => selectedTarget = candidates[option]);
            }

            EffectHelpers.StartVisualEffect(caster, selectedTarget, CureWounds, EffectHelpers.EffectType.Effect);
            selectedTarget.RulesetCharacter.ReceiveHealing(healing, true, rulesetCaster.Guid);
        }
    }

    //
    // Ascending Volley
    //

    private sealed class CustomBehaviorAscendingVolley : IPowerOrSpellFinishedByMe
    {
        // the spell slot is expended as part of the Bonus Action
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition is not FeatureDefinitionPower power ||
                !VolleySlotLevels.TryGetValue(power, out var slotLevel) ||
                action.Countered ||
                action.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;

            rulesetCaster.GetClassSpellRepertoire(Cleric)?.SpendSpellSlot(slotLevel);
        }
    }

    //
    // Luminous Barrier
    //

    private sealed class CustomBehaviorLuminousBarrier(
        FeatureDefinitionPower powerLuminousBarrier,
        ConditionDefinition conditionAtonement,
        ConditionDefinition conditionLuminousBarrier) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != powerLuminousBarrier)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var temporaryHitPoints =
                Math.Max(0,
                    rulesetCaster.GetClassLevel(Cleric) +
                    rulesetCaster.TryGetAbilityModifier(AttributeDefinitions.Wisdom));

            foreach (var blessed in GetBlessedCreatures(rulesetCaster, conditionAtonement))
            {
                var rulesetBlessed = blessed.RulesetCharacter;

                rulesetBlessed.ReceiveTemporaryHitPoints(
                    temporaryHitPoints, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn,
                    rulesetCaster.Guid);

                rulesetBlessed.InflictCondition(
                    conditionLuminousBarrier.Name,
                    DurationType.Minute,
                    1,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name,
                    1,
                    conditionLuminousBarrier.Name,
                    0,
                    0,
                    0);

                EffectHelpers.StartVisualEffect(
                    action.ActingCharacter, blessed, ShieldOfFaith, EffectHelpers.EffectType.Effect);
            }
        }
    }

    private sealed class ModifyDamageAffinityLuminousBarrier(params FeatureDefinitionDamageAffinity[] resistances)
        : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            if (defender is RulesetCharacter { TemporaryHitPoints: > 0 })
            {
                return;
            }

            foreach (var resistance in resistances)
            {
                features.Remove(resistance);
            }
        }
    }
}
