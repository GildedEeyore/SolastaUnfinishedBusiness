using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterFamilyDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the level 1 and 2 spells, switched by SpellEditionContext.
public static partial class Tabletop2024Context
{
    private static void LoadOneDndLevel1And2Spells()
    {
        LoadOneDndSpellSleep();
        LoadOneDndSpellShiningSmite();
        LoadOneDndSpellSpiritualWeapon();
        LoadOneDndSpellChromaticOrb();
        LoadOneDndSpellCloudOfDaggers();
        LoadOneDndSpellColorSpray();
        LoadOneDndLevel3And4Spells();
    }

    // level 1 and 2 spells swapped by the spell edition mode
    private static void SwitchSpellEditionLevel1And2()
    {
        SwitchOneDndSpellChromaticOrb();
        SwitchOneDndSpellCloudOfDaggers();
        SwitchOneDndSpellColorSpray();
        SwitchOneDndSpellPsychicWhip();
        SwitchSpellEditionLevel3And4();
        SwitchOneDndSpellShiningSmite();
        SwitchOneDndSpellSleep();
        SwitchOneDndSpellSpiritualWeapon();
    }

    //
    // Spiritual Weapon: requires Concentration
    //

    private static bool _spiritualWeaponConcentration2014;

    private static void LoadOneDndSpellSpiritualWeapon()
    {
        _spiritualWeaponConcentration2014 = SpellDefinitions.SpiritualWeapon.requiresConcentration;
    }

    internal static void SwitchOneDndSpellSpiritualWeapon()
    {
        SpellDefinitions.SpiritualWeapon.requiresConcentration =
            SpellEditionContext.Uses2024 || _spiritualWeaponConcentration2014;
    }

    //
    // Shining Smite: the 2024 name and school of Branding Smite (the definition is kept so known spells stay valid)
    //

    private static string _brandingSmiteTitle2014;
    private static string _brandingSmiteDescription2014;
    private static string _brandingSmiteSchool2014;

    private static void LoadOneDndSpellShiningSmite()
    {
        _brandingSmiteTitle2014 = SpellDefinitions.BrandingSmite.GuiPresentation.Title;
        _brandingSmiteDescription2014 = SpellDefinitions.BrandingSmite.GuiPresentation.Description;
        _brandingSmiteSchool2014 = SpellDefinitions.BrandingSmite.schoolOfMagic;
    }

    internal static void SwitchOneDndSpellShiningSmite()
    {
        var uses2024 = SpellEditionContext.Uses2024;
        var spell = SpellDefinitions.BrandingSmite;

        spell.GuiPresentation.title = uses2024 ? "Spell/&ShiningSmiteTitle" : _brandingSmiteTitle2014;
        spell.GuiPresentation.description = uses2024 ? "Spell/&ShiningSmiteDescription" : _brandingSmiteDescription2014;
        spell.schoolOfMagic = uses2024 ? SchoolTransmutation : _brandingSmiteSchool2014;
    }

    //
    // Chromatic Orb: 90 feet
    //

    private static List<(EffectDescription Effect, int Range2014)> _chromaticOrbRanges;

    private static void LoadOneDndSpellChromaticOrb()
    {
        _chromaticOrbRanges = [];

        var leapBehavior = new MagicEffectBeforeHitConfirmedOnEnemyChromaticOrb();

        foreach (var subSpell in SpellsContext.ChromaticOrb.SubspellsList)
        {
            subSpell.AddCustomSubFeatures(leapBehavior);
        }
    }

    internal static void SwitchOneDndSpellChromaticOrb()
    {
        var orb = SpellsContext.ChromaticOrb;

        // the ranges are read once, from the 2014 definition
        if (_chromaticOrbRanges.Count == 0)
        {
            _chromaticOrbRanges.Add((orb.EffectDescription, orb.EffectDescription.RangeParameter));
            _chromaticOrbRanges.AddRange(orb.SubspellsList.Select(x => (x.EffectDescription, x.EffectDescription.RangeParameter)));
        }

        foreach (var (effect, range2014) in _chromaticOrbRanges)
        {
            effect.rangeParameter = SpellEditionContext.Uses2024 ? 18 : range2014;
        }
    }

