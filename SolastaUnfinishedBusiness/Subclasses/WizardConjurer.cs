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
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class WizardConjurer : AbstractSubclass
{
    internal const string Name = "WizardConjurer";
    internal const string SpellTag = "Conjurer";

    private const string ConjuredCreatureCondition = "ConditionConjuredCreature";

    private static readonly SpellListDefinition SpellListConjurer = SpellListDefinitionBuilder
        .Create(SpellListDefinitions.SpellListWizard, $"SpellList{Name}")
        .AddToDB();

    // no spell tag here as this works correctly with vanilla
    private static readonly FeatureDefinitionPointPool PointPoolSavant = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}Savant")
        .SetGuiPresentation(Category.Feature)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 2, SpellListConjurer)
        .AddToDB();

    // need spell tag here to get this offered on level up and
    // let custom behavior at CharacterBuildingManager.FinalizeCharacter grant the spell
    private static readonly FeatureDefinitionPointPool PointPoolSavantProgression = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}SavantProgression")
        .SetGuiPresentationNoContent(true)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 1, SpellListConjurer, SpellTag)
        .AddToDB();

    private static SpellDefinition[] _conjurationSpells;

    public WizardConjurer()
    {
        // LEVEL 03 (02 unless the wizard learns the school at level 3)

        // Benign Transposition

        var featureDistantTransposition = FeatureDefinitionBuilder
            .Create($"Feature{Name}DistantTransposition")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var powerBenignTransposition = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BenignTransposition")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var modifyRange = new ModifyEffectDescriptionDistantTransposition(featureDistantTransposition);

        var powerBenignTranspositionTeleport = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}BenignTranspositionTeleport")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetSharedPool(ActivationTime.BonusAction, powerBenignTransposition)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .UseQuickAnimations()
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddCustomSubFeatures(modifyRange)
            .AddToDB();

        var powerBenignTranspositionSwap = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}BenignTranspositionSwap")
            .SetGuiPresentation(Category.Feature, DimensionDoor)
            .SetSharedPool(ActivationTime.BonusAction, powerBenignTransposition)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(ExtraMotionType.CustomSwap, 1)
                            .Build())
                    .UseQuickAnimations()
                    .SetParticleEffectParameters(DimensionDoor)
                    .Build())
            .AddCustomSubFeatures(modifyRange, new FilterTargetingCharacterMediumOrSmaller())
            .AddToDB();

        // LEVEL 06

        // Distant Transposition

        var powerDistantTranspositionRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}DistantTranspositionRestore")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerDistantTranspositionRestore.AddCustomSubFeatures(
            new CustomBehaviorRestoreUseWithSpellSlot(powerDistantTranspositionRestore, powerBenignTransposition, 3));

        var featureSetDistantTransposition = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}DistantTransposition")
            .SetGuiPresentation($"Feature{Name}DistantTransposition", Category.Feature)
            .SetFeatureSet(featureDistantTransposition, powerDistantTranspositionRestore)
            .AddToDB();

        // Durable Summons

        var conditionDurableSummons = ConditionDefinitionBuilder
            .Create($"Condition{Name}DurableSummons")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                DamageAffinityAcidResistance,
                DamageAffinityBludgeoningResistanceTrue,
                DamageAffinityColdResistance,
                DamageAffinityFireResistance,
                DamageAffinityLightningResistance,
                DamageAffinityPiercingResistanceTrue,
                DamageAffinityPoisonResistance,
                DamageAffinitySlashingResistanceTrue,
                DamageAffinityThunderResistance)
            .AddToDB();

        conditionDurableSummons.AddCustomSubFeatures(
            new CustomBehaviorEndWithoutTemporaryHitPoints(conditionDurableSummons));

        var featureDurableSummons = FeatureDefinitionBuilder
            .Create($"Feature{Name}DurableSummons")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureDurableSummons.AddCustomSubFeatures(
            new MagicEffectFinishedByMeDurableSummons(featureDurableSummons, conditionDurableSummons));

        // LEVEL 10

        // Focused Conjuration

        var featureFocusedConjuration = FeatureDefinitionBuilder
            .Create($"Feature{Name}FocusedConjuration")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PreventRemoveConcentrationOnDamageFocusedConjuration())
            .AddToDB();

        // LEVEL 14

        // Splintered Summons

        var conditionSplinteredSummons = ConditionDefinitionBuilder
            .Create($"Condition{Name}SplinteredSummons")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHindered)
            .SetPossessive()
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{Name}SplinteredSummons")
                    .SetGuiPresentationNoContent(true)
                    .SetAddConditionAmount(AttributeDefinitions.HitPoints)
                    .AddToDB())
            .AddToDB();

        // the activated power only arms this condition; the next qualifying summon spell then splits
        var conditionSplinteredSummonsReady = ConditionDefinitionBuilder
            .Create($"Condition{Name}SplinteredSummonsReady")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        var powerSplinteredSummons = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SplinteredSummons")
            .SetGuiPresentation(Category.Feature, ConjureElemental)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionSplinteredSummonsReady))
                    .SetParticleEffectParameters(ConjureElemental)
                    .Build())
            .AddToDB();

        // the use is spent on activation, so give it back if the condition ends without splitting a spell
        conditionSplinteredSummonsReady.AddCustomSubFeatures(
            new RefundUnusedSplinteredSummons(powerSplinteredSummons));

        powerSplinteredSummons.AddCustomSubFeatures(
            new MagicEffectFinishedByMeSplinteredSummons(
                conditionSplinteredSummons, conditionSplinteredSummonsReady, featureDurableSummons,
                conditionDurableSummons));

        var powerSplinteredSummonsRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SplinteredSummonsRestore")
            .SetGuiPresentation(Category.Feature, ConjureElemental)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerSplinteredSummonsRestore.AddCustomSubFeatures(
            new CustomBehaviorRestoreUseWithSpellSlot(powerSplinteredSummonsRestore, powerSplinteredSummons, 5));

        var featureSetSplinteredSummons = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SplinteredSummons")
            .SetGuiPresentation($"Power{Name}SplinteredSummons", Category.Feature)
            .SetFeatureSet(powerSplinteredSummons, powerSplinteredSummonsRestore)
            .AddToDB();

        //
        // Main
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WizardConjurer, 256))
            .AddFeaturesAtLevel(2, PointPoolSavant, powerBenignTransposition, powerBenignTranspositionTeleport,
                powerBenignTranspositionSwap)
            .AddFeaturesAtLevel(6, featureSetDistantTransposition, featureDurableSummons)
            .AddFeaturesAtLevel(10, featureFocusedConjuration)
            .AddFeaturesAtLevel(14, featureSetSplinteredSummons)
            .AddToDB();

        // a free spell each time the wizard gains a new level of spell slots
        for (var i = 5; i <= 17; i += 2)
        {
            Subclass.FeatureUnlocks.Add(new FeatureUnlockByLevel(PointPoolSavantProgression, i));
        }

        Subclass.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Wizard;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceWizardArcaneTraditions;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        SpellListConjurer.SpellsByLevel.SetRange(
            SpellListDefinitions.SpellListWizard.SpellsByLevel
                .Select(spellByLevel => new SpellListDefinition.SpellsByLevelDuplet
                {
                    Level = spellByLevel.Level,
                    Spells = [.. spellByLevel.Spells.Where(x => x.SchoolOfMagic == SchoolConjuration)]
                }));
    }

    private static bool IsSpellCastWithSlot(RulesetEffect rulesetEffect, string school, out RulesetEffectSpell spell)
    {
        spell = rulesetEffect as RulesetEffectSpell;

        return spell != null &&
               spell.SpellDefinition.SchoolOfMagic == school &&
               spell.SpellDefinition.SpellLevel > 0 &&
               spell.SlotLevel > 0 &&
               spell.OriginItem == null;
    }

    private static IEnumerable<RulesetCharacterMonster> GetConjuredCreatures(RulesetEffect rulesetEffect)
    {
        foreach (var conditionGuid in rulesetEffect.TrackedConditionGuids.ToArray())
        {
            if (!RulesetEntity.TryGetEntity<RulesetCondition>(conditionGuid, out var condition) ||
                condition.ConditionDefinition.Name != ConjuredCreatureCondition ||
                !RulesetEntity.TryGetEntity<RulesetCharacterMonster>(condition.TargetGuid, out var monster))
            {
                continue;
            }

            yield return monster;
        }
    }

    //
    // Benign Transposition / Distant Transposition
    //

    private sealed class ModifyEffectDescriptionDistantTransposition(FeatureDefinition featureDistantTransposition)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return character.HasAnyFeature(featureDistantTransposition);
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.rangeParameter = 12;

            return effectDescription;
        }
    }

    private sealed class FilterTargetingCharacterMediumOrSmaller : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var size = target.RulesetCharacter?.SizeDefinition;

            if (size == null ||
                size == CharacterSizeDefinitions.Medium ||
                size == CharacterSizeDefinitions.Small ||
                size == CharacterSizeDefinitions.Tiny)
            {
                return true;
            }

            __instance.actionModifier.FailureFlags.Add("Failure/&FailureFlagTargetMustBeMediumOrSmaller");

            return false;
        }
    }

    // a use is restored by expending a spell slot of at least the given level (no action required)
    internal sealed class CustomBehaviorRestoreUseWithSpellSlot(
        FeatureDefinitionPower powerRestore,
        FeatureDefinitionPower powerToRestore,
        int minSlotLevel) : IValidatePowerUse, IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (ServiceRepository.GetService<IGameLocationBattleService>() is not GameLocationBattleManager
                battleManager)
            {
                yield break;
            }

            var actionService = ServiceRepository.GetService<IGameLocationActionService>();
            var count = actionService.PendingReactionRequestGroups.Count;
            var glc = action.ActingCharacter;
            var rulesetCharacter = glc.RulesetCharacter;
            var actionParams = new CharacterActionParams(glc, ActionDefinitions.Id.SpendSpellSlot)
            {
                IntParameter = minSlotLevel,
                StringParameter = powerRestore.Name,
                SpellRepertoire = rulesetCharacter.GetClassSpellRepertoire(WizardClass)
            };

            actionService.ReactToSpendSpellSlot(actionParams);

            yield return battleManager.WaitForReactions(glc, actionService, count);

            if (!actionParams.ReactionValidated)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerToRestore, rulesetCharacter);

            rulesetCharacter.RepayPowerUse(usablePower);
            rulesetCharacter.LogCharacterUsedPower(powerRestore);
        }

        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower featureDefinitionPower)
        {
            var repertoire = character.GetClassSpellRepertoire(WizardClass);

            if (repertoire == null)
            {
                return false;
            }

            var usablePower = PowerProvider.Get(powerToRestore, character);

            if (character.GetRemainingUsesOfPower(usablePower) >= character.GetMaxUsesOfPower(usablePower))
            {
                return false;
            }

            for (var level = minSlotLevel; level <= repertoire.MaxSpellLevelOfSpellCastingLevel; level++)
            {
                repertoire.GetSlotsNumber(level, out var remaining, out _);

                if (remaining > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    //
    // Durable Summons
    //

    private static void ApplyDurableSummons(
        RulesetCharacter rulesetCaster,
        RulesetCharacterMonster monster,
        ConditionDefinition conditionDurableSummons)
    {
        var temporaryHitPoints = 2 * rulesetCaster.GetClassLevel(CharacterClassDefinitions.Wizard);

        monster.ReceiveTemporaryHitPoints(
            temporaryHitPoints, DurationType.Permanent, 0, TurnOccurenceType.EndOfTurn, rulesetCaster.Guid);

        if (monster.HasConditionOfType(conditionDurableSummons.Name))
        {
            return;
        }

        monster.InflictCondition(
            conditionDurableSummons.Name,
            DurationType.Permanent,
            0,
            TurnOccurenceType.EndOfTurn,
            AttributeDefinitions.TagEffect,
            rulesetCaster.Guid,
            rulesetCaster.CurrentFaction.Name,
            1,
            conditionDurableSummons.Name,
            0,
            0,
            0);
    }

    private sealed class MagicEffectFinishedByMeDurableSummons(
        FeatureDefinition featureDurableSummons,
        ConditionDefinition conditionDurableSummons) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetEffect = action.ActionParams.RulesetEffect;

            if (!IsSpellCastWithSlot(rulesetEffect, SchoolConjuration, out _))
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var logged = false;

            foreach (var monster in GetConjuredCreatures(rulesetEffect)
                         .Where(x => !x.HasConditionOfType(conditionDurableSummons.Name))
                         .ToArray())
            {
                ApplyDurableSummons(rulesetCaster, monster, conditionDurableSummons);

                if (logged)
                {
                    continue;
                }

                logged = true;
                rulesetCaster.LogCharacterUsedFeature(featureDurableSummons);
            }
        }
    }

    // the resistances end once the summoned creature has no temporary hit points left
    private sealed class CustomBehaviorEndWithoutTemporaryHitPoints(ConditionDefinition condition)
        : IMagicEffectFinishedOnMe, IPhysicalAttackFinishedOnMe
    {
        public IEnumerator OnMagicEffectFinishedOnMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<GameLocationCharacter> targets)
        {
            EndIfNoTemporaryHitPoints(defender.RulesetCharacter);

            yield break;
        }

        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            EndIfNoTemporaryHitPoints(defender.RulesetCharacter);

            yield break;
        }

        private void EndIfNoTemporaryHitPoints(RulesetCharacter rulesetCharacter)
        {
            if (rulesetCharacter is { TemporaryHitPoints: 0 } &&
                rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }
        }
    }

    //
    // Focused Conjuration
    //

    private sealed class PreventRemoveConcentrationOnDamageFocusedConjuration : IPreventRemoveConcentrationOnDamage
    {
        public SpellDefinition[] SpellsThatShouldNotRollConcentrationCheckFromDamage(
            RulesetCharacter rulesetCharacter)
        {
            return _conjurationSpells ??= [
                .. DatabaseRepository.GetDatabase<SpellDefinition>()
                    .Where(x => x.SchoolOfMagic == SchoolConjuration)
            ];
        }
    }

    //
    // Splintered Summons
    //

    // all the mod's 2024 "Summon" spells (Summon Elemental, Summon Undead), plus the vanilla Conjure Elemental and Conjure Fey they replace
    private static bool IsSplinterableSummonSpell(SpellDefinition spell)
    {
        var name = spell.Name;

        return name.StartsWith("Summon") ||
               name.StartsWith("ConjureElemental") && !name.StartsWith("ConjureElementals") ||
               name.StartsWith("ConjureFey");
    }

    private sealed class RefundUnusedSplinteredSummons(FeatureDefinitionPower power) : IOnConditionAddedOrRemoved
    {
        internal static bool Splitting;

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            if (Splitting)
            {
                return;
            }

            var usablePower = PowerProvider.Get(power, target);

            if (target.GetRemainingUsesOfPower(usablePower) < target.GetMaxUsesOfPower(usablePower))
            {
                target.RepayPowerUse(usablePower);
            }
        }
    }

    private sealed class MagicEffectFinishedByMeSplinteredSummons(
        ConditionDefinition conditionSplinteredSummons,
        ConditionDefinition conditionReady,
        FeatureDefinition featureDurableSummons,
        ConditionDefinition conditionDurableSummons) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetEffect = action.ActionParams.RulesetEffect;

            // only spells that summon a single spirit with its own stat block (Summon Elemental and similar)
            // Summon Undead is a Necromancy spell, so the school check uses the spell's own school
            if (!IsSpellCastWithSlot(
                    rulesetEffect,
                    (rulesetEffect as RulesetEffectSpell)?.SpellDefinition.SchoolOfMagic,
                    out var rulesetEffectSpell) ||
                !IsSplinterableSummonSpell(rulesetEffectSpell.SpellDefinition) ||
                rulesetEffectSpell.EffectDescription.EffectForms.All(x =>
                    x.FormType != EffectForm.EffectFormType.Summon ||
                    x.SummonForm.SummonType != SummonForm.Type.Creature ||
                    x.SummonForm.Number != 1))
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;

            if (!rulesetCaster.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionReady.Name, out var readyCondition))
            {
                yield break;
            }

            var spirits = GetConjuredCreatures(rulesetEffect).ToArray();

            if (spirits.Length != 1)
            {
                yield break;
            }

            var spirit = spirits[0];
            var glcSpirit = GameLocationCharacter.GetFromActor(spirit);

            if (glcSpirit == null)
            {
                yield break;
            }

            RefundUnusedSplinteredSummons.Splitting = true;
            rulesetCaster.RemoveCondition(readyCondition);
            RefundUnusedSplinteredSummons.Splitting = false;

            var copy = SummonCopy(rulesetCaster, rulesetEffect, spirit, glcSpirit);

            if (copy == null)
            {
                yield break;
            }

            HalveHitPoints(rulesetCaster, spirit);
            HalveHitPoints(rulesetCaster, copy);

            // each splintered spirit gets Durable Summons' temporary hit points, which the halving doesn't touch
            if (rulesetCaster.HasAnyFeature(featureDurableSummons))
            {
                ApplyDurableSummons(rulesetCaster, copy, conditionDurableSummons);

                if (!spirit.HasConditionOfType(conditionDurableSummons.Name))
                {
                    ApplyDurableSummons(rulesetCaster, spirit, conditionDurableSummons);
                }
            }
        }

        private void HalveHitPoints(RulesetCharacter rulesetCaster, RulesetCharacterMonster monster)
        {
            var maxHitPoints = monster.TryGetAttributeValue(AttributeDefinitions.HitPoints);
            var reduction = maxHitPoints / 2;

            monster.InflictCondition(
                conditionSplinteredSummons.Name,
                DurationType.Permanent,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCaster.Guid,
                rulesetCaster.CurrentFaction.Name,
                1,
                conditionSplinteredSummons.Name,
                -reduction,
                0,
                0);
            monster.RefreshAll();

            var newMaxHitPoints = monster.TryGetAttributeValue(AttributeDefinitions.HitPoints);

            if (monster.CurrentHitPoints > newMaxHitPoints)
            {
                monster.currentHitPoints = newMaxHitPoints;
            }
        }

        // creates a second creature exactly as the summon spell created the first one
        private RulesetCharacterMonster SummonCopy(
            RulesetCharacter rulesetCaster,
            RulesetEffect rulesetEffect,
            RulesetCharacterMonster spirit,
            GameLocationCharacter glcSpirit)
        {
            var characterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();
            var copy = new RulesetCharacterMonster(
                spirit.MonsterDefinition, 0, new SpawnOverrides(), GadgetDefinitions.CreatureSex.Random);
            var trackedConditions = new List<(RulesetCondition, string)>();

            // copy every condition the summon spell or the caster's features put on the first creature
            foreach (var (category, conditions) in spirit.ConditionsByCategory
                         .Select(x => (x.Key, x.Value.ToArray()))
                         .ToArray())
            {
                foreach (var condition in conditions.Where(x => x.SourceGuid == rulesetCaster.Guid))
                {
                    if (condition.ConditionDefinition == conditionSplinteredSummons)
                    {
                        continue;
                    }

                    var newCondition = copy.InflictCondition(
                        condition.ConditionDefinition.Name,
                        condition.DurationType,
                        condition.DurationParameter,
                        condition.EndOccurence,
                        category,
                        condition.SourceGuid,
                        condition.SourceFactionName,
                        condition.EffectLevel,
                        condition.EffectDefinitionName,
                        condition.Amount,
                        condition.SourceAbilityBonus,
                        condition.SourceProficiencyBonus);

                    if (newCondition == null)
                    {
                        continue;
                    }

                    newCondition.TerminationKillsConjured = condition.TerminationKillsConjured;

                    if (rulesetEffect.TrackedConditionGuids.Contains(condition.Guid))
                    {
                        trackedConditions.Add((newCondition, category));
                    }
                }
            }

            copy.ConjuredByParty = spirit.ConjuredByParty;
            copy.RefreshAll();

            var maxHitPoints = copy.TryGetAttributeValue(AttributeDefinitions.HitPoints);

            if (copy.CurrentHitPoints < maxHitPoints)
            {
                copy.ReceiveHealing(maxHitPoints - copy.CurrentHitPoints, false, 0);
            }

            var glcCopy = characterService.CreateCharacter(
                glcSpirit.ControllerId, copy, glcSpirit.Side, glcSpirit.BehaviourPackage);

            foreach (var (condition, category) in trackedConditions)
            {
                rulesetEffect.TrackCondition(
                    rulesetCaster, rulesetCaster.Guid, copy, glcCopy.Guid, condition, category);
            }

            var characters = new List<GameLocationCharacter> { glcCopy };
            var sizes = new List<RulesetActor.SizeParameters> { copy.SizeParams };
            var positions = new List<int3>();

            positioningService.ComputeFormationPlacementPositions(
                characters, glcSpirit.LocationPosition, LocationDefinitions.Orientation.North, [],
                CellHelpers.PlacementMode.IgnoreOccupantsStatic, positions, sizes);

            if (positions.Count == 0)
            {
                Gui.GuiService.ShowAlert("Feedback/&NoRoomToConjureCreatureDescription", "EA7171");
                characterService.KillCharacter(glcCopy, false, true, true, false);

                return null;
            }

            positioningService.PlaceCharacter(glcCopy, positions[0], LocationDefinitions.Orientation.North);
            glcCopy.RefreshActionPerformances();
            characterService.RevealCharacter(glcCopy);

            return copy;
        }
    }
}
