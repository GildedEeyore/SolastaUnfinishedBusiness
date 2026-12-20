using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Spells;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Arcane Trickster features on the Arcane Scoundrel definition
internal static class SubclassEditionRogue
{
    private const string Name = "RoguishArcaneScoundrel";
    private const string ConditionMagicalAmbushName = $"Condition{Name}MagicalAmbush";
    private const string ConditionSpellThiefName = $"Condition{Name}SpellThief";
    private const string ConditionSpellLearnedName = $"Condition{Name}SpellThiefLearned";
    private const string ConditionSpellStolenName = $"Condition{Name}SpellStolen";

    //
    // Mage Hand Legerdemian (level 3): Mage Hand as a Bonus Action. The hand can't take Sleight of Hand or Thieves'
    // Tools checks at range because the game has no remote object interaction
    //

    internal static FeatureDefinition BuildMageHandLegerdemian()
    {
        var bonusCantrip = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrip{Name}MageHandLegerdemian")
            .SetGuiPresentationNoContent(true)
            .SetBonusCantrips(SpellBuilders.BuildMageHand(true))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MageHandLegerdemian")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(bonusCantrip)
            .AddToDB();
    }

    //
    // Versatile Trickster (level 13): the Trip option of Cunning Strike also hits a creature within 5 feet of the
    // Mage Hand. The effect itself is applied by the Cunning Strike behavior when this marker feature is present
    //

    internal const string VersatileTricksterMarkerName = $"Feature{Name}VersatileTricksterMarker";

