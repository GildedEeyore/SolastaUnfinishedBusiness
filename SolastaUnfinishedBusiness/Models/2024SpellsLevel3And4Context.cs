using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the level 3 and 4 spells, switched by SpellEditionContext.
public static partial class Tabletop2024Context
{
    private static string _counterspellDescription2014;

    private static void LoadOneDndLevel3And4Spells()
    {
        _counterspellDescription2014 = SpellDefinitions.Counterspell.GuiPresentation.Description;

        LoadOneDndSpellBanishment();
        LoadOneDndSpellConjureAnimals();
        LoadOneDndSpellConjureMinorElementals();
        LoadOneDndLevel5To9Spells();

        _lightningArrow = GetDefinition<SpellDefinition>("LightningArrow");
        _lightningArrowDescription2014 = _lightningArrow.GuiPresentation.Description;
        _lightningArrowConcentration2014 = _lightningArrow.requiresConcentration;
    }

    //
    // Lightning Arrow: 4d8 on the target instead of the damage of the attack, no concentration. The 2024 Bonus Action
    // is taken after the attack; here it is taken before the ranged attack it applies to (Tier 2).
    //

    private static SpellDefinition _lightningArrow;
    private static string _lightningArrowDescription2014;
    private static bool _lightningArrowConcentration2014;