    //
    // Chromatic Orb leap (Tier 2): the engine rolls the damage itself, so the spell rolls its own d8s here, replaces the
    // damage dice with that total, and when two or more dice match the orb hits another enemy within 30 feet with a new
    // spell attack roll and a new damage roll. Leaps are limited to the slot level, each creature is hit once, and the
    // target is picked automatically (nearest valid enemy, as the engine has no target prompt in the middle of a hit).
    //

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyChromaticOrb : IMagicEffectBeforeHitConfirmedOnEnemy
    {
        private readonly HashSet<ulong> _hitTargets = [];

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
            if (!SpellEditionContext.Uses2024 ||
                rulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                !SpellsContext.ChromaticOrb.SubspellsList.Contains(rulesetEffectSpell.SpellDefinition))
            {
                yield break;
            }

            var damageForm = actualEffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage)?.DamageForm;

            if (damageForm == null)
            {
                yield break;
            }

            _hitTargets.Clear();
            _hitTargets.Add(defender.Guid);

            var rulesetAttacker = attacker.RulesetCharacter;
            var slotLevel = Math.Max(1, rulesetEffectSpell.EffectLevel);
            var damageType = damageForm.DamageType;
            var leaps = 0;
            var current = defender;
            var rolls = RollOrbDice(slotLevel + 2);

            // the hit target takes the dice rolled here, doubled on a critical hit
            damageForm.DiceNumber = 0;
            damageForm.BonusDamage = rolls.Sum() * (criticalHit ? 2 : 1);

            while (leaps < slotLevel && rolls.Distinct().Count() < rolls.Count)
            {
                var next = battleManager.Battle?
                    .GetContenders(attacker, hasToPerceiveTarget: true, withinRange: 6)
                    .Where(x => !_hitTargets.Contains(x.Guid) &&
                                DistanceCalculation.GetDistanceFromCharacters(current, x) <= 6)
                    .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(current, x))
                    .FirstOrDefault();

                if (next == null)
                {
                    yield break;
                }

                leaps++;
                _hitTargets.Add(next.Guid);

