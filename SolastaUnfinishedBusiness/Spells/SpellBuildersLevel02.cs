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
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Feats;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using TA;
using UnityEngine.AddressableAssets;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterFamilyDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionActionAffinitys;
using MirrorImage = SolastaUnfinishedBusiness.Behaviors.Specific.MirrorImage;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Aganazzar's Scorcher

    internal static SpellDefinition BuildAganazzarScorcher()
    {
        const string NAME = "AganazzarScorcher";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AganazzarScorcher, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Line, 6)
                    .ExcludeCaster()
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeFire, 3, DieType.D10)
                            .Build())
                    .SetParticleEffectParameters(PowerSessrothBreath)
                    .SetCasterEffectParameters(FlameBlade)
                    .SetImpactEffectParameters(ScorchingRay)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Binding Ice

    internal static SpellDefinition BuildBindingIce()
    {
        const string NAME = "BindingIce";

        var spriteReference = Sprites.GetSprite("WinterBreath", Resources.WinterBreath, 128);
        var battlePackage = AiHelpers.BuildDecisionPackageBreakFree(
            "ConditionGrappledRestrainedIceBound", AiHelpers.RandomType.RandomMedium);

        var conditionGrappledRestrainedIceBound = ConditionDefinitionBuilder
            .Create("ConditionGrappledRestrainedIceBound")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoNoCheckAndRemoveCondition)
            .SetBrain(battlePackage, true)
            .SetFeatures(ActionAffinityGrappled)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, spriteReference)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(false)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, 6)
                    .ExcludeCaster()
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeCold, 3, DieType.D8)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionGrappledRestrainedIceBound, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(ConeOfCold)
                    .SetConditionEffectParameters(PowerDomainElementalHeraldOfTheElementsCold)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Cloud of Daggers

    internal static SpellDefinition BuildCloudOfDaggers()
    {
        const string Name = "CloudOfDaggers";

        var spell = SpellDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(Name, Resources.CloudOfDaggers, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Cube, 2)
                    .SetEffectAdvancement(
                        EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 2)
                    .SetRecurrentEffect(RecurrentEffect.OnTurnStart | RecurrentEffect.OnEnter)
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(DamageTypeSlashing, 4, DieType.D4),
                        EffectFormBuilder
                            .Create()
                            .SetTopologyForm(TopologyForm.Type.DangerousZone, true)
                            .Build())
                    .SetParticleEffectParameters(BladeBarrierWallLine)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Color Burst

    internal static SpellDefinition BuildColorBurst()
    {
        const string NAME = "ColorBurst";

        var spell = SpellDefinitionBuilder
            .Create(ColorSpray, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ColorBurst, 128))
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ColorSpray)
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cube, 5)
                    .ExcludeCaster()
                    .SetParticleEffectParameters(HypnoticPattern)
                    .Build())
            .AddToDB();

        spell.EffectDescription.EffectParticleParameters.impactParticleReference =
            spell.EffectDescription.EffectParticleParameters.zoneParticleReference;
        spell.EffectDescription.EffectParticleParameters.zoneParticleReference = new AssetReference();

        return spell;
    }

    #endregion

    #region Ectoplasmic Trail

    internal static SpellDefinition BuildEctoplasmicTrail()
    {
        const string NAME = "EctoplasmicTrail";

        var conditionEctoplasm = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Ectoplasm")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDiseased)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{NAME}Ectoplasm")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(-2)
                    .AddToDB())
            .SetRecurrentEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypeNecrotic, 2, DieType.D8)
                    .SetCreatedBy()
                    .Build())
            .AddToDB();

        var powerEctoplasm = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionEctoplasm))
                    .SetImpactEffectParameters(ChillTouch)
                    .Build())
            .AddToDB();

        var moveThroughEnemy = FeatureDefinitionMoveThroughEnemyModifierBuilder
            .Create($"MoveThroughEnemyModifier{NAME}")
            .SetGuiPresentation(Category.Feature)
            .SetMinSizeDifference(0)
            .AddToDB();

        var conditions = new List<ConditionDefinition>();

        for (var effectLevel = 2; effectLevel <= 9; effectLevel++)
        {
            var features = new List<FeatureDefinition>
            {
                moveThroughEnemy, FeatureDefinitionCombatAffinitys.CombatAffinityDisengaging
            };

            if (effectLevel > 2)
            {
                features.Add(
                    FeatureDefinitionMovementAffinityBuilder
                        .Create($"MovementAffinity{NAME}{effectLevel}")
                        .SetGuiPresentationNoContent(true)
                        .SetBaseSpeedAdditiveModifier(2 * (effectLevel - 2))
                        .AddToDB());
            }

            var condition = ConditionDefinitionBuilder
                .Create($"Condition{NAME}{effectLevel}")
                .SetGuiPresentation(NAME, Category.Spell, ConditionFreedomOfMovement)
                .SetPossessive()
                .SetFeatures(features)
                .AddCustomSubFeatures(new MoveStepStartedEctoplasmicTrail(powerEctoplasm, conditionEctoplasm))
                .SetConditionParticleReference(ConditionMonkSlowFall)
                .AddToDB();

            condition.GuiPresentation.description = Gui.EmptyContent;

            conditions.Add(condition);
        }

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.EctoplasmicTrail, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 0, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditions[0]))
                    .SetParticleEffectParameters(ChillTouch)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new CustomBehaviorEctoplasmicTrail([.. conditions]));

        return spell;
    }

    private sealed class CustomBehaviorEctoplasmicTrail(params ConditionDefinition[] conditions)
        : IPowerOrSpellInitiatedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var effectLevel = action.ActionParams.RulesetEffect.EffectLevel;

            action.ActionParams.RulesetEffect.EffectDescription.EffectForms[0].ConditionForm.conditionDefinition =
                conditions[Math.Max(0, Math.Min(conditions.Length - 1, effectLevel - 2))];

            yield break;
        }
    }

    private sealed class MoveStepStartedEctoplasmicTrail(
        FeatureDefinitionPower powerEctoplasm,
        ConditionDefinition conditionEctoplasm) : IMoveStepStarted, ICharacterBeforeTurnEndListener
    {
        // last cell each cloaked character stood in that was not shared with another creature
        private static readonly Dictionary<ulong, int3> LastFreePosition = [];

        private static IEnumerable<GameLocationCharacter> OccupantsAt(GameLocationCharacter mover, int3 position)
        {
            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();

            return (Gui.Battle?.AllContenders ??
                    locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters))
                .Where(x =>
                    x != mover &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    DistanceCalculation.GetDistanceFromCharacter(x, position) < 1);
        }

        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            // if the turn ends in a space shared with a creature, return to the last unoccupied space
            if (!LastFreePosition.TryGetValue(locationCharacter.Guid, out var lastFree))
            {
                return;
            }

            LastFreePosition.Remove(locationCharacter.Guid);

            if (lastFree != locationCharacter.LocationPosition &&
                OccupantsAt(locationCharacter, locationCharacter.LocationPosition).Any())
            {
                locationCharacter.MyExecuteActionTacticalMove(lastFree);
            }
        }

        public void MoveStepStarted(GameLocationCharacter mover, int3 source, int3 destination)
        {
            if (!OccupantsAt(mover, source).Any())
            {
                LastFreePosition[mover.Guid] = source;
            }

            var occupants = OccupantsAt(mover, destination).ToArray();

            if (occupants.Length == 0)
            {
                return;
            }

            // occupied spaces count as Difficult Terrain: the step costs one extra 5 ft
            mover.UsedTacticalMoves++;
            mover.UsedTacticalMovesChanged?.Invoke(mover);

            var targets = occupants
                .Where(x => !x.RulesetCharacter.HasConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionEctoplasm.Name))
                .ToArray();

            if (targets.Length == 0)
            {
                return;
            }

            var usablePower = PowerProvider.Get(powerEctoplasm, mover.RulesetCharacter);

            mover.MyExecuteActionSpendPower(usablePower, targets);
        }
    }

    #endregion

    #region Kinetic Jaunt

    internal static SpellDefinition BuildKineticJaunt()
    {
        const string NAME = "KineticJaunt";

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, ConditionFreedomOfMovement)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{NAME}")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(2)
                    .AddToDB(),
                FeatureDefinitionMoveThroughEnemyModifierBuilder
                    .Create($"MoveThroughEnemyModifier{NAME}")
                    .SetGuiPresentation(Category.Feature)
                    .SetMinSizeDifference(0)
                    .AddToDB(),
                FeatureDefinitionCombatAffinitys.CombatAffinityDisengaging)
            .SetConditionParticleReference(ConditionMonkSlowFall)
            .AddToDB();

        condition.GuiPresentation.description = Gui.EmptyContent;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.KineticJaunt, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(false)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Haste)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Noxious Spray

    internal static SpellDefinition BuildNoxiousSpray()
    {
        const string NAME = "NoxiousSpray";

        var actionAffinityNoxiousSpray = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(false, move: false)
            .AddToDB();

        var battlePackage =
            AiHelpers.BuildDecisionPackageBreakFree($"Condition{NAME}", AiHelpers.RandomType.NoRandom);

        var conditionNoxiousSpray = ConditionDefinitionBuilder
            .Create(ConditionPheromoned, $"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDiseased)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoNoCheckAndRemoveCondition)
            .SetBrain(battlePackage, true)
            .SetFeatures(actionAffinityNoxiousSpray, ActionAffinityGrappled)
            .AddToDB();

        conditionNoxiousSpray.specialDuration = false;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.NoxiousSpray, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(2)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .AddImmuneCreatureFamilies(Construct, Elemental, Undead)
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(DamageTypePoison, 4, DieType.D6),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionNoxiousSpray, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(PowerDomainOblivionMarkOfFate)
                    .SetCasterEffectParameters(PoisonSpray)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Protect Threshold

    [NotNull]
    internal static SpellDefinition BuildProtectThreshold()
    {
        const string NAME = "ProtectThreshold";

        var proxyProtectThreshold = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyGuardianOfFaith, $"Proxy{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(GuardianOfFaith, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ProtectThreshold, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(2)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(false)
            .SetRitualCasting(ActivationTime.Minute10)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpikeGrowth.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.Sphere, 3)
                    .SetDurationData(DurationType.Minute, 10)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetRecurrentEffect(RecurrentEffect.OnEnter)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Wisdom,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxyProtectThreshold)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePsychic, 4, DieType.D6)
                            .Build(),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DangerousZone, true),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DifficultThrough, true))
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Snilloc's Snowball Storm

    internal static SpellDefinition BuildSnillocSnowballStorm()
    {
        const string NAME = "SnillocSnowballStorm";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SnillocSnowballStorm, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 18, TargetType.Cube, 3)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeCold, 3, DieType.D8)
                            .Build())
                    .SetParticleEffectParameters(FreezingSphere)
                    .SetCasterEffectParameters(SleetStorm)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Web

    internal static SpellDefinition BuildWeb()
    {
        const string NAME = "SpellWeb";

        var battlePackage = AiHelpers.BuildDecisionPackageBreakFree($"ConditionGrappledRestrained{NAME}");

        var conditionRestrainedBySpellWeb = ConditionDefinitionBuilder
            .Create($"ConditionGrappledRestrained{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC)
            .SetBrain(battlePackage, true)
            .SetFeatures(ActionAffinityGrappled)
            .AddFeatures([.. LightingAndObscurementContext.ConditionLightlyObscured.Features])
            .AddToDB();

        var conditionAffinityGrappledRestrainedSpellWebImmunity = FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinityGrappledRestrained{NAME}Immunity")
            .SetGuiPresentationNoContent(true)
            .SetConditionType(conditionRestrainedBySpellWeb)
            .SetConditionAffinityType(ConditionAffinityType.Immunity)
            .AddToDB();

        foreach (var monsterDefinition in DatabaseRepository.GetDatabase<MonsterDefinition>()
                     .Where(x => x.Name.Contains("Spider") || x.Name.Contains("spider")))
        {
            monsterDefinition.Features.Add(conditionAffinityGrappledRestrainedSpellWebImmunity);
        }

        ItemDefinitions.CloakOfArachnida.StaticProperties.Add(ItemPropertyDescriptionBuilder
            .From(conditionAffinityGrappledRestrainedSpellWebImmunity, false,
                EquipmentDefinitions.KnowledgeAffinity.InactiveAndHidden).Build());

        var proxyWeb = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyEntangle, $"Proxy{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Web, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(Grease)
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Cube, 4, 1)
                    .SetRecurrentEffect(RecurrentEffect.OnTurnStart | RecurrentEffect.OnEnter)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionRestrainedBySpellWeb, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxyWeb)
                            .Build(),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DangerousZone, false),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DifficultThrough, false))
                    .SetConditionEffectParameters(Entangle)
                    .Build())
            .AddToDB();

        // Cloak of Arachnida casts Web (save DC 13) instead of Pass Without Trace
        // its web fills twice the normal area so use a 30 ft cube instead of a 20 ft one
        var spellWebCloakOfArachnida = SpellDefinitionBuilder
            .Create(spell, $"{NAME}CloakOfArachnida")
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(spell.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Cube, 6, 1)
                    .Build())
            .AddToDB();

        var cloakOfArachnidaDevice = ItemDefinitions.CloakOfArachnida.UsableDeviceDescription;

        cloakOfArachnidaDevice.saveDC = 13;
        cloakOfArachnidaDevice.DeviceFunctions[0].spellDefinition = spellWebCloakOfArachnida;

        return spell;
    }

    #endregion

    #region Psychic Whip

    internal static SpellDefinition BuildPsychicWhip()
    {
        const string NAME = "PsychicWhip";

        var actionAffinityPsychicWhipNoReaction = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}NoReaction")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(reaction: false)
            .SetForbiddenActions(ActionDefinitions.Id.DashBonus, ActionDefinitions.Id.DashMain)
            .AddToDB();

        var conditionPsychicWhipNoReaction = ConditionDefinitionBuilder
            .Create(ConditionConfused, $"Condition{NAME}NoReaction")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(actionAffinityPsychicWhipNoReaction)
            .AddCustomSubFeatures(new ActionFinishedByMeCheckBonusOrMainOrMove())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PsychicWhip, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 18, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypePsychic, 3, DieType.D6)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionPsychicWhipNoReaction, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(GravitySlam)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Mirror Image

    internal static readonly ConditionDefinition ConditionMirrorImageMark = ConditionDefinitionBuilder
        .Create("ConditionMirrorImageMark")
        .SetGuiPresentation(MirrorImage.Condition.Name, Category.Condition)
        .SetSilent(Silent.WhenAddedOrRemoved)
        .CopyParticleReferences(ConditionBlurred)
        .AddCustomSubFeatures(MirrorImage.DuplicateProvider.Mark)
        .AddToDB();

    [NotNull]
    internal static SpellDefinition BuildMirrorImage()
    {
        //Use Condition directly, instead of ConditionName to guarantee it gets built
        var spell = SpellDefinitions.MirrorImage;

        spell.contentPack = CeContentPackContext.CeContentPack; // required otherwise it messes up spells UI
        spell.implemented = true;
        spell.uniqueInstance = true;
        spell.schoolOfMagic = SchoolIllusion;
        spell.verboseComponent = true;
        spell.somaticComponent = true;
        spell.vocalSpellSemeType = VocalSpellSemeType.Defense;
        spell.materialComponentType = MaterialComponentType.None;
        spell.castingTime = ActivationTime.Action;
        spell.effectDescription = EffectDescriptionBuilder.Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetConditionForm(ConditionMirrorImageMark, ConditionForm.ConditionOperation.Add)
                    .Build())
            .SetParticleEffectParameters(Blur)
            .Build();

        return spell;
    }

    #endregion

    #region Borrowed Knowledge

    internal static SpellDefinition BuildBorrowedKnowledge()
    {
        const string NAME = "BorrowedKnowledge";

        LimitEffectInstances limiter = new("BorrowedKnowledge", _ => 1);

        var skillsDb = DatabaseRepository.GetDatabase<SkillDefinition>();
        var powers = new List<FeatureDefinitionPower>();
        var powerPool = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.NoCost)
            .AddToDB();

        foreach (var skill in skillsDb)
        {
            var power = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"Power{NAME}{skill.Name}")
                .SetGuiPresentation(skill.GuiPresentation.Title, skill.GuiPresentation.Description)
                .SetSharedPool(ActivationTime.NoCost, powerPool)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Hour, 1)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(
                            EffectFormBuilder.ConditionForm(
                                ConditionDefinitionBuilder
                                    .Create($"Condition{NAME}{skill.Name}")
                                    .SetGuiPresentation(
                                        skill.GuiPresentation.Title, Gui.EmptyContent, ConditionBullsStrength)
                                    .SetPossessive()
                                    .SetFeatures(
                                        FeatureDefinitionProficiencyBuilder
                                            .Create($"Proficiency{NAME}{skill.Name}")
                                            .SetGuiPresentation(skill.GuiPresentation)
                                            .SetProficiencies(ProficiencyType.Skill, skill.Name)
                                            .AddToDB())
                                    .AddToDB()))
                        .Build())
                .AddCustomSubFeatures(limiter)
                .AddToDB();

            power.GuiPresentation.hidden = true;

            powers.Add(power);
        }

        PowerBundle.RegisterPowerBundle(powerPool, false, powers);

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.BorrowedKnowledge, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolDivination)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Self)
                    .SetCasterEffectParameters(TrueSeeing)
                    .SetEffectEffectParameters(PowerPaladinCleansingTouch)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeBorrowedKnowledge(powerPool, [.. powers]))
            .AddToDB();

        return spell;
    }

    private sealed class PowerOrSpellFinishedByMeBorrowedKnowledge(
        FeatureDefinitionPower powerPool,
        params FeatureDefinitionPower[] powers) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;
            var hero = rulesetCharacter.GetOriginalHero();

            if (hero == null)
            {
                yield break;
            }

            var usablePowers = new List<RulesetUsablePower>();
            var skillsDb = DatabaseRepository.GetDatabase<SkillDefinition>();

            foreach (var power in powers)
            {
                var skillName = power.Name.Replace("PowerBorrowedKnowledge", string.Empty);

                if (!skillsDb.TryGetElement(skillName, out var skill))
                {
                    continue;
                }

                var hasSkill =
                    hero.SkillProficiencies.Contains(skill.Name) ||
                    hero.TrainedSkills.Contains(skill) ||
                    hero.FeaturesByType<FeatureDefinitionProficiency>()
                        .Any(x =>
                            x.ProficiencyType == ProficiencyType.Skill &&
                            x.Proficiencies.Contains(skillName));

                if (hasSkill)
                {
                    continue;
                }

                var up = PowerProvider.Get(power, rulesetCharacter);

                usablePowers.Add(up);
                rulesetCharacter.UsablePowers.Add(up);
            }

            var usablePower = PowerProvider.Get(powerPool, rulesetCharacter);

            yield return actingCharacter.MyReactToSpendPowerBundle(
                usablePower,
                [actingCharacter],
                actingCharacter,
                "BorrowedKnowledge",
                reactionValidated: ReactionValidated);

            rulesetCharacter.UsablePowers.Remove(usablePower);
            usablePowers.ForEach(x => rulesetCharacter.UsablePowers.Remove(x));

            yield break;

            void ReactionValidated(ReactionRequestSpendBundlePower reactionRequest)
            {
                var selectedPower = powers[reactionRequest.SelectedSubOption];

                foreach (var skill in skillsDb)
                {
                    var conditionName = $"ConditionBorrowedKnowledge{skill.Name}";

                    if (rulesetCharacter.TryGetConditionOfCategoryAndType(
                            AttributeDefinitions.TagEffect, conditionName, out var activeCondition) &&
                        activeCondition.SourceGuid == actingCharacter.Guid &&
                        !selectedPower.Name.Contains(skill.Name))
                    {
                        rulesetCharacter.RemoveCondition(activeCondition);
                    }
                }
            }
        }
    }

    #endregion

    #region Petal Storm

    internal static readonly EffectProxyDefinition ProxyPetalStorm = EffectProxyDefinitionBuilder
        .Create(EffectProxyDefinitions.ProxyInsectPlague, "ProxyPetalStorm")
        .SetGuiPresentation("PetalStorm", Category.Spell, WindWall)
        .SetPortrait(WindWall.GuiPresentation.SpriteReference)
        .SetActionId(ExtraActionId.ProxyPetalStorm)
        .SetAttackMethod(ProxyAttackMethod.ReproduceDamageForms)
        .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeMove6)
        .SetCanMove()
        .AddToDB();

    internal static SpellDefinition BuildPetalStorm()
    {
        const string NAME = "PetalStorm";

        var spell = SpellDefinitionBuilder
            .Create(InsectPlague, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PetalStorm, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(InsectPlague.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Cube, 3)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 2)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetDamageForm(DamageTypeSlashing, 3, DieType.D4)
                            .Build(),
                        EffectFormBuilder.ConditionForm(ConditionHeavilyObscured),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.SightImpaired, true),
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(ProxyPetalStorm)
                            .Build())
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Shadowblade

    [NotNull]
    internal static SpellDefinition BuildShadowBlade()
    {
        const string NAME = "ShadowBlade";

        var itemShadowBlade = ItemDefinitionBuilder
            .Create(ItemDefinitions.FlameBlade, $"Item{NAME}")
            .SetOrUpdateGuiPresentation(Category.Item, ItemDefinitions.Enchanted_Dagger_Souldrinker)
            .SetItemTags(TagsDefinitions.ItemTagConjured)
            .MakeMagical()
            .SetStaticProperties(ItemPropertyDescriptionBuilder.From(FeatureDefinitionBuilder
                        .Create($"Feature{NAME}")
                        .SetGuiPresentation($"Feature{NAME}", Category.Feature)
                        .AddToDB(),
                    knowledgeAffinity: EquipmentDefinitions.KnowledgeAffinity.ActiveAndVisible)
                .Build())
            .HideFromDungeonEditor()
            .AddToDB();

        itemShadowBlade.activeTags.Clear();
        itemShadowBlade.isLightSourceItem = false;
        itemShadowBlade.itemPresentation.assetReference = ItemDefinitions.ScimitarPlus2.ItemPresentation.AssetReference;
        itemShadowBlade.weaponDefinition.EffectDescription.EffectParticleParameters.impactParticleReference =
            EffectProxyDefinitions.ProxyArcaneSword.attackImpactParticle;

        var weaponDescription = itemShadowBlade.WeaponDescription;

        weaponDescription.closeRange = 4;
        weaponDescription.maxRange = 12;
        weaponDescription.weaponType = WeaponTypeDefinitions.DaggerType.Name;
        weaponDescription.weaponTags.Add(TagsDefinitions.WeaponTagThrown);

        var damageForm = weaponDescription.EffectDescription.FindFirstDamageForm();

        damageForm.damageType = DamageTypePsychic;
        damageForm.dieType = DieType.D8;
        damageForm.diceNumber = 2;

        var spell = SpellDefinitionBuilder
            .Create(FlameBlade, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ShadeBlade, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolIllusion)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(FlameBlade)
                    .SetDurationData(DurationType.Minute, 1)
                    .Build())
            .AddToDB();

        var summonForm = spell.EffectDescription.EffectForms[0].SummonForm;

        summonForm.itemDefinition = itemShadowBlade;

        var itemPropertyForm = spell.EffectDescription.EffectForms[1].ItemPropertyForm;

        itemPropertyForm.featureBySlotLevel.Clear();
        itemPropertyForm.featureBySlotLevel.Add(BuildShadowBladeFeatureBySlotLevel(2, 0));
        itemPropertyForm.featureBySlotLevel.Add(BuildShadowBladeFeatureBySlotLevel(3, 1));
        itemPropertyForm.featureBySlotLevel.Add(BuildShadowBladeFeatureBySlotLevel(5, 2));
        itemPropertyForm.featureBySlotLevel.Add(BuildShadowBladeFeatureBySlotLevel(7, 3));

        var conditionShadowBlade = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        conditionShadowBlade.AddCustomSubFeatures(
            new ModifyAttackActionModifierShadowBlade(itemShadowBlade));

        spell.EffectDescription.EffectForms.Add(
            EffectFormBuilder
                .Create()
                .SetConditionForm(conditionShadowBlade, ConditionForm.ConditionOperation.Add, true)
                .Build());

        return spell;
    }

    private static FeatureUnlockByLevel BuildShadowBladeFeatureBySlotLevel(int level, int damageDice)
    {
        var attackModifierShadowBladeLevel = FeatureDefinitionAttackModifierBuilder
            .Create(FeatureDefinitionAttackModifiers.AttackModifierFlameBlade2, $"AttackModifierShadowBlade{level}")
            .AddToDB();

        attackModifierShadowBladeLevel.guiPresentation.description
            = damageDice > 0
                ? Gui.Format("Feature/&AttackModifierShadowBladeNDescription", damageDice.ToString())
                : "Feature/&AttackModifierShadowBlade0Description";
        attackModifierShadowBladeLevel.additionalDamageDice = damageDice;
        attackModifierShadowBladeLevel.impactParticleReference =
            ShadowDagger.EffectDescription.EffectParticleParameters.impactParticleReference;
        attackModifierShadowBladeLevel.abilityScoreReplacement = AbilityScoreReplacement.None;
        return new FeatureUnlockByLevel(attackModifierShadowBladeLevel, level);
    }

    private sealed class ModifyAttackActionModifierShadowBlade(ItemDefinition itemShadowBlade)
        : IModifyAttackActionModifier
    {
        private readonly TrendInfo _trendInfo =
            new(1, FeatureSourceType.Equipment, itemShadowBlade.Name, itemShadowBlade);

        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            if (myself is not { IsDeadOrDyingOrUnconscious: false } ||
                defender is not { IsDeadOrDyingOrUnconscious: false })
            {
                return;
            }

            if (attackMode?.SourceDefinition != itemShadowBlade)
            {
                return;
            }

            if (!ValidatorsCharacter.IsNotInBrightLight(defender))
            {
                return;
            }

            attackModifier.AttackAdvantageTrends.Add(_trendInfo);
        }
    }

    #endregion

    #region Wither and Bloom

    internal static SpellDefinition BuildWitherAndBloom()
    {
        const string NAME = "WitherAndBloom";

        var conditionSpellCastingBonus = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        conditionSpellCastingBonus.AddCustomSubFeatures(
            new ModifyDiceRollHitDiceWitherAndBloom(conditionSpellCastingBonus));

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.WitherAndBloom, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeNecrotic, 2, DieType.D6)
                            .Build())
                    .SetCasterEffectParameters(FalseLife)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new CustomBehaviorWitherAndBloom(spell, conditionSpellCastingBonus));

        return spell;
    }

    private sealed class ModifyDiceRollHitDiceWitherAndBloom(ConditionDefinition conditionWitherAndBloom)
        : IModifyDiceRollHitDice
    {
        public void BeforeRoll(
            RulesetCharacterHero __instance,
            ref DieType die,
            ref int modifier,
            ref AdvantageType advantageType,
            ref bool healKindred,
            ref bool isBonus)
        {
            if (__instance.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionWitherAndBloom.Name, out var activeCondition))
            {
                modifier = activeCondition.amount;
            }
        }
    }

    private sealed class CustomBehaviorWitherAndBloom(
        SpellDefinition spellWitherAndBloom,
        ConditionDefinition conditionWitherAndBloom) : IPowerOrSpellInitiatedByMe, IPowerOrSpellFinishedByMe
    {
        private int _spellCastingAbilityModifier;
        private GameLocationCharacter _target;

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed)
            {
                yield break;
            }

            if (action.ActionParams.activeEffect is not RulesetEffectSpell rulesetEffectSpell ||
                _target == null)
            {
                yield break;
            }

            var rulesetTarget = _target.RulesetCharacter.GetOriginalHero();

            if (rulesetTarget == null)
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var hasHealed = false;
            var effectLevel = rulesetEffectSpell.EffectLevel;
            var passed = false;

            rulesetTarget.HitDieRolled += HitDieRolled;

            while (--effectLevel > 0 &&
                   rulesetTarget.RemainingHitDiceCount() > 0 &&
                   rulesetTarget.MissingHitPoints > 0)
            {
                var maxHitPoints = rulesetTarget.TryGetAttributeValue(AttributeDefinitions.HitPoints);
                var remainingHitPoints = maxHitPoints - rulesetTarget.MissingHitPoints;

                yield return _target.MyReactToDoNothing(
                    ExtraActionId.DoNothingFree,
                    attacker,
                    "WitherAndBloom",
                    "CustomReactionWitherAndBloomDescription".Formatted(Category.Reaction,
                        remainingHitPoints.ToString(), maxHitPoints.ToString(), attacker.Name,
                        _spellCastingAbilityModifier.ToString()),
                    ReactionValidated,
                    ReactionNotValidated);

                if (passed)
                {
                    break;
                }
            }

            rulesetTarget.HitDieRolled -= HitDieRolled;

            if (hasHealed)
            {
                EffectHelpers.StartVisualEffect(attacker, _target, CureWounds, EffectHelpers.EffectType.Effect);
            }

            yield break;

            void ReactionValidated()
            {
                hasHealed = true;
                rulesetTarget.RollHitDie();
            }

            void ReactionNotValidated()
            {
                passed = true;
            }
        }

        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            _target = null;

            if (action.ActionParams.activeEffect is not RulesetEffectSpell rulesetEffectSpell ||
                action.ActionParams.TargetCharacters.Count == 0)
            {
                yield break;
            }

            _target = action.ActionParams.TargetCharacters[0];

            action.ActionParams.TargetCharacters.SetRange(
                (Gui.Battle?.AllContenders ?? [])
                .Where(x =>
                    _target.IsWithinRange(x, 2) &&
                    _target.IsOppositeSide(x.Side)));

            action.ActionParams.ActionModifiers.Clear();

            for (var i = 0; i < action.ActionParams.TargetCharacters.Count; i++)
            {
                action.ActionParams.ActionModifiers.Add(new ActionModifier());
            }

            var rulesetAttacker = action.ActingCharacter.RulesetCharacter;

            _spellCastingAbilityModifier = rulesetEffectSpell.ComputeSourceAbilityBonus(rulesetAttacker);

            var rulesetTarget = _target.RulesetCharacter;

            rulesetTarget.InflictCondition(
                conditionWitherAndBloom.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetTarget.guid,
                rulesetTarget.CurrentFaction.Name,
                1,
                conditionWitherAndBloom.Name,
                _spellCastingAbilityModifier,
                0,
                0);
        }

        private void HitDieRolled(
            RulesetCharacter character,
            DieType dieType,
            int value,
            AdvantageType advantageType,
            int roll1,
            int roll2,
            int modifier,
            bool isBonus)
        {
            // reuse translation string from other feat
            const string BASE_LINE = "Feedback/&DwarvenFortitudeHitDieRolled";

            character.ShowDieRoll(
                dieType, roll1, roll2, advantage: advantageType, title: spellWitherAndBloom.GuiPresentation.Title);

            character.LogCharacterActivatesAbility(
                Gui.NoLocalization, BASE_LINE, true,
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Positive,
                        $"{value - modifier}+{modifier}"),
                    (ConsoleStyleDuplet.ParameterType.Positive, $"{value}")
                ]);
        }
    }

    #endregion

    #region Arcane Vigor

    internal static SpellDefinition BuildArcaneVigor()
    {
        const string NAME = "ArcaneVigor";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ArcaneVigor, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Healing)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    // lets the spell be cast with a higher slot, the extra Hit Dice are handled on finish
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel)
                    .SetParticleEffectParameters(CureWounds)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new PowerOrSpellFinishedByMeArcaneVigor(spell));

        return spell;
    }

    private sealed class PowerOrSpellFinishedByMeArcaneVigor(SpellDefinition spellArcaneVigor)
        : IPowerOrSpellFinishedByMe
    {
        private const string ArcaneVigor = "ArcaneVigor";

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered ||
                action.ExecutionFailed ||
                action.ActionParams.RulesetEffect is not RulesetEffectSpell rulesetEffectSpell)
            {
                yield break;
            }

            var caster = action.ActingCharacter;
            var rulesetCaster = caster.RulesetCharacter;
            var rulesetHero = rulesetCaster.GetOriginalHero();

            if (rulesetHero == null)
            {
                yield break;
            }

            var remainingHitDice = rulesetHero.RemainingHitDiceCount();

            if (remainingHitDice <= 0)
            {
                rulesetCaster.LogCharacterActivatesAbility(
                    spellArcaneVigor.GuiPresentation.Title, "Feedback/&ArcaneVigorNoHitDice");

                yield break;
            }

            // one or two dice at 2nd level, one more for each slot level above 2nd
            var maxHitDice = rulesetEffectSpell.SlotLevel;
            var hitDiceToSpend = 1;

            if (remainingHitDice > 1)
            {
                var options = new List<(string, bool)>();

                for (var dice = 1; dice <= maxHitDice; dice++)
                {
                    options.Add((
                        dice == 1
                            ? Gui.Localize("Reaction/&CustomReactionArcaneVigorOneDie")
                            : Gui.Format("Reaction/&CustomReactionArcaneVigorDice", dice.ToString()),
                        dice <= remainingHitDice));
                }

                // the option index is the dice count minus one, and a dismissed prompt rolls a single die
                yield return caster.MyReactToSelectOption(
                    caster,
                    ArcaneVigor,
                    "CustomReactionArcaneVigorDescription".Formatted(
                        Category.Reaction, remainingHitDice.ToString(), maxHitDice.ToString()),
                    options,
                    option => hitDiceToSpend = option + 1);
            }

            var rolls = new List<string>();
            var total = 0;

            for (var i = 0; i < hitDiceToSpend; i++)
            {
                var dieType = ArcanaUnleashedFeats.ExpendHitDie(rulesetHero);

                if (dieType == DieType.D1)
                {
                    break;
                }

                var roll = RollDie(dieType, AdvantageType.None, out _, out _);

                rulesetCaster.ShowDieRoll(dieType, roll, title: spellArcaneVigor.GuiPresentation.Title);
                rolls.Add($"{Gui.FormatDieTitle(dieType)}:{roll}");
                total += roll;
            }

            if (rolls.Count == 0)
            {
                yield break;
            }

            var abilityModifier = rulesetEffectSpell.ComputeSourceAbilityBonus(rulesetCaster);
            var healing = Math.Max(0, total + abilityModifier);

            rulesetCaster.LogCharacterActivatesAbility(
                spellArcaneVigor.GuiPresentation.Title,
                "Feedback/&ArcaneVigorHitDiceRolled",
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, string.Join(", ", rolls)),
                    (ConsoleStyleDuplet.ParameterType.Positive, abilityModifier.ToString("+0;-#")),
                    (ConsoleStyleDuplet.ParameterType.Positive, healing.ToString())
                ]);

            rulesetCaster.ReceiveHealing(healing, true, rulesetCaster.Guid);
        }
    }

    #endregion

    #region Elminster's Elusion

    private static ConditionDefinition _conditionElminstersElusion;
    private static HashSet<FeatureDefinitionPower> _magicItemPowers;

    internal static SpellDefinition BuildElminstersElusion()
    {
        const string NAME = "ElminstersElusion";

        var featureElminstersElusion = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        _conditionElminstersElusion = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, ConditionShieldedByFaith)
            .SetPossessive()
            .SetFeatures(featureElminstersElusion)
            .AddToDB();

        featureElminstersElusion.AddCustomSubFeatures(
            new RollSavingThrowInitiatedElminstersElusion(_conditionElminstersElusion));

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ElminstersElusion, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionElminstersElusion))
                    .SetParticleEffectParameters(GlobeOfInvulnerability)
                    .Build())
            .AddToDB();

        return spell;
    }

    // spells (including the ones cast from scrolls or items) and powers granted by magic items
    private static bool IsSpellOrMagicItemPower(BaseDefinition sourceDefinition)
    {
        if (sourceDefinition is SpellDefinition)
        {
            return true;
        }

        if (sourceDefinition is not FeatureDefinitionPower power)
        {
            return false;
        }

        _magicItemPowers ??= DatabaseRepository.GetDatabase<ItemDefinition>()
            .Where(x => x.IsUsableDevice)
            .SelectMany(x => x.UsableDeviceDescription.DeviceFunctions)
            .Where(x => x.Type == DeviceFunctionDescription.FunctionType.Power && x.FeatureDefinitionPower)
            .Select(x => x.FeatureDefinitionPower)
            .ToHashSet();

        return _magicItemPowers.Contains(power);
    }

    // called from RulesetImplementationManager.ApplyDamageForm: a successful save against a spell or magical effect
    // that would halve the damage negates it instead
    internal static bool HasElminstersElusionNoDamage(
        RulesetActor target, RulesetEffect activeEffect, EffectForm effectForm, RollOutcome saveOutcome)
    {
        return _conditionElminstersElusion &&
               effectForm.SavingThrowAffinity == EffectSavingThrowType.HalfDamage &&
               saveOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess &&
               activeEffect is RulesetEffectSpell or RulesetEffectPower { OriginItem: not null } &&
               target is RulesetCharacter rulesetCharacter &&
               rulesetCharacter.HasConditionOfType(_conditionElminstersElusion.Name);
    }

    private sealed class RollSavingThrowInitiatedElminstersElusion(ConditionDefinition conditionElminstersElusion)
        : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            List<EffectForm> effectForms)
        {
            if (!IsSpellOrMagicItemPower(sourceDefinition))
            {
                return;
            }

            advantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.Condition, conditionElminstersElusion.Name,
                    conditionElminstersElusion));
        }
    }

    #endregion

    #region Gentle Repose

    private static ConditionDefinition _conditionGentleRepose;
    private const int GentleReposeDurationSeconds = 10 * 24 * 60 * 60;

    // Gentle Repose was removed: Solasta makes the party revive its dead right after combat, so it did almost
    // nothing. The spell is still built, but isn't on any spell list or in the mod manager, so saves that hold it
    // (a spellbook, a prepared spell, a scroll) still load.
    internal static SpellDefinition BuildGentleRepose()
    {
        const string NAME = "GentleRepose";

        // the condition is removed when the target is revived
        _conditionGentleRepose = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, ConditionBlessed)
            .SetPossessive()
            .SetSpecialInterruptions(ConditionInterruption.Revive)
            .AddCustomSubFeatures(new OnConditionAddedOrRemovedGentleRepose())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.GentleRepose, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetRitualCasting(ActivationTime.Minute10)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Healing)
            .SetRequiresConcentration(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Day, 10)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetRequiredCondition(ConditionDefinitions.ConditionDead)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionGentleRepose))
                    .SetParticleEffectParameters(SpareTheDying)
                    .Build())
            .AddToDB();

        return spell;
    }

    // called before the game reads a dead character's time of death: days spent under Gentle Repose don't count
    // against the time limit of spells such as Revivify and Raise Dead, so that time is added to the time of death
    internal static void PauseDeathClockUnderGentleRepose(
        RulesetCharacter rulesetCharacter, RulesetCondition removedCondition = null)
    {
        if (!_conditionGentleRepose || rulesetCharacter == null)
        {
            return;
        }

        var conditions = rulesetCharacter.AllConditions
            .Where(x => x.ConditionDefinition == _conditionGentleRepose)
            .ToList();

        if (removedCondition != null && !conditions.Contains(removedCondition))
        {
            conditions.Add(removedCondition);
        }

        var gameTime = ServiceRepository.GetService<IGameService>()?.Game?.GameCampaign?.GameTime;

        if (conditions.Count == 0 || gameTime == null)
        {
            return;
        }

        var timeCode = gameTime.GetTimeCode();
        var synced = conditions.Where(x => x.Amount != int.MinValue).ToList();
        var credited = 0;

        if (synced.Count > 0)
        {
            // never credit more than the spell's duration, as time can pass in large steps such as a long rest
            var syncedUntil = synced.Max(x => x.Amount);
            var allowance = synced.Max(x => GentleReposeDurationSeconds - x.SourceProficiencyBonus);

            credited = Math.Max(0, Math.Min(timeCode - syncedUntil, allowance));
            rulesetCharacter.timeOfDeath += credited;
        }

        foreach (var condition in conditions)
        {
            // Amount holds the time code the death clock is synced to, SourceProficiencyBonus the seconds credited
            if (condition.Amount == int.MinValue)
            {
                condition.SourceProficiencyBonus = 0;
            }
            else
            {
                condition.SourceProficiencyBonus += credited;
            }

            condition.Amount = timeCode;
        }
    }

    private sealed class OnConditionAddedOrRemovedGentleRepose : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // credits the time under an earlier casting, then starts this one from now
            rulesetCondition.Amount = int.MinValue;
            PauseDeathClockUnderGentleRepose(target, rulesetCondition);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // credits the time under this casting up to when it ends
            PauseDeathClockUnderGentleRepose(target, rulesetCondition);
        }
    }

    #endregion

    #region Dragons Breath

    internal static SpellDefinition BuildDragonsBreath()
    {
        const string NAME = "DragonsBreathSpell";

        var subSpells = new List<SpellDefinition>();

        var powers = DatabaseRepository.GetDatabase<FeatureDefinitionPower>()
            .Where(x => x.Name.StartsWith("PowerDragonbornBreathWeapon"))
            .ToArray();

        foreach (var (damageType, magicEffect) in DamagesAndEffects)
        {
            if (damageType == DamageTypeThunder) { continue; } // Spell doesn't include thunder damage

            var dragonbornBreathPower = powers.First(
                x => x.EffectDescription.FindFirstDamageFormOfType([damageType]) != null);
            var dmgStr = Gui.Localize($"Tooltip/&Tag{damageType}Title");
            var title = Gui.Format($"Feature/&Power{NAME}Title", dmgStr);
            var description = Gui.Format($"Feature/&Power{NAME}Description", dmgStr);
            var powerBreathAttack = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}{damageType}")
                .SetGuiPresentation(title, description, dragonbornBreathPower.GuiPresentation.SpriteReference)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(EffectDescriptionBuilder.Create()
                    .SetTargetingData(Side.All, RangeType.Self, 1, TargetType.Cone, 3)
                    .SetEffectAdvancement(EffectIncrementMethod.None)
                    .SetEffectForms(EffectFormBuilder.Create()
                        .SetDamageForm(damageType, 3, DieType.D6)
                        .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                        .Build())
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.FixedValue)
                    .SetCasterEffectParameters(dragonbornBreathPower)
                    .SetImpactEffectParameters(dragonbornBreathPower)
                    .SetParticleEffectParameters(dragonbornBreathPower)
                    .SetAnimationMagicEffect(dragonbornBreathPower.EffectDescription.AnimationMagicEffect)
                    .Build())
                .AddToDB();

            description = Gui.Format($"Condition/&Condition{NAME}Description", dmgStr);

            var conditionDragonsBreath = ConditionDefinitionBuilder
                .Create($"Condition{NAME}{damageType}")
                .SetGuiPresentation($"Condition{NAME}", Category.Condition, description,
                    ConditionSorcererDraconicElementalResistance.GuiPresentation.SpriteReference)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .AddFeatures(powerBreathAttack)
                .SetConditionParticleReference(dragonbornBreathPower)
                .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
                .AddToDB();

            powerBreathAttack.AddCustomSubFeatures(
                new ModifySaveDCDragonsBreath(conditionDragonsBreath, powerBreathAttack));

            title = Gui.Localize($"Tooltip/&Tag{damageType}Title");
            description = Gui.Format($"Spell/&SubSpell{NAME}Description", title);

            var spell = SpellDefinitionBuilder
                .Create(NAME + damageType)
                .SetGuiPresentation(title, description, dragonbornBreathPower.GuiPresentation.SpriteReference)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
                .SetSpellLevel(2)
                .SetCastingTime(ActivationTime.Action)
                .SetVerboseComponent(true)
                .SetSomaticComponent(true)
                .SetMaterialComponent(MaterialComponentType.Mundane)
                .SetVocalSpellSameType(VocalSpellSemeType.Buff)
                .SetRequiresConcentration(true)
                .SetEffectDescription(EffectDescriptionBuilder.Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel)
                    .SetEffectForms(EffectFormBuilder.AddConditionForm(conditionDragonsBreath))
                    .SetCasterEffectParameters(Heroism)
                    .SetParticleEffectParameters(magicEffect)
                    .Build())
                .AddCustomSubFeatures(new PowerOrSpellFinishedByMeDragonsBreath(conditionDragonsBreath))
                .AddToDB();

            subSpells.Add(spell);
        }

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, PowerDragonbornBreathWeaponGold)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetRequiresConcentration(true)
            .SetSubSpells([.. subSpells])
            .SetEffectDescription(EffectDescriptionBuilder.Create()
                .SetDurationData(DurationType.Minute, 1)
                .SetTargetingData(Side.All, RangeType.Touch, 0, TargetType.IndividualsUnique)
                .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel)
                .Build())
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeDragonsBreath(ConditionDefinition conditionDragonsBreath)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action is not CharacterActionCastSpell actionCastSpell ||
                actionCastSpell.Countered ||
                actionCastSpell.ExecutionFailed)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;

            // need to loop over target characters to support twinned metamagic scenarios
            foreach (var rulesetTarget in action.ActionParams.TargetCharacters
                         .Select(target => target.RulesetCharacter))
            {
                if (!rulesetTarget.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect,
                        conditionDragonsBreath.Name,
                        out var activeCondition))
                {
                    continue;
                }

                // store info from spell Level
                activeCondition.effectLevel = actionCastSpell.ActiveSpell.SlotLevel;
                // store info for caster Spell Save DC
                activeCondition.Amount = CasterSaveDC(rulesetCaster, actionCastSpell.ActiveSpell.SpellRepertoire);
            }
        }

        /// <summary>
        ///     The caster's spell save DC for the breath granted by this cast. A repertoire's SaveDC is the value the
        ///     game keeps up to date in RefreshSpellRepertoires, where it fills the caster's FeaturesToBrowse with
        ///     spellcasting affinities right before calling ComputeSaveDC. Calling ComputeSaveDC directly here would
        ///     read whatever another rule left in that shared list, and the game's method casts each entry to
        ///     ISpellCastingAffinityProvider without a null check, so any other feature type there throws a
        ///     NullReferenceException. Without a repertoire (e.g. a scroll), the result matches the mod's
        ///     ComputeSaveDC prefix for that case: 8 + proficiency bonus.
        /// </summary>
        private static int CasterSaveDC(RulesetCharacter caster, [CanBeNull] RulesetSpellRepertoire repertoire)
        {
            return repertoire?.SaveDC ?? 8 + caster.TryGetProficiencyBonus();
        }
    }

    private sealed class ModifySaveDCDragonsBreath(
        ConditionDefinition conditionDragonsBreath,
        FeatureDefinitionPower powerDragonsBreath)
        : IModifyEffectDescription
    {
        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            // the condition holds the slot level and the caster's DC; IsValid uses the same lookup, so this only
            // fails if the condition was removed in between, and then the breath keeps its built-in values
            if (!TryGetBreathCondition(character, out var activeCondition))
            {
                return effectDescription;
            }

            //set upcast damage dice: 3 + ( slot Lv - base spell Lv(2) )
            effectDescription.FindFirstDamageForm().diceNumber = 1 + activeCondition.effectLevel;
            var dc = activeCondition.Amount;
            effectDescription.FixedSavingThrowDifficultyClass = dc; 
            //set Spell Save DC
            if (rulesetEffect is RulesetEffectPower rulesetEffectPower)
            {
                rulesetEffectPower.usablePower.saveDC = dc;
            }

            return effectDescription;
        }

        public bool IsValid(
            BaseDefinition definition,
            RulesetCharacter character,
            EffectDescription effectDescription)
        {
            // checks the condition in the same category GetEffectDescription reads it from (the one the spell's
            // condition form applies it in); HasConditionOfType would also accept it in any other category
            return definition == powerDragonsBreath &&
                   TryGetBreathCondition(character, out _);
        }

        private bool TryGetBreathCondition(RulesetCharacter character, out RulesetCondition activeCondition)
        {
            return character.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect,
                conditionDragonsBreath.Name,
                out activeCondition);
        }
    }

    #endregion

    #region Searing Orb

    internal static SpellDefinition BuildSearingOrb()
    {
        const string NAME = "SearingOrb";

        var powerExplosion = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // until the end of each creature's next turn
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(
                                ConditionDefinitions.ConditionBlinded, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetImpactEffectParameters(Sunburst)
                    .SetConditionEffectParameters(ConditionDefinitions.ConditionBlinded)
                    .Build())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SearingOrb, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            // RAW metallic flakes and a pinch of phosphorus, covered by a pouch or focus
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(false)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 12, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeRadiant, 3, DieType.D4))
                    .SetParticleEffectParameters(GuidingBolt)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeSearingOrb(powerExplosion))
            .AddToDB();

        return spell;
    }

    // hit or miss, the orb explodes: the target and each creature within 10 feet of it save or are blinded
    private sealed class PowerOrSpellFinishedByMeSearingOrb(FeatureDefinitionPower powerExplosion)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered || action.ExecutionFailed || action.ActionParams.TargetCharacters.Count == 0)
            {
                yield break;
            }

            var caster = action.ActingCharacter;
            var target = action.ActionParams.TargetCharacters[0];
            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var targets = locationCharacterService.PartyCharacters
                .Union(locationCharacterService.GuestCharacters)
                .Where(x =>
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    (x == target || x.IsWithinRange(target, 2)))
                .ToArray();

            if (targets.Length == 0)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerExplosion, caster.RulesetCharacter);

            caster.MyExecuteActionSpendPower(usablePower, targets);
        }
    }

    #endregion

    #region Vortex Warp

    internal static SpellDefinition BuildVortexWarp()
    {
        const string NAME = "VortexWarp";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.VortexWarp, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Detection)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // 90 feet
                    .SetTargetingData(Side.All, RangeType.Distance, 18, TargetType.Position)
                    .InviteOptionalAlly()
                    .SetSavingThrowData(true, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination, 6)
                            .Build())
                    .SetParticleEffectParameters(DimensionDoor)
                    .Build())
            .AddCustomSubFeatures(new ModifyTeleportEffectBehaviorVortexWarp(), new ModifyEffectDescriptionVortexWarp())
            .AddToDB();

        spell.EffectDescription.EffectParticleParameters.targetParticleReference = new AssetReference();

        return spell;
    }

    private sealed class ModifyTeleportEffectBehaviorVortexWarp : IModifyTeleportEffectBehavior
    {
        public bool AllyOnly => false;

        public bool TeleportSelf => false;

        public int MaxTargets => 1;
    }

    private sealed class ModifyEffectDescriptionVortexWarp : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == "VortexWarp";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            // +30 feet (6 cells) for each slot level above 2nd
            if (rulesetEffect is RulesetEffectSpell { SlotLevel: > 2 } spellEffect)
            {
                effectDescription.rangeParameter = 18 + (6 * (spellEffect.SlotLevel - 2));
            }

            return effectDescription;
        }
    }

    #endregion

    #region Crown of Madness

    internal static SpellDefinition BuildCrownOfMadness()
    {
        const string NAME = "CrownOfMadness";

        // Solasta cannot make the caster pick a victim for the charmed creature and has no per-turn upkeep action,
        // so the closest equivalent is the game's own mind domination: the charmed creature fights for the caster
        // until it saves at the end of its turn, the concentration breaks, or the duration ends.
        var conditionCrownOfMadness = ConditionDefinitionBuilder
            .Create(ConditionMindDominatedByCaster, $"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionMindDominatedByCaster)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .AddToDB();

        // keeping control costs the caster's action every turn: no main action while concentrating on the spell
        var actionAffinityCrownOfMadnessUpkeep = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}Upkeep")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(false)
            .AddToDB();

        var conditionCrownOfMadnessUpkeep = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Upkeep")
            .SetGuiPresentation(Category.Condition, ConditionMindDominatedByCaster)
            .SetPossessive()
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures(actionAffinityCrownOfMadnessUpkeep)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.CrownOfMadness, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 120 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    // the creature succeeds automatically if it isn't Humanoid
                    .SetRestrictedCreatureFamilies(Humanoid.Name)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionCrownOfMadness, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionCrownOfMadnessUpkeep, ConditionForm.ConditionOperation.Add,
                                true, true)
                            .Build())
                    .SetParticleEffectParameters(DominatePerson)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Enlarge/Reduce

    internal static SpellDefinition BuildEnlargeReduce()
    {
        const string NAME = "EnlargeReduce";

        // Enlarge

        var abilityCheckAffinityEnlarge = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{NAME}Enlarge")
            .SetGuiPresentation($"{NAME}Enlarge", Category.Spell, Gui.NoLocalization)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage, AttributeDefinitions.Strength)
            .AddToDB();

        var savingThrowAffinityEnlarge = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}Enlarge")
            .SetGuiPresentation($"{NAME}Enlarge", Category.Spell, Gui.NoLocalization)
            .SetAffinities(CharacterSavingThrowAffinity.Advantage, false, AttributeDefinitions.Strength)
            .AddToDB();

        var conditionEnlarge = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Enlarge")
            .SetGuiPresentation(Category.Condition, ConditionBullsStrength)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(abilityCheckAffinityEnlarge, savingThrowAffinityEnlarge)
            .AdditionalDiceDamageWhenHit(1, DieType.D4)
            .AddToDB();

        // Reduce

        var abilityCheckAffinityReduce = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{NAME}Reduce")
            .SetGuiPresentation($"{NAME}Reduce", Category.Spell, Gui.NoLocalization)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Disadvantage, AttributeDefinitions.Strength)
            .AddToDB();

        var savingThrowAffinityReduce = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}Reduce")
            .SetGuiPresentation($"{NAME}Reduce", Category.Spell, Gui.NoLocalization)
            .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AttributeDefinitions.Strength)
            .AddToDB();

        // 1d4 less damage (average 2.5, rounded down to a flat value)
        var attackModifierReduce = FeatureDefinitionAttackModifierBuilder
            .Create($"AttackModifier{NAME}Reduce")
            .SetGuiPresentation($"{NAME}Reduce", Category.Spell, Gui.NoLocalization)
            .SetDamageRollModifier(-2)
            .AddToDB();

        var conditionReduce = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Reduce")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBaned)
            .SetPossessive()
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures(abilityCheckAffinityReduce, savingThrowAffinityReduce, attackModifierReduce)
            .AddToDB();

        EffectDescription BuildEffect(ConditionDefinition condition)
        {
            return EffectDescriptionBuilder
                .Create()
                .SetDurationData(DurationType.Minute, 1)
                // 30 feet
                .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                // an unwilling creature can make a Constitution saving throw; allies are always willing
                .SetSavingThrowData(true, AttributeDefinitions.Constitution, false,
                    EffectDifficultyClassComputation.SpellCastingFeature)
                .SetEffectForms(
                    EffectFormBuilder
                        .Create()
                        .HasSavingThrow(EffectSavingThrowType.Negates)
                        .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                        .Build())
                .SetParticleEffectParameters(condition == conditionEnlarge ? Haste : Slow)
                .Build();
        }

        var icon = Sprites.GetSprite(NAME, Resources.EnlargeReduce, 128);

        var spellEnlarge = SpellDefinitionBuilder
            .Create($"{NAME}Enlarge")
            .SetGuiPresentation(Category.Spell, icon)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(BuildEffect(conditionEnlarge))
            .AddToDB();

        var spellReduce = SpellDefinitionBuilder
            .Create($"{NAME}Reduce")
            .SetGuiPresentation(Category.Spell, icon)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(BuildEffect(conditionReduce))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, icon)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetSubSpells(spellEnlarge, spellReduce)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Mind Spike

    internal static SpellDefinition BuildMindSpikeSpell()
    {
        // the 2014 Mind Sliver cantrip already uses the internal name "MindSpike"
        const string NAME = "MindSpikeSpell";

        // Solasta has no per-attacker invisibility rule, so a marked target simply can't be (or stay) invisible.
        var conditionMindSpike = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, GetDefinition<ConditionDefinition>("ConditionHuntersMark"))
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetCancellingConditions(ConditionDefinitions.ConditionInvisible, ConditionInvisibleBase, ConditionInvisibleGreater)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.MindSpikeSpell, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolDivination)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(false)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    // 120 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalDicePerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypePsychic, 3, DieType.D8)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionMindSpike, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(GravitySlam)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Summon Beast

    private const string SummonBeastName = "SummonBeast";

    internal static SpellDefinition BuildSummonBeast()
    {
        const string NAME = SummonBeastName;

        var sprite = Sprites.GetSprite(NAME, Resources.SummonBeast, 128);
        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove6,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12
        };

        // Solasta has no swim speed and no underwater, so the Water spirit is a snake that walks and has no
        // Water Breathing; Air flies 60 ft. and has Flyby, Land climbs 30 ft. and, like Water, has Pack Tactics
        var forms = new (string Form, MonsterDefinition Monster, FeatureDefinition[] Features, int BaseHitPoints,
            float Scale)[]
            {
                ("Air", MonsterDefinitions.Giant_Eagle,
                    [FeatureDefinitionMoveModes.MoveModeFly12, FeatureDefinitionCombatAffinitys.CombatAffinityFlyby],
                    20, 0.5f),
                ("Land", MonsterDefinitions.Wolf,
                    [
                        GetDefinition<FeatureDefinitionMoveMode>("MoveModeClimb6"),
                        FeatureDefinitionCombatAffinitys.CombatAffinityPackTactics
                    ], 30, 0.8f),
                ("Water", GetDefinition<MonsterDefinition>("Poisonous_Snake"),
                    [FeatureDefinitionCombatAffinitys.CombatAffinityPackTactics], 30, 1f)
            };

        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the spirit's stats, so build one spirit per form and slot level
        for (var level = 2; level <= 9; level++)
        {
            foreach (var (form, monster, features, baseHitPoints, scale) in forms)
            {
                var attack = BuildSummonSpiritAttack(
                    monster.AttackIterations[0].MonsterAttackDefinition, $"Attack{NAME}{form}{level}",
                    $"Attack{NAME}Rend",
                    EffectFormBuilder.DamageForm(DamageTypePiercing, 1, DieType.D8, 4 + level));

                var spirit = MonsterDefinitionBuilder
                    .Create(monster, $"{NAME}{form}Spirit{level}")
                    .SetOrUpdateGuiPresentation($"{NAME}{form}Spirit", Category.Monster)
                    .SetFeatures([.. commonFeatures, .. features])
                    // Multiattack: Rend attacks equal to half the spell's level (round down)
                    .SetAttackIterations(new MonsterAttackIteration(attack, level / 2))
                    .SetArmorClass(11 + level)
                    .SetAbilityScores(18, 11, 16, 4, 14, 5)
                    .SetSavingThrowScores()
                    .SetSkillScores()
                    .SetStandardHitPoints(baseHitPoints + (5 * (level - 2)))
                    .SetSizeDefinition(CharacterSizeDefinitions.Small)
                    .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
                    .SetCharacterFamily("Beast")
                    .SetCreatureTags(NAME)
                    .SetChallengeRating(0)
                    .NoExperienceGain()
                    .SetDroppedLootDefinition(null)
                    .SetFullyControlledWhenAllied(true)
                    .SetDefaultFaction(FactionDefinitions.Party)
                    .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
                    .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
                    .AddToDB();

                // the base animals are bigger than a Small creature
                spirit.MonsterPresentation.maleModelScale *= scale;
                spirit.MonsterPresentation.femaleModelScale *= scale;

                var subSpell = SpellDefinitionBuilder
                    .Create($"{NAME}{form}{level}")
                    .SetGuiPresentation($"{NAME}{form}", Category.Spell, sprite)
                    .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
                    .SetSpellLevel(2)
                    .SetCastingTime(ActivationTime.Action)
                    // RAW requires a gilded acorn worth 200+ GP; no buyable item matches, so a pouch or focus is enough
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
                            .SetParticleEffectParameters(ConjureAnimals)
                            .Build())
                    .AddCustomSubFeatures(new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll))
                    .AddToDB();

                UpcastConjureElementalAndFey.RegisterSlotLevelSubspell(subSpell, level);

                subSpells.Add(subSpell);
            }
        }

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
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

    #endregion
}
