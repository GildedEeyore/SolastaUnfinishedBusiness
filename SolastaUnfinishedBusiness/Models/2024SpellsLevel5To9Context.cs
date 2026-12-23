using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the level 5 to 9 spells, switched by SpellEditionContext.
public static partial class Tabletop2024Context
{
    private static void LoadOneDndLevel5To9Spells()
    {
        LoadOneDndSpellBefuddlement();
        LoadOneDndSpellConjureCelestial();
        LoadOneDndSpellDamageChanges();
    }

    private static void SwitchSpellEditionLevel5To9()
    {
        SwitchOneDndSpellBefuddlement();
        SwitchOneDndSpellHorridWilting();
        SwitchOneDndSpellConjureCelestial();
        SwitchSpellEditionDamage();
    }

    //
    // Feeblemind is Befuddlement in 2024: Intelligence save, 10d12 psychic (half on a success), and on a failure the
    // target can't cast spells. The definition is kept so scrolls and known spells stay valid.
    //

    private static string _feeblemindTitle2014;
    private static string _feeblemindDescription2014;
    private static EffectDescription _feeblemindEffect2014;
    private static EffectDescription _befuddlementEffect2024;

    private static void LoadOneDndSpellBefuddlement()
    {
        var spell = SpellDefinitions.Feeblemind;

        _feeblemindTitle2014 = spell.GuiPresentation.Title;
        _feeblemindDescription2014 = spell.GuiPresentation.Description;
        _feeblemindEffect2014 = EffectDescriptionBuilder.Create(spell.EffectDescription).Build();

        var conditionBefuddled = ConditionDefinitionBuilder
            .Create("ConditionBefuddled")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFeebleMinded)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Day, 30)
            .SetFeatures(FeatureDefinitionMagicAffinitys.MagicAffinityCantUseMagic)
            .AddToDB();

        _befuddlementEffect2024 = EffectDescriptionBuilder
            .Create(spell.EffectDescription)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypePsychic, 10, DieType.D12)
                    .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .SetConditionForm(conditionBefuddled, ConditionForm.ConditionOperation.Add)
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .Build())
            .Build();
    }

    private static void SwitchOneDndSpellBefuddlement()
    {
        var spell = SpellDefinitions.Feeblemind;
        var uses2024 = SpellEditionContext.Uses2024;

        spell.effectDescription = uses2024 ? _befuddlementEffect2024 : _feeblemindEffect2014;
        spell.GuiPresentation.title = uses2024 ? "Spell/&BefuddlementTitle" : _feeblemindTitle2014;
        spell.GuiPresentation.description = uses2024 ? "Spell/&BefuddlementDescription" : _feeblemindDescription2014;
    }

    //
    // Conjure Celestial: a 10-foot-radius, 40-foot-high pillar of light that the caster moves 30 feet with a Magic
    // action (a movable proxy, like Cloud of Daggers). Each creature in it gets a light chosen by its side, as the
    // game can't ask per creature: allies receive Healing Light and enemies Searing Light.
    //

    private static SpellDefinition _conjureCelestial;
    private static string _conjureCelestialDescription2014;
    private static EffectDescription _conjureCelestialEffect2014;
    private static EffectDescription _conjureCelestialEffect2024;
    private static List<SpellDefinition> _conjureCelestialSubSpells2014;

    private static void LoadOneDndSpellConjureCelestial()
    {
        _conjureCelestial = SpellDefinitions.ConjureCelestial;
        _conjureCelestialDescription2014 = _conjureCelestial.GuiPresentation.Description;
        _conjureCelestialEffect2014 = EffectDescriptionBuilder.Create(_conjureCelestial.EffectDescription).Build();
        _conjureCelestialSubSpells2014 = [.. _conjureCelestial.SubspellsList];

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyDarkness, "ProxyConjureCelestial")
            .SetOrUpdateGuiPresentation("ProxyConjureCelestial", Category.Proxy)
            .SetPortrait(_conjureCelestial.GuiPresentation.SpriteReference)
            .SetActionId(ExtraActionId.ProxyConjureCelestial)
            .SetCanMove()
            .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeMove6, FeatureDefinitionMoveModes.MoveModeFly6)
            .AddToDB();

        _conjureCelestialEffect2024 = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 10)
            .SetTargetingData(Side.All, RangeType.Distance, 18, TargetType.CylinderWithDiameter, 4, 8)
            .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
            .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                EffectDifficultyClassComputation.SpellCastingFeature)
            .SetRecurrentEffect(RecurrentEffect.OnEnter | RecurrentEffect.OnTurnEnd)
            .RollSaveOnlyIfRelevantForms()
            .SetParticleEffectParameters(SpellDefinitions.Sunbeam)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypeRadiant, 6, DieType.D12)
                    .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .SetHealingForm(HealingComputation.Dice, 0, DieType.D12, 4, false, HealingCap.MaximumHitPoints)
                    .SetBonusMode(AddBonusMode.AbilityBonus)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .SetTopologyForm(TopologyForm.Type.DangerousZone, true)
                    .Build(),
                EffectFormBuilder.SummonEffectProxyForm(proxy))
            .Build();

        _conjureCelestial.AddCustomSubFeatures(
            RecurrentEffectOncePerTurn.Mark, new MagicEffectBeforeHitConfirmedOnEnemyConjureCelestial());
    }

    private static void SwitchOneDndSpellConjureCelestial()
    {
        SwapSpell(_conjureCelestial, SpellEditionContext.Uses2024,
            _conjureCelestialEffect2014, _conjureCelestialEffect2024,
            _conjureCelestialDescription2014, "Spell/&ConjureCelestial2024Description",
            _conjureCelestialSubSpells2014, []);
    }

    // allies are healed and enemies are burned: the form that doesn't fit the target is removed
    private sealed class MagicEffectBeforeHitConfirmedOnEnemyConjureCelestial : IMagicEffectBeforeHitConfirmedOnEnemy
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
            if (!SpellEditionContext.Uses2024 ||
                rulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                rulesetEffectSpell.SpellDefinition != _conjureCelestial)
            {
                yield break;
            }

            var hostile = defender.IsOppositeSide(attacker.Side);

            actualEffectForms.RemoveAll(x =>
                x.FormType == (hostile
                    ? EffectForm.EffectFormType.Healing
                    : EffectForm.EffectFormType.Damage));
        }
    }

    //
    // Abi-Dalzim's Horrid Wilting: the 2025 Psion update no longer exempts Undead. Constructs automatically succeed
    // and Plants automatically fail the saving throw (approximated, see the description)
    //

    private static string _horridWiltingDescription2014;
    private static EffectDescription _horridWiltingEffect2014;
    private static EffectDescription _horridWiltingEffect2024;

    internal static void SwitchOneDndSpellHorridWilting()
    {
        if (!TryGetDefinition<SpellDefinition>("AbiDalzimHorridWilting", out var spell))
        {
            return;
        }

        if (_horridWiltingEffect2014 == null)
        {
            _horridWiltingDescription2014 = spell.GuiPresentation.Description;
            _horridWiltingEffect2014 = EffectDescriptionBuilder.Create(spell.EffectDescription).Build();
            _horridWiltingEffect2024 = EffectDescriptionBuilder.Create(spell.EffectDescription).Build();
            _horridWiltingEffect2024.ImmuneCreatureFamilies.Clear();
        }

        var uses2024 = SpellEditionContext.Uses2024;

        spell.effectDescription = uses2024 ? _horridWiltingEffect2024 : _horridWiltingEffect2014;
        spell.GuiPresentation.description = uses2024
            ? "Spell/&AbiDalzimHorridWilting2024Description"
            : _horridWiltingDescription2014;
    }
}
