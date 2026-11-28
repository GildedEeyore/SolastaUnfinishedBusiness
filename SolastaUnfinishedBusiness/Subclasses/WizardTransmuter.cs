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
using SolastaUnfinishedBusiness.Spells;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.MonsterDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class WizardTransmuter : AbstractSubclass
{
    internal const string Name = "WizardTransmuter";
    internal const string SpellTag = "Transmuter";

    private static readonly SpellListDefinition SpellListTransmuter = SpellListDefinitionBuilder
        .Create(SpellListDefinitions.SpellListWizard, $"SpellList{Name}")
        .AddToDB();

    // no spell tag here as this works correctly with vanilla
    private static readonly FeatureDefinitionPointPool PointPoolSavant = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}Savant")
        .SetGuiPresentation(Category.Feature)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 2, SpellListTransmuter)
        .AddToDB();

    // need spell tag here to get this offered on level up and
    // let custom behavior at CharacterBuildingManager.FinalizeCharacter grant the spell
    private static readonly FeatureDefinitionPointPool PointPoolSavantProgression = FeatureDefinitionPointPoolBuilder
        .Create($"MagicAffinity{Name}SavantProgression")
        .SetGuiPresentationNoContent(true)
        .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 1, SpellListTransmuter, SpellTag)
        .AddToDB();

    // all conditions a transmuter's stone can grant
    private static readonly HashSet<ConditionDefinition> StoneConditions = [];

    // stone conditions whose benefit can be picked twice with Potent Stone (resistances of different types)
    private static readonly HashSet<ConditionDefinition> StoneResistanceConditions = [];

    private static readonly HashSet<FeatureDefinitionPower> StonePowers = [];

    private static FeatureDefinitionPower _powerStone;
    private static FeatureDefinitionPower _powerPotentStone;
    private static FeatureDefinition _featurePotentStone;
    private static ConditionDefinition _conditionDarkvision;
    private static ConditionDefinition _conditionDarkvisionImproved;
    private static FeatureDefinitionSense _senseDarkvision;
    private static FeatureDefinitionSense _senseDarkvisionImproved;

    public WizardTransmuter()
    {
        // LEVEL 03 (02 unless the wizard learns the school at level 3)

        // Transmuter's Stone

        var proficiencyStone = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}Stone")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.SavingThrow, AttributeDefinitions.Constitution)
            .AddToDB();

        _senseDarkvision = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision12, $"Sense{Name}StoneDarkvision")
            .AddToDB();

        _senseDarkvisionImproved = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision24, $"Sense{Name}StoneDarkvisionImproved")
            .AddToDB();

        _conditionDarkvision = BuildStoneCondition("Darkvision", ConditionDarkvision, proficiencyStone,
            _senseDarkvision);
        _conditionDarkvisionImproved = BuildStoneCondition("DarkvisionImproved", ConditionDarkvision,
            proficiencyStone, _senseDarkvisionImproved);

        var conditionSpeed = BuildStoneCondition("Speed", ConditionLongstrider, proficiencyStone,
            FeatureDefinitionMovementAffinityBuilder
                .Create($"MovementAffinity{Name}StoneSpeed")
                .SetGuiPresentationNoContent(true)
                .SetBaseSpeedAdditiveModifier(2)
                .AddToDB());

        var resistances = new (string, ConditionDefinition, FeatureDefinition)[]
        {
            ("Acid", GetDefinition<ConditionDefinition>("ConditionProtectedFromEnergyAcid"), DamageAffinityAcidResistance),
            ("Cold", GetDefinition<ConditionDefinition>("ConditionProtectedFromEnergyCold"), DamageAffinityColdResistance),
            ("Fire", GetDefinition<ConditionDefinition>("ConditionProtectedFromEnergyFire"), DamageAffinityFireResistance),
            ("Lightning", GetDefinition<ConditionDefinition>("ConditionProtectedFromEnergyLightning"), DamageAffinityLightningResistance),
            ("Poison", ConditionProtectedFromPoison, DamageAffinityPoisonResistance),
            ("Thunder", GetDefinition<ConditionDefinition>("ConditionProtectedFromEnergyThunder"), DamageAffinityThunderResistance)
        };

        var resistanceConditions = resistances
            .Select(x =>
            {
                var condition = BuildStoneCondition($"Resistance{x.Item1}", x.Item2, proficiencyStone, x.Item3);

                StoneResistanceConditions.Add(condition);

                return (x.Item1, condition);
            })
            .ToArray();

        var conditionMightyBuild = BuildStoneCondition("MightyBuild", ConditionBullsStrength, proficiencyStone,
            FeatureDefinitionSavingThrowAffinityBuilder
                .Create($"SavingThrowAffinity{Name}StoneMightyBuild")
                .SetGuiPresentationNoContent(true)
                .SetAffinities(CharacterSavingThrowAffinity.Advantage, false, AttributeDefinitions.Strength)
                .AddToDB(),
            FeatureDefinitionEquipmentAffinityBuilder
                .Create(FeatureDefinitionEquipmentAffinitys.EquipmentAffinityFeatHauler,
                    $"EquipmentAffinity{Name}StoneMightyBuild")
                .SetGuiPresentationNoContent(true)
                .AddToDB());

        var conditionTremorsense = BuildStoneCondition("Tremorsense", ConditionDarkvision, proficiencyStone,
            FeatureDefinitionSenseBuilder
                .Create(FeatureDefinitionSenses.SenseTremorsense16, $"Sense{Name}StoneTremorsense")
                .SetSense(SenseMode.Type.Tremorsense, 6)
                .AddToDB());

        _powerStone = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Stone")
            .SetGuiPresentation(Category.Feature, Stoneskin)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(BuildStoneEffect(null))
            .AddToDB();

        var stoneOptions = new List<(string, ConditionDefinition)> { ("Darkvision", _conditionDarkvision) };

        stoneOptions.AddRange(resistanceConditions);
        stoneOptions.Add(("Speed", conditionSpeed));

        var stoneSubPowers = stoneOptions
            .Select(x => BuildStoneSubPower(_powerStone, string.Empty, x.Item1, x.Item2))
            .ToArray();

        PowerBundle.RegisterPowerBundle(_powerStone, true, stoneSubPowers);

        var featureSetStone = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}Stone")
            .SetGuiPresentation($"Power{Name}Stone", Category.Feature)
            .SetFeatureSet(_powerStone)
            .AddFeatureSet(stoneSubPowers.OfType<FeatureDefinition>().ToArray())
            .AddToDB();

        // a transmutation spell cast with a spell slot lets the stone's benefit be changed
        var featureStoneRefresh = FeatureDefinitionBuilder
            .Create($"Feature{Name}StoneRefresh")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new CustomBehaviorStone())
            .AddToDB();

        // Wondrous Alteration

        var autoPreparedSpellsWondrousAlteration = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}WondrousAlteration")
            .SetGuiPresentationNoContent(true)
            .SetAutoTag(SpellTag)
            .SetPreparedSpellGroups(BuildSpellGroup(2, SpellBuilders.AlterSelf))
            .SetSpellcastingClass(CharacterClassDefinitions.Wizard)
            .AddToDB();

        var powerWondrousAlteration = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WondrousAlteration")
            .SetGuiPresentation(Category.Feature, SpellBuilders.AlterSelf)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        powerWondrousAlteration.AddCustomSubFeatures(
            new MagicEffectFinishedByMeFreeCast(powerWondrousAlteration, SpellBuilders.AlterSelfName));

        var featureSetWondrousAlteration = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WondrousAlteration")
            .SetGuiPresentation($"Power{Name}WondrousAlteration", Category.Feature)
            .SetFeatureSet(
                autoPreparedSpellsWondrousAlteration,
                powerWondrousAlteration,
                SpellBuilders.FeatureAlterSelfWondrousAlteration)
            .AddToDB();

        // LEVEL 06

        // Empowered Transmutation

        var conditionEmpoweredTransmutation = ConditionDefinitionBuilder
            .Create($"Condition{Name}EmpoweredTransmutation")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var powerEmpoweredTransmutation = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}EmpoweredTransmutation")
            .SetGuiPresentation(Category.Feature, Haste)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionEmpoweredTransmutation))
                    .Build())
            .AddToDB();

        powerEmpoweredTransmutation.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => !c.HasConditionOfType(conditionEmpoweredTransmutation.Name)));

        var featureEmpoweredTransmutation = FeatureDefinitionBuilder
            .Create($"Feature{Name}EmpoweredTransmutation")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        featureEmpoweredTransmutation.AddCustomSubFeatures(
            new CustomBehaviorEmpoweredTransmutation(powerEmpoweredTransmutation, conditionEmpoweredTransmutation));

        var featureSetEmpoweredTransmutation = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}EmpoweredTransmutation")
            .SetGuiPresentation($"Power{Name}EmpoweredTransmutation", Category.Feature)
            .SetFeatureSet(powerEmpoweredTransmutation, featureEmpoweredTransmutation)
            .AddToDB();

        // LEVEL 10

        // Potent Stone

        _featurePotentStone = FeatureDefinitionBuilder
            .Create($"Feature{Name}PotentStone")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        _powerPotentStone = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PotentStone")
            .SetGuiPresentation(Category.Feature, Stoneskin)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest, 1, 2)
            .SetEffectDescription(BuildStoneEffect(null))
            .SetOverriddenPower(_powerStone)
            .AddToDB();

        stoneOptions.Add(("MightyBuild", conditionMightyBuild));
        stoneOptions.Add(("Tremorsense", conditionTremorsense));

        var potentStoneSubPowers = stoneOptions
            .Select(x => BuildStoneSubPower(_powerPotentStone, "Potent", x.Item1, x.Item2))
            .ToArray();

        PowerBundle.RegisterPowerBundle(_powerPotentStone, true, potentStoneSubPowers);

        var featureSetPotentStone = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PotentStone")
            .SetGuiPresentation($"Power{Name}PotentStone", Category.Feature)
            .SetFeatureSet(_featurePotentStone, _powerPotentStone)
            .AddFeatureSet(potentStoneSubPowers.OfType<FeatureDefinition>().ToArray())
            .AddToDB();

        // Shape-Shifter

        var spellPolymorphSelf = BuildPolymorphSelf();

        var autoPreparedSpellsShapeShifter = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}ShapeShifter")
            .SetGuiPresentationNoContent(true)
            .SetAutoTag(SpellTag)
            .SetPreparedSpellGroups(BuildSpellGroup(10, spellPolymorphSelf))
            .SetSpellcastingClass(CharacterClassDefinitions.Wizard)
            .AddToDB();

        var powerShapeShifter = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ShapeShifter")
            .SetGuiPresentation(Category.Feature, spellPolymorphSelf)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        powerShapeShifter.AddCustomSubFeatures(
            new MagicEffectFinishedByMeFreeCast(powerShapeShifter, spellPolymorphSelf.Name));

        var featureSetShapeShifter = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ShapeShifter")
            .SetGuiPresentation($"Power{Name}ShapeShifter", Category.Feature)
            .SetFeatureSet(autoPreparedSpellsShapeShifter, powerShapeShifter)
            .AddToDB();

        // LEVEL 14

        // Master Transmuter

        var powerMasterTransmuter = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}MasterTransmuter")
            .SetGuiPresentation(Category.Feature, GreaterRestoration)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var behaviorMasterTransmuter = new CustomBehaviorMasterTransmuter(powerMasterTransmuter);

        var powerPanacea = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MasterTransmuterPanacea")
            .SetGuiPresentation(Category.Feature, GreaterRestoration)
            .SetSharedPool(ActivationTime.Action, powerMasterTransmuter)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetParticleEffectParameters(GreaterRestoration)
                    .Build())
            .AddCustomSubFeatures(behaviorMasterTransmuter)
            .AddToDB();

        var powerRestoreLife = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MasterTransmuterRestoreLife")
            .SetGuiPresentation(Category.Feature, RaiseDead)
            .SetSharedPool(ActivationTime.Action, powerMasterTransmuter)
            .SetEffectDescription(EffectDescriptionBuilder.Create(RaiseDead.EffectDescription).Build())
            .AddCustomSubFeatures(behaviorMasterTransmuter)
            .AddToDB();

        var powerRestoreYouth = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MasterTransmuterRestoreYouth")
            .SetGuiPresentation(Category.Feature, LesserRestoration)
            .SetSharedPool(ActivationTime.Action, powerMasterTransmuter)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetParticleEffectParameters(LesserRestoration)
                    .Build())
            .AddCustomSubFeatures(behaviorMasterTransmuter)
            .AddToDB();

        var featureSetMasterTransmuter = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MasterTransmuter")
            .SetGuiPresentation($"Power{Name}MasterTransmuter", Category.Feature)
            .SetFeatureSet(powerMasterTransmuter, powerPanacea, powerRestoreLife, powerRestoreYouth)
            .AddToDB();

        //
        // Main
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WizardTransmuter, 256))
            .AddFeaturesAtLevel(2, PointPoolSavant, featureSetStone, featureStoneRefresh, featureSetWondrousAlteration)
            .AddFeaturesAtLevel(6, featureSetEmpoweredTransmutation)
            .AddFeaturesAtLevel(10, featureSetPotentStone, featureSetShapeShifter)
            .AddFeaturesAtLevel(14, featureSetMasterTransmuter)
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
        SpellListTransmuter.SpellsByLevel.SetRange(
            SpellListDefinitions.SpellListWizard.SpellsByLevel
                .Select(spellByLevel => new SpellListDefinition.SpellsByLevelDuplet
                {
                    Level = spellByLevel.Level,
                    Spells = [.. spellByLevel.Spells.Where(x => x.SchoolOfMagic == SchoolTransmutation)]
                }));
    }

    //
    // Transmuter's Stone
    //

    private static ConditionDefinition BuildStoneCondition(
        string option,
        ConditionDefinition iconReference,
        params FeatureDefinition[] features)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Name}Stone{option}")
            .SetGuiPresentation(Category.Condition, iconReference)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(features)
            .AddToDB();

        StoneConditions.Add(condition);

        return condition;
    }

    private static EffectDescription BuildStoneEffect(ConditionDefinition condition)
    {
        var builder = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Permanent)
            .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
            .SetParticleEffectParameters(Stoneskin);

        if (condition)
        {
            builder.SetEffectForms(EffectFormBuilder.ConditionForm(condition));
        }

        return builder.Build();
    }

    private static FeatureDefinitionPower BuildStoneSubPower(
        FeatureDefinitionPower pool, string prefix, string option, ConditionDefinition condition)
    {
        var power = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}{prefix}Stone{option}")
            .SetGuiPresentation($"Condition{Name}Stone{option}", Category.Condition, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, pool)
            .SetEffectDescription(BuildStoneEffect(condition))
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        StonePowers.Add(power);

        return power;
    }

    private static FeatureDefinitionPower GetStonePool(RulesetCharacter character)
    {
        return character.HasAnyFeature(_featurePotentStone) ? _powerPotentStone : _powerStone;
    }

    private static IEnumerable<RulesetCharacter> GetPartyAndGuests()
    {
        var characterService = ServiceRepository.GetService<IGameLocationCharacterService>();

        return characterService == null
            ? []
            : characterService.PartyCharacters
                .Union(characterService.GuestCharacters)
                .Select(x => x.RulesetCharacter)
                .Where(x => x != null);
    }

    private static List<(RulesetCharacter, RulesetCondition)> GetStoneConditions(RulesetCharacter transmuter)
    {
        return
        [
            .. GetPartyAndGuests()
                .SelectMany(x => x.AllConditions
                    .Where(c => c.SourceGuid == transmuter.Guid && StoneConditions.Contains(c.ConditionDefinition))
                    .Select(c => (x, c)))
        ];
    }

    private static void CrumbleStone(RulesetCharacter transmuter)
    {
        foreach (var (bearer, condition) in GetStoneConditions(transmuter))
        {
            bearer.RemoveCondition(condition);
        }

        var pool = GetStonePool(transmuter);
        var usablePower = PowerProvider.Get(pool, transmuter);

        transmuter.UpdateUsageForPower(pool, transmuter.GetRemainingUsesOfPower(usablePower));
    }

    private static bool IsTransmutationSpellCastWithSlot(RulesetEffect rulesetEffect, out RulesetEffectSpell spell)
    {
        spell = rulesetEffect as RulesetEffectSpell;

        return spell != null &&
               spell.SpellDefinition.SchoolOfMagic == SchoolTransmutation &&
               spell.SpellDefinition.SpellLevel > 0 &&
               spell.SlotLevel > 0 &&
               spell.OriginItem == null;
    }

    private sealed class CustomBehaviorStone : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCaster = attacker.RulesetCharacter;
            var rulesetEffect = action.ActionParams.RulesetEffect;

            // casting a transmutation spell with a slot lets the stone's benefit be changed again
            if (IsTransmutationSpellCastWithSlot(rulesetEffect, out _))
            {
                var pool = GetStonePool(rulesetCaster);
                var usablePower = PowerProvider.Get(pool, rulesetCaster);

                if (GetStoneConditions(rulesetCaster).Count > 0 &&
                    rulesetCaster.GetRemainingUsesOfPower(usablePower) < rulesetCaster.GetMaxUsesOfPower(usablePower))
                {
                    rulesetCaster.RepayPowerUse(usablePower);
                    rulesetCaster.LogCharacterUsedPower(pool);
                }

                yield break;
            }

            if (rulesetEffect?.SourceDefinition is not FeatureDefinitionPower power ||
                !StonePowers.Contains(power) ||
                targets.Count == 0)
            {
                yield break;
            }

            var bearer = targets[0].RulesetCharacter;

            if (bearer == null)
            {
                yield break;
            }

            ApplyStoneLimits(rulesetCaster, bearer);
        }

        private static void ApplyStoneLimits(RulesetCharacter transmuter, RulesetCharacter bearer)
        {
            var stoneConditions = GetStoneConditions(transmuter);

            // the stone moves to the new bearer
            foreach (var (other, condition) in stoneConditions.Where(x => x.Item1 != bearer))
            {
                other.RemoveCondition(condition);
            }

            var bearerConditions = stoneConditions
                .Where(x => x.Item1 == bearer)
                .Select(x => x.Item2)
                .OrderByDescending(x => x.Guid)
                .ToList();

            if (bearerConditions.Count == 0)
            {
                return;
            }

            // darkvision adds 60 feet to a creature that already has it
            var newest = bearerConditions[0];

            if (newest.ConditionDefinition == _conditionDarkvision &&
                bearer.FeaturesByType<FeatureDefinitionSense>()
                    .Any(x => x.SenseType == SenseMode.Type.Darkvision &&
                              x != _senseDarkvision &&
                              x != _senseDarkvisionImproved))
            {
                bearer.RemoveCondition(newest);
                newest = bearer.InflictCondition(
                    _conditionDarkvisionImproved.Name,
                    DurationType.Permanent,
                    0,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    transmuter.Guid,
                    transmuter.CurrentFaction.Name,
                    1,
                    _conditionDarkvisionImproved.Name,
                    0,
                    0,
                    0);
                bearerConditions[0] = newest;
            }

            var maxBenefits = transmuter.HasAnyFeature(_featurePotentStone) ? 2 : 1;
            var kept = new List<ConditionDefinition>();

            foreach (var condition in bearerConditions)
            {
                var definition = condition.ConditionDefinition;
                var isDarkvision = definition == _conditionDarkvision || definition == _conditionDarkvisionImproved;
                var isDuplicate = kept.Contains(definition) ||
                                  (isDarkvision && kept.Any(x =>
                                      x == _conditionDarkvision || x == _conditionDarkvisionImproved));

                // each option except Resistance only once, and two resistances must be of different types
                if (kept.Count >= maxBenefits || isDuplicate)
                {
                    bearer.RemoveCondition(condition);
                    continue;
                }

                kept.Add(definition);
            }
        }
    }

    //
    // Empowered Transmutation
    //

    private static bool IsEmpowerableSpell(SpellDefinition spell)
    {
        var effectDescription = spell.EffectDescription;

        return spell.SchoolOfMagic == SchoolTransmutation &&
               spell.SpellLevel > 0 &&
               !effectDescription.HasSavingThrow &&
               effectDescription.RangeType is not (RangeType.MeleeHit or RangeType.RangeHit);
    }

    private sealed class CustomBehaviorEmpoweredTransmutation(
        FeatureDefinitionPower powerEmpoweredTransmutation,
        ConditionDefinition conditionEmpoweredTransmutation) : IMagicEffectInitiatedByMe, IModifyEffectDescription
    {
        public IEnumerator OnMagicEffectInitiatedByMe(
            CharacterAction action,
            RulesetEffect activeEffect,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetCaster = attacker.RulesetCharacter;

            if (!IsTransmutationSpellCastWithSlot(activeEffect, out var rulesetEffectSpell) ||
                !IsEmpowerableSpell(rulesetEffectSpell.SpellDefinition) ||
                rulesetEffectSpell.SlotLevel >= 9 ||
                !rulesetCaster.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionEmpoweredTransmutation.Name, out var activeCondition))
            {
                yield break;
            }

            rulesetEffectSpell.SlotLevel += 1;
            rulesetCaster.RemoveCondition(activeCondition);
            rulesetCaster.LogCharacterUsedPower(powerEmpoweredTransmutation);
            PowerBundle.ClearSpellEffectCache(rulesetCaster);
        }

        // upcasting by one level also adds the extra targets the spell gets for a higher level slot
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition spell &&
                   IsEmpowerableSpell(spell) &&
                   character.HasConditionOfType(conditionEmpoweredTransmutation.Name) &&
                   effectDescription.EffectAdvancement.EffectIncrementMethod ==
                   EffectIncrementMethod.PerAdditionalSlotLevel &&
                   effectDescription.EffectAdvancement.AdditionalTargetsPerIncrement > 0;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.targetParameter += effectDescription.EffectAdvancement.AdditionalTargetsPerIncrement;

            return effectDescription;
        }
    }

    //
    // Shape-Shifter
    //

    private static SpellDefinition BuildPolymorphSelf()
    {
        var shapes = new[]
        {
            MonsterDefinitions.WildshapeBlackBear, WildShapeBrownBear, WildshapeDirewolf, WildShapeBadlandsSpider,
            WildshapeDeepSpider, WildShapeApe, WildShapeGiant_Eagle, WildshapeTiger_Drake, WildShapeTundraTiger
        };

        return SpellDefinitionBuilder
            .Create($"{Name}PolymorphSelf")
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("PolymorphSelf", Resources.PolymorphSelf, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerDruidWildShape)
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetShapeChangeForm(
                                ShapeChangeForm.Type.FreeListSelection,
                                true,
                                ConditionDefinitions.ConditionWildShapeSubstituteForm,
                                [
                                    .. shapes.Select(x =>
                                        new ShapeOptionDescription { requiredLevel = 1, substituteMonster = x })
                                ])
                            .Build())
                    .Build())
            .AddToDB();
    }

    // once per Long Rest, casting the spell with a spell slot gives the slot back
    private sealed class MagicEffectFinishedByMeFreeCast(FeatureDefinitionPower power, string spellName)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action.ActionParams.RulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                !rulesetEffectSpell.SpellDefinition.Name.StartsWith(spellName) ||
                rulesetEffectSpell.SlotLevel <= 0 ||
                rulesetEffectSpell.OriginItem != null ||
                rulesetEffectSpell.SpellRepertoire == null)
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var usablePower = PowerProvider.Get(power, rulesetCaster);

            if (rulesetCaster.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            rulesetCaster.UsePower(usablePower);
            rulesetEffectSpell.SpellRepertoire.RecoverMissingSlots(
                new Dictionary<int, int> { { rulesetEffectSpell.SlotLevel, 1 } });
            rulesetCaster.LogCharacterUsedPower(power);
        }
    }

    //
    // Master Transmuter
    //

    private sealed class CustomBehaviorMasterTransmuter(FeatureDefinitionPower powerMasterTransmuter)
        : IPowerOrSpellFinishedByMe, IValidatePowerUse
    {
        private const int MinSlotLevelToKeepStone = 7;

        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower featureDefinitionPower)
        {
            // the stone must exist to consume its reserve
            return GetStoneConditions(character).Count > 0;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;
            var rulesetCaster = caster.RulesetCharacter;
            var name = baseDefinition.Name;

            foreach (var rulesetTarget in action.ActionParams.TargetCharacters
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x != null))
            {
                if (name.EndsWith("Panacea"))
                {
                    var healing = rulesetTarget.TryGetAttributeValue(AttributeDefinitions.HitPoints) / 2;

                    rulesetTarget.ReceiveHealing(healing, true, rulesetCaster.Guid);
                    RemoveConditions(rulesetTarget,
                        "ConditionPoisoned", "ConditionPetrified", "ConditionDiseased", "ConditionCursed");
                }
                else if (name.EndsWith("RestoreYouth"))
                {
                    RemoveConditions(rulesetTarget, "ConditionExhausted");
                }
            }

            // the stone crumbles unless a level 7+ spell slot is expended
            var repertoire = rulesetCaster.GetClassSpellRepertoire(WizardClass);
            var hasSlot = false;

            for (var level = MinSlotLevelToKeepStone;
                 repertoire != null && level <= repertoire.MaxSpellLevelOfSpellCastingLevel;
                 level++)
            {
                repertoire.GetSlotsNumber(level, out var remaining, out _);

                if (remaining <= 0)
                {
                    continue;
                }

                hasSlot = true;
                break;
            }

            if (hasSlot &&
                ServiceRepository.GetService<IGameLocationBattleService>() is GameLocationBattleManager battleManager)
            {
                var actionService = ServiceRepository.GetService<IGameLocationActionService>();
                var count = actionService.PendingReactionRequestGroups.Count;
                var actionParams = new CharacterActionParams(caster, ActionDefinitions.Id.SpendSpellSlot)
                {
                    IntParameter = MinSlotLevelToKeepStone,
                    StringParameter = powerMasterTransmuter.Name,
                    SpellRepertoire = repertoire
                };

                actionService.ReactToSpendSpellSlot(actionParams);

                yield return battleManager.WaitForReactions(caster, actionService, count);

                if (actionParams.ReactionValidated)
                {
                    yield break;
                }
            }

            CrumbleStone(rulesetCaster);
        }

        private static void RemoveConditions(RulesetCharacter rulesetCharacter, params string[] conditionNames)
        {
            foreach (var condition in rulesetCharacter.AllConditions
                         .Where(x =>
                             conditionNames.Any(n =>
                                 x.ConditionDefinition.Name == n ||
                                 x.ConditionDefinition.Name.StartsWith(n) ||
                                 x.ConditionDefinition.IsSubtypeOf(n)))
                         .ToArray())
            {
                rulesetCharacter.RemoveCondition(condition);
            }
        }
    }
}