    private static void SwitchOneDndSpellLightningArrow()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        _lightningArrow.requiresConcentration = !uses2024 && _lightningArrowConcentration2014;
        _lightningArrow.GuiPresentation.description = uses2024
            ? "Spell/&LightningArrow2024Description"
            : _lightningArrowDescription2014;
    }

    private static void SwitchSpellEditionLevel3And4()
    {
        SwitchOneDndSpellCounterspell();
        Spells.SpellBuilders.SwitchBleedingDarkness();
        SwitchOneDndSpellBanishment();
        SwitchOneDndSpellLightningArrow();
        SwitchOneDndSpellConjureAnimals();
        SwitchOneDndSpellConjureMinorElementals();
        SwitchSpellEditionLevel5To9();
    }

    //
    // Counterspell: the creature casting the spell makes a Constitution saving throw against your spell save DC and
    // the slot isn't expended. The resolution is in CharacterActionCastSpellPatcher.CounterEffectAction_Patch.
    //

    private static void SwitchOneDndSpellCounterspell()
    {
        SpellDefinitions.Counterspell.GuiPresentation.description = SpellEditionContext.Uses2024
            ? "Spell/&Counterspell2024Description"
            : _counterspellDescription2014;
    }

    //
    // Banishment: 30 feet range
    //

    private static int _banishmentRange2014;

    private static void LoadOneDndSpellBanishment()
    {
        _banishmentRange2014 = SpellDefinitions.Banishment.EffectDescription.RangeParameter;
    }

    private static void SwitchOneDndSpellBanishment()
    {
        SpellDefinitions.Banishment.EffectDescription.rangeParameter =
            SpellEditionContext.Uses2024 ? 6 : _banishmentRange2014;
    }

    //
    // Helpers to replace a spell with a different 2024 design: effect, description and the sub spells list
    //

    private static void SwapSpell(
        SpellDefinition spell,
        bool uses2024,
        EffectDescription effect2014,
        EffectDescription effect2024,
        string description2014,
        string description2024,
        List<SpellDefinition> subSpells2014,
        List<SpellDefinition> subSpells2024)
    {
        var subSpells = uses2024 ? subSpells2024 : subSpells2014;

        spell.effectDescription = uses2024 ? effect2024 : effect2014;
        spell.GuiPresentation.description = uses2024 ? description2024 : description2014;
        spell.SubspellsList.Clear();
        spell.SubspellsList.AddRange(subSpells);
        spell.spellsBundle = subSpells.Count > 0;
    }

    //
    // Conjure Animals: a Large pack of spectral animals in a hazard zone that moves up to 30 feet (like Cloud of
    // Daggers, a movable proxy with its own action). Creatures that enter it or end their turn there make a Dexterity
    // saving throw and take 3d10 slashing on a failure, once per turn.
    //

    private static SpellDefinition _conjureAnimals;
    private static string _conjureAnimalsDescription2014;
    private static EffectDescription _conjureAnimalsEffect2014;
    private static EffectDescription _conjureAnimalsEffect2024;
    private static List<SpellDefinition> _conjureAnimalsSubSpells2014;

    private static void LoadOneDndSpellConjureAnimals()
    {
        _conjureAnimals = SpellDefinitions.ConjureAnimals;
        _conjureAnimalsDescription2014 = _conjureAnimals.GuiPresentation.Description;
        _conjureAnimalsEffect2014 = EffectDescriptionBuilder.Create(_conjureAnimals.EffectDescription).Build();
        _conjureAnimalsSubSpells2014 = [.. _conjureAnimals.SubspellsList];

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyVengefulSpirits, "ProxyConjureAnimals")
            .SetOrUpdateGuiPresentation("ProxyConjureAnimals", Category.Proxy)
            .SetPortrait(_conjureAnimals.GuiPresentation.SpriteReference)
            .SetActionId(ExtraActionId.ProxyConjureAnimals)
            .SetCanMove()
            .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeMove6, FeatureDefinitionMoveModes.MoveModeFly6)
            .AddToDB();

        _conjureAnimalsEffect2024 = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 10)
            .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Sphere, 2)
            .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
            .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                EffectDifficultyClassComputation.SpellCastingFeature)
            .SetRecurrentEffect(RecurrentEffect.OnEnter | RecurrentEffect.OnTurnEnd)
            .SetParticleEffectParameters(SpellDefinitions.SpiritGuardians)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypeSlashing, 3, DieType.D10)
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .Build(),
                EffectFormBuilder
                    .Create()
                    .SetTopologyForm(TopologyForm.Type.DangerousZone, true)
                    .Build(),
                EffectFormBuilder.SummonEffectProxyForm(proxy))
            .Build();

        _conjureAnimals.AddCustomSubFeatures(RecurrentEffectOncePerTurn.Mark);
    }

    private static void SwitchOneDndSpellConjureAnimals()
    {
        SwapSpell(_conjureAnimals, SpellEditionContext.Uses2024,
            _conjureAnimalsEffect2014, _conjureAnimalsEffect2024,
            _conjureAnimalsDescription2014, "Spell/&ConjureAnimals2024Description",
            _conjureAnimalsSubSpells2014, []);
    }

    //
    // Conjure Minor Elementals: a 15-foot Emanation of spirits, your attacks deal an extra 2d8 acid, cold, fire or
    // lightning damage to creatures in it (+1d8 per slot above 4). The damage type is chosen when the spell is cast.
    //

    private static readonly string[] MinorElementalDamageTypes =
        [DamageTypeAcid, DamageTypeCold, DamageTypeFire, DamageTypeLightning];

    private static SpellDefinition _conjureMinorElementals;
    private static string _conjureMinorElementalsDescription2014;
    private static EffectDescription _conjureMinorElementalsEffect2014;
    private static EffectDescription _conjureMinorElementalsEffect2024;
    private static List<SpellDefinition> _conjureMinorElementalsSubSpells2014;
    private static List<SpellDefinition> _conjureMinorElementalsSubSpells2024;

    private static void LoadOneDndSpellConjureMinorElementals()
    {
        _conjureMinorElementals = SpellDefinitions.ConjureMinorElementals;
        _conjureMinorElementalsDescription2014 = _conjureMinorElementals.GuiPresentation.Description;
        _conjureMinorElementalsEffect2014 =
            EffectDescriptionBuilder.Create(_conjureMinorElementals.EffectDescription).Build();
        _conjureMinorElementalsSubSpells2014 = [.. _conjureMinorElementals.SubspellsList];
        _conjureMinorElementalsSubSpells2024 = [];

        _conjureMinorElementalsEffect2024 = BuildMinorElementalsEffect(null);

        foreach (var damageType in MinorElementalDamageTypes)
        {
            var name = $"ConjureMinorElementals2024{damageType}";
            var title = Gui.Localize($"Tooltip/&Tag{damageType}Title");
            var condition = ConditionDefinitionBuilder
                .Create($"Condition{name}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
                .SetPossessive()
                .CopyParticleReferences(ConditionDefinitions.ConditionSpiritGuardiansSelf)
                .AddToDB();

            condition.AddCustomSubFeatures(new ExtraDamageMinorElementals(damageType, condition));

            var subSpell = SpellDefinitionBuilder
                .Create(_conjureMinorElementals, name)
                .SetGuiPresentation(title, Gui.Format("Spell/&ConjureMinorElementals2024SubDescription", title),
                    _conjureMinorElementals.GuiPresentation.SpriteReference)
                .SetSubSpells()
                .SetEffectDescription(BuildMinorElementalsEffect(condition))
                .AddToDB();

            subSpell.implemented = false;
            _conjureMinorElementalsSubSpells2024.Add(subSpell);
        }

        // the bundle effect only drives the cast UI
        _conjureMinorElementalsEffect2024 = BuildMinorElementalsEffect(null);
    }

    private static EffectDescription BuildMinorElementalsEffect(ConditionDefinition condition)
    {
        var builder = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 10)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
            .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalSpellLevelPerIncrement: 1)
            .SetParticleEffectParameters(SpellDefinitions.SpiritGuardians);

        if (condition != null)
        {
            builder.SetEffectForms(
                EffectFormBuilder.ConditionForm(condition, ConditionForm.ConditionOperation.Add, true, true));
        }

        return builder.Build();
    }

    private static void SwitchOneDndSpellConjureMinorElementals()
    {
        SwapSpell(_conjureMinorElementals, SpellEditionContext.Uses2024,
            _conjureMinorElementalsEffect2014, _conjureMinorElementalsEffect2024,
            _conjureMinorElementalsDescription2014, "Spell/&ConjureMinorElementals2024Description",
            _conjureMinorElementalsSubSpells2014, _conjureMinorElementalsSubSpells2024);
    }

    private sealed class ExtraDamageMinorElementals(string damageType, ConditionDefinition condition)
        : IPhysicalAttackFinishedByMe, IMagicEffectBeforeHitConfirmedOnEnemy
    {
        private int DiceNumber(GameLocationCharacter attacker)
        {
            return attacker.RulesetCharacter.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, condition.Name, out var activeCondition)
                ? 2 + System.Math.Max(0, activeCondition.EffectLevel - 4)
                : 0;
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
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !attacker.IsWithinRange(defender, 3))
            {
                yield break;
            }

            var diceNumber = DiceNumber(attacker) * (rollOutcome == RollOutcome.CriticalSuccess ? 2 : 1);

            if (diceNumber == 0)
            {
                yield break;
            }

            var total = 0;

            for (var i = 0; i < diceNumber; i++)
            {
                total += RollDie(DieType.D8, AdvantageType.None, out _, out _);
            }

            PsionDisciplines.InflictDamage(attacker, defender, total, damageType);
        }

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
            // only spells that make an attack roll
            if (rulesetEffect.EffectDescription.RangeType is not (RangeType.RangeHit or RangeType.MeleeHit) ||
                !attacker.IsWithinRange(defender, 3))
            {
                yield break;
            }

            var diceNumber = DiceNumber(attacker);

            if (diceNumber > 0)
            {
                actualEffectForms.Add(EffectFormBuilder.DamageForm(damageType, diceNumber, DieType.D8));
            }
        }
    }
}
