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
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using TA;
using TA.AI;
using TA.AI.Activities;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

// Spells from Arcana Unleashed
internal static partial class SpellBuilders
{
    private static int GetSpellSaveDcOf(RulesetCharacter rulesetCaster, SpellDefinition spell)
    {
        return rulesetCaster?.SpellRepertoires
            .Where(x => x.HasKnowledgeOfSpell(spell))
            .Select(x => x.SaveDC)
            .DefaultIfEmpty(13)
            .Max() ?? 13;
    }

    private static RollOutcome RollSaveAgainstSpell(
        RulesetCharacter rulesetTarget,
        int saveDc,
        string ability,
        BaseDefinition source,
        bool disadvantage = false)
    {
        var advantageTrends = new List<TrendInfo>();

        if (disadvantage)
        {
            advantageTrends.Add(new TrendInfo(-1, FeatureSourceType.Spell, source.Name, source));
        }

        var abilityModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
            rulesetTarget.TryGetAttributeValue(ability));

        rulesetTarget.RollSavingThrow(
            0,
            ability,
            null,
            new List<TrendInfo>(),
            advantageTrends,
            abilityModifier,
            saveDc,
            true,
            out var outcome,
            out _);

        return outcome;
    }

    private static bool IsFailure(RollOutcome outcome)
    {
        return outcome is RollOutcome.Failure or RollOutcome.CriticalFailure;
    }

    private static int RollDiceSum(int number, DieType dieType)
    {
        var total = 0;

        for (var i = 0; i < number; i++)
        {
            total += RollDie(dieType, AdvantageType.None, out _, out _);
        }

        return total;
    }

    // the creature (or its game location twin) that cast the spell a condition comes from
    private static bool TryGetConditionCaster(
        RulesetCharacter rulesetTarget,
        ConditionDefinition condition,
        out RulesetCondition activeCondition,
        out RulesetCharacter rulesetCaster)
    {
        rulesetCaster = null;

        if (!rulesetTarget.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, condition.Name, out activeCondition))
        {
            return false;
        }

        rulesetCaster = EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid);

        return rulesetCaster != null;
    }

    #region Power Word Pain

    internal static SpellDefinition BuildPowerWordPain()
    {
        const string NAME = "PowerWordPain";

        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            // 10 feet of Speed at most is about a third of the usual 30
            .SetBaseSpeedMultiplicativeModifier(0.34f)
            .AddToDB();

        var combatAffinity = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetMyAttackAdvantage(AdvantageType.Disadvantage)
            .AddToDB();

        // Disadvantage on D20 Tests except Constitution saving throws
        var savingThrowAffinity = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                AttributeDefinitions.Strength,
                AttributeDefinitions.Dexterity,
                AttributeDefinitions.Intelligence,
                AttributeDefinitions.Wisdom,
                AttributeDefinitions.Charisma)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionCharmed)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                movementAffinity,
                combatAffinity,
                savingThrowAffinity,
                FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityPoisoned)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("PowerWordPain", Properties.Resources.PowerWordPain, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    // the Charmed condition is only for targets with 100 Hit Points or fewer
                    .SetHitPointsFilter(1, 0, 100)
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(DamageTypeForce, 6, DieType.D8),
                        EffectFormBuilder
                            .Create()
                            .SetFilterId(1)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(PowerWordStun)
                    .Build())
            .AddToDB();

        condition.AddCustomSubFeatures(
            new MagicEffectInitiatedByMeSpellfireStorm(condition, spell),
            new CharacterBeforeTurnEndListenerPowerWordPain(condition, spell));

        return spell;
    }

    // at the end of each of its turns the Charmed target makes a Constitution saving throw, ending the spell on success
    private sealed class CharacterBeforeTurnEndListenerPowerWordPain(ConditionDefinition condition, SpellDefinition spell)
        : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter == null ||
                !TryGetConditionCaster(rulesetCharacter, condition, out var activeCondition, out var rulesetCaster))
            {
                return;
            }

            var outcome = RollSaveAgainstSpell(
                rulesetCharacter, GetSpellSaveDcOf(rulesetCaster, spell), AttributeDefinitions.Constitution, spell);

            if (!IsFailure(outcome))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }
        }
    }

    #endregion

    #region Wail of the Banshee

    internal static SpellDefinition BuildWailOfTheBanshee()
    {
        const string NAME = "WailOfTheBanshee";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("WailOfTheBanshee", Properties.Resources.WailOfTheBanshee, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(9)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique, 10)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    // up to 50 Hit Points dies, more than that makes a saving throw
                    .SetHitPointsFilter(0, 0, 50)
                    .SetHitPointsFilter(1, 51, 10000)
                    .SetHitPointsFilter(2, 51, 10000)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetFilterId(0)
                            .SetKillForm(KillCondition.UnderHitPoints, 0F, 50)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetFilterId(1)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePsychic, 12, DieType.D10)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetFilterId(2)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(ConditionDefinitions.ConditionDeafened1hour,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(FingerOfDeath)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyWailOfTheBanshee());

        return spell;
    }

    // a target is unaffected by the spell if it can't hear the caster
    private sealed class MagicEffectBeforeHitConfirmedOnEnemyWailOfTheBanshee : IMagicEffectBeforeHitConfirmedOnEnemy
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
            if (defender.RulesetActor != null &&
                defender.RulesetActor.HasConditionOfType(ConditionDefinitions.ConditionDeafened.Name))
            {
                actualEffectForms.Clear();
            }

            yield break;
        }
    }

    #endregion

    #region Disruptive Tune

    internal static SpellDefinition BuildDisruptiveTune()
    {
        const string NAME = "DisruptiveTune";

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionMagicAffinityBuilder
                    .Create($"MagicAffinity{NAME}")
                    .SetGuiPresentationNoContent(true)
                    .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
                    .AddToDB())
            .AddToDB();

        condition.AddCustomSubFeatures(new OnConditionAddedOrRemovedDisruptiveTune());

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("DisruptiveTune", Properties.Resources.DisruptiveTune, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Sphere, 4)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Counterspell)
                    .Build())
            .AddToDB();
    }

    // a target that fails the saving throw loses Concentration right away
    private sealed class OnConditionAddedOrRemovedDisruptiveTune : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            if (target.ConcentratedSpell != null)
            {
                target.TerminateSpell(target.ConcentratedSpell);
            }
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }
    }

    #endregion

    #region Enervation

    internal static SpellDefinition BuildEnervation()
    {
        const string NAME = "Enervation";

        // marks the drained target
        var conditionTarget = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionChilledByTouch)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, Sprites.GetSprite("Enervation", Properties.Resources.Enervation, 128))
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeNecrotic, 2, DieType.D8,
                                healFromInflictedDamage: HealFromInflictedDamage.Half)
                            .Build())
                    .SetParticleEffectParameters(VampiricTouch)
                    .Build())
            .AddToDB();

        var conditionSelf = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Self")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(power)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, VampiricTouch)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(5)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeNecrotic, 6, DieType.D8,
                                healFromInflictedDamage: HealFromInflictedDamage.Half)
                            .Build(),
                        // only a failed saving throw keeps the spell going
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionTarget, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder.AddConditionForm(conditionSelf, true))
                    .SetParticleEffectParameters(VampiricTouch)
                    .Build())
            .AddToDB();

        var duration = ComputeRoundsDuration(DurationType.Minute, 1);

        power.AddCustomSubFeatures(
            new FilterTargetingCharacterEnervation(conditionTarget),
            new ModifyPowerVisibility((character, _, _) =>
            {
                // only on the turns after the spell was cast
                return !character.TryGetConditionOfCategoryAndType(
                           AttributeDefinitions.TagEffect, conditionSelf.Name, out var condition) ||
                       condition.RemainingRounds < duration;
            }));

        conditionSelf.AddCustomSubFeatures(
            AddUsablePowersFromCondition.Marker,
            new ActionFinishedByMeEnervationCaster(spell, conditionTarget));

        conditionTarget.AddCustomSubFeatures(new ActionFinishedByMeEnervationTarget(spell, conditionTarget));

        // on a successful saving throw the spell ends after its initial damage
        spell.AddCustomSubFeatures(new PowerOrSpellFinishedByMeEnervation(spell, conditionTarget));

        return spell;
    }

    private sealed class FilterTargetingCharacterEnervation(ConditionDefinition conditionTarget)
        : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            if (target.RulesetCharacter == null)
            {
                return false;
            }

            var isValid = target.RulesetCharacter.HasConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, conditionTarget.Name);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&MustBeEnervation");
            }

            return isValid;
        }
    }

    private sealed class PowerOrSpellFinishedByMeEnervation(SpellDefinition spell, ConditionDefinition conditionTarget)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed || baseDefinition != spell)
            {
                yield break;
            }

            var target = action.ActionParams.TargetCharacters.FirstOrDefault();

            if (target?.RulesetCharacter == null ||
                target.RulesetCharacter.HasConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionTarget.Name))
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var rulesetSpell = rulesetCaster.SpellsCastByMe.FirstOrDefault(x => x.SpellDefinition == spell);

            if (rulesetSpell != null)
            {
                rulesetCaster.TerminateSpell(rulesetSpell);
            }
        }
    }

    // the spell ends if the target is ever outside the spell's range (60 feet)
    private sealed class ActionFinishedByMeEnervationTarget(SpellDefinition spell, ConditionDefinition conditionTarget)
        : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (Gui.Battle == null)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (!TryGetConditionCaster(rulesetCharacter, conditionTarget, out _, out var rulesetCaster))
            {
                yield break;
            }

            var caster = GameLocationCharacter.GetFromActor(rulesetCaster);

            if (caster != null && caster.IsWithinRange(action.ActingCharacter, 12))
            {
                yield break;
            }

            var rulesetSpell = rulesetCaster.SpellsCastByMe.FirstOrDefault(x => x.SpellDefinition == spell);

            if (rulesetSpell != null)
            {
                rulesetCaster.TerminateSpell(rulesetSpell);
            }
        }
    }

    private sealed class ActionFinishedByMeEnervationCaster(SpellDefinition spell, ConditionDefinition conditionTarget)
        : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (Gui.Battle == null || action.ActionType != ActionType.Move)
            {
                yield break;
            }

            var actingCharacter = action.ActingCharacter;
            var rulesetCaster = actingCharacter.RulesetCharacter;

            var stillInRange = Gui.Battle
                .GetContenders(actingCharacter, withinRange: 12)
                .Any(x =>
                    x.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionTarget.Name, out var activeCondition) &&
                    rulesetCaster.Guid == activeCondition.SourceGuid);

            if (stillInRange)
            {
                yield break;
            }

            var rulesetSpell = rulesetCaster.SpellsCastByMe.FirstOrDefault(x => x.SpellDefinition == spell);

            if (rulesetSpell != null)
            {
                rulesetCaster.TerminateSpell(rulesetSpell);
            }
        }
    }

    #endregion

    #region Detonate

    internal static SpellDefinition BuildDetonate()
    {
        const string NAME = "Detonate";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("Detonate", Properties.Resources.Detonate, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(9)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 100, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeFire, 10, DieType.D10)
                            .Build())
                    .SetParticleEffectParameters(Fireball)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new PowerOrSpellFinishedByMeDetonate(spell));

        return spell;
    }

    // the explosion originates from the target: every other creature within 60 feet makes a Dexterity saving throw
    private sealed class PowerOrSpellFinishedByMeDetonate(SpellDefinition spell) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed || baseDefinition != spell)
            {
                yield break;
            }

            var caster = action.ActingCharacter;
            var target = action.ActionParams.TargetCharacters.FirstOrDefault();

            if (target?.RulesetCharacter == null)
            {
                yield break;
            }

            var saveDc = action.ActionParams.RulesetEffect is RulesetEffectSpell { SpellRepertoire: not null } effectSpell
                ? effectSpell.SpellRepertoire.SaveDC
                : GetSpellSaveDcOf(caster.RulesetCharacter, spell);

            // Disadvantage on the saving throws if the spell reduced the target to 0 Hit Points
            var targetDown = target.RulesetCharacter.CurrentHitPoints <= 0 ||
                             target.RulesetCharacter.IsDeadOrDyingOrUnconscious;

            var victims = ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                .Where(x => x != target &&
                            x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                            DistanceCalculation.GetDistanceFromCharacters(target, x) <= 12)
                .ToList();

            foreach (var victim in victims)
            {
                var outcome = RollSaveAgainstSpell(
                    victim.RulesetCharacter, saveDc, AttributeDefinitions.Dexterity, spell, targetDown);
                var damage = RollDiceSum(10, DieType.D10);

                if (!IsFailure(outcome))
                {
                    damage /= 2;
                }

                PsionDisciplines.InflictDamage(caster, victim, damage, DamageTypeFire);
            }
        }
    }

    #endregion

    #region Vision of Elapsing Eons

    internal static SpellDefinition BuildVisionOfElapsingEons()
    {
        const string NAME = "VisionOfElapsingEons";

        var condition = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionParalyzed, $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetConditionType(ConditionType.Detrimental)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("VisionOfElapsingEons", Properties.Resources.VisionOfElapsingEons, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolIllusion)
            .SetSpellLevel(9)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetDamageForm(DamageTypePsychic, 10, DieType.D12)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(PhantasmalKiller)
                    .Build())
            .AddToDB();

        // an ally within 5 feet of the target can take an action to shake it free from the illusion
        var powerShakeFree = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}ShakeFree")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerOathOfDevotionTurnUnholy)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(condition, ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddToDB();

        var conditionShakeFree = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ShakeFree")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(powerShakeFree)
            .AddToDB();

        conditionShakeFree.AddCustomSubFeatures(AddUsablePowersFromCondition.Marker);
        powerShakeFree.AddCustomSubFeatures(new FilterTargetingCharacterVisionShakeFree(condition));
        condition.AddCustomSubFeatures(
            new CharacterBeforeTurnEndListenerVisionOfElapsingEons(condition, spell),
            new OnConditionAddedOrRemovedVisionOfElapsingEons(conditionShakeFree));

        return spell;
    }

    // only a creature held by the vision is a valid target of the Shake Free action
    private sealed class FilterTargetingCharacterVisionShakeFree(ConditionDefinition condition)
        : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            return target.RulesetCharacter != null &&
                   target.RulesetCharacter.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, condition.Name);
        }
    }

    // while the target is held, every ally of the caster can act to shake it free
    private sealed class OnConditionAddedOrRemovedVisionOfElapsingEons(ConditionDefinition conditionShakeFree)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);
            var targetCharacter = GameLocationCharacter.GetFromActor(target);

            if (rulesetCaster == null || targetCharacter == null)
            {
                return;
            }

            foreach (var ally in ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                         .Where(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                                     x != targetCharacter &&
                                     x.IsOppositeSide(targetCharacter.Side))
                         .ToList())
            {
                ally.RulesetCharacter.InflictCondition(
                    conditionShakeFree.Name,
                    DurationType.Permanent,
                    0,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name,
                    1,
                    conditionShakeFree.Name,
                    0,
                    0,
                    0);
            }
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            foreach (var character in ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                         .Where(x => x.RulesetCharacter != null)
                         .ToList())
            {
                if (character.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionShakeFree.Name, out var activeCondition) &&
                    activeCondition.SourceGuid == rulesetCondition.SourceGuid)
                {
                    character.RulesetCharacter.RemoveCondition(activeCondition);
                }
            }
        }
    }

    // at the end of each of its turns the Paralyzed target repeats the saving throw: a failure adds a level of
    // Exhaustion, a success ends the spell
    private sealed class CharacterBeforeTurnEndListenerVisionOfElapsingEons(
        ConditionDefinition condition, SpellDefinition spell) : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter == null ||
                !TryGetConditionCaster(rulesetCharacter, condition, out var activeCondition, out var rulesetCaster))
            {
                return;
            }

            var outcome = RollSaveAgainstSpell(
                rulesetCharacter, GetSpellSaveDcOf(rulesetCaster, spell), AttributeDefinitions.Intelligence, spell);

            if (!IsFailure(outcome))
            {
                rulesetCharacter.RemoveCondition(activeCondition);

                return;
            }

            rulesetCharacter.InflictCondition(
                DirgeExhaustedName,
                DurationType.Permanent,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCaster.Guid,
                rulesetCaster.CurrentFaction.Name,
                1,
                DirgeExhaustedName,
                0,
                0,
                0);
        }
    }

    #endregion

    #region Transfix

    internal static SpellDefinition BuildTransfix()
    {
        const string NAME = "Transfix";

        #region Approach AI Behavior

        var scorerApproach = AiHelpers.CreateActivityScorer(FixesContext.DecisionMoveAfraid, "MoveScorer_TransfixApproach");

        // the same inversion Command: Approach uses, keyed on this spell's condition
        scorerApproach.scorer.WeightedConsiderations[2].Consideration.stringParameter = $"Condition{NAME}";
        scorerApproach.scorer.WeightedConsiderations[1].Consideration.stringParameter = $"Condition{NAME}";

        var decisionApproach = DecisionDefinitionBuilder
            .Create("Move_TransfixApproach")
            .SetGuiPresentationNoContent(true)
            .SetDecisionDescription(
                "Go as close as possible to the caster.",
                nameof(Move),
                scorerApproach)
            .AddToDB();

        var packageApproach = DecisionPackageDefinitionBuilder
            .Create("TransfixApproach")
            .SetGuiPresentationNoContent(true)
            .SetWeightedDecisions(new WeightedDecisionDescription { decision = decisionApproach, weight = 9 })
            .AddToDB();

        #endregion

        // Charmed and Incapacitated: only the movement toward the caster is left
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionCharmed)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{NAME}")
                    .SetGuiPresentationNoContent(true)
                    .SetAllowedActionTypes(false, false, true, false, false, false)
                    .AddToDB(),
                FeatureDefinitionMagicAffinitys.MagicAffinityCantConcentrate)
            .SetBrain(packageApproach, forceBehavior: true, fearSource: true)
            .AddToDB();

        // on later turns a Magic action targets another creature
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Retarget")
            .SetGuiPresentation($"{NAME}Retarget", Category.Spell, HoldPerson)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Charisma, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(HoldPerson)
                    .Build())
            .AddToDB();

        var conditionSelf = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Self")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(power)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("Transfix", Properties.Resources.Transfix, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Charisma, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder.AddConditionForm(conditionSelf, true))
                    .SetParticleEffectParameters(HoldPerson)
                    .Build())
            .AddToDB();

        condition.AddCustomSubFeatures(new CharacterBeforeTurnEndListenerTransfix(condition, spell));
        conditionSelf.AddCustomSubFeatures(
            AddUsablePowersFromCondition.Marker,
            new OnConditionAddedOrRemovedTransfixSelf(condition));
        power.AddCustomSubFeatures(new PowerOrSpellFinishedByMeTransfixRetarget(power, condition));

        return spell;
    }

    // the target that ends its turn within 5 feet of the caster takes 4d8 psychic damage
    private sealed class CharacterBeforeTurnEndListenerTransfix(ConditionDefinition condition, SpellDefinition spell)
        : ICharacterBeforeTurnEndListener, IMoveStepStarted
    {
        // before it moves into damaging terrain (zones such as Spike Growth, Wall of Fire or Cloudkill, pits, lava) the
        // target repeats the saving throw and, on a success, the spell ends on it
        public void MoveStepStarted(GameLocationCharacter mover, int3 source, int3 destination)
        {
            var rulesetMover = mover.RulesetCharacter;
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();

            if (rulesetMover == null ||
                !positioningService.IsDangerousPosition(mover, destination) ||
                positioningService.IsDangerousPosition(mover, source) ||
                !TryGetConditionCaster(rulesetMover, condition, out var activeCondition, out var rulesetCaster))
            {
                return;
            }

            var outcome = RollSaveAgainstSpell(
                rulesetMover, GetSpellSaveDcOf(rulesetCaster, spell), AttributeDefinitions.Charisma, spell);

            if (!IsFailure(outcome))
            {
                rulesetMover.RemoveCondition(activeCondition);
            }
        }

        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter == null ||
                !TryGetConditionCaster(rulesetCharacter, condition, out _, out var rulesetCaster))
            {
                return;
            }

            var caster = GameLocationCharacter.GetFromActor(rulesetCaster);

            if (caster == null || !caster.IsWithinRange(locationCharacter, 1))
            {
                return;
            }

            PsionDisciplines.InflictDamage(caster, locationCharacter, RollDiceSum(4, DieType.D8), DamageTypePsychic);
        }
    }

    // the spell frees every creature it holds when it ends
    private sealed class OnConditionAddedOrRemovedTransfixSelf(ConditionDefinition condition) : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            foreach (var victim in ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                         .Where(x => x.RulesetCharacter != null)
                         .ToList())
            {
                if (victim.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, condition.Name, out var activeCondition) &&
                    activeCondition.SourceGuid == target.Guid)
                {
                    victim.RulesetCharacter.RemoveCondition(activeCondition);
                }
            }
        }
    }

    // targeting another creature frees the previous one
    private sealed class PowerOrSpellFinishedByMeTransfixRetarget(
        FeatureDefinitionPower power, ConditionDefinition condition) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed || baseDefinition != power)
            {
                yield break;
            }

            var casterGuid = action.ActingCharacter.RulesetCharacter.Guid;
            var newTargets = action.ActionParams.TargetCharacters;

            // a failed saving throw leaves the previous creature in place
            if (!newTargets.Any(x => x.RulesetCharacter != null &&
                                     x.RulesetCharacter.HasConditionOfCategoryAndType(
                                         AttributeDefinitions.TagEffect, condition.Name)))
            {
                yield break;
            }

            foreach (var victim in ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                         .Where(x => x.RulesetCharacter != null && !newTargets.Contains(x))
                         .ToList())
            {
                if (victim.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, condition.Name, out var activeCondition) &&
                    activeCondition.SourceGuid == casterGuid)
                {
                    victim.RulesetCharacter.RemoveCondition(activeCondition);
                }
            }
        }
    }

    #endregion

    #region Homunculus Servant

    internal static SpellDefinition BuildHomunculusServant()
    {
        const string NAME = "HomunculusServant";

        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);
        var baseAttack = GetSummonSpiritBaseAttack(MonsterDefinitions.Eagle_Matriarch, "Attack_DLC1_Mana_Crafter_Dagger_Ranged");

        // Channel Magic: while the homunculus can react and is within 120 feet, the caster's touch spells can be
        // delivered through it
        var conditionChannelMagic = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ChannelMagic")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var channelMagic = new ChannelMagicHomunculusServant();

        conditionChannelMagic.AddCustomSubFeatures(channelMagic);
        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the homunculus' stats, so one homunculus is built per slot level
        for (var level = 2; level <= 5; level++)
        {
            // Force Strike: the caster's spell attack modifier is added by the AttackRoll condition
            var attack = BuildSummonSpiritAttack(
                baseAttack,
                $"Attack{NAME}ForceStrike{level}",
                $"Attack{NAME}ForceStrike",
                EffectFormBuilder.DamageForm(DamageTypeForce, 1, DieType.D6, level));

            var homunculus = MonsterDefinitionBuilder
                .Create(MonsterDefinitions.Eagle_Matriarch, $"{NAME}{level}")
                .SetOrUpdateGuiPresentation(NAME, Category.Monster)
                .SetFeatures(
                    BuildSummonSpiritInitiative(NAME),
                    FeatureDefinitionSenses.SenseNormalVision,
                    FeatureDefinitionSenses.SenseDarkvision12,
                    FeatureDefinitionMoveModes.MoveModeMove4,
                    FeatureDefinitionMoveModes.MoveModeFly6,
                    FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                    FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity,
                    FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity,
                    // Evasion
                    FeatureDefinitionSavingThrowAffinitys.SavingThrowAffinityRogueEvasion)
                .SetMonsterPresentation(
                    MonsterPresentationBuilder
                        .Create()
                        .SetAllPrefab(MonsterDefinitions.Eagle_Matriarch.MonsterPresentation)
                        .SetPhantom()
                        .SetModelScale(0.5f)
                        .SetHasMonsterPortraitBackground(true)
                        .SetCanGeneratePortrait(true)
                        .Build())
                .SetAttackIterations(new MonsterAttackIteration(attack, 1))
                .SetArmorClass(13)
                .SetAbilityScores(4, 15, 12, 10, 10, 7)
                // Magic Bond: the spell's level is added to every saving throw
                .SetSavingThrowScores(
                    (AttributeDefinitions.Strength, -3 + level),
                    (AttributeDefinitions.Dexterity, 2 + level),
                    (AttributeDefinitions.Constitution, 1 + level),
                    (AttributeDefinitions.Intelligence, level),
                    (AttributeDefinitions.Wisdom, level),
                    (AttributeDefinitions.Charisma, -2 + level))
                .SetSkillScores()
                .SetHitDice(DieType.D4, level)
                .SetStandardHitPoints(5 + (5 * level))
                .SetSizeDefinition(CharacterSizeDefinitions.Tiny)
                .SetAlignment("Neutral")
                .SetCharacterFamily("Construct")
                .SetCreatureTags(NAME)
                .SetChallengeRating(0)
                .NoExperienceGain()
                .SetDroppedLootDefinition(null)
                .SetFullyControlledWhenAllied(true)
                .SetDefaultFaction(FactionDefinitions.Party)
                .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
                .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
                .AddToDB();

            var subSpell = SpellDefinitionBuilder
                .Create($"{NAME}{level}")
                .SetGuiPresentation(NAME, Category.Spell, Sprites.GetSprite("HomunculusServant", Properties.Resources.HomunculusServant, 128))
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
                .SetSpellLevel(2)
                .SetCastingTime(ActivationTime.Hours1)
                .SetRitualCasting(ActivationTime.Hours1)
                .SetMaterialComponent(MaterialComponentType.Mundane)
                .SetSomaticComponent(true)
                .SetVerboseComponent(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Buff)
                .SetUniqueInstance()
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Permanent)
                        .SetTargetingData(Side.Ally, RangeType.Distance, 2, TargetType.Position)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetSummonCreatureForm(1, homunculus.Name)
                                .Build(),
                            EffectFormBuilder.AddConditionForm(conditionChannelMagic, true))
                        .SetParticleEffectParameters(ConjureAnimalsOneBeast)
                        .Build())
                .AddCustomSubFeatures(
                    SkipEffectRemovalOnLocationChange.Always,
                    new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll))
                .AddToDB();

            UpcastConjureElementalAndFey.RegisterSlotLevelSubspell(subSpell, level);
            subSpells.Add(subSpell);
        }

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("HomunculusServant", Properties.Resources.HomunculusServant, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Hours1)
            .SetRitualCasting(ActivationTime.Hours1)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                // UI Only
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 2, TargetType.Position)
                    .Build())
            .SetSubSpells([.. subSpells])
            .AddToDB();

        // casting it again replaces the homunculus from the first casting
        ForceGlobalUniqueEffects.AddToGroup(ForceGlobalUniqueEffects.Group.HomunculusServant, [.. subSpells]);

        return spell;
    }

    #endregion

    // the homunculus uses its reaction to deliver a touch spell the caster casts from up to 120 feet away
    private sealed class ChannelMagicHomunculusServant
        : IModifyEffectDescription, IFilterTargetingByCaster, IPowerOrSpellFinishedByMe
    {
        private const string HomunculusName = "HomunculusServant";

        private static GameLocationCharacter FindHomunculus(RulesetCharacter rulesetCaster)
        {
            return ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                .FirstOrDefault(x =>
                    x.RulesetCharacter is RulesetCharacterMonster
                    {
                        IsDeadOrDyingOrUnconscious: false
                    } monster &&
                    monster.MonsterDefinition.Name.StartsWith(HomunculusName) &&
                    EffectHelpers.GetSummoner(monster) == rulesetCaster);
        }

        private static bool IsTouchSpell(BaseDefinition definition)
        {
            return definition is SpellDefinition spell &&
                   spell.EffectDescription.RangeType == RangeType.Touch &&
                   spell.EffectDescription.TargetType != TargetType.Self;
        }

        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            if (!IsTouchSpell(definition) || effectDescription.RangeType != RangeType.Touch)
            {
                return false;
            }

            var homunculus = FindHomunculus(character);
            var caster = GameLocationCharacter.GetFromActor(character);

            return homunculus != null && caster != null && homunculus.CanReact() && caster.IsWithinRange(homunculus, 24);
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.RangeType = RangeType.Distance;
            effectDescription.rangeParameter = 24;

            return effectDescription;
        }

        // a target outside the caster's own reach must be within reach of the homunculus
        public bool IsValid(CursorLocationSelectTarget cursor, GameLocationCharacter caster, GameLocationCharacter target)
        {
            var source = cursor.ActionParams.activeEffect?.SourceDefinition;

            if (!IsTouchSpell(source) || cursor.effectDescription is not { RangeType: RangeType.Distance } ||
                caster.IsWithinRange(target, 1))
            {
                return true;
            }

            var homunculus = FindHomunculus(caster.RulesetCharacter);

            if (homunculus != null && homunculus.CanReact() && homunculus.IsWithinRange(target, 1))
            {
                return true;
            }

            cursor.actionModifier.FailureFlags.Add("Failure/&FailureFlagNotWithinReachOfHomunculus");

            return false;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;

            if (!IsTouchSpell(baseDefinition) || action.Countered || action.ExecutionFailed ||
                !action.ActionParams.TargetCharacters.Any(x => !caster.IsWithinRange(x, 1)))
            {
                yield break;
            }

            FindHomunculus(caster.RulesetCharacter)?.SpendActionType(ActionType.Reaction);
        }
    }

    #region Ego Whip

    internal static SpellDefinition BuildEgoWhip()
    {
        const string NAME = "EgoWhip";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("EgoWhip", Properties.Resources.EgoWhip, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Reaction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Charisma, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetParticleEffectParameters(Counterspell)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new TryAlterOutcomeSavingThrowEgoWhip(spell));

        return spell;
    }

    // reaction when a creature within 30 feet makes a Charisma saving throw: it makes a Charisma saving throw and, on
    // a failure, subtracts 1d8 from the result
    private sealed class TryAlterOutcomeSavingThrowEgoWhip(SpellDefinition spell) : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;

            // a roll that can't be turned into a failure by 1d8 isn't worth the reaction
            if (savingThrowData.SavingThrowAbility != AttributeDefinitions.Charisma ||
                savingThrowData.SaveOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                savingThrowData.SaveOutcomeDelta >= 8 ||
                helper == defender ||
                !defender.IsOppositeSide(helper.Side) ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                !helper.CanReact() ||
                !helper.IsWithinRange(defender, 6) ||
                !helper.CanPerceiveTarget(defender) ||
                !rulesetHelper.AreSpellComponentsValid(spell))
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToCastSpell(spell, defender, helper, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                var outcome = RollSaveAgainstSpell(
                    defender.RulesetCharacter,
                    GetSpellSaveDcOf(rulesetHelper, spell),
                    AttributeDefinitions.Charisma,
                    spell);

                if (!IsFailure(outcome))
                {
                    return;
                }

                var reduction = RollDiceSum(1, DieType.D8);

                savingThrowData.SaveOutcomeDelta -= reduction;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                rulesetHelper.LogCharacterActivatesAbility(
                    "Spell/&EgoWhipTitle",
                    "Feedback/&EgoWhipUsed",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.Player, helper.Name),
                        (ConsoleStyleDuplet.ParameterType.Player, defender.Name),
                        (ConsoleStyleDuplet.ParameterType.Negative, reduction.ToString())
                    ]);
            }
        }
    }

    #endregion

    #region Summon Astral Entity

    internal static SpellDefinition BuildSummonAstralEntity()
    {
        const string NAME = "SummonAstralEntity";

        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove6,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
            FeatureDefinitionDamageAffinitys.DamageAffinityPsychicImmunity
        };

        var attackCrystal = GetSummonSpiritBaseAttack(MonsterDefinitions.Ghoul, "Attack_Ghoul_Claw");
        var attackSplash = GetSummonSpiritBaseAttack(MonsterDefinitions.Skeleton_Archer, "Attack_Skeleton_ShortBow");
        var attackRay = GetSummonSpiritBaseAttack(MonsterDefinitions.Skeleton_Archer, "Attack_Skeleton_ShortBow");

        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the spirit's stats, so build one spirit per form and slot level
        for (var level = 3; level <= 9; level++)
        {
            var bonus = 3 + level;

            var crystal = BuildAstralSpirit(
                "Crystal", level, MonsterDefinitions.Ghoul, 13 + level,
                BuildSummonSpiritAttack(
                    attackCrystal, $"Attack{NAME}Crystal{level}", $"Attack{NAME}CrystalStrike",
                    EffectFormBuilder.DamageForm(DamageTypePiercing, 1, DieType.D10, bonus)),
                commonFeatures);

            // range 30 feet
            var splashAttack = BuildSummonSpiritAttack(
                attackSplash, $"Attack{NAME}Ectoplasmic{level}", $"Attack{NAME}EctoplasmicSplash",
                EffectFormBuilder.DamageForm(DamageTypePsychic, 1, DieType.D6, bonus));

            splashAttack.closeRange = 6;
            splashAttack.maxRange = 6;

            var ectoplasmic = BuildAstralSpirit(
                "Ectoplasmic", level, MonsterDefinitions.Ghost, 11 + level, splashAttack, commonFeatures);

            // range 120 feet
            var rayAttack = BuildSummonSpiritAttack(
                attackRay, $"Attack{NAME}Ghostly{level}", $"Attack{NAME}EphemeralRay",
                EffectFormBuilder.DamageForm(DamageTypePsychic, 1, DieType.D8, bonus));

            rayAttack.closeRange = 24;
            rayAttack.maxRange = 24;

            var ghostly = BuildAstralSpirit(
                "Ghostly", level, MonsterDefinitions.Ghost, 11 + level, rayAttack,
                [.. commonFeatures, FeatureDefinitionMoveModes.MoveModeFly6]);

            subSpells.Add(BuildAstralSubSpell("Crystal", level, crystal,
                Sprites.GetSprite("SpellRaiseGhoul", Properties.Resources.SpellRaiseGhoul, 128)));
            subSpells.Add(BuildAstralSubSpell("Ectoplasmic", level, ectoplasmic,
                Sprites.GetSprite("SpellRaiseSkeletonArcher", Properties.Resources.SpellRaiseSkeletonArcher, 128)));
            subSpells.Add(BuildAstralSubSpell("Ghostly", level, ghostly,
                Sprites.GetSprite("SpellRaiseGhost", Properties.Resources.SpellRaiseGhost, 128)));
        }

        foreach (var subSpell in subSpells)
        {
            subSpell.AddCustomSubFeatures(new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll));
        }

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("SummonAstralEntity", Properties.Resources.SummonAstralEntity, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(3)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                // UI Only
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 18, TargetType.Position)
                    .Build())
            .SetSubSpells([.. subSpells])
            .AddToDB();
    }

    private static MonsterDefinition BuildAstralSpirit(
        string form,
        int level,
        MonsterDefinition baseMonster,
        int armorClass,
        MonsterAttackDefinition attack,
        FeatureDefinition[] features)
    {
        const string NAME = "SummonAstralEntity";

        return MonsterDefinitionBuilder
            .Create(baseMonster, $"{NAME}{form}Spirit{level}")
            .SetOrUpdateGuiPresentation($"{NAME}{form}Spirit", Category.Monster)
            .SetFeatures(features)
            .SetAttackIterations(new MonsterAttackIteration(attack, level / 2))
            // 11 + the spell's level, +2 for the Crystal Entity (the base level here is already included)
            .SetArmorClass(armorClass)
            .SetAbilityScores(16, 12, 11, 16, 12, 10)
            .SetSavingThrowScores()
            .SetSkillScores()
            .SetStandardHitPoints(40 + (10 * (level - 3)))
            .SetSizeDefinition(CharacterSizeDefinitions.Medium)
            .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
            .SetCharacterFamily(CharacterFamilyDefinitions.Aberration.Name)
            .SetCreatureTags(NAME)
            .SetChallengeRating(0)
            .NoExperienceGain()
            .SetDroppedLootDefinition(null)
            .SetFullyControlledWhenAllied(true)
            .SetDefaultFaction(FactionDefinitions.Party)
            .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
            .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
            .AddToDB();
    }

    private static SpellDefinition BuildAstralSubSpell(
        string form,
        int level,
        MonsterDefinition spirit,
        UnityEngine.AddressableAssets.AssetReferenceSprite sprite)
    {
        const string NAME = "SummonAstralEntity";

        var subSpell = SpellDefinitionBuilder
            .Create($"{NAME}{form}{level}")
            .SetGuiPresentation($"{NAME}{form}", Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(3)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 18, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonCreatureForm(1, spirit.Name)
                            .Build())
                    .SetParticleEffectParameters(VampiricTouch)
                    .Build())
            .AddToDB();

        UpcastConjureElementalAndFey.RegisterSlotLevelSubspell(subSpell, level);

        return subSpell;
    }

    #endregion

    #region Thought Form

    internal static SpellDefinition BuildThoughtForm()
    {
        const string NAME = "ThoughtForm";

        // once a creature has regained a slot from this spell it can't do so again until it finishes a Long Rest
        var conditionRecharged = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Recharged")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetConditionType(ConditionType.Neutral)
            .SetSpecialDuration(DurationType.Day, 1)
            .AddToDB();

        EffectDescription BuildRechargeEffect(RangeType rangeType, TargetType targetType)
        {
            return EffectDescriptionBuilder
                .Create()
                .SetDurationData(DurationType.UntilLongRest)
                .SetTargetingData(Side.Ally, rangeType, rangeType == RangeType.Touch ? 1 : 0, targetType)
                .SetEffectForms(EffectFormBuilder.ConditionForm(conditionRecharged))
                .SetParticleEffectParameters(PowerWordStun)
                .Build();
        }

        // Psionic Recharge, on yourself or on a creature you touch
        var powerSelf = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}RechargeSelf")
            .SetGuiPresentation($"{NAME}Recharge", Category.Spell, PowerWordStun)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(BuildRechargeEffect(RangeType.Self, TargetType.Self))
            .AddToDB();

        var powerTouch = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}RechargeTouch")
            .SetGuiPresentation($"{NAME}Recharge", Category.Spell, PowerWordStun)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(BuildRechargeEffect(RangeType.Touch, TargetType.IndividualsUnique))
            .AddToDB();

        powerTouch.AddCustomSubFeatures(new FilterTargetingCharacterThoughtForm(conditionRecharged));
        powerSelf.AddCustomSubFeatures(
            new FilterTargetingCharacterThoughtForm(conditionRecharged),
            new PowerOrSpellFinishedByMeThoughtForm(powerSelf, conditionRecharged));
        powerTouch.AddCustomSubFeatures(new PowerOrSpellFinishedByMeThoughtForm(powerTouch, conditionRecharged));

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                FeatureDefinitionMoveModes.MoveModeFly12,
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                FeatureDefinitionDamageAffinitys.DamageAffinityPsychicImmunity,
                FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity,
                powerSelf,
                powerTouch)
            .AddToDB();

        condition.AddCustomSubFeatures(AddUsablePowersFromCondition.Marker);

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("ThoughtForm", Properties.Resources.ThoughtForm, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(6)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(PowerWordStun)
                    .Build())
            .AddToDB();
    }

    private sealed class FilterTargetingCharacterThoughtForm(ConditionDefinition conditionRecharged)
        : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var isValid = target.RulesetCharacter != null &&
                          !target.RulesetCharacter.HasConditionOfCategoryAndType(
                              AttributeDefinitions.TagEffect, conditionRecharged.Name);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&AlreadyRechargedByThoughtForm");
            }

            return isValid;
        }
    }

    // the creature rolls 1d6 and regains one expended spell slot of half the number rolled (round up) or lower
    private sealed class PowerOrSpellFinishedByMeThoughtForm(
        FeatureDefinitionPower power, ConditionDefinition conditionRecharged) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed || baseDefinition != power)
            {
                yield break;
            }

            var maxLevel = (RollDiceSum(1, DieType.D6) + 1) / 2;
            var targets = action.ActionParams.TargetCharacters.Count > 0
                ? action.ActionParams.TargetCharacters
                : [action.ActingCharacter];

            foreach (var target in targets.Where(x => x.RulesetCharacter != null))
            {
                // a creature that already regained a slot has no condition form applied by the filter above
                foreach (var repertoire in target.RulesetCharacter.SpellRepertoires)
                {
                    var level = Enumerable.Range(1, maxLevel).Reverse().FirstOrDefault(x =>
                        repertoire.usedSpellsSlots.TryGetValue(x, out var used) && used > 0);

                    if (level == 0)
                    {
                        continue;
                    }

                    repertoire.RecoverMissingSlots(new Dictionary<int, int> { { level, 1 } });

                    break;
                }
            }
        }
    }

    #endregion
}
