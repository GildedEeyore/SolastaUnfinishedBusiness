using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Feats;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using Resources = SolastaUnfinishedBusiness.Properties.Resources;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Life Siphon

    internal static SpellDefinition BuildLifeSiphon()
    {
        const string NAME = "LifeSiphon";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("LifeSiphon", Resources.LifeSiphon, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(1)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(false)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypePsychic, 1, DieType.D10))
                    .SetParticleEffectParameters(SpellDefinitions.MindTwist)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new MagicEffectFinishedByMeLifeSiphon(spell));

        return spell;
    }

    // you can expend Hit Dice to increase the damage by 1d10 per Hit Die, up to the level of the spell slot used
    private sealed class MagicEffectFinishedByMeLifeSiphon(SpellDefinition spell) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetHero = rulesetAttacker.GetOriginalHero();

            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell.SpellDefinition != spell ||
                action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetHero == null ||
                targets.Count == 0 ||
                targets[0].RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var target = targets[0];
            var remainingHitDice = rulesetHero.RemainingHitDiceCount();
            var maxHitDice = actionCastSpell.ActiveSpell.SlotLevel;
            var available = System.Math.Min(remainingHitDice, maxHitDice);

            if (available <= 0)
            {
                yield break;
            }

            var options = new List<(string label, bool available)>
            {
                (Gui.Localize("Reaction/&CustomReactionLifeSiphonZeroDice"), true)
            };

            for (var i = 1; i <= available; i++)
            {
                options.Add(("CustomReactionLifeSiphonDice".Formatted(Category.Reaction, i.ToString()), true));
            }

            var hitDiceToSpend = 0;

            yield return attacker.MyReactToSelectOption(
                attacker,
                "LifeSiphon",
                "CustomReactionLifeSiphonDescription".Formatted(
                    Category.Reaction, remainingHitDice.ToString(), maxHitDice.ToString()),
                options,
                option => hitDiceToSpend = option);

            var damage = 0;

            for (var i = 0; i < hitDiceToSpend; i++)
            {
                if (ArcanaUnleashedFeats.ExpendHitDie(rulesetHero) == DieType.D1)
                {
                    break;
                }

                var roll = RollDie(DieType.D10, AdvantageType.None, out _, out _);

                rulesetAttacker.ShowDieRoll(DieType.D10, roll, title: spell.GuiPresentation.Title);
                damage += roll;
            }

            if (damage > 0)
            {
                PsionDisciplines.InflictPsychicDamage(attacker, target, damage);
            }
        }
    }

    #endregion

    #region Telekinetic Fling

    internal static SpellDefinition BuildTelekineticFling()
    {
        const string NAME = "TelekineticFling";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("TelekineticFling", Resources.TelekineticFling, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(0)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(false)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 12, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.CasterLevelTable, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeForce, 1, DieType.D10))
                    .SetParticleEffectParameters(SpellDefinitions.MindTwist)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion
}