    internal static FeatureDefinition BuildVersatileTrickster()
    {
        var marker = FeatureDefinitionBuilder
            .Create(VersatileTricksterMarkerName)
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}VersatileTrickster")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(marker)
            .AddToDB();
    }

    //
    // Magical Ambush (level 9): a spell cast while Invisible gives its targets Disadvantage on the saving throw
    //

    internal static FeatureDefinition BuildMagicalAmbush()
    {
        var conditionMagicalAmbush = ConditionDefinitionBuilder
            .Create(ConditionMagicalAmbushName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDistracted)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialInterruptions(ConditionInterruption.SavingThrow)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{Name}MagicalAmbush")
                    .SetGuiPresentation(ConditionMagicalAmbushName, Category.Condition, Gui.NoLocalization)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB())
            .AddToDB();

        return FeatureDefinitionBuilder
            .Create($"Feature{Name}MagicalAmbush")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyMagicalAmbush(conditionMagicalAmbush))
            .AddToDB();
    }

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyMagicalAmbush(ConditionDefinition condition)
        : IMagicEffectBeforeHitConfirmedOnEnemy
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
            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetEffect is not { SourceDefinition: SpellDefinition } ||
                rulesetAttacker == null ||
                rulesetDefender == null ||
                rulesetAttacker.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) < 9 ||
                !rulesetAttacker.HasConditionOfTypeOrSubType(ConditionDefinitions.ConditionInvisible.Name) ||
                !attacker.IsOppositeSide(defender.Side))
            {
                yield break;
            }

            rulesetDefender.InflictCondition(
                condition.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    //
    // Spell Thief (level 17): a Reaction when a spell targets you or includes you. The caster makes an Intelligence
    // saving throw against your spell save DC. On a failure the spell has no effect on you and, if it is level 1+ and
    // of a level you can cast, you have it prepared for 8 hours while the caster can't cast it
    //

    internal static FeatureDefinition BuildSpellThief()
    {
        var conditionSpellThief = ConditionDefinitionBuilder
            .Create(ConditionSpellThiefName)
            .SetGuiPresentationNoContent(true)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        BuildConditionSpellStolen();
        BuildConditionSpellLearned();

        var powerSpellThief = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SpellThief")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 120, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionSpellThief, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetCasterEffectParameters(SpellDefinitions.Counterspell)
                    .Build())
            .AddToDB();

        powerSpellThief.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnMeSpellThief(powerSpellThief, conditionSpellThief));

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SpellThief")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerSpellThief)
            .AddToDB();
    }

    private sealed class MagicEffectBeforeHitConfirmedOnMeSpellThief(
        FeatureDefinitionPower powerSpellThief,
        ConditionDefinition conditionSpellThief) : IMagicEffectBeforeHitConfirmedOnMe
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetDefender = defender.RulesetCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetEffect is not { SourceDefinition: SpellDefinition } ||
                rulesetDefender == null ||
                rulesetAttacker == null ||
                actualEffectForms.Count == 0 ||
                !attacker.IsOppositeSide(defender.Side) ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerSpellThief, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            yield return defender.MyReactToUsePower(
                ActionDefinitions.Id.PowerReaction,
                usablePower,
                [attacker],
                attacker,
                "SpellThief",
                battleManager: battleManager);

            // the caster failed the saving throw: the spell has no effect on the Arcane Trickster
            if (!rulesetAttacker.HasConditionOfType(conditionSpellThief.Name))
            {
                yield break;
            }

            rulesetAttacker.RemoveAllConditionsOfType(conditionSpellThief.Name);
            actualEffectForms.Clear();

            if (rulesetEffect is not RulesetEffectSpell spellEffect)
            {
                yield break;
            }

            var spell = spellEffect.SpellDefinition;
            var repertoire = rulesetDefender.GetClassSpellRepertoire(CharacterClassDefinitions.Rogue);

            // the knowledge is only stolen if the spell is level 1+ and of a level the Arcane Trickster can cast
            if (repertoire == null ||
                spell.SpellLevel < 1 ||
                spell.SpellLevel > repertoire.MaxSpellLevelOfSpellCastingLevel)
            {
                yield break;
            }

            var index = SpellIndex(spell);

            // the caster can't cast that spell for 8 hours
            rulesetAttacker.InflictCondition(
                ConditionSpellStolenName,
                DurationType.Hour,
                8,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                ConditionSpellStolenName,
                index + 1,
                0,
                0);

            // and the Arcane Trickster has it prepared for 8 hours
            rulesetDefender.InflictCondition(
                ConditionSpellLearnedName,
                DurationType.Hour,
                8,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                ConditionSpellLearnedName,
                index + 1,
                0,
                0);
        }
    }

    //
    // Spell Stolen: the spell is taken away from the caster's repertoires while the condition lasts.
    // The condition amount holds everything needed to give it back: spell index + 1, plus the lists that held it
    //

    private const int KnownFlag = 1;
    private const int PreparedFlag = 2;
    private const int AutoPreparedFlag = 4;
    private const int FlagMultiplier = 100000;
    private const int RepertoireMultiplier = 10000000;

    private static List<SpellDefinition> _allSpells;

    private static int SpellIndex(SpellDefinition spell)
    {
        _allSpells ??= DatabaseRepository.GetDatabase<SpellDefinition>().GetAllElements().ToList();

        return _allSpells.IndexOf(spell);
    }

    private static void BuildConditionSpellLearned()
    {
        ConditionDefinitionBuilder
            .Create(ConditionSpellLearnedName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.None)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddCustomSubFeatures(new OnConditionAddedOrRemovedSpellLearned())
            .AddToDB();
    }

    // the stolen spell is added to the Arcane Trickster's prepared spells while the condition lasts. The amount holds
    // the spell index + 1, plus a flag when the spell was not already prepared (so it is only removed if we added it)
    private sealed class OnConditionAddedOrRemovedSpellLearned : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var amount = rulesetCondition.Amount;

            if (amount <= 0 || amount >= FlagMultiplier)
            {
                return;
            }

            _allSpells ??= DatabaseRepository.GetDatabase<SpellDefinition>().GetAllElements().ToList();

            var spell = _allSpells.ElementAtOrDefault(amount - 1);
            var repertoire = target.GetClassSpellRepertoire(CharacterClassDefinitions.Rogue);

            if (spell == null ||
                repertoire == null ||
                repertoire.AutoPreparedSpells.Contains(spell) ||
                repertoire.PreparedSpells.Contains(spell))
            {
                return;
            }

            repertoire.AutoPreparedSpells.Add(spell);
            rulesetCondition.Amount = amount + (AutoPreparedFlag * FlagMultiplier);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var amount = rulesetCondition.Amount;

            if (amount < AutoPreparedFlag * FlagMultiplier)
            {
                return;
            }

            _allSpells ??= DatabaseRepository.GetDatabase<SpellDefinition>().GetAllElements().ToList();

            var spell = _allSpells.ElementAtOrDefault((amount % FlagMultiplier) - 1);
            var repertoire = target.GetClassSpellRepertoire(CharacterClassDefinitions.Rogue);

            if (spell == null || repertoire == null)
            {
                return;
            }

            repertoire.AutoPreparedSpells.Remove(spell);
        }
    }

    private static void BuildConditionSpellStolen()
    {
        ConditionDefinitionBuilder
            .Create(ConditionSpellStolenName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDistracted)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddCustomSubFeatures(new OnConditionAddedOrRemovedSpellStolen())
            .AddToDB();
    }

    private sealed class OnConditionAddedOrRemovedSpellStolen : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var amount = rulesetCondition.Amount;

            if (amount <= 0 || amount >= FlagMultiplier || target.SpellRepertoires == null)
            {
                return;
            }

            _allSpells ??= DatabaseRepository.GetDatabase<SpellDefinition>().GetAllElements().ToList();

            var spell = _allSpells.ElementAtOrDefault(amount - 1);

            if (spell == null)
            {
                return;
            }

            var flags = 0;
            var repertoireIndex = 0;

            for (var i = 0; i < target.SpellRepertoires.Count; i++)
            {
                var repertoire = target.SpellRepertoires[i];
                var repertoireFlags = 0;

                if (repertoire.KnownSpells.Remove(spell))
                {
                    repertoireFlags |= KnownFlag;
                }

                if (repertoire.PreparedSpells.Remove(spell))
                {
                    repertoireFlags |= PreparedFlag;
                }

                if (repertoire.AutoPreparedSpells.Remove(spell))
                {
                    repertoireFlags |= AutoPreparedFlag;
                }

                if (repertoireFlags == 0)
                {
                    continue;
                }

                flags = repertoireFlags;
                repertoireIndex = i;

                break;
            }

            // remember where the spell came from
            rulesetCondition.Amount = amount + (flags * FlagMultiplier) + (repertoireIndex * RepertoireMultiplier);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var amount = rulesetCondition.Amount;
            var spellPart = amount % FlagMultiplier;
            var flags = amount / FlagMultiplier % 100;
            var repertoireIndex = amount / RepertoireMultiplier;

            if (spellPart <= 0 || flags == 0 || target.SpellRepertoires == null ||
                repertoireIndex >= target.SpellRepertoires.Count)
            {
                return;
            }

            _allSpells ??= DatabaseRepository.GetDatabase<SpellDefinition>().GetAllElements().ToList();

            var spell = _allSpells.ElementAtOrDefault(spellPart - 1);

            if (spell == null)
            {
                return;
            }

            var repertoire = target.SpellRepertoires[repertoireIndex];

            if ((flags & KnownFlag) != 0 && !repertoire.KnownSpells.Contains(spell))
            {
                repertoire.KnownSpells.Add(spell);
            }

            if ((flags & PreparedFlag) != 0 && !repertoire.PreparedSpells.Contains(spell))
            {
                repertoire.PreparedSpells.Add(spell);
            }

            if ((flags & AutoPreparedFlag) != 0 && !repertoire.AutoPreparedSpells.Contains(spell))
            {
                repertoire.AutoPreparedSpells.Add(spell);
            }
        }
    }
}