                rulesetAttacker.LogCharacterActivatesAbility(
                    "Spell/&ChromaticOrbTitle",
                    "Feedback/&ChromaticOrbLeap",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.Positive, next.Name)
                    ]);

                var attackModifier = new ActionModifier();
                var attackRoll = rulesetAttacker.RollMagicAttack(
                    rulesetEffect,
                    next.RulesetActor,
                    rulesetEffect.GetEffectSource(),
                    attackModifier.AttacktoHitTrends,
                    attackModifier.AttackAdvantageTrends,
                    false,
                    attackModifier.AttackRollModifier,
                    out var outcome,
                    out _,
                    -1,
                    true);

                current = next;
                rolls = RollOrbDice(slotLevel + 2);

                if (outcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess))
                {
                    // a missed leap ends the chain: the orb is spent
                    yield break;
                }

                var total = rolls.Sum() * (outcome == RollOutcome.CriticalSuccess ? 2 : 1);

                PsionDisciplines.InflictDamage(attacker, next, total, damageType);
            }
        }

        private static List<int> RollOrbDice(int number)
        {
            var rolls = new List<int>();

            for (var i = 0; i < number; i++)
            {
                rolls.Add(RollDie(DieType.D8, AdvantageType.None, out _, out _));
            }

            return rolls;
        }
    }

    //
    // Cloud of Daggers: on later turns a Magic action teleports the Cube up to 30 feet (Tier 2: modeled like Moonbeam,
    // the zone follows a movable effect proxy that has a 30-foot move and its own Magic action)
    //

    private static string _cloudOfDaggersDescription2014;
    private static EffectDescription _cloudOfDaggersEffect2014;
    private static EffectDescription _cloudOfDaggersEffect2024;

    private static void LoadOneDndSpellCloudOfDaggers()
    {
        var spell = GetDefinition<SpellDefinition>("CloudOfDaggers");

        _cloudOfDaggersDescription2014 = spell.GuiPresentation.Description;
        _cloudOfDaggersEffect2014 = EffectDescriptionBuilder.Create(spell.EffectDescription).Build();

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyDarkness, "ProxyCloudOfDaggers")
            .SetOrUpdateGuiPresentation("ProxyCloudOfDaggers", Category.Proxy)
            .SetPortrait(spell.GuiPresentation.SpriteReference)
            .SetActionId(ExtraActionId.ProxyCloudOfDaggers)
            .SetCanMove()
            .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeMove6, FeatureDefinitionMoveModes.MoveModeFly6)
            .AddToDB();

        _cloudOfDaggersEffect2024 = EffectDescriptionBuilder
            .Create(spell.EffectDescription)
            .AddEffectForms(EffectFormBuilder.SummonEffectProxyForm(proxy))
            .Build();
    }

    internal static void SwitchOneDndSpellCloudOfDaggers()
    {
        var spell = GetDefinition<SpellDefinition>("CloudOfDaggers");
        var uses2024 = SpellEditionContext.Uses2024;

        spell.effectDescription = uses2024 ? _cloudOfDaggersEffect2024 : _cloudOfDaggersEffect2014;
        spell.GuiPresentation.description = uses2024
            ? "Spell/&CloudOfDaggers2024Description"
            : _cloudOfDaggersDescription2014;
    }

    //
    // Color Spray: each creature in the 15-foot Cone makes a Constitution saving throw and is Blinded until the end of
    // your next turn on a failure (the 2014 6d10 hit point pool is gone)
    //

    private static string _colorSprayDescription2014;
    private static EffectDescription _colorSprayEffect2014;
    private static EffectDescription _colorSprayEffect2024;

    private static void LoadOneDndSpellColorSpray()
    {
        var spray = SpellDefinitions.ColorSpray;

        _colorSprayDescription2014 = spray.GuiPresentation.Description;
        _colorSprayEffect2014 = EffectDescriptionBuilder.Create(spray.EffectDescription).Build();
        _colorSprayEffect2024 = EffectDescriptionBuilder
            .Create(spray.EffectDescription)
            .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                EffectDifficultyClassComputation.SpellCastingFeature)
            .Build();

        _colorSprayEffect2024.targetFilteringMethod = TargetFilteringMethod.AllCharacterAndGadgets;
        _colorSprayEffect2024.poolFilterDiceNumber = 0;
        _colorSprayEffect2024.poolFilterDieType = DieType.D1;

        foreach (var effectForm in _colorSprayEffect2024.EffectForms)
        {
            effectForm.HasSavingThrow = true;
            effectForm.SavingThrowAffinity = EffectSavingThrowType.Negates;
        }
    }

    internal static void SwitchOneDndSpellColorSpray()
    {
        var spray = SpellDefinitions.ColorSpray;
        var uses2024 = SpellEditionContext.Uses2024;

        spray.effectDescription = uses2024 ? _colorSprayEffect2024 : _colorSprayEffect2014;
        spray.GuiPresentation.description = uses2024
            ? "Spell/&ColorSpray2024Description"
            : _colorSprayDescription2014;
    }

    //
    // Sleep: concentration, 60 feet, 5-foot-radius Sphere. A creature that fails a Wisdom saving throw is Incapacitated
    // until the end of its next turn, then repeats the save and falls Unconscious on a failure.
    //

    private const string ConditionSleepName = "ConditionSleep2024Drowsy";

    private static string _sleepDescription2014;
    private static EffectDescription _sleepEffect2014;
    private static EffectDescription _sleepEffect2024;

    private static void LoadOneDndSpellSleep()
    {
        var sleep = SpellDefinitions.Sleep;

        _sleepDescription2014 = sleep.GuiPresentation.Description;
        _sleepEffect2014 = EffectDescriptionBuilder.Create(sleep.EffectDescription).Build();

        var conditionDrowsy = ConditionDefinitionBuilder
            .Create(ConditionSleepName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionIncapacitated)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetSpecialInterruptions(ConditionInterruption.Damaged)
            .SetFeatures(ConditionDefinitions.ConditionIncapacitated.Features.ToArray())
            .AddToDB();

        conditionDrowsy.AddCustomSubFeatures(new OnConditionAddedOrRemovedSleep());

        _sleepEffect2024 = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Sphere, 1)
            .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                EffectDifficultyClassComputation.SpellCastingFeature)
            // creatures that don't sleep or are immune to Exhaustion succeed automatically
            .AddImmuneCreatureFamilies(Undead, Construct)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetConditionForm(conditionDrowsy, ConditionForm.ConditionOperation.Add)
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .Build())
            .SetParticleEffectParameters(sleep)
            .Build();
    }

    internal static void SwitchOneDndSpellSleep()
    {
        var uses2024 = SpellEditionContext.Uses2024;
        var sleep = SpellDefinitions.Sleep;

        sleep.requiresConcentration = uses2024;
        sleep.effectDescription = uses2024 ? _sleepEffect2024 : _sleepEffect2014;
        sleep.GuiPresentation.description = uses2024 ? "Spell/&Sleep2024Description" : _sleepDescription2014;
    }

    private sealed class OnConditionAddedOrRemovedSleep : IOnConditionAddedOrRemoved
    {
        // the hit points when the spell took hold, to tell damage from the end of the turn
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            rulesetCondition.Amount = target.CurrentHitPoints;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // the spell ends on a target that took damage, and it needs a second save only while its turn ends
            if (target is not { IsDeadOrDyingOrUnconscious: false } ||
                target.CurrentHitPoints < rulesetCondition.Amount)
            {
                return;
            }

            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);
            var saveDc = rulesetCaster?.SpellRepertoires
                .Where(x => x.HasKnowledgeOfSpell(SpellDefinitions.Sleep))
                .Select(x => x.SaveDC)
                .DefaultIfEmpty(13)
                .Max() ?? 13;
            var wisdomModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                target.TryGetAttributeValue(AttributeDefinitions.Wisdom));

            target.RollSavingThrow(
                0,
                AttributeDefinitions.Wisdom,
                null,
                target.actionModifier.savingThrowModifierTrends,
                target.actionModifier.savingThrowAdvantageTrends,
                wisdomModifier,
                saveDc,
                true,
                out var outcome,
                out _);

            if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                return;
            }

            target.InflictCondition(
                ConditionDefinitions.ConditionMagicallyAsleep.Name,
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCondition.SourceGuid,
                target.CurrentFaction.Name,
                1,
                ConditionDefinitions.ConditionMagicallyAsleep.Name,
                0,
                0,
                0);
        }
    }

    //
    // Tasha's Mind Whip: the 2025 Psion update only stops Opportunity Attacks until the end of the target's next
    // turn (2014: no Reactions at all)
    //

    private static string _psychicWhipDescription2014;
    private static FeatureDefinitionActionAffinity _psychicWhipAffinity;

    internal static void SwitchOneDndSpellPsychicWhip()
    {
        if (!TryGetDefinition<SpellDefinition>("PsychicWhip", out var spell) ||
            !TryGetDefinition<FeatureDefinitionActionAffinity>(
                "ActionAffinityPsychicWhipNoReaction", out var affinity))
        {
            return;
        }

        if (_psychicWhipAffinity == null)
        {
            _psychicWhipAffinity = affinity;
            _psychicWhipDescription2014 = spell.GuiPresentation.Description;
        }

        var uses2024 = SpellEditionContext.Uses2024;

        affinity.AllowedActionTypes[(int)ActionDefinitions.ActionType.Reaction] = uses2024;

        affinity.ForbiddenActions.Clear();
        affinity.ForbiddenActions.Add(ActionDefinitions.Id.DashBonus);
        affinity.ForbiddenActions.Add(ActionDefinitions.Id.DashMain);

        if (uses2024)
        {
            affinity.ForbiddenActions.Add(ActionDefinitions.Id.AttackOpportunity);
        }

        affinity.ForbiddenActions.Sort();

        spell.GuiPresentation.description = uses2024
            ? "Spell/&PsychicWhip2024Description"
            : _psychicWhipDescription2014;
    }
}
