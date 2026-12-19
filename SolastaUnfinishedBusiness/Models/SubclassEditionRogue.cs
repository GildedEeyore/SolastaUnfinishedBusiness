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
    // Versatile Trickster (level 13): a Bonus Action to distract a creature next to your Mage Hand, giving you
    // Advantage on attack rolls against it until the end of the turn
    //

    internal static FeatureDefinition BuildVersatileTrickster()
    {
        var conditionSelf = ConditionDefinitionBuilder
            .Create($"Condition{Name}VersatileTricksterSelf")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var conditionTarget = ConditionDefinitionBuilder
            .Create($"Condition{Name}VersatileTrickster")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionMarkedByHunter)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .AddFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}VersatileTrickster")
                    .SetGuiPresentationNoContent(true)
                    .SetAttackOnMeAdvantage(AdvantageType.Advantage)
                    .SetSituationalContext(SituationalContext.SourceHasCondition, conditionSelf)
                    .AddToDB())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}VersatileTrickster")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerRoguishHoodlumDirtyFighting)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionTarget, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionSelf, ConditionForm.ConditionOperation.Add, true, true)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c => SpellBuilders.GetMageHand(c) != null),
                new FilterTargetingCharacterVersatileTrickster())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}VersatileTrickster")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private sealed class FilterTargetingCharacterVersatileTrickster : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var hand = SpellBuilders.GetMageHand(__instance.ActionParams.ActingCharacter.RulesetCharacter);

            var isValid = hand != null && DistanceCalculation.GetDistanceFromCharacters(hand, target) <= 1;

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&MustBeWithinMageHandRange");
            }

            return isValid;
        }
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
    // saving throw against your spell save DC. On a failure the spell has no effect on you, the caster can't cast
    // that spell for 8 hours, and you regain an expended spell slot of up to the spell's level (4th at most).
    // The game can't hand the spell itself over, so this is the tactical equivalent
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

            // the caster can't cast that spell for 8 hours
            if (spell.SpellLevel > 0)
            {
                var index = SpellIndex(spell);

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
            }

            // the Arcane Trickster regains an expended slot of up to the spell's level (4th at most)
            var repertoire = rulesetDefender.GetClassSpellRepertoire(CharacterClassDefinitions.Rogue);

            if (repertoire == null)
            {
                yield break;
            }

            var maxLevel = System.Math.Min(System.Math.Max(spellEffect.SlotLevel, spell.SpellLevel), 4);

            for (var level = maxLevel; level >= 1; level--)
            {
                if (!repertoire.usedSpellsSlots.TryGetValue(level, out var used) || used <= 0)
                {
                    continue;
                }

                repertoire.usedSpellsSlots[level] = used - 1;
                repertoire.RepertoireRefreshed?.Invoke(repertoire);
                rulesetDefender.LogCharacterActivatesAbility(
                    Gui.Localize($"FeatureSet{Name}SpellThiefTitle"),
                    "Feedback/&RecoverSpellSlotOfLevel",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, level.ToString())]);

                break;
            }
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
